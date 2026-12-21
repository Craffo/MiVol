using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace MiVol {
    // Characterization of v0.6.1-beta.4, not a specification of correct behavior.
    // No Audio.Refresh, real COM objects, profile files or device access.
    static class OutputChangeTests {
        const float Epsilon = 0.000001f;
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Output = typeof(Audio).GetField("outputId",PrivateInstance);
        static readonly MethodInfo Bind = typeof(Audio).GetMethod("Bind",PrivateInstance);

        static void Require(bool ok,string message) {
            if(!ok) throw new InvalidOperationException("R00: "+message);
        }
        static bool Near(float x,float y) { return Math.Abs(x-y)<=Epsilon; }
        static string Number(float value) { return value.ToString("0.######",CultureInfo.InvariantCulture); }

        sealed class SessionDouble : ChannelVolume, SimpleVolume {
            public readonly string Id;
            readonly StringBuilder writes;
            float[] levels={.30f,.60f};
            int mute;
            public bool Reject;
            public int Attempts;
            public string Levels { get { return Number(levels[0])+"/"+Number(levels[1]); } }

            public SessionDouble(string id,bool muted,StringBuilder trace) {
                Id=id; mute=muted?1:0; writes=trace;
            }
            public void Count(out uint count) { count=2; }
            public void GetAll(uint count,float[] values) { Array.Copy(levels,values,2); }
            public void SetAll(uint count,float[] values,ref Guid context) {
                Require(count==2 && values.Length==2,"stereo write");
                Attempts++;
                writes.AppendFormat("  {0} {1} {2} -> {3}/{4}\n",Reject?"REJECT":"WRITE",
                    Id,Levels,Number(values[0]),Number(values[1]));
                if(Reject) throw new COMException("Synthetic write failure");
                levels=(float[])values.Clone();
            }
            public void GetOne() { throw new NotSupportedException(); }
            public void SetOne() { throw new NotSupportedException(); }
            public void Read(out float value) { value=.8f; }
            public void Muted(out int value) { value=mute; }
            public void Volume(float value,ref Guid context) { throw new InvalidOperationException("App volume write"); }
            public void Mute(int value,ref Guid context) { throw new InvalidOperationException("Mute write"); }
            public void Expect(float left,float right) {
                Require(Near(levels[0],left) && Near(levels[1],right),Id+" observed "+Levels);
            }
        }

        // Two independent snapshots may reference the same still-playing session objects.
        sealed class DeviceDouble {
            readonly string id;
            readonly bool reverse;
            public readonly SessionDouble Live, Muted;
            public DeviceDouble(string name,bool reverseOrder,StringBuilder writes) {
                id=name; reverse=reverseOrder;
                Live=new SessionDouble(name+".live",false,writes);
                Muted=new SessionDouble(name+".muted",true,writes);
            }
            public Audio Snapshot(int count) {
                var audio=new Audio();
                Output.SetValue(audio,id);
                var sessions=new[]{Live,Muted};
                if(reverse) Array.Reverse(sessions,0,count);
                for(int i=0;i<count;i++) {
                    var session=sessions[i];
                    audio.Channels.Add(SoftMaster.Key(id,session.Id),session);
                    Bind.Invoke(audio,new object[]{"app:"+session.Id,session});
                }
                return audio;
            }
            public void CheckMix() {
                using(var audio=Snapshot(2)) {
                    Require(!audio.Read("app:"+Live.Id).Muted && audio.Read("app:"+Muted.Id).Muted,id+" mute");
                }
            }
            public string State { get { return id+"="+Live.Levels+","+Muted.Levels; } }
        }

        enum Case { Same, SameLate, Direct, GapReturn, Late, Partial, Failed, FailedGap }
        sealed class Replay {
            public readonly StringBuilder Events=new StringBuilder();
            public readonly StringBuilder Stages=new StringBuilder();
            readonly bool probe;
            readonly DeviceDouble a,b;
            readonly SoftMaster master=new SoftMaster(null);
            Audio current;

            public Replay(bool reverse,bool probeStages) {
                probe=probeStages;
                a=new DeviceDouble("A",reverse,Events);
                b=new DeviceDouble("B",reverse,Events);
            }
            string State() {
                a.CheckMix(); b.CheckMix();
                return "gain="+Number(master.Gain)+" "+a.State+" "+b.State+
                    " mute=0,1 error="+(!String.IsNullOrEmpty(master.Error)?1:0);
            }
            void Transition(string label,Audio next,bool change,float expectedGain) {
                Events.AppendLine(label+" before "+State());
                try {
                    if(probe) {
                        // Independent method-level replay. Never used as the expected D2 value.
                        if(change) {
                            Stages.AppendLine(label+" Restore.in  "+State());
                            master.Restore(current.Channels);
                            Stages.AppendLine(label+" Restore.out "+State());
                        }
                        Stages.AppendLine(label+" Follow.in   "+State());
                        master.Follow(next.Channels);
                        Stages.AppendLine(label+" Follow.out  "+State());
                    } else {
                        next.TakeOver(current);
                        Require(Object.ReferenceEquals(next.Software,master),label+" master owner");
                    }
                    Events.AppendLine(label+" after  "+State());
                    Require(Near(master.Gain,expectedGain),label+" unexpected gain "+Number(master.Gain));
                } finally {
                    current.Dispose();
                    current=next;
                }
            }
            public void Execute(Case scenario) {
                // A previous 50% fader setting on B, followed by normal exit. 50% is
                // historical, not a second multiplier on the 30/60 baseline.
                using(var previous=b.Snapshot(2)) {
                    previous.Software=new SoftMaster(null);
                    Require(previous.Write("softmaster",.50f,null),"B setup");
                    b.Live.Expect(.15f,.30f); b.Muted.Expect(.15f,.30f);
                    previous.Software.Restore(previous.Channels);
                    b.Live.Expect(.30f,.60f); b.Muted.Expect(.30f,.60f);
                }
                b.Live.Attempts=b.Muted.Attempts=0;
                current=a.Snapshot(scenario==Case.SameLate?1:2);
                try {
                    current.Software=master;
                    Require(current.Write("softmaster",.20f,null) && Near(master.Gain,.20f),"A setup");
                    a.Live.Expect(.06f,.12f);
                    if(scenario!=Case.SameLate) a.Muted.Expect(.06f,.12f);
                    a.Live.Attempts=a.Muted.Attempts=0;
                    if(scenario==Case.Same || scenario==Case.SameLate) {
                        Transition("A>A",a.Snapshot(2),false,.20f);
                        a.Live.Expect(.06f,.12f); a.Muted.Expect(.06f,.12f);
                        Require(a.Live.Attempts==0 && a.Muted.Attempts==(scenario==Case.Same?0:1),"same endpoint writes");
                        return;
                    }

                    bool failed=scenario==Case.Failed || scenario==Case.FailedGap;
                    bool gap=scenario==Case.GapReturn || scenario==Case.FailedGap;
                    a.Live.Reject=failed;
                    a.Muted.Reject=failed || scenario==Case.Partial;
                    if(gap) {
                        Transition("A>none",new Audio(),true,failed ? .20f : 1f);
                        if(failed) Require(String.IsNullOrEmpty(master.Error),"empty Follow cleared the restore error");
                        Transition("none>B",b.Snapshot(2),true,1f);
                    } else {
                        Transition("A>B",b.Snapshot(scenario==Case.Late ? 0 : 2),true,failed ? .20f : 1f);
                        if(scenario==Case.Late) Transition("B>B+sessions",b.Snapshot(2),false,1f);
                    }
                    Require(a.Live.Attempts==1 && a.Muted.Attempts==1,"restore attempts on A");
                    if(a.Live.Reject) a.Live.Expect(.06f,.12f); else a.Live.Expect(.30f,.60f);
                    if(a.Muted.Reject) a.Muted.Expect(.06f,.12f); else a.Muted.Expect(.30f,.60f);
                    if(scenario==Case.Failed) {
                        b.Live.Expect(.06f,.12f); b.Muted.Expect(.06f,.12f);
                        Require(b.Live.Attempts==1 && b.Muted.Attempts==1,"follow writes on B");
                        Require(String.IsNullOrEmpty(master.Error),"successful Follow cleared the restore error");
                    } else {
                        b.Live.Expect(.30f,.60f); b.Muted.Expect(.30f,.60f);
                        Require(b.Live.Attempts==0 && b.Muted.Attempts==0,"unexpected write on B");
                    }
                    if(scenario==Case.Partial) Require(!String.IsNullOrEmpty(master.Error),"missing partial error");
                    if(scenario==Case.GapReturn) {
                        Transition("B>A",a.Snapshot(2),true,1f);
                        a.Live.Expect(.30f,.60f); a.Muted.Expect(.30f,.60f);
                    }
                } finally { current.Dispose(); }
            }
            public bool RetainedGain { get { return Near(master.Gain,.20f); } }
        }

        public static void Run() {
            Console.WriteLine("R00 Beta 4 characterization. D2 target: gain=0.2 stereo=0.06/0.12 mute=0,1");
            int cycles=0, lost=0;
            foreach(Case scenario in Enum.GetValues(typeof(Case))) foreach(bool reverse in new[]{false,true}) {
                string reference=null;
                for(int i=0;i<10;i++) {
                    var actual=new Replay(reverse,false);
                    var probe=new Replay(reverse,true);
                    actual.Execute(scenario);
                    probe.Execute(scenario);
                    Require(actual.Events.ToString()==probe.Events.ToString(),scenario+" stage mismatch");
                    string trace=actual.Events.ToString()+probe.Stages.ToString();
                    if(i==0) reference=trace;
                    Require(trace==reference,scenario+" nondeterministic trace");
                    if(!actual.RetainedGain) lost++;
                    cycles++;
                }
                Console.WriteLine("\n{0} order={1} x10 identical",scenario,reverse?"muted-first":"live-first");
                Console.Write(reference);
            }
            Console.WriteLine("OK - {0} TakeOver replays matched method probes. D2 gain lost in {1} synthetic cases.",cycles,lost);
        }
    }
}
