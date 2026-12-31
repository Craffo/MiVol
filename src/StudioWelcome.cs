using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        void ChooseController() {
            if(inDialog)return;
            if(!monitor)SetMonitor(true);
            if(!monitor || linkFailed)return;
            ControlLayout proposed=null;string miniPort=null;
            inDialog=true;ResetInput();
            try {
                using(var picker=new ControllerPicker(this)) {
                    if(picker.ShowDialog(this)!=DialogResult.OK)return;
                    proposed=picker.Draft;miniPort=picker.MiniPort;
                }
            } finally {inDialog=false;}
            if(proposed!=null)OpenLayout(proposed);
            else if(miniPort!=null)OpenGuide(miniPort);
        }
        sealed class ControllerPicker:StudioToolWindow {
            enum Surface { Five, Blank, Mini, Catalog }
            readonly ControllerLibrary library;
            readonly ComboBox input;
            readonly Button language,five,empty,mini,model,go,later;
            readonly Label connection,tip,footer,inputName,choose;
            readonly bool preview;
            string[] devices;
            string requested;
            StudioStart found;
            StudioMapScreen picture;
            Surface method;
            public ControlLayout Draft;
            public string MiniPort;

            internal ControllerPicker(Desk d,float previewScale=0,ControllerLibrary catalog=null):base(d,820,486,350,previewScale) {
                preview=previewScale>0;library=catalog??new ControllerLibrary();
                inputName=Note("",378,83,417,26,1,true);
                input=Options("",378,113,417);
                input.SelectionChangeCommitted+=delegate{
                    chosen=false;requested=input.SelectedIndex<=0?"":(string)input.SelectedItem;
                    Scan(true);
                };
                connection=Note("",378,143,417,53);
                choose=Note("",378,202,417,27,1,true);
                five=Key("",378,235,202,43,delegate{chosen=true;SelectSurface(Surface.Five);});
                empty=Key("",590,235,205,43,delegate{chosen=true;SelectSurface(Surface.Blank);});
                mini=Key("X-TOUCH MINI",378,286,202,43,delegate{chosen=true;SelectSurface(Surface.Mini);});
                model=Key("",590,286,205,43,delegate{chosen=true;SelectSurface(Surface.Catalog);});
                tip=Note("",26,337,768,61,0,true);
                footer=Note("",25,426,407,42,1,true);
                later=Key("",441,426,132,42,delegate{DialogResult=DialogResult.Cancel;});
                go=Key("",583,426,212,42,Continue,true);
                headingLabel.Width=Px(478);
                Key("Feedback",571,15,142,36,delegate{
                    if(!preview)using(var form=new ContributionWindow(d,null,false,-1,ReportModel(found.Port)))form.ShowDialog(this);
                });
                language=Key("",722,15,73,36,delegate{
                    if(preview)L.English=!L.English;else d.SwitchLanguage();
                    var old=method;Render();if(old!=Surface.Catalog || found.Template!=null)SelectSurface(old);
                });
                CancelButton=later;AcceptButton=go;
                Render();
                if(!preview){pulse.Tick+=delegate{Scan(false);};pulse.Start();}
            }
            void Render(){
                Text="MiVol   /   "+T("Primo avvio","First run");
                headingLabel.Text=T("Scegli il controller","Choose your controller");
                language.Text=T("EN","IT");language.AccessibleName=T("English","Italiano");
                input.AccessibleName=inputName.Text=T("01    INGRESSO MIDI","01    MIDI INPUT");
                choose.Text=T("02    DISPOSIZIONE INIZIALE","02    STARTING LAYOUT");
                later.Text=T("Più tardi","Later");
                footer.Text=T("PROVA MIDI    /    Azioni sospese   ·   F1 per riprendere","MIDI TEST    /    Actions paused   ·   F1 to resume");
                five.Text=T("5 fader + 3 tasti","5 faders + 3 buttons");
                empty.Text=T("Griglia vuota","Empty grid");
                model.Text=T("Dalla libreria","From library");
                Scan(true);
            }
            internal void Scan(bool force) {
                var names=desk.midi.Ports??new string[0];
                if(!force && (input.DroppedDown || (devices!=null && devices.SequenceEqual(names))))return;
                var previous=found;
                devices=(string[])names.Clone();
                found=StudioStart.Resolve(desk.profile,devices,library,requested);
                // Keep the intended device even if it disappears between polls.
                if(found.Port!="")requested=found.Port;
                input.BeginUpdate();
                try{
                    input.Items.Clear();
                    input.Items.Add(T("Senza controller   ·   Lavora offline","No controller   ·   Work offline"));
                    input.Items.AddRange(found.Ports);
                    input.SelectedIndex=found.Port==""?0:input.Items.IndexOf(found.Port);
                } finally{input.EndUpdate();}
                bool offline=found.Port=="";
                connection.ForeColor=offline && found.Kind!=StudioStart.Route.None?Attention:Good;
                switch(found.Kind){
                    case StudioStart.Route.Mini:connection.Text=T("X-TOUCH MINI riconosciuto. Puoi usare i layer A e B.","X-TOUCH MINI detected. Layers A and B are available.");break;
                    case StudioStart.Route.Library:connection.Text=T("In libreria   /   ","Library   /   ")+found.Template.Title;break;
                    case StudioStart.Route.Generic:connection.Text=T("Porta disponibile. Scegli un esempio oppure disegna il controller da zero.",
                        "Port available. Start with a preset or design your own controller.");break;
                    case StudioStart.Route.Choose:connection.Text=requested==""?T("Potrai collegare l’ingresso in seguito con F3.","Connect an input later with F3."):
                        T("Ci sono più ingressi. Scegli quello da configurare.","Multiple inputs are available. Choose the one to set up.");break;
                    case StudioStart.Route.Ambiguous:connection.Text=offline?
                        T("Due ingressi hanno lo stesso nome. Lascia collegato solo quello da configurare.","Two inputs share a name. Connect just the one you want to configure."):
                        T("Più modelli compatibili. Scegli il modello in Libreria dall’editor.","Multiple matches. Choose your model in the editor’s Library.");break;
                    case StudioStart.Route.Busy:connection.Text=T("Ingresso già assegnato. Puoi gestirlo con F4.","Input already assigned. Manage your controllers with F4.");break;
                    case StudioStart.Route.Missing:connection.Text=T("Ingresso scollegato. Ricollegalo o scegli un’altra porta.","Input disconnected. Reconnect it or select another port.");break;
                    default:connection.ForeColor=LightText;connection.Text=T("Nessuna porta rilevata. Puoi già disporre i comandi e collegarli in seguito.","No ports detected. Arrange your controls now and connect them later.");break;
                }
                model.Visible=found.Template!=null;
                bool keep=!force && previous!=null && (previous.Port==found.Port || offline || previous.Port=="");
                var preferred=found.Template!=null?Surface.Catalog:found.Kind==StudioStart.Route.Mini?Surface.Mini:Surface.Five;
                if(keep && method!=Surface.Catalog && (previous.Port!="" || offline || chosen))preferred=method;
                SelectSurface(preferred);
            }
            bool chosen;
            void SelectSurface(Surface value){
                if(value==Surface.Catalog && found.Template==null)return;
                method=value;
                foreach(var button in new[]{five,empty,mini,model}) {
                    bool selected=button==(value==Surface.Mini?mini:value==Surface.Five?five:value==Surface.Catalog?model:empty);
                    if(!high)((StudioButton)button).Dark=selected;
                    button.AccessibleName=button.Text+(selected?T(" · selezionato"," · selected"):"");
                    if(high)button.Font=selected?headingLabel.Font:Font;
                }
                var surface=BuildDraft();
                var sample=new Profile{Layout=surface};
                string name=value==Surface.Mini?"X-TOUCH MINI":value==Surface.Catalog?found.Template.Model:
                    value==Surface.Blank?empty.Text:five.Text;
                string detail=value==Surface.Mini?"LAYER A / B":value==Surface.Catalog?T("LIBRERIA","LIBRARY"):
                    value==Surface.Blank?T("PERSONALE","CUSTOM"):T("ESEMPIO","PRESET");
                if(picture!=null){Controls.Remove(picture);picture.Dispose();}
                picture=Put(new StudioMapScreen(sample,-1),24,86,324,245);
                picture.UpdateDisplay(name,detail,T("ANTEPRIMA","PREVIEW"),Color.FromArgb(158,211,255));
                tip.Text=value==Surface.Mini?T("Due layer, otto manopole e un fader. Nella guida puoi verificare il segnale e scegliere cosa regola il fader.",
                    "Two layers, eight knobs and one fader. Check the signal and choose what the fader controls in setup."):
                    value==Surface.Blank?T("Aggiungi fader, manopole e tasti nella stessa posizione che hanno sul controller. Poi collegali con MIDI Learn.",
                    "Place faders, knobs and buttons where they are on the device. Then connect them with MIDI Learn."):
                    value==Surface.Catalog?T("Apri una copia del modello. Controlla che la disposizione e i segnali corrispondano al tuo dispositivo.",
                    "Open a copy of this template. Check that the layout and MIDI signals match your device."):
                    T("Il 5+3 è un punto di partenza modificabile. I controlli sono liberi. Con MIDI Learn basta muoverli uno alla volta.",
                    "The 5+3 is an editable example. Controls start unassigned. Move them one at a time with MIDI Learn.");
                if(value==Surface.Mini && found.Port=="") {
                    tip.Text=T("Il Mini usa il collegamento automatico. Se è collegato un solo X-TOUCH MINI, la guida lo ascolta in Prova MIDI.",
                        "The Mini uses automatic detection. If one X-TOUCH MINI is connected, setup listens to it in MIDI test.");
                }
                go.Text=value==Surface.Mini?(found.Port==""?T("Mini automatico","Automatic Mini"):T("Configura il Mini","Set up Mini")):found.Port==""?T("Crea offline","Create offline"):
                    value==Surface.Catalog?T("Apri modello","Open template"):T("Apri il layout","Open layout");
            }
            internal ControlLayout BuildDraft() {
                if(method==Surface.Mini)return null;
                if(method==Surface.Catalog)return found.Template.ApplyTo(found.Port);
                bool blank=method==Surface.Blank;
                var d=blank?ControlLayout.Create(0,0,0):ControlLayout.Create(5,0,3,5);
                if(!blank)StudioGrid.Arrange(d,1);
                d.Port=found.Port;d.DisplayName=blank?T("Il mio controller","My controller"):T("Il mio 5+3","My 5+3");
                return d;
            }
            void Continue(){
                if(found.Port!="" && !StudioStart.CanUse(desk.profile,desk.midi.Ports,found.Port)){Scan(true);return;}
                if(method==Surface.Mini)MiniPort=found.Port;
                else Draft=BuildDraft();
                DialogResult=DialogResult.OK;
            }
        }
    }
}
