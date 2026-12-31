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

        void RequireTest(bool mainInput) {
            if(mainInput)L.Guided=true;
            L.PendingTest=true;L.Save();
            SetMonitor(true);
        }

        void SetMonitor(bool enabled) {
            if(linkFailed){RecoverEngine();return;}
            if(!Hosted && monitor && !enabled && !profile.Bindings.Any(b=>b.Target=="softmaster"))audio.Software.Restore(audio.Channels);
            midi.Inbox.DiscardPending();DiscardExtras();
            if(Hosted) {
                if(!Request(new {op="monitor",enabled=enabled}) || monitor!=enabled)return;
            } else monitor=enabled;
            if(!monitor && L.PendingTest){L.PendingTest=false;L.Save();}
            editing=false;drag=-1;Capture=false;ResetInput();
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

        sealed partial class Inspector:StudioToolWindow {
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
                    b!=null && b.Target==""?L.T("Nessuna azione. Apri Mappa.","No action. Open Map."):
                    b==null && !p.Bank.HasValue?L.T("Apri Mappa e poi MIDI Learn.","Open Map and then MIDI Learn."):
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
                string result=desk.inDialog?L.T("Editor aperto. Azioni sospese.","Editor open. Actions suspended."):
                    release?L.T("Rilascio","Release"):cell==null || cell.Map.Target==""?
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
            long sampleTime=-1;
            double processTime;
            string cpu="…";
            void SamplePerformance() {
                if(desk.linkFailed) {
                    sampleTime=-1;cpu="…";
                    performance.Text=desk.connecting?desk.MonitorCaption:L.T("Motore scollegato · Premi Ricollega per ripartire in Prova MIDI","Engine offline · Reconnect to restart in MIDI test");
                    return;
                }
                if(preview || !Visible)return;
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
                            " MiB   /   MIDI "+(state==null || state.seen==0?"—":"p50 "+(state.p50/1000.0).ToString("0.000")+"   p95 "+(state.p95/1000.0).ToString("0.000")+" ms");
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
        }
    }
}
