using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace MiVol {
    sealed class SequenceEditor : Form {
        static readonly Color Ink=Color.FromArgb(240,244,249), Dim=Color.FromArgb(169,182,199),
            Gold=Color.FromArgb(255,187,103), Field=Color.FromArgb(42,49,60), Mint=Color.FromArgb(98,236,194),
            Base=Color.FromArgb(17,20,25), Dark=Color.FromArgb(26,31,39);
        sealed class Canvas : Panel {
            public Canvas(){DoubleBuffered=true; ResizeRedraw=true;}
        }
        readonly Profile profile;
        readonly Lighting cfg;
        readonly Action<LedSequence> send;
        readonly Func<LedFrame> hardware;
        readonly Func<string> status;
        readonly Timer timer=new Timer { Interval=150 };
        readonly Stopwatch clock=new Stopwatch();
        readonly List<LedSequence> history=new List<LedSequence>();
        readonly float zoom;
        readonly Font medium,small;
        ComboBox library;
        TextBox name;
        Button bar,dot,undo,play;
        CheckBox live,protect,loop,idle;
        Label info,counter,total,connection;
        Canvas surface,strip;
        NumericUpDown duration;
        int index,step,first,pen=1,showing=-1,dragKind,dragValue;
        bool playing,guard,dirty;
        LedSequence Current {get{return cfg.Sequences[index];}}
        LedStep Frame {get{return Current.Frames[step];}}
        int ScalePx(int value){return (int)Math.Round(value*zoom);}
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(ScalePx(x),ScalePx(y),ScalePx(w),ScalePx(h));
            c.ForeColor=Ink; Controls.Add(c); return c;
        }
        Label LabelAt(string text,int x,int y,int w,Color color) {
            var c=Put(new Label {Text=text,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,28);
            c.ForeColor=color; return c;
        }
        Button Btn(string title,int x,int y,int w,Action action) {
            var b=Put(new Button {Text=title,FlatStyle=FlatStyle.Flat,BackColor=Field,Cursor=Cursors.Hand},x,y,w,32);
            b.FlatAppearance.BorderSize=0; b.Click+=delegate { action(); }; return b;
        }
        CheckBox Check(string text,int x,int y,int w,bool on) {
            return Put(new CheckBox {Text=text,Checked=on},x,y,w,28);
        }
        public SequenceEditor(Profile p,Action<LedSequence> publish,Func<LedFrame> view,Func<string> port) {
            profile=p; send=publish; hardware=view; status=port;
            var js=new JavaScriptSerializer();
            cfg=js.Deserialize<Lighting>(js.Serialize(p.Lights));
            if(cfg.Sequences.Count==0) cfg.Sequences.Add(LedSequence.Example());
            Text=L.T("MiVol   /   Editor LED","MiVol   /   LED editor"); BackColor=Base; AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedDialog; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent; KeyPreview=true;
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            using(var g=CreateGraphics()) zoom=Math.Min(g.DpiX/96f,Math.Min((area.Width-32)/988f,(area.Height-68)/652f));
            Font=new Font("Segoe UI",14*zoom,GraphicsUnit.Pixel);
            medium=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel);
            small=new Font("Consolas",12,GraphicsUnit.Pixel);
            ClientSize=new Size(ScalePx(988),ScalePx(652));
            LabelAt(L.T("SEQUENZE","SEQUENCES"),24,18,96,Mint);
            library=Put(new ComboBox {BackColor=Field,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,
                DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=ScalePx(24),DropDownWidth=ScalePx(320)},124,18,205,32);
            library.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0)return;
                using(var brush=new SolidBrush(Field))e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics,library.Items[e.Index].ToString(),e.Font,Rectangle.Inflate(e.Bounds,-4,0),
                    (e.State&DrawItemState.Selected)!=0?Mint:Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
            };
            library.SelectionChangeCommitted+=delegate { SelectSequence(library.SelectedIndex); };
            Btn(L.T("+ Nuova","+ New"),339,16,84,()=>Create(false));
            Btn(L.T("Copia","Copy"),430,16,71,()=>Create(true));
            Btn(L.T("Elimina","Delete"),508,16,78,Remove);
            LabelAt(L.T("Nome","Name"),616,18,54,Dim);
            name=Put(new TextBox {BackColor=Field,BorderStyle=BorderStyle.FixedSingle,MaxLength=32},671,20,293,28);
            name.TextChanged+=delegate {
                if(guard)return;
                Current.Name=name.Text.Trim(); dirty=true;
                library.Items[index]=Current.Name.Length==0?L.T("Senza nome","Untitled"):Current.Name;
            };
            counter=LabelAt("",24,68,206,Mint);
            bar=Btn(L.T("Barra","Bar"),239,65,84,()=>Tool(1));
            dot=Btn(L.T("Punto","Dot"),329,65,84,()=>Tool(-1));
            Btn(L.T("Svuota","Clear"),425,65,80,Clear);
            undo=Btn(L.T("Annulla","Undo"),512,65,86,Undo);
            live=Check(L.T("Live su X-TOUCH","Live on X-TOUCH"),621,68,169,true);
            connection=LabelAt("",795,68,169,Gold);
            surface=Put(new Canvas {BackColor=Dark,Cursor=Cursors.Hand},24,108,940,214);
            surface.Paint+=DrawBoard;
            surface.MouseDown+=StartDrawing;
            surface.MouseMove+=delegate(object o,MouseEventArgs e){if(dragKind!=0)PaintAt(e);};
            surface.MouseUp+=delegate { dragKind=0; surface.Capture=false; };
            surface.MouseCaptureChanged+=delegate { if(!surface.Capture)dragKind=0; };
            LabelAt(L.T("Clic sui segmenti o sui tasti, trascina per disegnare. Tasto destro per spegnere.","Click segments or buttons. Drag to draw. Right-click to erase."),24,325,660,Dim);
            protect=Check(L.T("Proteggi spie mute","Keep mute LEDs"),760,325,204,true);
            play=Btn(L.T("Riproduci","Play"),24,364,118,TogglePlay);
            play.BackColor=Mint;play.ForeColor=Base;
            Btn("Stop",149,364,66,()=>Stop(true));
            loop=Check(L.T("Ripeti","Loop"),230,366,85,true);
            LabelAt(L.T("Durata (ms)","Duration (ms)"),331,366,101,Dim);
            duration=Put(new NumericUpDown { Minimum=50,Maximum=30000,Increment=50,Value=250,BackColor=Field },432,368,101,26);
            total=LabelAt("",553,366,226,Gold);
            Btn("‹",878,364,40,()=>SelectStep(step-1));
            Btn("›",924,364,40,()=>SelectStep(step+1));
            strip=Put(new Canvas {BackColor=Base,Cursor=Cursors.Hand},24,409,940,91);
            strip.Paint+=DrawStrip;
            strip.MouseDown+=delegate(object o,MouseEventArgs e) {
                int n=first+(int)(e.X*8f/strip.Width);
                if(n<Current.Frames.Count)SelectStep(n);
            };
            strip.MouseWheel+=delegate(object o,MouseEventArgs e){SelectStep(step-Math.Sign(e.Delta));};
            Btn(L.T("+ Vuoto","+ Blank"),24,514,101,()=>Insert(false));
            Btn(L.T("Duplica","Duplicate"),133,514,103,()=>Insert(true));
            Btn(L.T("Sposta ‹","Move ‹"),244,514,96,()=>Shift(-1));
            Btn(L.T("Sposta ›","Move ›"),348,514,96,()=>Shift(1));
            Btn(L.T("Rimuovi","Remove"),452,514,100,DeleteFrame);
            idle=Check(L.T("Usa durante l’inattività","Use when idle"),723,516,242,false);
            info=LabelAt("",24,590,628,Dim);
            var cancel=Btn(L.T("Chiudi","Close"),672,589,116,()=>Close()); CancelButton=cancel;
            var save=Btn(L.T("Salva sequenze","Save sequences"),797,589,167,Save);
            save.BackColor=Mint; save.ForeColor=Base;
            duration.ValueChanged+=delegate {
                if(guard)return; Stop(false); Remember();
                Frame.Ms=(int)duration.Value; RefreshView();
            };
            protect.CheckedChanged+=delegate {
                if(guard)return; Stop(false); Remember(); Current.Protect=protect.Checked;RefreshView();
            };
            loop.CheckedChanged+=delegate {
                if(guard)return; Stop(false); Remember();Current.Loop=loop.Checked;RefreshView();
            };
            idle.CheckedChanged+=delegate {
                if(guard)return;dirty=true; cfg.Idle=idle.Checked?Lighting.Patterns.Length+index:0;
            };
            live.CheckedChanged+=delegate { Publish(); };
            timer.Tick+=delegate { Advance(); };
            Shown+=delegate { Tool(1); SelectSequence(0);timer.Start(); };
            FormClosing+=delegate(object sender,FormClosingEventArgs e) {
                if(dirty && DialogResult!=DialogResult.OK && e.CloseReason==CloseReason.UserClosing &&
                    MessageBox.Show(this,L.T("Chiudere senza salvare le modifiche alle sequenze?","Close without saving sequence changes?"),"MiVol",MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)e.Cancel=true;
            };
        }
        void Tool(int value) {
            pen=value;bar.BackColor=value==1?Gold:Field;bar.ForeColor=value==1?Base:Ink;
            dot.BackColor=value==-1?Gold:Field;dot.ForeColor=value==-1?Base:Ink;
        }
        void SelectSequence(int id) {
            if(id<0)return;
            playing=false; clock.Reset(); index=id; step=first=0; history.Clear();
            guard=true;
            library.Items.Clear();library.Items.AddRange(cfg.Sequences.Select(s=>s.Name==""?L.T("Senza nome","Untitled"):s.Name).ToArray());
            library.SelectedIndex=index;name.Text=Current.Name;
            idle.Checked=cfg.Idle==Lighting.Patterns.Length+index;
            guard=false; RefreshView();
        }
        void Create(bool copy) {
            if(cfg.Sequences.Count>=48){ info.Text=L.T("Puoi salvare fino a 48 sequenze.","You can save up to 48 sequences.");return; }
            var next=copy?Current.Copy():new LedSequence {Frames=new List<LedStep>{new LedStep()}};
            string root=copy?L.T("Copia","Copy"):L.T("Effetto","Effect");
            int n=1;
            do {next.Name=root+" "+n++;}while(cfg.Sequences.Any(s=>s.Name==next.Name));
            cfg.Sequences.Add(next);dirty=true;SelectSequence(cfg.Sequences.Count-1);name.Focus();name.SelectAll();
        }
        void Remove() {
            if(MessageBox.Show(this,L.T("Eliminare la sequenza? Le regole associate torneranno al mixer.","Delete sequence? Linked rules will return to the mixer."),
                "MiVol",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            cfg.RemoveSequence(index);dirty=true;
            if(cfg.Sequences.Count==0)cfg.Sequences.Add(new LedSequence {Frames=new List<LedStep>{new LedStep()}});
            SelectSequence(Math.Min(index,cfg.Sequences.Count-1));
        }
        void Save() {
            Stop(false);
            if(cfg.Sequences.Any(s=>String.IsNullOrWhiteSpace(s.Name)) ||
                cfg.Titles().Distinct(StringComparer.OrdinalIgnoreCase).Count()!=cfg.Titles().Length) {
                info.Text=L.T("Usa un nome diverso e non vuoto per ogni sequenza.","Choose a unique, non-empty name for each sequence.");return;
            }
            var old=profile.Lights;
            try {
                cfg.Validate(); profile.Lights=cfg; profile.Save(Profile.PathName);
                dirty=false;DialogResult=DialogResult.OK;
            }catch(Exception e){ profile.Lights=old;info.Text=e.Message; }
        }
        void Remember() {
            history.Add(Current.Copy());if(history.Count>48)history.RemoveAt(0);dirty=true;undo.Enabled=true;
        }
        void Undo() {
            if(history.Count==0)return;
            Stop(false);
            var previous=history[history.Count-1]; history.RemoveAt(history.Count-1);
            previous.Name=Current.Name;cfg.Sequences[index]=previous;
            SelectStep(step);
        }
        void SelectStep(int i) {
            playing=false;clock.Reset();step=Math.Max(0,Math.Min(Current.Frames.Count-1,i)); RefreshView();
        }
        void Clear() {
            Stop(false);Remember(); Frame.Keys=0;Array.Clear(Frame.Rings,0,8);RefreshView();
        }
        void Insert(bool copy) {
            if(Current.Frames.Count>=LedSequence.Limit){info.Text=L.T("Limite di 128 fotogrammi raggiunto.","128 frame limit reached.");return;}
            Stop(false);Remember();
            Current.Frames.Insert(step+1,copy?Frame.Copy():new LedStep {Ms=Frame.Ms});SelectStep(step+1);
        }
        void DeleteFrame() {
            if(Current.Frames.Count==1){Clear();return;}
            Stop(false);Remember();Current.Frames.RemoveAt(step);SelectStep(step);
        }
        void Shift(int dir) {
            Stop(false);int n=step+dir;
            if(n<0 || n>=Current.Frames.Count)return;
            Remember();var f=Frame;Current.Frames.RemoveAt(step);Current.Frames.Insert(n,f);SelectStep(n);
        }
        void TogglePlay() {
            if(playing) { Stop(false);return; }
            playing=true;showing=-1;clock.Restart();RefreshView();
        }
        void Stop(bool home) {
            if(!playing && !home)return;
            int n=showing;playing=false;clock.Reset();step=home?0:n>=0?n:step;RefreshView();
        }
        void Publish() {
            if(!live.Checked) { send(null);return; }
            send(playing?Current.Copy():new LedSequence {Protect=Current.Protect,Frames=new List<LedStep>{Frame.Copy()}});
        }
        void Advance() {
            connection.Text=live.Checked?status():L.T("Solo schermo","Screen only");
            if(!playing)return;
            int delay;
            int n=Current.At(clock.ElapsedMilliseconds,out delay);
            if(n<0){Stop(false);return;}
            if(showing!=n){showing=n;step=n;UpdateStep();}
        }
        void UpdateStep() {
            if(step<first) first=step;
            if(step>=first+8) first=step-7;
            first=Math.Min(first,Math.Max(0,Current.Frames.Count-8));
            counter.Text=L.T("FOTOGRAMMA    ","FRAME    ")+(step+1).ToString("00")+" / "+Current.Frames.Count.ToString("00");
            guard=true;duration.Value=Frame.Ms;guard=false;
            strip.Invalidate();surface.Invalidate();
        }
        void RefreshView() {
            guard=true;
            loop.Checked=Current.Loop;protect.Checked=Current.Protect;
            play.Text=playing?L.T("Pausa","Pause"):L.T("Riproduci","Play");timer.Interval=playing?16:150;
            undo.Enabled=history.Count>0;
            total.Text=L.T("Totale   ","Total   ")+(Current.Duration()/1000.0).ToString("0.00#")+" s";
            guard=false;
            if(playing){step=0;showing=0;}
            info.Text=Current.Protect?L.T("Le spie mute seguono Windows. I tempi sono indipendenti dalla velocità globale.","Mute LEDs follow Windows. Timing is independent of global speed."):
                L.T("La sequenza controlla tutti i tasti, incluse le spie mute.","This sequence controls all buttons, including mute LEDs.");
            UpdateStep();Publish();connection.Text=live.Checked?status():L.T("Solo schermo","Screen only");
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key) {
            if(!name.Focused && !duration.ContainsFocus && !library.DroppedDown) {
                if(key==(Keys.Control|Keys.Z)){Undo();return true;}
                if(key==(Keys.Control|Keys.D)){Insert(true);return true;}
                if(key==Keys.Space){TogglePlay();return true;}
                if(key==Keys.Left || key==Keys.Right){SelectStep(step+(key==Keys.Left?-1:1));return true;}
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        void StartDrawing(object sender,MouseEventArgs e) {
            if(e.Button!=MouseButtons.Left && e.Button!=MouseButtons.Right)return;
            Stop(false);Remember();surface.Capture=true;dragKind=-1;PaintAt(e);
        }
        void PaintAt(MouseEventArgs e) {
            float x=e.X*940f/surface.Width,y=e.Y*214f/surface.Height;
            if(x<0 || x>=940 || y<0 || y>=214)return;
            int i=(int)(x/117.5f);float dx=x-(i+.5f)*117.5f,dy=y-57;
            if(y<111) {
                if(dragKind==2 || dx*dx+dy*dy>2500)return;
                dragKind=1;
                double angle=Math.Atan2(dy,dx)*180/Math.PI;
                if(angle<90)angle+=360;
                int value=Math.Max(1,Math.Min(11,1+(int)Math.Round((angle-135)/27)));
                if(dx*dx+dy*dy<324)value=11;
                value=e.Button==MouseButtons.Right?0:value*pen;
                if(Frame.Rings[i]==value)return;
                Frame.Rings[i]=value;
            } else {
                if(dragKind==1 || Math.Abs(dx)>47 || y<114 || y>201 || (y>151 && y<163))return;
                int pad=i+(y>=163?8:0);
                if(dragKind!=2){dragKind=2;dragValue=e.Button==MouseButtons.Right||Frame.Lit(pad)?0:1;}
                if(Frame.Lit(pad)==(dragValue!=0))return;
                Frame.Set(pad,dragValue!=0);
            }
            surface.Invalidate();strip.Invalidate(); Publish();
        }
        static void Center(Graphics g,string s,Font font,Brush brush,float x,float y) {
            using(var fmt=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(s,font,brush,new PointF(x,y),fmt);
        }
        void DrawBoard(object sender,PaintEventArgs e) {
            var g=e.Graphics;g.ScaleTransform(surface.Width/940f,surface.Height/214f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var hw=hardware();
            using(var on=new SolidBrush(Gold))
            using(var ring=new SolidBrush(Color.FromArgb(56,65,79)))
            using(var bg=new SolidBrush(Base))
            using(var dim=new SolidBrush(Dim))
            using(var muted=new SolidBrush(Mint))
            using(var line=new Pen(Field)) {
                for(int i=0;i<8;i++) {
                    float x=(i+.5f)*117.5f;
                    if(i>0)g.DrawLine(line,x-58.75f,14,x-58.75f,201);
                    int n=Frame.Rings[i];
                    for(int j=1;j<=11;j++) {
                        double a=(135+(j-1)*27)*Math.PI/180;
                        bool lit=n<0?-n==j:n>=j;
                        g.FillEllipse(lit?on:ring,x-4.5f+(float)Math.Cos(a)*39,52.5f+(float)Math.Sin(a)*39,9,9);
                    }
                    g.FillEllipse(bg,x-28,29,56,56);
                    Center(g,n==0?"—":Math.Abs(n).ToString("00"),medium,n==0?dim:on,x,56);
                    Center(g,"E"+(i+1),small,dim,x,96);
                    for(int row=0;row<2;row++) {
                        int k=i+row*8;float y=114+row*49;
                        bool hold=Current.Protect && hw!=null && hw.Protected[k];
                        bool lit=hold?hw.Values[8+k]!=0:Frame.Lit(k);
                        g.FillRectangle(lit?on:ring,x-46,y,92,37);
                        Center(g,hold?"MUTE":(k+1).ToString("00"),medium,lit?bg:hold?muted:dim,x,y+18);
                        if(hold && Frame.Lit(k))g.FillEllipse(muted,x+32,y+6,7,7);
                    }
                }
            }
        }
        void DrawStrip(object sender,PaintEventArgs e) {
            Graphics g=e.Graphics;g.ScaleTransform(strip.Width/940f,strip.Height/91f);
            using(var dark=new SolidBrush(Dark))
            using(var active=new SolidBrush(Color.FromArgb(28,53,52)))
            using(var on=new SolidBrush(Gold))
            using(var dim=new SolidBrush(Dim))
            using(var off=new SolidBrush(Field))
            using(var bright=new SolidBrush(Mint))
            using(var outline=new Pen(Mint,1.5f)) {
                for(int i=first;i<Math.Min(Current.Frames.Count,first+8);i++) {
                    float x=(i-first)*117.5f+2;
                    LedStep f=Current.Frames[i];
                    g.FillRectangle(i==step?active:dark,x,2,111,86);
                    if(i==step)g.DrawRectangle(outline,x,2,111,86);
                    Center(g,(i+1).ToString("00"),small,i==step?bright:dim,x+18,16);
                    Center(g,f.Ms+" ms",small,dim,x+70,16);
                    for(int k=0;k<8;k++) {
                        float left=x+10+k*11.7f;
                        int h=2*Math.Abs(f.Rings[k]);
                        g.FillRectangle(off,left,32,8,22);
                        if(h>0) g.FillRectangle(on,left,54-h,8,f.Rings[k]<0?3:h);
                        for(int r=0;r<2;r++)g.FillRectangle(f.Lit(r*8+k)?on:off,left,61+r*9,8,6);
                    }
                }
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing) {timer.Dispose();medium.Dispose();small.Dispose();}
            base.Dispose(disposing);
        }
    }
}
