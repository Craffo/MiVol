using System;
using System.IO;
using System.Linq;

namespace MiVol {
    // One freely arranged page. The underlying item list stays in routing order.
    // Larger devices continue to use the original paged, wrapping layout.
    internal static class StudioGrid {
        internal const int Units=10;
        internal static int Height(string kind) {
            switch(kind) {
                case "Fader": return 8;
                case "Knob": return 4;
                case "Button": return 2;
                default: return 0;
            }
        }
        internal static bool IsFree(ControlLayout d) {
            return d.Items.Count>0 && d.Items[0].X>=0;
        }
        internal static void Rows(ControlLayout d) {
            foreach(var item in d.Items)item.X=item.Y=-1;
        }
        internal static void Validate(ControlLayout d) {
            bool free=IsFree(d);
            if(free && d.Items.Count>d.Columns*(Units/2))throw InvalidPosition();
            foreach(var item in d.Items) {
                if(free ? !Fits(d,item.Kind,item.X,item.Y,item) : item.X!=-1 || item.Y!=-1)
                    throw InvalidPosition();
            }
        }
        static InvalidDataException InvalidPosition() {
            return new InvalidDataException(L.T("Posizione non valida o comandi sovrapposti.","Invalid position or overlapping controls."));
        }
        static bool Fits(ControlLayout d,string kind,int x,int y,LayoutItem except=null) {
            int height=Height(kind);
            if(height==0 || x<0 || x>=d.Columns || y<0 || y>Units-height)return false;
            foreach(var item in d.Items) {
                if(item!=except && item.X==x && item.Y<y+height && y<item.Y+Height(item.Kind))return false;
            }
            return true;
        }
        internal static bool Move(ControlLayout d,int index,int x,int y) {
            if(!IsFree(d) || index<0 || index>=d.Items.Count)return false;
            var item=d.Items[index];
            if(!Fits(d,item.Kind,x,y,item)) {
                var target=d.Items.Find(c=>c.X==x && c.Y==y);
                if(target==null || Height(target.Kind)!=Height(item.Kind))return false;
                target.X=item.X;target.Y=item.Y;
            }
            item.X=x;item.Y=y;
            return true;
        }
        internal static bool AddAt(ControlLayout d,string kind,int x,int y) {
            if((d.Items.Count>0 && !IsFree(d)) || !Fits(d,kind,x,y))return false;
            d.Add(kind);
            var added=d.Items[d.Items.Count-1];
            added.X=x;added.Y=y;
            return true;
        }
        static bool Place(ControlLayout d,LayoutItem item) {
            for(int y=0;y<=Units-Height(item.Kind);y++)
                for(int x=0;x<d.Columns;x++)
                    if(Fits(d,item.Kind,x,y,item)) {
                        item.X=x;item.Y=y;
                        return true;
                    }
            return false;
        }
        internal static bool Add(ControlLayout d,string kind) {
            if(d.Items.Count>0 && !IsFree(d))return false;
            var added=new LayoutItem{Kind=kind};
            return Place(d,added) && AddAt(d,kind,added.X,added.Y);
        }
        internal static bool Resize(ControlLayout d,int columns) {
            if(columns<1 || columns>8 || (d.Items.Count>0 && !IsFree(d)))return false;
            if(columns>=d.Columns) {d.Columns=columns;return true;}
            // Only relocate controls whose column is disappearing. Try tall controls first.
            var trial=d.Copy();trial.Columns=columns;
            foreach(var item in trial.Items.Where(c=>c.X>=columns).OrderByDescending(c=>Height(c.Kind)))
                if(!Place(trial,item))return false;
            for(int i=0;i<d.Items.Count;i++) {
                d.Items[i].X=trial.Items[i].X;d.Items[i].Y=trial.Items[i].Y;
            }
            d.Columns=columns;
            return true;
        }
        // 0: centered buttons, 1: evenly spaced, 2: stacked to the right.
        internal static bool Arrange(ControlLayout d,int pattern) {
            if(pattern<0 || pattern>2 || d.Items.Count==0 || d.Items.Count>40)return false;
            var faders=d.Items.FindAll(c=>c.Kind=="Fader");
            var knobs=d.Items.FindAll(c=>c.Kind=="Knob");
            var buttons=d.Items.FindAll(c=>c.Kind=="Button");
            int controls=faders.Count+knobs.Count;
            if(controls+buttons.Count!=d.Items.Count)return false;
            bool side=pattern==2 && controls>0 && buttons.Count>0;
            int strips=side?(buttons.Count+4)/5:0;
            int main=Math.Min(8-strips,controls);
            if(faders.Count+(knobs.Count+1)/2>main)return false;
            int height=faders.Count>0 || knobs.Count>main?8:knobs.Count>0?4:0;
            int width=side?main+strips:Math.Max(main,Math.Min(8,buttons.Count));
            if(!side && (Units-height)/2*width<buttons.Count)return false;

            // Commit positions only after every group is known to fit.
            d.Columns=width;
            for(int i=0;i<faders.Count;i++) {
                faders[i].X=i;faders[i].Y=0;
            }
            int knobWidth=main-faders.Count;
            for(int i=0;i<knobs.Count;i++) {
                knobs[i].X=faders.Count+i%knobWidth;knobs[i].Y=4*(i/knobWidth);
            }
            for(int i=0;i<buttons.Count;i++) {
                var item=buttons[i];
                if(side) {
                    int count=Math.Min(5,buttons.Count-i/5*5);
                    item.X=main+i/5;
                    item.Y=count==1?4:Space(i%5,count,9);
                } else {
                    int count=Math.Min(width,buttons.Count-i/width*width);
                    item.X=pattern==1 && count>1?Space(i%width,count,width):(width-count)/2+i%width;
                    item.Y=height+2*(i/width);
                }
            }
            return true;
        }
        static int Space(int i,int count,int span) {
            return (i*(span-1)+(count-1)/2)/(count-1);
        }
    }
}
