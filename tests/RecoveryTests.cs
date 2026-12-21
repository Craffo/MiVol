using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiVol {
    static partial class OutputChangeTests {
        static Dictionary<string,ChannelVolume> One(string key,SessionDouble channel) {
            return new Dictionary<string,ChannelVolume>{{key,channel}};
        }
        static void Restart(string file,int iteration) {
            string key=SoftMaster.SessionKey("headphones","music","run"+iteration);
            var active=new SessionDouble("active",false,null);
            var first=new SoftMaster(file);
            var before=One(key,active);
            Require(first.Set(before,.2f),"first fader");
            first.Follow(before); first.SavePending();
            active.Expect(.06f,.12f);
            Require(File.Exists(file),"interrupted run has no file");
            var resumed=new SoftMaster(file);
            var after=One(SoftMaster.SessionKey("headphones","music","run"+(iteration+1)),active);
            if(iteration%2==0) {
                var empty=new Dictionary<string,ChannelVolume>();
                resumed.Resume(empty); resumed.Follow(empty);
            }
            resumed.Resume(after); resumed.Follow(after);
            Require(Near(resumed.Gain,.2f),"gain after delayed recovery");
            Require(active.Attempts==1,"double attenuation on return");
            active.Expect(.06f,.12f);
            Require(resumed.Set(after,.4f),"move after restart");
            active.Expect(.12f,.24f);
            resumed.Restore(after);
            active.Expect(.3f,.6f);
            Require(!File.Exists(file),"journal survived full verified cleanup");
        }
        static void OrderAndConflict(string file) {
            var a=new SessionDouble("a",false,null);
            var b=new SessionDouble("b",true,null);
            b.External(.8f,.2f);
            string first=SoftMaster.SessionKey("speaker","player","one");
            string second=SoftMaster.SessionKey("speaker","player","two");
            var channels=One(first,a); channels.Add(second,b);
            var owner=new SoftMaster(file);
            Require(owner.Set(channels,.25f),"concurrent channels");
            owner.Follow(channels); owner.SavePending();
            var reverse=One(second,b); reverse.Add(first,a);
            owner=new SoftMaster(file);
            owner.Resume(reverse); owner.Follow(reverse);
            a.Expect(.075f,.15f); b.Expect(.2f,.05f);
            Require(a.Attempts==1 && b.Attempts==1,"instance order matters");
            // Another application independently edits one channel pair.
            b.External(.04f,.09f);
            owner.Follow(reverse);
            Require(owner.Applied==1 && !String.IsNullOrEmpty(owner.Error),"external change not reported");
            Require(owner.Set(reverse,.5f),"unrelated session blocked");
            a.Expect(.15f,.30f); b.Expect(.04f,.09f);
            owner.Restore(reverse);
            a.Expect(.3f,.6f); b.Expect(.04f,.09f);
            Require(File.Exists(file) && b.Attempts==1,"unresolved baseline overwritten");
            var again=new SoftMaster(file);
            again.Resume(reverse); again.Follow(reverse);
            again.Restore(reverse);
            Require(File.Exists(file),"unresolved recovery discarded after reboot");
            b.Expect(.04f,.09f);
        }
        static void ChangedInstance(string file) {
            var a=new SessionDouble("one",false,null);
            var b=new SessionDouble("two",false,null);
            var old=One(SoftMaster.SessionKey("out","app","1"),a);
            old.Add(SoftMaster.SessionKey("out","app","2"),b);
            var owner=new SoftMaster(file);
            Require(owner.Set(old,.3f),"same app setup");
            owner.Follow(old); owner.SavePending();
            var after=One(SoftMaster.SessionKey("out","app","3"),a);
            var recovered=new SoftMaster(file);
            recovered.Resume(after); recovered.Follow(after);
            Require(!String.IsNullOrEmpty(recovered.Error) && recovered.Applied==0,"ambiguous replacement accepted");
            Require(a.Attempts==1 && b.Attempts==1 && File.Exists(file),"ambiguous state changed");
        }
        static void Legacy(string file,bool conflict) {
            var a=new SessionDouble("a",false,null);
            var b=new SessionDouble("b",true,null);
            a.External(.06f,.12f);
            b.External(conflict ? .09f : .06f,conflict ? .18f : .12f);
            var baseline=new[]{.3f,.6f};
            string json=new JavaScriptSerializer().Serialize(new Dictionary<string,float[]> {
                {SoftMaster.Key("A","a"),baseline}, {SoftMaster.Key("A","b"),baseline}
            });
            File.WriteAllText(file,json);
            var channels=One(SoftMaster.SessionKey("A","a","I"),a);
            channels.Add(SoftMaster.SessionKey("A","b","II"),b);
            var recovered=new SoftMaster(file);
            var empty=new Dictionary<string,ChannelVolume>();
            recovered.Resume(empty); recovered.Follow(empty);
            recovered.Resume(channels); recovered.Follow(channels);
            Require(a.Attempts+b.Attempts==0,"legacy replay rewrote levels");
            if(conflict) {
                Require(!String.IsNullOrEmpty(recovered.Error),"legacy disagreement hidden");
                Require(!recovered.Set(channels,.9f),"ambiguous legacy baselines overwritten");
                recovered.Restore(channels);
                Require(File.ReadAllText(file)==json && a.Attempts+b.Attempts==0,"legacy mismatch overwritten");
            } else {
                Require(Near(recovered.Gain,.2f),"late v1 resume");
                Require(File.ReadAllText(file+".v1.bak")==json,"missing v1 backup");
                recovered.Restore(channels);
                a.Expect(.3f,.6f); b.Expect(.3f,.6f);
            }
        }
        static void ReadbackFailure(string file) {
            var live=new SessionDouble("readback",false,null);
            var group=One("readback",live);
            var master=new SoftMaster(file);
            Require(master.Set(group,.8f),"initial level");
            live.FailVerification=true;
            Require(!master.Set(group,.2f),"missing readback reported success");
            live.FailVerification=false;
            master.Follow(group);
            Require(master.Applied==1 && live.Attempts==2,"retry of a delivered write");
            master.Restore(group);
            live.Expect(.3f,.6f);
        }
        static void ConcurrentEdit(string file) {
            var live=new SessionDouble("edit",false,null){EditAfterRead=true};
            var group=One("edit",live);
            var owner=new SoftMaster(file);
            Require(!owner.Set(group,.8f),"concurrent edit accepted");
            owner.Follow(group); owner.Restore(group);
            live.Expect(.15f,.4f);
            Require(live.Attempts==0 && File.Exists(file),"concurrent edit lost");
        }
        static void InterruptedSave(string file) {
            var live=new SessionDouble("save",false,null);
            var group=One("save",live);
            var master=new SoftMaster(file);
            Directory.CreateDirectory(file+".tmp");
            try {
                Require(!master.Set(group,.25f),"unwritable recovery file accepted");
                Require(live.Attempts==0,"write without saved baseline");
            } finally { Directory.Delete(file+".tmp"); }
            master.Follow(group); master.SavePending();
            live.Expect(.075f,.15f);
            Require(File.Exists(file) && live.Attempts==1,"failed to resume after I/O error");
            string before=File.ReadAllText(file);
            for(int i=1;i<=80;i++)Require(master.Set(group,i/100f),"fast movement");
            Require(before==File.ReadAllText(file),"journal changed in the fader hot path");
            // Simulate process loss before the next checkpoint. Never guess whether
            // a mismatch is an external edit or an uncommitted fader movement.
            int writes=live.Attempts;
            var recovered=new SoftMaster(file);
            recovered.Resume(group); recovered.Follow(group);
            Require(live.Attempts==writes && !String.IsNullOrEmpty(recovered.Error),"stale data reapplied");
            live.Expect(.24f,.48f);
        }
        static void PassiveStartup(string file) {
            var endpoint=new DeviceDouble("music",false,null);
            using(var old=endpoint.Snapshot(2)) {
                old.Software=new SoftMaster(file);
                Require(old.Write("softmaster",.2f,null),"passive setup");
            }
            var other=new DeviceDouble("other",false,null);
            using(var initial=new Audio())
            using(var passive=other.Snapshot(2))
            using(var active=other.Snapshot(2)) {
                initial.Software=new SoftMaster(file);
                passive.TakeOver(initial,false);
                Require(other.Live.Attempts==0 && Near(passive.Software.Gain,1),"passive startup applied gain");
                active.TakeOver(passive,true); active.Software.SavePending();
                other.Live.Expect(.06f,.12f);
                Require(other.Live.Attempts==1 && other.Muted.Attempts==1,"late activation");
            }
        }
        static void NoDeviceAndSilent(string file) {
            var empty=new Dictionary<string,ChannelVolume>();
            var owner=new SoftMaster(file);
            Require(owner.Set(empty,0),"offline silence");
            owner.Follow(empty); owner.SavePending();
            var next=new SoftMaster(file);
            next.Resume(empty);
            var a=new SessionDouble("new",false,null);
            var arrived=One(SoftMaster.SessionKey("B","new","first"),a);
            next.Resume(arrived); next.Follow(arrived);
            a.Expect(0,0);
            next.Restore(arrived);
            a.Expect(.3f,.6f);
        }
        static void InvalidData(string file) {
            var a=new SessionDouble("test",false,null);
            var group=One("test",a);
            foreach(string json in new[]{"{","null","{\"Version\":77}","{\"test\":[-1,2]}",
                "{\"Version\":2,\"Gain\":8,\"Entries\":{}}","{\"Version\":2,\"Gain\":0.3,\"Entries\":{\"x\":{}}}"}) {
                File.WriteAllText(file,json);
                var broken=new SoftMaster(file);
                broken.Resume(group); broken.Follow(group);
                Require(!broken.Set(group,.2f) && !String.IsNullOrEmpty(broken.Error),"unsafe invalid journal");
                broken.Restore(group);
                Require(a.Attempts==0 && File.ReadAllText(file)==json,"corrupt file overwritten");
            }
        }
        static void SilenceBoundary(string file) {
            var quiet=new SessionDouble("quiet",false,null);
            quiet.External(.00004f,.00008f);
            var pair=One("quiet",quiet);
            var owner=new SoftMaster(file);
            Require(owner.Set(pair,0),"silence rejected");
            quiet.Expect(0,0);
            owner.Follow(pair);
            Require(quiet.Attempts==1,"repeated silence");
            owner.Restore(pair);
            quiet.Expect(.00004f,.00008f);
            Require(!File.Exists(file),"quiet journal unresolved");

            // An external mixer silencing a quiet session must win, including after a crash.
            quiet.External(.3f,.6f);
            Require(owner.Set(pair,.0001f),"low gain");
            owner.Follow(pair); owner.SavePending();
            quiet.External(0,0);
            var resumed=new SoftMaster(file);
            resumed.Resume(pair); resumed.Follow(pair); resumed.Restore(pair);
            quiet.Expect(0,0);
            Require(!String.IsNullOrEmpty(resumed.Error) && File.Exists(file),"external silence ignored");
        }
        static void SlowCheckpoint(string file) {
            var a=new SessionDouble("slow",false,null);
            var pair=One("a",a);
            int writes=0,active=0,overlap=0;
            using(var started=new ManualResetEventSlim())
            using(var release=new ManualResetEventSlim()) {
                var master=new SoftMaster(file,delegate(string path,string text) {
                    if(Interlocked.Increment(ref active)>1)Interlocked.Increment(ref overlap);
                    try {
                        if(Interlocked.Increment(ref writes)==2) {
                            started.Set();
                            if(!release.Wait(5000))throw new IOException("test writer timeout");
                        }
                        File.WriteAllText(path,text);
                    } finally {Interlocked.Decrement(ref active);}
                });
                Require(master.Set(pair,.2f) && writes==1,"baseline did not precede first write");
                try {
                    master.Follow(pair);
                    Require(started.Wait(3000),"checkpoint did not start");
                    for(int i=1;i<=128;i++) {
                        Require(master.Set(pair,i/200f),"movement while saving");
                        master.Follow(pair);
                    }
                    a.Expect(.192f,.384f);
                    Require(writes==2 && active==1 && overlap==0,"queued work or blocked mixer");
                } finally {release.Set();}
                master.SavePending();
                Require(writes==3 && active==0 && overlap==0,"missed coalesced level");
                var restarted=new SoftMaster(file);
                restarted.Resume(pair); restarted.Follow(pair);
                Require(Near(restarted.Gain,.64f) && String.IsNullOrEmpty(restarted.Error),"saved obsolete level");
                restarted.Restore(pair);
                Require(!File.Exists(file),"late checkpoint recreated deleted journal");
            }
        }
        static void BarrierDuringSave(string file,bool exiting) {
            var a=new SessionDouble("first",false,null);
            var b=new SessionDouble("second",false,null);
            var pair=One("a",a);
            int writes=0,active=0,overlap=0;
            using(var started=new ManualResetEventSlim())
            using(var release=new ManualResetEventSlim()) {
                var master=new SoftMaster(file,delegate(string path,string text) {
                    if(Interlocked.Increment(ref active)>1)Interlocked.Increment(ref overlap);
                    try {
                        if(Interlocked.Increment(ref writes)==2) {
                            started.Set();
                            if(!release.Wait(5000))throw new IOException("test writer timeout");
                        }
                        if(writes==3)Require(b.Attempts==0,"new session changed before baseline");
                        File.WriteAllText(path,text);
                    } finally { Interlocked.Decrement(ref active); }
                });
                Require(master.Set(pair,.2f),"barrier setup");
                master.Follow(pair);
                Require(started.Wait(3000),"writer startup");
                // Delay storage independently of the simulated audio owner.
                var unblock=new Thread(new ThreadStart(delegate {Thread.Sleep(60);release.Set();}));
                unblock.Start();
                try {
                    if(exiting)master.Restore(pair);
                    else {
                        pair.Add("b",b);
                        Require(master.Set(pair,.4f),"new baseline failed");
                        b.Expect(.12f,.24f);
                    }
                    Require(active==0 && overlap==0 && writes==(exiting ? 2 : 3),"save order violated");
                } finally {unblock.Join();}
                if(!exiting)master.Restore(pair);
                Require(!File.Exists(file) && !File.Exists(file+".tmp"),"late save survived exit");
            }
        }
        static void FailedCheckpoint(string file) {
            var a=new SessionDouble("fault",false,null);
            var pair=One("a",a);
            int writes=0;
            var master=new SoftMaster(file,delegate(string path,string text) {
                if(Interlocked.Increment(ref writes)==2)throw new IOException("synthetic I/O failure");
                File.WriteAllText(path,text);
            });
            Require(master.Set(pair,.25f),"fault setup");
            master.Follow(pair);
            Require(SpinWait.SpinUntil(delegate {
                master.Follow(pair);
                return !String.IsNullOrEmpty(master.Error);
            },3000),"missing checkpoint failure warning");
            Require(master.Set(pair,.33f),"movement after failed checkpoint");
            master.Follow(pair);
            master.SavePending();
            var again=new SoftMaster(file);
            again.Resume(pair); again.Follow(pair);
            Require(Near(again.Gain,.33f) && String.IsNullOrEmpty(again.Error),"no retry after I/O failure");
            again.Restore(pair);
        }
        public static void Recovery() {
            string path=Path.Combine(Path.GetTempPath(),"MiVol-Synthetic-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            try {
                for(int n=0;n<5;n++) Restart(Path.Combine(path,"restart.json"),n);
                OrderAndConflict(Path.Combine(path,"order.json"));
                ChangedInstance(Path.Combine(path,"ambiguous.json"));
                Legacy(Path.Combine(path,"legacy.json"),false);
                Legacy(Path.Combine(path,"conflict.json"),true);
                NoDeviceAndSilent(Path.Combine(path,"silent.json"));
                InvalidData(Path.Combine(path,"invalid.json"));
                SilenceBoundary(Path.Combine(path,"quiet.json"));
                SlowCheckpoint(Path.Combine(path,"slow.json"));
                FailedCheckpoint(Path.Combine(path,"fault.json"));
                BarrierDuringSave(Path.Combine(path,"new.json"),false);
                BarrierDuringSave(Path.Combine(path,"exit.json"),true);
                PassiveStartup(Path.Combine(path,"passive.json"));
                InterruptedSave(Path.Combine(path,"write.json"));
                ConcurrentEdit(Path.Combine(path,"during.json"));
                ReadbackFailure(Path.Combine(path,"read.json"));
                Console.WriteLine("OK - 5 simulated restarts, late sessions, reordered IDs, conflicts and recovery files, slow writes and retries");
            } finally {
                foreach(string file in Directory.GetFiles(path)) File.Delete(file);
                Directory.Delete(path);
            }
        }
    }
}
