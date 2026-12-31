using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace MiVol {
    // Shared controllers describe the physical surface only. Never deserialize a
    // community file as a local Profile, or copy a Binding to the wire format.
    sealed class ControllerTemplate {
        const string Schema="MiVol.Controller/1";
        const string FreeSchema="MiVol.Controller/2";
        internal const int Limit=256*1024;
        internal string Model,Mode;
        internal string[] Ports;
        internal ControlLayout Layout;
        internal string LocalFile;
        internal string Title {get{return Model+"   ·   "+Mode;}}
        public override string ToString() {return Title;}
        internal static string Key(string port) {
            if(String.IsNullOrEmpty(port))return "";
            string name=Regex.Replace(port.Trim(),@"^\d+\s*-\s*","");
            return Regex.Replace(name.ToUpperInvariant(),@"[\s_\-\[\]\(\)/]+","");
        }
        internal bool Matches(string port) {
            string key=Key(port);
            return key!="" && Ports.Any(alias=>Key(alias)==key);
        }
        static InvalidDataException Bad() {
            return new InvalidDataException(L.T("Profilo controller non valido o incompatibile.","Invalid or incompatible controller profile."));
        }
        static Dictionary<string,object> Fields(object value,params string[] allowed) {
            var fields=value as Dictionary<string,object>;
            if(fields==null || fields.Keys.Any(k=>!allowed.Contains(k)))throw Bad();
            return fields;
        }
        static T Get<T>(Dictionary<string,object> data,string key,T fallback) {
            object obj;
            if(!data.TryGetValue(key,out obj))return fallback;
            if(!(obj is T))throw Bad();
            return (T)obj;
        }
        static string Clean(string value,int length) {
            if(String.IsNullOrWhiteSpace(value) || value.Length>length ||
                value.Any(c=>Char.IsControl(c) || Char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))throw Bad();
            return value.Trim();
        }
        internal static object ParseJson(string text) {
            if(text==null || text.Length>Limit)throw Bad();
            return new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=10}.DeserializeObject(text);
        }
        internal static ControllerTemplate Parse(string text) {
            var data=Fields(ParseJson(text),"Format","Model","Mode","Ports","Columns","Controls");
            var ports=Get<object[]>(data,"Ports",null);
            var items=Get<object[]>(data,"Controls",null);
            string schema=Get(data,"Format","");
            bool free=schema==FreeSchema;
            if((schema!=Schema && !free) || ports==null || ports.Length>12 ||
                items==null || items.Length<1 || items.Length>512)throw Bad();
            var layout=new ControlLayout{Enabled=true,Columns=Get(data,"Columns",0)};
            foreach(object raw in items) {
                var cell=free?Fields(raw,"Kind","X","Y","NewRow","Input","Response","Step","Reverse"):
                    Fields(raw,"Kind","NewRow","Input","Response","Step","Reverse");
                int x=Get(cell,"X",-1),y=Get(cell,"Y",-1);
                if(free && (x<0 || y<0))throw Bad();
                string input=Get<string>(cell,"Input",null);
                if(input==null || input.Length>16)throw Bad();
                layout.Items.Add(new LayoutItem{Kind=Get(cell,"Kind",""),NewRow=Get(cell,"NewRow",false),X=x,Y=y,
                    Map=new Binding{Input=input,Mode=Get(cell,"Response","Pickup"),Step=Get(cell,"Step",1),
                        Reverse=Get(cell,"Reverse",false)}});
            }
            layout.Validate();
            var aliases=ports.Select(p=>Clean(p as string,64)).ToArray();
            if(aliases.Any(a=>Key(a).Length<3) || aliases.Select(Key).Distinct().Count()!=aliases.Length)throw Bad();
            return new ControllerTemplate{Model=Clean(Get(data,"Model",""),64),Mode=Clean(Get(data,"Mode",""),48),
                Ports=aliases,Layout=layout};
        }
        internal static string Export(ControlLayout layout,string model,string mode,string[] aliases) {
            var serializer=new JavaScriptSerializer();
            layout.Validate();
            bool free=StudioGrid.IsFree(layout);
            var rows=layout.Items.Select(c=>free?
                serializer.Serialize(new {c.Kind,c.X,c.Y,c.NewRow,c.Map.Input,Response=c.Map.Mode,c.Map.Step,c.Map.Reverse}):
                serializer.Serialize(new {c.Kind,c.NewRow,c.Map.Input,Response=c.Map.Mode,c.Map.Step,c.Map.Reverse}));
            string json="{\n  \"Format\": \""+(free?FreeSchema:Schema)+"\",\n  \"Model\": "+serializer.Serialize(model)+
                ",\n  \"Mode\": "+serializer.Serialize(mode)+",\n  \"Ports\": "+serializer.Serialize(aliases)+
                ",\n  \"Columns\": "+layout.Columns+",\n  \"Controls\": [\n    "+String.Join(",\n    ",rows)+"\n  ]\n}\n";
            Parse(json);
            return json;
        }
        internal string Serialize() {return Export(Layout,Model,Mode,Ports);}
        internal ControlLayout ApplyTo(string port) {
            var layout=Layout.Copy();layout.Port=port;layout.Enabled=true;return layout;
        }
        internal static string Read(Stream stream) {
            using(var reader=new StreamReader(stream,new UTF8Encoding(false,true))) {
                var chars=new char[Limit+1];int n=reader.ReadBlock(chars,0,chars.Length);
                if(n>Limit)throw Bad();
                return new string(chars,0,n);
            }
        }
        internal static ControllerTemplate Load(string path) {
            using(var file=File.OpenRead(path)) {
                if(file.Length>Limit)throw Bad();
                return Parse(Read(file));
            }
        }
    }

    sealed class ControllerLibrary {
        internal readonly List<ControllerTemplate> All=new List<ControllerTemplate>();
        internal int Skipped;
        internal static string Folder {get{return Path.Combine(Profile.DataDirectory,"Controllers");}}
        internal ControllerLibrary() {
            var assembly=Assembly.GetExecutingAssembly();
            foreach(string resource in assembly.GetManifestResourceNames().Where(n=>n.StartsWith("Controllers.")).OrderBy(n=>n)) {
                using(var stream=assembly.GetManifestResourceStream(resource))
                    All.Add(ControllerTemplate.Parse(ControllerTemplate.Read(stream)));
            }
            try {
                if(!Directory.Exists(Folder))return;
                foreach(string file in Directory.EnumerateFiles(Folder,"*.mivol.json")) {
                    try {
                        var template=ControllerTemplate.Load(file);template.LocalFile=file;All.Add(template);
                    } catch(Exception) {Skipped++;}
                }
            } catch(IOException) {Skipped++;} catch(UnauthorizedAccessException) {Skipped++;}
        }
        internal ControllerTemplate Install(ControllerTemplate item) {
            string json=item.Serialize();
            var found=All.FirstOrDefault(c=>c.Title==item.Title && c.Serialize()==json);
            if(found!=null)return found;
            Directory.CreateDirectory(Folder);
            string file=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".mivol.json");
            File.WriteAllText(file,json,new UTF8Encoding(false));
            item.LocalFile=file;All.Add(item);return item;
        }
        internal void Remove(ControllerTemplate item) {
            if(!All.Contains(item) || item.LocalFile==null)return;
            File.Delete(item.LocalFile);All.Remove(item);
        }
        internal List<ControllerTemplate> Matches(string port) {
            if(Midi.IsMini(port))return new List<ControllerTemplate>();
            return All.Where(c=>c.Matches(port)).ToList();
        }
        internal string Detect(string[] ports) {
            // Do not guess which port the user intends when multiple known devices coexist.
            var known=ports.Where(p=>Midi.IsMini(p) || Matches(p).Count>0).Take(2).ToArray();
            return known.Length==1?known[0]:ports.Length==1?ports[0]:"";
        }
        internal string Describe(string[] ports) {
            string port=Detect(ports);
            if(port=="")return ports.Length>0?L.T("Più ingressi disponibili. Scegli la porta in Layout.","Multiple inputs. Choose a port in Layout."):
                L.T("Puoi configurare il mixer anche offline.","You can also configure your layout offline.");
            var matches=Matches(port);
            string name=Midi.IsMini(port)?"X-TOUCH MINI":matches.Count==1?matches[0].Title:port;
            return L.T("Rilevato   ·   ","Detected   ·   ")+name+(matches.Count>1?L.T("   ·   Scegli un profilo","   ·   Choose a profile"):"");
        }
    }

    // Public, read-only catalogue. Fetch only after a click. Never follow URLs supplied in a file.
    static class CommunityCatalog {
        const string Root="https://raw.githubusercontent.com/Craffo/MiVol/main/profiles/community/";
        internal static string[] Names(string json) {
            var list=ControllerTemplate.ParseJson(json) as object[];
            if(list==null || list.Length>500 || list.Any(n=>!(n is string) ||
                !Regex.IsMatch((string)n,@"\A[a-z0-9][a-z0-9-]{0,62}\z")))
                throw new InvalidDataException(L.T("Indice non valido.","Invalid catalogue."));
            return list.Cast<string>().Distinct().OrderBy(x=>x).ToArray();
        }
        internal static string Fetch(string slug) {
            if(slug!=null && !Regex.IsMatch(slug,@"\A[a-z0-9][a-z0-9-]{0,62}\z"))throw new InvalidDataException();
            var request=(HttpWebRequest)WebRequest.Create(Root+(slug==null?"index.json":slug+".mivol.json"));
            request.AllowAutoRedirect=false;request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            request.Timeout=request.ReadWriteTimeout=10000;
            request.UserAgent="MiVol-ControllerLibrary";
            using(var response=(HttpWebResponse)request.GetResponse()) {
                if(response.StatusCode!=HttpStatusCode.OK || response.ContentLength>ControllerTemplate.Limit)
                    throw new InvalidDataException();
                using(var stream=response.GetResponseStream())return ControllerTemplate.Read(stream);
            }
        }
    }
}
