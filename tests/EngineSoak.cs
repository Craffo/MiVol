using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace MiVol {
    partial class Desk {
        // This is a transport soak. The real audio path has a separate silent-session test.
        static void EngineSoak(int minutes) {
            if(minutes<1 || minutes>4320)throw new ArgumentOutOfRangeException("minutes");
            LabProfile("app:MiVol.SessionTests");
            EngineLink c=null;
            Process engine=null;
            try {
                c=new EngineLink(true,false,true);
                var hello=c.Exchange(new {hello=1,monitor=true});
                engine=Process.GetProcessById(c.Pid);
                Check(hello.monitor && hello.state.seen==0 && hello.state.ports.All(p=>p.online),"Fresh passive lab");
                var generations=hello.state.ports.Select(p=>p.session).ToArray();
                var duration=Stopwatch.StartNew();
                Console.WriteLine("minute,seconds,events,drops,stale,cpu_percent,private_bytes,working_set_bytes,handles,p50_us,p95_us");
                for(int minute=1;minute<=minutes;minute++) {
                    var before=engine.TotalProcessorTime;
                    var batch=Stopwatch.StartNew();
                    c.Exchange(new {op="lab",count=6000,interval=10});
                    c.Dispose();c=null;
                    Thread.Sleep(60100);
                    if(engine.HasExited)throw new IOException("Lab exited during load");
                    c=new EngineLink(true,false,true);
                    Check(c.Pid==engine.Id,"Engine replaced during soak");
                    var reply=c.Exchange(new {hello=1});
                    var s=reply.state;
                    engine.Refresh();
                    double cpu=100*(engine.TotalProcessorTime-before).TotalSeconds/batch.Elapsed.TotalSeconds/Environment.ProcessorCount;
                    Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                        "{0},{1:F2},{2},{3},{4},{5:F3},{6},{7},{8},{9},{10}",
                        minute,duration.Elapsed.TotalSeconds,s.seen,s.ports.Sum(p=>p.drops),s.ports.Sum(p=>p.stale),
                        cpu,engine.PrivateMemorySize64,engine.WorkingSet64,engine.HandleCount,s.p50,s.p95));
                    Check(reply.monitor && reply.events.Length==0,"Passive reattachment without replay");
                    Check(s.seen==24000L*minute && s.ports.All(p=>p.online && p.drops==0 && p.stale==0 && p.pending==0),"Lost or pending input");
                    Check(s.ports.Select(p=>p.session).SequenceEqual(generations),"Unexpected port reopen");
                }
            } finally {
                if(c!=null){try{c.Exchange(new {op="quit"});}catch(IOException){}finally{c.Dispose();}}
                if(engine!=null)using(engine){
                    if(!engine.WaitForExit(3000)){engine.Kill();throw new IOException("Lab did not shut down");}
                }
            }
        }
    }
}
