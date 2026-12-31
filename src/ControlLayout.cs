using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace MiVol {
    public sealed class LayoutItem {
        public string Kind;
        public bool NewRow;
        // Absent in pre-Studio profiles. Both unset means a wrapping row layout.
        public int X=-1,Y=-1;
        public Binding Map=new Binding();
        internal int Number;
        internal string Caption {get{return Title+" "+Number;}}
        internal bool Continuous {get {return Kind!="Button";}}
        internal string Title {
            get {return Kind=="Knob"?L.T("Manopola","Knob"):Kind=="Button"?L.T("Tasto","Button"):"Fader";}
        }
        internal LayoutItem Copy() {return new LayoutItem{Kind=Kind,Number=Number,NewRow=NewRow,X=X,Y=Y,Map=Map.Copy()};}
        internal bool Accepts(string input) {
            if(String.IsNullOrEmpty(input))return false;
            var parts=input.Split(':');
            int ch,n;
            if(parts.Length!=3 || !Int32.TryParse(parts[1],out ch) || ch<1 || ch>16 ||
               !Int32.TryParse(parts[2],out n) || n<0 || n>127 || input!=parts[0]+":"+ch+":"+n)return false;
            return parts[0]=="CC" || (Continuous ? parts[0]=="Pitch" && n==0 : parts[0]=="Note");
        }
    }

    // A separate input namespace from the Mini. Position is presentation only.
    public sealed class ControlLayout {
        public bool Enabled;
        public string Port="";
        public string DisplayName="";
        public int Columns=8;
        public List<LayoutItem> Items=new List<LayoutItem>();
        Dictionary<string,int> routes;

        internal static ControlLayout Create(int sliders,int knobs,int buttons,int columns=8) {
            var layout=new ControlLayout{Enabled=true,Columns=columns};
            for(int i=0;i<sliders;i++)layout.Add("Fader");
            for(int i=0;i<knobs;i++)layout.Add("Knob");
            for(int i=0;i<buttons;i++)layout.Add("Button");
            return layout;
        }
        internal ControlLayout Copy() {
            return new ControlLayout{Enabled=Enabled,Port=Port,DisplayName=DisplayName,Columns=Columns,Items=Items.Select(c=>c.Copy()).ToList()};
        }
        internal void Add(string kind) {
            Items.Add(new LayoutItem{Kind=kind}); routes=null;
        }
        internal void Move(int from,int to) {
            var item=Items[from];
            Items.RemoveAt(from); Items.Insert(to,item);routes=null;
        }
        internal void Remove(int index) {Items.RemoveAt(index);routes=null;}
        internal void Validate() {
            if(Port==null || DisplayName==null || DisplayName.Length>32 || DisplayName.Any(Char.IsControl) || Items==null || Items.Count==0 || Columns<1 || Columns>8)
                throw new InvalidDataException(L.T("Layout non valido.","Invalid layout."));
            var lookup=new Dictionary<string,int>(StringComparer.Ordinal);
            for(int i=0;i<Items.Count;i++) {
                var cell=Items[i];
                if(cell==null || !(cell.Kind=="Fader" || cell.Kind=="Button" || cell.Kind=="Knob") || cell.Map==null)
                    throw new InvalidDataException(L.T("Tipo di controllo non valido.","Invalid control type."));
                var b=cell.Map;
                if(b.Input==null || b.Name==null || b.Target==null || b.Step<1 || b.Step>10 ||
                    !(b.Mode=="Direct" || b.Mode=="Relative" || b.Mode=="Pickup") ||
                    b.Target.StartsWith("channel:") ||
                    (b.Target!="" && (b.Target.StartsWith("key:") || b.Target.StartsWith("sys:") || b.Target.StartsWith("mute:"))==cell.Continuous) ||
                    (b.Input!="" && (!cell.Accepts(b.Input) || lookup.ContainsKey(b.Input))))
                    throw new InvalidDataException(L.T("Assegnazione non valida o duplicata.","Invalid or duplicate mapping."));
                if(b.Input!="")lookup.Add(b.Input,i);
            }
            StudioGrid.Validate(this);
            routes=lookup;
        }
        internal int Match(string input) {
            if(routes==null)Validate();
            int pos;
            return !String.IsNullOrEmpty(input) && routes.TryGetValue(input,out pos)?pos:-1;
        }
        internal bool Learn(int index,Packet p) {
            var item=Items[index];
            if(p==null || !item.Accepts(p.Input) || (!item.Continuous && !p.Press))return false;
            int duplicate=Match(p.Input);
            if(duplicate>=0 && duplicate!=index)return false;
            if(item.Map.Input!="")routes.Remove(item.Map.Input);
            routes[p.Input]=index;item.Map.Input=p.Input;
            return true;
        }
    }

    // The full surface and the layout editor share the same logical coordinates.
    sealed class LayoutGrid {
        public readonly Rectangle[] Cells;
        public readonly List<int> Starts=new List<int>();
        public int Pages {get{return Starts.Count-1;}}
        public int PageOf(int index) {
            int pos=Starts.BinarySearch(index);
            return pos>=0?pos:~pos-1;
        }
        public LayoutGrid(ControlLayout layout) {
            Cells=new Rectangle[layout.Items.Count];
            int sliders=0,knobs=0,buttons=0;
            foreach(var item in layout.Items)item.Number=item.Kind=="Fader"?++sliders:item.Kind=="Knob"?++knobs:++buttons;
            if(StudioGrid.IsFree(layout)) {
                Starts.Add(0);
                for(int index=0;index<Cells.Length;index++) {
                    var item=layout.Items[index];
                    int x=1104*item.X/layout.Columns,right=1104*(item.X+1)/layout.Columns;
                    Cells[index]=new Rectangle(32+x,154+44*item.Y,right-x-12,44*StudioGrid.Height(item.Kind)-12);
                }
                Starts.Add(Cells.Length);
                return;
            }
            int i=0;
            while(i<Cells.Length) {
                Starts.Add(i);
                int units=0;
                var rows=new List<int>();
                var heights=new List<int>();
                while(i<Cells.Length) {
                    var kind=layout.Items[i].Kind;
                    int height=kind=="Fader"?3:kind=="Knob"?2:1;
                    if(units+height>6)break;
                    int start=i++;
                    while(i<Cells.Length && i-start<layout.Columns && layout.Items[i].Kind==kind && !layout.Items[i].NewRow)i++;
                    rows.Add(i-start);heights.Add(height);units+=height;
                }
                int offset=Starts.Last(),y=154,used=0;
                int heightTotal=Math.Min(440,units*146);
                for(int r=0;r<rows.Count;r++) {
                    int next=154+heightTotal*(used+heights[r])/units;
                    for(int j=0;j<rows[r];j++) {
                        int x=1104*j/rows[r],right=1104*(j+1)/rows[r];
                        Cells[offset++]=new Rectangle(32+x,y,right-x-12,next-y-12);
                    }
                    y=next;used+=heights[r];
                }
            }
            Starts.Add(i);
        }
        public int Hit(int page,Point p) {
            for(int i=Starts[page];i<Starts[page+1];i++)if(Cells[i].Contains(p))return i;
            return -1;
        }
    }
}
