using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed class Editor : Form {
        readonly Profile profile;
        readonly int index;
        readonly Midi midi;
        TextBox label, action;
        ComboBox choices, modes, ports,lights;
        NumericUpDown step;
        CheckBox reverse,virtualKeys;
        Label message, address;
        CheckBox startup;
        Button learn;
        bool listening, dial, checkingImport;
        string pickedTarget;
        public bool Loaded,ExitRequested;
        Profile imported;
        string input;
        readonly Color mint=Color.FromArgb(98,236,194), panel=Color.FromArgb(41,47,56);
        class Option {
            public string Caption,Id;
            public override string ToString() { return Caption; }
        }
        T Place<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h); c.ForeColor=ForeColor; Controls.Add(c); return c;
        }
        Label Caption(string text,int y) {
            return Place(new Label {Text=text,TextAlign=ContentAlignment.MiddleLeft},26,y,438,26);
        }
        TextBox Field(string text,int y) {
            return Place(new TextBox {Text=text,BackColor=panel,BorderStyle=BorderStyle.FixedSingle,MaxLength=80},26,y,438,30);
        }
        ComboBox List(int y) {
            var list=Place(new ComboBox {BackColor=panel,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,
                DropDownWidth=550,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=24},26,y,438,30);
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0) return;
                bool selected=(e.State & DrawItemState.Selected)!=0 && (e.State & DrawItemState.ComboBoxEdit)==0;
                using(var brush=new SolidBrush(selected?mint:panel)) e.Graphics.FillRectangle(brush,e.Bounds);
                var bounds=Rectangle.Inflate(e.Bounds,-4,0);
                TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),e.Font,bounds,selected?BackColor:ForeColor,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
            };
            return list;
        }
        Button Btn(string title,int x,int y,int w,EventHandler click) {
            var b=Place(new Button {Text=title,FlatStyle=FlatStyle.Flat,BackColor=panel,Cursor=Cursors.Hand},x,y,w,36);
            b.FlatAppearance.BorderSize=0; b.Click+=click; return b;
        }
        void Add(string caption,string id) { choices.Items.Add(new Option {Caption=caption,Id=id}); }
        readonly bool draftOnly;
        public Editor(Profile p,int slot,Audio a,Midi m,Action<IWin32Window> overlay=null,bool draft=false) {
            draftOnly=draft;
            profile=p; index=slot; midi=m;
            Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(22,25,30); ForeColor=Color.WhiteSmoke;
            FormBorderStyle=FormBorderStyle.FixedDialog; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent; AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            int bottom=index<0?464:530;
            ClientSize=new Size(490,bottom+66);
            if(index<0) {
                Text=L.T("MiVol   /   Impostazioni","MiVol   /   Settings");
                Caption(L.T("Ingresso MIDI","MIDI input"),16); ports=List(46);
                ports.Items.Add(p.Custom?L.T("Seleziona ingresso MIDI","Select MIDI input"):L.T("Automatico   ·   X-TOUCH MINI","Automatic   ·   X-TOUCH MINI"));
                ports.Items.AddRange(m.Ports.Where(n=>p.Available(n,-1)).ToArray());
                if(p.CurrentPort!="" && !ports.Items.Contains(p.CurrentPort)) ports.Items.Add(p.CurrentPort);
                ports.SelectedIndex=p.CurrentPort==""?0:ports.Items.IndexOf(p.CurrentPort);
                startup=Place(new CheckBox {Text=L.T("Avvia con Windows in background","Start in the background with Windows")},26,89,438,31);
                try { startup.Checked=Startup.Enabled; }
                catch(Exception) { startup.Enabled=false; startup.Text=L.T("Avvio automatico non disponibile","Startup unavailable"); }
                Caption(L.T("Con × il mixer resta attivo in background.","Closing with × keeps the mixer running."),133);
                Caption(L.T("Riaprilo dall’icona vicino all’orologio o da MiVol.exe.","Reopen it from the tray icon or MiVol.exe."),158);
                Caption(p.Custom?L.T("Layout personalizzato   ·   MIDI Learn","Custom layout   ·   MIDI Learn"):L.T("X-TOUCH MINI   ·   Standard o Mackie Control (MC)","X-TOUCH MINI   ·   Standard or Mackie Control (MC)"),198).ForeColor=mint;
                Caption(L.T("Usa Layout (F3) per disporre i controlli.","Use Layout (F3) to arrange controls."),222);
                Caption(L.T("Profili   ·   Salva o ripristina le tue assegnazioni e luci","Profiles   ·   Back up or restore mappings and lights"),258).ForeColor=mint;
                Btn(L.T("Esporta profilo","Export profile"),26,295,205,Export);
                Btn(L.T("Carica profilo","Load profile"),243,295,221,Import);
                Btn(L.T("Indicatore volume   ·   Schermo e posizione","Volume overlay   ·   Display and position"),26,347,438,delegate { if(overlay!=null)overlay(this); });
                message=Caption(m.Status,393); message.Height=60;
            } else {
                int pos=index%33;
                dial=p.Dial(slot);
                Text=p.Custom?"MiVol   /   "+p.Layout.Items[index].Caption:"MiVol   /   Layer "+(slot<33?"A":"B")+"   /   "+(pos<8?L.T("Manopola ","Knob ")+(pos+1):pos==8?"Fader":pos<17?L.T("Pressione ","Knob press ")+(pos-8):L.T("Tasto ","Button ")+(pos-16));
                Binding s=p.At(index); input=s.Input;
                Caption(L.T("Nome sul mixer","Mixer label"),13); label=Field(L.Label(s),42); label.MaxLength=18;
                Caption(dial?L.T("Sorgente audio","Audio source"):L.T("Azione alla pressione","Press action"),80); choices=List(109);
                if(dial) {
                    Add(a.FixedVolume?L.T("Uscita Windows   ·   volume fisso","Windows output   ·   fixed volume"):L.T("Uscita predefinita","Default output"),"master");
                    Add(L.T("Master software   ·   app sull’uscita predefinita","Software master   ·   apps on default output"),"softmaster"); Add(L.T("Microfono predefinito","Default microphone"),"mic"); Add(L.T("App in primo piano","Foreground app"),"focus");
                    Add(L.T("Suoni di Windows","System sounds"),"system"); Add(L.T("Applicazione","Application"),"app:");
                    Add(L.T("Gruppo di app","App group"),"group:");
                    foreach(var name in a.Names.Where(pair=>!pair.Key.StartsWith("app:")).OrderBy(x=>x.Value)) Add(name.Value,name.Key);
                    Add(L.T("Nessuna sorgente","No source"),"");
                } else {
                    if(!p.Custom)for(int i=0;i<8;i++) Add("Mute "+(i+1)+"   ·   "+L.Label(p.Slots[slot/33*33+i]),"channel:"+i);
                    Add(L.T("Scorciatoia da tastiera","Keyboard shortcut"),"key:"); Add(L.T("Mute microfono","Mute microphone"),"mute:mic"); Add(L.T("Mute uscita","Mute output"),"mute:master");
                    Add(L.T("Mute applicazione","Mute app"),"mute:app:"); Add(L.T("Mute gruppo di app","Mute group"),"mute:group:");
                    Add(L.T("Play / Pausa","Play / Pause"),"key:MediaPlayPause"); Add(L.T("Traccia precedente","Previous track"),"key:MediaPreviousTrack");
                    Add(L.T("Traccia successiva","Next track"),"key:MediaNextTrack");
                    Add(L.T("Cattura schermo","Screen snip"),"sys:capture"); Add(L.T("Apri cartella utente","Open home folder"),"sys:folder");
                    Add(L.T("Riduci e ripristina le finestre","Minimize and restore windows"),"sys:desktop"); Add(L.T("App precedente (Alt+Tab)","Previous app (Alt+Tab)"),"sys:previous");
                    Add(L.T("Nessuna azione","No action"),"");
                }
                string id=s.Target;
                int selected=-1;
                for(int i=0;i<choices.Items.Count;i++) if(((Option)choices.Items[i]).Id==id) selected=i;
                string[] initial=AppCatalog.Names(id);
                if(initial.Length>0) {
                    pickedTarget=id;
                    string kind=id.Substring(0,id.LastIndexOf(':')+1);
                    selected=choices.Items.IndexOf(choices.Items.Cast<Option>().FirstOrDefault(x=>x.Id==kind));
                }
                if(selected==-1 && !dial && id.StartsWith("key:"))
                    selected=choices.Items.IndexOf(choices.Items.Cast<Option>().First(x=>x.Id=="key:"));
                if(selected==-1) { Add(s.Name+"   ·   "+id,id); selected=choices.Items.Count-1; }
                var hint=Caption("",148);
                action=Field("",177); action.MaxLength=360;
                var sound=a.Names.Keys.Where(k=>k.StartsWith("app:")).Select(k=>k.Substring(4)).ToArray();
                string suggestion=null;
                var pick=Btn(L.T("Scegli app","Choose app"),339,172,125,delegate {
                    string kind=((Option)choices.SelectedItem).Id;
                    bool multiple=kind.EndsWith("group:");
                    using(var chooser=new AppPicker(multiple,AppCatalog.Names(pickedTarget??""),sound)) {
                        if(chooser.ShowDialog(this)!=DialogResult.OK)return;
                        var apps=chooser.Selection;
                        var names=String.Join(",",apps.Select(x=>x.Key));
                        pickedTarget=kind+names; action.Text=names;
                        if(label.Text==L.Label(s) || String.IsNullOrWhiteSpace(label.Text) || label.Text==suggestion) {
                            string display=multiple?L.T("Gruppo ","Group ")+apps.Length:apps[0].Name;
                            if(!dial)display="Mute "+display;
                            label.Text=suggestion=display.Substring(0,Math.Min(18,display.Length));
                        }
                    }
                });
                choices.SelectedIndexChanged+=delegate {
                    string kind=((Option)choices.SelectedItem).Id;
                    bool picker=kind.EndsWith("app:") || kind.EndsWith("group:");
                    pick.Visible=picker;
                    action.Width=picker?302:438;
                    action.ReadOnly=picker;
                    action.Enabled=picker || kind=="key:";
                    hint.Text=picker?L.T("App sul PC   ·   Cerca per nome o eseguibile","Local apps   ·   Search by name or executable"):dial?L.T("Sorgente selezionata","Selected source"):L.T("Combinazione, es. Ctrl+Shift+S o Win+E","Shortcut, e.g. Ctrl+Shift+S or Win+E");
                    if(picker)action.Text=pickedTarget!=null && pickedTarget.StartsWith(kind)?String.Join(", ",AppCatalog.Names(pickedTarget)):"";
                    else if(kind=="key:")action.Text=id.StartsWith("key:")?id.Substring(4):"";
                    else action.Text=kind.StartsWith("key:")?kind.Substring(4):choices.Text;
                    if(kind=="softmaster") {
                        hint.Text=L.T("Riduce le sessioni condivise. Il mute usa l’uscita.","Scales shared sessions. Mute uses the output.");
                        action.Text=L.T("Esci da MiVol per ripristinare i livelli dei canali.","Exit MiVol to restore channel levels.");
                    }
                };
                choices.SelectedIndex=selected;
                if(dial) {
                    Caption((p.Custom?p.Layout.Items[index].Kind=="Fader":pos==8)?L.T("Risposta del fader","Fader response"):L.T("Risposta della manopola","Knob response"),217); modes=List(246);
                    modes.Items.AddRange(new[]{L.T("Aggancio   ·   raggiungi il volume attuale","Pickup   ·   match the current volume"),L.T("Diretto   ·   il volume segue subito la posizione","Direct   ·   volume follows position immediately"),L.T("Relativo   ·   1 aumenta, 127 diminuisce","Relative   ·   1 up, 127 down")});
                    modes.SelectedIndex=s.Mode=="Relative"?2:s.Mode=="Direct"?1:0;
                } else {
                    Caption(L.T("Le scorciatoie locali agiscono sulla finestra attiva.","Local shortcuts go to the active window."),225);
                    Caption(L.T("I comandi di sistema funzionano anche dal mixer.","System actions also work from the mixer."),250);
                    virtualKeys=Place(new CheckBox {Text=L.T("Compatibilità   ·   usa tasti virtuali","Compatibility   ·   use virtual keys"),Checked=s.VirtualKeys},26,282,434,28);
                    virtualKeys.Enabled=id.StartsWith("key:");
                    choices.SelectedIndexChanged+=delegate { virtualKeys.Enabled=((Option)choices.SelectedItem).Id.StartsWith("key:"); };
                }
                if(dial) {
                    Caption(L.T("Passo relativo (%)","Relative step (%)"),284).Width=147;
                    step=Place(new NumericUpDown { Minimum=1,Maximum=10,Value=s.Step,BackColor=panel },174,285,58,26);
                    reverse=Place(new CheckBox {Text=L.T("Inverti direzione","Reverse direction"),Checked=s.Reverse},256,284,208,27);
                }
                if(p.Custom) {
                    Caption(dial?L.T("Ingresso MIDI   ·   CC o Pitch Bend","MIDI input   ·   CC or Pitch Bend"):
                        L.T("Ingresso MIDI   ·   Nota o CC","MIDI input   ·   Note or CC"),332).ForeColor=mint;
                } else {
                    Caption(dial?L.T("Anello LED in modalità MC","LED ring in MC mode"):L.T("Spia LED in modalità MC","Button LED in MC mode"),318);
                    lights=List(346);
                    if(dial) lights.Items.AddRange(new[]{L.T("Stile globale","Global style"),L.T("Barra di volume","Volume bar"),L.T("Punto singolo","Single dot"),L.T("Spento","Off")});
                    else {
                        lights.Items.AddRange(new[]{L.T("Automatico   ·   segue l’azione mute","Automatic   ·   follow mute action"),L.T("Spento, anche negli effetti","Off, even during effects")});
                        for(int i=0;i<9;i++) lights.Items.Add("Mute "+(i==8?"fader":(i+1).ToString())+"   ·   "+L.Label(p.Slots[slot/33*33+i]));
                        lights.Items.AddRange(new[]{L.T("Mute microfono predefinito","Default microphone mute"),L.T("Mute uscita predefinita","Default output mute")});
                    }
                    lights.SelectedIndex=dial?s.Ring:s.Lamp;
                    lights.Enabled=pos<8 || pos>=17;
                }
                address=Caption("",386); ShowInput();
                learn=Btn("MIDI Learn",26,417,159,delegate {
                    listening=!listening;
                    learn.Text=listening?L.T("Annulla ascolto","Stop listening"):"MIDI Learn";
                    message.Text=listening?(midi.Online?L.T("Muovi o premi un controllo MIDI…","Move or press a MIDI control…"):L.T("In attesa di un ingresso MIDI…","Waiting for MIDI input…")):"";
                });
                Btn(L.T("Scollega","Unlink"),195,417,136,delegate { input=""; listening=false; ShowInput(); learn.Text="MIDI Learn"; message.Text=""; });
                message=Caption("",459); message.Height=64;
            }
            message.ForeColor=mint;
            if(index<0) Btn(L.T("Esci da MiVol","Exit MiVol"),26,bottom,150,delegate { ExitRequested=true; DialogResult=DialogResult.Cancel; });
            var cancel=Btn(L.T("Annulla","Cancel"),212,bottom,116,delegate { DialogResult=DialogResult.Cancel; });
            var save=Btn(L.T("Salva","Save"),340,bottom,124,Save);
            save.BackColor=mint; save.ForeColor=BackColor;
            CancelButton=cancel; AcceptButton=save;
        }
        void ShowInput() { address.Text="MIDI    /    "+(input==""?L.T("Non assegnato","Unmapped"):input.Replace(":","   ·   ")); }
        public void Learn(Packet packet) {
            if(!listening || (profile.Custom?!profile.Layout.Items[index].Accepts(packet.Input):dial && !packet.Input.StartsWith("CC:")) || (!dial && !packet.Press)) return;
            input=packet.Input; ShowInput(); listening=false; learn.Text="MIDI Learn";
            int duplicate=profile.Match(input);
            message.Text=duplicate>=0 && duplicate!=index?L.T("Salvando, questo controllo verrà spostato da ","Saving will move this control from ")+profile.LabelAt(duplicate)+".":L.T("Controllo riconosciuto. Salva per confermare.","Control detected. Save to confirm.");
        }
        void Export(object sender,EventArgs args) {
            using(var dlg=new SaveFileDialog { Filter=L.T("Profili MiVol (*.json)|*.json","MiVol profiles (*.json)|*.json"),FileName="MiVol.json",DefaultExt="json" }) {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try { profile.Save(dlg.FileName); message.Text=L.T("Profilo corrente esportato.","Current profile exported."); }
                catch(Exception e) { message.Text=e.Message; }
            }
        }
        void Import(object sender,EventArgs args) {
            using(var dlg=new OpenFileDialog { Filter=L.T("Profili MiVol (*.json)|*.json","MiVol profiles (*.json)|*.json"),CheckFileExists=true }) {
                if(checkingImport || dlg.ShowDialog(this)!=DialogResult.OK)return;
                try {
                    imported=Profile.Load(dlg.FileName);
                    ports.Items.Clear();
                    ports.Items.Add(imported.Custom?L.T("Seleziona ingresso MIDI","Select MIDI input"):L.T("Automatico   ·   X-TOUCH MINI","Automatic   ·   X-TOUCH MINI"));
                    ports.Items.AddRange(midi.Ports.Where(n=>imported.Available(n,-1)).ToArray());
                    if(imported.CurrentPort!="" && !ports.Items.Contains(imported.CurrentPort)) ports.Items.Add(imported.CurrentPort);
                    ports.SelectedIndex=imported.CurrentPort==""?0:ports.Items.IndexOf(imported.CurrentPort);
                    checkingImport=true; message.Text=L.T("Controllo delle app su questo PC…","Checking apps on this PC…");
                    AppCatalog.Scan(new string[0],delegate(AppCatalog found) {
                        try { BeginInvoke(new Action(delegate {
                            if(IsDisposed)return;
                            checkingImport=false;
                            if(!found.Items.Any()) { imported=null; message.Text=L.T("Elenco app non disponibile. Riprova.","App list unavailable. Try again."); return; }
                            int missing=found.RemoveUnavailable(imported);
                            message.Text=(missing==0?"":missing+L.T(" assegnazioni o regole per app assenti escluse. "," unavailable app mappings or rules excluded. "))+L.T("Salva per importare in Prova MIDI.","Save to import in MIDI test.");
                        })); }catch(InvalidOperationException) {}
                    });
                } catch(Exception e) { imported=null; message.Text=e.Message; }
            }
        }
        void Save(object sender,EventArgs args) {
            if(checkingImport)return;
            string port=profile.Port;
            int version=profile.Version;
            var oldLayout=profile.Layout==null?null:profile.Layout.Copy();
            var oldLights=profile.Lights;var oldAdditional=profile.Additional;
            var snapshot=profile.Slots.Select(s=>s.Copy()).ToArray();
            try {
                if(index<0) {
                    if(imported!=null) { profile.Additional=imported.Additional;profile.Port=imported.Port;profile.Layout=imported.Layout;profile.Version=imported.Version; profile.Lights=imported.Lights; profile.Slots=imported.Slots; }
                    profile.CurrentPort=ports.SelectedIndex==0?"":ports.Text;
                } else {
                    string target=((Option)choices.SelectedItem).Id;
                    string value=action.Text.Trim();
                    if(target=="softmaster" && target!=profile.At(index).Target && label.Text==L.Label(profile.At(index))) label.Text="Master app";
                    if(target=="key:") {
                        if(Hotkey.Parse(value)==null) { message.Text=L.T("Combinazione non valida. Prova Ctrl+Alt+M.","Invalid shortcut. Try Ctrl+Alt+M."); return; }
                        target+=value;
                    } else if(target.EndsWith("app:") || target.EndsWith("group:")) {
                        if(pickedTarget==null || !pickedTarget.StartsWith(target) || AppCatalog.Names(pickedTarget).Any(String.IsNullOrWhiteSpace)) {
                            message.Text=L.T("Premi Scegli app e seleziona un’app del PC.","Click Choose app and select a local app."); return;
                        }
                        target=pickedTarget;
                    }
                    int other=profile.Match(input);
                    if(other>=0 && other!=index) profile.At(other).Input="";
                    profile.Assign(index,new Binding { Name=label.Text==L.Label(profile.At(index)) && target==profile.At(index).Target?profile.At(index).Name:label.Text.Trim()==""?choices.Text:label.Text.Trim(),
                        Ring=!profile.Custom && dial?lights.SelectedIndex:0,Lamp=!profile.Custom && !dial?lights.SelectedIndex:0,Step=dial?(int)step.Value:1,Reverse=dial && reverse.Checked,
                        VirtualKeys=!dial && virtualKeys.Checked,
                        Target=target,Input=input,Mode=!dial||modes.SelectedIndex==0?"Pickup":modes.SelectedIndex==1?"Direct":"Relative" });
                }
                if(index<0 && startup.Enabled && startup.Checked!=Startup.Enabled) Startup.Enabled=startup.Checked;
                if(draftOnly)profile.Validate();
                else if(index>=0 || imported!=null || (oldLayout!=null && oldLayout.Enabled?oldLayout.Port:port)!=profile.CurrentPort) profile.Save(Profile.PathName);
                Loaded=imported!=null;
                DialogResult=DialogResult.OK;
            } catch(Exception e) { profile.Additional=oldAdditional;profile.Layout=oldLayout;profile.Version=version;profile.Port=port; profile.Lights=oldLights; profile.Slots=snapshot; message.Text=e.Message; }
        }
    }
}
