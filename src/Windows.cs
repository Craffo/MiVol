using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiVol {
    interface IMidiInput {
        string[] Devices();
        int Open(int index,string expected,uint token);
        int Start();
        void Close();
    }
#if !EDITOR
    sealed class WinMidiInput:IMidiInput {
        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        struct Caps {
            public ushort mid, pid;
            public uint version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string name;
            public uint support;
        }
        delegate void Callback(IntPtr handle, int msg, UIntPtr instance, UIntPtr data, UIntPtr time);
        [DllImport("winmm.dll")] static extern int midiInGetNumDevs();
        [DllImport("winmm.dll")] static extern int midiInGetDevCapsW(UIntPtr id, out Caps caps, int size);
        [DllImport("winmm.dll")] static extern int midiInOpen(out IntPtr handle, int id, Callback callback, UIntPtr instance, int flags);
        [DllImport("winmm.dll")] static extern int midiInStart(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInStop(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInReset(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInClose(IntPtr handle);
        readonly Callback receive;
        IntPtr handle;
        internal WinMidiInput(MidiInbox inbox) {
            receive=delegate(IntPtr h,int msg,UIntPtr token,UIntPtr data,UIntPtr time) {
                if(msg!=0x3c3)return;
                int value=(int)data.ToUInt64();
                // Clock and active sensing have no action or diagnostic route.
                if((value&0xf0)!=0xf0)inbox.Push(token.ToUInt32(),value);
            };
        }
        public string[] Devices() {
            var names=new string[midiInGetNumDevs()];
            for(int i=0;i<names.Length;i++) {
                Caps caps;
                if(midiInGetDevCapsW((UIntPtr)(uint)i,out caps,Marshal.SizeOf(typeof(Caps)))==0)names[i]=caps.name;
            }
            return names;
        }
        public int Open(int index,string expected,uint token) {
            int error=midiInOpen(out handle,index,receive,(UIntPtr)token,0x30000);
            if(error!=0) {handle=IntPtr.Zero;return error;}
            // USB indices can change between enumeration and open. Check the actual handle.
            Caps caps;
            error=midiInGetDevCapsW((UIntPtr)(ulong)handle.ToInt64(),out caps,Marshal.SizeOf(typeof(Caps)));
            if(error!=0 || caps.name!=expected) {Close();return error!=0?error:2;}
            return 0;
        }
        public int Start() {return midiInStart(handle);}
        public void Close() {
            if(handle==IntPtr.Zero)return;
            midiInStop(handle);midiInReset(handle);midiInClose(handle);handle=IntPtr.Zero;
        }
    }

    sealed class Midi : IDisposable {
        readonly AutoResetEvent signal;
        readonly Midi[] children;
        internal Midi Attach(int slot,Func<bool> wake,IMidiInput driver=null) {
            var child=new Midi(wake,driver,this);
            child.Port=CustomPort("");
            lock(changes) {
                if(stopping || children[slot]!=null)throw new InvalidOperationException();
                child.suspended=suspended;
                Volatile.Write(ref children[slot],child);
            }
            return child;
        }
        readonly object changes=new object();
        readonly Thread thread;
        readonly IMidiInput input;
#else
    // The editor only mirrors the engine's ports. No worker, events or WinMM handles.
    sealed class Midi : IDisposable {
        public Midi(Func<bool> wake,IMidiInput driver=null){Inbox=new MidiInbox(wake);}
        internal Midi Attach(int slot,Func<bool> wake,IMidiInput driver=null){return new Midi(wake);}
        public void Reconnect(string port,bool explicitChoice=true){Port=port;}
        public void Start(string port){throw new InvalidOperationException();}
        public void Suspend(bool value){}
        public void Dispose(){}
#endif
        internal readonly MidiInbox Inbox;
#if !EDITOR
        volatile bool stopping,suspended;
        int revision;
        readonly HashSet<string> uncertain=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
#endif
        public volatile string Port="";
        public volatile string[] Ports=new string[0];
        public volatile string Status=L.T("Ricerca MIDI…","Scanning MIDI…");
        public volatile bool Online,NeedsConfirmation;
        public static string CustomPort(string name) {return name==""?"\0":name;}
        public static bool IsMini(string name) {
            return !String.IsNullOrEmpty(name) && name.ToUpperInvariant().Replace(" ","").Replace("-","").Contains("XTOUCHMINI");
        }
        internal const int Ambiguous=-2;
        internal static int Resolve(string desired,string[] names) {
            int index=-1;
            for(int i=0;i<names.Length;i++) {
                if(String.IsNullOrEmpty(names[i]))continue;
                if(desired==""?!IsMini(names[i]):!String.Equals(desired,names[i],StringComparison.OrdinalIgnoreCase))continue;
                if(index>=0)return Ambiguous;
                index=i;
            }
            return index;
        }
#if !EDITOR
        public Midi(Func<bool> wake,IMidiInput driver=null):this(wake,driver,null) {}
        Midi(Func<bool> wake,IMidiInput driver,Midi owner) {
            signal=owner==null?new AutoResetEvent(false):owner.signal;
            Inbox=new MidiInbox(wake);
            input=driver??new WinMidiInput(Inbox);
            if(owner!=null)return;
            children=new Midi[Profile.ExtraCount];
            thread=new Thread(Loop){IsBackground=true,Name="MIDI ports"};
        }
        public void Start(string port) {Port=port;thread.Start();}
        void Invalidate() {Online=false;Inbox.EndSession();}
        public void Reconnect(string port,bool explicitChoice=true) {
            lock(changes) {
                if(stopping)return;
                if(explicitChoice)uncertain.Remove(port);
                NeedsConfirmation=uncertain.Contains(port);
                Port=port;revision++;Invalidate();signal.Set();
            }
        }
        public void Suspend(bool value) {
            lock(changes) {
                if(stopping || value==suspended)return;
                suspended=value;revision++;Invalidate();
                if(children!=null)foreach(var child in children)if(child!=null)child.Suspend(value);
                Status=value?L.T("MIDI sospeso","MIDI suspended"):L.T("Ricerca MIDI…","Scanning MIDI…");
                signal.Set();
            }
        }
        // Run only on the owning worker. Neither Open nor Close holds the
        // changes lock. A newer connection request always invalidates this one.
        internal void Poll() { Poll(null); }
        void Poll(string[] sharedNames) {
            int ticket;string desired;bool paused;
            lock(changes) {ticket=revision;desired=Port;paused=suspended || stopping;}
            if(paused){input.Close();return;}
            var names=sharedNames??input.Devices();
            int index=Resolve(desired,names);
            string match=index>=0?names[index]:null;
            lock(changes) {
                if(ticket!=revision)return;
                Ports=names.Where(n=>!String.IsNullOrEmpty(n)).ToArray();
                if(Online && Status==match)return;
                Invalidate();
                // Once two devices have matched we cannot tell which survived.
                // Neither a USB broadcast nor a resume is explicit confirmation.
                if(index==Ambiguous) {
                    uncertain.Add(desired);NeedsConfirmation=true;
                }
                if(desired=="\0")Status=L.T("Seleziona ingresso MIDI","Select MIDI input");
                else if(index>=0 && NeedsConfirmation) {
                    index=-1;
                    Status=L.T("Conferma con F2 → Ricollega","Confirm with F2 → Reconnect");
                }
                else if(index<0)Status=index==Ambiguous?L.T("Più porte MIDI compatibili","Multiple matching MIDI ports"):
                    Ports.Length==0?L.T("Nessun ingresso MIDI","No MIDI inputs"):
                    desired!="" && desired!="\0"?L.T("In attesa di ","Waiting for ")+desired:L.T("Seleziona ingresso MIDI","Select MIDI input");
            }
            input.Close();
            if(index<0)return;
            uint token;
            lock(changes) {
                if(ticket!=revision)return;
                token=Inbox.StartSession();
            }
            int result=input.Open(index,match,token);
            bool start;
            lock(changes) {
                start=ticket==revision && result==0;
                if(start){Status=match;Online=true;}
            }
            if(start)result=input.Start();
            lock(changes) {
                if(ticket==revision) {
                    if(result==0)return;
                    Invalidate();
                    Status=L.T("MIDI non disponibile (","MIDI unavailable (")+result+")";
                }
            }
            input.Close();
        }
        // All configured inputs share one enumeration, one worker and one wakeup.
        // Each handle retains its own callback, generation and bounded inbox.
        internal bool PollAll() {
            var names=suspended?new string[0]:input.Devices();
            Poll(names);
            bool ready=Online || Port=="\0";
            for(int i=0;i<children.Length;i++) {
                var child=Volatile.Read(ref children[i]);
                if(child==null)continue;
                child.Poll(names);
                if(!child.Online && child.Port!="\0")ready=false;
            }
            return ready;
        }
        void CloseAll() {
            input.Close();
            foreach(var child in children)if(child!=null)child.input.Close();
        }
        void Loop() {
            try {
                while(!stopping) {
                    bool ready=PollAll();
                    signal.WaitOne(suspended?Timeout.Infinite:ready?6000:2500);
                }
            } finally {CloseAll();}
        }
        public void Dispose() {
            lock(changes) {
                if(stopping)return;
                stopping=true;revision++;Invalidate();
                foreach(var child in children)if(child!=null) {
                    lock(child.changes){child.stopping=true;child.revision++;child.Invalidate();}
                }
                signal.Set();
            }
            if(!thread.IsAlive) {CloseAll();signal.Dispose();}
            else if(thread.Join(400))signal.Dispose();
        }
#endif
    }

    static class Hotkey {
#if !EDITOR
        [StructLayout(LayoutKind.Sequential)]
        internal struct Keyboard { public ushort key, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]
        struct Mouse { public int x,y; public uint data, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)]
        struct Payload { [FieldOffset(0)] public Keyboard kb; [FieldOffset(0)] public Mouse mouse; }
        [StructLayout(LayoutKind.Sequential)]
        struct Input { public uint type; public Payload payload; }
        [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,Input[] items,int size);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] static extern uint MapVirtualKeyExW(uint key,uint mode,IntPtr layout);
#endif
        static readonly Dictionary<string,Keys> modifiers = new Dictionary<string,Keys>(StringComparer.OrdinalIgnoreCase) {
            {"Ctrl",Keys.LControlKey},{"Alt",Keys.LMenu},{"Shift",Keys.LShiftKey},{"Win",Keys.LWin}
        };
        public static Keys[] Parse(string text) {
            string[] parts = text.Split('+');
            var result = new List<Keys>();
            for(int i=0;i<parts.Length;i++) {
                string name = parts[i].Trim();
                Keys k;
                if (i<parts.Length-1) {
                    if (!modifiers.TryGetValue(name,out k) || result.Contains(k)) return null;
                } else {
                    if (name.Length==1 && Char.IsDigit(name[0])) name="D"+name;
                    if (name.Equals("Esc",StringComparison.OrdinalIgnoreCase)) name="Escape";
                    if (!Enum.GetNames(typeof(Keys)).Contains(name,StringComparer.OrdinalIgnoreCase) ||
                        !Enum.TryParse<Keys>(name,true,out k) || (int)k<8 || (int)k>254 ||
                        new[]{Keys.ControlKey,Keys.LControlKey,Keys.RControlKey,Keys.Menu,Keys.LMenu,Keys.RMenu,
                        Keys.ShiftKey,Keys.LShiftKey,Keys.RShiftKey,Keys.LWin,Keys.RWin}.Contains(k)) return null;
                }
                result.Add(k);
            }
            return result.ToArray();
        }
#if !EDITOR
        internal static Keyboard[] Build(Keys[] keys,bool virtualOnly,IntPtr layout) {
            var packets=new Keyboard[keys.Length*2];
            for(int i=0;i<keys.Length;i++) {
                uint vk=(uint)keys[i];
                uint mapped=MapVirtualKeyExW(vk,4,layout);
                bool media=vk>=166 && vk<=183;
                bool ext=(mapped>>8)==0xe0 || media || vk==91 || (vk>=33 && vk<=40) || vk==45 || vk==46;
                bool scan=!virtualOnly && !media && mapped!=0 && (mapped>>8)!=0xe1 && vk!=19 && vk!=44;
                Keyboard kb=new Keyboard { key=(ushort)(scan?0:vk),scan=(ushort)(mapped&255),
                    flags=(uint)((scan?8:0)|(ext?1:0)) };
                packets[i]=kb; kb.flags|=2; packets[packets.Length-1-i]=kb;
            }
            return packets;
        }
        static int Inject(Keyboard[] packets) {
            var inputs=new Input[packets.Length];
            for(int i=0;i<packets.Length;i++) { inputs[i].type=1; inputs[i].payload.kb=packets[i]; }
            return (int)SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(Input)));
        }
        public static string Send(string text,bool virtualOnly,IntPtr mixer) {
            Keys[] keys=Parse(text);
            if(keys==null) return L.T("Combinazione non valida · ","Invalid shortcut · ")+text;
            var target=GetForegroundWindow(); uint pid;
            var thread=GetWindowThreadProcessId(target,out pid);
            if(target==IntPtr.Zero || thread==0)return L.T("Nessuna finestra attiva.","No active window.");
            Keys last=keys[keys.Length-1];
            bool global=keys.Contains(Keys.LWin) || (last==Keys.Tab && keys.Contains(Keys.LMenu)) || ((int)last>=166 && (int)last<=183) ||
                (last==Keys.Escape && keys.Contains(Keys.LControlKey));
            if(target==mixer && !global) return text+L.T("   ·   MiVol è in primo piano. Seleziona prima l’app destinataria.","   ·   MiVol is in focus. Select the destination app first.");
            var packets=Build(keys,virtualOnly,GetKeyboardLayout(thread));
            if(target!=GetForegroundWindow()) return L.T("Finestra cambiata. Riprova ","Window changed. Retry ")+text+".";
            int sent=Inject(packets);
            if(sent!=packets.Length) {
                int error=Marshal.GetLastWin32Error();
                if(sent>0) Inject(packets.Skip(Math.Max(sent,packets.Length-sent)).ToArray());
                return text+L.T("   ·   Invio incompleto (","   ·   Partial send (")+sent+"/"+packets.Length+", Windows "+error+L.T("). Controlla i privilegi.","). Check permissions.");
            }
            return text+"   ·   "+(global?L.T("Inviato a Windows","Sent to Windows"):L.T("Inviato a ","Sent to ")+Audio.Foreground());
        }
#else
        public static string Send(string text,bool virtualOnly,IntPtr mixer){throw new InvalidOperationException();}
#endif
    }

    static class Startup {
        const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static string Command(string exe) { return "\""+exe+"\" --tray"; }
        public static bool Enabled {
            get {
                using(var k=Registry.CurrentUser.OpenSubKey(Run))
                    return k!=null && string.Equals(k.GetValue("MiVol-Preview09") as string,
                        Command(Application.ExecutablePath),StringComparison.OrdinalIgnoreCase);
            }
            set {
                using (var k=Registry.CurrentUser.CreateSubKey(Run)) {
                    if (value) k.SetValue("MiVol-Preview09",Command(Application.ExecutablePath),RegistryValueKind.String);
                    else k.DeleteValue("MiVol-Preview09",false);
                }
            }
        }
    }
}
