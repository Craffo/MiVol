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
        NumericUpDown seconds,speed,rest;
        readonly Func<LedFrame> current;
        Label timeline;
        bool sending,showingIdle;
        Button audition;
        sealed class PreviewPanel:Panel {
            public PreviewPanel() { DoubleBuffered=true; ResizeRedraw=true; }
        }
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
        public LightStudio(Profile p,Action<Lighting,int> show,Func<LedFrame> frame=null) {
            current=frame;
            var serializer=new JavaScriptSerializer();
            cfg=serializer.Deserialize<Lighting>(serializer.Serialize(p.Lights)); preview=show;
            Text=L.T("MiVol   /   Luci ed effetti","MiVol   /   Lights and effects"); Font=new Font("Segoe UI",10);
            StartPosition=FormStartPosition.CenterParent; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            BackColor=Color.FromArgb(20,23,29); FormBorderStyle=FormBorderStyle.FixedDialog;
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            ClientSize=new Size(936,640);
            TextLine("X-TOUCH MINI    /    MC",24,12,225,true);
            enabled=Check(L.T("LED attivi","Enable LEDs"),425,12,116,cfg.Enabled);
            instant=Check(L.T("Invia subito all’avvio (solo in modalità MC)","Send on startup (MC mode only)"),550,12,368,cfg.Instant);
            display=Put(new PreviewPanel {BackColor=Color.FromArgb(13,16,20)},24,50,888,108);
            display.Paint+=Draw;
            TextLine(L.T("Inattività del controller","Controller idle"),24,173,252,true);
            TextLine(L.T("Effetto","Effect"),24,215,100);idle=Choose(cfg.Titles(),cfg.Idle,170,213,251);
            idle.DropDownWidth=300;
            TextLine(L.T("Dopo (s)","After (s)"),24,255,140);seconds=Number(170,255,5,3600,cfg.Seconds);
            TextLine(L.T("Velocità %","Speed %"),273,255,97);speed=Number(364,255,25,200,cfg.Speed);speed.Width=57;
            TextLine(L.T("Riposo dopo (s)","Rest after (s)"),24,292,146);rest=Number(170,292,0,86400,cfg.RestSeconds);
            TextLine(L.T("0 = senza riposo","0 = no rest"),270,292,158);
            timeline=TextLine("",24,330,397);timeline.ForeColor=Gold;
            audition=ButtonAt(L.T("Prova su X-TOUCH","Test on X-TOUCH"),24,366,202,()=>Play(idle.SelectedIndex,true));
            ButtonAt(L.T("Ferma prova","End test"),236,366,185,()=>Play(-1));
            TextLine(L.T("Aspetto del mixer","Mixer appearance"),24,420,358,true);
            TextLine(L.T("Anelli","Rings"),24,457,104);style=Choose(new[]{L.T("Barra di volume","Volume bar"),L.T("Punto singolo","Single dot")},cfg.Style,170,455,251);
            TextLine(L.T("Spie mute","Mute LEDs"),24,496,126);mute=Choose(new[]{L.T("Accese se muto","On when muted"),L.T("Accese se attivo","On when active"),L.T("Lampeggio se muto","Blink when muted")},cfg.Mute,170,494,251);
            dark=Check(L.T("Spegni l’anello del canale in mute","Turn off ring when muted"),24,530,401,cfg.DarkMuted);
            buttons=Check(L.T("Anima anche i tasti liberi","Animate unused buttons"),24,558,401,cfg.AnimateKeys);

            TextLine(L.T("Giochi e programmi","Games and apps"),461,173,293,true);
            TextLine(L.T("Priorità dall’alto","Top priority first"),760,173,152);
            sample.Protected[0]=sample.Protected[1]=true;
            app=Put(new TextBox {BackColor=Field,BorderStyle=BorderStyle.FixedSingle,MaxLength=150,ReadOnly=true},461,214,317,27);
            ButtonAt(L.T("Scegli app","Choose app"),790,210,122,Pick);
            trigger=Choose(Lighting.Triggers,0,461,253,188);
            effect=Choose(cfg.Titles(),3,658,253,145);effect.DropDownWidth=280;
            ButtonAt(L.T("Prova","Test"),812,251,100,()=>Play(effect.SelectedIndex));
            rules=Put(new ListBox {BackColor=Field,BorderStyle=BorderStyle.None,IntegralHeight=false,
                HorizontalScrollbar=true,Font=new Font("Segoe UI",10)},461,301,451,149);
            rules.SelectedIndexChanged+=delegate {
                if(rules.SelectedIndex<0)return;
                Cue r=cfg.Rules[rules.SelectedIndex];
                app.Text=r.App+".exe"; trigger.SelectedIndex=r.Trigger; effect.SelectedIndex=r.Effect;
            };
            RefreshRules(-1);
            ButtonAt(L.T("Aggiungi","Add"),461,461,102,()=>SetRule(false));
            ButtonAt(L.T("Aggiorna","Refresh"),569,461,100,()=>SetRule(true));
            ButtonAt(L.T("Rimuovi","Remove"),675,461,95,delegate {
                int i=rules.SelectedIndex; if(i<0)return; cfg.Rules.RemoveAt(i); RefreshRules(-1); app.Text="";
            });
            ButtonAt(L.T("Su","Up"),776,461,63,()=>MoveRule(-1)); ButtonAt(L.T("Giù","Down"),845,461,67,()=>MoveRule(1));
            TextLine(L.T("Una regola attiva ha precedenza sull’inattività.","An active rule overrides idle effects."),461,517,451);
            TextLine(L.T("Tocca il controller per tornare subito al mixer.","Touch the controller to return to the mixer."),461,545,451);
            info=TextLine(L.T("Anteprima a schermo","On-screen preview"),24,590,616);
            info.Height=40; info.ForeColor=Gold;
            CancelButton=ButtonAt(L.T("Annulla","Cancel"),659,592,118,()=>DialogResult=DialogResult.Cancel);
            var save=ButtonAt(L.T("Salva","Save"),789,592,123,delegate {
                Read(); var old=p.Lights;
                try { p.Lights=cfg; p.Save(Profile.PathName); DialogResult=DialogResult.OK; }
                catch(Exception e) { p.Lights=old; info.Text=e.Message; }
            });
            save.BackColor=Mint; save.ForeColor=BackColor;
            idle.SelectedIndexChanged+=delegate { if(sending)Play(-1); UpdateTimeline(); ScreenPreview(); };
            seconds.ValueChanged+=delegate { UpdateTimeline(); };
            rest.ValueChanged+=delegate { UpdateTimeline(); };
            speed.ValueChanged+=delegate { UpdatePreview(); };
            buttons.CheckedChanged+=delegate { UpdatePreview(); };
            enabled.CheckedChanged+=delegate { if(sending)Play(-1); UpdateTimeline(); ScreenPreview(); };
            timer.Tick+=delegate { display.Invalidate(); };
            UpdateTimeline(); ScreenPreview();
        }
        void Read() {
            cfg.Enabled=enabled.Checked; cfg.Instant=instant.Checked; cfg.AnimateKeys=buttons.Checked;
            cfg.DarkMuted=dark.Checked; cfg.Style=style.SelectedIndex; cfg.Mute=mute.SelectedIndex;
            cfg.Idle=idle.SelectedIndex; cfg.Seconds=(int)seconds.Value; cfg.Speed=(int)speed.Value;
            cfg.RestSeconds=(int)rest.Value;
        }
        void UpdateTimeline() {
            Read();
            bool active=cfg.Enabled && cfg.Idle!=0;
            seconds.Enabled=active; rest.Enabled=active && cfg.Idle!=6; audition.Enabled=active;
            speed.Enabled=cfg.Enabled && (cfg.Idle>0 && cfg.Idle<6 || cfg.Rules.Count>0);
            timeline.Text=!cfg.Enabled?L.T("LED disattivati","LEDs disabled"):!active?L.T("Il mixer resta sempre visibile","Mixer stays visible"):
                "Mixer  "+Lighting.TimeLeft(cfg.Seconds*1000L)+"   →   "+(cfg.Idle==6?L.T("Riposo","Rest"):L.T("Effetto","Effect"))+
                (rest.Enabled && cfg.RestSeconds>0?"  "+Lighting.TimeLeft(cfg.RestSeconds*1000L)+L.T("   →   Riposo","   →   Rest"):"");
        }
        void UpdatePreview() {
            if(sending)Play(playing,showingIdle);else ScreenPreview();
        }
        void ScreenPreview() {
            Read(); RenderPattern(cfg.Idle);
            info.Text=cfg.Enabled?L.T("Solo schermo   /   ","Screen only   /   ")+cfg.Title(cfg.Idle)+(sample.Sequence!=null?L.T("   ·   Tempi della sequenza","   ·   Sequence timing"):""):L.T("LED disattivati","LEDs disabled");
        }
        void RenderPattern(int pattern) {
            sample.Effect=Math.Max(0,pattern); sample.AnimateKeys=cfg.AnimateKeys; sample.Speed=cfg.Speed;
            sample.Sequence=cfg.Sequence(pattern);
            timer.Interval=sample.Sequence!=null?32:65;
            clock.Restart(); timer.Enabled=cfg.Enabled && pattern>0 && pattern!=6;
            display.Invalidate();
        }
        public void ControllerTouched() { if(sending)Play(-1); }
        void Play(int pattern,bool fromIdle=false) {
            Read();
            showingIdle=fromIdle; playing=pattern; sending=pattern>=0 && enabled.Checked;
            preview(cfg,sending?pattern:-1);
            if(!sending) { RenderPattern(0); info.Text=L.T("Prova terminata   /   Mixer","Test ended   /   Mixer"); return; }
            RenderPattern(pattern);
            info.Text=(current!=null && current()!=null?L.T("Prova su X-TOUCH","Test on X-TOUCH"):L.T("Solo schermo   ·   verifica la modalità MC","Screen only   ·   check MC mode"))+"   /   "+cfg.Title(pattern);
        }
        void Draw(object sender,PaintEventArgs e) {
            var g=e.Graphics;
            g.ScaleTransform(display.ClientSize.Width/802f,display.ClientSize.Height/98f);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var real=current==null?null:current();
            if(real!=null) {
                Array.Copy(real.Values,sample.Values,26); Array.Copy(real.Protected,sample.Protected,16);
            } else for(int i=0;i<8;i++)sample.Values[i]=32+(i*3+4)%11;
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
            if(name.Length==0 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0) { info.Text=L.T("Scegli un’app del PC.","Select a local app."); return; }
            int i=rules.SelectedIndex;
            var item=new Cue { App=name,Trigger=trigger.SelectedIndex,Effect=effect.SelectedIndex };
            if(replace) { if(i<0){ info.Text=L.T("Seleziona la regola da aggiornare.","Choose a rule to update."); return; } cfg.Rules[i]=item; }
            else { i=cfg.Rules.Count; cfg.Rules.Add(item); }
            RefreshRules(i); info.Text=L.T("Regola pronta. Premi Salva per applicarla.","Rule ready. Click Save to apply.");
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
