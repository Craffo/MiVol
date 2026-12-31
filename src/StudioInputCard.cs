using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    // All status data is supplied by the editor. The diagram is a read-only
    // thumbnail of the first page, not another MIDI listener or level meter.
    sealed class StudioInputCard:Control {
        internal enum State {Available,Online,Offline,Conflict,Unavailable}
        readonly bool hc=SystemInformation.HighContrast;
        readonly int index;
        readonly float factor;
        readonly Font code,heading,role,info;
        readonly string input,description;
        string title="",detail="";
        State status;
        bool mini;
        ControlLayout layout;
        LayoutGrid grid;

        internal StudioInputCard(int slot,float scale) {
            index=slot;
            factor=scale;
            input="IN "+(slot+1).ToString("00");
            description=slot==0?L.T("PRINCIPALE","PRIMARY"):L.T("SECONDARIO","SECONDARY");
            code=new Font("Consolas",20*scale,FontStyle.Bold,GraphicsUnit.Pixel);
            heading=new Font("Segoe UI Semibold",18*scale,GraphicsUnit.Pixel);
            role=new Font("Segoe UI Semibold",11*scale,GraphicsUnit.Pixel);
            info=new Font("Segoe UI",14*scale,GraphicsUnit.Pixel);
            SetStyle(ControlStyles.SupportsTransparentBackColor|ControlStyles.UserPaint|
                ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            TabStop=false;BackColor=Color.Transparent;
            AccessibleRole=AccessibleRole.StaticText;
        }
        internal void Describe(State state,string name,string context,bool isMini,ControlLayout source) {
            if(status==state && title==name && detail==context && mini==isMini && layout==source)return;
            status=state;title=name;detail=context;mini=isMini;
            if(layout!=source) {
                layout=source;
                // LayoutGrid numbers its input cells, so never pass the live profile.
                grid=layout==null||layout.Items.Count==0?null:new LayoutGrid(layout.Copy());
            }
            AccessibleName=input+"   "+description+"   "+title;
            AccessibleDescription=detail;
            Invalidate();
        }
        int P(int n) {return (int)Math.Round(factor*n);}
        Rectangle Area(int x,int y,int w,int h) {return new Rectangle(P(x),P(y),P(w),P(h));}
        static Color Ink(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}

        protected override void OnPaint(PaintEventArgs e) {
            if(Width<4 || Height<4)return;
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var r=new Rectangle(1,1,Width-3,Height-4);
            bool empty=status==State.Available;
            Color fg=hc?SystemColors.WindowText:empty?StudioChrome.Dim:Ink(0xf4f6fa);
            Color soft=hc?SystemColors.WindowText:empty?StudioChrome.Dim:Ink(0xc3ced8);
            Color accent=hc?fg:empty?StudioChrome.Dim:status==State.Online?Ink(0x86ebbd):
                status==State.Unavailable?Ink(0xff9a9f):Ink(0xffc16e);
            if(hc) {
                g.FillRectangle(SystemBrushes.Window,r);
                g.DrawRectangle(SystemPens.WindowText,r);
            } else {
                int radius=P(11);
                var edge=r;edge.Offset(0,1);
                using(var path=StudioChrome.Round(edge,radius))
                using(var pen=new Pen(Color.FromArgb(180,Color.White),2))g.DrawPath(pen,path);
                StudioChrome.Box(g,r,radius,empty?Ink(0xc1c7ce):Ink(0x292e34),
                    empty?Ink(0xd0d5da):Ink(0x161a1f),empty?Ink(0xadb3ba):Ink(0x15191e));
            }
            using(var pen=new Pen(hc?fg:empty?Color.FromArgb(45,StudioChrome.Ink):Color.FromArgb(58,Color.White)))
                g.DrawLine(pen,P(114),P(16),P(114),Height-P(17));
            StudioChrome.Text(g,input,code,Area(6,14,101,28),fg,true);
            StudioChrome.Text(g,description,role,Area(6,41,101,22),
                hc||empty?fg:index==0?Ink(0x94dafe):soft,true);
            int right=empty?553:418;
            StudioChrome.Text(g,title,heading,Area(134,11,right-134,32),fg,false);
            int left=empty?134:152;
            if(!empty) {
                float radius=4.4f*factor,x=P(139),y=P(55);
                using(var glow=new SolidBrush(Color.FromArgb(35,accent)))
                using(var led=new SolidBrush(accent)){
                    if(!hc)g.FillEllipse(glow,x-radius*1.65f,y-radius*1.65f,radius*3.3f,radius*3.3f);
                    g.FillEllipse(led,x-radius,y-radius,2*radius,2*radius);
                }
            }
            StudioChrome.Text(g,detail,info,Area(left,42,right-left,26),
                status==State.Online||empty?soft:accent,false);
            if(!empty)Diagram(g,hc?fg:status==State.Online?Ink(0xc7d7e3):Ink(0x9ca6b1));
        }

        void Diagram(Graphics g,Color ink) {
            var saved=g.Save();
            try {
                g.ScaleTransform(factor,factor);
                g.TranslateTransform(435,14);
                using(var pen=new Pen(ink,1.3f){LineJoin=LineJoin.Round})
                using(var fill=new SolidBrush(ink)) {
                    using(var outline=StudioChrome.Round(new Rectangle(0,0,124,52),6))g.DrawPath(pen,outline);
                    if(mini) {
                        for(int col=0;col<8;col++) {
                            int x=7+12*col;
                            g.DrawEllipse(pen,x,10,8,8);
                            g.FillRectangle(fill,x,26,8,6);
                            g.FillRectangle(fill,x,36,8,6);
                        }
                        g.DrawLine(pen,104,8,104,44);
                        g.DrawLine(pen,114,10,114,42);
                        g.FillRectangle(fill,110,23,8,6);
                    } else if(grid!=null) {
                        for(int j=grid.Starts[0];j<grid.Starts[1];j++) {
                            var cell=grid.Cells[j];
                            float x=7+(cell.X-32)*110f/1104,y=6+(cell.Y-154)*40f/440;
                            float w=cell.Width*110f/1104,h=cell.Height*40f/440,cx=x+w/2;
                            string kind=layout.Items[j].Kind;
                            if(kind=="Fader") {
                                g.DrawLine(pen,cx,y+1,cx,y+h-1);
                                g.FillRectangle(fill,cx-4,y+h/2-2,8,4);
                            } else if(kind=="Knob") {
                                float d=Math.Min(10,Math.Min(w-1,h-1));
                                if(d>0)g.DrawEllipse(pen,cx-d/2,y+(h-d)/2,d,d);
                            } else {
                                float k=Math.Min(14,w-1),t=Math.Min(6,h-1);
                                if(k>0&&t>0)g.FillRectangle(fill,cx-k/2,y+(h-t)/2,k,t);
                            }
                        }
                    }
                }
            } finally {g.Restore(saved);}
        }

        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed){code.Dispose();heading.Dispose();role.Dispose();info.Dispose();}
            base.Dispose(disposing);
        }
    }
}
