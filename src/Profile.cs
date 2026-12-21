using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiVol {
    public class Binding {
        public string Name = "", Target = "", Input = "", Mode = "Pickup";
        public int Ring, Lamp, Step=1;
        public bool Reverse,VirtualKeys;
        public override string ToString() { return Name; }
        public Binding Copy() { return (Binding)MemberwiseClone(); }
    }
    public class Profile {
        public int Version = 1;
        public ControlLayout Layout;
        internal bool Custom { get {return Layout!=null && Layout.Enabled;} }
        internal string CurrentPort {
            get {return Custom?Layout.Port:Port;}
            set {if(Custom)Layout.Port=value;else Port=value;}
        }
        internal bool Dial(int index) {return Custom?Layout.Items[index].Continuous:IsDial(index);}
        internal Binding At(int index) {return Custom?Layout.Items[index].Map:Slots[index];}
        internal void Assign(int index,Binding map) {
            if(Custom)Layout.Items[index].Map=map;else Slots[index]=map;
        }
        internal IEnumerable<Binding> Bindings {
            get {return Custom?Layout.Items.Select(cell=>cell.Map):Slots;}
        }
        internal string LabelAt(int index) {
            var name=L.Label(At(index));
            return Custom && name=="" ? Layout.Items[index].Caption : name;
        }
        public Lighting Lights=new Lighting();
        public string Port = "";
        public Binding[] Slots = new Binding[66];
        internal static string DataDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MiVol-LayoutPreview");
        public static string PathName {
            get { return Path.Combine(DataDirectory,"profile.json"); }
        }
        public static Profile Factory(bool sonar) {
            Profile p = new Profile();
            for (int b = 0; b < 2; b++) {
                string[] audio = b == 0 && sonar ?
                    new[]{"Media|sonar:Media","Chat|sonar:Chat","Brave|app:brave","Discord|app:discord","Spotify|app:spotify","Sistema|system","In primo piano|focus","Microfono|mic"} :
                    b == 0 ? new[]{"In primo piano|focus","Browser|app:chrome","Musica|app:spotify","Discord|app:discord","Teams|app:ms-teams","VLC|app:vlc","Sistema|system","Microfono|mic"} :
                    new[]{"Steam|app:steamwebhelper","VLC|app:vlc","Edge|app:msedge","Chrome|app:chrome","Firefox|app:firefox","Teams|app:ms-teams","OBS|app:obs64","Gaming|"+(sonar?"sonar:Gaming":"focus")};
                string[] keys = b == 0 ?
                    new[]{"Microfono|mute:mic","Audio|mute:master","Precedente|key:MediaPreviousTrack","Play / Pausa|key:MediaPlayPause","Successivo|key:MediaNextTrack","Cattura|sys:capture","Esplora file|sys:folder","Desktop|sys:desktop",
                    "Copia|key:Ctrl+C","Incolla|key:Ctrl+V","Annulla|key:Ctrl+Z","Ripeti|key:Ctrl+Y","Salva|key:Ctrl+S","Appunti|key:Win+V","Cerca|key:Ctrl+F","Cambia app|sys:previous"} :
                    new[]{"Nuova scheda|key:Ctrl+T","Riapri scheda|key:Ctrl+Shift+T","Indietro|key:Alt+Left","Avanti|key:Alt+Right","Ricarica|key:F5","Indirizzo|key:Ctrl+L","Preferiti|key:Ctrl+D","Download|key:Ctrl+J",
                    "A sinistra|key:Win+Left","A destra|key:Win+Right","Ingrandisci|key:Win+Up","Riduci|key:Win+Down","Desktop −|key:Win+Ctrl+Left","Desktop +|key:Win+Ctrl+Right","Impostazioni|key:Win+I","Gestione att.|key:Ctrl+Shift+Esc"};
                int start = b*33;
                for (int i = 0; i < 33; i++) {
                    string[] parts = (i < 8 ? audio[i] : i == 8 ? "Master|master" : i < 17 ? "Mute|channel:"+(i-9) : keys[i-17]).Split('|');
                    string input = i < 9 ? "CC:11:" + (i == 8 ? 9+b : 1+10*b+i) : "Note:11:" + (i-9+24*b);
                    p.Slots[start+i] = new Binding { Name=parts[0], Target=parts[1], Input=input,
                        Mode=i==8?"Direct":"Pickup" };
                }
            }
            return p;
        }
        public static bool IsDial(int index) { return index%33 < 9; }
        public int Match(string input) {
            if(String.IsNullOrEmpty(input))return -1;
            if(Custom)return Layout.Match(input);
            for(int i=0;i<Slots.Length;i++)if(Slots[i].Input==input)return i;
            return -1;
        }
        public void Validate() {
            if(Lights==null) Lights=new Lighting();
            Lights.Validate();
            if(Layout!=null)Layout.Validate();
            if (Version != (Layout==null?1:2) || Slots == null || Slots.Length != 66 || Port == null) throw new InvalidDataException(L.T("Profilo incompatibile.","Incompatible profile."));
            var seen = new HashSet<string>();
            foreach (Binding s in Slots) {
                if (s == null || s.Target == null || s.Name == null || s.Input == null || (s.Input != "" && !seen.Add(s.Input)))
                    throw new InvalidDataException(L.T("Assegnazione non valida o duplicata.","Invalid or duplicate mapping."));
                if (s.Target.StartsWith("channel:") && (s.Target.Length!=9 || s.Target[8]<'0' || s.Target[8]>'7'))
                    throw new InvalidDataException(L.T("Numero di canale non valido.","Invalid channel number."));
                if(s.Ring<0 || s.Ring>3 || s.Lamp<0 || s.Lamp>12 || s.Step<1 || s.Step>10)
                    throw new InvalidDataException(L.T("Valori dei controlli non validi.","Invalid control values."));
            }
        }
        public static Profile Load(string file) {
            var p = new JavaScriptSerializer().Deserialize<Profile>(File.ReadAllText(file));
            if (p == null) throw new InvalidDataException();
            p.Validate(); return p;
        }
        public void Save(string file) {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + ".tmp";
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(file)) File.Replace(temp, file, file+".bak");
            else File.Move(temp,file);
        }
    }
    class Packet {
        public string Input;
        public int Value;
        public bool Press;
        public string Physical;
        public int? Step, Bank;
        internal static readonly int[] Pads={89,90,40,41,42,43,44,45,87,88,91,92,86,93,94,95};
        // Normalize X-TOUCH MINI Mackie controls onto the existing two-bank profile.
        // LED feedback runs separately and never switches modes.
        public static Packet Decode(int data,bool mini,int bank) {
            int status=data&255, number=(data>>8)&127, v=(data>>16)&127;
            if(!mini) return Decode(data);
            if(status==0xe8) return new Packet {
                Physical="Pitch 9", Input="CC:11:"+(9+bank), Value=v, Press=v>0
            };
            if(status==0xb0 && number>=16 && number<=23) {
                int step=v&63;
                if(step==0) return null;
                return new Packet { Physical="CC 1/"+number, Input="CC:11:"+(number-15+10*bank),
                    Value=v, Press=true, Step=v>=64?-step:step };
            }
            if(status==0x90 || status==0x80) {
                bool down=status==0x90 && v!=0;
                string physical="Note 1/"+number;
                if(number==84 || number==85) return new Packet {
                    Physical=physical, Bank=number-84, Press=down, Value=v
                };
                int pad=Array.IndexOf(Pads,number);
                int pos=number>=32 && number<=39?number-32:pad>=0?8+pad:-1;
                if(pos>=0) return new Packet { Physical=physical, Input="Note:11:"+(24*bank+pos),
                    Value=down?v:0, Press=down };
            }
            return Decode(data);
        }
        // Generic mode reads the wire address, even on a Mini. Preserve the high
        // seven bits of pitch bend for the existing volume path.
        public static Packet Universal(int data) {
            if((data&240)!=224)return Decode(data);
            int v=(data>>16)&127;
            return new Packet{Input="Pitch:"+(1+(data&15))+":0",Value=v,Press=v!=0};
        }
        public static Packet Decode(int data) {
            int type = data & 240, n = (data >> 8)&127, v = (data >> 16)&127;
            if (type != 176 && type != 144 && type != 128) return null;
            return new Packet {Input = (type == 176 ? "CC:" : "Note:") + (1+(data&15)) + ":" + n,
                Value = type==128 ? 0 : v, Press = v>0 && type!=128};
        }
    }
    class Pickup {
        float? previous, last;
        string source;
        public float? Move(int value, float actual, string mode, string id) {
            float v = value/127f;
            if (mode == "Direct") return v;
            if (mode == "Relative") {
                int delta = value == 64 ? 0 : value > 64 ? value-128 : value;
                return Math.Max(0, Math.Min(1,actual + delta/100f));
            }
            if (source != id || (last.HasValue && Math.Abs(actual-last.Value) > .016f)) {
                previous = last = null; source = id;
            }
            bool close = Math.Abs(v-actual) < .02f;
            bool crossed = previous.HasValue && (previous.Value-actual)*(v-actual)<=0;
            previous = v;
            if (!last.HasValue && !crossed && !close) return null;
            last = v; return v;
        }
    }
}
