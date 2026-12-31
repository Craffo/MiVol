using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed partial class LayoutWindow {
            const int Side=873,Span=303;

            void Notice(string text,bool error) {
                hint.Text=text;hint.ForeColor=error?StudioChrome.Error:StudioChrome.Dim;
            }
            Label Caption(string text,int top,int height,bool bold=false) {
                var c=LineOfText(text,Side,top,Span,height,StudioChrome.Dim);
                c.AutoEllipsis=false;
                if(bold){c.Font=titleFont;c.ForeColor=StudioChrome.Ink;}
                tools.Add(c);return c;
            }
            StudioButton Tool(string text,int x,int y,int width,int height,Action click,bool dark=false) {
                var c=ButtonAt(text,Side+x,y,width,height,click,dark);
                tools.Add(c);return c;
            }
            void MainAction(string text,Action click) {
                var b=Tool(text,0,585,Span,45,click,true);b.Enabled=selected>=0;b.Font=strongFont;
            }
            internal void Reflow(int index) {
                if(origin>=0){ClearDrag();canvas.Capture=false;}
                selected=draft.Items.Count==0?-1:Math.Max(0,Math.Min(index,draft.Items.Count-1));
                if(selected<0)phase=0;
                model=selected<0?null:new LayoutGrid(draft);
                session=new StudioLearn(draft){Selected=selected,AutoNext=session==null||session.AutoNext};
                RefreshView();
            }
            internal void Phase(int n) {
                if(selected<0 && n!=0)return;
                if(origin>=0){ClearDrag();canvas.Capture=false;}
                autoFill=false;phase=n;session.Pause();
                if(n==1){session.Start(-1);selected=session.Selected;}
                // Returning to Test keeps verified inputs. Restart clears them explicitly.
                RefreshView();
            }
            void SelectItem(int index) {
                if(index<0||index>=draft.Items.Count)return;
                autoFill=false;selected=index;
                if(phase==1)session.Start(index);
                else session.Selected=index;
                RefreshView();
            }
            void RefreshView() {
                if(tools.Contains(ActiveControl))tabs[phase].Focus();
                SuspendLayout();
                try {
                    foreach(var c in tools)c.Dispose();
                    tools.Clear();display=null;progress=null;
                    for(int i=0;i<tabs.Length;i++){tabs[i].Dark=i==phase;tabs[i].Enabled=selected>=0||i==0;}
                    libraryButton.Enabled=save.Enabled=selected>=0;
                    prev.Enabled=Page>0;next.Enabled=model!=null&&Page+1<model.Pages;
                    pageCount.Text=model==null?"—":T("Pagina ","Page ")+(Page+1)+" / "+model.Pages;
                    if(phase==0)LayoutTools();
                    if(phase==1)LearnTools();
                    if(phase==2)AssignmentTools();
                    if(phase==3)TestTools();
                    canvas.AccessibleDescription=hint.Text;
                    canvas.Invalidate();
                } finally {ResumeLayout(true);}
            }
            void Counter(string text,int y,int number,int min,int max,Action minus,Action plus) {
                var label=Caption(text,y,40);label.Width=Px(147);label.Font=strongFont;
                Tool("−",166,y,40,40,minus).Enabled=number>min;
                var count=LineOfText(number.ToString(),Side+208,y,52,40,StudioChrome.Ink);
                count.Font=strongFont;count.TextAlign=ContentAlignment.MiddleCenter;tools.Add(count);
                Tool("+",262,y,40,40,plus).Enabled=number<max;
                var less=tools[tools.Count-3];var more=tools[tools.Count-1];
                less.AccessibleName=T("Riduci ","Remove ")+text;more.AccessibleName=T("Aggiungi ","Add ")+text;
            }
            void LayoutTools() {
                Caption(T("Disegna il controller","Build your controller"),82,35,true);
                Caption(Free?T("Trascina i comandi come sul banco fisico. Premi + per riempire uno spazio.",
                    "Drag controls to match your device. Press + to fill a space."):
                    T("Disposizione a righe. Trascina per riordinare o scegli uno schema libero.",
                    "Row layout. Drag to reorder or pick a free layout."),121,51);
                var kinds=new[]{"Fader","Knob","Button"};
                var labels=new[]{"Fader",T("Manopole","Knobs"),T("Tasti","Buttons")};
                for(int i=0;i<3;i++) {
                    string kind=kinds[i];
                    Counter(labels[i],182+49*i,draft.Items.Count(c=>c.Kind==kind),0,int.MaxValue,
                        delegate {Remove(kind);},delegate {Append(kind);});
                }
                Caption(T("Disposizione dei tasti","Button layout"),335,28).Font=strongFont;
                var patterns=new[]{T("In fila","Centered"),T("Distanziati","Spaced"),T("A destra","Right")};
                for(int i=0;i<3;i++){
                    int p=i;var button=Tool(patterns[i],104*i,368,95,71,delegate {Arrange(p);},pattern==i);
                    button.Diagram=i;button.Enabled=selected>=0;
                }
                Counter(T("Colonne","Columns"),450,draft.Columns,1,8,delegate{Columns(-1);},delegate{Columns(1);});
                Tool(T("Annulla modifica","Undo edit"),0,505,145,35,UndoLayout).Enabled=undo.Count>0;
                Tool(Free?T("Usa righe","Use rows"):T("Nuova riga","New row"),153,505,150,35,RowMode,
                    !Free && Selected.NewRow).Enabled=Free?selected>=0:selected>0;
                if(!Free) {
                    Tool(T("Sposta prima","Move earlier"),0,545,145,32,delegate{Reorder(selected-1);}).Enabled=selected>0;
                    Tool(T("Sposta dopo","Move later"),153,545,150,32,delegate{Reorder(selected+1);}).Enabled=selected+1<draft.Items.Count;
                }
                MainAction("MIDI Learn",delegate{Phase(1);});
                Notice(selected<0?T("Griglia vuota. Aggiungi un controllo.","Empty grid. Add a control."):
                    Selected.Caption+"    /    "+(Free?T("Trascina o usa Ctrl + frecce. Canc per rimuovere.","Drag or use Ctrl + arrows. Delete to remove."):
                    T("Trascina per cambiare l’ordine.","Drag to change the order.")),false);
            }

            void LearnTools() {
                int count=draft.Items.Count,n=draft.Items.Count(a=>a.Map.Input!="");
                bool done=n==count&&!session.Listening;
                var c=Selected;
                string what=c.Kind=="Button"?T("Premi il tasto ","Press button "):
                    c.Kind=="Knob"?T("Ruota la manopola ","Turn knob "):T("Muovi il fader ","Move fader ");
                display=Put(new StudioDisplay(),Side,83,Span,142);tools.Add(display);
                display.Caption=(done?T("COMPLETATO","COMPLETE"):session.Conflict?T("CONTROLLA IL SEGNALE","CHECK SIGNAL"):
                    session.Listening?T("IN ASCOLTO","LISTENING"):T("IN PAUSA","PAUSED"))+"      "+n+" / "+count;
                display.Headline=done?T("Tutto collegato","All linked"):session.Listening?what+c.Number.ToString("00"):c.Caption;
                display.Detail=Source.Online?draft.Port:T("Ingresso offline","Input offline");
                display.Count=n;display.Total=count;
                if(session.Conflict)display.Accent=Color.Salmon;
                else if(done)display.Accent=Color.FromArgb(153,237,196);
                var message=Caption(session.Message!=""?session.Message:
                    c.Continuous?T("Muovi un solo comando alla volta. MiVol riconosce CC e Pitch Bend.",
                    "Move one control at a time. MiVol recognizes CC and Pitch Bend."):
                    T("Premi una volta. MiVol ignora il rilascio del tasto.","Press once. Button releases are ignored."),237,63);
                if(session.Conflict)message.ForeColor=StudioChrome.Error;
                Caption(T("Ultimi collegamenti","Recent links"),313,28).Font=strongFont;
                var rows=session.Recent().Select(a=>a.Caption+"    /    "+a.Map.Input.Replace(":"," · "));
                Caption(n==0?T("In attesa del primo segnale.","Waiting for a signal."):String.Join(Environment.NewLine,rows),340,74).Font=smallFont;
                var automatic=Put(new CheckBox{Text=T("Passa al prossimo libero","Advance to next free control"),Checked=session.AutoNext,
                    ForeColor=StudioChrome.Ink,Font=smallFont},Side,419,Span,33);
                automatic.CheckedChanged+=delegate{session.AutoNext=automatic.Checked;};tools.Add(automatic);
                Tool(session.Listening?T("Pausa","Pause"):T("Riprendi","Resume"),0,464,145,39,delegate {
                    if(session.Listening)session.Pause();else session.Start(selected);RefreshView();
                }).Enabled=!done;
                Tool(T("Salta","Skip"),153,464,150,39,delegate{session.Skip();selected=session.Selected;RefreshView();}).Enabled=session.Listening;
                Tool(T("Annulla ultimo","Undo last"),0,515,Span,38,delegate {
                    session.Undo();selected=session.Selected;RefreshView();
                }).Enabled=session.CanUndo;
                MainAction(T("Assegna funzioni","Assign functions"),delegate{Phase(2);});
                if(slot>=0)Tool(T("Assegna app o azione","Assign app or action"),0,554,Span,30,Assign);
                Notice(done?T("Tutti i controlli sono collegati. Scegli le funzioni o salva e prova.","All controls linked. Assign functions or save and test."):
                    T("Seleziona un comando per collegarlo. Volumi e scorciatoie sospesi.","Select a control to link it. Actions are paused."),false);
            }
            void TestTools() {
                display=Put(new StudioDisplay(),Side,83,Span,142);tools.Add(display);
                progress=Caption("",237,62);progress.Font=strongFont;
                Caption(T("Verifica il banco","Check your controller"),295,37,true);
                Caption(T("Muovi i comandi fisici. Il display mostra il segnale MIDI. Il volume del PC resta invariato.",
                    "Move each physical control. The display shows the MIDI signal. PC volume stays unchanged."),334,70);
                Caption(T("Nome del profilo","Profile name"),405,23).Font=smallFont;
                var name=Put(new TextBox{MaxLength=32,Text=draft.DisplayName,AccessibleName=T("Nome del profilo","Profile name"),
                    BorderStyle=BorderStyle.FixedSingle,BackColor=Color.WhiteSmoke,ForeColor=StudioChrome.Ink},Side,430,Span,30);
                name.TextChanged+=delegate{draft.DisplayName=name.Text.Trim();undo.Clear();};tools.Add(name);
                Tool(T("Ricomincia","Restart test"),0,467,146,40,delegate{session.ResetTest();UpdateTest();});
                Tool("MIDI Learn",155,467,148,40,delegate{Phase(1);});
                Tool("Feedback",0,517,111,40,delegate{ReportDraft(false);});
                Tool(T("Condividi layout","Share layout"),119,517,184,40,delegate{ReportDraft(true);});
                MainAction(T("Modifica funzioni","Edit functions"),delegate{Phase(2);});
                UpdateTest();
            }
            void ReportDraft(bool share) {
                using(var window=new ContributionWindow(desk,draft,share,session.Tested.Count(v=>v),ReportModel(draft.Port)))
                    window.ShowDialog(this);
            }
            void UpdateTest(){
                int n=session.Tested.Count(v=>v),total=draft.Items.Count,i=session.Active;
                display.Count=n;display.Total=total;display.Caption=T("PROVA MIDI","MIDI TEST")+"      "+n+" / "+total;
                display.Accent=Color.FromArgb(151,235,204);
                display.Headline=T("Muovi un comando","Move a control");display.Detail=draft.Port;display.Percent=-1;
                if(i>=0) {
                    var c=draft.Items[i];string name=L.Label(c.Map);
                    display.Percent=session.Values[i];
                    display.Headline=(name==""?c.Caption:name)+(c.Continuous?"    "+display.Percent+"%":"");
                    display.Detail=c.Caption+"  ·  "+c.Map.Input;
                }
                int missing=draft.Items.Count(x=>x.Map.Input=="");
                progress.Text=missing>0?T("Da collegare","Unlinked")+"   "+missing:
                    n==total?T("Tutti i comandi hanno risposto.","All controls responded."):
                    T("Verificati","Checked")+"   "+n+" / "+total;
                Notice(T("Dopo aver salvato, premi «Termina prova» nel mixer per attivare i comandi.",
                    "Save and test keeps actions suspended until you end the test."),false);
                display.Invalidate();canvas.Invalidate();
            }
            public void Observe(Packet p) {
                if(p==null || selected<0)return;
                if(!Source.Online || Source.NeedsConfirmation || draft.Port=="" ||
                    !String.Equals(draft.Port,Source.Status,StringComparison.OrdinalIgnoreCase))return;
                if(assignment!=null){assignment.Learn(p);return;}
                if(phase==3){
                    if(session.Test(p)&&!refreshTest.Enabled)refreshTest.Start();
                } else if(phase==1&&session.Receive(p)){
                    undo.Clear();selected=session.Selected;RefreshView();
                }
            }
        }
    }
}
