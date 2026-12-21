using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace MiVol {
    sealed class LightStudio : Form {
        static readonly Color Ink=Color.FromArgb(240,244,249), Muted=Color.FromArgb(171,182,196),
            Gold=Color.FromArgb(255,191,115), Field=Color.FromArgb(40,47,56), Mint=Color.FromArgb(98,236,194);
        readonly Lighting cfg;
        readonly Action<Lighting,int> preview;
        ComboBox idle,style,mute,trigger,effect;
        NumericUpDown seconds,speed;
        CheckBox enabled,instant,buttons,dark;
        ListBox rules;
        TextBox app;
        Label info;
        int playing=-1;
        readonly Timer timer=new Timer { Interval=65 };
        readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
        Panel display;
        readonly LedFrame sample=new LedFrame();
        readonly int[] values=new int[26];
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h); c.ForeColor=Ink; Controls.Add(c); return c;
        }
        Label TextLine(string s,int x,int y,int w,bool header=false) {
            var c=Put(new Label { Text=s, TextAlign=ContentAlignment.MiddleLeft },x,y,w,26);
            c.ForeColor=header?Mint:Muted;
            if(header)c.Font=new Font("Segoe UI Semibold",11);
            return c;
        }
        CheckBox Check(string s,int x,int y,int w,bool check) {
            return Put(new CheckBox { Text=s, Checked=check },x,y,w,26);
        }
        Button ButtonAt(string title,int x,int y,int w,Action action) {
            var b=Put(new Button { Text=title,FlatStyle=FlatStyle.Flat,BackColor=Field,Cursor=Cursors.Hand },x,y,w,33);
            b.FlatAppearance.BorderSize=0; b.Click+=delegate { action(); }; return b;
        }
        NumericUpDown Number(int x,int y,int min,int max,int value) {
            return Put(new NumericUpDown { BackColor=Field,Minimum=min,Maximum=max,Value=value },x,y,86,27);
        }
        ComboBox Choose(string[] options,int ix,int x,int y,int w) {
            var c=Put(new ComboBox { BackColor=Field,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,
                DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=23 },x,y,w,30);
            c.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0) return;
                bool selected=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
                using(var brush=new SolidBrush(selected?Mint:Field))e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),e.Font,Rectangle.Inflate(e.Bounds,-3,0),
                    selected?BackColor:Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
            };
            c.Items.AddRange(options); c.SelectedIndex=ix; return c;
        }
        public LightStudio(Profile p,Action<Lighting,int> show) {
            var serializer=new JavaScriptSerializer();
            cfg=serializer.Deserialize<Lighting>(serializer.Serialize(p.Lights)); preview=show;
            Text="MiVol   /   Luci ed effetti"; Font=new Font("Segoe UI",10);
            StartPosition=FormStartPosition.CenterParent; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            BackColor=Color.FromArgb(20,23,29); FormBorderStyle=FormBorderStyle.FixedDialog;
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            ClientSize=new Size(850,598);
            TextLine("X-TOUCH MINI    /    MC",24,15,279,true);
            enabled=Check("LED attivi",305,15,125,cfg.Enabled);
            instant=Check("Invia subito all’avvio (solo se MC è già attivo)",441,15,400,cfg.Instant);
            display=Put(new Panel {BackColor=Color.FromArgb(13,16,20)},24,55,802,98);
            display.Paint+=Draw;
            TextLine("Mixer e inattività",24,166,320,true);
            TextLine("Anelli",24,206,102); style=Choose(new[]{"Barra di volume","Punto singolo"},cfg.Style,139,204,205);
            TextLine("Spie mute",24,245,106); mute=Choose(new[]{"Accese se muto","Accese se attivo","Lampeggio se muto"},cfg.Mute,139,243,205);
            dark=Check("Spegni l’anello del canale in mute",24,282,336,cfg.DarkMuted);
            buttons=Check("Anima anche i tasti liberi",24,312,326,cfg.AnimateKeys);
            TextLine("Inattività",24,357,109); idle=Choose(cfg.Titles(),cfg.Idle,139,355,205);
            idle.DropDownWidth=300;
            TextLine("Dopo (s)",24,398,107); seconds=Number(139,398,5,3600,cfg.Seconds);
            TextLine("Velocità (%)",24,433,110); speed=Number(139,433,25,200,cfg.Speed);
            ButtonAt("Prova inattività",24,472,157,()=>Play(idle.SelectedIndex));
            ButtonAt("Ferma prova",189,472,155,()=>Play(-1));
            TextLine("Giochi e programmi",378,166,295,true);
            TextLine("Priorità dall’alto",677,166,150);
            sample.Protected[0]=sample.Protected[1]=true;
            app=Put(new TextBox {BackColor=Field,BorderStyle=BorderStyle.FixedSingle,MaxLength=150},378,205,317,27);
            app.ReadOnly=true;
            ButtonAt("Scegli app",705,201,121,Pick);
            trigger=Choose(Lighting.Triggers,0,378,243,188);
            effect=Choose(cfg.Titles(),3,575,243,135); effect.DropDownWidth=280;
            ButtonAt("Prova",718,241,108,()=>Play(effect.SelectedIndex));
            rules=Put(new ListBox {BackColor=Field,BorderStyle=BorderStyle.None,IntegralHeight=false,
                HorizontalScrollbar=true,Font=new Font("Segoe UI",10)},378,285,448,145);
            rules.SelectedIndexChanged+=delegate {
                if(rules.SelectedIndex<0)return;
                Cue r=cfg.Rules[rules.SelectedIndex];
                app.Text=r.App+".exe"; trigger.SelectedIndex=r.Trigger; effect.SelectedIndex=r.Effect;
            };
            RefreshRules(-1);
            ButtonAt("Aggiungi",378,439,102,()=>SetRule(false));
            ButtonAt("Aggiorna",486,439,100,()=>SetRule(true));
            ButtonAt("Rimuovi",592,439,95,delegate {
                int i=rules.SelectedIndex; if(i<0)return; cfg.Rules.RemoveAt(i); RefreshRules(-1); app.Text="";
            });
            ButtonAt("Su",693,439,63,()=>MoveRule(-1)); ButtonAt("Giù",762,439,64,()=>MoveRule(1));
            TextLine("Dopo un tocco il mixer torna visibile per almeno 5 s.",378,483,456);
            info=TextLine("Le spie mute restano leggibili durante gli effetti.",24,532,542);
            info.Height=47;info.ForeColor=Gold;
            var cancel=ButtonAt("Annulla",582,540,114,()=>DialogResult=DialogResult.Cancel);
            CancelButton=cancel;
            var save=ButtonAt("Salva",705,540,121,delegate {
                Read(); var old=p.Lights;
                try { p.Lights=cfg; p.Save(Profile.PathName); DialogResult=DialogResult.OK; }
                catch(Exception e) { p.Lights=old; info.Text=e.Message; }
            });
            save.BackColor=Mint; save.ForeColor=BackColor;
            speed.ValueChanged+=delegate { if(playing>=0) Play(playing); };
            buttons.CheckedChanged+=delegate { if(playing>=0) Play(playing); };
            enabled.CheckedChanged+=delegate { Play(enabled.Checked?0:-1); };
            timer.Tick+=delegate { display.Invalidate(); }; clock.Start();
        }
        void Read() {
            cfg.Enabled=enabled.Checked; cfg.Instant=instant.Checked; cfg.AnimateKeys=buttons.Checked;
            cfg.DarkMuted=dark.Checked; cfg.Style=style.SelectedIndex; cfg.Mute=mute.SelectedIndex;
            cfg.Idle=idle.SelectedIndex; cfg.Seconds=(int)seconds.Value; cfg.Speed=(int)speed.Value;
        }
        void Play(int pattern) {
            Read(); playing=pattern; preview(cfg,pattern);
            sample.Effect=Math.Max(0,pattern); sample.AnimateKeys=cfg.AnimateKeys; sample.Speed=cfg.Speed;
            sample.Sequence=cfg.Sequence(pattern);
            timer.Interval=sample.Sequence!=null?20:65;
            clock.Restart(); timer.Enabled=pattern>0 && pattern!=6; display.Invalidate();
            info.Text=pattern<0?"Anteprima terminata.":cfg.Title(pattern)+(sample.Sequence!=null?"   /   Tempi definiti nell’editor LED.":"   /   Anteprima sul controller in MC e simulazione a schermo.");
        }
        void Draw(object sender,PaintEventArgs e) {
            var g=e.Graphics;
            g.ScaleTransform(display.ClientSize.Width/802f,display.ClientSize.Height/98f);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=0;i<8;i++)sample.Values[i]=32+(i*3+4)%11;
            sample.Render(clock.ElapsedMilliseconds,values);
            using(var baseBrush=new SolidBrush(Field))
            using(var on=new SolidBrush(Gold)) {
                for(int i=0;i<8;i++) {
                    int x=51+i*100;
                    int level=values[i]&15;
                    for(int j=1;j<=11;j++) {
                        double a=(135+(j-1)*27)*Math.PI/180;
                        bool lit=values[i]>=32?j<=level:j==level;
                        g.FillEllipse(enabled.Checked&&lit?on:baseBrush,x-3+(float)Math.Cos(a)*22,31+(float)Math.Sin(a)*22-3,6,6);
                    }
                    for(int r=0;r<2;r++) g.FillRectangle(enabled.Checked&&values[8+8*r+i]>0?on:baseBrush,x-17,63+r*14,34,8);
                }
            }
        }
        void Pick() {
            using(var dlg=new AppPicker(false,new[]{Path.GetFileNameWithoutExtension(app.Text)},new string[0])) {
                if(dlg.ShowDialog(this)==DialogResult.OK)app.Text=dlg.Selection[0].Key+".exe";
            }
        }
        void SetRule(bool replace) {
            string name=app.Text.Trim();
            if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
            if(name.Length==0 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0) { info.Text="Scegli un’app del PC."; return; }
            int i=rules.SelectedIndex;
            var item=new Cue { App=name,Trigger=trigger.SelectedIndex,Effect=effect.SelectedIndex };
            if(replace) { if(i<0){ info.Text="Seleziona la regola da aggiornare."; return; } cfg.Rules[i]=item; }
            else { i=cfg.Rules.Count; cfg.Rules.Add(item); }
            RefreshRules(i); info.Text="Regola pronta. Premi Salva per applicarla.";
        }
        void RefreshRules(int index) {
            rules.Items.Clear(); rules.Items.AddRange(cfg.Rules.Select(r=>r.Describe(cfg)).ToArray()); rules.SelectedIndex=index;
        }
        void MoveRule(int dir) {
            int i=rules.SelectedIndex; if(i<0 || i+dir<0 || i+dir>=cfg.Rules.Count)return;
            var item=cfg.Rules[i]; cfg.Rules.RemoveAt(i); cfg.Rules.Insert(i+dir,item); RefreshRules(i+dir);
        }
        protected override void Dispose(bool disposing) { if(disposing)timer.Dispose(); base.Dispose(disposing); }
    }
}
