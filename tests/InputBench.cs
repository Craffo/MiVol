using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static int benchInputs;

        // Only called inside the silent test's try/finally. All ports are simulated.
        // A producer on a separate thread sleeps until each burst. Its CPU is included.
        static void BenchmarkInputs(Desk d,string target) {
            var names=Enumerable.Range(1,benchInputs).Select(i=>"Benchmark "+i).ToArray();
            d.midi.Dispose();
            d.midi=new Midi(d.WakeMidi,new FakeInput{Inputs=names});
            d.profile=Profile.Factory(false);d.profile.Version=2;
            d.profile.Layout=TestBoard(names[0],target);d.profile.Lights.Enabled=false;
            var inputs=new List<Midi>{d.midi};
            for(int i=1;i<benchInputs;i++) {
                d.profile.Additional[i-1]=TestBoard(names[i],target);
                inputs.Add(d.Extra(i-1,new FakeInput{Inputs=names}).Midi);
            }
            d.profile.Version=d.profile.Schema;d.profile.Save(Profile.PathName);
            d.LoadSurface();d.Begin();
            var queues=inputs.Select(m=>m.Inbox).ToArray();
            var ticks=new List<long>(16000);
            var positions=new long[benchInputs];
            var sessions=new uint[benchInputs];
            int stage=0,gen0=0;
            long cpu=0;
            var clock=Stopwatch.StartNew();
            Exception failure=null;
            Thread producer=null;
            bool stop=false;
            using(var app=new ApplicationContext())
            using(var proc=Process.GetCurrentProcess())
            using(var poll=new System.Windows.Forms.Timer{Interval=250}) {
                Action measure=delegate {
                    proc.Refresh();gen0=GC.CollectionCount(0);
                    cpu=proc.TotalProcessorTime.Ticks;clock.Restart();
                };
                Action<string> summary=delegate(string phase) {
                    double seconds=clock.Elapsed.TotalSeconds;
                    proc.Refresh();double busy=(proc.TotalProcessorTime.Ticks-cpu)/1e7;
                    var sorted=ticks.ToArray();Array.Sort(sorted);
                    Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                        "ports={0} phase={1} s={2:F2} cpu_pct={3:F4} private_mib={4:F2} rss_mib={5:F2} gen0={6} n={7} p50_ms={8:F3} p95_ms={9:F3} p99_ms={10:F3} max_ms={11:F3} peak_per_port={12}",
                        benchInputs,phase,seconds,100*busy/seconds/Environment.ProcessorCount,
                        proc.PrivateMemorySize64/1048576.0,proc.WorkingSet64/1048576.0,GC.CollectionCount(0)-gen0,
                        sorted.Length,MidiInbox.Percentile(sorted,.5),MidiInbox.Percentile(sorted,.95),
                        MidiInbox.Percentile(sorted,.99),MidiInbox.Percentile(sorted,1),queues.Max(q=>q.State.Peak)));
                };
                poll.Tick+=delegate {
                    try {
                        if(clock.ElapsedMilliseconds>22000)throw new Exception("Input benchmark timeout");
                        if(stage==0) {
                            if(d.first || !inputs.All(m=>m.Online))return;
                            Check(!d.Visible && d.audio.Read(target)!=null,"Hidden and ready");
                            for(int i=0;i<benchInputs;i++) {
                                sessions[i]=queues[i].State.Session;
                                queues[i].Push(sessions[i],0x2010b0);
                            }
                            stage++;clock.Restart();return;
                        }
                        if(stage==1) {
                            if(clock.ElapsedMilliseconds<1800 || queues.Any(q=>q.Completed==0))return;
                            Check(Math.Abs(d.audio.Read(target).Value-32/127f)<.001f,"Warm-up write");
                            stage++;measure();return;
                        }
                        if(stage==2) {
                            if(clock.ElapsedMilliseconds<10000)return;
                            summary("idle");
                            for(int i=0;i<benchInputs;i++)positions[i]=queues[i].Completed;
                            stage++;measure();
                            producer=new Thread(new ThreadStart(delegate {
                                for(int j=0;j<1500 && !Volatile.Read(ref stop);j++) {
                                    int wait=(int)(j*10-clock.ElapsedMilliseconds);
                                    if(wait>0)Thread.Sleep(wait);
                                    for(int i=0;i<benchInputs;i++)
                                        queues[i].Push(sessions[i],0x10b0+((j%128)<<16));
                                }
                            })){IsBackground=true};
                            producer.Start();return;
                        }
                        for(int i=0;i<benchInputs;i++) {
                            var q=queues[i];
                            if(q.State.Session!=sessions[i] || q.State.Overruns!=0 || q.State.Cancelled!=0 || q.State.Stale!=0)
                                throw new Exception("Session change or lost events during benchmark");
                            q.CopySamples(ticks,ref positions[i]);
                        }
                        if(producer.IsAlive || ticks.Count<1500*benchInputs)return;
                        Check(ticks.Count==1500*benchInputs && queues.All(q=>q.Completed==1501),"All gestures accounted for");
                        Check(Math.Abs(d.audio.Read(target).Value-(1499%128)/127f)<.001f,"Last write verified");
                        summary("active");app.ExitThread();
                    } catch(Exception ex){failure=ex;app.ExitThread();}
                };
                try {poll.Start();Application.Run(app);}
                finally {
                    Volatile.Write(ref stop,true);
                    if(producer!=null)producer.Join(1000);
                    d.timer.Stop();
                }
            }
            if(failure!=null)throw failure;
        }
        static ControlLayout TestBoard(string port,string target) {
            var layout=ControlLayout.Create(1,0,1);
            layout.Port=port;
            layout.Items[0].Map=new Binding{Input="CC:1:16",Target=target,Mode="Direct"};
            layout.Items[1].Map=new Binding{Input="Note:1:32",Target="mute:"+target};
            layout.Validate();return layout;
        }
    }
}
