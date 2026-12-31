using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed partial class Guide {
            public bool Dismissed,Customize;
            bool explicitInput;
            internal ControlLayout CustomDraft() {
                if(desk.profile.Layout!=null) {
                    var existing=desk.profile.Layout.Copy();
                    if(explicitInput)existing.Port=selected;
                    return existing;
                }
                var blank=ControlLayout.Create(5,0,3,5);
                StudioGrid.Arrange(blank,1);
                blank.DisplayName=T("Il mio 5+3","My 5+3");blank.Port=selected;
                return blank;
            }
            readonly bool preview;
            int page,choice;
            string selected,last="";
            uint lastSession;
            int lastControl=-1,trialLayer=-1;
            readonly Profile physicalMini=Profile.Factory(false);
            readonly Label title,instruction,status,signal,detail,footer;
            readonly Button layout,previous,next,skip,language,retry,ledTest;
            long stopAt;
            readonly ComboBox input,fader;
            readonly StudioMapScreen picture;
            string[] ports;

            internal Guide(Desk d,string port=null,float previewScale=0):base(d,820,510,200,previewScale) {
                preview=previewScale>0;selected=port??d.profile.Port;explicitInput=port!=null;
                picture=Put(new StudioMapScreen(d.profile,-1),24,86,324,245);
                title=Note("",376,79,421,40,2);
                instruction=Note("",376,122,421,65,0,true);
                input=Options("",378,197,269);
                fader=Options("",378,197,417);
                input.SelectionChangeCommitted+=delegate {explicitInput=true;selected=input.SelectedIndex<=0?"":(string)input.SelectedItem; Retry();};
                fader.SelectionChangeCommitted+=delegate {choice=fader.SelectedIndex;RefreshLive();};
                retry=Key("",655,190,140,38,Retry);
                ledTest=Key("",648,190,147,39,delegate {
                    if(preview)return;
                    desk.demo=desk.demo<0?1:-1;stopAt=desk.uptime.ElapsedMilliseconds+4000;desk.SyncLights();RefreshLive();
                });
                status=Note("",378,241,417,34,1);
                signal=Note("",378,273,417,54);
                detail=Note("",25,343,770,67,0,true);
                footer=Note("",26,448,364,42,1,true);
                skip=Key("",390,450,119,42,Close);
                previous=Key("",517,450,123,42,delegate{if(page>0)page--;Render();});
                next=Key("",648,450,147,42,Next,true);
                layout=Key("",516,450,124,42,delegate {Customize=true;Close();});
                headingLabel.Width=Px(478);
                Key("Feedback",571,15,142,36,delegate{
                    if(!preview)using(var form=new ContributionWindow(d,null,false,-1,"X-TOUCH MINI"))form.ShowDialog(this);
                });
                language=Key("",722,15,73,36,delegate {
                    if(preview)L.English=!L.English;else d.SwitchLanguage();
                    ports=null;Render();
                });
                AcceptButton=next;CancelButton=skip;
                Render();
                if(!preview) {
                    pulse.Tick+=delegate{RefreshLive();};pulse.Start();
                    Shown+=delegate{if(desk.midi.Port!=selected)desk.Reconnect(selected);};
                }
            }
            void Retry() {last="";trialLayer=-1;if(!preview)desk.Reconnect(selected,true);RefreshLive();}
            bool Connected {
                get {
                    var m=desk.midi;
                    return m.Online && !m.NeedsConfirmation && (selected==""?Midi.IsMini(m.Status):String.Equals(selected,m.Status,StringComparison.OrdinalIgnoreCase));
                }
            }
            public void Observe(Packet p) {
                if(!Connected || p==null)return;
                var session=desk.midi.Inbox.State.Session;
                if(session!=lastSession || p.Physical==null)trialLayer=-1;
                lastSession=session;
                // The engine deliberately keeps its bank while a dialog is open.
                // Reflect a layer key in this exercise only, never in the mixer.
                if(p.Bank.HasValue && p.Press)trialLayer=p.Bank.Value;
                lastControl=p.Bank.HasValue || String.IsNullOrEmpty(p.Input)?-1:
                    (p.Physical==null?desk.profile:physicalMini).Match(p.Input);
                last=p.Bank.HasValue?T("Tasto Layer ","Layer key ")+(p.Bank.Value==0?"A":"B"):(p.Physical??p.Input)+"    /    "+
                    (p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):p.Value+" / 127");
            }
            void Render() {
                Text="MiVol   /   "+T("Configurazione guidata","Setup");
                language.Text=T("EN","IT");language.AccessibleName=T("English","Italiano");
                headingLabel.Text="X-TOUCH MINI    /    0"+(page+1)+"   "+(page==0?"MIDI":page==1?"Audio":T("Riepilogo","Review"));
                skip.Text=L.Guided?T("Annulla","Cancel"):T("Più tardi","Later");
                previous.Visible=page>0;previous.Text=T("Indietro","Back");
                next.Text=page==2?T("Salva e chiudi","Save and close"):T("Avanti   →","Next   →");
                retry.Text=T("Ricollega","Reconnect");
                layout.Visible=page==0;layout.Text=T("Altro layout","Other layout");
                input.Visible=retry.Visible=page==0;fader.Visible=page==1;
                input.AccessibleName=T("Ingresso MIDI","MIDI input");
                fader.AccessibleName=T("Fader dei layer A e B","Fader on layers A and B");
                fader.Items.Clear();
                fader.Items.AddRange(new[]{T("Mantieni le assegnazioni attuali","Keep existing mappings"),
                    T("Master Windows   ·   Diretto","Windows master   ·   Direct"),
                    T("Master app   ·   Diretto","App master   ·   Direct")});
                fader.SelectedIndex=choice;
                title.Text=page==0?T("Verifica il segnale","Check the signal"):
                    page==1?T("Cosa regola il fader?","What does the fader control?"):
                    T("Verifica le scelte","Review your choices");
                instruction.Text=page==0?T("Gira una manopola o premi un tasto. Durante la configurazione i comandi sono sospesi.",
                    "Turn a knob or press a button. Actions are paused during setup."):
                    page==1?T("La scelta vale per i layer A e B. Per configurarli separatamente, mantieni i controlli attuali e usa Mappa nel mixer.",
                        "This applies to both layers. To set them up separately, keep your mappings and use Map in the mixer."):
                    desk.monitor?T("Dopo il salvataggio, verifica i comandi sul mixer. Scegli Termina prova per attivarli.",
                        "After saving, check the controls on the mixer. Choose End test to enable them."):
                    T("Quando chiudi la guida, i comandi tornano attivi. Usa Prova MIDI per controllarli senza eseguire azioni.",
                        "Controls resume when you close setup. Choose MIDI test to check mappings without triggering actions.");
                footer.Text=desk.monitor?T("PROVA MIDI    /    Azioni sospese","MIDI TEST    /    Actions paused"):
                    T("CONFIGURAZIONE    /    Azioni sospese","SETUP    /    Actions paused");
                RefreshLive();
            }
            string screenTag,screenName,screenNote;
            Color screenAccent;
            void ScreenInfo(string name,string tag,string note,bool ok){
                var color=ok?Color.FromArgb(153,225,199):Color.FromArgb(255,199,127);
                if(name==screenName && tag==screenTag && note==screenNote && screenAccent==color)return;
                screenTag=tag;screenName=name;screenNote=note;screenAccent=color;
                picture.UpdateDisplay(name,tag,note,color);
            }
            internal void RefreshLive() {
                var m=desk.midi;var a=desk.audio;
                bool connected=Connected;
                if(!connected || lastSession!=m.Inbox.State.Session)last="";
                if(last==""){lastControl=-1;trialLayer=-1;}
                picture.HighlightMini(page==0?lastControl:page==1?8:-1);
                bool canTest=page==2 && connected && Midi.IsMini(m.Status) && desk.mackie && desk.profile.Lights.Enabled;
                if(!preview && desk.demo>=0 && (!canTest || desk.uptime.ElapsedMilliseconds>=stopAt)){desk.demo=-1;desk.SyncLights();}
                ledTest.Visible=canTest;
                ledTest.Text=desk.demo<0?T("Prova LED · 4 s","Test LEDs · 4 s"):T("Ferma prova","End test");
                if(page==0) {
                    var names=m.Ports;
                    if(!input.DroppedDown && (ports==null || !ports.SequenceEqual(names))) {
                        ports=(string[])names.Clone();input.Items.Clear();input.Items.Add(T("Automatico   ·   X-TOUCH MINI","Automatic   ·   X-TOUCH MINI"));
                        input.Items.AddRange(ports.Where(n=>StudioStart.CanUse(desk.profile,ports,n)).ToArray());
                        if(selected!="" && !input.Items.Contains(selected))input.Items.Add(selected);
                        input.SelectedIndex=selected==""?0:input.Items.IndexOf(selected);
                    }
                    string mode=connected?(desk.mackie?"MC":desk.standard?"STANDARD":"MIDI"):"OFFLINE";
                    int i=lastControl%33;
                    string item=i<0?"X-TOUCH MINI":i<8?T("Manopola ","Knob ")+(i+1):i==8?"Fader":
                        i<17?T("Pressione ","Press ")+(i-8):T("Tasto ","Button ")+(i-16);
                    string tag=trialLayer>=0?T("PROVA ","TEST ")+(trialLayer==0?"A":"B"):
                        i<0?"LAYER A / B":lastControl<33?"LAYER A":"LAYER B";
                    ScreenInfo(item,tag,mode,connected);
                    status.ForeColor=connected?Good:Attention;
                    status.Text=connected?T("Ingresso collegato","Connected"):T("Ingresso non collegato","Input offline");
                    signal.Text=last==""?T("In attesa di un segnale MIDI…","Waiting for a MIDI event…"):T("Ricevuto    /    ","Received    /    ")+last;
                    detail.Text=m.NeedsConfirmation?T("Scegli una porta univoca o lascia collegato solo il controller desiderato, poi premi Ricollega.",
                        "Select a unique port or leave only the intended controller connected, then press Reconnect."):!connected?
                        T("Controlla il cavo o chiudi le altre app MIDI e premi Ricollega. Puoi continuare anche senza controller.",
                        "Check the cable or close other MIDI apps and press Reconnect. You can also continue offline."):
                        Midi.IsMini(m.Status)?T("Per gli anelli e i tasti illuminati usa la modalità MC. MiVol riconosce la modalità al primo movimento.",
                        "Use MC mode for ring and button lights. MiVol detects the mode when you move a control."):
                        T("Usa Altro layout per creare un controller personalizzato e collegare i comandi con MIDI Learn.",
                        "Use Other layout to build a custom controller and link it with MIDI Learn.");
                } else if(page==1) {
                    var available=!desk.first && !String.IsNullOrWhiteSpace(a.MasterName);
                    ScreenInfo(choice==0?T("Fader attuale","Current fader"):choice==1?"Master Windows":T("Master app","App master"),"LAYER A / B","FADER",available);
                    status.ForeColor=!available || a.FixedVolume?Attention:Good;
                    status.Text=desk.first?T("Ricerca uscita…","Checking output…"):!available?T("Nessuna uscita audio","No output device"):
                        a.FixedVolume?T("Volume fisso   /   Consigliato Master app","Fixed volume   /   App master recommended"):
                        T("Volume regolabile   /   Master Windows","Adjustable output   /   Windows master");
                    signal.Text=a.MasterName;
                    detail.Text=choice==0?"A    /    "+L.Label(desk.profile.Slots[8])+"        B    /    "+L.Label(desk.profile.Slots[41]):
                        choice==2?T("Regola le app sull’uscita predefinita. Il muto agisce sull’uscita. Alla chiusura di MiVol i livelli delle app vengono ripristinati.",
                            "Scales apps on the default output. Mute affects the output. Quitting MiVol restores app levels."):
                            T("Il fader agisce sul volume di Windows. Se stai usando Master app, il livello delle app verrà ripristinato.",
                            "Adjust Windows output volume. Existing App master attenuation will be removed.");
                } else {
                    ScreenInfo("X-TOUCH MINI","LAYER A / B",!connected?"OFFLINE":desk.mackie?"MC":desk.standard?"STANDARD":"MIDI",connected);
                    status.ForeColor=connected?Good:Attention;
                    status.Text=(connected?m.Status:"Offline")+(connected && desk.mackie && !String.IsNullOrEmpty(desk.ledCaption)?"    /    LED    "+desk.ledCaption:"");
                    signal.Text="Fader A + B    /    "+fader.Text+"\n"+T("Uscita    /    ","Output    /    ")+a.MasterName;
                    detail.Text=connected && Midi.IsMini(m.Status) && L.QuickAssign?
                        T("Con i comandi attivi e le assegnazioni originali, premi una manopola per il muto. Tienila premuta un secondo per assegnare l’app in primo piano.",
                            "When actions are active, the default knob mappings let you tap to mute or hold for a second to assign the foreground app."):
                        T("Tab per navigare, Invio per modificare, + e − per il volume. Premi F1 per riaprire la guida e F2 per la diagnostica.",
                          "Tab to navigate, Enter to edit, + and − for volume. Press F1 for setup and F2 for diagnostics.");
                }
            }
        }
    }
}
