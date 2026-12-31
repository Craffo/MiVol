using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MiVol {
    partial class Desk {
        static Color MixInk(Color tone,int alpha) {return Color.FromArgb(alpha,tone);}
        void DialDisc(float x,float y,float radius,Color start,Color end,float angle) {
            var r=new RectangleF(x-radius,y-radius,2*radius,2*radius);
            using(var gradient=new LinearGradientBrush(r,start,end,angle))g.FillEllipse(gradient,r);
        }
        void Dial(float x,float y,float radius,float value,Color tint,bool muted,float? target) {
            float t=radius/51f;
            float amount=4.8f*t;
            Ring(x,y,radius,Shade(92),270,amount+1.6f*t);
            Ring(x,y,radius,C(0xa6acb2),270,amount);
            if(value>0)Ring(x,y,radius,muted?MixInk(tint,205):tint,270*value,amount);
            if(target.HasValue){
                double a=(135+270*target.Value)*Math.PI/180;
                float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
                Line(Carbon,3,x+dx*(radius-4),y+dy*(radius-4),x+dx*(radius+5),y+dy*(radius+5));
            }
            float size=radius*.795f;
            if(profile.Custom)DialBody(x,y,radius);
            double angle=(135+270*value)*Math.PI/180;
            float ax=(float)Math.Cos(angle),ay=(float)Math.Sin(angle);
            using(var p=new Pen(tint,Math.Max(2,4.7f*t)) {StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawLine(p,x+ax*size*.48f,y+ay*size*.48f,x+ax*size*.83f,y+ay*size*.83f);
        }
        void DialBody(float x,float y,float radius) {
            float t=radius/51f,size=radius*.795f;
            Dot(x+3*t,y+9*t,size+5*t,Shade(12));
            Dot(x+2*t,y+8*t,size+3*t,Shade(19));
            Dot(x+t,y+7*t,size+t,Shade(43));
            Dot(x,y+5*t,size,C(0x191c20));
            DialDisc(x,y,size,C(0x5b5e60),C(0x121518),90);
            using(var pen=new Pen(Shade(130),Math.Max(.55f,t))) {
                for(int i=0;i<78;i++) {
                    double a=i*(Math.PI*2/78);
                    float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
                    g.DrawLine(pen,x+dx*(size-3*t),y+dy*(size-3*t),x+dx*size,y+dy*size);
                }
            }
            DialDisc(x,y,size-2*t,C(0x878a8b),C(0x181b1e),80);
            Dot(x,y+.4f*t,size-3.5f*t,C(0x141619));
            DialDisc(x,y,size-4.2f*t,C(0x51555a),C(0x1a1d21),56);
            using(var p=new Pen(White(51),t))g.DrawArc(p,x-size+4*t,y-size+4*t,2*size-8*t,2*size-8*t,202,122);
        }
        void Meter(Rectangle r,float level,Color tint,bool muted) {
            Box(r.Left,r.Top+1,r.Width,r.Height,4,White(188));
            Box(r.Left,r.Top,r.Width,r.Height,4,C(0x30353b),C(0x171a20));
            var length=Math.Max(0,(r.Height-3)*level);
            if(length<.1f)return;
            var fill=new RectangleF(r.X+1.6f,r.Bottom-1.6f-length,r.Width-3.2f,length);
            if(muted) {
                using(var brush=new HatchBrush(HatchStyle.WideUpwardDiagonal,tint,Carbon))g.FillRectangle(brush,fill);
            }else using(var brush=new SolidBrush(tint))g.FillRectangle(brush,fill);
        }
        void Track(Rectangle travel,float position,float volume,Color tint,bool muted,bool pickup) {
            int middle=(int)MidX(travel);
            bool narrow=travel.Width<140;
            bool shortRail=travel.Height<124;
            int width=narrow?44:shortRail?50:60,height=shortRail?28:38;
            int ticks=shortRail?10:20,span=travel.Height;
            int bar=middle+(narrow?46:62),left=middle-(narrow?31:41);
            for(int i=0;i<=ticks;i++){
                float ty=travel.Top+(span*i/(float)ticks);
                bool major=i%5==0;
                int len=major?14:i%2==0?10:6;
                int gap=narrow?11:16;
                Color mark=major?C(0x58626a):C(0x818991);
                Line(mark,1,middle-gap-len,ty,middle-gap,ty);
                Line(mark,1,middle+gap,ty,middle+gap+len,ty);
                if(major)Type((100-i*100/ticks).ToString(),left-24,ty,25,narrow?11:12,Engraved,"mono");
            }
            Box(middle-5,travel.Top-5,10,span+12,5,White(160));
            Box(middle-5,travel.Top-6,10,span+12,5,C(0x1c1f23),Shade(147));
            Box(middle-2.8f,travel.Top-4,5.6f,span+8,2.7f,C(0x090b0d));
            Meter(new Rectangle(bar,travel.Top-3,9,span+6),volume,tint,muted);
            if(pickup) {
                float y=travel.Bottom-volume*span;
                int dx=narrow?33:47;
                using(var b=new SolidBrush(Carbon))foreach(int side in new[]{-1,1}){
                    g.FillPolygon(b,new[]{new PointF(middle+dx*side,y-5),new PointF(middle+(dx-8)*side,y),new PointF(middle+dx*side,y+5)});
                }
            }
            int center=(int)Math.Round(travel.Bottom-position*span);
            int x=middle-width/2,top=center-height/2;
            Box(x-3,top+6,width+6,height+4,8,Shade(15));
            Box(x-1,top+4,width+4,height+3,7,Shade(34));
            Box(x,top+3,width,height+1,6,Shade(94));
            Box(x,top+2,width,height,6,C(0x171a1d));
            var cap=new Rectangle(x,top,width,height);
            using(var path=StudioChrome.Round(cap,5))
            using(var brush=new LinearGradientBrush(cap,Carbon,Carbon,90f)) {
                brush.InterpolationColors=new ColorBlend {
                    Colors=new[]{C(0x565a5e),C(0x383c40),C(0x202327),C(0x17191c),C(0x41454a)},
                    Positions=new[]{0f,.16f,.44f,.60f,1f}
                };
                g.FillPath(brush,path);
            }
            Outline(cap,5,C(0x191c20));
            Line(White(87),1,x+5,top+1,x+width-5,top+1);
            for(int j=5;j<height-3;j+=4){
                Line(Shade(205),1.2f,x+5,top+j,x+width-5,top+j);
                Line(White(34),1,x+5,top+j+1,x+width-5,top+j+1);
            }
            Line(C(0x111418),8,x,center,x+width,center);
            Line(tint,4,x+.5f,center,x+width-.5f,center);
        }
        void TransparentKey(Rectangle r,string index,bool muted,string alternative,bool pressed,bool physical) {
            if(physical)SoftKey(r,muted,pressed,muted);
            else if(pressed)Box(r.X,r.Y,r.Width,r.Height,8,White(93),Shade(42));
            Color tone=muted?(physical?Color.White:SignalError):Carbon;
            float x=MidX(r),y=MidY(r);
            if(!String.IsNullOrEmpty(alternative)){
                Type(alternative,r.Left+3,y,r.Width-6,13,tone);
                return;
            }
            if(index!="")Type(index,x-29,y,25,13,tone,"mono");
            Speaker(x+(index==""?0:15),y,16,tone,muted);
        }
        void Speaker(float x,float y,float size,Color tone,bool muted) {
            float s=size/20f;var state=g.Save();
            try{
                g.TranslateTransform(x,y);g.ScaleTransform(s,s);
                using(var p=new Pen(tone,1.9f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    g.DrawPolygon(p,new[]{new PointF(-9,-3),new PointF(-5,-3),new PointF(0,-7),new PointF(0,7),new PointF(-5,3),new PointF(-9,3)});
                    if(muted){g.DrawLine(p,4,-3,10,3);g.DrawLine(p,10,-3,4,3);}
                    else {g.DrawArc(p,-3,-5,9,10,-43,86);g.DrawArc(p,-6,-8,16,16,-44,88);}
                }
            }finally{g.Restore(state);}
        }
        void DrawSmallIcon(string target,float x,float y,float size,Color color) {
            var save=g.Save();float k=size/22f;
            try {
                g.TranslateTransform(x,y);g.ScaleTransform(k,k);
                using(var p=new Pen(color,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    switch(target){
                        case "mute:mic":
                            g.DrawArc(p,-3,-10,6,6,180,180);g.DrawLine(p,3,-7,3,-2);
                            g.DrawLine(p,-3,-7,-3,-5);g.DrawArc(p,-3,-6,6,7,67,103);
                            g.DrawArc(p,-7,-9,14,14,45,144);g.DrawLine(p,7,-2,7,0);
                            g.DrawLine(p,0,5,0,9);g.DrawLine(p,-4,9,4,9);
                            g.DrawLine(p,-9,-9,9,9);break;
                        case "sys:folder":
                            g.DrawPolygon(p,new[]{new Point(-9,-7),new Point(-3,-7),new Point(0,-4),new Point(9,-4),new Point(9,7),new Point(-9,7)});break;
                        case "sys:capture":
                            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                                g.DrawLine(p,5*i,8*j,9*i,8*j);g.DrawLine(p,9*i,8*j,9*i,4*j);
                            }
                            g.DrawRectangle(p,-4,-3,8,6);break;
                        default:
                            int s=target=="key:MediaNextTrack"?1:-1;
                            for(int i=-4;i<=4;i+=8){
                                g.DrawLine(p,(i-3)*s,-6,(i+3)*s,0);g.DrawLine(p,(i+3)*s,0,(i-3)*s,6);
                            }
                            break;
                    }
                }
            } finally {g.Restore(save);}
        }
        void ActionIcon(string target,float x,float y,float size,Color c) {
            if(target=="mute:mic"||target=="sys:folder"||target=="sys:capture"||target=="key:MediaNextTrack"||target=="key:MediaPreviousTrack"){
                DrawSmallIcon(target,x,y,size,c);return;
            }
            if(target.StartsWith("mute:") || target.StartsWith("channel:")){
                Speaker(x,y,size,c,true);return;
            }
            if(target=="key:MediaPlayPause") {
                float k=size/20f;
                using(var p=new Pen(c,1.7f*k){LineJoin=LineJoin.Round}){
                    g.DrawPolygon(p,new[]{new PointF(x-8*k,y-8*k),new PointF(x+2*k,y),new PointF(x-8*k,y+8*k)});
                    g.DrawLine(p,x+5*k,y-8*k,x+5*k,y+8*k);g.DrawLine(p,x+9*k,y-8*k,x+9*k,y+8*k);
                }
                return;
            }
            string glyph=target=="sys:desktop"?"\uE7F4":"\uE765";
            Symbol(glyph,x,y,(int)size,c);
        }
        static string Legend(string target) {
            if(target=="sys:previous")return "Alt+Tab";
            if(!target.StartsWith("key:")||target.StartsWith("key:Media"))return "";
            return target.Substring(4).Replace("Shift","⇧").Replace("Escape","Esc").Replace("Left","←").Replace("Right","→").Replace("Down","↓").Replace("Up","↑");
        }
        void ActionKey(Rectangle r,Binding b,int number,bool muted,bool hot,bool over) {
            if(!g.IsVisible(Rectangle.Inflate(r,4,5)))return;
            bool wide=r.Width>=178 && r.Height>=62;
            var t=b.Target;
            string name=L.Label(b);
            if(name=="")name=b.Target==""?L.T("Assegna","Assign"):b.Target;
            var label=muted?C(0xffafa9):Ice;
            var icon=muted?C(0xffafa9):t=="key:MediaPlayPause"?C(0xc5acff):
                t.StartsWith("mute:")?C(0xffc777):C(0xe4e9ef);
            if(hot){label=Color.White;icon=Ice;}
            if(!hot) {
                Box(r.X-1,r.Y+4,r.Width+2,r.Height+1,10,Shade(29));
                Box(r.X,r.Y+2,r.Width,r.Height,9,C(0x111316));
            }
            if(hot)r.Offset(0,2);
            Relief(r,9,hot?C(0x505565):over?C(0x4a5058):C(0x40444a),C(0x212429),Carbon,55);
            Outline(Rectangle.Inflate(r,-1,-1),8,hot?C(0xc6d4e5):over?White(103):White(26));
            string key=Legend(t);
            float top=r.Y+16;
            Type(number.ToString("00"),r.Left+11,top,27,12,ScreenOff,"mono",false);
            if(muted||hot){
                if(wide)Box(r.Right-29,r.Top+13,16,4,2,hot?Ice:label);
                else Dot(r.Left+35,top,3,hot?Ice:label);
            }
            if(wide && key==""){
                float cy=MidY(r)+5;
                int size=r.Width>220?18:16;
                float length=Math.Min(r.Width-52,g.MeasureString(name,Face(size,"bold"),1000,StringFormat.GenericTypographic).Width+5);
                float left=MidX(r)-(length+33)*.5f;
                ActionIcon(t,left+11,cy,21,icon);
                Type(name,left+32,cy,length+3,size,label,"bold",false);
            }else{
                if(key=="")ActionIcon(t,r.Right-20,top+1,17,icon);
                else {
                    int padding=muted?41:30;
                    using(var brush=new SolidBrush(ScreenOff))
                    using(var fmt=new StringFormat(mixerLeft){Alignment=StringAlignment.Far}){
                        var rc=new RectangleF(r.Left+padding,top-12,r.Width-padding-9,24);
                        g.DrawString(key,Face(key.Length>10?10:12,"mono"),brush,rc,fmt);
                    }
                }
                bool wrap=name.Length>=12&&name.IndexOf(' ')>=0&&r.Height>=70;
                if(wrap){
                    using(var fmt=new StringFormat(aligned){LineAlignment=StringAlignment.Far,FormatFlags=StringFormatFlags.LineLimit})
                    using(var brush=new SolidBrush(label)){
                        g.DrawString(name,Face(14,"bold"),brush,new RectangleF(r.X+10,r.Top+27,r.Width-17,r.Height-35),fmt);
                    }
                }
                else Type(name,r.X+10,r.Bottom-20,r.Width-17,14,label,"bold",false);
            }
        }
    }
}
