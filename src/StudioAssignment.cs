using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed partial class LayoutWindow {
            void AssignmentTools() {
                var cell=Selected;var map=cell.Map;
                Caption(cell.Caption,82,38,true);
                Caption(map.Input==""?T("Segnale da collegare","Unlinked MIDI input"):
                    "MIDI   /   "+StudioLearn.Address(map.Input),121,26).Font=smallFont;
                Caption(cell.Continuous?T("Sorgente del volume","Volume source"):T("Azione","Action"),155,25).Font=strongFont;
                string label=L.Label(map);
                if(label=="")label=map.Target!=""?map.Target:T("Scegli una funzione","Choose function");
                Tool(label+"    ▾",0,183,Span,43,Choices).Font=strongFont;
                if(cell.Continuous){
                    bool fixedApp=map.Target.StartsWith("app:"),follow=map.Target=="focus";
                    Tool(T("Scegli app fissa…","Choose fixed app…"),0,234,145,38,delegate{Pick(false);},fixedApp);
                    Tool(T("Segui app attiva","Follow active app"),153,234,150,38,FollowActiveApp,follow);
                    Caption(T("Risposta","Response"),279,26).Font=strongFont;
                    string[] keys={"Pickup","Direct","Relative"};
                    string[] names={T("Aggancio","Pickup"),T("Diretto","Direct"),T("Relativo","Relative")};
                    for(int i=0;i<keys.Length;i++){
                        string mode=keys[i];
                        Tool(names[i],i*103,309,96,38,delegate {
                            undo.Clear();Selected.Map.Mode=mode;RefreshView();
                        },map.Mode==mode);
                    }
                    string source=follow?T("Il volume segue l’app in primo piano.","Volume follows the foreground app."):
                        fixedApp?T("L’app resta la stessa se cambi finestra.","The same app stays linked when you switch windows."):"";
                    string response=map.Mode=="Pickup"?T("Raggiungi il volume attuale prima di modificarlo.",
                        "Reach the current volume before adjusting it."):
                        map.Mode=="Relative"?T("Ogni scatto alza o abbassa il volume.","Each step raises or lowers the volume."):
                        T("Il volume segue subito il comando.","Volume follows the control immediately.");
                    Caption(source==""?response:source+Environment.NewLine+response,355,72).Font=smallFont;
                } else {
                    Tool(T("Muto per un’app fissa…","Mute a fixed app…"),0,234,Span,38,delegate{Pick(true);},
                        map.Target.StartsWith("mute:app:"));
                    Caption(map.Target.StartsWith("mute:app:")?
                        T("Premi il tasto per attivare o disattivare il muto dell’app scelta.",
                            "Press the button to toggle mute for the chosen app."):
                        T("Scegli un’azione dal menu oppure collega il tasto al muto di una singola app.",
                            "Choose an action from the menu or link the button to mute one app."),280,65);
                    Caption(T("Per scorciatoie personalizzate o gruppi apri l’editor avanzato.",
                        "Open the advanced editor for custom shortcuts or app groups."),350,70).Font=smallFont;
                }
                Tool(T("Apri editor avanzato…","Open advanced editor…"),0,438,Span,39,Assign);
                Tool(T("Ricollega MIDI","Relink MIDI"),0,488,145,38,delegate {
                    phase=1;session.Start(selected);RefreshView();
                });
                Tool(T("Successivo","Next"),153,488,150,38,delegate {SelectItem((selected+1)%draft.Items.Count);});
                Caption(T("Funzioni assegnate","Assigned functions")+"     "+draft.Items.Count(a=>a.Map.Target!="")+
                    " / "+draft.Items.Count,539,31).Font=smallFont;
                MainAction(T("Prova il controller","Test controller"),delegate{Phase(3);});
                Notice(T("Le percentuali indicano le ultime posizioni MIDI. Il volume resta invariato.\nDoppio clic su un comando per le opzioni avanzate.",
                    "Percentages show the last MIDI positions. Volume stays unchanged.\nDouble-click a control for advanced options."),false);
            }
            void SetTarget(string name,string id) {
                undo.Clear();Selected.Map.Target=id;Selected.Map.Name=name;RefreshView();
            }
            void FollowActiveApp() {
                if(Selected.Map.Target!="focus")SetTarget(T("App attiva","Active app"),"focus");
            }
            void Choices() {
                using(var menu=new ContextMenuStrip()){
                    if(Selected.Continuous) {
                        menu.Items.Add(T("Scegli app fissa…","Choose fixed app…"),null,delegate {Pick(false);});
                        menu.Items.Add(T("Segui l’app in primo piano","Follow the foreground app"),null,delegate{FollowActiveApp();});
                        menu.Items.Add(new ToolStripSeparator());
                        Option(menu,T("Uscita Windows","Windows output"),"master");
                        Option(menu,T("Master app","App master"),"softmaster");
                        Option(menu,T("Microfono","Microphone"),"mic");
                        Option(menu,T("Sistema","System"),"system");
                    } else {
                        menu.Items.Add(T("Muto per un’app fissa…","Mute a fixed app…"),null,delegate {Pick(true);});
                        Option(menu,T("Mute microfono","Mute microphone"),"mute:mic");
                        Option(menu,T("Mute Windows","Mute Windows"),"mute:master");
                        Option(menu,T("Play / Pausa","Play / Pause"),"key:MediaPlayPause");
                        Option(menu,T("Precedente","Previous"),"key:MediaPreviousTrack");
                        Option(menu,T("Successivo","Next"),"key:MediaNextTrack");
                    }
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add(T("Apri editor avanzato…","Open advanced editor…"),null,delegate {Assign();});
                    menu.Items.Add(T("Nessuna","None"),null,delegate {SetTarget("","");});
                    ShowChoices(menu,Side,227);
                }
            }
            void Option(ContextMenuStrip menu,string name,string id){
                menu.Items.Add(name,null,delegate{SetTarget(name,id);});
            }
            void Pick(bool mute){
                var audio=desk.audio.Names.Keys.Where(k=>k.StartsWith("app:")).Select(k=>k.Substring(4)).ToArray();
                using(var picker=new AppPicker(false,AppCatalog.Names(Selected.Map.Target),audio)){
                    if(picker.ShowDialog(this)!=DialogResult.OK || picker.Selection.Length==0)return;
                    var item=picker.Selection[0];
                    string name=(mute?"Mute ":"")+item.Name;
                    SetTarget(name.Substring(0,Math.Min(18,name.Length)),(mute?"mute:app:":"app:")+item.Key);
                }
            }
            void Assign() {
                if(selected<0)return;
                session.Pause();autoFill=autoSelect=false;phase=2;RefreshView();
                var temp=Profile.Factory(false);
                temp.Layout=draft.Copy();temp.Layout.Enabled=true;temp.Version=2;
                pulse.Stop();
                try {
                    using(assignment=new Editor(temp,selected,desk.audio,Source,null,true)) {
                        if(assignment.ShowDialog(this)==DialogResult.OK) {
                            if(!session.ApplyAssignments(temp.Layout)) {
                                Notice(T("Il controller è cambiato. Riapri le opzioni del comando.",
                                    "The controller changed. Reopen this control’s options."),true);
                                return;
                            }
                            undo.Clear();RefreshView();
                        }
                    }
                } finally {assignment=null;pulse.Start();}
            }
        }
    }
}
