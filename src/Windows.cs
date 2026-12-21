using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiVol {
    class Midi : IDisposable {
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
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        readonly Thread thread;
        volatile bool stopping, reopen;
        public volatile string Port = "";
        public volatile string[] Ports = new string[0];
        public volatile string Status = L.T("Ricerca MIDI…","Scanning MIDI…");
        public volatile bool Online;
        // A blank custom layout stays disconnected. Blank legacy ports auto-detect a Mini.
        public static string CustomPort(string name) {return name==""?"\0":name;}
        public static bool IsMini(string name) {
            return name.ToUpperInvariant().Replace(" ","").Replace("-","").Contains("XTOUCHMINI");
        }
        IntPtr handle;
        public Midi(Action<int> callback) {
            receive = delegate(IntPtr h, int msg, UIntPtr context, UIntPtr data, UIntPtr time) {
                if (msg == 0x3C3 && !stopping) callback((int)data.ToUInt64());
            };
            thread = new Thread(Loop) { IsBackground = true, Name = "MIDI ports" };
        }
        public void Start(string port) { Port = port; thread.Start(); }
        public void Reconnect(string port) { Port = port; reopen = true; signal.Set(); }
        void Close() {
            Online = false;
            if (handle == IntPtr.Zero) return;
            midiInStop(handle); midiInReset(handle); midiInClose(handle); handle = IntPtr.Zero;
        }
        void Loop() {
            string active = null;
            while (!stopping) {
                string desired = Port;
                int count = midiInGetNumDevs(), index = -1;
                var ports = new List<string>();
                string match = null;
                for (int i=0; i<count; i++) {
                    Caps caps;
                    if (midiInGetDevCapsW((UIntPtr)(uint)i,out caps,Marshal.SizeOf(typeof(Caps)))!=0) continue;
                    ports.Add(caps.name);
                    if (index < 0 && (desired == "" ? IsMini(caps.name) : desired == caps.name)) {
                        index=i; match=caps.name;
                    }
                }
                Ports = ports.ToArray();
                if (reopen || active != match) { reopen = false; Close(); }
                active = match;
                if (index<0) Status = count==0 ? L.T("Nessun ingresso MIDI","No MIDI inputs") : L.T("Seleziona ingresso MIDI","Select MIDI input");
                else if (handle==IntPtr.Zero) {
                    int result = midiInOpen(out handle,index,receive,UIntPtr.Zero,0x30000);
                    if (result==0) result=midiInStart(handle);
                    if (result!=0) { Close(); Status=L.T("MIDI non disponibile (","MIDI unavailable (") + result + ")"; }
                    else { Online = true; Status = match; }
                }
                signal.WaitOne(Online ? 6000 : 2500);
            }
            Close();
        }
        public void Dispose() { stopping=true; signal.Set(); if (thread.IsAlive) thread.Join(400); }
    }

    static class Hotkey {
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
    }

    static class Startup {
        const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static string Command(string exe) { return "\""+exe+"\" --tray"; }
        public static bool Enabled {
            get {
                using(var k=Registry.CurrentUser.OpenSubKey(Run))
                    return k!=null && string.Equals(k.GetValue("MiVol-LayoutPreview") as string,
                        Command(Application.ExecutablePath),StringComparison.OrdinalIgnoreCase);
            }
            set {
                using (var k=Registry.CurrentUser.CreateSubKey(Run)) {
                    if (value) k.SetValue("MiVol-LayoutPreview",Command(Application.ExecutablePath),RegistryValueKind.String);
                    else k.DeleteValue("MiVol-LayoutPreview",false);
                }
            }
        }
    }
}
