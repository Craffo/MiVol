using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        LayoutWindow layoutEditor;

        void OpenLayout() {
            if(inDialog)return;
            inDialog=true; ResetInput();
            try {
                using(layoutEditor=new LayoutWindow(this)) {
                    SyncLights();
                    if(layoutEditor.ShowDialog(this)!=DialogResult.OK)return;
                    L.Guided=true;L.Save();
                    LoadSurface();SetMonitor(true);
                    Say(L.T("Prova MIDI   ·   Configura le sorgenti con un clic destro.","MIDI test   ·   Right-click to assign sources."));
                }
            } finally {
                layoutEditor=null;inDialog=false;
                if(midi.Port!=ActivePort)Reconnect(ActivePort);
                ResetInput();SyncLights();UpdateLevels();Invalidate();
            }
        }

        sealed class LayoutWindow:ToolWindow {
            ControlLayout draft;
            readonly ControllerLibrary library=new ControllerLibrary();
            readonly NumericUpDown count;
            bool autoSelect,autoFill;
            string recognition="";
            readonly PictureBox canvas;
            readonly ComboBox ports;
            readonly CheckBox row;
            readonly Label hint,info,counter,status;
            readonly Button previous,next,learn,remove,left,right;
            LayoutGrid model;
            string[] devices;
            int selected,origin=-1,over=-1;
            bool updating,learning;
            int Current {get{return model.PageOf(selected);}}
            internal readonly Midi Source;
            readonly int slot;
            Editor assignment;
            public LayoutWindow(Desk d,int extra=-1):base(d,912,654,350) {
                slot=extra;
                Source=slot<0?d.midi:d.Extra(slot).Midi;
                var saved=slot<0?d.profile.Layout:d.profile.Additional[slot];
                Text="MiVol   /   Layout MIDI";
                draft=saved==null?ControlLayout.Create(5,0,3):saved.Copy();
                autoSelect=draft.Port=="";autoFill=saved==null;
                ActionButton(L.T("Libreria","Library"),358,16,158,OpenLibrary).ForeColor=Mint;
                LineOfText(slot<0?L.T("Il tuo controller","Your controller"):"IN 0"+(slot+2)+"   /   Layout MIDI",24,13,340,43,Ink,2);
                ports=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                    BackColor=Panel,ForeColor=Ink,AccessibleName=L.T("Ingresso MIDI","MIDI input")},534,21,354,32);
                ports.DrawMode=DrawMode.OwnerDrawFixed;ports.ItemHeight=Px(26);
                ports.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                    if(e.Index<0)return;
                    using(var brush=new SolidBrush((e.State&DrawItemState.Selected)!=0?Edge:Panel))e.Graphics.FillRectangle(brush,e.Bounds);
                    TextRenderer.DrawText(e.Graphics,ports.Items[e.Index].ToString(),Font,e.Bounds,Ink,
                        TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                };
                ports.SelectedIndexChanged+=delegate {
                    if(updating || ports.SelectedIndex<0)return;
                    draft.Port=ports.SelectedIndex==0?"":ports.Text;
                    autoSelect=false;learning=false;Recognize();SelectPort(true);RefreshSelection();
                };
                status=LineOfText("",24,57,864,26,Dim,1);
                ActionButton("+  Fader",24,97,111,delegate {Append("Fader");});
                ActionButton(L.T("+  Manopola","+  Knob"),143,97,129,delegate {Append("Knob");});
                ActionButton(L.T("+  Tasto","+  Button"),280,97,111,delegate {Append("Button");});
                LineOfText(L.T("Colonne max","Max columns"),413,97,104,38,Dim);
                count=Put(new NumericUpDown{Minimum=1,Maximum=8,Value=draft.Columns,BackColor=Panel,
                    ForeColor=Ink,AccessibleName=L.T("Colonne max","Max columns")},521,103,56,30);
                count.ValueChanged+=delegate {if(updating)return;autoFill=false;draft.Columns=(int)count.Value;Reflow(selected);};
                previous=ActionButton("←",696,97,48,delegate {Reflow(model.Starts[Current-1]);});
                counter=LineOfText("",745,97,93,38,Dim,1);
                counter.TextAlign=ContentAlignment.MiddleCenter;
                next=ActionButton("→",840,97,48,delegate {Reflow(model.Starts[Current+1]);});
                canvas=Put(new PictureBox{BackColor=Bg,Cursor=Cursors.Hand},24,151,864,292);
                canvas.Paint+=PaintLayout;
                canvas.MouseDown+=delegate(object sender,MouseEventArgs e) {
                    int i=HitCell(e.Location);
                    if(i<0 || e.Button!=MouseButtons.Left)return;
                    learning=false;autoFill=false;selected=origin=i;canvas.Capture=true;RefreshSelection();
                };
                canvas.MouseMove+=delegate(object sender,MouseEventArgs e) {
                    if(origin<0)return;
                    int i=HitCell(e.Location);
                    if(i!=over){over=i;canvas.Invalidate();}
                };
                canvas.MouseUp+=delegate(object sender,MouseEventArgs e) {
                    int from=origin,to=HitCell(e.Location);
                    canvas.Capture=false;
                    if(from>=0 && to>=0 && from!=to)MoveItem(to);
                };
                canvas.MouseCaptureChanged+=delegate {if(!canvas.Capture){origin=over=-1;canvas.Invalidate();}};
                info=LineOfText("",24,453,259,38,Mint,1);
                left=ActionButton("←",288,453,47,delegate {MoveItem(selected-1);});
                right=ActionButton("→",342,453,47,delegate {MoveItem(selected+1);});
                left.AccessibleName=L.T("Sposta prima","Move earlier");
                right.AccessibleName=L.T("Sposta dopo","Move later");
                row=Put(new CheckBox{ForeColor=Ink,Text=L.T("Nuova riga","New row")},407,453,137,38);
                row.CheckedChanged+=delegate {if(!updating){autoFill=false;draft.Items[selected].NewRow=row.Checked;Reflow(selected);}};
                remove=ActionButton(L.T("Rimuovi","Remove"),548,453,114,RemoveItem);
                remove.ForeColor=Red;
                learn=ActionButton("MIDI Learn",674,453,214,ToggleLearn);
                hint=LineOfText("",24,499,864,60,Dim);
                if(slot>=0) {
                    ActionButton(L.T("Assegna app o azione","Assign app or action"),24,590,216,Assign).ForeColor=Mint;
                    canvas.DoubleClick+=delegate {Assign();};
                } else if(d.profile.Custom)ActionButton(L.T("Torna a X-TOUCH MINI","Return to X-TOUCH MINI"),24,590,216,delegate {Commit(false);});
                var presets=new ContextMenuStrip();
                Disposed+=delegate {presets.Dispose();};
                presets.Items.Add(L.T("Un fader","One fader"),null,delegate {NewLayout(1,0,0);});
                presets.Items.Add(L.T("Una manopola","One knob"),null,delegate {NewLayout(0,1,0);});
                presets.Items.Add(L.T("Un tasto","One button"),null,delegate {NewLayout(0,0,1);});
                presets.Items.Add(L.T("5 fader + 3 tasti","5 faders + 3 buttons"),null,delegate {NewLayout(5,0,3);});
                presets.Items.Add(L.T("8 fader + 8 manopole + 8 tasti","8 faders + 8 knobs + 8 buttons"),null,delegate {NewLayout(8,8,8);});
                presets.Items.Add(L.T("16 tasti","16 buttons"),null,delegate {NewLayout(0,0,16);});
                int x=slot>=0 || d.profile.Custom?250:24;
                ActionButton(L.T("Riparti da…","Start from…"),x,590,158,delegate {presets.Show(this,new Point(Px(x),Px(590)));});
                ActionButton(L.T("Annulla","Cancel"),514,590,124,Close);
                ActionButton(L.T("Salva e prova","Save and test"),650,590,238,delegate {Commit(true);},true);
                Reflow(0);RefreshPorts();
                pulse.Tick+=delegate {RefreshPorts();};pulse.Start();
                Shown+=delegate {if(desk.Hosted || Source.Port!=Midi.CustomPort(draft.Port))SelectPort(false);};
            }
            void SelectPort(bool confirm) {
                if(slot<0)desk.Reconnect(Midi.CustomPort(draft.Port),confirm);
                else {
                    Source.Reconnect(Midi.CustomPort(draft.Port),confirm);
                    if(desk.Hosted)desk.Request(new {op="learn",slot=slot+1,name=Source.Port,confirm=confirm});
                }
            }
            void Assign() {
                learning=autoFill=autoSelect=false;RefreshSelection();
                var temp=Profile.Factory(false);
                temp.Layout=draft.Copy();temp.Layout.Enabled=true;temp.Version=2;
                pulse.Stop();
                try {
                    using(assignment=new Editor(temp,selected,desk.audio,Source,null,true)) {
                        if(assignment.ShowDialog(this)==DialogResult.OK) {
                            draft=temp.Layout;Reflow(selected);
                        }
                    }
                } finally {assignment=null;pulse.Start();}
            }
            internal ControlLayout Draft {get{return draft;}}
            internal void RefreshPorts() {
                var current=desk.midi.Ports.Where(port=>desk.profile.Available(port,slot)).ToArray();
                if(devices==null || !devices.SequenceEqual(current)) {
                    devices=current;
                    if(autoSelect && (draft.Port=="" || (autoFill && !current.Contains(draft.Port)))) {
                        draft.Port=library.Detect(current);
                        if(Visible && Source.Port!=Midi.CustomPort(draft.Port))SelectPort(false);
                    }
                    updating=true;
                    ports.Items.Clear();ports.Items.Add(L.T("Seleziona ingresso MIDI","Select MIDI input"));
                    ports.Items.AddRange(current);
                    if(draft.Port!="" && !ports.Items.Contains(draft.Port))ports.Items.Add(draft.Port);
                    ports.SelectedIndex=draft.Port==""?0:ports.Items.IndexOf(draft.Port);
                    updating=false;Recognize();
                }
                status.Text=(recognition!=""?recognition:Source.Status)+
                    (Source.Online && Source.Status==draft.Port?"":L.T("   ·   Offline","   ·   Offline"))+
                    L.T("    /    Azioni sospese   ·   Trascina per riordinare","    /    Actions paused   ·   Drag to reorder");
            }
            void Recognize() {
                recognition="";
                if(draft.Port=="" || !devices.Contains(draft.Port))return;
                var matches=library.Matches(draft.Port);
                if(Midi.IsMini(draft.Port))recognition="X-TOUCH MINI   ·   "+L.T("MIDI generico","Generic MIDI");
                if(matches.Count>1)recognition=L.T("Più profili   ·   Scegli in Libreria","Multiple profiles   ·   Choose in Library");
                if(matches.Count!=1)return;
                recognition=matches[0].Title;
                if(autoFill && !learning && devices.Count(p=>p==draft.Port)==1) {
                    ApplyTemplate(matches[0]);
                } else recognition+=L.T("   ·   In Libreria","   ·   In Library");
            }
            void ApplyTemplate(ControllerTemplate item) {
                autoFill=false;
                draft=item.ApplyTo(draft.Port);
                updating=true;count.Value=draft.Columns;updating=false;
                Reflow(0);
                hint.ForeColor=Mint;
                hint.Text=item.Title+L.T("   ·   Controlla la modalità del dispositivo. Salva e prova per verificare i segnali.",
                    "   ·   Check your device mode. Save and test to verify signals.");
            }
            void OpenLibrary() {
                learning=false;RefreshSelection();pulse.Stop();
                try {
                    using(var window=new LibraryWindow(desk,library,draft)) {
                        if(window.ShowDialog(this)!=DialogResult.OK || !ConfirmReplace())return;
                        ApplyTemplate(window.Chosen);
                    }
                } finally {autoFill=false;Recognize();RefreshPorts();pulse.Start();}
            }
            protected override bool ProcessCmdKey(ref Message msg,Keys key) {
                if(!ports.ContainsFocus && !(ActiveControl is NumericUpDown) && (key==Keys.Left || key==Keys.Right)) {
                    int i=selected+(key==Keys.Left?-1:1);
                    if(i>=0 && i<draft.Items.Count)Reflow(i);
                    return true;
                }
                return base.ProcessCmdKey(ref msg,key);
            }
            bool ConfirmReplace() {
                return !draft.Items.Any(c=>c.Map.Target!="" || c.Map.Input!="" || c.Map.Name!="") ||
                    MessageBox.Show(this,L.T("Sostituire tutti i controlli personalizzati e le loro assegnazioni?",
                        "Replace all custom controls and mappings?"),"MiVol",MessageBoxButtons.OKCancel,
                        MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.OK;
            }
            void NewLayout(int faders,int knobs,int buttons) {
                if(!ConfirmReplace())return;
                autoFill=false;
                string port=draft.Port;draft=ControlLayout.Create(faders,knobs,buttons,draft.Columns);draft.Port=port;
                Reflow(0);
            }
            void Append(string kind) {autoFill=false;draft.Add(kind);Reflow(draft.Items.Count-1);}
            void MoveItem(int to) {autoFill=false;draft.Move(selected,to);Reflow(to);}
            void RemoveItem() {
                var map=draft.Items[selected].Map;
                if((map.Input!="" || map.Target!="") && MessageBox.Show(this,L.T("Rimuovere il controllo e la sua assegnazione?",
                    "Remove this control and its mapping?"),"MiVol",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                autoFill=false;draft.Remove(selected);Reflow(Math.Min(selected,draft.Items.Count-1));
            }
            void Reflow(int index) {
                learning=false;model=new LayoutGrid(draft);selected=index;RefreshSelection();
            }
            void RefreshSelection() {
                var cell=draft.Items[selected];
                updating=true;
                left.Enabled=selected>0;right.Enabled=selected+1<draft.Items.Count;
                remove.Enabled=draft.Items.Count>1;row.Checked=cell.NewRow;row.Enabled=selected>0;
                previous.Enabled=Current>0;next.Enabled=Current+1<model.Pages;
                counter.Text=(Current+1)+"  /  "+model.Pages;
                info.Text=cell.Caption+"   ·   "+(cell.Map.Input==""?L.T("Libero","Free"):cell.Map.Input);
                learn.Text=learning?L.T("Ferma ascolto","Stop listening"):"MIDI Learn";
                learn.ForeColor=learning?Amber:Mint;
                hint.ForeColor=learning?Amber:Dim;
                hint.Text=learning?(cell.Continuous?L.T("Muovi il controllo evidenziato (CC o Pitch Bend).","Move the highlighted control (CC or Pitch Bend)."):
                    L.T("Premi il tasto evidenziato (Nota o CC).","Press the highlighted button (Note or CC)."))+
                    L.T(" Si passa al prossimo controllo libero. Esc annulla le modifiche."," MiVol advances to the next free control. Esc discards changes."):
                    slot>=0?L.T("Seleziona un controllo e premi Assegna app o azione. MIDI Learn collega i segnali in sequenza. Salva e prova conferma tutte le modifiche.",
                        "Select a control and choose Assign app or action. MIDI Learn links controls in sequence. Save and test confirms all changes."):
                    L.T("MIDI Learn collega i controlli in sequenza. Dopo «Salva e prova», scegli app e azioni dal mixer con un clic destro.",
                        "MIDI Learn links controls in sequence. After Save and test, right-click in the mixer to choose apps and actions.");
                updating=false;canvas.Invalidate();
            }
            int lastLearned=-1;
            void ToggleLearn() {autoFill=false;lastLearned=-1;learning=!learning;RefreshSelection();}
            public void Observe(Packet p) {
                if(assignment!=null){assignment.Learn(p);return;}
                if(slot>=0 && (!Source.Online || !String.Equals(draft.Port,Source.Status,StringComparison.OrdinalIgnoreCase)))return;
                if(!learning)return;
                if(!draft.Learn(selected,p)) {
                    int used=draft.Match(p.Input);
                    if(used>=0 && p.Press && used!=lastLearned)
                        hint.Text=p.Input+L.T(" è già collegato a "," is assigned to ")+draft.Items[used].Caption+
                            L.T(". Muovi un altro controllo.",". Try a different control.");
                    return;
                }
                lastLearned=selected;
                int nextFree=draft.Items.FindIndex(selected+1,c=>c.Map.Input=="");
                if(nextFree<0)nextFree=draft.Items.FindIndex(c=>c.Map.Input=="");
                learning=nextFree>=0;
                if(learning)selected=nextFree;
                RefreshSelection();
                if(!learning){hint.ForeColor=Mint;hint.Text=L.T("Tutti i controlli sono collegati. Salva e prova il mixer.",
                    "All controls linked. Save and test the mixer.");}
            }
            Rectangle Cell(int i) {
                var r=model.Cells[i];
                return new Rectangle((r.X-32)*canvas.Width/1092,(r.Y-154)*canvas.Height/428,
                    r.Width*canvas.Width/1092,r.Height*canvas.Height/428);
            }
            int HitCell(Point p) {
                for(int i=model.Starts[Current];i<model.Starts[Current+1];i++)if(Cell(i).Contains(p))return i;
                return -1;
            }
            void PaintLayout(object sender,PaintEventArgs e) {
                var g=e.Graphics;
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                for(int i=model.Starts[Current];i<model.Starts[Current+1];i++) {
                    var c=draft.Items[i];var r=Cell(i);r.Inflate(-1,-1);
                    int cx=r.X+r.Width/2,cy=r.Y+r.Height/2;
                    Color accent=i==selected?(learning?Amber:Mint):i==over?Amber:Dim;
                    using(var fill=new SolidBrush(i==selected?C(0x1b3433):Panel))
                    using(var pen=new Pen(i==selected || i==over?accent:Edge,Math.Max(1,Px(2)))) {
                        g.FillRectangle(fill,r);g.DrawRectangle(pen,r);
                        pen.Color=accent;
                        if(c.Continuous && r.Height>Px(73)) {
                            if(c.Kind=="Knob")g.DrawArc(pen,cx-Px(12),cy-Px(24),Px(24),Px(24),135,270);
                            else {
                                g.DrawLine(pen,cx,r.Top+Px(16),cx,r.Bottom-Px(52));
                                g.DrawRectangle(pen,cx-Px(10),cy-Px(21),Px(20),Px(6));
                            }
                        }
                    }
                    int baseline=c.Continuous?r.Bottom-Px(25):cy;
                    var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
                    TextRenderer.DrawText(g,c.Map.Name==""?c.Caption:c.Map.Name,info.Font,
                        new Rectangle(r.X,baseline-Px(19),r.Width,Px(20)),Ink,flags);
                    TextRenderer.DrawText(g,c.Map.Input==""?"—":c.Map.Input,info.Font,
                        new Rectangle(r.X,baseline,r.Width,Px(19)),accent,flags);
                }
            }
            void Commit(bool enabled) {
                var p=desk.profile;
                if(slot>=0) {
                    try {draft.Enabled=true;p.SaveAdditional(slot,draft);}
                    catch(Exception ex){hint.Text=ex.Message;hint.ForeColor=Red;return;}
                    DialogResult=DialogResult.OK;return;
                }
                int version=p.Version;var old=p.Layout;
                draft.Enabled=enabled;p.Layout=draft;p.Version=p.Schema;
                try {p.Save(Profile.PathName);}
                catch(Exception ex) {p.Layout=old;p.Version=version;hint.Text=ex.Message;hint.ForeColor=Red;return;}
                DialogResult=DialogResult.OK;
            }
        }
    }
}
