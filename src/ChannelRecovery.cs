using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Threading.Tasks;

namespace MiVol {
    // All keys are endpoint-scoped hashes. The v1 format used only a baseline,
    // keyed by logical ID for the first session and instance ID for duplicates.
    sealed class ChannelRecovery {
        internal sealed class Entry {
            public float[] Baseline {get;set;}
            public float? Factor {get;set;}
            public bool Pending {get;set;}
            // Only trust an unverified write during the same process lifetime.
            [ScriptIgnore] public float? Unverified {get;set;}
        }
        sealed class Snapshot {
            public int Version {get;set;}
            public float? Gain {get;set;}
            public Dictionary<string,Entry> Entries {get;set;}
        }
        readonly string file;
        Snapshot data;
        bool dirty, legacy, needBaseline;

        readonly Action<string,string> writeText;
        Task<Exception> saving;
        public ChannelRecovery(string path,Action<string,string> writer) {
            file=path;
            writeText=writer ?? File.WriteAllText;
        }
        public bool Loaded { get {return data!=null;} }
        public bool HasEntries { get {return data.Entries.Count!=0;} }
        public float? Gain { get {return data.Gain;} }
        public void SetGain(float gain) {
            if(data.Gain==gain)return;
            data.Gain=gain;
            dirty=true;
        }
        static bool Valid(float value) {return value>=0 && value<=1;}
        static InvalidDataException BadFile() {
            return new InvalidDataException(L.T("Dati di recupero non validi. Nessun livello modificato.",
                "Invalid recovery data. No levels changed."));
        }
        public void Load() {
            if(Loaded)return;
            var state=new Snapshot { Version=2, Entries=new Dictionary<string,Entry>() };
            if(file!=null && File.Exists(file)) {
                if(new FileInfo(file).Length>2097152)throw BadFile();
                var json=new JavaScriptSerializer { RecursionLimit=10 };
                var root=json.DeserializeObject(File.ReadAllText(file)) as Dictionary<string,object>;
                if(root==null)throw BadFile();
                if(root.ContainsKey("Version")) {
                    state=json.ConvertToType<Snapshot>(root);
                    if(state.Version!=2 || state.Entries==null || !state.Gain.HasValue || !Valid(state.Gain.Value))
                        throw BadFile();
                } else {
                    foreach(var item in root)
                        state.Entries.Add(item.Key,new Entry{Baseline=json.ConvertToType<float[]>(item.Value)});
                    legacy=state.Entries.Count!=0;
                }
                foreach(var pair in state.Entries) {
                    var item=pair.Value;
                    if(String.IsNullOrEmpty(pair.Key) || item==null || item.Baseline==null ||
                        item.Baseline.Length==0 || item.Baseline.Length>128 || !item.Baseline.All(Valid) ||
                        (item.Factor.HasValue && !Valid(item.Factor.Value)))throw BadFile();
                }
            }
            data=state;
        }
        // Exact instance first. Reuse an old logical ID only for a one-to-one
        // replacement. Never pair two concurrent sessions by enumeration order.
        public string Resolve(string key,Dictionary<string,ChannelVolume> live) {
            if(data.Entries.ContainsKey(key))return key;
            int split=key.IndexOf(':');
            if(split<0)return null;
            var logical=key.Substring(0,split);
            var instance=key.Substring(split+1);
            var prefix=logical+":";
            string found=null;
            foreach(string k in data.Entries.Keys) {
                if(live.ContainsKey(k))continue;
                if(k!=logical && k!=instance && !k.StartsWith(prefix,StringComparison.Ordinal))continue;
                if(found!=null)return "";
                found=k;
            }
            if(found!=null && live.Keys.Count(k=>k.StartsWith(prefix,StringComparison.Ordinal))>1)
                return "";
            return found;
        }
        public Entry Get(string key) {return data.Entries[key];}
        public void Track(string key,string previous,Entry entry) {
            if(previous!=null)data.Entries.Remove(previous);
            data.Entries.Add(key,entry);
            dirty=needBaseline=true;
        }
        public void Forget(string key) {
            if(data.Entries.Remove(key))dirty=true;
        }
        public void Confirm(Entry entry,float gain) {
            if(entry.Factor!=gain || entry.Pending)dirty=true;
            entry.Factor=gain;
            entry.Pending=false;
            entry.Unverified=null;
        }
        void Save(Snapshot state,bool backup) {
            if(state.Entries.Count==0 && state.Gain==1) {
                File.Delete(file);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            string temp=file+".tmp";
            writeText(temp,new JavaScriptSerializer().Serialize(state));
            if(File.Exists(file))File.Replace(temp,file,backup ? file+".v1.bak" : null);
            else File.Move(temp,file);
        }

        // Only the owner thread accesses data. The worker receives a frozen copy.
        // At most one save in progress. A busy scan leaves newer changes dirty
        // for the next scan, with no queue of intermediate fader positions.
        public void Checkpoint() {
            if(file==null || needBaseline || legacy) { Flush(false);return; }
            if(saving!=null) {
                if(!saving.IsCompleted)return;
                Exception failure=Finish();
                if(failure!=null)throw new IOException(L.T("Salvataggio non riuscito. Riprovo alla scansione.",
                    "Checkpoint failed. Retrying on the next scan."),failure);
            }
            if(!dirty)return;
            var copy=new Snapshot{Version=data.Version,Gain=data.Gain,Entries=new Dictionary<string,Entry>()};
            foreach(var pair in data.Entries) {
                var e=pair.Value;
                // Baseline arrays never change after capture. No COM references cross threads.
                copy.Entries.Add(pair.Key,new Entry{Baseline=e.Baseline,Factor=e.Factor,Pending=e.Pending});
            }
            saving=Task.Run<Exception>(delegate {
                try { Save(copy,false); return null; }
                catch(Exception e) { return e; }
            });
            dirty=false;
        }
        Exception Finish() {
            var failure=saving.Result;
            saving=null;
            if(failure!=null)dirty=true;
            return failure;
        }
        // Never let an older checkpoint land after a new baseline or cleanup.
        // An ordinary movement neither waits for storage nor starts another writer.
        public bool Flush(bool baselinesOnly) {
            if(baselinesOnly && !needBaseline)return false;
            if(saving!=null)Finish();
            if(!dirty)return false;
            if(file!=null)Save(data,legacy);
            dirty=needBaseline=legacy=false;
            return file!=null;
        }
    }
}
