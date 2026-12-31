using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        LayoutWindow layoutEditor;

        void OpenLayout(ControlLayout initial=null) {
            if(inDialog)return;
            inDialog=true;ResetInput();
            try {
                using(layoutEditor=new LayoutWindow(this,-1,initial)) {
                    SyncLights();
                    if(layoutEditor.ShowDialog(this)!=DialogResult.OK)return;
                    LoadSurface();RequireTest(true);
                    Say(L.T("Prova MIDI   ·   Verifica i comandi e termina la prova per attivarli.",
                        "MIDI test   ·   Check the controls and end the test to enable them."));
                }
            } finally {
                layoutEditor=null;inDialog=false;
                if(midi.Port!=ActivePort)Reconnect(ActivePort);
                ResetInput();SyncLights();UpdateLevels();Invalidate();
            }
        }

        sealed partial class LayoutWindow:ToolWindow {
            readonly int slot;
            internal readonly Midi Source;
            internal ControlLayout Draft {get {return draft;}}
            ControlLayout draft;
            LayoutGrid model;
            StudioLearn session;
            readonly ControllerLibrary library=new ControllerLibrary();
            readonly List<ControlLayout> undo=new List<ControlLayout>();
            readonly ComboBox ports;
            readonly PictureBox canvas;
            readonly StudioButton[] tabs=new StudioButton[4];
            readonly Label status,hint,pageCount;
            readonly StudioButton prev,next,save,libraryButton;
            readonly List<Control> tools=new List<Control>();
            readonly Font smallFont,strongFont,titleFont;
            readonly Timer refreshTest=new Timer{Interval=34};
            Editor assignment;
            StudioDisplay display;
            Label progress;
            string[] devices;
            string recognition="";
            bool autoSelect,autoFill,updating;
            int phase,selected,pattern=-1;
            int Page {get{return selected<0?0:model.PageOf(selected);}}
            bool Free {get{return selected<0 || StudioGrid.IsFree(draft);}}
            LayoutItem Selected {get{return selected<0?null:draft.Items[selected];}}
            static string T(string it,string en){return L.T(it,en);}

            internal LayoutWindow(Desk owner,int extra=-1,ControlLayout initial=null,float previewScale=0):base(owner,1200,714,350,previewScale) {
                slot=extra;
                Text="MiVol   /   Studio 04   /   "+T("Controller MIDI","MIDI controller");
                BackColor=StudioChrome.Paper;ForeColor=StudioChrome.Ink;DoubleBuffered=true;
                smallFont=new Font("Segoe UI Semibold",13f*factor,GraphicsUnit.Pixel);
                strongFont=new Font("Segoe UI Semibold",15f*factor,GraphicsUnit.Pixel);
                titleFont=new Font("Segoe UI Semibold",22f*factor,GraphicsUnit.Pixel);
                Disposed+=delegate {refreshTest.Dispose();smallFont.Dispose();strongFont.Dispose();titleFont.Dispose();};
                Source=slot<0?owner.midi:owner.Extra(slot).Midi;
                var saved=slot<0?initial??owner.profile.Layout:owner.profile.Additional[slot];
                draft=saved==null?ControlLayout.Create(5,0,3,5):saved.Copy();
                if(saved==null){StudioGrid.Arrange(draft,1);pattern=1;draft.DisplayName=T("Il mio 5+3","My 5+3");}
                autoSelect=autoFill=saved==null;
                var brand=LineOfText("MiVol",62,17,89,44,StudioChrome.Ink,2);
                brand.AccessibleName="MiVol Studio 04";
                ports=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                    BackColor=Color.FromArgb(239,242,245),ForeColor=StudioChrome.Ink,
                    AccessibleName=T("Ingresso MIDI","MIDI input"),DropDownWidth=Px(350)},151,26,252,31);
                ports.DrawMode=DrawMode.OwnerDrawFixed;ports.ItemHeight=Px(26);
                ports.DrawItem+=DrawPort;
                ports.SelectedIndexChanged+=PortChanged;
                libraryButton=ButtonAt(T("Libreria","Library"),415,20,104,39,OpenLibrary);
                ButtonAt(T("Modelli","Presets")+"  ▾",526,20,105,39,Presets);
                string[] titles={T("Disposizione","Layout"),"MIDI Learn",T("Assegna","Assign"),T("Prova","Test")};
                int[] edges={656,805,942,1064,1176};
                for(int j=0;j<4;j++) {
                    int n=j;
                    tabs[j]=ButtonAt("0"+(j+1)+"   "+titles[j],edges[j],20,edges[j+1]-edges[j]-4,39,delegate {Phase(n);});
                }
                canvas=Put(new PictureBox{BackColor=BackColor,Cursor=Cursors.Hand,
                    AccessibleName=T("Superficie MIDI","MIDI surface"),TabStop=true},24,83,802,500);
                BindCanvas();
                hint=LineOfText("",25,590,570,45,StudioChrome.Dim,1);
                hint.AutoEllipsis=false;
                prev=ButtonAt("‹",606,596,45,34,delegate {SelectItem(model.Starts[Page-1]);});
                pageCount=LineOfText("",655,596,115,34,StudioChrome.Dim,1);
                pageCount.TextAlign=ContentAlignment.MiddleCenter;
                next=ButtonAt("›",777,596,45,34,delegate {SelectItem(model.Starts[Page+1]);});
                status=LineOfText("",25,658,568,37,StudioChrome.Dim,1);
                if(extra<0&&owner.profile.Custom)ButtonAt(T("Torna a X-TOUCH MINI","Return to X-TOUCH MINI"),605,655,218,40,delegate{Commit(false);});
                ButtonAt(T("Annulla","Cancel"),870,655,104,40,Close);
                save=ButtonAt(T("Salva e prova","Save and test"),982,655,194,40,delegate{Commit(true);},true);
                Reflow(0);RefreshPorts();
                refreshTest.Tick+=delegate {refreshTest.Stop();if(phase==3)UpdateTest();};
                pulse.Tick+=delegate {RefreshPorts();};pulse.Start();
                Shown+=delegate {if(desk.Hosted || Source.Port!=Midi.CustomPort(draft.Port))SelectPort(false);};
            }
            void DrawPort(object sender,DrawItemEventArgs e) {
                    bool highlighted=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
                    using(var brush=new SolidBrush(highlighted?StudioChrome.Ink:ports.BackColor))e.Graphics.FillRectangle(brush,e.Bounds);
                    string value=e.Index>=0?ports.Items[e.Index].ToString():draft.Port;
                    StudioChrome.Text(e.Graphics,value,strongFont,Rectangle.Inflate(e.Bounds,-Px(6),0),highlighted?Color.White:StudioChrome.Ink,false);
            }
            void PortChanged(object sender,EventArgs e) {
                    if(updating || ports.SelectedIndex<0)return;
                    draft.Port=ports.SelectedIndex==0?"":ports.SelectedItem.ToString();
                    autoSelect=false;session.Pause();Recognize();SelectPort(true);RefreshPorts();RefreshView();
            }
            protected override void OnPaintBackground(PaintEventArgs e) {
                e.Graphics.Clear(BackColor);
                var g=e.Graphics;
                using(var pen=new Pen(Color.FromArgb(155,164,174))) {
                    g.DrawLine(pen,Px(849),Px(84),Px(849),Px(635));
                    g.DrawLine(pen,Px(24),Px(644),Px(1176),Px(644));
                    pen.Color=Color.WhiteSmoke;g.DrawLine(pen,Px(850),Px(84),Px(850),Px(635));
                    g.DrawLine(pen,Px(24),Px(645),Px(1176),Px(645));
                }
                var state=g.Save();
                g.ScaleTransform(factor,factor);g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var brush=new SolidBrush(StudioChrome.Ink)) {
                    for(int i=0;i<5;i++){
                        int x=27+6*i,y=new[]{33,25,32,40,34}[i];
                        g.FillPolygon(brush,new[]{new Point(x,y),new Point(x+4,y),new Point(x,y+18),new Point(x-4,y+18)});
                    }
                }
                g.Restore(state);
            }
            StudioButton ButtonAt(string name,int x,int y,int w,int h,Action action,bool dark=false) {
                var b=Put(new StudioButton{Text=name,Dark=dark,Font=smallFont,BackColor=BackColor},x,y,w,h);
                b.Click+=delegate {action();};return b;
            }
            void SelectPort(bool confirm) {
                if(slot<0)desk.Reconnect(Midi.CustomPort(draft.Port),confirm);
                else {
                    Source.Reconnect(Midi.CustomPort(draft.Port),confirm);
                    if(desk.Hosted)desk.Request(new {op="learn",slot=slot+1,name=Source.Port,confirm=confirm});
                }
            }
            internal void RefreshPorts() {
                var names=desk.midi.Ports;
                var current=names.Where(port=>desk.profile.Available(port,slot) && Midi.Resolve(port,names)>=0).ToArray();
                if(devices==null || !devices.SequenceEqual(current)) {
                    devices=current;
                    if(autoSelect && (draft.Port=="" || (autoFill && !current.Contains(draft.Port)))) {
                        draft.Port=current.Length==1?current[0]:"";
                        if(Visible && Source.Port!=Midi.CustomPort(draft.Port))SelectPort(false);
                    }
                    updating=true;
                    ports.Items.Clear();ports.Items.Add(T("Seleziona ingresso MIDI","Select MIDI input"));
                    ports.Items.AddRange(current);
                    if(draft.Port!="" && !ports.Items.Contains(draft.Port))ports.Items.Add(draft.Port);
                    ports.SelectedIndex=draft.Port==""?0:ports.Items.IndexOf(draft.Port);
                    updating=false;Recognize();
                }
                string label=recognition!=""?recognition:Source.Status;
                status.Text="IN 0"+(slot+2)+"   /   "+label+(Source.Online && Source.Status==draft.Port?"":"   ·   Offline")+
                    T("   /   Azioni sospese","   /   Actions paused");
            }
            void Recognize() {
                recognition="";
                if(draft.Port=="" || !devices.Contains(draft.Port))return;
                var matches=library.Matches(draft.Port);
                if(Midi.IsMini(draft.Port))recognition="X-TOUCH MINI   ·   "+T("MIDI generico","Generic MIDI");
                if(matches.Count>1)recognition=T("Più profili in Libreria","Multiple profiles in Library");
                if(matches.Count!=1)return;
                recognition=matches[0].Title;
                if(autoFill&&!session.Listening&&devices.Count(p=>p==draft.Port)==1)ApplyTemplate(matches[0]);
                else recognition+=T("   ·   In Libreria","   ·   In Library");
            }
            void ApplyTemplate(ControllerTemplate item) {
                autoFill=false;undo.Clear();pattern=-1;phase=0;
                draft=item.ApplyTo(draft.Port);Reflow(0);
                Notice(item.Title+T("   ·   Verifica i segnali.","   ·   Check the signals."),false);
            }
            void OpenLibrary() {
                session.Pause();RefreshView();pulse.Stop();
                try {
                    using(var window=new LibraryWindow(desk,library,draft,session.Tested.Count(v=>v))) {
                        if(window.ShowDialog(this)!=DialogResult.OK || !ConfirmReplace())return;
                        ApplyTemplate(window.Chosen);
                    }
                } finally {autoFill=false;Recognize();RefreshPorts();pulse.Start();}
            }
            bool ConfirmReplace() {
                return !draft.Items.Any(c=>c.Map.Target!="" || c.Map.Input!="" || c.Map.Name!="") ||
                    MessageBox.Show(this,T("Sostituire tutti i controlli personalizzati e le loro assegnazioni?",
                        "Replace all custom controls and mappings?"),"MiVol",MessageBoxButtons.OKCancel,
                        MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.OK;
            }
            void Presets() {
                using(var menu=new ContextMenuStrip()){
                    menu.Items.Add(T("Griglia vuota","Empty grid"),null,delegate{NewLayout(0,0,0);});
                    menu.Items.Add(T("Un fader","One fader"),null,delegate{NewLayout(1,0,0);});
                    menu.Items.Add(T("Una manopola","One knob"),null,delegate{NewLayout(0,1,0);});
                    menu.Items.Add(T("Un tasto","One button"),null,delegate{NewLayout(0,0,1);});
                    menu.Items.Add(T("5 fader + 3 tasti","5 faders + 3 buttons"),null,delegate{NewLayout(5,0,3);});
                    menu.Items.Add(T("8 fader + 8 manopole + 8 tasti","8 faders + 8 knobs + 8 buttons"),null,delegate{NewLayout(8,8,8);});
                    menu.Items.Add(T("16 tasti","16 buttons"),null,delegate{NewLayout(0,0,16);});
                    ShowChoices(menu,526,60);
                }
            }
            void ShowChoices(ContextMenuStrip menu,int x,int y) {
                // Popup events run after Show returns. Transfer ownership to the editor.
                var popup=new ContextMenuStrip();
                var choices=menu.Items.Cast<ToolStripItem>().ToArray();
                menu.Items.Clear();popup.Items.AddRange(choices);
                popup.Closed+=delegate {BeginInvoke(new Action(popup.Dispose));};
                popup.Show(this,new Point(Px(x),Px(y)));
            }
            void Commit(bool enabled) {
                if(draft.Items.Count==0&&enabled)return;
                var p=desk.profile;
                if(slot>=0) {
                    try {draft.Enabled=true;p.SaveAdditional(slot,draft);}
                    catch(Exception ex){Notice(ex.Message,true);return;}
                    DialogResult=DialogResult.OK;return;
                }
                int version=p.Version;var old=p.Layout;
                var candidate=enabled?draft:old==null?ControlLayout.Create(5,0,3):old.Copy();
                candidate.Enabled=enabled;p.Layout=candidate;p.Version=p.Schema;
                try {p.Save(Profile.PathName);}
                catch(Exception ex) {p.Layout=old;p.Version=version;Notice(ex.Message,true);return;}
                DialogResult=DialogResult.OK;
            }
        }
    }
}
