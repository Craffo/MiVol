using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        Guide guide;
        Inspector inspector;
        bool welcome;

        void SwitchLanguage() {
            if(inspector!=null)inspector.Close();
            L.English=!L.English;
            notice="";
            if(trayIcon!=null) {
                var old=trayIcon.ContextMenuStrip;
                trayIcon.ContextMenuStrip=TrayMenu();
                old.Dispose();
            }
            L.Save();
            UpdateLevels(); Invalidate();
        }

        void ChooseController() {
            DialogResult choice;
            inDialog=true;ResetInput();
            try {
                using(var picker=new ControllerPicker(this))choice=picker.ShowDialog(this);
            } finally {inDialog=false;}
            if(choice==DialogResult.Yes)OpenLayout();
            else if(choice==DialogResult.No)OpenGuide();
            else SetMonitor(true);
        }
        sealed class ControllerPicker:ToolWindow {
            public ControllerPicker(Desk d):base(d,640,302,250) {
                Text="MiVol   /   MIDI";
                LineOfText(L.T("Scegli il tuo controller","Choose your controller"),24,16,590,44,Ink,2);
                LineOfText(L.T("Puoi cambiare disposizione in qualsiasi momento con Layout (F3).",
                    "Rearrange the mixer at any time with Layout (F3)."),24,65,590,32,Dim);
                ActionButton(L.T("Controller MIDI","MIDI controller"),24,118,282,delegate {DialogResult=DialogResult.Yes;},true);
                ActionButton("X-TOUCH MINI",332,118,282,delegate {DialogResult=DialogResult.No;});
                LineOfText(L.T("Disponi fader, manopole e tasti.\nCollegali in ordine con MIDI Learn.",
                    "Arrange faders, knobs and buttons.\nLink them in order with MIDI Learn."),24,160,287,68,Ink);
                LineOfText(L.T("Usa i layer A e B, i LED in modalità MC e l’assegnazione rapida.",
                    "Use layers A and B, MC lighting and hold-to-assign."),332,160,284,68,Ink);
                var catalog=new ControllerLibrary();
                string[] inputs=d.midi.Ports;
                var detected=LineOfText(catalog.Describe(inputs),24,247,590,28,Mint,1);
                pulse.Tick+=delegate {
                    if(!inputs.SequenceEqual(d.midi.Ports)) {
                        inputs=d.midi.Ports;detected.Text=catalog.Describe(inputs);
                    }
                };
                pulse.Start();
            }
        }

        void OpenGuide() {
            if(inDialog)return;
            if(profile.Custom) {
                MessageBox.Show(this,L.T("F3   ·   Scegli la porta MIDI, disponi i controlli e avvia MIDI Learn.\n\nClic destro per assegnare app, gruppi e azioni. Premi Termina prova per attivare i comandi.\n\nUsa Pagina su e Pagina giù per cambiare vista. I controlli delle altre pagine restano attivi. F2 apre la diagnostica.",
                    "F3   ·   Choose a MIDI port, arrange controls and start MIDI Learn.\n\nRight-click to assign apps, groups and actions. End MIDI test to enable actions.\n\nPage Up and Page Down switch views. Other pages stay active. F2 opens diagnostics."),"MiVol   /   Layout MIDI");
                return;
            }
            bool customize=false;
            inDialog=true; ResetInput();
            try {
                using(guide=new Guide(this)) {
                    guide.ShowDialog(this);
                    customize=guide.Customize;
                    if(guide.Dismissed) { L.Guided=true; L.Save(); }
                }
            } finally {
                guide=null; inDialog=false; demo=-1;
                if(midi.Port!=profile.Port)Reconnect(profile.Port);
                ResetInput(); UpdateLevels(); Invalidate();
            }
            if(customize)OpenLayout();
        }
        void Reconnect(string port,bool explicitChoice=false) {
            midi.Reconnect(port,explicitChoice);
            if(Hosted && inDialog)Request(new {op="learn",slot=0,name=port,raw=layoutEditor!=null,confirm=explicitChoice});
            StopFeedback();ResetInput();
        }
        // Keep the entire saved mapping unless a specific replacement is selected.
        static void Configure(Profile p,string port,int choice) {
            p.Port=port;
            if(choice==0)return;
            for(int i=8;i<66;i+=33) {
                var b=p.Slots[i];
                if(b.Target=="master" || b.Target=="softmaster") {
                    if(b.Name=="Master" || b.Name=="Master app")b.Name=choice==2?"Master app":"Master";
                } else b.Name=choice==2?"Master app":"Master";
                b.Target=choice==2?"softmaster":"master"; b.Mode="Direct";
            }
        }

        class ToolWindow:Form {
            protected readonly Desk desk;
            protected readonly Timer pulse=new Timer();
            protected readonly float factor;
            readonly Font heading,body,small;
            protected ToolWindow(Desk owner,int width,int height,int interval) {
                desk=owner;
                var area=Screen.FromControl(owner).WorkingArea;
                factor=Math.Min(owner.overlayDpi,Math.Min((area.Width-36f)/width,(area.Height-78f)/height));
                AutoScaleMode=AutoScaleMode.None;
                BackColor=Bg; ForeColor=Ink; Icon=owner.Icon;
                FormBorderStyle=FormBorderStyle.FixedDialog; ShowInTaskbar=false;
                MaximizeBox=MinimizeBox=false; StartPosition=FormStartPosition.CenterParent;
                ClientSize=new Size(Px(width),Px(height));
                heading=new Font("Segoe UI Semibold",24*factor,GraphicsUnit.Pixel);
                body=new Font("Segoe UI",15*factor,GraphicsUnit.Pixel);
                small=new Font("Segoe UI Semibold",13*factor,GraphicsUnit.Pixel);
                Font=body; pulse.Interval=interval;
                KeyPreview=true;
                KeyDown+=delegate(object sender,KeyEventArgs e) {
                    if(e.KeyCode==Keys.Escape){ e.SuppressKeyPress=true; Close(); }
                };
            }
            protected override void OnHandleCreated(EventArgs e) {
                base.OnHandleCreated(e);int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);
            }
            protected int Px(int n) { return (int)Math.Round(factor*n); }
            protected T Put<T>(T c,int x,int y,int w,int h) where T:Control {
                c.SetBounds(Px(x),Px(y),Px(w),Px(h));Controls.Add(c);return c;
            }
            protected Label LineOfText(string text,int x,int y,int w,int h,Color color,int size=0) {
                return Put(new Label{Text=text,UseMnemonic=false,AutoEllipsis=true,
                    TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,Font=size==1?small:size==2?heading:body},x,y,w,h);
            }
            protected Button ActionButton(string text,int x,int y,int w,Action action,bool primary=false) {
                var b=Put(new Button{FlatStyle=FlatStyle.Flat,Text=text,Cursor=Cursors.Hand,
                    ForeColor=primary?Bg:Ink,BackColor=primary?Mint:Panel},x,y,w,38);
                b.FlatAppearance.BorderSize=0;
                b.Click+=delegate { action(); };return b;
            }
            protected override void Dispose(bool disposing) {
                if(disposing && !IsDisposed) { pulse.Dispose();heading.Dispose();body.Dispose();small.Dispose(); }
                base.Dispose(disposing);
            }
        }

        sealed class Guide:ToolWindow {
            public bool Dismissed,Customize;
            int page,choice;
            string selected,last="";
            readonly Label[] steps=new Label[3];
            readonly Label title,instruction,status,signal,detail,card;
            readonly Button layout,previous,next,skip,language,retry,ledTest;
            long stopAt;
            readonly ComboBox input,fader;
            string[] ports;
            public Guide(Desk d):base(d,656,460,120) {
                selected=d.profile.Port;
                for(int i=0;i<3;i++) {
                    var tab=steps[i]=LineOfText("",28+i*163,23,153,34,Dim,1);
                    tab.TextAlign=ContentAlignment.MiddleCenter;
                }
                language=ActionButton("",544,21,84,delegate { d.SwitchLanguage();ports=null; Render(); });
                title=LineOfText("",27,79,602,38,Ink,2);
                instruction=LineOfText("",28,120,600,52,Dim);
                input=List(440); fader=List(600);
                input.SelectionChangeCommitted+=delegate { selected=input.SelectedIndex==0?"":(string)input.SelectedItem; Retry(); };
                fader.SelectionChangeCommitted+=delegate {choice=fader.SelectedIndex;RefreshLive();};
                retry=ActionButton("",482,180,146,Retry);
                card=LineOfText("",28,229,600,84,Dim);
                card.BackColor=Panel;card.SendToBack();
                status=LineOfText("",42,244,570,31,Mint,1);
                signal=LineOfText("",42,275,570,36,Ink);
                signal.BackColor=status.BackColor=Panel;
                detail=LineOfText("",28,320,600,56,Dim);
                ledTest=ActionButton("",469,191,146,delegate {
                    desk.demo=desk.demo<0?1:-1;stopAt=desk.uptime.ElapsedMilliseconds+4000;desk.SyncLights();RefreshLive();
                });
                ledTest.BackColor=Edge;ledTest.ForeColor=Mint;
                skip=ActionButton("",28,396,136,delegate{Dismissed=true;Close();});
                previous=ActionButton("",324,396,126,delegate{page--;Render();});
                next=ActionButton("",462,396,166,Next,true);
                layout=ActionButton("",171,396,145,delegate {Customize=true;Close();});
                AcceptButton=next;
                pulse.Tick+=delegate{RefreshLive();}; Render();pulse.Start();
            }
            ComboBox List(int width) {
                var list=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                    BackColor=Edge,ForeColor=Ink},28,185,width,36);
                list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=Px(26);
                list.DrawItem+=delegate(object sender,DrawItemEventArgs e){
                    if(e.Index<0)return;
                    using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?C(0x324952):Edge))e.Graphics.FillRectangle(b,e.Bounds);
                    TextRenderer.DrawText(e.Graphics,(string)list.Items[e.Index],Font,e.Bounds,Ink,
                        TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
                    e.DrawFocusRectangle();
                };
                return list;
            }
            void Retry() { last="";desk.Reconnect(selected,true); }
            public void Observe(Packet p) {
                last=(p.Physical??p.Input)+"    /    "+(p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):p.Value+" / 127");
            }
            void Render() {
                Text="MiVol   /   "+L.T("Configurazione guidata","Setup");
                language.Text=L.T("EN","IT");language.AccessibleName=L.T("English","Italiano");
                var names=new[]{"MIDI","Audio",L.T("Riepilogo","Review")};
                for(int i=0;i<3;i++) {
                    steps[i].Text="0"+(i+1)+"    "+names[i];
                    steps[i].BackColor=i==page?Mint:Panel;
                    steps[i].ForeColor=i==page?Bg:i<page?Mint:Dim;
                }
                skip.Text=L.Guided?L.T("Annulla","Cancel"):L.T("Salta guida","Skip setup");
                previous.Visible=page>0;previous.Text=L.T("Indietro","Back");
                next.Text=page==2?L.T("Salva e chiudi","Save and close"):L.T("Avanti   →","Next   →");
                retry.Text=L.T("Ricollega","Reconnect");
                layout.Visible=page==0;
                layout.Text=L.T("Altro controller","Other controller");
                input.Visible=retry.Visible=page==0; fader.Visible=page==1;
                input.AccessibleName=L.T("Ingresso MIDI","MIDI input");
                fader.AccessibleName=L.T("Fader dei layer A e B","Fader on layers A and B");
                fader.Items.Clear();
                fader.Items.AddRange(new[]{L.T("Mantieni le assegnazioni attuali","Keep existing mappings"),
                    L.T("Master Windows   ·   Diretto","Windows master   ·   Direct"),
                    L.T("Master app   ·   Diretto","App master   ·   Direct")});
                fader.SelectedIndex=choice;
                title.Text=page==0?L.T("Collega il controller","Connect your controller"):
                    page==1?L.T("Scegli cosa regola il fader","Choose what the fader controls"):
                    L.T("Verifica la configurazione","Review your setup");
                instruction.Text=page==0?L.T("Gira una manopola o premi un tasto. Durante la guida MiVol riceve i segnali senza eseguire comandi.","Turn a knob or press a button. MiVol listens without running actions during setup."):
                    page==1?L.T("La scelta vale per i layer A e B. Se vuoi regolarli separatamente, mantieni i controlli attuali e usa Modifica nel mixer.","This applies to both layers. To set them up separately, keep your mappings and use Edit in the mixer."):
                    L.T("Premi F2 per seguire gli eventi MIDI. Con Prova MIDI puoi verificare le assegnazioni senza eseguire azioni.","Use F2 to inspect events. MIDI test lets you check mappings without triggering actions.");
                card.Top=Px(page==2?180:229);card.Height=Px(page==2?126:84);
                status.Top=Px(page==2?187:238);signal.Top=Px(page==2?223:273);
                signal.Height=Px(page==2?80:36);
                RefreshLive();
            }
            public void RefreshLive() {
                var m=desk.midi; var a=desk.audio;
                bool canTest=page==2 && m.Online && Midi.IsMini(m.Status) && desk.mackie && desk.profile.Lights.Enabled;
                if(desk.demo>=0 && (!canTest || desk.uptime.ElapsedMilliseconds>=stopAt)) {desk.demo=-1;desk.SyncLights();}
                ledTest.Visible=canTest;
                ledTest.Text=desk.demo<0?L.T("Prova LED · 4 s","Test LEDs · 4 s"):L.T("Ferma prova","End test");
                status.Width=Px(canTest?415:570);
                if(page==0) {
                    var list=m.Ports.Where(n=>desk.profile.Available(n,-1)).ToArray();
                    if(!input.DroppedDown && (ports==null || !ports.SequenceEqual(list))) {
                        ports=list;input.Items.Clear();input.Items.Add(L.T("Automatico   ·   X-TOUCH MINI","Automatic   ·   X-TOUCH MINI"));
                        input.Items.AddRange(ports);
                        if(selected!="" && !input.Items.Contains(selected))input.Items.Add(selected);
                        input.SelectedIndex=selected==""?0:input.Items.IndexOf(selected);
                    }
                    status.ForeColor=m.Online?Mint:Amber;
                    status.Text=m.Status+(m.Online?(desk.mackie?"    /    MC":desk.standard?"    /    Standard":""):"");
                    signal.Text=last==""?L.T("In attesa di un segnale MIDI…","Waiting for a MIDI event…"):L.T("Ricevuto    /    ","Received    /    ")+last;
                    detail.Text=m.NeedsConfirmation?L.T("Scegli una porta univoca o lascia collegato solo il controller desiderato, poi premi Ricollega.",
                        "Select a unique port or leave only the intended controller connected, then press Reconnect."):!m.Online?L.T("Scegli un ingresso o chiudi le altre app MIDI e riprova. Puoi proseguire anche senza controller.","Select an input or close other MIDI apps and retry. You can continue offline."):
                        Midi.IsMini(m.Status)?L.T("Per anelli e tasti illuminati usa la modalità MC. MiVol riconosce la modalità al primo movimento.","Use MC mode for ring and button lights. MiVol detects the mode when you move a control."):
                        L.T("Scegli «Altro controller» per creare un layout e collegare i controlli in sequenza.","Choose Other controller to build a layout and link controls in order.");
                } else if(page==1) {
                    status.ForeColor=a.FixedVolume || a.MasterName==""?Amber:Mint;
                    status.Text=desk.first?L.T("Ricerca uscita…","Checking output…"):a.MasterName==""?L.T("Nessuna uscita audio","No output device"):
                        a.FixedVolume?L.T("Volume fisso   /   Consigliato Master app","Fixed volume   /   App master recommended"):
                        L.T("Volume regolabile   /   Master Windows","Adjustable output   /   Windows master");
                    signal.Text=a.MasterName;
                    detail.Text=choice==0?"A    /    "+L.Label(desk.profile.Slots[8])+"        B    /    "+L.Label(desk.profile.Slots[41]):
                        choice==2?L.T("Regola le sessioni condivise sull’uscita predefinita. Il mute agisce sull’uscita. All’uscita da MiVol i livelli vengono ripristinati.","Scales shared sessions on the default output. Mute affects the output. Quitting MiVol restores channel levels."):
                        L.T("Il fader agisce sul volume di Windows. Se stai usando Master app, il livello delle app verrà ripristinato.","Adjust Windows output volume. Existing App master attenuation will be removed.");
                } else {
                    status.ForeColor=m.Online?Mint:Amber;
                    status.Text=m.Status+"    /    LED    "+desk.ledCaption;
                    signal.Text="Fader A + B    /    "+fader.Text+"\n"+L.T("Uscita    /    ","Output    /    ")+a.MasterName;
                    detail.Text=canTest && L.QuickAssign?
                        L.T("Tieni premuta una manopola per un secondo per assegnarle l’app in primo piano. Una pressione breve attiva il mute.",
                            "Hold a knob for one second to assign the foreground app. Tap to mute."):
                        L.T("Tab per navigare, Invio per modificare, + e − per il volume. Puoi riaprire questa guida con F1.","Tab to navigate, Enter to edit, + and − for volume. Press F1 to reopen setup.");
                }
            }
            public void Next() {
                if(page<2) {page++;Render();return;}
                var p=desk.profile;
                if(choice!=0 || p.Port!=selected) {
                    if(choice==1 && desk.audio.Software.Gain<1 && MessageBox.Show(this,
                        L.T("Master app è sotto il 100%. Abbassa il volume fisico prima di ripristinare i livelli delle app. Continuare?",
                            "App master is below 100%. Lower your hardware volume before restoring app levels. Continue?"),
                        "MiVol",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                    if(!File.Exists(Profile.PathName) && !desk.defaultsReady) {
                        MessageBox.Show(this,L.T("Verifica app in corso. Riprova tra poco.","Checking local apps. Try again shortly."),"MiVol");return;
                    }
                    var port=p.Port;var a=p.Slots[8].Copy();var b=p.Slots[41].Copy();
                    try {
                        Configure(p,selected,choice);
                        p.Save(Profile.PathName);
                    } catch(Exception e) {
                        p.Port=port;p.Slots[8]=a;p.Slots[41]=b;
                        MessageBox.Show(this,e.Message,"MiVol");return;
                    }
                    if(!desk.Hosted && !p.Bindings.Any(s=>s.Target=="softmaster"))desk.audio.Software.Restore(desk.audio.Channels);
                }
                Dismissed=true; Close();
            }
        }
    }
}
