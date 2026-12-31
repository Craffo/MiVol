using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed partial class Inspector {
            const int Rows=7;
            readonly bool preview;
            readonly DiagnosticStrip strip;
            readonly Label logTitle,empty,transport,performance,remedy;
            readonly Button pause,test,clear,reconnect,inputs;
            readonly ListBox history;
            readonly Font mono,bodyFont,section;
            Entry latest,shown;
            int total;
            string outcome="";
            public string Outcome {get{return outcome;}}
            public int Count {get{return history.Items.Count;}}
            Color Paper {get{return high?SystemColors.Window:C(0xf2f4f6);}}

            public Inspector(Desk d,float previewScale=0):base(d,960,660,100,previewScale) {
                preview=previewScale>0;
                SuspendLayout();
                Text="MiVol   /   "+T("Diagnostica MIDI","MIDI diagnostics");
                headingLabel.Text=T("Diagnostica MIDI","MIDI diagnostics");headingLabel.Width=Px(356);
                inputs=Key(T("Ingressi   F4","Inputs   F4"),456,12,140,41,OpenPorts);
                reconnect=Key(T("Ricollega","Reconnect"),606,12,143,41,delegate{
                    if(!d.connecting && !d.inDialog){d.ReconnectAll(true);RefreshLive();}
                });
                test=Key("",759,12,177,41,delegate{d.SetMonitor(!d.monitor);RefreshLive();},true);
                KeyDown+=delegate(object sender,KeyEventArgs e) {
                    if(e.KeyData==Keys.F4){e.SuppressKeyPress=true;if(inputs.Enabled)OpenPorts();}
                };

                strip=Put(new DiagnosticStrip(factor,high),24,80,912,116);
                mono=new Font("Consolas",14*factor,GraphicsUnit.Pixel);
                bodyFont=new Font("Segoe UI",14*factor,GraphicsUnit.Pixel);
                section=new Font("Segoe UI Semibold",18*factor,GraphicsUnit.Pixel);
                logTitle=Note("",25,211,455,38);logTitle.Font=section;
                pause=Key("",491,210,182,40,delegate{Paused=!Paused;RefreshLive();});
                clear=Key(T("Pulisci","Clear"),683,210,109,40,Clear);
                Key(T("Resoconto","Report"),802,210,134,40,ShowReport);

                string[] titles={T("ORA","TIME"),"IN","MIDI",T("ASSEGNAZIONE","MAPPING"),T("ESITO","RESULT")};
                int[] edges={12,125,179,357,593,900};
                for(int i=0;i<titles.Length;i++)
                    Note(titles[i],24+edges[i],256,edges[i+1]-edges[i]-4,30,1,true);
                history=Put(new ListBox{BorderStyle=BorderStyle.None,BackColor=Paper,ForeColor=TextColor,
                    IntegralHeight=false,HorizontalScrollbar=false,ItemHeight=Px(31),DrawMode=DrawMode.OwnerDrawFixed,
                    Font=bodyFont,AccessibleName=T("Ultimi eventi MIDI","Latest MIDI events")},24,288,912,217);
                history.Height=Rows*history.ItemHeight;
                history.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                    if(e.Index<0 || e.Index>=history.Items.Count)return;
                    PaintRow(e.Graphics,e.Index,e.Bounds,(e.State&DrawItemState.Selected)!=0);
                    if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
                };
                history.SelectedIndexChanged+=delegate{
                    if(history.SelectedItem!=null){shown=(Entry)history.SelectedItem;RefreshStrip();}
                };
                empty=Note("",24,288,912,217);
                empty.TextAlign=ContentAlignment.MiddleCenter;
                empty.BackColor=Paper;empty.ForeColor=high?SystemColors.WindowText:LightText;
                transport=Note("",26,512,908,30,1);
                performance=Note(T("Misurazione in corso…","Measuring…"),26,542,908,30,1,true);
                remedy=Note("",25,590,582,60,1,true);
                Key("Feedback",620,600,162,42,delegate{
                    if(!preview && !d.inDialog)d.ShowFeedback(this,shown==null?1:shown.Port);
                });
                ActiveControl=Key(T("Chiudi","Close"),792,600,144,42,Close);
                ResumeLayout(false);
                Clear();
                // Only refresh while the non-modal inspector is actually visible.
                if(!preview) {
                    pulse.Tick+=delegate{RefreshLive();};
                    VisibleChanged+=delegate {pulse.Enabled=Visible;};
                }
            }

            void OpenPorts() {
                if(preview || desk.inDialog || desk.connecting || desk.linkFailed)return;
                desk.OpenInputs();
                if(!IsDisposed)RefreshLive();
            }

            void PaintRow(Graphics g,int index,Rectangle row,bool selected) {
                var item=(Entry)history.Items[index];
                Color fill=selected?(high?SystemColors.Highlight:C(0xd2e6f4)):
                    high?SystemColors.Window:index%2==0?Paper:C(0xe5e9ec);
                Color ink=high?(selected?SystemColors.HighlightText:SystemColors.WindowText):TextColor;
                Color dim=high?ink:LightText;
                Color signal=high?ink:item.Release?dim:item.Warning?Attention:Good;
                using(var brush=new SolidBrush(fill))g.FillRectangle(brush,row);
                if(selected&&!high)using(var mark=new SolidBrush(C(0x27739b)))g.FillRectangle(mark,row.X,row.Y,Px(3),row.Height);
                Cell(g,row,item.Time,12,110,mono,dim);
                Cell(g,row,item.Port.ToString("00"),125,48,mono,item.Release?dim:ink);
                Cell(g,row,item.ShortInput,179,171,mono,item.Release?dim:ink);
                Cell(g,row,item.ShortRoute,357,228,bodyFont,item.Release?dim:ink);
                Cell(g,row,item.Outcome,593,309,bodyFont,signal);
            }
            void Cell(Graphics g,Rectangle row,string value,int x,int width,Font font,Color color) {
                int w=Math.Min(Px(width),row.Width-Px(x+7));
                if(w>0)StudioChrome.Print(g,value,font,new Rectangle(row.X+Px(x),row.Y,w,row.Height),color,false);
            }
            public void Clear() {
                total=0;pending.Clear();history.Items.Clear();latest=shown=null;
                RefreshLive();
            }
            void FlushRows() {
                if(pending.Count==0)return;
                history.BeginUpdate();
                try {
                    while(pending.Count>0) {
                        var item=pending.Dequeue();
                        if(!item.Release || latest==null)latest=item;
                        if(history.Items.Count>=Limit)history.Items.RemoveAt(Limit-1);
                        history.Items.Insert(0,item);
                    }
                    history.ClearSelected();history.TopIndex=0;
                } finally {history.EndUpdate();}
                shown=latest;
            }
            int connected,configured;
            int conflict,absent;
            void RefreshStrip() {
                bool failed=desk.linkFailed || desk.connecting;
                bool suspended=failed || desk.inDialog || desk.monitor;
                string state=failed?T("Motore offline","Engine offline"):desk.inDialog?"Editor":
                    desk.monitor?T("Prova MIDI","MIDI test"):"Mixer";
                string action=suspended?T("Azioni sospese","Actions paused"):T("Azioni attive","Actions active");
                string ports=connected+" / "+configured+T(" ingressi online"," inputs online");
                string port=desk.midi.Status;
                if(String.IsNullOrEmpty(port))port=T("Nessun ingresso","No input");
                string info="IN 01   /   "+port+(desk.profile.Custom?"   ·   MIDI":
                    (desk.mackie?"   ·   MC":desk.standard?"   ·   Standard":"")+
                    (String.IsNullOrEmpty(desk.ledCaption)?"":"   /   LED "+desk.ledCaption))+
                    (desk.audio.FixedVolume?"   /   "+T("Volume fisso","Fixed volume"):
                        String.IsNullOrEmpty(desk.audio.MasterName)?"":"   /   "+desk.audio.MasterName);
                string title;
                if(shown!=null) {
                    title="IN "+shown.Port.ToString("00")+"    /    "+shown.Time+"    "+shown.Input+"    "+shown.Route;
                    outcome=shown.Outcome;
                } else if(failed) {
                    title=desk.connecting?desk.MonitorCaption:T("Motore scollegato","Engine offline");
                    outcome=desk.connecting?T("Attendi il completamento della connessione.","Wait for the connection to finish."):
                        T("Premi Ricollega per ripartire in Prova MIDI.","Press Reconnect to restart in MIDI test.");
                } else if(conflict!=0) {
                    title=T("Porta non univoca","Ambiguous port")+"   /   IN "+conflict.ToString("00");
                    outcome=T("Verifica quale controller deve usare questo ingresso.","Check which controller should use this input.");
                } else if(connected==0) {
                    title=T("Nessun ingresso collegato","No input connected");
                    outcome=T("Collega il controller e verifica la porta in Ingressi.","Connect your controller and check the port under Inputs.");
                } else if(Paused) {
                    title=T("Registro in pausa","Log paused");
                    outcome=T("Riprendi il registro per vedere i nuovi eventi.","Resume logging to see new events.");
                } else {
                    title=T("Muovi un fader o premi un tasto","Move a fader or press a button");
                    outcome=desk.inDialog?T("Le azioni sono sospese durante la configurazione.","Actions are paused during setup."):
                        desk.monitor?T("Puoi verificare i segnali senza cambiare il volume o inviare comandi.","Check the input without changing the volume or sending commands."):
                        T("Attiva Prova MIDI prima di verificare i segnali in sicurezza.","Switch on MIDI test to check input with actions paused.");
                }
                strip.UpdateText(state,action,ports,info,title,outcome,
                    failed||connected==0||conflict!=0,desk.monitor||desk.inDialog,shown!=null && shown.Warning);
            }
            void Guidance(long overflows) {
                bool warn=true;
                string text;
                if(desk.connecting)text=T("Connessione in corso. Le azioni restano sospese.","Connecting. Actions remain paused.");
                else if(desk.linkFailed)text=T("Premi Ricollega. Se il problema persiste, controlla che MiVolEngine.exe sia nella cartella di MiVol.",
                    "Press Reconnect. If the problem persists, check that MiVolEngine.exe is in the MiVol folder.");
                else if(conflict!=0)text="IN "+conflict.ToString("00")+T("   /   Lascia collegato solo il controller desiderato, verifica la porta e premi Ricollega.",
                    "   /   Leave only the intended controller connected, check the port and press Reconnect.");
                else if(absent!=0)text="IN "+absent.ToString("00")+T("   /   Verifica la porta in Ingressi. Se è occupata, liberala e premi Ricollega.",
                    "   /   Check the port under Inputs. If it is busy, release it and press Reconnect.");
                else if(Paused)text=T("La pausa riguarda solo il registro. Lo stato delle azioni rimane quello indicato sul display.",
                    "Pause affects only the log. Action status remains as shown above.");
                else if(overflows!=0 && desk.monitor)text=T("La coda MIDI si è saturata. Verifica gli eventi prima di terminare la prova.",
                    "The MIDI queue overflowed. Check events before ending the test.");
                else if(total==0) {
                    warn=false;
                    text=T("Se non vedi eventi, verifica la porta in Ingressi e il canale MIDI del controller.",
                        "If no events appear, check the port under Inputs and the controller’s MIDI channel.");
                } else {
                    warn=false;
                    text=T("Il registro conserva gli ultimi 64 eventi. «Inviato» conferma l’invio del comando. L’app può ignorarlo.",
                        "The log keeps the last 64 events. Sent confirms dispatch. The app may still ignore the command.");
                }
                remedy.ForeColor=warn?Attention:LightText;remedy.Text=text;
            }

            public void RefreshLive() {
                SamplePerformance();
                FlushRows();
                var d=desk;
                var stats=d.midi.Inbox.State;
                conflict=d.midi.NeedsConfirmation?1:0;
                absent=d.midi.Online?0:1;
                connected=d.midi.Online?1:0;configured=1;
                foreach(var e in d.extras)if(e!=null && e.Layout!=null) {
                    var q=e.Midi.Inbox.State;configured++;
                    if(e.Midi.Online)connected++;
                    else if(absent==0)absent=e.Slot+2;
                    if(conflict==0&&e.Midi.NeedsConfirmation)conflict=e.Slot+2;
                    stats.Overruns+=q.Overruns;stats.Pending+=q.Pending;
                    stats.Cancelled+=q.Cancelled;stats.Stale+=q.Stale;
                    stats.Peak=Math.Max(stats.Peak,q.Peak);
                }
                if(d.linkFailed||d.connecting)connected=0;
                transport.ForeColor=stats.Overruns!=0||conflict!=0?Attention:TextColor;
                transport.Text=(configured>1?connected+" / "+configured+" online":T("Sessione ","Session ")+stats.Session)+
                    T("    /    Coda ","    /    Queue ")+stats.Pending+" · "+T("picco ","peak ")+stats.Peak+
                    T("    /    Scartati ","    /    Discarded ")+(stats.Cancelled+stats.Stale)+
                    T("    /    Saturazioni ","    /    Overflows ")+stats.Overruns;
                inputs.Enabled=!d.linkFailed&&!d.connecting&&!d.inDialog;
                reconnect.Enabled=!d.connecting&&!d.inDialog;
                reconnect.Text=d.connecting?d.MonitorCaption:T("Ricollega","Reconnect");
                test.Text=d.MonitorCaption;
                test.Visible=!d.linkFailed;
                test.Enabled=!d.inDialog&&!d.connecting;
                pause.Text=Paused?T("Riprendi registro","Resume log"):T("Pausa registro","Pause log");
                logTitle.ForeColor=Paused?Attention:TextColor;
                logTitle.Text=(Paused?T("Registro in pausa","Log paused"):T("Registro","Event log"))+
                    "    /    "+total+(total==1?T(" evento"," event"):T(" eventi"," events"));
                bool blank=Count==0;
                history.Visible=!blank;empty.Visible=blank;clear.Enabled=!blank;
                empty.Text=Paused?T("Registrazione sospesa","Logging paused"):
                    connected==0?T("Nessun evento registrato","No events recorded"):
                    T("In attesa del primo segnale MIDI…","Waiting for the first MIDI event…");
                Guidance(stats.Overruns);
                RefreshStrip();
            }

            protected override void Dispose(bool disposing) {
                if(disposing&&!IsDisposed) {
                    pulse.Stop();
                    if(mono!=null)mono.Dispose();
                    if(bodyFont!=null)bodyFont.Dispose();
                    if(section!=null)section.Dispose();
                }
                base.Dispose(disposing);
            }
        }
        // One paint for the whole readout. A status tick with no new values
        // does not invalidate either the readout or the owner-drawn rows.
        sealed class DiagnosticStrip:Control {
            readonly float scale;
            readonly bool hc;
            readonly Font small,body,headline,mode;
            string state="",actions="",count="",context="",detail="",result="";
            bool offline,testing,warning;
            internal DiagnosticStrip(float factor,bool high) {
                scale=factor;hc=high;
                SetStyle(ControlStyles.SupportsTransparentBackColor|ControlStyles.UserPaint|
                    ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
                BackColor=Color.Transparent;
                small=new Font("Segoe UI Semibold",13f*factor,GraphicsUnit.Pixel);
                body=new Font("Segoe UI",15f*factor,GraphicsUnit.Pixel);
                headline=new Font("Segoe UI Semibold",17f*factor,GraphicsUnit.Pixel);
                mode=new Font("Segoe UI Semibold",18f*factor,GraphicsUnit.Pixel);
                AccessibleRole=AccessibleRole.StaticText;
            }
            internal void UpdateText(string name,string action,string ports,string info,string title,string outcome,
                bool problem,bool paused,bool caution) {
                if(name==state && action==actions && ports==count && info==context && title==detail && outcome==result &&
                   problem==offline && paused==testing && caution==warning)return;
                state=name;actions=action;count=ports;context=info;detail=title;result=outcome;
                offline=problem;testing=paused;warning=caution;
                AccessibleName=state+"   "+actions+"   "+count;
                AccessibleDescription=context+"   "+detail+"   "+result;
                Invalidate();
            }
            int P(int n){return (int)Math.Round(n*scale);}
            Rectangle Area(int x,int y,int w,int h){return new Rectangle(P(x),P(y),P(w),P(h));}
            protected override void OnPaint(PaintEventArgs e) {
                if(Width<4||Height<4)return;
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var r=new Rectangle(1,1,Width-3,Height-4);
                Color ink=hc?SystemColors.WindowText:C(0xf4f6fb);
                Color dim=hc?ink:C(0xc0cbd8);
                Color alert=hc?ink:C(0xffc478);
                Color accent=hc?ink:offline?C(0xff9f9e):testing?alert:C(0x97e9ca);
                if(hc){g.FillRectangle(SystemBrushes.Window,r);g.DrawRectangle(SystemPens.WindowText,r);}
                else {
                    int radius=P(12);
                    var rim=r;rim.Offset(0,1);
                    using(var path=StudioChrome.Round(rim,radius))
                    using(var p=new Pen(Color.FromArgb(180,Color.White),2))g.DrawPath(p,path);
                    StudioChrome.Box(g,r,radius,C(0x2a2e35),C(0x161a1f),C(0x14181b));
                }
                using(var p=new Pen(hc?ink:Color.FromArgb(59,Color.White)))g.DrawLine(p,P(195),P(16),P(195),Height-P(17));
                int x=P(25),y=P(28),d=P(5);
                if(!hc)using(var halo=new SolidBrush(Color.FromArgb(29,accent)))g.FillEllipse(halo,x-2*d,y-2*d,4*d,4*d);
                using(var light=new SolidBrush(accent))g.FillEllipse(light,x-d,y-d,2*d,2*d);
                StudioChrome.Print(g,state,mode,Area(40,11,149,33),ink,false);
                StudioChrome.Print(g,actions,body,Area(20,43,169,27),testing||offline?dim:accent,false);
                StudioChrome.Print(g,count,small,Area(20,73,170,26),offline?accent:dim,false);
                StudioChrome.Print(g,context,small,Area(217,12,674,25),dim,false);
                StudioChrome.Print(g,detail,headline,Area(217,38,674,35),ink,false);
                StudioChrome.Print(g,result,body,Area(217,73,674,27),warning?alert:dim,false);
            }
            protected override void Dispose(bool disposing) {
                if(disposing&&!IsDisposed){small.Dispose();body.Dispose();headline.Dispose();mode.Dispose();}
                base.Dispose(disposing);
            }
        }

        sealed class ReportWindow:StudioToolWindow {
            readonly Font mono;
            internal ReportWindow(Desk owner,string report,float previewScale=0):base(owner,774,518,500,previewScale) {
                Text="MiVol   /   "+T("Resoconto MIDI","MIDI report");
                headingLabel.Text=T("Resoconto MIDI","MIDI report");
                Note(T("Verifica i dati prima di condividerli. Il testo contiene fino a 64 eventi MIDI e omette nomi delle app, scorciatoie e nomi delle porte.",
                    "Review the data before sharing. The text contains up to 64 MIDI events. App names, shortcuts and port names are omitted."),25,72,722,53,0,true);
                mono=new Font("Consolas",14*factor,GraphicsUnit.Pixel);
                var body=Put(new TextBox{ReadOnly=true,Multiline=true,BackColor=high?SystemColors.Window:C(0x20252b),
                    ForeColor=high?SystemColors.WindowText:C(0xe4edf7),Font=mono,ScrollBars=ScrollBars.Vertical,
                    Text=report,AccessibleName=Text,BorderStyle=BorderStyle.FixedSingle},24,136,726,287);
                var state=Note(T("Nessun invio automatico","Nothing is sent automatically"),24,453,369,50,1,true);
                ActiveControl=Key(T("Chiudi","Close"),406,458,132,42,Close);
                Key(T("Copia testo","Copy text"),547,458,203,42,delegate {
                    try {
                        Clipboard.SetText(body.Text);
                        state.ForeColor=Good;state.Text=T("Copiato negli appunti","Copied to clipboard");
                    } catch(System.Runtime.InteropServices.ExternalException) {
                        body.Focus();body.SelectAll();state.ForeColor=Attention;
                        state.Text=T("Appunti occupati. Riprova con Ctrl+C.","Clipboard busy. Try Ctrl+C.");
                    }
                },true);
            }
            protected override void Dispose(bool disposing) {
                if(disposing&&!IsDisposed&&mono!=null)mono.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
