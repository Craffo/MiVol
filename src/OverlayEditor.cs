using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class OverlayEditor:Form {
        // Only the explicit Test action creates a topmost window. The embedded
        // preview uses the same renderer and placement rules on a sample desktop.
        readonly OverlayOptions draft;
        readonly string[] ids;
        readonly Button[] spots=new Button[9];
        readonly Label note,position;
        readonly MiniScreen desktop;
        readonly Font body,strong,heading,small;
        readonly float factor,dpi;
        readonly bool contrast=SystemInformation.HighContrast;
        Overlay preview;
        bool ready;
        public OverlayOptions Result { get {return draft;} }
        int P(int n) {return (int)Math.Round(factor*n);}
        Color Ink {get{return contrast?SystemColors.ControlText:StudioChrome.Ink;}}
        Color Dim {get{return contrast?SystemColors.ControlText:StudioChrome.Dim;}}
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.TabIndex=Controls.Count;
            c.SetBounds(P(x),P(y),P(w),P(h));
            Controls.Add(c);
            if(addingTo>=0)pages[addingTo].Add(c);
            return c;
        }
        Label Caption(string text,int x,int y,int w,int h,Font font) {
            return Put(new Label{Text=text,UseMnemonic=false,BackColor=Color.Transparent,
                ForeColor=Ink,Font=font,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);
        }
        Button Key(string text,int x,int y,int w,int h,bool primary,Action action) {
            Button btn=contrast?new Button{FlatStyle=FlatStyle.System}:new StudioButton{Dark=primary};
            btn.Text=text;btn.Font=strong;btn.Cursor=Cursors.Hand;
            btn.Click+=delegate {action();};
            return Put(btn,x,y,w,h);
        }
        void Number(string caption,int y,int min,int max,int value,int step,Action<int> change) {
            Caption(caption,580,y,191,30,body);
            var input=Put(new NumericUpDown{Minimum=min,Maximum=max,Increment=step,Value=value,
                AccessibleName=caption,Font=strong,TextAlign=HorizontalAlignment.Center,
                BackColor=contrast?SystemColors.Window:Color.FromArgb(242,244,246),
                ForeColor=contrast?SystemColors.WindowText:Ink,BorderStyle=BorderStyle.FixedSingle},782,y+2,114,28);
            input.ValueChanged+=delegate{change((int)input.Value);Changed();};
        }

        public OverlayEditor(OverlayOptions prefs,float dpi):this(prefs,dpi,Screen.AllScreens) {}
        internal OverlayEditor(OverlayOptions prefs,float dpi,Screen[] displays):this(prefs,dpi,displays,Available(displays)) {}
        static Size Available(Screen[] displays) {
            var primary=Array.Find(displays,s=>s.Primary);
            return primary==null?Size.Empty:primary.WorkingArea.Size;
        }
        internal OverlayEditor(OverlayOptions prefs,float dpi,Screen[] displays,Size area) {
            draft=prefs.Copy();draft.Style=StudioIndicator.Normal(draft.Style);this.dpi=dpi;
            float fit=area.IsEmpty?dpi:Math.Min(dpi,Math.Min((area.Width-40f)/920,(area.Height-90f)/606));
            factor=Math.Max(.75f,fit);
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            body=new Font("Segoe UI",15*factor,GraphicsUnit.Pixel);
            strong=new Font("Segoe UI Semibold",15*factor,GraphicsUnit.Pixel);
            small=new Font("Segoe UI Semibold",13*factor,GraphicsUnit.Pixel);
            heading=new Font("Segoe UI Semibold",24*factor,GraphicsUnit.Pixel);
            Font=body;ForeColor=Ink;BackColor=contrast?SystemColors.Control:StudioChrome.Paper;
            Text="MiVol   /   Mini display";
            FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            ClientSize=new Size(P(920),P(606));
            SuspendLayout();

            Caption("Mini display",73,13,202,43,heading);
            var reduced=Put(new CheckBox{Checked=draft.Reduced,Font=strong,ForeColor=Ink,
                BackColor=Color.Transparent,Cursor=Cursors.Hand,Text=L.T("Formato ridotto","Smaller layout")},358,15,200,40);
            reduced.CheckedChanged+=delegate{draft.Reduced=reduced.Checked;Changed();};
            var active=Put(new CheckBox{Checked=draft.Enabled,Font=strong,ForeColor=Ink,
                BackColor=Color.Transparent,Cursor=Cursors.Hand,Text=L.T("Mostra il display quando uso MiVol","Show the display when using MiVol")},580,15,316,40);
            active.CheckedChanged+=delegate {
                draft.Enabled=active.Checked;
                if(!draft.Enabled && preview!=null)preview.Dismiss();
            };
            var styles=new[]{StudioIndicator.Compact,StudioIndicator.Studio,StudioIndicator.Minimal};
            for(int i=0;i<styles.Length;i++){
                string style=styles[i];
                var pick=Put(new SkinKey{Text=style,Font=strong,Checked=draft.Style==style,
                    AccessibleName=style,Cursor=Cursors.Hand},24+i*180,84,172,40);
                pick.CheckedChanged+=delegate {
                    if(!pick.Checked)return;
                    draft.Style=style;Changed();
                };
            }
            desktop=Put(new MiniScreen(draft),24,139,532,305);
            BuildPlacement();
            BuildTabs();
            addingTo=0;
            Caption(L.T("Schermo","Display"),580,135,316,26,strong);
            var monitor=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,
                AccessibleName=L.T("Schermo","Display"),DropDownWidth=P(390),
                FlatStyle=contrast?FlatStyle.System:FlatStyle.Flat,
                BackColor=contrast?SystemColors.Window:Color.FromArgb(242,244,246),
                ForeColor=contrast?SystemColors.WindowText:Ink},580,165,316,31);
            ids=new string[2+displays.Length];ids[0]="";ids[1]="cursor";
            monitor.Items.Add(L.T("Schermo principale","Primary display"));
            monitor.Items.Add(L.T("Segui il puntatore","Follow pointer"));
            for(int i=0;i<displays.Length;i++) {
                var s=displays[i];ids[2+i]=s.DeviceName;
                monitor.Items.Add(s.DeviceName.Replace(@"\\.\DISPLAY",L.T("Schermo ","Display "))+"    ·    "+s.Bounds.Width+" × "+s.Bounds.Height+
                    (s.Primary?L.T("    ·    Principale","    ·    Primary"):s.Bounds.Height>s.Bounds.Width?L.T("    ·    Verticale","    ·    Portrait"):""));
            }
            int current=Array.IndexOf(ids,draft.Monitor);
            if(current<0) {
                monitor.Items.Add(L.T("Scollegato · uso il principale","Offline · using primary"));current=ids.Length;
            }
            monitor.SelectedIndexChanged+=delegate {
                int i=monitor.SelectedIndex;
                if(i<0)return;
                draft.Monitor=i==ids.Length?prefs.Monitor:ids[i];
                Screen selected=i>=2 && i<ids.Length?displays[i-2]:Array.Find(displays,s=>s.Primary);
                desktop.ScreenSize=selected==null?new Size(1600,900):selected.Bounds.Size;
                Changed();
            };

            monitor.SelectedIndex=current;
            Caption(L.T("Posizione","Position"),580,202,96,26,strong);
            position=Caption("",678,202,218,26,small);
            position.ForeColor=Dim;position.TextAlign=ContentAlignment.MiddleRight;
            var names=new[]{L.T("Alto a sinistra","Top left"),L.T("Alto al centro","Top center"),L.T("Alto a destra","Top right"),
                L.T("Centro a sinistra","Middle left"),L.T("Centro","Center"),L.T("Centro a destra","Middle right"),
                L.T("Basso a sinistra","Bottom left"),L.T("Basso al centro","Bottom center"),L.T("Basso a destra","Bottom right")};
            for(int i=0;i<spots.Length;i++){
                int n=i;
                spots[i]=Key("●",580+i%3*107,233+i/3*42,102,39,false,delegate {AnchorAt(n);});
                spots[i].AccessibleName=names[i];
            }
            Number(L.T("Dimensione (%)","Size (%)"),377,70,180,draft.Scale,10,v=>draft.Scale=v);
            Number(L.T("Durata (ms)","Duration (ms)"),422,500,6000,draft.Duration,100,v=>draft.Duration=v);
            Number(L.T("Margine (px)","Margin (px)"),467,0,120,draft.Margin,4,v=>draft.Margin=v);
            addingTo=1;BuildEvents();
            addingTo=2;BuildGaming();
            addingTo=-1;
            Key(L.T("Prova","Test"),24,547,120,41,false,ShowSample);
            note=Caption("",158,536,401,62,small);
            CancelButton=Key(L.T("Annulla","Cancel"),580,547,150,41,false,delegate{DialogResult=DialogResult.Cancel;});
            AcceptButton=Key(L.T("Salva","Save"),740,547,156,41,true,delegate {
                if(!String.IsNullOrWhiteSpace(exe.Text) && !AddGame(exe.Text)){SelectPage(2);exe.Focus();return;}
                try {draft.Save();DialogResult=DialogResult.OK;}catch(Exception ex){ErrorNote(ex);}
            });
            ready=true;SelectPage(0);
            ResumeLayout(false);
        }
        void AnchorAt(int index) {
            draft.X=index%3*50;draft.Y=index/3*50;
            Changed();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key) {
            if(key==Keys.Enter && exe!=null && exe.Focused){AddGame(exe.Text);return true;}
            // The nine position buttons form a single tab stop.
            for(int i=0;i<spots.Length;i++){
                if(spots[i]==null || !spots[i].Focused)continue;
                int next=i;
                switch(key) {
                    case Keys.Up: if(i>=3)next-=3;break;
                    case Keys.Down: if(i<6)next+=3;break;
                    case Keys.Left: if(i%3>0)next--;break;
                    case Keys.Right: if(i%3<2)next++;break;
                    default:return base.ProcessCmdKey(ref msg,key);
                }
                AnchorAt(next);spots[next].Focus();return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        void Changed() {
            if(!ready)return;
            if(preview!=null && preview.Visible)preview.Dismiss();
            bool anchored=draft.X%50==0&&draft.Y%50==0;
            position.Text=L.T("Libera","Free")+"    X "+draft.X+"%   Y "+draft.Y+"%";
            for(int i=0;i<spots.Length;i++){
                bool on=draft.X==i%3*50 && draft.Y==i/3*50;
                var b=spots[i];
                b.TabStop=on||(!anchored&&i==4);
                b.Text=on?"●":"·";
                b.AccessibleDescription=on?L.T("Posizione selezionata","Selected position"):null;
                if(!contrast)((StudioButton)b).Dark=on;
                if(on)position.Text=b.AccessibleName;
            }
            note.ForeColor=Dim;
            var size=draft.Bounds(new Rectangle(0,0,8192,8192),dpi).Size;
            note.Text=size.Width+" × "+size.Height+L.T(" px   ·   Prova senza cambiare il volume.",
                          " px   ·   Test without changing volume.");
            desktop.Invalidate();
        }
        void ErrorNote(Exception ex) {
            note.ForeColor=contrast?Ink:StudioChrome.Error;
            note.Text=ex.Message;
        }
        void ShowSample() {
            try {
                if(preview==null)preview=new Overlay();
                preview.ShowValue(draft,dpi,desktop.Example,true);
            } catch(Exception ex) {
                if(preview!=null){preview.Dispose();preview=null;}
                ErrorNote(ex);
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            var g=e.Graphics;
            var bounds=ClientRectangle;
            if(contrast || bounds.Width<1 || bounds.Height<1)base.OnPaintBackground(e);
            else using(var metal=new LinearGradientBrush(bounds,Color.FromArgb(230,233,235),Color.FromArgb(194,200,206),36f))
                g.FillRectangle(metal,bounds);
            using(var pen=new Pen(contrast?SystemColors.ControlText:Color.FromArgb(55,36,45,54))) {
                foreach(int row in new[]{66,530}) {
                    g.DrawLine(pen,P(24),P(row),P(896),P(row));
                    if(!contrast)g.DrawLine(Pens.WhiteSmoke,P(24),P(row)+1,P(896),P(row)+1);
                }
            }
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var brush=new SolidBrush(Ink))for(int i=0;i<5;i++){
                int x=28+7*i,y=25+(i==1?-7:i==3?8:i==4?-4:0);
                g.FillPolygon(brush,new[]{new Point(P(x),P(y)),new Point(P(x+5),P(y)),
                    new Point(P(x),P(y+20)),new Point(P(x-5),P(y+20))});
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed) {
                if(preview!=null)preview.Dispose();
                if(body!=null)body.Dispose();
                if(strong!=null)strong.Dispose();
                if(small!=null)small.Dispose();
                if(heading!=null)heading.Dispose();
            }
            base.Dispose(disposing);
        }

        // Radio buttons keep keyboard navigation and a native checked state.
        sealed class SkinKey:RadioButton {
            readonly bool contrast=SystemInformation.HighContrast;
            bool hover;
            internal SkinKey() {
                AutoSize=false;
                if(contrast){FlatStyle=FlatStyle.System;return;}
                Appearance=Appearance.Button;
                FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);
                BackColor=Color.Transparent;
            }
            protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
            protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
            protected override void OnPaint(PaintEventArgs e) {
                if(contrast){base.OnPaint(e);return;}
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var r=new Rectangle(1,1,Width-3,Height-4);
                int radius=Math.Max(4,Font.Height*2/5);
                var edge=r;edge.Offset(0,1);
                using(var p=new Pen(Color.FromArgb(150,255,255,255),2))
                using(var path=StudioChrome.Round(edge,radius))g.DrawPath(p,path);
                StudioChrome.Box(g,r,radius,Checked?Color.FromArgb(58,63,69):hover?Color.White:Color.FromArgb(241,243,245),
                    Checked?Color.FromArgb(28,32,37):Color.FromArgb(205,211,217),Checked?Color.FromArgb(21,24,29):Color.FromArgb(158,166,175));
                var ink=Checked?Color.White:StudioChrome.Ink;
                StudioChrome.Text(g,Text,Font,r,ink,true);
                if(Checked)using(var lamp=new Pen(Color.FromArgb(201,176,255),Math.Max(2,Height/16)))
                    g.DrawLine(lamp,Width*43/100,Height*84/100,Width*57/100,Height*84/100);
                if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-5),ink,Checked?StudioChrome.Ink:StudioChrome.Paper);
            }
        }
        internal sealed partial class MiniScreen:Control {
            readonly OverlayOptions prefs;
            readonly StudioIndicator indicator=new StudioIndicator();
            internal MiniScreen(OverlayOptions prefs) {
                this.prefs=prefs;
                DoubleBuffered=true;TabStop=false;
                SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;
                AccessibleRole=AccessibleRole.Graphic;
                AccessibleName=L.T("Anteprima del display, Spotify al 72%","Display preview, Spotify at 72%");
            }
            // An illustrated desktop. No screen captures, audio reads or process icons.
            static void Ridge(Graphics g,int rgb,int seed,params int[] heights) {
                var noise=new Random(seed);
                const int count=260;
                var shape=new PointF[count+3];
                for(int i=0;i<=count;i++) {
                    float f=i*(heights.Length-1f)/count;
                    int a=Math.Min(heights.Length-2,(int)f);
                    float y=heights[a]+(heights[a+1]-heights[a])*(f-a);
                    shape[i]=new PointF(i*532f/count,y-noise.Next(4));
                }
                shape[count+1]=new PointF(532,305);shape[count+2]=new PointF(0,305);
                using(var brush=new SolidBrush(Color.FromArgb(255,Color.FromArgb(rgb))))g.FillPolygon(brush,shape);
            }
            static void DesktopScene(Graphics g,Rectangle bounds) {
                var state=g.Save();
                try {
                    g.TranslateTransform(bounds.Left,bounds.Top);
                    g.ScaleTransform(bounds.Width/532f,bounds.Height/305f);
                    using(var sky=new LinearGradientBrush(new Rectangle(0,0,532,195),Color.FromArgb(86,109,153),Color.FromArgb(255,217,185),90f)){
                        sky.InterpolationColors=new ColorBlend{
                            Colors=new[]{Color.FromArgb(94,117,161),Color.FromArgb(195,184,199),Color.FromArgb(255,225,189)},
                            Positions=new[]{0f,.42f,1f}};
                        g.FillRectangle(sky,0,0,532,195);
                    }
                    using(var sun=new SolidBrush(Color.FromArgb(255,250,222)))g.FillEllipse(sun,307,98,15,15);
                    Ridge(g,0xb4a0aa,7,93,78,95,115,98,104,121,96,124,113,139,116,123,101,110,89,101,91);
                    Ridge(g,0x897d96,4,91,104,69,100,86,125,109,128,134,144,142,155,150,129,119,107,86,105,66,103,87);
                    Ridge(g,0x666682,6,98,118,123,140,130,148,165,176,186,178,164,151,141,121,110);
                    Ridge(g,0x404c70,3,121,129,148,165,164,190,204,217,206,211,183,161,152,131);
                    Ridge(g,0x283758,0,152,167,163,187,209,221,217,243,235,218,206,191,165,154);
                    Ridge(g,0x152642,1,190,182,214,220,239,257,253,272,264,248,213,216,191,167);
                    using(var bar=new SolidBrush(Color.FromArgb(216,15,23,37)))g.FillRectangle(bar,0,284,532,21);
                    using(var blue=new SolidBrush(Color.FromArgb(96,182,255)))
                        for(int i=0;i<4;i++)g.FillRectangle(blue,232+(i%2)*5,290+(i/2)*5,4,4);
                    using(var folder=new SolidBrush(Color.FromArgb(255,209,112)))g.FillRectangle(folder,252,291,10,8);
                    using(var app=new SolidBrush(Color.FromArgb(93,204,221)))g.FillEllipse(app,272,290,9,9);
                    using(var app=new SolidBrush(Color.FromArgb(190,166,255)))g.FillEllipse(app,292,290,9,9);
                } finally {g.Restore(state);}
            }
            protected override void OnPaint(PaintEventArgs e) {
                var g=e.Graphics;var rect=Scene;
                if(rect.Width<5||rect.Height<5)return;
                bool hc=SystemInformation.HighContrast;
                float zoom=Zoom;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var path=StudioChrome.Round(rect,Math.Max(4,rect.Width/40))){
                    var state=g.Save();
                    try {
                        g.SetClip(path,CombineMode.Intersect);
                        if(hc)g.FillRectangle(SystemBrushes.Control,rect);else DesktopScene(g,rect);
                        var r=prefs.Bounds(WorkArea,zoom);
                        DrawSample(g,r,hc);
                        DrawHandles(g,r,hc);
                    } finally {g.Restore(state);}
                    using(var p=new Pen(hc?SystemColors.ControlText:StudioChrome.Ink,Math.Max(1,rect.Width/260)))g.DrawPath(p,path);
                }
            }
            protected override void Dispose(bool disposing) {
                if(disposing&&!IsDisposed)indicator.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
