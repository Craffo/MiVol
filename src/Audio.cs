using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace MiVol {
    // Core Audio. Unused COM slots are deliberately left as placeholders.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Devices {
        void Enumerate(int flow, uint mask, out DeviceList list);
        void Default(int flow, int role, out Device endpoint);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface DeviceList {
        void Count(out int count);
        void Item(int index, out Device device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device {
        void Activate(ref Guid iid, uint ctx, IntPtr param, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        void Properties(int mode, out Properties store);
        void Id([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [StructLayout(LayoutKind.Sequential)] struct Key { public Guid fmt; public int pid; }
    [StructLayout(LayoutKind.Explicit, Size=24)] struct Variant {
        [FieldOffset(0)] public ushort type;
        [FieldOffset(8)] public IntPtr ptr;
    }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Properties { void Unused1(); void Unused2(); void Get(ref Key key, out Variant value); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoint {
        void Register(); void Unregister(); void Channels(); void SetDb();
        void Volume(float value, ref Guid context);
        void GetDb(); void Read(out float value);
        void SetChannelDb(); void SetChannel(); void GetChannelDb(); void GetChannel();
        void Mute(int value, ref Guid context);
        void Muted(out int value);
        void Steps(); void StepUp(); void StepDown(); void Hardware();
        void Range(out float low,out float high,out float increment);
    }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface SessionManager { void Control(); void Volume(); void Enumerate(out SessionList sessions); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface SessionList { void Count(out int count); void Item(int i, [MarshalAs(UnmanagedType.IUnknown)] out object control); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Session {
        void State(out int state); void Name(); void SetName(); void Icon(); void SetIcon();
        void Group(); void SetGroup(); void Register(); void Unregister(); void Identifier([MarshalAs(UnmanagedType.LPWStr)]out string id); void Instance([MarshalAs(UnmanagedType.LPWStr)]out string id);
        void Pid(out int pid);
        [PreserveSig] int IsSystem();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface SimpleVolume {
        void Volume(float value, ref Guid context); void Read(out float value);
        void Mute(int value, ref Guid context); void Muted(out int value);
    }

    class Level {
        public float Value;
        public bool Muted;
    }
    class Audio : IDisposable {
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant value);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out int pid);
        static void Drop(object obj) { if (obj != null) Marshal.ReleaseComObject(obj); }
        readonly Dictionary<string,List<object>> groups = new Dictionary<string,List<object>>(StringComparer.OrdinalIgnoreCase);
        readonly List<object> held = new List<object>();
        public readonly Dictionary<string,string> Names = new Dictionary<string,string>();
        string focus;
        public string Error = "";
        public string MasterName = "";
        public bool FixedVolume;
        internal ChannelVolume OwnChannel;
        public readonly Dictionary<string,ChannelVolume> Channels=new Dictionary<string,ChannelVolume>();
        public SoftMaster Software;
        string outputId="";
        public bool HasOutput { get { return !String.IsNullOrEmpty(outputId); } }
        public void TakeOver(Audio old,bool active=true) {
            Software=old.Software;
            if(Software==null || !active)return;
            // A switch is not an exit. The old device may still be playing.
            // Keep its per-endpoint baselines, and only write to the new snapshot.
            Software.Resume(Channels);
            Software.Follow(Channels);
        }
        [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int id);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle process,uint flags,StringBuilder name,ref int length);

        // Query just the requested process. Framework ProcessName can enumerate the full process list.
        internal static string ProcessName(int pid) {
            if(pid<=0)return "";
            using(var h=OpenProcess(0x1000,false,pid)) {
                if(!h.IsInvalid) {
                    int length=512;
                    var path=new StringBuilder(length);
                    if(QueryFullProcessImageName(h,0,path,ref length))
                        return Path.GetFileNameWithoutExtension(path.ToString());
                }
            }
            try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName; }
            catch (Exception) { return ""; }
        }
        internal static int ActivePid() {
            int pid; GetWindowThreadProcessId(GetForegroundWindow(),out pid);
            return pid;
        }
        public static string Foreground() {
            return ProcessName(ActivePid());
        }
        public string Focus {
            get {
                int pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                if (pid != 0 && pid != self) focus = "app:" + ProcessName(pid);
                return focus ?? "";
            }
        }
        readonly int self = Process.GetCurrentProcess().Id;
        void Bind(string id, object obj) {
            if (!groups.ContainsKey(id)) groups[id] = new List<object>();
            if (!groups[id].Contains(obj)) groups[id].Add(obj);
        }
        static string Name(Device device) {
            Properties store = null;
            try {
                device.Properties(0, out store);
                Key key = new Key { fmt = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
                Variant value; store.Get(ref key, out value);
                try { return value.type == 31 ? Marshal.PtrToStringUni(value.ptr) : ""; }
                finally { PropVariantClear(ref value); }
            } finally { Drop(store); }
        }
        static object Activate(Device d, Type t) {
            Guid iid = t.GUID; object obj;
            d.Activate(ref iid, 23, IntPtr.Zero, out obj);
            return obj;
        }
        void Apps(Device device,bool current) {
            object obj = null; SessionList sessions = null;
            try {
                obj = Activate(device, typeof(SessionManager));
                ((SessionManager)obj).Enumerate(out sessions);
                int count; sessions.Count(out count);
                for (int i = 0; i < count; ++i) {
                    object item = null;
                    try {
                        sessions.Item(i, out item);
                        Session s = (Session)item;
                        int pid, state; s.State(out state); if (state == 2) continue;
                        s.Pid(out pid);
                        string name = pid == 0 ? "" : ProcessName(pid);
                        string id = s.IsSystem() == 0 ? "system" : "app:" + name;
                        if (id == "app:" || !(item is SimpleVolume)) continue;
                        if (id != "system") Names[id] = name + ".exe";
#if !EDITOR
                        if(current && item is ChannelVolume) {
                            try {
                                string session,instance; s.Identifier(out session); s.Instance(out instance);
                                if(String.IsNullOrEmpty(session) || String.IsNullOrEmpty(instance))
                                    Error=L.T("Sessione senza identificativo. Master app escluso per questa sessione.",
                                        "Missing session ID. App master skipped this session.");
                                else {
                                    string key=SoftMaster.SessionKey(outputId,session,instance);
                                    if(!Channels.ContainsKey(key))Channels.Add(key,(ChannelVolume)item);
                                    if(pid==self)OwnChannel=(ChannelVolume)item;
                                }
                            } catch(COMException) {
                                Error=L.T("Identità della sessione non disponibile.","Session identity unavailable.");
                            }
                        }
#endif
                        Bind(id, item); held.Add(item); item = null;
                    } catch (COMException) { }
                    finally { Drop(item); }
                }
            } finally { Drop(sessions); Drop(obj); }
        }
        static string DefaultId(Devices devices, int flow) {
            Device d = null;
            try { devices.Default(flow, 1, out d); string id; d.Id(out id); return id; }
            catch (COMException) { return ""; }
            finally { Drop(d); }
        }
        public void Refresh() {
            Dispose(); Error = ""; MasterName=outputId=""; FixedVolume=false;
            Devices devices = null;
            try {
                devices = (Devices)new Enumerator();
                for (int flow = 0; flow < 2; flow++) {
                    string current = DefaultId(devices, flow);
                    DeviceList list = null;
                    try {
                        devices.Enumerate(flow, 1, out list);
                        int count; list.Count(out count);
                        for (int i = 0; i < count; ++i) {
                            Device d = null;
                            try {
                                list.Item(i, out d); string id; d.Id(out id);
                                string name = Name(d);
                                string key = "device:" + id;
                                object endpoint = Activate(d, typeof(Endpoint));
                                held.Add(endpoint); Bind(key, endpoint);
                                Names[key] = (flow == 0 ? "OUT  " : "IN  ") + name;
                                if (id == current) {
                                    Bind(flow == 0 ? "master" : "mic", endpoint);
                                    if(flow==0) {
                                        MasterName=name;outputId=id;
                                        try { float low,high,step; ((Endpoint)endpoint).Range(out low,out high,out step); FixedVolume=low==high; }
                                        catch(COMException) {}
                                    }
                                }
                                if (flow == 0) {
                                    foreach (string bus in new [] { "Gaming","Chat","Media","Aux" })
                                        if (name.IndexOf("Sonar - " + bus, StringComparison.OrdinalIgnoreCase) >= 0)
                                            Bind("sonar:" + bus, endpoint);
                                    Apps(d,id==current);
                                }
                            } catch (COMException ex) { Error = ex.Message; }
                            finally { Drop(d); }
                        }
                    } finally { Drop(list); }
                }
            } catch (Exception ex) { Error = ex.Message; }
            finally { Drop(devices); }
        }
        bool Resolve(string id,out List<object> items) {
            if(id.StartsWith("group:") && !groups.ContainsKey(id)) {
                var combined=new List<object>();
                foreach(string name in id.Substring(6).Split(',')) {
                    List<object> apps;
                    if(groups.TryGetValue("app:"+name.Trim(),out apps))
                        foreach(var item in apps) if(!combined.Contains(item)) combined.Add(item);
                }
                groups[id]=combined;
            }
            return groups.TryGetValue(id=="focus"?Focus:id,out items) && items.Count>0;
        }
        public Level Read(string id) {
            List<object> items;
            if(id=="softmaster" && Software!=null) {
                // Keep accepting fader movements while Windows has no endpoint.
                Level main=Read("master") ?? new Level();
                main.Value=Software.Gain;
                return main;
            }
            if (!Resolve(id,out items)) return null;
            Level level = null;
            foreach (object obj in items) {
                try {
                    float v; int m;
                    Endpoint e = obj as Endpoint;
                    if (e != null) { e.Read(out v); e.Muted(out m); }
                    else { SimpleVolume s = (SimpleVolume)obj; s.Read(out v); s.Muted(out m); }
                    if (level == null) level = new Level { Muted = true };
                    level.Value = Math.Max(level.Value, v); level.Muted &= m != 0;
                } catch (COMException ex) { Error = ex.Message; }
            }
            return level;
        }
        public bool Write(string id, float? volume, bool? mute) {
#if EDITOR
            throw new InvalidOperationException();
#else
            List<object> items;
            if(id=="softmaster" && Software!=null) {
                if(volume.HasValue && !Software.Set(Channels,volume.Value))return false;
                return !mute.HasValue || Write("master",null,mute);
            }
            if (!Resolve(id,out items)) return false;
            Guid context = Guid.Empty; bool ok = false;
            foreach (object obj in items) {
                try {
                    Endpoint e = obj as Endpoint;
                    if (volume.HasValue) {
                        float v = Math.Max(0, Math.Min(1, volume.Value));
                        if (e != null) e.Volume(v, ref context); else ((SimpleVolume)obj).Volume(v, ref context);
                    }
                    if (mute.HasValue) {
                        int m = mute.Value ? 1 : 0;
                        if (e != null) e.Mute(m, ref context); else ((SimpleVolume)obj).Mute(m, ref context);
                    }
                    ok = true;
                } catch (COMException ex) { Error = ex.Message; }
            }
            return ok;
#endif
        }
        public void Dispose() {
            OwnChannel=null; Channels.Clear(); groups.Clear(); Names.Clear();
            foreach (object o in held) Drop(o);
            held.Clear();
        }
    }
}
