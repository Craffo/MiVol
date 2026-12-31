using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    // All drawing is confined to the modal editor. No engine or background hooks.
    static class StudioChrome {
        internal static Color Ink=Color.FromArgb(29,34,40),Dim=Color.FromArgb(65,74,85),
            Paper=Color.FromArgb(210,214,220),Green=Color.FromArgb(19,102,71),Error=Color.FromArgb(146,41,26);
        internal static GraphicsPath Round(Rectangle r,int radius) {
            var path=new GraphicsPath();
            int d=Math.Max(1,Math.Min(2*radius,Math.Min(r.Width,r.Height)));
            path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
            path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            path.CloseFigure();return path;
        }
        internal static void Box(Graphics g,Rectangle r,int radius,Color top,Color bottom,Color border) {
            if(r.Width<2 || r.Height<2)return;
            using(var path=Round(r,radius))
            using(var brush=new LinearGradientBrush(r,top,bottom,90f))
            using(var pen=new Pen(border)){g.FillPath(brush,path);g.DrawPath(pen,path);}
        }
        internal static void Print(Graphics g,string value,Font face,Rectangle area,Color ink,bool centered,bool right=false) {
            if(area.Width<1 || area.Height<1 || String.IsNullOrEmpty(value))return;
            var hint=g.TextRenderingHint;
            try {
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using(var brush=new SolidBrush(ink))
                using(var format=new StringFormat(StringFormat.GenericTypographic){
                    Alignment=centered?StringAlignment.Center:right?StringAlignment.Far:StringAlignment.Near,
                    LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,
                    FormatFlags=StringFormatFlags.NoWrap
                })g.DrawString(value,face,brush,area,format);
            } finally {g.TextRenderingHint=hint;}
        }
        internal static void Text(Graphics g,string value,Font font,Rectangle rect,Color color,bool center) {
            TextRenderer.DrawText(g,value,font,rect,color,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|
                (center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
        }
    }

    sealed class StudioButton:Button {
        bool dark,hover;
        internal int Diagram=-1;
        internal bool Dark {get{return dark;}set{if(value!=dark){dark=value;Invalidate();}}}
        internal StudioButton() {
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseMnemonic=false;Cursor=Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            bool on=hover&&Enabled;
            var r=new Rectangle(1,1,Width-3,Height-4);
            var text=!Enabled?Color.FromArgb(121,127,137):dark?Color.White:StudioChrome.Ink;
            int radius=Math.Max(3,(int)(Font.Height*.55f));
            var shadow=r;shadow.Offset(0,1);
            using(var path=StudioChrome.Round(shadow,radius))
            using(var brush=new SolidBrush(Color.FromArgb(76,29,34,40)))g.FillPath(brush,path);
            StudioChrome.Box(g,r,radius,dark?Color.FromArgb(on?79:55,62,70):on?Color.White:Color.FromArgb(245,246,248),
                dark?Color.FromArgb(30,34,39):Color.FromArgb(218,222,228),dark?Color.FromArgb(30,33,38):Color.FromArgb(168,175,182));
            if(Diagram>=0) {
                float s=Math.Min(Width/72f,Height/59f);
                float origin=Width/2f-25*s,y=Height*.15f;
                using(var brush=new SolidBrush(text)) {
                    for(int i=0;i<5;i++){
                        float x=origin+i*(Diagram==2?10:12)*s;
                        g.FillRectangle(brush,x,y,1.3f*s,(Diagram==2?23:16)*s);
                        g.FillRectangle(brush,x-2*s,y+(3+i*5%9)*s,6*s,4*s);
                    }
                    if(dark)brush.Color=Color.FromArgb(159,205,255);
                    for(int i=0;i<3;i++)g.FillRectangle(brush,origin+(Diagram==2?45:Diagram==0?9+i*12:i*24-3)*s,
                        y+(Diagram==2?i*9:20)*s,8*s,5*s);
                }
                r.Y=Height*56/100;r.Height=Height-r.Y-2;
            }
            StudioChrome.Text(g,Text,Font,Rectangle.Inflate(r,-3,0),text,true);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-5),text,BackColor);
        }
    }

    sealed class StudioDisplay:Control {
        internal string Caption="",Headline="",Detail="";
        internal int Count,Total,Percent=-1;
        internal Color Accent=Color.FromArgb(255,191,104);
        internal StudioDisplay(){DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=Width/16;
            StudioChrome.Box(g,new Rectangle(1,1,Width-3,Height-3),Math.Max(5,Width/20),
                Color.FromArgb(46,51,58),Color.FromArgb(22,25,30),Color.FromArgb(19,22,25));
            using(var a=new Font("Segoe UI Semibold",Math.Max(7f,Width*.041f),GraphicsUnit.Pixel))
            using(var b=new Font("Segoe UI Semibold",Math.Max(9f,Width*.078f),GraphicsUnit.Pixel)){
                StudioChrome.Text(g,Caption,a,new Rectangle(x,Height/10,Width-2*x,Height/5),Accent,false);
                StudioChrome.Text(g,Headline,b,new Rectangle(x,Height*3/10,Width-2*x,Height/3),Color.White,false);
                StudioChrome.Text(g,Detail,a,new Rectangle(x,Height*62/100,Width-2*x,Height/6),Color.Gainsboro,false);
            }
            int bars=Math.Max(1,Math.Min(32,Total)),size=Width-2*x;
            using(var paint=new SolidBrush(Color.FromArgb(77,84,93))){
                if(Percent>=0){
                    g.FillRectangle(paint,x,Height*84/100,size,Height/20);
                    paint.Color=Accent;g.FillRectangle(paint,x,Height*84/100,size*Math.Min(100,Percent)/100,Height/20);
                } else for(int i=0;i<bars;i++){
                    paint.Color=i*Total<Count*bars?Color.FromArgb(147,234,198):
                        i==Count*bars/Math.Max(1,Total)?Accent:Color.FromArgb(74,81,91);
                    g.FillRectangle(paint,x+i*size/bars,Height*84/100,Math.Max(1,size/bars-3),Height/20);
                }
            }
        }
    }
}
