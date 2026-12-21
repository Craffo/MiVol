using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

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
        readonly string file;
        readonly Dictionary<string,float[]> original=new Dictionary<string,float[]>();
        readonly Dictionary<string,float[]> last=new Dictionary<string,float[]>();
        bool loaded,dirty;
        public SoftMaster(string path) { file=path; Gain=1; }
        public static string Key(string endpoint,string session) {
            using(var sha=SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(endpoint+"\n"+session)));
        }
        public static float[] Scale(float[] source,float gain) {
            var values=new float[source.Length];
            for(int i=0;i<values.Length;i++)values[i]=source[i]*gain;
            return values;
        }
        internal static bool Matches(float[] a,float[] b) {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(Math.Abs(a[i]-b[i])>.0001f)return false;
            return true;
        }
        // Windows persists channel gains. Keep a local baseline for interrupted runs.
        void Load() {
            if(loaded)return;
            if(file!=null && File.Exists(file)) {
                var entries=new JavaScriptSerializer().Deserialize<Dictionary<string,float[]>>(File.ReadAllText(file));
                foreach(var e in entries)
                    if(e.Value!=null && e.Value.All(v=>v>=0 && v<=1))original[e.Key]=e.Value;
            }
            loaded=true;
        }
        void Flush() {
            if(!dirty || file==null)return;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if(original.Count==0)File.Delete(file);
            else {
                string temp=file+".tmp";
                File.WriteAllText(temp,new JavaScriptSerializer().Serialize(original));
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }
            dirty=false;
        }
        static float[] Read(ChannelVolume channel) {
            uint count; channel.Count(out count);
            if(count==0 || count>128)throw new COMException(L.T("Canali non disponibili.","Channels unavailable."));
            var values=new float[count]; channel.GetAll(count,values);return values;
        }
        public bool Set(Dictionary<string,ChannelVolume> channels,float value) {
            Error=""; Applied=0;
            try {
                Load();
                value=Math.Min(1,Math.Max(0,value));
                foreach(var pair in channels) {
                    try {
                        var now=Read(pair.Value);
                        float[] baseline,previous;
                        if(!original.TryGetValue(pair.Key,out baseline) || baseline.Length!=now.Length ||
                           (last.TryGetValue(pair.Key,out previous) && !Matches(now,previous))) {
                            if(value==1) {
                                if(original.Remove(pair.Key))dirty=true;
                                last.Remove(pair.Key); Applied++; continue;
                            }
                            original[pair.Key]=baseline=now; dirty=true;
                        }
                        // Persist before the first write. No disk I/O during normal fader motion.
                        Flush();
                        var scaled=Scale(baseline,value);
                        if(!Matches(now,scaled)) {
                            Guid context=Guid.Empty;
                            pair.Value.SetAll((uint)scaled.Length,scaled,ref context);
                            if(!Matches(Read(pair.Value),scaled)){Error=L.T("Livello non applicato","Level not applied");continue;}
                        }
                        if(value==1) { original.Remove(pair.Key); last.Remove(pair.Key); dirty=true; }
                        else last[pair.Key]=scaled;
                        Applied++;
                    } catch(COMException) { Error=L.T("Sessione audio non disponibile","Audio session unavailable"); }
                }
                Flush();
                if(Applied==0 && channels.Count>0)return false;
                Gain=value; return true;
            } catch(Exception e) { Error=e.Message; return false; }
        }
        // Recover an interrupted run only when the observed channels still share one gain.
        public void Resume(Dictionary<string,ChannelVolume> channels) {
            if(loaded || file==null || !File.Exists(file) || channels.Count==0)return;
            try {
                Load();
                foreach(var pair in channels) {
                    float[] baseline;
                    if(!original.TryGetValue(pair.Key,out baseline) || baseline.Length==0)continue;
                    var now=Read(pair.Value);
                    float max=baseline.Max();
                    if(max<=0 || now.Length!=baseline.Length)continue;
                    float ratio=now.Max()/max;
                    if(ratio>=0 && ratio<1 && Matches(now,Scale(baseline,ratio))) {
                        Gain=ratio;
                        last[pair.Key]=now;
                        return;
                    }
                }
            } catch(Exception e) { Error=e.Message; }
        }
        public void Follow(Dictionary<string,ChannelVolume> channels) {
            if(Gain<1)Set(channels,Gain);
            else if(last.Count>0 && channels.Keys.Any(last.ContainsKey))
                Set(channels,1); // The user released the fader while this output was away.
        }
        public void Restore(Dictionary<string,ChannelVolume> channels) {
            if(loaded && (last.Count>0 || Gain<1))Set(channels,1);
        }
    }
}
