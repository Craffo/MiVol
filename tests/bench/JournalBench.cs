using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace MiVol {
    // Includes recovery I/O, excludes COM, transport, UI, and endpoint enumeration.
    sealed class JournalBench {
        sealed class Stereo : ChannelVolume {
            public float Left=.3f, Right=.6f;
            public void Count(out uint count) { count=2; }
            public void GetAll(uint count,float[] v) { v[0]=Left; v[1]=Right; }
            public void SetAll(uint count,float[] v,ref Guid context) { Left=v[0]; Right=v[1]; }
            public void SetOne() { throw new NotSupportedException(); }
            public void GetOne() { throw new NotSupportedException(); }
        }
        readonly SoftMaster master;
        readonly Dictionary<string,ChannelVolume> live=new Dictionary<string,ChannelVolume>();
        readonly List<Sample> samples=new List<Sample>(40000);
        static readonly long Hz=Stopwatch.Frequency;
        struct Sample {
            public string Action;
            public long Ticks;
            public Sample(string action,long ticks) {Action=action; Ticks=ticks;}
        }

        JournalBench(string file) {
            master=new SoftMaster(file);
            for(int i=0;i<32;i++) {
                string key=SoftMaster.Key("out","app"+i);
#if JOURNAL_V2
                key+=":"+SoftMaster.Key("out","instance"+i);
#endif
                live.Add(key,new Stereo());
            }
        }
        void Measure(string action,float value) {
            bool ok=true;
            long start=Stopwatch.GetTimestamp();
            if(action=="scan")master.Follow(live);
            else ok=master.Set(live,value);
            long end=Stopwatch.GetTimestamp();
            samples.Add(new Sample(action,end-start));
            if(!ok || !string.IsNullOrEmpty(master.Error) || master.Gain!=value || master.Applied!=live.Count)
                throw new InvalidOperationException(action+" failed: "+master.Error);
            foreach(Stereo pair in live.Values)
                if(Math.Abs(pair.Left-.3f*value)>.000001 || Math.Abs(pair.Right-.6f*value)>.000001)
                    throw new InvalidOperationException("Incorrect channel on "+action);
        }
        // 50 moves/s. Every minute explicitly return to unity and start a fresh journal.
        void Deliver(int seconds) {
            long start=Stopwatch.GetTimestamp();
            for(int batch=0;batch<seconds*10;batch++) {
                if(batch%600==0) {
                    if(master.Gain!=1)Measure("unity",1);
                    Measure("attach",.2f);
                }
                for(int n=0;n<5;n++) Measure("move",((batch*5+n)*37%127)/127f);
                if(batch%10==9)Measure("scan",master.Gain);
                long remaining=start+(batch+1)*Hz/10-Stopwatch.GetTimestamp();
                if(remaining>0)Thread.Sleep((int)Math.Ceiling(remaining*1000d/Hz));
            }
        }
        static void Main(string[] args) {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            string prefix=args[0],file=prefix+"-state.json";
            if(File.Exists(file) || File.Exists(file+".tmp"))throw new IOException("Fresh path required");
            var bench=new JournalBench(file);
            var overhead=new long[100000];
            for(int i=0;i<overhead.Length;i++) {
                long t=Stopwatch.GetTimestamp();
                overhead[i]=Stopwatch.GetTimestamp()-t;
            }
            bench.Deliver(int.Parse(args[1]));
            bench.samples.Clear();
            using(var proc=Process.GetCurrentProcess()) {
                double cpu=proc.TotalProcessorTime.TotalMilliseconds;
                long begin=Stopwatch.GetTimestamp();
                bench.Deliver(int.Parse(args[2]));
                double seconds=(Stopwatch.GetTimestamp()-begin)/(double)Hz;
                proc.Refresh();
                double used=proc.TotalProcessorTime.TotalMilliseconds-cpu;
                using(var output=new StreamWriter(prefix+"-metrics.csv")) {
                    output.WriteLine("clock,seconds,cpu_ms,logical_processors,private_bytes,working_bytes,handles");
                    output.WriteLine("{0},{1:F6},{2:F3},{3},{4},{5},{6}",Hz,seconds,used,
                        Environment.ProcessorCount,proc.PrivateMemorySize64,proc.WorkingSet64,proc.HandleCount);
                }
            }
            Finish(bench,file);
            using(var output=new StreamWriter(prefix+"-timings.csv")) {
                output.WriteLine("action,ticks");
                foreach(var entry in bench.samples)output.WriteLine("{0},{1}",entry.Action,entry.Ticks);
                foreach(long t in overhead)output.WriteLine("empty,{0}",t);
            }
        }
        static void Finish(JournalBench bench,string file) {
            bench.master.Restore(bench.live);
            if(File.Exists(file))throw new IOException("Unresolved test journal");
        }
    }
}
