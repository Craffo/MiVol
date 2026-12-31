using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MiVol {
    partial class Desk {
        static readonly Color GreenLed=C(0x5de6ac),AmberLed=C(0xffc36b),BlueLed=C(0x90d9ff);
        static Rectangle SpanKeys(int first,int last) {
            var a=MixerRect(first);var b=MixerRect(last);
            return Rectangle.FromLTRB(a.Left,a.Top,b.Right,b.Bottom);
        }
        // The socket lip catches the same light as the meter cut-outs.
        void Recess(Rectangle r,int radius) {
            var edge=r;edge.Offset(0,1);
            Outline(edge,radius,White(188),1.6f);
            Relief(r,radius,C(0x13181c),C(0x43494e),Shade(147));
        }
        void Jewel(float x,float y,float radius,Color color) {
            Dot(x,y+1,radius+1.6f,White(135));
            Dot(x,y,radius+1.5f,C(0x50575c));
            Dot(x,y,radius+.8f,C(0x171b20));
            if(color.A!=0) {
                Dot(x,y,radius+4,Color.FromArgb(39,color));
                DialDisc(x,y,radius,color,LensShadow(color),90);
                Dot(x-.16f*radius,y-.42f*radius,radius*.35f,White(149));
            } else DialDisc(x,y,radius,C(0x373d42),C(0x70767b),90);
        }
        static Color LensShadow(Color color){
            return Color.FromArgb((int)(color.R*.8f),(int)(color.G*.8f),(int)(color.B*.8f));
        }
        void MarkLogo() {
            using(var b=new SolidBrush(Carbon)){
                for(int i=0;i<5;i++){
                    int x=36+i*7,y=32+(i==1?-8:i==3?9:i==4?-4:0);
                    g.FillPolygon(b,new[]{new Point(x,y),new Point(x+5,y),new Point(x,y+21),new Point(x-5,y+21)});
                }
            }
            Type("MiVol",76,41,90,28,Carbon,"logo",false);
            Divide(174,24,60);
        }
        void InputPlate() {
            var r=MixerRect(115);
            if(hover==115)Box(r.X,r.Y,r.Width,r.Height,9,White(81),Shade(28));
            bool ready=midi.Online && !linkFailed && !connecting;
            string port=String.IsNullOrWhiteSpace(midi.Status)?L.T("Scegli controller","Select controller"):midi.Status;
            bool named=profile.Custom&&!String.IsNullOrWhiteSpace(profile.Layout.DisplayName);
            string title=named?profile.Layout.DisplayName:port;
            string sub=named && port!=title?port:!profile.Custom&&mackie?"MACKIE CONTROL":"MIDI IN";
            if(!ready) {
                if(!named && !String.IsNullOrWhiteSpace(profile.CurrentPort))title=profile.CurrentPort;
                else if(!named && linkFailed)title=L.T("Ingresso MIDI","MIDI input");
                sub=connecting?MonitorCaption:linkFailed?L.T("Motore scollegato","Engine offline"):
                    named||title!=port?port:L.T("Scegli ingresso  /  F4","Select input  /  F4");
            }
            Jewel(r.X+17,42,4.7f,ready?C(0x28dd91):AmberLed);
            Type(title,r.X+34,32,r.Width-66,17,Carbon,"bold",false,14);
            Type(sub,r.X+34,53,r.Width-61,13,ready?Engraved:C(0x8c4009),"mono",false,12);
            float textWidth=Math.Max(g.MeasureString(title,Face(17,"bold"),1000,StringFormat.GenericTypographic).Width,
                g.MeasureString(sub,Face(13,"mono"),1000,StringFormat.GenericTypographic).Width);
            Chevron(Math.Min(r.Right-16,r.X+54+textWidth),42,4.5f,0,Carbon);
        }
        void Chevron(float x,float y,float s,int direction,Color color){
            using(var p=new Pen(color,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
                if(direction==0)g.DrawLines(p,new[]{new PointF(x-s,y-s*.45f),new PointF(x,y+s*.5f),new PointF(x+s,y-s*.45f)});
                else g.DrawLines(p,new[]{new PointF(x-s*.45f*direction,y-s),new PointF(x+s*.5f*direction,y),new PointF(x-s*.45f*direction,y+s)});
            }
        }
        void LayerBank(){
            var rail=SpanKeys(102,103);
            Type("LAYER",rail.Left-69,42,58,13,Engraved,"mono");
            Recess(Rectangle.Inflate(rail,2,2),8);
            for(int i=0;i<2;i++){
                var r=MixerRect(102+i);
                bool on=layer==i,over=hover==i+102;
                Relief(r,6,on?C(0x292d32):over?C(0x63696e):C(0x52575d),on?C(0x171b20):C(0x252a30),C(0x111418));
                Outline(Rectangle.Inflate(r,-1,-1),5,White(on?19:45));
                float cx=MidX(r);
                Type(i==0?"A":"B",r.Left,40,r.Width,16,on||over?Ice:C(0xc8d0d6),"bold");
                Box(cx-7,53,14,2.7f,1.3f,on?Ice:Shade(160));
            }
        }
        void PanelKey(int id,string caption,bool active,Color signal) {
            var r=MixerRect(id);
            bool over=hover==id;
            Color a=active?C(0x353b41):over?Color.White:C(0xe5e8eb);
            Color b=active?C(0x1d2126):over?C(0xd7dce0):C(0xbcc2c8);
            Color ink=active?Ice:Carbon;
            Relief(r,5,a,b,Shade(163));
            Outline(Rectangle.Inflate(r,-1,-1),4,White(active?27:128));
            float x=r.Left+20,y=MidY(r);
            if(id==105) Jewel(x,y,3.2f,active?signal:Color.Transparent);
            else PanelIcon(id,x,y,active?signal:ink);
            Type(caption.ToUpperInvariant(),r.Left+31,y,r.Width-42,13,ink);
        }
        void SettingsWheel() {
            var r=MixerRect(101);float x=MidX(r),y=MidY(r);
            Dot(x,y+1.1f,21.8f,White(165));
            DialDisc(x,y,21.5f,C(0x565c62),C(0x858c93),80);
            Dot(x,y,20,C(0x353a40));
            DialDisc(x,y,18.9f,C(0xf5f6f7),C(0x9199a0),71);
            DialDisc(x,y,17,hover==101?Color.White:C(0xe0e4e6),hover==101?C(0xf0f2f4):C(0xc3c8cd),80);
            PanelIcon(101,x,y,Carbon);
        }
        void DeckHeader() {
            MarkLogo();
            InputPlate();
            if(!profile.Custom)LayerBank();
            Recess(Rectangle.Inflate(SpanKeys(105,104),2,2),7);
            PanelKey(105,MonitorCaption,monitor||connecting||linkFailed,AmberLed);
            PanelKey(112,"Layout",false,Color.Transparent);
            PanelKey(104,editing?L.T("Fine","Done"):L.T("Mappa","Map"),editing,BlueLed);
            SettingsWheel();
        }

        // Use the same stroke and optical size on the engraved symbols.
        void PanelIcon(int id,float x,float y,Color color){
            var save=g.Save();
            try {
                g.TranslateTransform(x,y);
                using(var p=new Pen(color,1.65f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                using(var b=new SolidBrush(color)) {
                    switch(id) {
                        case 112:
                            for(int i=0;i<4;i++)g.DrawRectangle(p,i%2*9-7,i/2*9-7,5,5);
                            break;
                        case 104:
                            if(editing)g.DrawLines(p,new[]{new Point(-7,0),new Point(-2,5),new Point(7,-5)});
                            else for(int i=-1;i<=1;i++){
                                float at=i==0?-3:3;
                                g.DrawLine(p,-7,i*5,7,i*5);
                                g.FillEllipse(b,at-2,i*5-2,4,4);
                            }
                            break;
                        case 101:
                            g.DrawEllipse(p,-6.5f,-6.5f,13,13);
                            g.DrawEllipse(p,-2.3f,-2.3f,4.6f,4.6f);
                            p.Width=2.3f;
                            for(int i=0;i<8;i++){g.DrawLine(p,0,-6.3f,0,-8);g.RotateTransform(45);}
                            break;
                        case 109:
                            g.DrawEllipse(p,-9,-9,18,18);
                            g.DrawArc(p,-2.7f,-5,5.4f,5,185,230);
                            g.DrawLine(p,1.55f,-.5f,0,1.2f);
                            g.FillEllipse(b,-1,3.7f,2,2);
                            break;
                        case 110:
                            g.DrawLines(p,new[]{new Point(-10,1),new Point(-6,1),new Point(-3,-7),new Point(1,7),
                                new Point(4,-3),new Point(6,1),new Point(10,1)});
                            break;
                        case 108:
                            g.DrawLines(p,new[]{new Point(-8,3),new Point(-8,7),new Point(8,7),new Point(8,3)});
                            g.DrawLine(p,0,-8,0,2);
                            g.DrawLines(p,new[]{new Point(-4,-2),new Point(0,2),new Point(4,-2)});
                            break;
                        case 107:
                            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                                if(i+j==0)g.DrawEllipse(p,i*6-1.6f,j*6-1.6f,3.2f,3.2f);
                                else g.FillEllipse(b,i*6-1.4f,j*6-1.4f,2.8f,2.8f);
                            }
                            break;
                        case 106:
                            g.DrawEllipse(p,-4,-4,8,8);
                            for(int i=0;i<8;i++){g.DrawLine(p,0,-6.8f,0,-8.1f);g.RotateTransform(45);}
                            break;
                    }
                }
            } finally {g.Restore(save);}
        }
        void PlateTool(int id,string caption="",bool enabled=true) {
            var r=MixerRect(id);float x=MidX(r),y=MidY(r);
            bool over=enabled&&hover==id;
            Color c=!enabled?C(0x747e88):over?Carbon:C(0x343d46);
            if(over)Box(r.X+1,r.Y+2,r.Width-2,r.Height-4,7,White(95),Shade(41));
            if(id==113||id==114){Chevron(x,y,6,id==113?-1:1,c);return;}
            if(id==111){
                Type(L.T("IT","EN"),r.X,y,r.Width,16,c,"mono");
                return;
            }
            if(caption==""){PanelIcon(id,x,y,c);return;}
            int pad=id==108?16:9;
            PanelIcon(id,r.X+pad+10,y,c);
            Type(caption,r.X+pad+26,y,r.Width-pad-32,14,c,"bold",false);
        }
        void GridLegend() {
            if(grid.Pages>1){
                PlateTool(113,"",page>0);
                Type(L.T("Pagina ","Page ")+(page+1)+" / "+grid.Pages,558,621,163,14,Carbon);
                PlateTool(114,"",page+1<grid.Pages);
                return;
            }
            int sliders=0,keys=0,knobs=0;
            foreach(var item in profile.Layout.Items)if(!item.Continuous)keys++;else if(item.Kind=="Knob")knobs++;else sliders++;
            string desc=sliders>0?sliders+" FADER":"";
            if(knobs>0)desc+=(desc==""?"":"   /   ")+knobs+L.T(knobs==1?" MANOPOLA":" MANOPOLE",knobs==1?" KNOB":" KNOBS");
            if(keys>0)desc+=(desc==""?"":"   /   ")+keys+L.T(keys==1?" TASTO":" TASTI",keys==1?" BUTTON":" BUTTONS");
            Type(desc,508,621,263,14,Engraved,"mono");
        }
        void LightTools() {
            PlateTool(107,L.T("Editor LED","LED editor"));
            PlateTool(106,String.IsNullOrWhiteSpace(ledCaption)?L.T("Luci ed effetti","Lights"):L.T("Luci · ","Lights · ")+ledCaption);
            if(!ledActive)return;
            var r=MixerRect(106);
            Dot(r.Left+19,MidY(r),2.6f,C(0xc76626));
            if(!inDialog && rule<0 && profile.Lights.Idle>0) {
                var light=profile.Lights;long ms=uptime.ElapsedMilliseconds-touched;
                double amount=effect==0?ms/(light.Seconds*1000.0):light.RestSeconds>0?(ms-light.Seconds*1000.0)/(light.RestSeconds*1000.0):1;
                Line(C(0x944f19),2,r.Left+35,636,r.Left+35+103*(float)Math.Max(0,Math.Min(1,amount)),636);
            }
        }
        void DeckFooter() {
            StatusGlass();
            if(profile.Custom)GridLegend();else LightTools();
            Divide(781,609,633);
            PlateTool(109);PlateTool(110);PlateTool(111);
            Divide(957,609,633);
            PlateTool(108,L.T("In background","Background"));
        }
    }
}
