using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MiVol {
    // Miniature of the real surface. All caps sit at a neutral position: values
    // are intentionally not read in the assignment editor.
    internal sealed class StudioMapScreen:Control {
        readonly Profile profile;
        int index;
        readonly LayoutGrid layout;
        readonly Font code=new Font("Consolas",13,GraphicsUnit.Pixel),
            title=new Font("Segoe UI Semibold",24,GraphicsUnit.Pixel);
        string name="",input="",status="";
        Color accent;
        internal StudioMapScreen(Profile p,int slot) {
            profile=p;index=slot;
            if(p.Custom && p.Layout.Items.Count>0)layout=new LayoutGrid(p.Layout);
            DoubleBuffered=true;TabStop=false;AccessibleRole=AccessibleRole.Graphic;
            SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;
        }
        internal void HighlightMini(int slot) {
            if(profile.Custom || index==slot)return;
            index=slot;
            Invalidate();
        }
        internal void UpdateDisplay(string caption,string wire,string note,Color color) {
            name=caption;input=wire;status=note;accent=color;
            AccessibleName=caption+"  "+wire+"  "+note;
            Invalidate();
        }
        static readonly Color dark=Color.FromArgb(22,27,32),silver=Color.FromArgb(162,171,180),pale=Color.FromArgb(215,220,224);
        static void Print(Graphics g,string value,Font face,int x,int y,int w,int h,Color c,bool right=false) {
            using(var format=new StringFormat(StringFormat.GenericTypographic){Alignment=right?StringAlignment.Far:StringAlignment.Near,
                LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            using(var brush=new SolidBrush(c))g.DrawString(value,face,brush,new RectangleF(x,y,w,h),format);
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;var save=g.Save();
            try {
                g.ScaleTransform(Width/324f,Height/245f);
                g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                bool hc=SystemInformation.HighContrast;
                var text=hc?SystemColors.WindowText:Color.White;
                var hi=hc?text:accent;
                var bg=hc?SystemColors.Window:dark;
                StudioChrome.Box(g,new Rectangle(1,2,321,240),16,pale,pale,silver);
                StudioChrome.Box(g,new Rectangle(1,0,321,240),16,hc?bg:Color.FromArgb(44,49,56),bg,dark);
                Print(g,status,code,18,11,166,19,hi);
                Print(g,input,code,173,11,132,19,hc?text:pale,true);
                Print(g,name,title,17,31,289,37,text);
                using(var p=new Pen(Color.FromArgb(50,text)))g.DrawLine(p,18,77,305,77);
                if(profile.Custom)Custom(g,hi,hc);
                else Mini(g,hi,hc);
            }finally{g.Restore(save);}
        }
        void Mini(Graphics g,Color hi,bool hc) {
            int active=index%33;
            for(int i=0;i<8;i++){
                int x=18+32*i;
                Dial(g,x+13,113,11,i==active,hi,hc);
                Key(g,new Rectangle(x+1,134,25,11),active==i+9,hi,hc);
                Key(g,new Rectangle(x,157,27,26),active==17+i,hi,hc);
                Key(g,new Rectangle(x,189,27,26),active==25+i,hi,hc);
            }
            Fader(g,292,98,212,23,active==8,hi,hc);
        }
        void Custom(Graphics g,Color hi,bool hc) {
            if(layout==null) {
                using(var brush=new SolidBrush(hc?SystemColors.WindowText:Color.FromArgb(110,silver))) {
                    for(int i=0;i<17;i++)for(int j=0;j<7;j++)g.FillEllipse(brush,24+17*i,102+17*j,2.4f,2.4f);
                }
                using(var pen=new Pen(hi,2)){g.DrawLine(pen,150,155,174,155);g.DrawLine(pen,162,143,162,167);}
                return;
            }
            int page=index<0?0:layout.PageOf(index);
            var first=layout.Starts[page];var end=layout.Starts[page+1];
            int bottom=154;
            for(int i=first;i<end;i++)bottom=Math.Max(bottom,layout.Cells[i].Bottom);
            float sy=125f/Math.Max(1,bottom-154);
            for(int i=first;i<end;i++){
                var cell=layout.Cells[i];var item=profile.Layout.Items[i];
                int x=18+(int)Math.Round((cell.X-32)*289/1092f);
                int y=95+(int)Math.Round((cell.Y-154)*sy);
                int w=Math.Max(10,(int)Math.Round(cell.Width*289/1092f)-2);
                int h=Math.Max(8,(int)Math.Round(cell.Height*sy)-2);
                bool on=i==index;
                if(item.Kind=="Fader")Fader(g,x+w/2,y+7,y+h-9,Math.Min(30,w-4),on,hi,hc);
                else if(item.Kind=="Knob")Dial(g,x+w/2,y+h/2,Math.Max(5,Math.Min(17,Math.Min(w,h)/2-4)),on,hi,hc);
                else {
                    int cap=Math.Min(36,h);
                    Key(g,new Rectangle(x,y+(h-cap)/2,w,cap),on,hi,hc);
                }
            }
        }
        static void Key(Graphics g,Rectangle r,bool on,Color tint,bool hc) {
            var metal=hc?SystemColors.WindowText:silver;
            var baseColor=hc?SystemColors.Window:Color.FromArgb(60,66,74);
            StudioChrome.Box(g,r,Math.Min(5,r.Height/3),on?tint:baseColor,on?tint:baseColor,on?tint:metal);
            if(on && r.Width>=16)using(var pen=new Pen(hc?SystemColors.Window:dark,2))
                g.DrawLine(pen,r.Left+r.Width/2-4,r.Top+r.Height/2,r.Left+r.Width/2+4,r.Top+r.Height/2);
        }
        static void Fader(Graphics g,int x,int y,int end,int width,bool on,Color tint,bool hc) {
            int cy=(y+end)/2;Color c=on?tint:hc?SystemColors.WindowText:silver;
            using(var p=new Pen(c,on?3:1.55f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                g.DrawLine(p,x,y,x,end);
                for(int i=0;i<7;i++){
                    int t=y+(end-y)*i/6;
                    g.DrawLine(p,x-7,t,x-5,t);g.DrawLine(p,x+5,t,x+7,t);
                }
            }
            Key(g,new Rectangle(x-width/2,cy-7,width,14),on,tint,hc);
        }
        static void Dial(Graphics g,int x,int y,int r,bool on,Color tint,bool hc) {
            Color c=on?tint:hc?SystemColors.WindowText:silver;
            using(var pen=new Pen(c,on?3:1.4f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                g.DrawArc(pen,x-r,y-r,2*r,2*r,135,270);g.DrawLine(pen,x,y-r+3,x,y-2);
            }
            if(on)using(var b=new SolidBrush(tint))g.FillEllipse(b,x-3,y+1,6,6);
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed){code.Dispose();title.Dispose();}
            base.Dispose(disposing);
        }
    }
}
