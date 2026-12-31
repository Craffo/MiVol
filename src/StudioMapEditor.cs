using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class Editor {
        StudioMapScreen picture;
        Button shiftAddress,unlink,apply,selectApps;
        Label explanation,appFieldLabel,modeTip,scope;
        Font studioBody,studioBold,studioTitle,studioSmall;
        float unit;
        string originalCaption,suggestion,captionCode;
        bool hc;
        int U(int n){return (int)Math.Round(n*unit);}
        Color Ink {get{return hc?SystemColors.ControlText:StudioChrome.Ink;}}
        Color Dim {get{return hc?SystemColors.ControlText:StudioChrome.Dim;}}
        Color Paper {get{return hc?SystemColors.Window:Color.FromArgb(245,247,249);}}
        Color TextInk {get{return hc?SystemColors.WindowText:StudioChrome.Ink;}}
        static string T(string it,string en){return L.T(it,en);}
        TControl Put<TControl>(TControl item,int x,int y,int w,int h) where TControl:Control {
            item.TabIndex=Controls.Count;item.SetBounds(U(x),U(y),U(w),U(h));Controls.Add(item);return item;
        }
        Label TitleAt(string name,int x,int y,int w,int h,Font face,bool dim=false){
            return Put(new Label{Text=name,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Font=face,UseMnemonic=false,
                BackColor=Color.Transparent,ForeColor=dim?Dim:Ink},x,y,w,h);
        }
        TextBox Entry(string text,string field,int y,int length) {
            return Put(new TextBox{Text=text,MaxLength=length,BorderStyle=BorderStyle.FixedSingle,
                AccessibleName=field,BackColor=Paper,ForeColor=TextInk,Font=studioBody},384,y,458,30);
        }
        Button KeyAt(string text,int x,int y,int w,int h,bool primary,Action run) {
            Button b=hc?new Button{FlatStyle=FlatStyle.System}:new StudioButton{Dark=primary};
            b.Text=text;b.Font=studioBold;b.Click+=delegate{run();};
            return Put(b,x,y,w,h);
        }
        CheckBox TickAt(string caption,bool value,int x,int y,int w){
            return Put(new CheckBox{Checked=value,BackColor=Color.Transparent,ForeColor=Ink,Font=studioBody,
                Text=caption,AutoEllipsis=true,UseMnemonic=false},x,y,w,30);
        }
        ComboBox PickAt(string caption,int x,int y,int width){
            return Put(new ComboBox{Font=studioBody,BackColor=Paper,ForeColor=TextInk,
                DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=hc?FlatStyle.System:FlatStyle.Flat,
                AccessibleName=caption,DropDownWidth=U(Math.Max(width,465)),MaxDropDownItems=12},x,y,width,32);
        }
        void PrepareShell(float scale,int w,int h) {
            hc=SystemInformation.HighContrast;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent;
            if(scale>0)unit=scale;
            else {
                float dpi;
                using(var canvas=CreateGraphics())dpi=canvas.DpiX/96f;
                var area=Screen.PrimaryScreen.WorkingArea;
                unit=Math.Max(.75f,Math.Min(dpi,Math.Min((area.Width-45f)/w,(area.Height-90f)/h)));
            }
            studioBody=new Font("Segoe UI",15*unit,GraphicsUnit.Pixel);
            studioBold=new Font("Segoe UI Semibold",15*unit,GraphicsUnit.Pixel);
            studioSmall=new Font("Segoe UI",14*unit,GraphicsUnit.Pixel);
            studioTitle=new Font("Segoe UI Semibold",24*unit,GraphicsUnit.Pixel);
            Font=studioBody;ForeColor=Ink;BackColor=hc?SystemColors.Control:StudioChrome.Paper;
            ClientSize=new Size(U(w),U(h));
        }
        string SlotName(int i) {
            if(profile.Custom)return profile.Layout.Items[i].Caption;
            int n=i%33;
            return (n<8?T("Manopola ","Knob ")+(n+1):n==8?"Fader":n<17?T("Pressione ","Press ")+(n-8):T("Tasto ","Button ")+(n-16))+
                "   /   Layer "+(i<33?"A":"B");
        }
        void BuildMapping(Audio audio,float scale) {
            PrepareShell(scale,866,565);SuspendLayout();
            var s=profile.At(index);int pos=index%33;
            dial=profile.Dial(index);link=new StudioLinkChoice(profile,index);
            // LayoutGrid numbers even fresh layouts which have never reached a mixer.
            picture=Put(new StudioMapScreen(profile,index),24,82,324,245);
            Text="MiVol   /   "+SlotName(index);
            captionCode=profile.Custom?SlotName(index).ToUpperInvariant():
                (index<33?"A":"B")+"  /  "+(pos<8?"CH "+(pos+1).ToString("00"):pos==8?"MASTER":pos<17?
                T("PREMI ","PRESS ")+(pos-8).ToString("00"):T("TASTO ","KEY ")+(pos-16).ToString("00"));
            TitleAt(T("Mappa","Map")+"   /   "+SlotName(index),74,11,490,43,studioTitle);
            var device=profile.Custom?profile.Layout.DisplayName:"X-TOUCH MINI";
            if(String.IsNullOrWhiteSpace(device))device=midi.Status;
            TitleAt(device,566,12,276,43,studioBold,true).TextAlign=ContentAlignment.MiddleRight;
            var name=T("Nome sul mixer","Mixer label");
            TitleAt(name,384,76,458,26,studioBold);
            originalCaption=L.Label(s);
            label=Entry(originalCaption,name,106,18);
            string source=dial?T("Sorgente audio","Audio source"):T("Azione alla pressione","Press action");
            TitleAt(source,384,143,458,25,studioBold);
            choices=PickAt(source,384,171,458);
            int choice=FillActions(audio,profile,index,s);
            appFieldLabel=TitleAt("",384,205,458,24,studioSmall,true);
            action=Entry("",T("Applicazioni o scorciatoia","Applications or shortcut"),234,360);
            explanation=TitleAt("",384,201,458,61,studioSmall,true);
            var sound=audio.Names.Keys.Where(k=>k.StartsWith("app:")).Select(k=>k.Substring(4)).ToArray();
            selectApps=KeyAt(T("Scegli app","Choose app"),712,229,130,36,false,delegate{ChooseApps(sound);});
            if(dial) {
                var response=T("Risposta al movimento","Controller response");
                TitleAt(response,384,273,458,25,studioBold);
                modes=PickAt(response,384,302,458);
                modes.Items.AddRange(new[]{T("Aggancio","Pickup"),T("Diretto","Direct"),T("Relativo","Relative")});
                modes.SelectedIndex=s.Mode=="Relative"?2:s.Mode=="Direct"?1:0;
                var rate=T("Passo (%)","Step (%)");
                TitleAt(rate,384,339,110,30,studioBody);
                step=Put(new NumericUpDown{Minimum=1,Maximum=10,Value=s.Step,BackColor=Paper,ForeColor=TextInk,
                    Font=studioBody,TextAlign=HorizontalAlignment.Center,AccessibleName=rate},486,341,76,28);
                reverse=TickAt(T("Inverti direzione","Reverse direction"),s.Reverse,590,339,252);
                modeTip=TitleAt("",384,366,458,49,studioSmall,true);
                modes.SelectedIndexChanged+=delegate{ModeTip();};
                ModeTip();
            }else{
                virtualKeys=TickAt(T("Compatibilità con i tasti virtuali","Virtual key compatibility"),s.VirtualKeys,384,277,458);
                TitleAt(T("Le scorciatoie agiscono sulla finestra in primo piano. Durante la configurazione puoi provare i tasti in sicurezza.",
                    "Shortcuts go to the active window. You can try controls safely during setup."),384,310,458,65,studioSmall,true);
            }
            if(!profile.Custom){
                var caption=dial?T("Anello LED in modalità MC","LED ring in MC mode"):T("Spia LED in modalità MC","Button LED in MC mode");
                TitleAt(caption,384,421,458,25,studioBold);
                lights=PickAt(caption,384,448,458);
                FillLights(profile,index,pos,s);
            } else {
                TitleAt(dial?T("Ingresso MIDI   /   CC o Pitch Bend","MIDI input   /   CC or Pitch Bend"):
                    T("Ingresso MIDI   /   Nota o CC momentaneo","MIDI input   /   Note or momentary CC"),384,423,458,46,studioBold,true);
            }
            learn=KeyAt("MIDI Learn",24,342,171,40,false,ToggleLearn);
            unlink=KeyAt(T("Scollega","Unlink"),204,342,144,40,false,delegate{
                listening=false;link.Observe("");RefreshLink(T("Ingresso scollegato nella bozza.","Input unlinked in draft."));});
            message=TitleAt("",24,389,324,52,studioSmall);
            shiftAddress=KeyAt(T("Sposta qui","Move here"),24,445,324,38,true,MoveAddress);
            scope=TitleAt(draftOnly?T("Le modifiche restano nella bozza del layout.","Changes stay in the layout draft."):
                T("Salva per aggiornare il profilo attivo.","Save to update the active profile."),24,506,517,41,studioSmall,true);
            CancelButton=KeyAt(T("Annulla","Cancel"),578,506,126,40,false,delegate{DialogResult=DialogResult.Cancel;});
            apply=KeyAt(draftOnly?T("Applica","Apply"):T("Salva","Save"),715,506,127,40,true,delegate{Save(this,EventArgs.Empty);});
            AcceptButton=apply;
            choices.SelectedIndexChanged+=delegate{RefreshSource(s);};
            choices.SelectedIndex=choice;
            label.TextChanged+=delegate{PreviewMap();};
            RefreshLink("");
            ResumeLayout(false);
        }
        string CurrentKind {get{return choices.SelectedItem==null?"":((Option)choices.SelectedItem).Id;}}
        string pickedCaption;
        void PauseLearn() {
            if(!listening)return;
            listening=false;
            RefreshLink(T("Ascolto interrotto. Premi MIDI Learn per riprendere.","Listening stopped. Press MIDI Learn to resume."));
        }
        void ChooseApps(string[] sound) {
            PauseLearn();
            var kind=CurrentKind;
            bool many=kind.EndsWith("group:");
            using(var chooser=new AppPicker(many,AppCatalog.Names(pickedTarget??""),sound)) {
                if(chooser.ShowDialog(this)!=DialogResult.OK || chooser.Selection==null)return;
                var apps=chooser.Selection;
                pickedTarget=kind+String.Join(",",apps.Select(x=>x.Key));
                action.Text=String.Join(", ",apps.Select(x=>x.Key));
                string display=many?T("Gruppo ","Group ")+apps.Length:apps[0].Name;
                pickedCaption=dial?display:"Mute "+display;
                SuggestName(pickedCaption);
                PreviewMap();
            }
        }
        void SuggestName(string display){
            if(display==null)return;
            if(label.Text==originalCaption || String.IsNullOrWhiteSpace(label.Text) || label.Text==suggestion)
                label.Text=suggestion=display.Substring(0,Math.Min(18,display.Length));
        }
        string savedShortcut;
        bool shortcutVisible;
        void RefreshSource(Binding s) {
            var kind=CurrentKind;
            bool picker=kind.EndsWith("app:") || kind.EndsWith("group:");
            if(shortcutVisible)savedShortcut=action.Text;
            shortcutVisible=kind=="key:";
            bool field=picker||shortcutVisible;
            if(!picker && kind==s.Target && label.Text==suggestion)label.Text=originalCaption;
            action.ReadOnly=picker;
            action.Width=picker?selectApps.Left-U(10)-action.Left:choices.Width;
            action.Visible=appFieldLabel.Visible=field;
            selectApps.Visible=picker;explanation.Visible=!field;
            if(virtualKeys!=null)virtualKeys.Enabled=kind.StartsWith("key:");
            if(picker) {
                bool hasTarget=pickedTarget!=null && pickedTarget.StartsWith(kind,StringComparison.Ordinal);
                if(hasTarget && pickedTarget==s.Target)SuggestName(originalCaption);
                else SuggestName(hasTarget?pickedCaption:"");
                appFieldLabel.Text=kind.EndsWith("group:")?T("Applicazioni selezionate","Selected applications"):
                    T("Applicazione selezionata","Selected application");
                action.Text=pickedTarget!=null && pickedTarget.StartsWith(kind)?String.Join(", ",AppCatalog.Names(pickedTarget)):"";
            } else if(shortcutVisible) {
                appFieldLabel.Text=T("Combinazione, ad esempio Ctrl+Shift+S","Shortcut, e.g. Ctrl+Shift+S");
                action.Text=savedShortcut??(s.Target.StartsWith("key:")?s.Target.Substring(4):"");
                SuggestName(s.Target=="key:"+action.Text?originalCaption:
                    String.IsNullOrWhiteSpace(action.Text)?T("Scorciatoia","Shortcut"):action.Text);
            } else {
                explanation.Text=kind=="focus"?T("Il comando segue la finestra in primo piano. Per controllare sempre la stessa app scegli Applicazione fissa.",
                    "Follows the active window. For one app regardless of focus, choose Fixed application."):
                    kind=="softmaster"?T("Riduce i livelli delle app sull’uscita predefinita. Esci da MiVol per ripristinarli.",
                    "Scales app levels on the default output. Exit MiVol to restore them."):
                    kind==""?T("Questo controllo rimane libero.","This control stays unassigned."):
                    kind=="master"?T("Controlla il volume dell’uscita predefinita di Windows.","Controls the default Windows output."):
                    kind=="mic"?T("Regola il livello del microfono predefinito.","Controls the default microphone."):
                    kind=="system"?T("Regola solo i suoni di sistema di Windows.","Controls only Windows system sounds."):
                    kind.StartsWith("channel:")?T("Attiva o disattiva il muto sul canale indicato.","Toggles mute on the selected channel."):
                    kind.StartsWith("mute:")?T("Premi una volta per silenziare, di nuovo per riattivare.","Press once to mute and again to unmute."):
                    kind.StartsWith("key:")?kind.Substring(4):choices.Text;
                if(kind!=s.Target) {
                    if(kind=="focus")SuggestName(T("App attiva","Active app"));
                    else if(kind=="master")SuggestName("Windows");
                    else if(kind=="softmaster")SuggestName("Master app");
                    else if(kind=="mic")SuggestName(T("Microfono","Microphone"));
                    else if(kind=="system")SuggestName(T("Sistema","System"));
                    else SuggestName(kind==""?"":choices.Text.Split('·')[0].Trim());
                }else if(label.Text==suggestion)label.Text=originalCaption;
            }
            PreviewMap();
        }
        void ModeTip() {
            bool mcKnob=!profile.Custom && index%33<8;
            step.Enabled=mcKnob || modes.SelectedIndex==2;
            modeTip.Text=mcKnob && modes.SelectedIndex!=2?
                T("In MC ogni scatto usa il passo. La risposta scelta vale in modalità Standard.",
                  "In MC each click uses the step. The selected response applies in Standard mode."):
                modes.SelectedIndex==2?T("Per encoder a scatti. Il passo definisce ogni incremento.","Each encoder step changes the level by this amount."):
                modes.SelectedIndex==1?T("Il volume segue il movimento fin dal primo segnale.","Volume follows the very first movement."):
                T("Raggiungi il volume corrente prima di iniziare a regolarlo.","Match the current volume before adjusting it.");
        }
        void PreviewMap() {
            string target=CurrentKind;
            if(pickedTarget!=null && target!="" && pickedTarget.StartsWith(target))target=pickedTarget;
            int number=profile.Custom?profile.Layout.Items[index].Number:index%33+1;
            var accent=link.Conflict>=0?Color.FromArgb(255,154,146):listening?Color.FromArgb(255,198,116):StudioPanel.TargetTint(target,number);
            string wire=String.IsNullOrWhiteSpace(link.Preview)?T("Scollegato","Unlinked"):link.Preview.Replace(":"," · ");
            string text=String.IsNullOrWhiteSpace(label.Text)?T("Senza nome","Untitled"):label.Text;
            picture.UpdateDisplay(text,wire,listening?T("IN ASCOLTO","LISTENING"):link.Conflict>=0?T("GIÀ IN USO","IN USE"):captionCode,accent);
        }
        void RefreshLink(string status) {
            bool conflict=link.Conflict>=0;
            apply.Enabled=!listening && !conflict;
            unlink.Enabled=!listening && !conflict && link.Input!="";
            shiftAddress.Visible=conflict;
            if(!hc)((StudioButton)learn).Dark=listening;
            learn.Text=conflict?T("Riprova","Try again"):listening?T("Ferma ascolto","Stop listening"):"MIDI Learn";
            if(conflict){
                string owner=profile.LabelAt(link.Conflict);
                status=T("Segnale già usato da ","Already in use by ")+SlotName(link.Conflict)+
                    (String.IsNullOrWhiteSpace(owner)?"":" · "+owner)+".";
            }
            if(status=="" && link.TransferredFrom>=0)
                status=T("Alla conferma si scollega ","Confirming will unlink ")+SlotName(link.TransferredFrom)+".";
            message.Text=status!=""?status:T("Usa MIDI Learn per collegare un altro comando.","Use MIDI Learn to bind a different control.");
            message.ForeColor=hc?Ink:conflict?StudioChrome.Error:listening?StudioChrome.Green:Dim;
            PreviewMap();
        }
        void ToggleLearn(){
            link.DiscardCandidate();
            listening=!listening;
            RefreshLink(!listening?"":!midi.Online?T("In attesa di un ingresso MIDI…","Waiting for a MIDI input…"):
                dial?T("Muovi il controllo da collegare.","Move the control to link."):T("Premi il tasto da collegare.","Press the button to link."));
        }
        void MoveAddress(){
            if(!link.AcceptMove()) {
                link.DiscardCandidate();RefreshLink(T("Ingressi cambiati. Riprova.","Mappings changed. Try again."));return;
            }
            RefreshLink(T("Alla conferma si scollega ","Confirming will unlink ")+SlotName(link.TransferredFrom)+".");
        }
        public void Learn(Packet packet) {
            if(!listening || packet==null || String.IsNullOrEmpty(packet.Input) ||
                (profile.Custom?!profile.Layout.Items[index].Accepts(packet.Input):dial&&!packet.Input.StartsWith("CC:")) ||
                (!dial && !packet.Press))return;
            link.Observe(packet.Input);listening=false;
            RefreshLink(T("Segnale riconosciuto. Conferma per usarlo.","Signal detected. Confirm to use it."));
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            if(studioBody==null || hc || ClientSize.Width<=0 || ClientSize.Height<=0){base.OnPaintBackground(e);return;}
            var g=e.Graphics;
            using(var metal=new LinearGradientBrush(ClientRectangle,Color.FromArgb(230,233,235),Color.FromArgb(193,199,205),35f))
                g.FillRectangle(metal,ClientRectangle);
            using(var pen=new Pen(Color.FromArgb(58,36,45,54))){
                foreach(int row in new[]{65,489}){
                    g.DrawLine(pen,U(24),U(row),U(842),U(row));
                    g.DrawLine(Pens.WhiteSmoke,U(24),U(row)+1,U(842),U(row)+1);
                }
                g.DrawLine(pen,U(366),U(83),U(366),U(472));
                g.DrawLine(Pens.WhiteSmoke,U(366)+1,U(83),U(366)+1,U(472));
            }
            var saved=g.Save();g.ScaleTransform(unit,unit);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var paint=new SolidBrush(StudioChrome.Ink))for(int i=0;i<5;i++){
                int x=28+i*7,y=22+(i==1?-7:i==3?8:i==4?-3:0);
                g.FillPolygon(paint,new[]{new Point(x,y),new Point(x+5,y),new Point(x,y+21),new Point(x-5,y+21)});
            }
            g.Restore(saved);
        }
        protected override void Dispose(bool disposing) {
            if(disposing&&!IsDisposed&&studioBody!=null) {
                studioBody.Dispose();studioBold.Dispose();studioSmall.Dispose();studioTitle.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
