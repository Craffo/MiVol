using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Xml;

namespace MiVol {
    sealed class LocalApp {
        public string Name,Key,Path;
        public bool Running,Audio;
        public string Status { get { return Audio?L.T("Sessione audio","Audio session"):Running?L.T("In esecuzione","Running"):L.T("Installata","Installed"); } }
    }
    sealed class AppCatalog {
        readonly Dictionary<string,LocalApp> apps=new Dictionary<string,LocalApp>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<LocalApp> Items { get { return apps.Values; } }
        public bool Has(string key) { return apps.ContainsKey(key); }
        internal void Add(string key,string name,string path,bool running,bool audio) {
            if(string.IsNullOrWhiteSpace(key) || key.Contains(",") || key.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            LocalApp app;
            if(!apps.TryGetValue(key,out app)) apps[key]=app=new LocalApp {Key=key,Name=key};
            if(!String.IsNullOrEmpty(name) && (app.Name==key || name.Length<app.Name.Length))app.Name=name;
            if(path!=null)app.Path=path;
            app.Running|=running; app.Audio|=audio;
        }
        // AppsFolder covers current-user shortcuts and Store packages without launching their targets.
        static object Get(object obj,string property,params object[] args) {
            return obj.GetType().InvokeMember(property,BindingFlags.GetProperty|BindingFlags.InvokeMethod,null,obj,args);
        }
        static void Release(object obj) { if(obj!=null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
        static string Property(object item,string name) { return Get(item,"ExtendedProperty","System."+name) as string ?? ""; }
        static string PackageExe(string root,string id) {
            if(!Local(root))return null;
            string manifest=Path.Combine(root,"AppxManifest.xml");
            if(!File.Exists(manifest))return null;
            using(var xml=XmlReader.Create(manifest,new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null})) {
                while(xml.Read()) {
                    if(xml.NodeType!=XmlNodeType.Element || xml.LocalName!="Application" || xml.GetAttribute("Id")!=id) continue;
                    string exe=xml.GetAttribute("Executable");
                    if(string.IsNullOrEmpty(exe))return null;
                    string full=Path.GetFullPath(Path.Combine(root,exe));
                    if(full.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))return full;
                }
            }
            return null;
        }
        static bool Local(string path) {
            return path!=null && path.Length>3 && path[1]==':' && path[2]=='\\' &&
                new DriveInfo(path.Substring(0,3)).DriveType==DriveType.Fixed;
        }
        void Installed() {
            object shell=null,dir=null,items=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true));
                dir=Get(shell,"NameSpace","shell:AppsFolder"); items=Get(dir,"Items");
                int n=(int)Get(items,"Count");
                for(int i=0;i<n;i++) {
                    object item=null;
                    try {
                        item=Get(items,"Item",i);
                        string path=Property(item,"Link.TargetParsingPath");
                        if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) {
                            string root=Property(item,"AppUserModel.PackageInstallPath");
                            if(root=="")continue;
                            string id=Property(item,"AppUserModel.ID");
                            path=PackageExe(root,id.Substring(id.LastIndexOf('!')+1));
                        }
                        if(!Local(path) || !path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) || !File.Exists(path))continue;
                        string key=Path.GetFileNameWithoutExtension(path);
                        if(new[]{"Update","uninstall","unins000","rundll32","msiexec"}.Contains(key,StringComparer.OrdinalIgnoreCase))continue;
                        Add(key,Get(item,"Name") as string,path,false,false);
                    } catch(Exception) { /* Stale shortcut or inaccessible package. */ }
                    finally { Release(item); }
                }
            } finally { Release(items); Release(dir); Release(shell); }
        }
        public static AppCatalog Read(string[] audio) {
            var result=new AppCatalog();
            try { result.Installed(); } catch(Exception) { /* AppsFolder may be unavailable on custom shells. */ }
            var audible=new HashSet<string>(audio,StringComparer.OrdinalIgnoreCase);
            using(var self=Process.GetCurrentProcess()) {
                int session=self.SessionId;
                foreach(var p in Process.GetProcesses()) using(p) {
                    try {
                        if(p.Id==self.Id || p.SessionId!=session)continue;
                        string key=p.ProcessName;
                        bool sound=audible.Contains(key);
                        if(!sound && !result.Has(key) && p.MainWindowHandle==IntPtr.Zero) {
                            string path=p.MainModule.FileName;
                            if(!Local(path) || path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))continue;
                            if(!File.Exists(path))continue;
                        }
                        result.Add(key,null,null,true,sound);
                    } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {} catch(NotSupportedException) {} catch(IOException) {}
                }
            }
            return result;
        }
        public static void Scan(string[] audio,Action<AppCatalog> done) {
            var worker=new Thread(new ThreadStart(delegate {
                AppCatalog result;
                try { result=Read(audio); } catch(Exception) {result=new AppCatalog();}
                done(result);
            })) {IsBackground=true,Name="MiVol app list"};
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }
        public static string[] Names(string id) {
            if(id.StartsWith("mute:"))id=id.Substring(5);
            if(id.StartsWith("app:"))return new[]{id.Substring(4)};
            if(id.StartsWith("group:"))return id.Substring(6).Split(',');
            return new string[0];
        }
        public int RemoveUnavailable(Profile profile) {
            int removed=0;
            IEnumerable<Binding> all=profile.Slots;
            foreach(var extra in profile.Additional)if(extra!=null)all=all.Concat(extra.Items.Select(cell=>cell.Map));
            if(profile.Layout!=null)all=all.Concat(profile.Layout.Items.Select(cell=>cell.Map));
            foreach(var binding in all) {
                if(Names(binding.Target).Any(k=>!Has(k))) {
                    binding.Target=""; binding.Name="Libero"; removed++;
                }
            }
            removed+=profile.Lights.Rules.RemoveAll(r=>!Has(r.App));
            return removed;
        }
    }
}
