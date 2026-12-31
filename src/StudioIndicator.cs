using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace MiVol {
    // All inputs come from the UI thread after routing. No device, process or file lookups in paint.
    internal enum IndicatorKind { Volume, Pickup, Layer, Info, Warning, Confirm, Hold }
    internal struct IndicatorValue {
        internal IndicatorKind Kind;
        internal string Title,Context,Target,Note;
        internal float Amount,Physical;
        internal bool Muted;
        internal int Number;
        internal static float Unit(float value){return Single.IsNaN(value)?0:Math.Max(0,Math.Min(1,value));}
        internal static IndicatorValue Volume(string name,string context,Level level,string target,int number) {
            return new IndicatorValue{Title=name??"",Context=context??"",Target=target??"",Number=Math.Max(0,number),
                Amount=Unit(level.Value),Muted=level.Muted,Kind=IndicatorKind.Volume};
        }
        internal static IndicatorValue Sample() {
            return Volume("Spotify","LAYER A   /   CH 05",new Level{Value=.72f},"app:spotify",5);
        }
        internal static IndicatorValue Message(string context,string title,string hint,IndicatorKind kind) {
            return new IndicatorValue{Context=context??"",Title=title??"",Note=hint??"",Target="",Kind=kind};
        }
        internal static bool TryPickup(string result,out float target) {
            target=0;
            if(String.IsNullOrEmpty(result)||!result.StartsWith("Pickup",StringComparison.Ordinal))return false;
            int end=result.IndexOf('%');
            if(end<1)return false;
            int start=end;
            while(start>0 && result[start-1]>='0' && result[start-1]<='9')start--;
            int n;
            if(start==end || start==0 || result[start-1]=='-' || !Int32.TryParse(result.Substring(start,end-start),
                NumberStyles.None,CultureInfo.InvariantCulture,out n) || n>100)return false;
            target=n/100f;return true;
        }
    }

    internal sealed partial class StudioIndicator : IDisposable {
        internal const string Compact="Compact",Studio="Studio",Minimal="Minimal";
        internal static string Normal(string style) {return style==Compact||style==Minimal?style:Studio;}
        internal static Size Measure(string style,bool reduced=false) {
            if(reduced)return style==Compact?new Size(174,40):style==Minimal?new Size(148,32):new Size(212,50);
            return style==Compact?new Size(240,62):style==Minimal?new Size(218,44):new Size(326,86);
        }
        internal static int Radius(string style,bool reduced=false){return reduced?(style==Compact?13:style==Minimal?9:11):(style==Compact?19:style==Minimal?12:16);}
        static Color Ink(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
        static Color White(int a){return Color.FromArgb(a,255,255,255);}
        static Color Dark(int a){return Color.FromArgb(a,8,12,17);}
        static readonly Color TextColor=Ink(0xf6f7fa),Sub=Ink(0xb6c1cc),Incised=Ink(0x23282d);
        readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        readonly StringFormat near=TextFormat(StringAlignment.Near),far=TextFormat(StringAlignment.Far),
            middle=TextFormat(StringAlignment.Center);
        Graphics g;
        IndicatorValue value;
        Color tint;
        bool contrast;
        Bitmap grain;
        static StringFormat TextFormat(StringAlignment align) {
            return new StringFormat(StringFormat.GenericTypographic){Alignment=align,LineAlignment=StringAlignment.Center,
                Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        }
        Font Face(int size,int face){
            Font f;int index=size*4+face;
            if(!fonts.TryGetValue(index,out f))
                fonts[index]=f=new Font(face==1?"Consolas":face==2?"Segoe MDL2 Assets":"Segoe UI Semibold",size,GraphicsUnit.Pixel);
            return f;
        }
        void Text(string s,float x,float y,float width,int size,Color c,int face=0,StringFormat format=null,int minimum=0) {
            if(String.IsNullOrWhiteSpace(s)||width<=0)return;
            if(minimum>0 && s.Length*size>width)
                while(size>minimum && g.MeasureString(s,Face(size,face),1000,near).Width>width-1)size--;
            using(var b=new SolidBrush(c))g.DrawString(s,Face(size,face),b,new RectangleF(x,y-size,width,2*size),format??near);
        }
        void Block(Rectangle r,int radius,Color a,Color b,Color edge,float angle=90) {
            using(var shape=StudioChrome.Round(r,radius))
            using(var fill=new LinearGradientBrush(r,a,b,angle)){
                g.FillPath(fill,shape);
                if(edge.A!=0)using(var pen=new Pen(edge))g.DrawPath(pen,shape);
            }
        }
        void Fill(float x,float y,float w,float h,Color c){
            using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
        }
        void Circle(float x,float y,float r,Color c){
            using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        void Rule(float x1,float y1,float x2,float y2,Color c,float width=1){
            using(var pen=new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(pen,x1,y1,x2,y2);
        }
        Color Accent() {
            if(contrast)return SystemColors.WindowText;
            if(value.Muted||value.Kind==IndicatorKind.Warning)return Ink(0xff9394);
            if(value.Kind==IndicatorKind.Hold||value.Kind==IndicatorKind.Layer)return Ink(0xffc46d);
            if(value.Kind==IndicatorKind.Confirm)return Ink(0x84ebc2);
            if(String.IsNullOrEmpty(value.Target))return Ink(0x8edaff);
            return StudioPanel.TargetTint(value.Target,value.Number);
        }
        Color InkText {get{return contrast?SystemColors.WindowText:TextColor;}}
        bool Pickup {get{return value.Kind==IndicatorKind.Pickup;}}
        bool IsLevel {get{return value.Kind==IndicatorKind.Volume||Pickup;}}
        static string Pct(float v){return ((int)Math.Round(100*v)).ToString()+"%";}
        string Reading {get{return value.Muted?L.T("Muto","Mute"):Pct(value.Amount);}}
        string Direction {get{return value.Physical<=value.Amount?"↑":"↓";}}
        public void Draw(Graphics graphics,Rectangle bounds,string style,IndicatorValue frame,bool reduced=false) {
            if(bounds.Width<1||bounds.Height<1)return;
            value=frame;
            var sz=Measure(style,reduced);g=graphics;
            var state=g.Save();
            try {
                contrast=SystemInformation.HighContrast;
                tint=Accent();
                g.TranslateTransform(bounds.Left,bounds.Top);
                g.ScaleTransform((float)bounds.Width/sz.Width,(float)bounds.Height/sz.Height);
                g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.SetClip(new Rectangle(0,0,sz.Width,sz.Height),CombineMode.Intersect);
                if(contrast)Fill(0,0,sz.Width,sz.Height,SystemColors.Window);
                if(reduced)DrawReduced(style);else if(style==Compact)DrawCompact();else if(style==Minimal)DrawMinimal();else DrawStudio();
            } finally {g.Restore(state);g=null;value=default(IndicatorValue);}
        }
        // Segments show the set volume. A pickup marker is the physical control, never a peak meter.
        void Segments(float x,float y,int count,float step,float height) {
            float width=step*count-1.6f;
            int lit=(int)Math.Round(value.Amount*count);
            var active=value.Muted?Color.FromArgb(145,tint):tint;
            var quiet=contrast?Color.FromArgb(90,InkText):White(46);
            using(var a=new SolidBrush(active))
            using(var b=new SolidBrush(quiet)){
                for(int i=0;i<count;i++){
                    if(value.Muted && i<lit){
                        float t=x+i*step;
                        g.FillPolygon(a,new[]{new PointF(t+2,y),new PointF(t+step,y),new PointF(t+step-2,y+height),new PointF(t,y+height)});
                    } else g.FillRectangle(i<lit?a:b,x+i*step,y,step-1.6f,height);
                }
            }
            if(Pickup){
                float at=x+width*value.Physical;
                Rule(at,y-1,at,y+height+1,Dark(255),5);
                Rule(at,y-1,at,y+height+1,InkText,2.4f);
            }
        }
        void Logo(int x,int y,Color c){
            using(var b=new SolidBrush(c)){
                for(int i=0;i<5;i++){
                    float a=x+4+i*4.4f,bottom=y+16+(i==1?-5:i==3?5:i==4?-2:0);
                    g.FillPolygon(b,new[]{new PointF(a,bottom-13),new PointF(a+3.1f,bottom-13),
                        new PointF(a-.2f,bottom),new PointF(a-3.3f,bottom)});
                }
            }
        }
        void Aluminium() {
            if(contrast)return;
            Block(new Rectangle(0,1,325,84),16,Ink(0x959da5),Ink(0x686f76),Dark(145));
            var face=new Rectangle(0,0,325,82);
            Block(face,16,Ink(0xf0f2f4),Ink(0xb2b9c1),White(140),35);
            if(grain==null){
                grain=new Bitmap(60,60,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                var random=new Random(409);
                for(int j=0;j<60;j++)for(int k=0;k<60;k++){
                    int n=random.Next(-9,18);
                    grain.SetPixel(k,j,n<0?Dark(-n):White(n));
                }
            }
            using(var path=StudioChrome.Round(face,16))
            using(var grainFill=new TextureBrush(grain))g.FillPath(grainFill,path);
            Block(new Rectangle(42,9,274,66),10,White(159),White(157),White(100));
            Block(new Rectangle(42,8,274,66),10,Ink(0x292d33),Ink(0x101419),Ink(0x101418),77);
            Rule(52,9,306,9,Dark(175));
        }
        void DrawStudio() {
            Aluminium();
            Logo(9,16,contrast?InkText:Incised);
            for(int j=0;j<3;j++)for(int k=0;k<4;k++){
                float x=14+k*5,y=49+j*5;
                if(!contrast)Circle(x,y+.9f,1.3f,White(158));
                Circle(x,y,1.12f,contrast?InkText:Ink(0x586069));
            }
            if(!IsLevel){MessageBlock(55,41,247,true);return;}
            string top=Pickup?L.T("AGGANCIO","PICKUP")+"   /   "+Pct(value.Physical)+" "+Direction:value.Context;
            Text(top,56,22,157,12,contrast?InkText:Pickup?tint:Sub,1,near,10);
            Text(value.Title,55,43,163,20,InkText,0,near,15);
            if(value.Muted)Text(L.T("MUTO","MUTE"),224,22,77,12,tint,1,far);
            Text(Pct(value.Amount),215,value.Muted?43:35,87,value.Muted?23:31,tint,0,far,22);
            Segments(56,60,44,5.62f,6);
        }
        void AppSymbol(int x,int y) {
            Circle(x,y,18,tint);
            Color fg=contrast?SystemColors.Window:Ink(0x191b22);
            string target=value.Target??"";
            if(target=="mic"&&value.Muted){
                using(var p=new Pen(fg,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    g.DrawArc(p,x-3,y-10,6,6,180,180);g.DrawLine(p,x+3,y-7,x+3,y-2);
                    g.DrawLine(p,x-3,y-7,x-3,y-5);g.DrawArc(p,x-3,y-6,6,7,67,103);
                    g.DrawArc(p,x-7,y-9,14,14,45,144);g.DrawLine(p,x+7,y-2,x+7,y);
                    g.DrawLine(p,x,y+5,x,y+9);g.DrawLine(p,x-4,y+9,x+4,y+9);
                    g.DrawLine(p,x-9,y-9,x+9,y+9);
                }
                return;
            }
            if(value.Muted||target=="mic"||target=="master"||target=="softmaster") {
                Text(value.Muted?"\uE74F":target=="mic"?"\uE720":"\uE995",x-18,y,36,19,fg,2,middle);return;
            }
            if(String.Equals(target,"app:spotify",StringComparison.OrdinalIgnoreCase)){
                for(int i=0;i<3;i++){
                    using(var pen=new Pen(fg,3.2f-i*.52f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                        float a=x-11+i*1.1f,b=y-6+i*5.5f;
                        g.DrawBezier(pen,a,b,a+7,b-2-i*.23f,x+4,b-1.6f,x+11-i*1.65f,b+2.55f);
                    }
                }
            } else if(String.Equals(target,"app:discord",StringComparison.OrdinalIgnoreCase)){
                using(var b=new SolidBrush(fg)){
                    g.FillEllipse(b,x-11,y-6,22,12);
                    g.FillPolygon(b,new[]{new Point(x-12,y+5),new Point(x-9,y-7),new Point(x-5,y-9),new Point(x+5,y-9),
                        new Point(x+9,y-7),new Point(x+12,y+5),new Point(x+6,y+9),new Point(x+4,y+6),
                        new Point(x-4,y+6),new Point(x-6,y+9)});
                }
                Circle(x-4,y,2.1f,tint);Circle(x+4,y,2.1f,tint);
            } else {
                string icon=String.IsNullOrEmpty(value.Title)?"♪":StringInfo.GetNextTextElement(value.Title).ToUpperInvariant();
                Text(icon,x-16,y,32,20,fg,0,middle);
            }
        }
        void DrawCompact() {
            if(!contrast){
                Block(new Rectangle(0,0,239,61),19,Ink(0x43484f),Ink(0x171b21),Dark(220),63);
                Block(new Rectangle(1,1,237,59),18,White(12),Dark(50),White(54));
                Circle(31,32,22,White(38));Circle(31,31,22,Dark(201));
            }
            if(!IsLevel) {
                MessageIcon(31,31);
                MessageBlock(61,31,165,false);return;
            }
            AppSymbol(31,31);
            Text(value.Title,61,21,Pickup?76:99,17,InkText,0,near,12);
            string right=Pickup?Pct(value.Physical)+" "+Direction+" "+Pct(value.Amount):Reading;
            Text(right,Pickup?135:159,21,Pickup?89:65,Pickup?15:21,tint,0,far,12);
            Segments(62,40,28,5.84f,7);
        }
        void DrawMinimal() {
            if(!contrast)Block(new Rectangle(0,0,217,43),12,Ink(0x2b2f36),Ink(0x15181c),White(80),53);
            if(!IsLevel){MessageBlock(12,22,194,false);return;}
            Text(value.Title,14,18,Pickup?86:117,16,InkText,0,near,12);
            string right=Pickup?Pct(value.Physical)+" "+Direction+" "+Pct(value.Amount):Reading;
            Text(right,Pickup?100:129,18,Pickup?104:75,Pickup?15:18,tint,0,far,13);
            Rule(15,34,203,34,contrast?Color.FromArgb(95,InkText):White(50),3);
            float endpoint=15+188*value.Amount;
            if(value.Muted){
                for(float x=15;x<endpoint-1;x+=6)Rule(x,35,x+2,33,tint,1.8f);
            }else if(value.Amount>0)Rule(15,34,endpoint,34,tint,3);
            if(Pickup){
                float at=15+188*value.Physical;
                Circle(at,34,4,contrast?SystemColors.Window:Incised);Circle(at,34,2.5f,InkText);
            }
        }
        void MessageIcon(int x,int y) {
            string glyph=value.Kind==IndicatorKind.Warning?"\uE7BA":value.Kind==IndicatorKind.Confirm?"\uE73E":
                value.Kind==IndicatorKind.Layer?"\uE8FD":value.Kind==IndicatorKind.Hold?"\uE8A7":"\uE946";
            Text(glyph,x-19,y,38,21,tint,2,middle);
        }
        void MessageBlock(int x,int y,int width,bool full) {
            bool hint=!String.IsNullOrWhiteSpace(value.Note);
            if(full&&value.Kind==IndicatorKind.Layer) {
                Text(value.Context,x,y-12,156,12,contrast?InkText:Sub,1,near,10);
                Text(value.Title,x,y+10,156,20,InkText);
                for(int i=0;i<2;i++){
                    var name=i==0?"A":"B";var active=value.Title.EndsWith(name,StringComparison.Ordinal);
                    var key=new Rectangle(x+163+i*43,y-17,38,34);
                    if(!contrast)Block(key,6,active?tint:White(30),active?tint:White(14),White(31));
                    Text(name,key.X,y,key.Width,16,active&&!contrast?Incised:InkText,0,middle);
                }
                return;
            }
            if(full) {
                Text(value.Context,x,y-19,width,12,tint,1,near,10);
                Text(value.Title,x,y+(hint?0:6),width,18,InkText,0,near,12);
                if(hint)Text(value.Note,x,y+19,width,12,InkText,0,near,10);
            } else {
                Text(value.Title,x,y-8,width,15,InkText,0,near,11);
                string line=value.Kind==IndicatorKind.Hold?L.T("Rilascia = sì   ·   Ruota = no","Release = yes   ·   Turn = no"):
                    hint?value.Note:value.Context;
                Text(line,x,y+10,width,12,tint,0,near,10);
            }
        }
        public void Dispose() {
            foreach(var font in fonts.Values)font.Dispose();
            fonts.Clear();
            if(grain!=null)grain.Dispose();
            near.Dispose();far.Dispose();middle.Dispose();
        }
    }
}
