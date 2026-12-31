using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        const int W=1156,H=662;
        static Color C(int rgb) { return Color.FromArgb(255,Color.FromArgb(rgb)); }
        static readonly bool Contrast=SystemInformation.HighContrast;
        static readonly Color Bg=Contrast?Color.Black:C(0x101216), Panel=Contrast?Color.Black:C(0x1c2026),
            Edge=Contrast?C(0x565e68):C(0x30353e), Ink=Contrast?Color.White:C(0xf6f7fa),
            Dim=Contrast?Color.White:C(0xa6afbd), Faint=Contrast?Color.White:C(0x99a5b7), Mint=C(0x62ecc2), Amber=C(0xffbf73), Red=C(0xff8783);
        static readonly Color[] Tint={Mint,Mint,C(0x94baff),C(0x94baff),C(0x94baff),C(0xc3a3ff),C(0xc3a3ff),C(0xff9f9b),Amber};
        readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        readonly StringFormat centered=Format(StringAlignment.Center),aligned=Format(StringAlignment.Near);
        static StringFormat Format(StringAlignment alignment) {
            return new StringFormat { Alignment=alignment,LineAlignment=StringAlignment.Center,
                Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap };
        }
        Graphics g;
        float scale=1,ox,oy;
        int hover=-1,drag=-1;
        float initial,y0;
        bool moved;
        Font Face(int size,string kind) {
            int key=size*5+(kind=="logo"?4:kind=="icon"?1:kind=="mono"?2:kind=="bold"?3:0);
            Font f;
            if(!fonts.TryGetValue(key,out f)) {
                string family=kind=="icon"?"Segoe MDL2 Assets":kind=="mono"?"Consolas":kind=="bold"?"Segoe UI Semibold":"Segoe UI";
                fonts[key]=f=new Font(family,size,kind=="logo"?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            }
            return f;
        }
        void TextAt(string s,float x,float y,float width,int size,Color color,string kind="regular",bool center=true) {
            using(var b=new SolidBrush(color)) g.DrawString(s,Face(size,kind),b,new RectangleF(x,y-20,width,40),center?centered:aligned);
        }
        void Line(Color color,float width,float x,float y,float x2,float y2) {
            using(var p=new Pen(color,width)) g.DrawLine(p,x,y,x2,y2);
        }
        void Box(float x,float y,float w,float h,float r,Color fill,Color? stroke=null) {
            using(var path=new GraphicsPath()) {
                float d=r*2;
                path.AddArc(x,y,d,d,180,90); path.AddArc(x+w-d,y,d,d,270,90);
                path.AddArc(x+w-d,y+h-d,d,d,0,90); path.AddArc(x,y+h-d,d,d,90,90); path.CloseFigure();
                using(var b=new SolidBrush(fill)) g.FillPath(b,path);
                if(stroke.HasValue) using(var p=new Pen(stroke.Value)) g.DrawPath(p,path);
            }
        }
        void Ring(float x,float y,float radius,Color color,float sweep,float thickness) {
            if(sweep<=0) return;
            using(var p=new Pen(color,thickness) { StartCap=LineCap.Round, EndCap=LineCap.Round })
                g.DrawArc(p,x-radius,y-radius,2*radius,2*radius,135,sweep);
        }
        void Dot(float x,float y,float r,Color color) {
            using(var b=new SolidBrush(color)) g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        void Heading(string label,int y,string hint) {
            TextAt(label,32,y,195,20,Ink,"bold",false);
            if(focusId>=0 && y==122)hint=L.T("Invio per modificare  ·  Spazio per mute  ·  ↑ ↓ per il volume","Enter to edit  ·  Space to mute  ·  ↑ ↓ for volume");
            TextAt(hint,178,y,y==122?263:551,14,Dim,"regular",false);
        }
        protected override void OnPaint(PaintEventArgs e) {
            if(!Contrast){PaintMixer(e);return;}
            g=e.Graphics; g.Clear(Bg);
            scale=Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);
            if(scale<=0) return;
            ox=(ClientSize.Width-W*scale)/2; oy=(ClientSize.Height-H*scale)/2;
            g.TranslateTransform(ox,oy); g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias; g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
            Box(32,23,39,39,11,Mint);
            for (int i=0;i<3;i++) {
                int x=43+i*8; Line(Bg,2,x,32,x,53);
                Box(x-3, i==1?44:35,6,6,2,Bg);
            }
            TextAt("MiVol",81,40,114,27,Ink,"bold",false);
            Line(Edge,1,188,28,188,57);
            Box(205,24,263,37,8,hover==101?Panel:Bg);
            Dot(222,43,4,midi.Online?Mint:Amber);
            TextAt(midi.Status+(mackie?"   ·   MC":""),234,42,207,14,Dim,"bold",false);
            TextAt("\uE70D",440,43,18,11,Dim,"icon");
            Box(479,23,156,40,9,monitor?Amber:hover==105?Edge:Panel,monitor?Amber:Edge);
            TextAt(MonitorCaption,479,42,156,15,monitor?Bg:Ink,"bold");
            Box(658,23,208,40,10,C(0x191c22),Edge);
            if(profile.Custom)TextAt(profile.Layout.DisplayName!=""?profile.Layout.DisplayName:profile.Layout.Items.Count+L.T(" controlli MIDI"," MIDI controls"),658,42,208,15,Mint,"bold");
            else for(int i=0;i<2;i++) {
                if(layer==i || hover==102+i) Box(662+i*100,27,100,32,7,layer==i?C(0x343b45):Edge);
                TextAt(i==0?"Layer A":"Layer B",662+i*100,42,100,14,layer==i?Ink:Dim,"bold");
            }
            Box(884,23,174,40,9,editing?Mint:hover==104?Edge:Panel,editing?Mint:Edge);
            TextAt(editing?"\uE73E":"\uE70F",897,43,32,15,editing?Bg:Ink,"icon");
            TextAt(editing?L.T("Fine","Done"):L.T("Modifica","Edit"),927,42,112,15,editing?Bg:Ink,"bold");
            Box(1082,23,42,40,9,hover==101?Edge:Panel,Edge);
            TextAt("\uE713",1082,43,42,18,Ink,"icon");
            Line(Edge,1,0,86,W,86);
            Heading("Mixer",122,monitor?L.T("Solo MIDI   ·   L’audio resta invariato","MIDI only   ·   Audio stays unchanged"):
                editing?L.T("Seleziona un controllo da configurare","Choose a control to configure"):
                L.T("Trascina o usa il clic destro","Drag or right-click to edit"));
            Tool(115,447,144,L.T("Controller","Controllers"),"F4");
            Tool(112,600,128,"Layout","F3");
            Tool(109,737,123,L.T("Guida","Setup"),"F1");
            Tool(110,869,158,L.T("Diagnostica","Diagnostics"),"F2");
            Tool(111,1036,88,L.T("IT","EN"),"\uE774",true);
            if(profile.Custom)DrawBoard();
            else {
                for(int i=0;i<9;i++) DrawChannel(i);
                Heading(L.T("Scorciatoie","Shortcuts"),408,monitor?L.T("Premi un tasto sul controller per vedere il comando associato.","Press a controller button to see its action."):editing?L.T("Scegli un tasto per cambiare azione o usare MIDI Learn.","Choose a button to edit or use MIDI Learn."):L.T("Clicca un tasto per configurarlo. Le azioni partono dal controller.","Click to configure. Actions run from the controller."));
                for (int i=0;i<16;i++) DrawPad(i);
            }
            Line(Edge,1,32,609,1124,609);
            TextAt("\uE9D9",30,634,24,16,Mint,"icon");
            string status=notice!=""?notice:editing?L.T("Modalità modifica    /    Le assegnazioni vengono salvate su questo PC.","Editing    /    Mappings are saved locally."):
                midi.Online?L.T("In ascolto    /    ","Listening    /    ")+midi.Status:profile.Custom?L.T("Scegli un ingresso MIDI in Layout.","Select a MIDI input in Layout."):L.T("Collega X-TOUCH MINI in modalità Standard o MC, oppure seleziona un ingresso.","Connect X-TOUCH MINI or select an input.");
            TextAt(focusId>=0?ItemName(focusId):hover==108?L.T("Riapri MiVol dall’icona vicino all’orologio o da MiVol.exe.","Reopen MiVol from the tray icon or MiVol.exe."):status,64,634,462,14,Dim,"regular",false);
            Box(540,617,150,34,8,hover==108?Edge:Panel,Edge);
            TextAt(L.T("In background","Background"),540,633,150,14,Ink,"bold");
            if(profile.Custom)BoardFooter();
            else {
                Box(703,617,149,34,8,hover==107?Edge:Panel,Edge);
                TextAt(L.T("Editor LED","LED editor"),703,633,149,14,Mint,"bold");
                Box(865,617,259,34,8,hover==106?Edge:Panel,Edge);
                Dot(883,634,4,ledActive?Amber:Faint);
                TextAt(L.T("Luci ed effetti   /   ","Lights and effects   /   ")+ledCaption,895,633,222,14,ledActive?Amber:Ink,"bold",false);
                if(ledActive && !inDialog && rule<0 && profile.Lights.Idle>0) {
                    var light=profile.Lights;
                    long ms=uptime.ElapsedMilliseconds-touched;
                    double amount=effect==0 ? ms/(light.Seconds*1000.0) :
                        light.RestSeconds>0 ? (ms-light.Seconds*1000L)/(light.RestSeconds*1000.0) : 1;
                    float width=(float)(235*Math.Max(0,Math.Min(1,amount)));
                    if(width>0)Line(effect==0?Mint:Amber,2,877,649,877+width,649);
                }
            }
            if(focusId>=0 && ContainsFocus) {
                var rect=ActualBounds(focusId);rect.Inflate(3,3);
                using(var pen=new Pen(Ink,2))g.DrawRectangle(pen,rect);
            }
            g=null;
        }
        void DrawChannel(int i) {
            bool master=i==8;
            int x=master?1008:32+i*121,w=master?116:111,cx=x+w/2;
            Level l=levels[i];
            Binding s=profile.Slots[layer*33+i];
            int ix=layer*33+i;
            bool input=incoming[ix].HasValue && (monitor || l==null || waiting[ix]);
            Color signal=C(0x75d4ff);
            Color accent=l==null?Faint:l.Muted?Red:Tint[i];
            if(input) accent=signal;
            bool hot=hover==i || flash==i || drag==i;
            Box(x,153,w,master?429:218,13,hot?C(0x242a31):Panel,hot?Tint[i]:Edge);
            TextAt(input?"MIDI "+(master?"FD":(i+1).ToString("00")):master?"FADER":(i+1).ToString("00"),x,174,w,13,input?signal:Tint[i],"mono");
            TextAt(L.Label(s),x+3,198,w-6,s.Name.Length>10?13:15,Ink,"bold");
            if(master) {
                string mode=monitor?L.T("Solo prova","Test only"):s.Target=="master" && audio.FixedVolume?L.T("Uscita fissa","Fixed output"):s.Target==""?"":s.Mode=="Relative"?L.T("Relativo","Relative"):s.Mode=="Direct"?L.T("Diretto","Direct"):waiting[ix]?L.T("Aggancia","Match"):L.T("Aggancio","Pickup");
                TextAt(mode,x,217,w,12,(waiting[ix]&&!monitor)||mode==L.T("Uscita fissa","Fixed output")?Amber:Dim,"bold");
            }
            float val=input?incoming[ix].Value:l==null?0:l.Value;
            string amount=l==null&&!input?"—":Math.Round(val*100)+"%";
            if(master) {
                for (int t=0;t<=20;t++) {
                    int y=235+12*t;
                    Line(t%5==0?Dim:Faint,1,cx-31,y,cx-(t%5==0?17:24),y);
                    Line(t%5==0?Dim:Faint,1,cx+31,y,cx+(t%5==0?17:24),y);
                }
                Box(cx-4,229,8,252,4,Bg);
                if(val>0) Box(cx-2,475-val*240,4,val*240+3,2,accent);
                float handle=475-val*240;
                if(input && l!=null) {
                    float target=475-l.Value*240;
                    Line(Amber,3,cx-37,target,cx-16,target); Line(Amber,3,cx+16,target,cx+37,target);
                }
                Box(cx-20,handle-10,40,21,5,accent);
                Line(Bg,2,cx-13,handle,cx+13,handle);
                TextAt(amount,x,509,w,21,accent,"bold");
            } else {
                for (int t=0;t<=12;t++) {
                    double a=(135+22.5*t)*Math.PI/180;
                    Dot(cx+(float)Math.Cos(a)*45,266+(float)Math.Sin(a)*45,1.3f,
                        (l!=null||input) && val*12>=t?accent:C(0x4a525e));
                }
                Ring(cx,266,37,C(0x363e48),270,5);
                Ring(cx,266,37,accent,270*val,5);
                Dot(cx,266,29,C(0x14181d));
                TextAt(amount,x,265,w,18,input?signal:l==null?Faint:Ink,"bold");
            }
            int button=master?99:i+9,by=master?534:321;
            bool muted=l!=null && l.Muted;
            string press=master?"Mute":L.Label(profile.Slots[layer*33+9+i]);
            bool custom=!master && !profile.Slots[layer*33+9+i].Target.StartsWith("channel:");
            Box(x+11,by,w-22,33,7,hover==button||flash==button?Edge:muted?C(0x482d34):C(0x252b33));
            if(input && l!=null) TextAt((monitor?"Win ":val<l.Value?"↑ ":"↓ ")+Math.Round(l.Value*100)+"%",x+10,by+16,w-20,13,monitor?Dim:Amber,"bold");
            else if(custom||l==null) TextAt(custom?press:s.Target==""?L.T("Configura","Set up"):L.T("In attesa","Waiting"),x+12,by+16,w-24,13,Dim,"bold");
            else {
                TextAt(muted?"\uE74F":"\uE767",x+18,by+17,21,14,muted?Red:Dim,"icon");
                TextAt(muted?L.T("Muto","Muted"):"Mute",x+37,by+16,w-50,13,muted?Red:Dim,"bold");
            }
        }
        void DrawPad(int i) {
            int x=32+(i%8)*121,y=437+(i/8)*77;
            var s=profile.Slots[layer*33+i+17];
            bool hot=hover==i+17 || flash==i+17;
            bool mute=s.Target.StartsWith("mute:") || s.Target.StartsWith("channel:");
            string hint=mute?"Mute":s.Target.StartsWith("key:")?s.Target.Substring(4):s.Target=="sys:previous"?"Alt+Tab":s.Target.StartsWith("sys:")?L.T("Sistema","System"):"—";
            if(hint=="MediaPlayPause") hint="▶  Ⅱ";
            if(hint=="MediaPreviousTrack") hint="|◀";
            if(hint=="MediaNextTrack") hint="▶|";
            Box(x,y,111,67,10,hot?C(0x29343a):Panel,hot?Mint:Edge);
            TextAt((i+1).ToString("00"),x+9,y+15,24,11,Faint,"mono",false);
            if(mute) {
                string target=s.Target.StartsWith("channel:")?profile.Slots[layer*33+s.Target[8]-'0'].Target:s.Target.Substring(5);
                for(int channel=0;channel<9;channel++) {
                    if(profile.Slots[layer*33+channel].Target==target && levels[channel]!=null) {
                        Dot(x+96,y+15,3,levels[channel].Muted?Red:Mint); break;
                    }
                }
            }
            TextAt(L.Label(s),x+3,y+29,105,14,Ink,"bold");
            TextAt(hint,x+2,y+50,107,hint.Length>=13?11:12,i<5&&layer==0?Mint:Dim);
        }
        PointF Local(MouseEventArgs e) { return new PointF((e.X-ox)/scale,(e.Y-oy)/scale); }
        int Hit(PointF p) {
            if(!Contrast)return MixerHit(p);
            float x=p.X,y=p.Y;
            if(y>=104 && y<=140) {
                if(x>=447 && x<=591)return 115;
                if(x>=600 && x<=728)return 112;
                if(x>=737 && x<=860)return 109;
                if(x>=869 && x<=1027)return 110;
                if(x>=1036 && x<=1124)return 111;
            }
            if(x>=540 && x<=690 && y>=617 && y<=651) return 108;
            if(!profile.Custom && x>=703 && x<=852 && y>=617 && y<=651) return 107;
            if(!profile.Custom && x>=865 && x<=1124 && y>=617 && y<=651) return 106;
            if(y>=20&&y<=65) {
                if((x>=205&&x<=468)||(x>=1080&&x<=1125)) return 101;
                if(x>=479&&x<=635) return 105;
                if(!profile.Custom && x>=658&&x<=866) return x<762?102:103;
                if(x>=884&&x<=1058) return 104;
            }
            if(profile.Custom) {
                var point=Point.Truncate(p);
                if(page>0 && BoundsOf(113).Contains(point))return 113;
                if(page+1<grid.Pages && BoundsOf(114).Contains(point))return 114;
                int index=grid.Hit(page,point);
                return index<0?-1:200+index;
            }
            if(x>=1008&&x<=1124&&y>=153&&y<=582) return y>=530?99:8;
            if(x<32||x>990||(x-32)%121>111) return -1;
            int col=(int)((x-32)/121);
            if(y>=153&&y<=371) return y>=316?9+col:col;
            if(y>=437&&y<=581&&(y-437)%77<=67) return 17+col+(y>=514?8:0);
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            PointF p=Local(e); int hit=Hit(p);
            if(hit!=hover) { hover=hit; Cursor=hit<0?Cursors.Default:Cursors.Hand; Invalidate(); }
            if(drag<0) return;
            if(Math.Abs(p.Y-y0)>2) moved=true;
            if(moved) {
                if(profile.Custom) { DragBoard(drag,p.Y);return; }
                Apply(profile.Slots[layer*33+drag].Target,drag==8?RailValue(MasterRail,p.Y):initial+(y0-p.Y)/175,null,drag);
            }
        }
        protected override void OnMouseLeave(EventArgs e) { hover=-1; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { if(!Capture) drag=-1; }
        protected override void OnMouseDown(MouseEventArgs e) {
            if(e.Button!=MouseButtons.Left && e.Button!=MouseButtons.Right)return;
            PointF p=Local(e); int h=Hit(p); if(h<0) return;
            focusId=-1;
            if(h>=200) { PressBoard(h-200,p,e.Button);return; }
            if(h>=101) { if(e.Button==MouseButtons.Left)ActivateTool(h);return; }
            if(editing||e.Button==MouseButtons.Right||(!Contrast && h<=8 && p.Y<GlassTop+GlassHeight)) {
                Edit(layer*33+(h==99?8:h));return;
            }
            if(monitor)return;
            if(h==99) { Toggle(profile.Slots[layer*33+8].Target,8);return; }
            if(h>=17) { Edit(layer*33+h);return; }
            if(!Contrast&&h<8&&p.Y<205)return;
            if(h>=9) {
                string target=profile.Slots[layer*33+h].Target;
                if(target.StartsWith("channel:")) Toggle(profile.Slots[layer*33+target[8]-'0'].Target,target[8]-'0');
                else Edit(layer*33+h);
                return;
            }
            if(levels[h]==null) { Edit(layer*33+h); return; }
            if(h==8 && (p.Y<MasterRail.Top-15 || p.Y>MasterRail.Bottom+15)) return;
            drag=h; initial=levels[h].Value; y0=p.Y; moved=false; Capture=true;
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            if(drag<0) return;
            int i=drag; drag=-1; Capture=false;
            if(profile.Custom) {
                if(!moved && profile.Layout.Items[i].Kind=="Fader")DragBoard(i,Local(e).Y);
                return;
            }
            if(!moved) {
                string id=profile.Slots[layer*33+i].Target;
                if(i==8) Apply(id,RailValue(MasterRail,Local(e).Y),null,i);
                else Toggle(id,i);
            }
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            int h=Hit(Local(e));
            if(h>=200 && !monitor && !editing && profile.Dial(h-200) && levels[h-200]!=null)
                Apply(profile.At(h-200).Target,levels[h-200].Value+.02f*(e.Delta/120f),null,h-200);
            if(!monitor && !editing && h>=0 && h<=8 && levels[h]!=null)
                Apply(profile.Slots[layer*33+h].Target,levels[h].Value+.02f*(e.Delta/120f),null,h);
        }
    }
}
