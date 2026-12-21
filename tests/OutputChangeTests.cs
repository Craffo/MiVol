using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace MiVol {
    // D2 regression: the fader follows the user, not the lifetime of an endpoint.
    // No Audio.Refresh, real COM objects, profile files or device access.
    static partial class OutputChangeTests {
        const float Epsilon = 0.000001f;
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Output = typeof(Audio).GetField("outputId",PrivateInstance);
        static readonly MethodInfo Bind = typeof(Audio).GetMethod("Bind",PrivateInstance);

        static void Require(bool ok,string message) {
            if(!ok) throw new InvalidOperationException("Output handover: "+message);
        }
        static bool Near(float x,float y) { return Math.Abs(x-y)<=Epsilon; }
        static string Number(float value) { return value.ToString("0.######",CultureInfo.InvariantCulture); }

        sealed class SessionDouble : ChannelVolume, SimpleVolume {
            public readonly string Id;
            readonly StringBuilder writes;
            float[] levels={.30f,.60f};
            int mute;
            public bool Reject;
            public bool FailVerification;
            public bool EditAfterRead;
            bool unreadable;
            public int Attempts;
            public void External(float left,float right) { levels=new[]{left,right}; }
            public string Levels { get { return Number(levels[0])+"/"+Number(levels[1]); } }

            public SessionDouble(string id,bool muted,StringBuilder trace) {
                Id=id; mute=muted?1:0; writes=trace;
            }
            public void Count(out uint count) { count=2; }
            public void GetAll(uint count,float[] values) {
                if(unreadable) { unreadable=false; throw new COMException("Synthetic readback failure"); }
                Array.Copy(levels,values,2);
                if(EditAfterRead) { EditAfterRead=false; External(.15f,.4f); }
            }
            public void SetAll(uint count,float[] values,ref Guid context) {
                Require(count==2 && values.Length==2,"stereo write");
                Attempts++;
                if(writes!=null) writes.AppendFormat("  {0} {1} {2} -> {3}/{4}\n",Reject?"REJECT":"WRITE",
                    Id,Levels,Number(values[0]),Number(values[1]));
                if(Reject) throw new COMException("Synthetic write failure");
                levels=(float[])values.Clone();
                unreadable=FailVerification;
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
                    audio.Channels.Add(SoftMaster.SessionKey(id,session.Id,session.Id+".instance"),session);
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

        // Old snapshots are deliberately left readable and writable. Even a failed
        // handover must never send a restoring write to an output still playing.
        static void Handover(Audio old,Audio next,float gain,string label) {
            next.TakeOver(old);
            Require(Object.ReferenceEquals(next.Software,old.Software),label+" master owner");
            Require(Near(next.Software.Gain,gain),label+" expected gain "+Number(gain)+", got "+Number(next.Software.Gain));
            old.Dispose();
        }
        static void Replay(Case scenario,bool reverse,StringBuilder trace) {
            var a=new DeviceDouble("A",reverse,trace);
            var b=new DeviceDouble("B",reverse,trace);
            using(var previous=b.Snapshot(2)) {
                previous.Software=new SoftMaster(null);
                Require(previous.Write("softmaster",.50f,null),"B setup");
                b.Live.Expect(.15f,.30f); b.Muted.Expect(.15f,.30f);
                previous.Software.Restore(previous.Channels);
                b.Live.Expect(.30f,.60f); b.Muted.Expect(.30f,.60f);
            }
            b.Live.Attempts=b.Muted.Attempts=0;
            var old=a.Snapshot(scenario==Case.SameLate?1:2);
            old.Software=new SoftMaster(null);
            Require(old.Write("softmaster",.20f,null),"A setup");
            a.Live.Expect(.06f,.12f);
            if(scenario!=Case.SameLate) a.Muted.Expect(.06f,.12f);
            a.Live.Attempts=a.Muted.Attempts=0;
            if(trace!=null) trace.AppendLine("  --- switch ---");
            if(scenario==Case.Same || scenario==Case.SameLate) {
                using(var again=a.Snapshot(2)) Handover(old,again,.20f,"A>A");
                Require(a.Muted.Attempts==(scenario==Case.Same?0:1),"same endpoint writes");
            } else {
                a.Live.Reject=scenario==Case.Failed || scenario==Case.FailedGap;
                a.Muted.Reject=a.Live.Reject || scenario==Case.Partial;
                if(scenario==Case.GapReturn || scenario==Case.FailedGap) {
                    var gap=new Audio();
                    Handover(old,gap,.20f,"A>none");
                    old=gap;
                }
                if(scenario==Case.Late) {
                    var early=b.Snapshot(0);
                    Handover(old,early,.20f,"A>B empty");
                    old=early;
                }
                using(var current=b.Snapshot(2)) {
                    Handover(old,current,.20f,"to B");
                    b.Live.Expect(.06f,.12f); b.Muted.Expect(.06f,.12f);
                    Require(b.Live.Attempts==1 && b.Muted.Attempts==1,"one write per arriving session");
                    if(scenario==Case.GapReturn)
                        using(var back=a.Snapshot(2)) Handover(current,back,.20f,"B>A");
                }
                Require(a.Muted.Attempts==0,"write to old muted session");
            }
            a.Live.Expect(.06f,.12f); a.Muted.Expect(.06f,.12f);
            Require(a.Live.Attempts==0,"write to old live session");
            a.CheckMix(); b.CheckMix();
            if(trace!=null) trace.AppendLine("  "+a.State+" "+b.State+" mute=0,1");
        }

        static void PartialArrival(bool reverse) {
            var a=new DeviceDouble("A",reverse,null);
            var b=new DeviceDouble("B",reverse,null);
            var old=a.Snapshot(2); old.Software=new SoftMaster(null);
            Require(old.Write("softmaster",.20f,null),"partial setup");
            b.Muted.Reject=true;
            var arrived=b.Snapshot(2);
            Handover(old,arrived,.20f,"partial arrival");
            Require(arrived.Software.Applied==1 && !String.IsNullOrEmpty(arrived.Software.Error),"partial status");
            b.Live.Expect(.06f,.12f); b.Muted.Expect(.30f,.60f);
            b.Muted.Reject=false;
            using(var retry=b.Snapshot(2)) {
                Handover(arrived,retry,.20f,"retry");
                Require(retry.Software.Applied==2 && String.IsNullOrEmpty(retry.Software.Error),"retry status");
                b.Live.Expect(.06f,.12f); b.Muted.Expect(.06f,.12f);
                Require(b.Live.Attempts==1 && b.Muted.Attempts==2,"only failed writes retried");
                b.CheckMix();
            }
        }

        static void Fader(int bank,int value) {
            var p=Profile.Factory(false);
            var packet=Packet.Decode(0xe8+(value<<16),true,bank);
            int index=p.Match(packet.Input);
            Require(index==8+33*bank,"MC fader layer");
            var binding=p.Slots[index];
            binding.Target="softmaster";
            var a=new DeviceDouble("A",false,null);
            var b=new DeviceDouble("B",false,null);
            var old=a.Snapshot(2); old.Software=new SoftMaster(null);
            var gain=new Pickup().Move(packet.Value,1,binding.Mode,binding.Target);
            Require(gain.HasValue && old.Write(binding.Target,gain.Value,null),"mapped fader");
            using(var next=b.Snapshot(2)) {
                Handover(old,next,value/127f,"MC fader");
                b.Live.Expect(.3f*value/127,.6f*value/127);
                b.Muted.Expect(.3f*value/127,.6f*value/127);
                a.CheckMix(); b.CheckMix();
            }
        }

        static void MoveWhileDisconnected() {
            var a=new DeviceDouble("A",false,null);
            var old=a.Snapshot(2); old.Software=new SoftMaster(null);
            Require(old.Write("softmaster",.2f,null),"gap setup");
            var gap=new Audio();
            Handover(old,gap,.2f,"gap");
            Require(Near(gap.Read("softmaster").Value,.2f),"show gain without endpoint");
            Require(gap.Write("softmaster",.1f,null),"retain new intent during gap");
            var back=a.Snapshot(2);
            Handover(gap,back,.1f,"gap return");
            a.Live.Expect(.03f,.06f);
            var secondGap=new Audio();
            Handover(back,secondGap,.1f,"second gap");
            Require(secondGap.Write("softmaster",1f,null),"release in gap");
            using(var restored=a.Snapshot(2)) {
                Handover(secondGap,restored,1f,"restore on explicit 100%");
                a.Live.Expect(.3f,.6f); a.Muted.Expect(.3f,.6f);
            }
        }

        public static void Run(bool verbose) {
            int cycles=0;
            foreach(Case scenario in Enum.GetValues(typeof(Case))) foreach(bool reverse in new[]{false,true}) {
                string reference=null;
                for(int i=0;i<10;i++) {
                    var trace=new StringBuilder();
                    Replay(scenario,reverse,trace);
                    if(i==0) reference=trace.ToString();
                    Require(trace.ToString()==reference,scenario+" nondeterministic trace");
                    cycles++;
                }
                if(verbose) Console.WriteLine("{0} order={1} x10 identical\n{2}",scenario,reverse?"muted-first":"live-first",reference);
            }
            PartialArrival(false); PartialArrival(true);
            MoveWhileDisconnected();
            MultichannelSweep();
            for(int bank=0;bank<2;bank++)
                foreach(int value in new[]{0,1,25,26,64,126,127}) Fader(bank,value);
            Console.WriteLine("OK - {0} output handovers, D2 gain retained. Both layers, partial writes and offline fader passed.",cycles);
        }
    }
}
