using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace MiVol {
    partial class Desk {
        static bool engineTest;
        static Profile LabProfile(string target) {
            Check(target=="app:MiVol.SessionTests","Lab owns only the test session");
            string dir=Path.Combine(Path.GetTempPath(),"MiVol.EngineLab09");
            var p=Profile.Factory(false);
            p.Layout=TestBoard("Lab1",target);
            for(int i=0;i<3;i++)p.Additional[i]=TestBoard("Lab"+(i+2),target);
            p.Version=3;
            p.Save(Path.Combine(dir,"profile.json"));
            return p;
        }
        // Headless CI can exercise the production transport and MIDI path without
        // a sound device. All injected gestures run in monitor mode.
        static void EngineProtocol() {
            LabProfile("app:MiVol.SessionTests");
            using(var first=new EngineLink(true,false,true))
            using(var host=Process.GetProcessById(first.Pid)) {
                try {
                    var r=first.Exchange(new {hello=1,monitor=true});
                    Check(r.monitor && r.state.ports.All(x=>x.online),"Passive lab connected");
                    first.Exchange(new {op="lab",count=40,interval=10});
                    first.Dispose();
                    Thread.Sleep(700);
                    using(var second=new EngineLink(true,false,true)) {
                        var hello=second.Exchange(new {hello=1});
                        Check(host.Id==second.Pid && hello.monitor && hello.state.seen==160,"MIDI survives editor disconnect");
                        Check(hello.events.Length==0,"Reattachment never replays input");
                        second.Exchange(new {op="pause"});
                        Check(!second.Exchange(new {op="monitor",enabled=false}).monitor,"Paused while configuring");
                        second.Dispose();
                    }
                    using(var last=new EngineLink(false,false,true)) {
                        Check(last.Exchange(new {hello=1}).monitor,"Lost editor while learning stays passive");
                        last.Exchange(new {op="quit"});
                    }
                    Check(host.WaitForExit(3000),"Lab stopped");
                } finally {if(!host.HasExited)host.Kill();}
            }
        }
        // Exercise the same recovery action used by F2 and the tray. Only the
        // separate LabEngine is allowed to be terminated in this scenario.
        static void EngineRecovery() {
            var original=Profile.DataDirectory;
            LabProfile("app:MiVol.SessionTests");
            Profile.DataDirectory=Path.Combine(Path.GetTempPath(),"MiVol.EngineLab09");
            try {
                using(var d=new Desk(false,true)) {
                    d.remote=new EngineLink(true,false,true);
                    d.BindInputs();
                    d.Mirror(d.remote.Exchange(new {hello=1,monitor=true}));
                    using(var stopped=Process.GetProcessById(d.remote.Pid)){
                        Check(d.remote.Lab && Path.GetFileName(stopped.MainModule.FileName)=="LabEngine.exe","Isolated recovery process");
                        stopped.Kill();
                        Check(stopped.WaitForExit(3000),"Lab interruption");
                    }
                    Check(!d.Request(new {op="poll"}) && d.linkFailed && d.monitor && !d.AnyOnline,"Editor shows outage");
                    d.ReconnectAll(true);
                    d.ReconnectAll(true);
                    var wait=Stopwatch.StartNew();
                    while(d.connecting && wait.ElapsedMilliseconds<10000) {
                        System.Windows.Forms.Application.DoEvents();Thread.Sleep(10);
                    }
                    Check(!d.linkFailed && !d.connecting && d.monitor && d.AnyOnline,"Editor recovers into monitor");
                    using(var back=Process.GetProcessById(d.remote.Pid)) {
                        var reply=d.remote.Exchange(new {op="poll",status=true});
                        Check(reply.state.seen==0 && reply.events.Length==0 && reply.state.ports.All(x=>x.online),"Fresh state, no replay");
                        d.SetMonitor(false);
                        Check(!d.monitor,"Activation only after a new command");
                        d.Dispose();
                        Check(back.WaitForExit(3000),"Reconnected engine follows Exit");
                    }
                }
            } finally {Profile.DataDirectory=original;}
        }
        static void IsolatedEngine(Desk desk,string target) {
            var p=LabProfile(target);
            Process host=null;
            EngineLink c=null;
            try {
                c=new EngineLink(false,false,true);
                host=Process.GetProcessById(c.Pid);
                var state=c.Exchange(new {hello=1}).state;
                Check(state.ports.Length==4 && state.ports.All(x=>x.online),"Four synthetic inputs connected");
                c.Exchange(new {op="lab",slot=1,raw=0x3010b0});
                Thread.Sleep(300);
                Check(Math.Abs(desk.audio.Read(target).Value-48f/127)<.002,"Engine writes silent session");
                c.Exchange(new {op="pause"});
                c.Exchange(new {op="lab",slot=2,raw=0x1110b0});
                Thread.Sleep(150);
                c.Exchange(new {op="resume"});
                Check(Math.Abs(desk.audio.Read(target).Value-48f/127)<.002,"No write during Learn");
                c.Exchange(new {op="monitor",enabled=true});
                c.Exchange(new {op="lab",slot=3,raw=0x2310b0});
                Thread.Sleep(150);
                c.Exchange(new {op="monitor",enabled=false});
                Check(Math.Abs(desk.audio.Read(target).Value-48f/127)<.002,"Monitor is passive");
                c.Exchange(new {op="lab",count=80,interval=2});
                Thread.Sleep(500);
                var stalled=c.Exchange(new {op="poll",status=true});
                Check(stalled.events.Length<=128 && stalled.state.missed>0,"Stalled UI has bounded telemetry");
                Check(Math.Abs(desk.audio.Read(target).Value-80f/127)<.002,"Stalled UI never stops volume");
                c.Dispose();c=null;
                Thread.Sleep(250);
                var idle=host.TotalProcessorTime;
                Thread.Sleep(5000);
                Console.WriteLine("Detached idle 5s CPU time {0:0.0}ms",(host.TotalProcessorTime-idle).TotalMilliseconds);
                c=new EngineLink(false,false,true);
                Check(c.Pid==host.Id,"Reattach to existing engine");
                desk.profile=p;desk.LoadSurface();desk.BindInputs();
                desk.remote=c;
                try {
                    desk.Mirror(c.Exchange(new {hello=1}));
                    Check(desk.midi.Online && desk.extras.All(x=>x.Midi.Online),"Editor sees all four inputs");
                    desk.SetMonitor(true);
                    Check(c.Exchange(new {op="poll"}).monitor,"Editor sets monitor");
                    desk.SetMonitor(false);
                    c.Exchange(new {op="lab",slot=0,raw=0x3110b0});
                    Thread.Sleep(150);
                    Check(desk.Request(new {op="poll"}),"Editor receives telemetry");
                    Check(desk.levels[0]!=null && Math.Abs(desk.levels[0].Value-49f/127)<.002,"Editor mirrors fader");
                } finally {desk.remote=null;}
                long before=c.Exchange(new {op="poll",status=true}).state.seen;
                var busy=host.TotalProcessorTime;
                var clock=Stopwatch.StartNew();
                c.Exchange(new {op="lab",count=1500,interval=10});
                c.Dispose();c=null;
                Thread.Sleep(15300);
                var elapsed=clock.Elapsed.TotalSeconds;
                double used=(host.TotalProcessorTime-busy).TotalSeconds;
                host.Refresh();
                Check(Math.Abs(desk.audio.Read(target).Value-92f/127)<.002,"Detached engine drives final position");
                c=new EngineLink(false,false,true);
                state=c.Exchange(new {hello=1}).state;
                Check(c.Pid==host.Id && state.seen-before==6000 && state.ports.All(x=>x.drops==0),"Detached dispatch count");
                Console.WriteLine("Rust only {0:0.0}s, {1} logical processors, CPU {2:0.000}% system ({3:0.00}% core), WS {4:0.00} MiB, private {5:0.00} MiB, p50 {6} us p95 {7} us, peak {8}",
                    elapsed,Environment.ProcessorCount,100*used/elapsed/Environment.ProcessorCount,100*used/elapsed,
                    host.WorkingSet64/1048576.0,host.PrivateMemorySize64/1048576.0,state.p50,state.p95,state.ports.Max(x=>x.peak));
            } finally {
                if(c!=null){try{c.Exchange(new {op="quit"});}catch{}c.Dispose();}
                if(host!=null)using(host) {
                    if(!host.WaitForExit(3000)){host.Kill();throw new Exception("Lab did not shut down");}
                    Check(host.HasExited,"Lab clean exit");
                }
            }
        }
    }
}
