using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static readonly Color Carbon=C(0x1b2025),Engraved=C(0x465059),
            Ice=C(0xf4f6f9),ScreenOff=C(0xa6b1bd),SignalError=C(0x9b3440);
        static Color White(int a){return Color.FromArgb(a,255,255,255);}
        static Color Shade(int a){return Color.FromArgb(a,11,16,22);}
        static float MidX(Rectangle r){return r.Left+r.Width*.5f;}
        static float MidY(Rectangle r){return r.Top+r.Height*.5f;}
        static string Pct(float v){return ((int)Math.Round(v*100)).ToString()+"%";}

        // A small tile is shared by the faceplate only while this window is drawn.
        Bitmap plateTile;
        Bitmap MakeTile() {
            var bitmap=new Bitmap(96,96,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            var noise=new Random(104);
            for(int y=0;y<bitmap.Height;y++)for(int x=0;x<bitmap.Width;x++) {
                int n=noise.Next(-6,13);
                bitmap.SetPixel(x,y,n<0?Shade(-n):White(n));
            }
            return bitmap;
        }
        // One opaque backing per open mixer. Resize drags draw directly until
        // two consecutive paints have the same size. Never cache live values.
        Bitmap plateBacking;
        Size previousSize;
        bool plateForGrid;
        void ReleasePlate() {
            if(plateBacking!=null){plateBacking.Dispose();plateBacking=null;}
        }
        protected override void OnVisibleChanged(EventArgs e) {
            if(!Visible)ReleasePlate();
            base.OnVisibleChanged(e);
        }
        void PrepareGraphics() {
            g.TranslateTransform(ox,oy);g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        }
        void DrawPlate() {
            g.Clear(C(0x1d2126));
            PrepareGraphics();
            Box(7,11,W-14,H-17,22,C(0x767d85));
            Box(7,9,W-14,H-18,22,C(0x9fa6ae));
            var plate=new Rectangle(7,6,W-14,H-18);
            using(var path=StudioChrome.Round(plate,22))
            using(var metal=new LinearGradientBrush(plate,C(0xe4e7e9),C(0xb7bdc3),26f)) {
                g.FillPath(metal,path);
                if(plateTile==null)plateTile=MakeTile();
                using(var grain=new TextureBrush(plateTile))g.FillPath(grain,path);
                using(var rim=new Pen(White(176),1))g.DrawPath(rim,path);
            }
            if(!profile.Custom)
                for(int i=0;i<8;i++)DialBody(MidX(MixerRect(i)),MiniDialY,MiniDialRadius);
        }
        void MixerBase() {
            bool reuse=previousSize==ClientSize;
            previousSize=ClientSize;
            if(plateBacking!=null && (!reuse || plateForGrid!=profile.Custom))ReleasePlate();
            if(!reuse || (long)ClientSize.Width*ClientSize.Height>3000000) {
                DrawPlate();
                return;
            }
            if(plateBacking==null) {
                var screen=g;
                var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                try {
                    using(var canvas=Graphics.FromImage(bitmap)){g=canvas;DrawPlate();}
                    plateBacking=bitmap;
                    plateForGrid=profile.Custom;
                } catch { bitmap.Dispose();throw; }
                finally {g=screen;}
            }
            g.DrawImageUnscaled(plateBacking,0,0);
            PrepareGraphics();
        }
        void PaintMixer(PaintEventArgs e) {
            g=e.Graphics;
            var state=g.Save();
            try {
                scale=Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);
                if(scale<=0)return;
                ox=(ClientSize.Width-W*scale)/2;oy=(ClientSize.Height-H*scale)/2;
                MixerBase();
                DeckHeader();
                if(profile.Custom)MixerBoard();else MixerMini();
                DeckFooter();
                if(focusId>=0 && ContainsFocus) {
                    var r=ActualBounds(focusId);
                    r.Inflate(2,2);
                    Outline(r,9,Ice,4);Outline(r,9,C(0x2053a1),2);
                }
            } finally {g.Restore(state);g=null;}
        }

        void Outline(Rectangle r,int radius,Color color,float width=1) {
            using(var path=StudioChrome.Round(r,radius))
            using(var pen=new Pen(color,width))g.DrawPath(pen,path);
        }
        void Relief(Rectangle r,int radius,Color a,Color b,Color edge,float angle=90) {
            using(var path=StudioChrome.Round(r,radius))
            using(var fill=new LinearGradientBrush(r,a,b,angle)) {
                g.FillPath(fill,path);
                if(edge.A!=0)using(var pen=new Pen(edge))g.DrawPath(pen,path);
            }
        }
        void Groove(int x1,int x2,int y) {
            Line(Shade(48),1,x1,y,x2,y);Line(White(132),1,x1,y+1,x2,y+1);
        }
        void Divide(float x,int y1,int y2) {
            Line(Shade(42),1,x,y1,x,y2);Line(White(111),1,x+1,y1,x+1,y2);
        }
        readonly StringFormat mixerLeft=DeckFormat(StringAlignment.Near),mixerCenter=DeckFormat(StringAlignment.Center);
        static StringFormat DeckFormat(StringAlignment alignment) {
            var format=new StringFormat(StringFormat.GenericTypographic);
            format.FormatFlags|=StringFormatFlags.NoWrap;
            format.Trimming=StringTrimming.EllipsisCharacter;
            format.Alignment=alignment;
            format.LineAlignment=StringAlignment.Center;
            return format;
        }
        void Type(string text,float x,float y,float width,int size,Color color,string kind="bold",bool center=true,int min=11) {
            if(String.IsNullOrEmpty(text)||width<=0)return;
            int px=size;
            if(text.Length*size>=width){
                while(px>min && g.MeasureString(text,Face(px,kind),1000,StringFormat.GenericTypographic).Width>width-3)px--;
            }
            using(var brush=new SolidBrush(color))g.DrawString(text,Face(px,kind),brush,
                new RectangleF(x,y-px,width,px*2),center?mixerCenter:mixerLeft);
        }
        void Symbol(string glyph,float cx,float cy,int size,Color color) {
            Type(glyph,cx-size,cy,size*2,size,color,"icon");
        }
        void SoftKey(Rectangle r,bool dark,bool over,bool alert=false) {
            var shadow=r;shadow.Offset(0,2);
            Box(shadow.X,shadow.Y,shadow.Width,shadow.Height,9,Shade(32));
            shadow.Offset(0,-1);
            Outline(shadow,9,Shade(37));
            Color light=alert?C(0xc64054):dark?C(0x383e45):over?Color.White:C(0xf1f3f5);
            Color deep=alert?C(0x9b273a):dark?C(0x21252a):over?C(0xeceff1):C(0xd8dce0);
            Relief(r,9,light,deep,dark||alert?Shade(135):Shade(53));
            Outline(Rectangle.Inflate(r,-1,-1),8,dark||alert?White(26):White(141));
        }
    }
}
