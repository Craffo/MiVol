using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace MiVol {
    // Deliberately excludes WinMM, the UI queue, real COM calls, file persistence
    // and LED output. Build the same file against the reference and the candidate.
    sealed class FaderBench {
        sealed class Stereo : ChannelVolume {
            public float Left=.3f, Right=.6f;
            public void Count(out uint count) { count=2; }
            public void GetAll(uint count,float[] values) { values[0]=Left; values[1]=Right; }
            public void SetAll(uint count,float[] values,ref Guid context) { Left=values[0]; Right=values[1]; }
            public void SetOne() { throw new NotSupportedException(); }
            public void GetOne() { throw new NotSupportedException(); }
        }

        readonly Profile profile=Profile.Factory(false);
        readonly Pickup[] pickups={new Pickup(),new Pickup()};
        readonly Audio audio=new Audio { Software=new SoftMaster(null) };
        readonly Stereo[] sessions;
        readonly Dictionary<long,int> histogram=new Dictionary<long,int>();
        int sequence;
        static readonly long Hz=Stopwatch.Frequency;

        FaderBench(int count) {
            profile.Slots[8].Target=profile.Slots[41].Target="softmaster";
            sessions=new Stereo[count];
            for(int i=0;i<count;i++) audio.Channels.Add("s"+i,sessions[i]=new Stereo());
        }
        long Event() {
            int bank=sequence%2, value=(sequence++ * 37)%127;
            int word=0xe8+(value<<16);
            long start=Stopwatch.GetTimestamp();
            var packet=Packet.Decode(word,true,bank);
            var slot=profile.Slots[profile.Match(packet.Input)];
            float? gain=pickups[bank].Move(packet.Value,audio.Software.Gain,slot.Mode,slot.Target);
            bool ok=audio.Write(slot.Target,gain,null);
            long end=Stopwatch.GetTimestamp();
            float expected=value/127f;
            if(!ok || audio.Software.Applied!=sessions.Length || audio.Software.Gain!=expected)
                throw new InvalidOperationException("Action failed at "+sequence);
            foreach(var s in sessions)
                if(Math.Abs(s.Left-.3f*expected)>.000001 || Math.Abs(s.Right-.6f*expected)>.000001)
                    throw new InvalidOperationException("Gain mismatch at "+sequence);
            return end-start;
        }
        // Each 100 ms batch delivers the same amount of input on both builds.
        // Latency measures just the synchronous path, not batch scheduling.
        void Deliver(int seconds,int rate,bool record) {
            long start=Stopwatch.GetTimestamp();
            for(int batch=0;batch<seconds*10;batch++) {
                for(int n=0;n<rate/10;n++) {
                    long ticks=Event();
                    if(record) {
                        int old;
                        histogram.TryGetValue(ticks,out old);
                        histogram[ticks]=old+1;
                    }
                }
                long due=start+(batch+1)*Hz/10;
                long left=due-Stopwatch.GetTimestamp();
                if(left>0) Thread.Sleep((int)Math.Ceiling(left*1000d/Hz));
            }
        }
        static void Main(string[] args) {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            if(args.Length==1 && args[0]=="--first") {
                var one=new FaderBench(1);
                one.Event();
                Console.WriteLine(Stopwatch.GetTimestamp());
                return;
            }
            int count=int.Parse(args[0]), warm=int.Parse(args[1]), seconds=int.Parse(args[2]);
            string prefix=args[3];
            var bench=new FaderBench(count);
            using(var process=Process.GetCurrentProcess())
            using(var data=new StreamWriter(prefix+"-metrics.csv"))
            using(var ticks=new StreamWriter(prefix+"-ticks.csv")) {
                data.WriteLine("phase,rate,events,seconds,cpu_ms,private_bytes,working_bytes,handles,gc0,gc1,gc2,frequency");
                ticks.WriteLine("phase,ticks,events");
                bench.Deliver(warm,200,false);
                int[] rates={0,50,200,1000};
                for(int phase=0;phase<rates.Length;phase++) {
                    int rate=rates[phase];
                    bench.histogram.Clear();
                    int gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
                    process.Refresh();
                    double cpu=process.TotalProcessorTime.TotalMilliseconds;
                    int before=bench.sequence;
                    long start=Stopwatch.GetTimestamp();
                    if(rate==0) Thread.Sleep(seconds*1000);
                    else bench.Deliver(seconds,rate,true);
                    double elapsed=(Stopwatch.GetTimestamp()-start)/(double)Hz;
                    process.Refresh();
                    data.WriteLine("{0},{1},{2},{3:F6},{4:F3},{5},{6},{7},{8},{9},{10},{11}",
                        phase,rate,bench.sequence-before,elapsed,process.TotalProcessorTime.TotalMilliseconds-cpu,
                        process.PrivateMemorySize64,process.WorkingSet64,process.HandleCount,
                        GC.CollectionCount(0)-gc0,GC.CollectionCount(1)-gc1,GC.CollectionCount(2)-gc2,Hz);
                    foreach(var entry in bench.histogram)
                        ticks.WriteLine("{0},{1},{2}",phase,entry.Key,entry.Value);
                    data.Flush(); ticks.Flush();
                }
            }
        }
    }
}
