using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace MiVol {
    public class Cue {
        public string App="";
        public int Trigger, Effect=1;
        public string Describe(Lighting cfg) { return App+".exe    /    "+Lighting.Triggers[Trigger]+"    /    "+cfg.Title(Effect); }
    }
    public class Lighting {
        public const int PatternCount=7;
        static readonly string[] Italian={"Mixer","Onda","Respiro","Scanner","Orbita","Cascata","Buio"};
        static readonly string[] English={"Mixer","Wave","Breathe","Scanner","Orbit","Waterfall","Blackout"};
        public static string[] Patterns { get { return L.English?English:Italian; } }
        public static string[] Triggers { get { return new[]{L.T("In primo piano","Foreground"),L.T("In esecuzione","Running"),L.T("All’avvio · 8 s","On launch · 8 s")}; } }
        public bool Enabled=true, Instant=false, AnimateKeys=true, DarkMuted=false;
        public int Idle=1, Seconds=60, Speed=100, Style=0, Mute=0;
        public int RestSeconds=0;
        public int IdleEffect(long elapsed,int activeRule) {
            if(elapsed<5000)return 0;
            if(activeRule>=0)return activeRule;
            if(Idle==0 || elapsed<Seconds*1000L)return 0;
            if(RestSeconds>0 && elapsed>=(Seconds+RestSeconds)*1000L)return 6;
            return Idle;
        }
        public static string TimeLeft(long ms) {
            long seconds=(Math.Max(0,ms)+999)/1000;
            return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
        }
        public List<Cue> Rules=new List<Cue>();
        public List<LedSequence> Sequences=new List<LedSequence>();
        public string[] Titles() { return Patterns.Concat(Sequences.Select(s=>s.Name)).ToArray(); }
        public string Title(int index) { return index<PatternCount?Patterns[index]:Sequences[index-PatternCount].Name; }
        public LedSequence Sequence(int index) { return index<PatternCount?null:Sequences[index-PatternCount]; }
        public void RemoveSequence(int n) {
            int index=PatternCount+n;
            Sequences.RemoveAt(n);
            if(Idle==index) Idle=0; else if(Idle>index) Idle--;
            foreach(var cue in Rules) {
                if(cue.Effect==index) cue.Effect=0; else if(cue.Effect>index) cue.Effect--;
            }
        }
        public void Validate() {
            if(Sequences==null || Sequences.Count>48 || Sequences.Any(x=>x==null))
                throw new System.IO.InvalidDataException(L.T("Libreria LED non valida.","Invalid LED library."));
            foreach(var seq in Sequences)seq.Validate();
            int total=PatternCount+Sequences.Count;
            if(Idle<0 || Idle>=total || Speed<25 || Speed>200 || Seconds<5 || Seconds>3600 || RestSeconds<0 || RestSeconds>86400 ||
               Style<0 || Style>1 || Mute<0 || Mute>2 || Rules==null || Rules.Count>64 ||
               Rules.Any(r=>r==null || String.IsNullOrWhiteSpace(r.App) || r.Effect<0 || r.Effect>=total ||
                   r.Trigger<0 || r.Trigger>=Triggers.Length))
                throw new System.IO.InvalidDataException(L.T("Impostazioni LED non valide.","Invalid LED settings."));
        }
    }

    class Triggers {
        readonly Dictionary<string,int> previous=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,long> until=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        public int Select(Lighting settings,string focus,Dictionary<string,int> running,long ms) {
            int result=-1;
            foreach(var r in settings.Rules) {
                int id,old; long expires;
                bool active=running.TryGetValue(r.App,out id);
                if(r.Trigger==2 && previous.TryGetValue(r.App,out old) && active && old!=id) until[r.App]=ms+8000;
                bool match=r.Trigger==0 ? String.Equals(focus,r.App,StringComparison.OrdinalIgnoreCase) :
                    r.Trigger==1 ? active : active && until.TryGetValue(r.App,out expires) && ms<expires;
                if(match && result<0) result=r.Effect;
            }
            foreach(var r in settings.Rules) {
                int id; running.TryGetValue(r.App,out id); previous[r.App]=id;
            }
            return result;
        }
        public int Poll(Lighting settings,long ms) {
            if(settings.Rules.Count==0) return -1;
            var running=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            if(settings.Rules.Any(r=>r.Trigger!=0)) {
                foreach(Process p in Process.GetProcesses()) {
                    try {
                        int old; string name=p.ProcessName;
                        if(!running.TryGetValue(name,out old) || p.Id<old) running[name]=p.Id;
                    } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
                    finally { p.Dispose(); }
                }
            }
            return Select(settings,Audio.Foreground(),running,ms);
        }
    }

    // One immutable snapshot is shared with the writer. Animations never query Core Audio.
    class LedFrame {
        public readonly int[] Values=new int[26];
        public readonly bool[] Protected=new bool[16];
        public int Effect,Speed;
        public bool AnimateKeys;
        public LedSequence Sequence;
        // A running animation owns its clock. Wake the writer only on actual changes.
        public bool SameOutput(LedFrame other) {
            if(other==null || Sequence!=null || other.Sequence!=null ||
                Effect!=other.Effect || Speed!=other.Speed || AnimateKeys!=other.AnimateKeys)return false;
            for(int i=0;i<Values.Length;i++)if(Values[i]!=other.Values[i])return false;
            for(int i=0;i<Protected.Length;i++)if(Protected[i]!=other.Protected[i])return false;
            return true;
        }
        public static int Ring(Level l,int style,bool darkMuted) {
            if(l==null || l.Value<=0 || (l.Muted && darkMuted) || style==3) return 0;
            int n=Math.Min(11,Math.Max(1,(int)Math.Round(11*l.Value)));
            return (style==2?0:32)+n;
        }
        public static LedFrame Build(Profile p,int bank,Level[] levels,Func<string,Level> read,Lighting s,int effect) {
            var f=new LedFrame { Effect=effect,Speed=s.Speed,AnimateKeys=s.AnimateKeys,Sequence=s.Sequence(effect) };
            for(int i=0;i<8;i++) {
                int ix=p.Match("CC:11:"+(1+10*bank+i));
                if(ix<0 || !Profile.IsDial(ix)) continue;
                Binding b=p.Slots[ix];
                var l=ix/33==bank ? levels[ix%33] : read(b.Target);
                f.Values[i]=Ring(l,b.Ring==0?s.Style+1:b.Ring,s.DarkMuted);
            }
            for(int i=0;i<16;i++) {
                int ix=p.Match("Note:11:"+(8+bank*24+i));
                if(ix<0) continue;
                Binding b=p.Slots[ix];
                string target=b.Target;
                int channel=-1;
                if(target.StartsWith("channel:")) channel=target[8]-'0';
                else if(target.StartsWith("mute:")) target=target.Substring(5);
                else target="";
                if(b.Lamp==1) { f.Protected[i]=true; continue; }
                if(b.Lamp>=2 && b.Lamp<=10) channel=b.Lamp-2;
                if(b.Lamp==11 || b.Lamp==12) { target=b.Lamp==11?"mic":"master"; channel=-1; }
                if(channel<0 && target=="") continue;
                f.Protected[i]=true;
                Level level=channel<0 ? read(target) : ix/33==bank ? levels[channel] : read(p.Slots[ix/33*33+channel].Target);
                if(level!=null && (s.Mute==1?!level.Muted:level.Muted)) f.Values[8+i]=s.Mute==2?1:127;
            }
            f.Values[24+bank]=127;
            return f;
        }
        public static int Message(int i,int value) {
            if(i<0 || i>=26 || value<0 || value>127) throw new ArgumentOutOfRangeException();
            return (i<8?0xb0:0x90) | ((i<8?48+i:i<24?Packet.Pads[i-8]:84+i-24)<<8) | (value<<16);
        }
        public int Render(long elapsed,int[] output) {
            Array.Copy(Values,output,26);
            if(Sequence!=null) {
                int delay;
                int step=Sequence.At(elapsed,out delay);
                if(step>=0) Sequence.Frames[step].Apply(output,Protected,Sequence.Protect);
                return delay;
            }
            if(Effect==0) return Timeout.Infinite;
            double t=elapsed*Speed/100000.0;
            double scan=3.5-3.5*Math.Cos(t*1.65);
            for(int i=0;i<8;i++) {
                double phase=t*2-i*.78;
                double amount=Effect==1?.5+.5*Math.Sin(phase):
                    Effect==2?.5-.5*Math.Cos(t*1.8):
                    Effect==3?Math.Max(0,1-Math.Abs(scan-i)*.65):
                    Effect==4?.5+.5*Math.Sin(phase*1.4):
                    Effect==5?Math.Pow(1-((t*.48+(8-i)*.125)%1),2):0;
                int steps=(int)Math.Round(amount*11);
                output[i]=steps==0?0:steps+(Effect==4?0:32);
                if(!AnimateKeys) continue;
                for(int row=0;row<2;row++) {
                    int pad=i+row*8;
                    if(!Protected[pad]) output[8+pad]=amount>(row==0?.78:.44)?127:0;
                }
            }
            return Effect==6?Timeout.Infinite:60;
        }
    }

    sealed class LedOutput : IDisposable {
#if EDITOR
        public bool Connected;
        public string Status=L.T("In attesa di MC","Waiting for MC");
        public void Publish(string name,LedFrame next){if(next!=null)throw new InvalidOperationException();}
        public void Reset(){Connected=false;}
        public void Dispose(){}
#else
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Caps {
            public ushort mid,pid; public uint version;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
            public ushort type,voices,notes,mask; public uint support;
        }
        [DllImport("winmm.dll")] static extern int midiOutGetNumDevs();
        [DllImport("winmm.dll")] static extern int midiOutGetDevCapsW(UIntPtr id,out Caps caps,int size);
        [DllImport("winmm.dll")] static extern int midiOutOpen(out IntPtr h,int id,IntPtr callback,IntPtr instance,int flags);
        [DllImport("winmm.dll")] static extern int midiOutShortMsg(IntPtr h,int value);
        [DllImport("winmm.dll")] static extern int midiOutClose(IntPtr h);
        volatile LedFrame frame;
        volatile string port="";
        volatile bool stop,reopen;
        readonly AutoResetEvent changed=new AutoResetEvent(false);
        Thread thread;
        IntPtr handle;
        readonly int[] sent=new int[26];
        public volatile bool Connected;
        public volatile string Status=L.T("In attesa di MC","Waiting for MC");
        public void Publish(string name,LedFrame next) {
            if(thread==null && next==null) return;
            if(thread==null) {
                thread=new Thread(Loop) {IsBackground=true,Name="X-TOUCH feedback"};
                thread.Start();
            }
            if(port==name && next!=null && next.SameOutput(frame))return;
            if(port!=name) reopen=true;
            port=name; frame=next; changed.Set();
        }
        public void Reset() { if(stop)return; reopen=true; changed.Set(); }
        bool Open(string name) {
            if(!Midi.IsMini(name)) return false;
            var names=new string[midiOutGetNumDevs()];
            for(int i=0;i<names.Length;i++) {
                Caps c;
                if(midiOutGetDevCapsW((UIntPtr)(uint)i,out c,Marshal.SizeOf(typeof(Caps)))==0)names[i]=c.name;
            }
            int index=Midi.Resolve(name,names);
            if(index<0) {
                Status=index==Midi.Ambiguous?L.T("Uscite omonime","Duplicate outputs"):L.T("Uscita non trovata","Output missing");
                return false;
            }
            int result=midiOutOpen(out handle,index,IntPtr.Zero,IntPtr.Zero,0);
            if(result!=0) { handle=IntPtr.Zero; Status=L.T("Porta occupata · ","Port busy · ")+result; return false; }
            Caps opened;
            if(midiOutGetDevCapsW((UIntPtr)(ulong)handle.ToInt64(),out opened,Marshal.SizeOf(typeof(Caps)))!=0 ||
                !String.Equals(name,opened.name,StringComparison.OrdinalIgnoreCase)) {
                midiOutClose(handle);handle=IntPtr.Zero;
                Status=L.T("Uscita cambiata","Output changed");return false;
            }
            for(int n=0;n<26;n++)sent[n]=-1;
            Connected=true;Status=L.T("Collegati","Connected");return true;
        }
        void Close() {
            Connected=false;
            if(handle==IntPtr.Zero) return;
            for(int i=0;i<26;i++) if(sent[i]>0) midiOutShortMsg(handle,LedFrame.Message(i,0));
            midiOutClose(handle); handle=IntPtr.Zero;
        }
        void Loop() {
            var watch=Stopwatch.StartNew();
            int effect=-1; long retry=0;
            LedSequence sequence=null;
            var values=new int[26];
            try {
                while(!stop) {
                    var current=frame;
                    if(reopen || current==null) { reopen=false; Close(); retry=0; }
                    if(current==null) { Status=L.T("In attesa","Waiting"); changed.WaitOne(); continue; }
                    long now=watch.ElapsedMilliseconds;
                    if(handle==IntPtr.Zero && (now<retry || !Open(port))) {
                        if(now>=retry) retry=now+3000;
                        changed.WaitOne(1000); continue;
                    }
                    if(current.Effect!=effect || current.Sequence!=sequence) {
                        effect=current.Effect; sequence=current.Sequence; watch.Restart(); retry=0;
                    }
                    long start=watch.ElapsedMilliseconds;
                    int delay=current.Render(start,values);
                    for(int i=0;i<26;i++) {
                        if(values[i]==sent[i]) continue;
                        int err=midiOutShortMsg(handle,LedFrame.Message(i,values[i]));
                        if(err!=0) { Status=L.T("Errore MIDI · ","MIDI error · ")+err; Close(); retry=watch.ElapsedMilliseconds+2500; break; }
                        sent[i]=values[i];
                    }
                    changed.WaitOne(handle==IntPtr.Zero?500:delay<0?Timeout.Infinite:Math.Max(1,delay-(int)(watch.ElapsedMilliseconds-start)));
                }
            } finally { Close(); }
        }
        public void Dispose() {
            stop=true; changed.Set();
            if(thread==null || thread.Join(600)) changed.Dispose();
        }
#endif
    }
}
