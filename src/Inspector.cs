using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        bool applied;
        void OpenInspector() {
            if(inDialog)return;
            if(inspector!=null) { inspector.Activate();return; }
            inspector=new Inspector(this);
            inspector.FormClosed+=delegate { inspector=null; Invalidate(); };
            inspector.Show(this); Invalidate();
        }

        void SetMonitor(bool enabled) {
            if(!Hosted && monitor && !enabled && !profile.Bindings.Any(b=>b.Target=="softmaster"))audio.Software.Restore(audio.Channels);
            midi.Inbox.DiscardPending();DiscardExtras();
            monitor=enabled;if(Hosted)Request(new {op="monitor",enabled=enabled});editing=false;drag=-1;Capture=false;ResetInput();
            Say(monitor?L.T("Prova MIDI   ·   Muovi o premi un controllo.","MIDI test   ·   Move or press a control."):
                L.T("Prova terminata   ·   Mixer e scorciatoie attivi.","Test ended   ·   Mixer and shortcuts active."));
        }

        void Receive(int data) {
            var p=profile.Custom || layoutEditor!=null?Packet.Universal(data):Packet.Decode(data,Midi.IsMini(midi.Status),layer);
            if(p!=null)OnPacket(p);
            else if(inspector!=null && !inspector.Paused && (data&0xf0)<0xf0)
                inspector.Unsupported(data);
        }

        internal void OnPacket(Packet p) {
            var view=inspector;
            if(p==null || view==null || view.Paused) { Dispatch(p);return; }
            view.Result=null; applied=false;
            Dispatch(p);
            if(inspector==view)view.Record(p);
        }

        sealed class Inspector:ToolWindow {
            public bool Paused;
            public string Result;
            public const int Limit=64;
            sealed class Entry {
                public string Time,Input,Route,Outcome,ShortInput,ShortRoute,Signal;
                public uint Session;
                public int Port;
                public bool Release,Warning;
                public override string ToString() {return Time+"    "+Input+"    "+Route+"    "+Outcome;}
            }
            readonly Queue<Entry> pending=new Queue<Entry>(Limit);
            readonly Label info,mode,summary,description,transport,performance;
            readonly Button pause,test;
            readonly ListBox history;
            int total;
            Entry latest;
            public Inspector(Desk d):base(d,778,598,100) {
                Text="MiVol   /   "+L.T("Diagnostica","Diagnostics");
                LineOfText(L.T("Diagnostica MIDI","MIDI diagnostics"),23,16,240,40,Ink,2);
                ActionButton(L.T("Resoconto","Report"),277,19,128,ShowReport);
                pause=ActionButton("",414,19,116,delegate{Paused=!Paused;RefreshLive();});
                ActionButton(L.T("Pulisci","Clear"),539,19,90,Clear);
                ActionButton(L.T("Ricollega","Reconnect"),638,19,116,delegate{d.ReconnectAll(true);});
                info=LineOfText("",23,64,730,26,Dim,1);
                mode=LineOfText("",23,98,546,28,Mint,1);
                test=ActionButton("",580,94,174,delegate{d.SetMonitor(!d.monitor);RefreshLive();});
                summary=LineOfText("",23,134,732,30,Ink);
                description=LineOfText("",23,162,732,44,Dim);
                LineOfText(L.T("ORA","TIME"),29,211,97,23,Dim,1);
                LineOfText("MIDI",131,211,140,23,Dim,1);
                LineOfText(L.T("ASSEGNAZIONE","MAPPING"),273,211,176,23,Dim,1);
                LineOfText(L.T("ESITO","RESULT"),454,211,270,23,Dim,1);
                history=Put(new ListBox { BorderStyle=BorderStyle.None,BackColor=Panel,ForeColor=Ink,
                    IntegralHeight=false,HorizontalScrollbar=false,ItemHeight=Px(30),DrawMode=DrawMode.OwnerDrawFixed,
                    AccessibleName=L.T("Ultimi eventi MIDI","Latest MIDI events") },26,238,728,212);
                history.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                    if(e.Index<0)return;
                    bool highlight=(e.State&DrawItemState.Selected)!=0;
                    var entry=(Entry)history.Items[e.Index];
                    using(var brush=new SolidBrush(highlight?C(0x30414d):e.Index%2==0?Panel:Bg))
                        e.Graphics.FillRectangle(brush,e.Bounds);
                    var color=entry.Release?Dim:Ink;
                    Cell(e,entry.Time,4,99,Dim);
                    Cell(e,entry.ShortInput,105,141,color);
                    Cell(e,entry.ShortRoute,247,179,color);
                    Cell(e,entry.Outcome,428,275,entry.Release?Dim:entry.Warning?Amber:Mint);
                };
                history.SelectedIndexChanged+=delegate{if(history.SelectedItem!=null)Detail((Entry)history.SelectedItem);};
                transport=LineOfText("",23,456,730,31,Dim,1);
                performance=LineOfText("",23,488,730,31,Mint,1);
                LineOfText(L.T("64 eventi in memoria. «Inviato» conferma l’invio, non l’esecuzione nell’app.",
                    "64 events in memory. Sent means dispatched. The app may still ignore it."),23,544,603,36,Dim,1);
                ActionButton(L.T("Chiudi","Close"),638,544,116,Close);
                pulse.Tick+=delegate {RefreshLive();}; Clear();pulse.Start();
            }
            void Cell(DrawItemEventArgs e,string text,int x,int w,Color color) {
                TextRenderer.DrawText(e.Graphics,text,Font,new Rectangle(Px(x),e.Bounds.Top,Px(w),e.Bounds.Height),color,
                    TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            }
            public string Outcome {get{return description.Text;}}
            public int Count { get {return history.Items.Count;} }
            public void Clear() {
                total=0;pending.Clear();history.Items.Clear();latest=null;
                description.ForeColor=Dim;
                summary.Text=L.T("Muovi una manopola o premi un tasto","Move a knob or press a button");
                description.Text=L.T("Attiva Prova MIDI per controllare i segnali senza modificare il volume o inviare scorciatoie.",
                    "Use MIDI test to check input without changing volume or sending shortcuts.");
                RefreshLive();
            }
            public void Unsupported(int data,ExtraInput extra=null) {
                var address=(data&255).ToString("X2")+" "+((data>>8)&127).ToString("X2");
                if((data&0xf0)!=0xc0 && (data&0xf0)!=0xd0)address+=" "+((data>>16)&127).ToString("X2");
                Add(new Entry{Input=address,ShortInput=address,Signal="ignored",Route="—",ShortRoute="—",Warning=true,
                    Outcome=extra!=null || desk.profile.Custom?L.T("Usa Note, CC o Pitch Bend.","Use Note, CC or Pitch Bend."):L.T("Messaggio MIDI ignorato. Usa Note o CC.","MIDI message ignored. Use Note or CC.")},extra);
            }
            public void Record(Packet p) {
                var d=desk;
                int index=p.Bank.HasValue?-1:d.profile.Match(p.Input);
                var b=index<0?null:d.profile.At(index);
                bool release=!p.Press && (p.Bank.HasValue || (index>=0?!d.profile.Dial(index):p.Input.StartsWith("Note:")));
                string route=p.Bank.HasValue?"Layer "+(p.Bank==0?"A":"B"):b==null?L.T("Non assegnato","Unmapped"):
                    (d.profile.Custom?"MIDI":index<33?"A":"B")+"   /   "+d.profile.LabelAt(index)+"   ·   "+b.Target;
                string result=d.inDialog?L.T("Editor aperto. Azioni sospese.","Editor open. Actions suspended."):
                    release && Result==null?L.T("Rilascio","Release"):
                    b!=null && b.Target==""?L.T("Nessuna azione. Scegli Modifica.","No action. Select Edit."):
                    b==null && !p.Bank.HasValue?L.T("Usa Modifica e poi MIDI Learn.","Use Edit and MIDI Learn."):
                    d.monitor?L.T("Prova MIDI   /   Nessuna azione inviata.","MIDI test   /   No action sent."):
                    Result??L.T("Pressione ripetuta ignorata","Repeated press ignored");
                if(!d.monitor && !d.inDialog && b!=null && d.profile.Dial(index) && (d.profile.Custom || index/33==d.layer) &&
                    b.Target!="master" && b.Target!="softmaster" && !d.waiting[index] && d.levels[d.profile.Custom?index:index%33]!=null && d.applied) {
                    var current=d.levels[d.profile.Custom?index:index%33];
                    result=L.T("Volume rilevato   /   ","Observed volume   /   ")+Math.Round(current.Value*100)+"%"+
                        (current.Muted?L.T("   ·   Muto","   ·   Muted"):"");
                }
                bool warning=!p.Bank.HasValue && !release && (b==null || b.Target=="" ||
                    (!d.monitor && !d.inDialog && d.profile.Dial(index) && (!d.applied ||
                    (b.Target=="master" && d.audio.FixedVolume) || (b.Target=="softmaster" &&
                    (d.audio.Software.Applied==0 || !String.IsNullOrEmpty(d.audio.Software.Error))))));
                string address=p.Physical==null?p.Input:p.Physical+(p.Input==null?"":" → "+p.Input);
                string value=p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):p.Value.ToString();
                Add(new Entry{Input=address+"  ["+value+"]",
                    Signal=(p.Bank.HasValue?"layer":b==null?"unmapped":d.profile.Dial(index)?"continuous":"button")+
                        (release?" up":p.Press && (p.Bank.HasValue || (index>=0 && !d.profile.Dial(index)))?" down":""),
                    ShortInput=(p.Physical??p.Input)+" ["+value+"]",ShortRoute=route.Split('·')[0],
                    Route=route,Outcome=result,Release=release && Result==null,Warning=warning});
            }
            public void RecordExtra(ExtraInput extra,Packet p,int index) {
                var cell=index<0?null:extra.Layout.Items[index];
                bool release=!p.Press && (cell==null?p.Input.StartsWith("Note:"):!cell.Continuous);
                string address=p.Input+" ["+p.Value+"]";
                string label=cell==null?L.T("Non assegnato","Unmapped"):cell.Map.Name==""?cell.Caption:cell.Map.Name;
                string result=release?L.T("Rilascio","Release"):cell==null || cell.Map.Target==""?
                    L.T("Configura con F4","Configure in F4"):desk.monitor?L.T("Prova MIDI","MIDI test"):
                    Result??L.T("Pressione ripetuta ignorata","Repeated press ignored");
                Add(new Entry{Input=address,ShortInput=address,ShortRoute=label,
                    Route=label+(cell==null?"":"   ·   "+cell.Map.Target),Outcome=result,Release=release,
                    Signal=cell==null?"unmapped":cell.Continuous?"continuous":release?"button up":"button down",
                    Warning=cell==null || cell.Map.Target==""},extra);
            }
            void Add(Entry item,ExtraInput extra=null) {
                item.Port=extra==null?1:extra.Slot+2;
                item.Session=(extra==null?desk.midi:extra.Midi).Inbox.State.Session;
                item.ShortRoute="IN "+item.Port+"   /   "+item.ShortRoute;
                item.Time=DateTime.Now.ToString("HH:mm:ss.fff");
                if(pending.Count==Limit)pending.Dequeue();
                pending.Enqueue(item);total++;
            }
            // Construct from a fixed set of fields. Route, Outcome and device names
            // can include local apps, key combinations and personal labels.
            internal string ReportText() {
                RefreshLive();
                var stats=desk.midi.Inbox.State;
                var text=new StringBuilder();
                text.AppendLine("MiVol "+Application.ProductVersion+" | MIDI diagnostics");
                text.AppendLine((desk.midi.Online?"Online":"Offline")+" | "+
                    (desk.profile.Custom?"Custom layout":"X-TOUCH MINI layout")+" | "+
                    (desk.monitor?"MIDI test":"Mixer")+(desk.midi.NeedsConfirmation?" | Ambiguous input":""));
                text.AppendLine("IN 1 | Session "+stats.Session+" | Queue "+stats.Pending+" | Peak "+stats.Peak+
                    " | Stale "+stats.Stale+" | Cancelled "+stats.Cancelled+" | Overflows "+stats.Overruns);
                foreach(var e in desk.extras)if(e!=null && e.Layout!=null) {
                    var q=e.Midi.Inbox.State;
                    text.AppendLine("IN "+(e.Slot+2)+(e.Midi.Online?" Online":" Offline")+
                        (e.Midi.NeedsConfirmation?" Ambiguous":"")+" | Session "+q.Session+" | Queue "+q.Pending+
                        " | Peak "+q.Peak+" | Stale "+q.Stale+" | Cancelled "+q.Cancelled+" | Overflows "+q.Overruns);
                }
                text.AppendLine();
                text.AppendLine("Recent events (oldest first)");
                for(int i=history.Items.Count-1;i>=0;i--) {
                    var item=(Entry)history.Items[i];
                    text.AppendLine("#"+item.Port+"."+item.Session+"  "+item.ShortInput+"  "+item.Signal);
                }
                if(history.Items.Count==0)text.AppendLine("No events recorded.");
                return text.ToString();
            }
            void ShowReport() {
                using(var window=new ReportWindow(desk,ReportText()))window.ShowDialog(this);
            }
            void Detail(Entry item) {
                summary.Text="IN "+item.Port+"   /   "+item.Time+"     "+item.Input+"     "+item.Route;
                description.ForeColor=item.Warning?Amber:Dim;
                description.Text=item.Outcome;
            }
            long sampleTime=-1;
            double processTime;
            string cpu="…";
            void SamplePerformance() {
                long now=desk.uptime.ElapsedMilliseconds;
                if(sampleTime>=0 && now-sampleTime<1000)return;
                try {
                using(var process=desk.Hosted?System.Diagnostics.Process.GetProcessById(desk.remote.Pid):System.Diagnostics.Process.GetCurrentProcess()) {
                    double busy=process.TotalProcessorTime.TotalMilliseconds;
                    if(sampleTime>=0)cpu=((busy-processTime)*100/((now-sampleTime)*Environment.ProcessorCount)).ToString("0.00")+"%";
                    sampleTime=now;processTime=busy;
                    if(desk.Hosted){
                        var state=desk.remote.Latest;
                        performance.Text="Rust   /   CPU "+cpu+"   /   RAM "+(process.WorkingSet64/1048576.0).ToString("0.0")+
                            " MiB   /   MIDI p50 "+(state.p50/1000.0).ToString("0.000")+"   p95 "+(state.p95/1000.0).ToString("0.000")+" ms";
                        return;
                    }
                    var samples=new List<long>(desk.midi.Inbox.Samples());
                    foreach(var extra in desk.extras)if(extra!=null && extra.Layout!=null)samples.AddRange(extra.Midi.Inbox.Samples());
                    var times=samples.ToArray();Array.Sort(times);
                    performance.Text="CPU "+cpu+"   /   RAM "+(process.WorkingSet64/1048576.0).ToString("0.0")+" MiB   /   "+
                        L.T("MIDI → fine gestione","MIDI → dispatch end")+
                        (times.Length==0?"   —":"   p50 "+MidiInbox.Percentile(times,.5).ToString("0.00")+
                        "   p95 "+MidiInbox.Percentile(times,.95).ToString("0.00")+" ms");
                }
                } catch(ArgumentException){performance.Text="Offline";}
                  catch(InvalidOperationException){performance.Text="Offline";}
                  catch(System.ComponentModel.Win32Exception){performance.Text="Offline";}
            }
            public void RefreshLive() {
                SamplePerformance();
                var d=desk;
                var stats=d.midi.Inbox.State;
                bool uncertain=d.midi.NeedsConfirmation;
                int online=d.midi.Online?1:0,configured=1;
                foreach(var e in d.extras)if(e!=null && e.Layout!=null) {
                    var other=e.Midi.Inbox.State;configured++;
                    if(e.Midi.Online)online++;
                    uncertain|=e.Midi.NeedsConfirmation;
                    stats.Overruns+=other.Overruns;stats.Pending+=other.Pending;
                    stats.Cancelled+=other.Cancelled;stats.Stale+=other.Stale;
                    stats.Peak=Math.Max(stats.Peak,other.Peak);
                }
                transport.ForeColor=stats.Overruns!=0 || uncertain?Amber:Dim;
                transport.Text=uncertain?L.T("Lascia collegato solo il controller desiderato, verifica la porta e premi Ricollega.","Keep only the intended controller connected, verify the input, then press Reconnect."):
                    (configured>1?online+" / "+configured+" online":L.T("Sessione ","Session ")+stats.Session)+
                    L.T("    /    Coda ","    /    Queue ")+stats.Pending+" · "+L.T("picco ","peak ")+stats.Peak+
                    L.T("    /    Scartati ","    /    Discarded ")+(stats.Cancelled+stats.Stale)+
                    L.T("    /    Saturazioni ","    /    Overflows ")+stats.Overruns;
                info.Text=(configured>1?"IN 1   /   ":"")+d.midi.Status+(d.profile.Custom?"   ·   MIDI":(d.mackie?"   ·   MC":d.standard?"   ·   Standard":"")+"      /      LED   "+d.ledCaption)+
                    (d.audio.FixedVolume?"      /      "+L.T("Volume fisso","Fixed volume"):String.IsNullOrEmpty(d.audio.MasterName)?"":"      /      "+d.audio.MasterName);
                pause.Text=Paused?L.T("Riprendi","Resume"):L.T("Pausa","Pause");
                test.Text=d.monitor?L.T("Termina prova","End MIDI test"):L.T("Prova MIDI","MIDI test");
                mode.ForeColor=d.monitor||Paused?Amber:Mint;
                mode.Text=(Paused?L.T("REGISTRO IN PAUSA","LOG PAUSED"):d.AnyOnline?"LIVE":"OFFLINE")+"    /    "+total+
                    "    /    "+(d.inDialog?"EDITOR":d.monitor?L.T("PROVA MIDI","MIDI TEST"):L.T("AZIONI ATTIVE","ACTIONS ACTIVE"));
                if(pending.Count==0)return;
                history.BeginUpdate();
                while(pending.Count>0) {
                    var item=pending.Dequeue();
                    if(!item.Release || latest==null)latest=item;
                    if(history.Items.Count>=Limit)history.Items.RemoveAt(Limit-1);
                    history.Items.Insert(0,item);
                }
                history.ClearSelected(); history.TopIndex=0;history.EndUpdate();Detail(latest);
            }
        }

        sealed class ReportWindow:ToolWindow {
            internal ReportWindow(Desk owner,string report):base(owner,702,478,500) {
                Text="MiVol   /   "+L.T("Resoconto MIDI","MIDI report");
                LineOfText(L.T("Resoconto MIDI","MIDI report"),24,12,655,44,Ink,2);
                LineOfText(L.T("Fino a 64 eventi. Controlla i valori prima di condividerli. App, scorciatoie e nomi delle porte restano fuori dal testo.",
                    "Up to 64 events. Review the values before sharing. Apps, shortcuts and port names are omitted."),24,58,655,54,Dim);
                var body=Put(new TextBox{ReadOnly=true,Multiline=true,BackColor=Panel,ForeColor=Ink,
                    ScrollBars=ScrollBars.Vertical,Text=report,AccessibleName=Text,BorderStyle=BorderStyle.FixedSingle},24,120,654,278);
                var state=LineOfText(L.T("Nessun invio automatico","Nothing is sent automatically"),24,412,310,46,Dim,1);
                ActiveControl=ActionButton(L.T("Chiudi","Close"),344,417,123,Close);
                ActionButton(L.T("Copia testo","Copy text"),478,417,200,delegate {
                    try {
                        Clipboard.SetText(body.Text);
                        state.ForeColor=Mint;state.Text=L.T("Copiato negli appunti","Copied to clipboard");
                    } catch(System.Runtime.InteropServices.ExternalException) {
                        body.Focus();body.SelectAll();state.ForeColor=Amber;
                        state.Text=L.T("Appunti occupati. Riprova con Ctrl+C.","Clipboard busy. Try Ctrl+C.");
                    }
                },true);
            }
        }
    }
}
