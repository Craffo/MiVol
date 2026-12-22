using System;
using System.Diagnostics;

namespace MiVol {
    // WinMM can call back on a driver thread. Only the UI consumer interprets MIDI.
    // One notification covers a burst. The lock never covers dispatch, I/O or WinMM.
    sealed class MidiInbox {
        internal const int Capacity=1024, BatchSize=64;
        readonly int[] ring=new int[Capacity];
        readonly long[] enqueued=new long[Capacity];
        // Written and sampled only by the single consumer. No timer or sorting in the MIDI path.
        readonly long[] elapsed=new long[512];
        internal long Completed {get;private set;}
        internal void CopySamples(System.Collections.Generic.List<long> result,ref long position) {
            if(Completed-position>elapsed.Length)throw new InvalidOperationException("Latency sample window exceeded");
            while(position<Completed)result.Add(elapsed[position++%elapsed.Length]);
        }
        internal long[] Samples() {
            int length=(int)Math.Min(Completed,elapsed.Length);
            var result=new long[length];
            Array.Copy(elapsed,result,length);
            Array.Sort(result);
            return result;
        }
        internal static double Percentile(long[] sorted,double fraction) {
            return sorted.Length==0?0:1000.0*sorted[(int)Math.Ceiling(sorted.Length*fraction)-1]/Stopwatch.Frequency;
        }
        readonly Func<bool> notify;
        readonly object gate=new object();
        uint current,last;
        int head,count,peak;
        long cancelled,stale,overruns;
        bool posted,overflow,draining;

        internal MidiInbox(Func<bool> wake) {notify=wake;}
        internal struct Snapshot {
            public uint Session;
            public int Pending,Peak;
            public long Cancelled,Stale,Overruns;
        }
        Snapshot? mirror;
        internal void Mirror(EngineLink.Port p) {
            mirror=new Snapshot{Session=p.session,Pending=p.pending,Peak=p.peak,Stale=p.stale,Overruns=p.drops};
        }
        internal Snapshot State {
            get {if(mirror.HasValue)return mirror.Value;lock(gate)return new Snapshot{Session=current,Pending=count,
                Peak=peak,Cancelled=cancelled,Stale=stale,Overruns=overruns};}
        }
        internal uint StartSession() {
            lock(gate) {
                ClearLocked();
                if(++last==0)last++;
                current=last;
                return current;
            }
        }
        internal void EndSession() {
            lock(gate) {current=0;ClearLocked();}
        }
        void ClearLocked() {cancelled+=count;head=count=0;}
        internal void DiscardPending() {lock(gate)ClearLocked();}
        void SignalLocked() {
            if(!posted && (count!=0 || overflow))posted=notify();
        }
        internal void Push(uint session,int data) {
            long now=Stopwatch.GetTimestamp();
            lock(gate) {
                if(session==0 || current!=session){stale++;return;}
                if(count==Capacity) {
                    // There may be a button down without a release. Quarantine the
                    // entire burst and force passive mode before accepting more.
                    overruns++;overflow=true;ClearLocked();
                }
                if(overflow)cancelled++;
                else {
                    int index=(head+count)%Capacity;
                    ring[index]=data;enqueued[index]=now;
                    count++;if(count>peak)peak=count;
                }
                SignalLocked();
            }
        }
        internal void RetryNotification(bool handleChanged=false) {
            lock(gate) {
                if(handleChanged)posted=false;
                SignalLocked();
            }
        }
        internal void Drain(Action<uint,int> deliver,Action quarantine) {
            if(draining)return;
            draining=true;
            long start=Stopwatch.GetTimestamp();
            try {
                for(int n=0;n<BatchSize;n++) {
                    int data=0; uint session;long sent=0;
                    lock(gate) {
                        if(overflow) {overflow=false;session=0;}
                        else {
                            if(count==0)break;
                            session=current;data=ring[head];sent=enqueued[head];
                            head=(head+1)%Capacity;count--;
                        }
                    }
                    if(session==0)quarantine();
                    else {
                        deliver(session,data);
                        elapsed[Completed%elapsed.Length]=Stopwatch.GetTimestamp()-sent;
                        Completed++;
                    }
                    if(Stopwatch.GetTimestamp()-start>=Stopwatch.Frequency/250)break;
                }
            } finally {
                draining=false;
                lock(gate){posted=false;SignalLocked();}
            }
        }
    }
}
