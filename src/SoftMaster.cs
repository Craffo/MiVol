using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MiVol {
    // Separate session-channel gain from ISimpleAudioVolume (individual app controls).
    [ComImport, Guid("1C158861-B533-4B30-B1CF-E853E51C59B8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ChannelVolume {
        void Count(out uint count);
        void SetOne(); void GetOne();
        void SetAll(uint count,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]float[] values,ref Guid context);
        void GetAll(uint count,[Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]float[] values);
    }

    sealed class SoftMaster {
        public float Gain { get; private set; }
        public int Applied { get; private set; }
        public string Error { get; private set; }
        internal void MirrorGain(float gain){Gain=gain;}
        internal void Mirror(EngineLink.Status status) {
            Gain=status.gain;Applied=status.applied;
            Error=status.audioError?L.T("Controlla le sessioni","Check sessions"):"";
        }
#if EDITOR
        public SoftMaster(string path){Gain=1;}
        public void Resume(Dictionary<string,ChannelVolume> channels){throw new InvalidOperationException();}
        public void Follow(Dictionary<string,ChannelVolume> channels){throw new InvalidOperationException();}
        public void Restore(Dictionary<string,ChannelVolume> channels){}
#else
        readonly ChannelRecovery recovery;
        bool releaseRequested;
        public SoftMaster(string path,Action<string,string> writer=null) {
            recovery=new ChannelRecovery(path,writer);
            Gain=1;
        }
        internal void SavePending() { recovery.Flush(false); }
        public static string Key(string endpoint,string session) {
            using(var sha=SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(endpoint+"\n"+session)));
        }
        public static string SessionKey(string endpoint,string session,string instance) {
            return Key(endpoint,session)+":"+Key(endpoint,instance);
        }
        public static float[] Scale(float[] source,float gain) {
            var values=new float[source.Length];
            for(int i=0;i<values.Length;i++)values[i]=source[i]*gain;
            return values;
        }
        // Tolerate small readback differences, but never confuse silence with a signal.
        static bool SameLevel(float actual,float expected) {
            if(actual==0 || expected==0)return actual==expected;
            return Math.Abs(actual-expected)<=.0001f;
        }
        internal static bool Matches(float[] a,float[] b) {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(!SameLevel(a[i],b[i]))return false;
            return true;
        }
        static float[] Read(ChannelVolume channel) {
            uint count; channel.Count(out count);
            if(count==0 || count>128)throw new COMException(L.T("Canali non disponibili.","Channels unavailable."));
            var values=new float[count]; channel.GetAll(count,values);
            foreach(float v in values)
                if(!(v>=0 && v<=1)) throw new COMException("Invalid channel level");
            return values;
        }
        static bool Scaled(float[] now,float[] baseline,float gain) {
            if(now.Length!=baseline.Length)return false;
            for(int i=0;i<now.Length;i++)
                if(!SameLevel(now[i],baseline[i]*gain))return false;
            return true;
        }
        static float? Ratio(float[] now,float[] baseline) {
            float max=baseline.Max();
            if(max<=0)return null;
            float gain=now.Max()/max;
            return gain<=1 && Scaled(now,baseline,gain) ? gain : (float?)null;
        }
        void Conflict() {
            Error=L.T("Sessione ambigua o modificata. Livelli conservati.",
                "Session changed or ambiguous. Levels left untouched.");
        }
        void Missing() {
            Error=L.T("Sessione audio non disponibile","Audio session unavailable");
        }
        // Old snapshots have no fader value. Wait for a coherent set of matching
        // sessions, including those first seen after startup. Do not pick a winner.
        public void Resume(Dictionary<string,ChannelVolume> channels) {
            if(recovery.Loaded && (recovery.Gain.HasValue || !recovery.HasEntries))return;
            try {
                recovery.Load();
                if(recovery.Gain.HasValue) { Gain=recovery.Gain.Value; return; }
                Error="";
                float? inferred=null;
                foreach(var pair in channels) {
                    var prior=recovery.Resolve(pair.Key,channels);
                    if(prior==null)continue;
                    if(prior==""){Conflict();return;}
                    var ratio=Ratio(Read(pair.Value),recovery.Get(prior).Baseline);
                    if(!ratio.HasValue || (inferred.HasValue && Math.Abs(inferred.Value-ratio.Value)>.0001f)) {
                        Conflict();return;
                    }
                    inferred=ratio;
                }
                if(inferred.HasValue) {
                    Gain=inferred.Value;
                    recovery.SetGain(Gain);
                    Error="";
                }
            } catch(COMException) { Missing(); }
            catch(Exception e) { Error=e.Message; }
        }

        // Do not change channels until all new baselines are in the journal.
        struct Write {
            public string Key;
            public ChannelVolume Channel;
            public ChannelRecovery.Entry Entry;
            public float[] Before, Values;
        }
        readonly List<Write> pending=new List<Write>();
        void Prepare(string key,ChannelVolume channel,Dictionary<string,ChannelVolume> channels,float value) {
            string prior=recovery.Resolve(key,channels);
            if(prior==""){Conflict();return;}
            if(prior==null && value==1)return;
            var now=Read(channel);
            ChannelRecovery.Entry entry;
            if(prior==null) {
                entry=new ChannelRecovery.Entry{Baseline=now,Factor=value,Pending=true};
                recovery.Track(key,null,entry);
            } else {
                entry=recovery.Get(prior);
                float? previous=entry.Factor ?? Ratio(now,entry.Baseline);
                bool same=previous.HasValue && Scaled(now,entry.Baseline,previous.Value);
                if(!same && prior==key && entry.Unverified.HasValue)
                    same=Scaled(now,entry.Baseline,entry.Unverified.Value);
                bool reset=(entry.Pending || prior!=key) && Matches(now,entry.Baseline);
                if(!same && !reset) {Conflict();return;}
                if(prior!=key)recovery.Track(key,prior,entry);
            }
            if(Scaled(now,entry.Baseline,value)) {
                if(value==1)recovery.Forget(key);
                else recovery.Confirm(entry,value);
                Applied++;
                return;
            }
            pending.Add(new Write{Key=key,Channel=channel,Entry=entry,Before=now,Values=Scale(entry.Baseline,value)});
        }
        bool Apply(Dictionary<string,ChannelVolume> channels,float value,bool checkpoint) {
            Applied=0; Error="";
            try {
                recovery.Load();
                Gain=value;
                recovery.SetGain(value);
                foreach(var pair in channels) {
                    try { Prepare(pair.Key,pair.Value,channels,value); }
                    catch(COMException) { Missing(); }
                }
                bool saved=recovery.Flush(true);
                foreach(var write in pending) {
                    try {
                        // File I/O may have let another mixer change this session.
                        if(saved && !Matches(Read(write.Channel),write.Before)) { Conflict();continue; }
                        Guid context=Guid.Empty;
                        write.Channel.SetAll((uint)write.Values.Length,write.Values,ref context);
                        write.Entry.Unverified=value;
                        if(!Matches(Read(write.Channel),write.Values)) {
                            Error=L.T("Livello non applicato","Level not applied");
                            continue;
                        }
                        if(value==1)recovery.Forget(write.Key);
                        else recovery.Confirm(write.Entry,value);
                        Applied++;
                    } catch(COMException) { Missing(); }
                }
                if(value==1)SavePending();
                else if(checkpoint)recovery.Checkpoint();
                return Applied>0 || Error=="";
            } catch(Exception e) { Error=e.Message;return false; }
            finally { pending.Clear(); }
        }
        public bool Set(Dictionary<string,ChannelVolume> channels,float value) {
            if(float.IsNaN(value) || float.IsInfinity(value))return false;
            // An explicit gesture may be the first event after leaving MIDI test.
            if(!recovery.Loaded || !recovery.Gain.HasValue) {
                Resume(channels);
                if(!recovery.Loaded || (!recovery.Gain.HasValue && !String.IsNullOrEmpty(Error)))return false;
            }
            value=Math.Min(1,Math.Max(0,value));
            releaseRequested=value==1;
            return Apply(channels,value,false);
        }
        public void Follow(Dictionary<string,ChannelVolume> channels) {
            if(Gain<1 || (releaseRequested && recovery.Loaded && recovery.HasEntries))
                Apply(channels,Gain,true);
        }
        public void Restore(Dictionary<string,ChannelVolume> channels) {
            if(!recovery.Loaded || !recovery.Gain.HasValue)return;
            releaseRequested=false;
            Apply(channels,1,true);
        }
#endif
    }
}
