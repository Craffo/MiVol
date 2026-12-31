using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class Editor {
        bool previewSettings;
        Label displayState,displaySummary,deviceLine;
        OverlayEditor.MiniScreen sampleScreen;
        Button importButton,exportButton;
        Func<OverlayOptions> getDisplay;

        void BuildSettings(Action<IWin32Window> overlay,Func<OverlayOptions> readDisplay,float scale,Action<IWin32Window> feedback) {
            SuspendLayout();PrepareShell(scale,866,565);
            getDisplay=readDisplay;previewSettings=scale>0;
            Text="MiVol   /   "+T("Impostazioni","Settings");
            TitleAt(T("Impostazioni","Settings"),74,11,490,43,studioTitle);
            TitleAt("MiVol   /   Studio 04",566,12,276,43,studioBold,true).TextAlign=ContentAlignment.MiddleRight;
            TitleAt("Mini display",24,80,172,31,studioBold);
            displayState=TitleAt("",185,80,163,31,studioBold,true);
            displayState.TextAlign=ContentAlignment.MiddleRight;
            displaySummary=TitleAt("",24,310,324,31,studioBold);
            KeyAt(T("Configura mini display","Set up mini display"),24,351,324,42,true,delegate{
                if(overlay!=null){overlay(this);RefreshDisplay();}
            });
            TitleAt(T("Stile, schermo e posizione si salvano nella finestra del display, anche se annulli qui.",
                "Style, screen and position are saved in the display window, even if you cancel here."),24,398,324,73,studioSmall,true);
            RefreshDisplay();

            string inputTitle=T("Ingresso principale","Main input");
            TitleAt(inputTitle,384,81,458,28,studioBold);
            ports=PickAt(inputTitle,384,114,458);
            deviceLine=TitleAt("",384,143,458,46,studioSmall,true);
            ports.SelectedIndexChanged+=delegate{DescribePort();};
            FillPorts(profile);
            startup=TickAt(T("Avvia con Windows in background","Start in the background with Windows"),false,384,196,458);
            if(!previewSettings){
                try {startup.Checked=Startup.Enabled;}
                catch(Exception){startup.Enabled=false;startup.Text=T("Avvio automatico non disponibile","Startup unavailable");}
            }
            TitleAt(T("Con × il mixer resta attivo. Puoi riaprirlo dall’icona accanto all’orologio o da MiVol.exe.",
                "Closing with × keeps the mixer running. Reopen it from the tray icon or MiVol.exe."),384,226,458,48,studioSmall,true);
            TitleAt(T("Profilo MIDI","MIDI profile"),384,292,458,28,studioBold);
            TitleAt(T("Salva una copia delle assegnazioni, dei layout e delle luci.",
                "Back up assignments, controller layouts and lights."),384,320,458,27,studioSmall,true);
            exportButton=KeyAt(T("Esporta profilo","Export profile"),384,351,222,42,false,delegate{if(!previewSettings)Export(this,EventArgs.Empty);});
            importButton=KeyAt(T("Carica profilo","Load profile"),617,351,225,42,false,delegate{if(!previewSettings)Import(this,EventArgs.Empty);});
            message=TitleAt(T("Il profilo caricato verrà attivato in Prova MIDI solo dopo il salvataggio.",
                "A loaded profile starts in MIDI test once you save."),384,398,458,73,studioSmall,true);
            KeyAt(T("Esci da MiVol","Exit MiVol"),24,506,158,40,false,delegate{ExitRequested=true;DialogResult=DialogResult.Cancel;});
            KeyAt(T("Feedback e profili","Feedback and profiles"),194,506,212,40,false,delegate{
                if(feedback!=null)feedback(this);
            }).Enabled=feedback!=null;
            CancelButton=KeyAt(T("Annulla","Cancel"),578,506,126,40,false,delegate{DialogResult=DialogResult.Cancel;});
            apply=KeyAt(T("Salva","Save"),715,506,127,40,true,delegate{Save(this,EventArgs.Empty);});
            AcceptButton=apply;
            ResumeLayout(false);
        }
        void RefreshDisplay() {
            if(sampleScreen!=null){Controls.Remove(sampleScreen);sampleScreen.Dispose();}
            var item=getDisplay==null?new OverlayOptions():getDisplay().Copy();
            sampleScreen=Put(new OverlayEditor.MiniScreen(item),24,116,324,187);
            displayState.Text=item.Enabled?T("Attivo","On"):T("Disattivato","Off");
            displayState.ForeColor=hc?Ink:item.Enabled?StudioChrome.Green:Dim;
            displaySummary.Text=StudioIndicator.Normal(item.Style)+"    /    "+item.Scale+"%    /    "+
                (item.Duration/1000f).ToString("0.##")+" s";
        }
        void FillPorts(Profile selected) {
            var names=midi.Ports;
            ports.BeginUpdate();
            try{
                ports.Items.Clear();
                ports.Items.Add(selected.Custom?T("Seleziona ingresso MIDI","Select MIDI input"):
                    T("Automatico   ·   X-TOUCH MINI","Automatic   ·   X-TOUCH MINI"));
                ports.Items.AddRange(names.Where(n=>StudioStart.CanUse(selected,names,n)).ToArray());
                if(selected.CurrentPort!="" && !ports.Items.Contains(selected.CurrentPort))ports.Items.Add(selected.CurrentPort);
                ports.SelectedIndex=selected.CurrentPort==""?0:ports.Items.IndexOf(selected.CurrentPort);
            }finally{ports.EndUpdate();}
            DescribePort();
        }
        void DescribePort() {
            var p=imported??profile;
            var name=ports.SelectedIndex<=0?"":(string)ports.SelectedItem;
            int resolved=name=="" && p.Custom?-1:Midi.Resolve(name,midi.Ports);
            string model=p.Custom?T("Layout personale","Custom layout"):"X-TOUCH MINI";
            deviceLine.Text=model+"    /    "+(resolved==Midi.Ambiguous?T("Porte con lo stesso nome. Verifica con F4.","Duplicate port name. Check F4."):
                resolved<0?T("Offline. Puoi controllare gli ingressi con F4.","Offline. Check your inputs with F4."):
                T("F3 per il layout. F4 per gli altri controller.","F3 for layout. F4 for other controllers."));
            deviceLine.ForeColor=hc?Ink:resolved<0?Color.FromArgb(139,73,17):Dim;
        }
        void FinishImport(Profile candidate,AppCatalog found) {
            checkingImport=false;apply.Enabled=true;
            if(found==null || !found.Items.Any()) {
                message.ForeColor=hc?Ink:StudioChrome.Error;
                message.Text=T("Elenco app non disponibile. Riprova.","App list unavailable. Try again.");
                return;
            }
            int missing=found.RemoveUnavailable(candidate);
            imported=candidate;FillPorts(imported);
            exportButton.Enabled=importButton.Enabled=false;
            message.ForeColor=hc?Ink:missing==0?StudioChrome.Green:Color.FromArgb(139,73,17);
            message.Text=(missing==0?"":missing+T(" assegnazioni o regole escluse per app assenti. "," unavailable app mappings or rules excluded. "))+
                T("Salva per importare in Prova MIDI o annulla per mantenere il profilo attuale.",
                    "Save to import in MIDI test or cancel to keep your current profile.");
        }
    }
}
