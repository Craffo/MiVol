using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed class FakeInput:IMidiInput {
            public string[] Inputs=new[]{"Desk"};
            public int Scans;
            public string[] Devices(){Scans++;return Inputs;}
            public int Opens,Starts,Closes,Error,StartError,Index;
            public uint Token;
            public Action Opening;
            bool open;
            public int Open(int index,string expected,uint token) {
                if(open || Inputs[index]!=expected)throw new Exception("Invalid simulated open");
                Opens++;Index=index;Token=token;open=Error==0;
                if(Opening!=null)Opening();
                return Error;
            }
            public int Start() {
                if(!open)throw new Exception("Started a closed port");
                Starts++;return StartError;
            }
            public void Close(){if(open){Closes++;open=false;}}
        }

        static void MidiSessionTests() {
            Check(Midi.Resolve("",new[]{"X-TOUCH MINI","2- X-TOUCH MINI"})==Midi.Ambiguous,"Ambiguous automatic Mini");
            Check(Midi.Resolve("2- X-TOUCH MINI",new[]{"X-TOUCH MINI","2- X-TOUCH MINI"})==1,"Choose unique Mini");
            Check(Midi.Resolve("Desk",new string[]{null,"Desk 2","DESK"})==2,"Preserve skipped WinMM indices");
            Check(Midi.Resolve(Midi.CustomPort(""),new[]{"X-TOUCH MINI"})==-1,"No implicit generic port");
            var driver=new FakeInput();
            var handled=new List<int>();
            Action<uint,int> receive=(session,data)=>handled.Add(data);
            Action fault=delegate{throw new Exception("Unexpected overflow");};
            using(var midi=new Midi(()=>true,driver)) {
                midi.Reconnect("Desk");midi.Poll();midi.Poll();
                Check(midi.Online && driver.Starts==1,"Stable scan leaves device open");
                for(int n=0;n<10;n++) {
                    var previous=driver.Token;
                    midi.Inbox.Push(previous,-1);
                    midi.Reconnect("Desk",false);
                    midi.Inbox.Push(previous,-2);
                    driver.Inputs=n%2==0?new[]{"Other","Desk"}:new[]{"Desk","Other"};
                    midi.Poll();
                    Check(driver.Token!=previous && driver.Index==1-n%2 && midi.Online,"Generation and index "+n);
                    midi.Inbox.Push(previous,-3);
                    midi.Inbox.Push(driver.Token,n);
                    midi.Inbox.Drain(receive,fault);
                    Check(handled.Count==n+1 && handled[n]==n,"Only current callback "+n);
                }
                Check(midi.Inbox.State.Stale==20 && midi.Inbox.State.Cancelled==10,"Exact stale and pending counts");
                driver.Inputs=new[]{"Desk","desk"};midi.Poll();
                Check(!midi.Online && midi.NeedsConfirmation && midi.Inbox.State.Session==0,"Duplicate names block opening");
                driver.Inputs=new[]{"Desk"};midi.Reconnect("Desk",false);midi.Poll();
                Check(!midi.Online && midi.NeedsConfirmation,"Never take the surviving device implicitly");
                midi.Suspend(true);midi.Poll();midi.Suspend(false);midi.Poll();
                Check(!midi.Online && midi.NeedsConfirmation,"Suspend cannot confirm");
                midi.Reconnect("Other",false);midi.Poll();
                midi.Reconnect("Desk",false);midi.Poll();
                Check(!midi.Online && midi.NeedsConfirmation,"Cancelling a temporary input cannot confirm");
                midi.Reconnect("Desk");midi.Poll();
                Check(midi.Online && !midi.NeedsConfirmation,"Manual confirmation");
                uint token=driver.Token;midi.Suspend(true);midi.Inbox.Push(token,-1);midi.Poll();
                Check(!midi.Online && midi.Inbox.State.Pending==0,"Ignore sleeping input");
                midi.Suspend(false);midi.Poll();
                Check(midi.Online && driver.Token!=token,"Resume with new cookie");
                driver.Inputs=new string[0];midi.Poll();Check(!midi.Online,"Unplug");
                driver.Inputs=new[]{"Desk"};driver.Error=4;midi.Poll();
                Check(!midi.Online && midi.Inbox.State.Session==0,"Busy device");
                driver.Error=0;driver.StartError=5;midi.Poll();
                Check(!midi.Online && midi.Inbox.State.Session==0,"Driver start failure");
                driver.StartError=0;midi.Poll();Check(midi.Online,"Automatic retry");
                int starts=driver.Starts;
                driver.Opening=()=>midi.Reconnect("Other");
                midi.Reconnect("Desk");midi.Poll();
                Check(!midi.Online && driver.Starts==starts,"Cancel in-flight open");
                driver.Opening=null;driver.Inputs=new[]{"Desk","Other"};midi.Poll();
                Check(midi.Online && midi.Status=="Other" && driver.Index==1,"Latest request wins");
            }
            Check(driver.Closes==driver.Opens-1,"Every successful open closed once");
            int wakes=0,received=0;
            var inbox=new MidiInbox(()=>{wakes++;return true;});
            uint id=inbox.StartSession();
            Action<uint,int> consume=(generation,data)=>{
                if(id!=generation || data!=received++)throw new Exception("Reordered input");
            };
            for(int burst=0;burst<100;burst++) {
                for(int i=0;i<1000;i++)inbox.Push(id,burst*1000+i);
                while(inbox.State.Pending!=0)inbox.Drain(consume,fault);
            }
            Check(received==100000 && inbox.State.Peak==1000 && inbox.State.Overruns==0,"100k ordered messages");
            Check(wakes>=1600 && wakes<10000,"Bounded notifications");
            int orderedWakes=wakes,pauses=0;
            for(int i=0;i<MidiInbox.Capacity+100;i++)inbox.Push(id,i);
            inbox.Drain(consume,()=>pauses++);
            Check(pauses==1 && inbox.State.Overruns==1 && inbox.State.Pending==0 &&
                inbox.State.Cancelled==MidiInbox.Capacity+100 && received==100000,"Suppress overloaded burst");
            inbox.Push(id,100000);inbox.Drain(consume,fault);
            Check(received==100001,"Receive again after quarantine");
            bool available=false;
            var retry=new MidiInbox(()=>available);
            uint generation2=retry.StartSession();
            retry.Push(generation2,55);available=true;retry.RetryNotification();
            retry.Drain(receive,fault);Check(handled[10]==55,"Window notification retry");
            ConcurrentMidi();
            BackgroundWorkerMidi();
            Console.WriteLine("OK - 10 MIDI reopenings, duplicate ports, suspend, stale callbacks, 100000 ordered inputs / "+orderedWakes+" notifications");
        }

        static void BackgroundWorkerMidi() {
            var driver=new FakeInput();
            using(var midi=new Midi(()=>true,driver)) {
                midi.Start("Desk");
                Check(SpinWait.SpinUntil(()=>midi.Online,3000),"Worker opened simulated input");
                uint first=midi.Inbox.State.Session;
                midi.Suspend(true);
                Check(SpinWait.SpinUntil(()=>Volatile.Read(ref driver.Closes)==1,3000),"Worker released device on suspend");
                midi.Suspend(false);
                Check(SpinWait.SpinUntil(()=>midi.Online && midi.Inbox.State.Session!=first,3000),"Worker resumed new session");
                midi.Reconnect("Desk");
                Check(SpinWait.SpinUntil(()=>midi.Online && Volatile.Read(ref driver.Starts)==3,3000),"Explicit reconnect wakes worker");
            }
            Check(driver.Closes==3,"Stop releases worker handle");
        }

        static void ConcurrentMidi() {
            using(var ready=new AutoResetEvent(false)) {
                var inbox=new MidiInbox(()=>ready.Set());
                uint session=inbox.StartSession();
                int count=0;bool finished=false;
                var producer=new Thread(new ThreadStart(delegate {
                    for(int i=0;i<20000;i++) {
                        while(inbox.State.Pending>=512 && !Volatile.Read(ref finished))Thread.Yield();
                        if(Volatile.Read(ref finished))return;
                        inbox.Push(session,i);
                    }
                })){IsBackground=true};
                producer.Start();
                try {
                    while(count<20000) {
                        if(!ready.WaitOne(3000))throw new Exception("Lost MIDI notification");
                        inbox.Drain((s,value)=>{if(s!=session || count++!=value)throw new Exception("Concurrent ordering");},
                            ()=>{throw new Exception("Unexpected concurrent overflow");});
                    }
                } finally {Volatile.Write(ref finished,true);producer.Join(1000);}
                Check(count==20000 && inbox.State.Pending==0 && !producer.IsAlive,"Concurrent ordering and wakeups");
            }
        }

        static void MidiSessionDesktop() {
            using(var d=new Desk(false)) {
                var hwnd=d.Handle;
                d.profile=Profile.Factory(false);d.profile.Lights.Enabled=false;
                d.profile.Slots[17].Target="";
                d.midi.Status="X-TOUCH MINI";d.midi.Online=true;
                var queue=d.midi.Inbox;
                uint old=queue.StartSession();
                queue.Push(old,0x7f2090);Application.DoEvents();
                Check(d.holdSlot==0 && d.holdTimer.Enabled,"Background hold through window queue");
                queue.Push(old,0x002080);
                queue.EndSession();
                uint fresh=queue.StartSession();
                queue.Push(old,0x7f5590);queue.Push(fresh,0x7f089a);
                Application.DoEvents();
                Check(d.holdSlot<0 && !d.holdTimer.Enabled && d.layer==0 && d.pressed.Count==1,"Same-name return cancels old hold");
                queue.Push(fresh,0x00088a);Application.DoEvents();
                Check(d.pressed.Count==0,"Release delivered");
                d.SetMonitor(true);queue.Push(fresh,0x7f5590);d.SetMonitor(false);Application.DoEvents();
                Check(d.layer==0,"Ending test cannot replay old events");
                d.inDialog=true;queue.Push(fresh,0x7f5590);d.inDialog=false;Application.DoEvents();
                Check(d.layer==0,"Dismissed editor cannot leak input");
                queue.Push(fresh,0x7f2090);Application.DoEvents();
                d.PowerChange(true);queue.Push(fresh,0x002080);Application.DoEvents();
                Check(!d.midi.Online && !d.holdTimer.Enabled && d.pressed.Count==0,"Suspend clears gesture");
                d.PowerChange(false);
                d.midi.Online=true;d.midi.Status="X-TOUCH MINI";fresh=queue.StartSession();
                queue.Push(fresh,0x7f2090);Application.DoEvents();
                Check(d.holdSlot==0,"Pending hold before overrun");
                for(int i=0;i<=MidiInbox.Capacity;i++)queue.Push(fresh,0x7f5590);
                Application.DoEvents();
                Check(d.monitor && d.layer==0 && d.holdSlot<0 && d.pressed.Count==0,"Overload safely enters monitor");
                queue.Push(fresh,0x0110b0);Application.DoEvents();
                Check(d.incoming[0].HasValue && d.monitor,"Test input after overload");
                d.midi.Status="Private user MIDI input";
                d.profile.Slots[17].Name="Secret title";d.profile.Slots[17].Target="key:Ctrl+Q";
                using(d.inspector=new Inspector(d)) {
                    var sender=new Thread(new ThreadStart(delegate {
                        for(int i=0;i<80;i++)queue.Push(fresh,0x0101ba+i*65536);
                        queue.Push(fresh,0x7f089a);queue.Push(fresh,0x00088a);
                    }));
                    sender.Start();sender.Join();Application.DoEvents();
                    string report=d.inspector.ReportText();
                    Check(report.Contains("Note:11:8 [127]  button down") && report.Contains("Note:11:8 [0]  button up"),
                        "Report includes press and release via cross-thread delivery");
                    Check(!report.Contains("Secret") && !report.Contains("Private") && !report.Contains("Ctrl+Q"),"Omit sensitive fields");
                    Check(report.Split('\n').Count(line=>line.StartsWith("#"))==64 && report.Contains("Overflows 1"),"Bounded report and overload metric");
                    using(var w=new ReportWindow(d,report))
                        Check(w.Controls.OfType<TextBox>().Single().ReadOnly,"Review before copying");
                    d.inspector.Clear();
                    Check(!d.inspector.ReportText().Contains("Note:11:"),"Clear removes prior events");
                }
                d.inspector=null;
                d.midi.Online=false;
            }
        }
    }
}
