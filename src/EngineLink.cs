using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace MiVol {
    // The engine never calls into the editor. Each reply is a snapshot plus
    // a bounded, best-effort batch for the inspector and volume overlay.
    sealed class EngineLink:IDisposable {
        public class Port {
            public bool online{get;set;} public bool conflict{get;set;}
            public string name{get;set;} public uint session{get;set;}
            public int peak{get;set;} public int pending{get;set;}
            public long drops{get;set;} public long stale{get;set;}
        }
        public class Status {
            public Port[] ports{get;set;} public string[] names{get;set;}
            public bool led{get;set;} public bool mc{get;set;} public bool standard{get;set;} public int effect{get;set;}
            public float gain{get;set;} public int applied{get;set;} public bool audioError{get;set;} public bool invalidProfile{get;set;}
            public int undo{get;set;} public long seen{get;set;} public long missed{get;set;}
            public long p50{get;set;} public long p95{get;set;}
        }
        public class Signal {
            public int i{get;set;} public int raw{get;set;} public ulong word{get;set;}
            public bool manual{get;set;} public int idx{get;set;} public int? bank{get;set;} public string result{get;set;}
            public object[] change{get;set;} public string hint{get;set;}
            public bool hold{get;set;} public bool reload{get;set;} public uint session{get;set;}
        }
        public class Reply {
            public int protocol{get;set;} public bool monitor{get;set;} public int layer{get;set;}
            public Status state{get;set;} public Signal[] events{get;set;}
        }
        [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle h,out int pid);
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        readonly NamedPipeClientStream stream;
        readonly StreamReader reader;
        public readonly int Pid;
        public readonly bool Lab;
        public Status Latest;
        public EngineLink(bool monitor,bool mc,bool lab=false) {
            Lab=lab;
            var exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,lab?"LabEngine.exe":"MiVolEngine.exe");
            if(!File.Exists(exe))throw new FileNotFoundException(exe);
            string pipe;
            using(var self=Process.GetCurrentProcess())pipe="MiVol.09."+(lab?"Lab":"Live")+"."+self.SessionId;
            stream=new NamedPipeClientStream(".",pipe,PipeDirection.InOut,PipeOptions.Asynchronous,
                System.Security.Principal.TokenImpersonationLevel.Identification);
            try {
                try {stream.Connect(60);}
                catch(TimeoutException) {
                    using(var launch=Process.Start(new ProcessStartInfo(exe,(monitor?"--monitor ":"")+(mc?"--mc":"")){
                        UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)})){}
                    stream.Connect(4500);
                }
                if(!GetNamedPipeServerProcessId(stream.SafePipeHandle,out Pid))throw new IOException("Engine PID");
                using(var server=Process.GetProcessById(Pid))
                    if(!String.Equals(server.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                        throw new IOException(L.T("Chiudi prima la versione precedente.","Exit the previous version first."));
                reader=new StreamReader(stream,new UTF8Encoding(false),false,8192,true);
            } catch {stream.Dispose();throw;}
        }
        public Reply Exchange(object request) {
            var data=Encoding.UTF8.GetBytes(json.Serialize(request)+"\n");
            if(data.Length>131072)throw new IOException("Message too large");
            var sent=stream.WriteAsync(data,0,data.Length);
            if(!sent.Wait(2200))throw new TimeoutException("Engine write");
            var input=reader.ReadLineAsync();
            if(!input.Wait(2200))throw new TimeoutException("Engine reply");
            if(input.Result==null)throw new EndOfStreamException();
            var response=json.Deserialize<Reply>(input.Result);
            if(response==null || response.protocol!=1)throw new IOException("Protocol mismatch");
            if(response.state!=null)Latest=response.state;
            return response;
        }
        bool closed;
        public void Dispose(){
            if(closed)return;
            closed=true;stream.Dispose();if(reader!=null)reader.Dispose();
        }
    }

    partial class Desk {
        EngineLink remote;
        readonly Timer remoteClock=new Timer{Interval=45};
        bool detach,linkFailed,receiving,connecting;
        string MonitorCaption {
            get {
                if(connecting)return L.T("Collegamento…","Connecting…");
                if(linkFailed)return L.T("Ricollega","Reconnect");
                return monitor?L.T("Termina prova","End test"):L.T("Prova MIDI","MIDI test");
            }
        }
        bool Hosted {get{return remote!=null;}}
        internal void AttachEngine(bool mc) {
            if(!File.Exists(Profile.PathName)) {
                // Capture an initial profile even if the editor never opens again.
                var sound=new Audio();
                try {sound.Refresh();if(sound.Read("sonar:Media")!=null)profile=Profile.Factory(true);}
                finally {sound.Dispose();}
                AppCatalog apps=AppCatalog.Read(new string[0]);
                if(apps.Items.Any())apps.RemoveUnavailable(profile);
                profile.Save(Profile.PathName);
            }
            remote=new EngineLink(monitor,mc);
            BindInputs();
            midi.Port=ActivePort;
            var hello=remote.Exchange(new {hello=1,monitor=monitor,window=Handle.ToInt64()});
            if(hello.state==null)throw new IOException("Engine handshake");
            Mirror(hello,true);
            remoteClock.Tick+=delegate {
                remoteClock.Interval=Visible||inDialog||inspector!=null?350:1500;
                Request(new {op="poll"});
            };
            remoteClock.Start();
        }
        bool Request(object command,bool manualMute=false) {
            if(!Hosted || linkFailed || receiving)return false;
            try {
                var response=remote.Exchange(command);
                receiving=true;Mirror(response,false,manualMute);return true;
            } catch(Exception e) {
                MarkOffline(e);
                return false;
            } finally {receiving=false;}
        }
        void MarkOffline(Exception error) {
            remoteClock.Stop();
            remote.Dispose();
            linkFailed=true;monitor=true;
            ResetInput();DiscardExtras();
            midi.Online=false;leds.Connected=false;
            midi.Status=L.T("Motore scollegato","Engine offline");
            foreach(var input in extras)if(input!=null) {
                input.Midi.Online=false;input.Midi.Status=midi.Status;
            }
            Say(midi.Status+" · "+error.GetBaseException().Message);
            if(trayIcon!=null){
                trayIcon.Text="MiVol · "+midi.Status;
                trayIcon.ShowBalloonTip(3000,"MiVol",midi.Status+" · F2",ToolTipIcon.Warning);
            }
            Invalidate();
        }

        // Reconnect only on request. Launch and handshake can take several seconds.
        // Never replay the command that failed, even if it may have reached Windows.
        async void RecoverEngine() {
            if(!linkFailed || connecting || inDialog || quit)return;
            connecting=true;Invalidate();
            bool lab=remote.Lab,mc=preferMC;
            long window=Handle.ToInt64();
            EngineLink candidate=null;
            try {
                var hello=await System.Threading.Tasks.Task.Run(delegate {
                    candidate=new EngineLink(true,mc,lab);
                    return candidate.Exchange(new {hello=1,monitor=true,recover=true,window=window});
                });
                if(quit || IsDisposed)return;
                if(!hello.monitor || hello.state==null || hello.state.invalidProfile)
                    throw new InvalidDataException(L.T("Controlla il profilo salvato.","Check your saved profile."));
                if(inDialog)throw new InvalidOperationException(L.T("Chiudi la configurazione e riprova.","Close setup and retry."));
                var saved=Profile.Load(Profile.PathName);
                remote=candidate;candidate=null;linkFailed=false;
                profile=saved;LoadSurface();BindInputs();midi.Port=ActivePort;
                observedSession=0;wasOnline=false;
                Mirror(hello,true);
                remoteClock.Interval=45;remoteClock.Start();
                nextScan=DateTime.MinValue;
                Say(L.T("Motore collegato · Prova MIDI attiva","Engine connected · MIDI test active"));
                if(trayIcon!=null)trayIcon.Text="MiVol · "+midi.Status.Substring(0,Math.Min(45,midi.Status.Length));
            } catch(Exception error) {
                if(!quit && !IsDisposed)MarkOffline(error);
            } finally {
                if(candidate!=null)candidate.Dispose();
                connecting=false;
                if(!quit && !IsDisposed)Invalidate();
            }
        }
        void Mirror(EngineLink.Reply reply,bool initial=false,bool manualMute=false) {
            int previousLayer=layer;
            bool layerChange=layer!=reply.layer && !initial && !profile.Custom;
            if(layer!=reply.layer || monitor!=reply.monitor) {
                drag=-1;flash=-1;
                if(Capture)Capture=false;
            }
            if(monitor!=reply.monitor){monitor=reply.monitor;ResetInput();Invalidate();}
            var state=reply.state;
            if(state!=null){
                midi.Ports=state.names.Where(x=>x!="").ToArray();
                for(int i=0;i<4;i++){
                    var port=i==0?midi:extras[i-1]==null?null:extras[i-1].Midi;
                    if(port==null)continue;
                    var item=state.ports[i];
                    port.Online=item.online;port.Status=item.name;port.NeedsConfirmation=item.conflict;
                    port.Inbox.Mirror(item);
                }
                CheckConnection();mackie=state.mc;standard=state.standard;leds.Connected=state.led;
                audio.Software.Mirror(state);
                if(state.invalidProfile)Say(L.T("Profilo non valido · Azioni sospese","Invalid profile · Actions paused"));
                else if(state.audioError)Say(L.T("Master app · controlla le sessioni","App master · check sessions"));
            }
            if(layer!=reply.layer){layer=reply.layer;UpdateLevels();Invalidate();}
            if(!layerChange && (reply.events==null || reply.events.Length==0))return;
            gatheringIndicators=true;
            IndicatorValue? pending;
            try {
                // The mixer uses the final snapshot. Replay only the display
                // transitions in wire order, keeping the mixer on its real bank.
                int bank=previousLayer;
                if(reply.events!=null)foreach(var e in reply.events) {
                    int next=IndicatorEvents.EventBank(e,bank);
                    if(!initial && next!=bank)ShowLayer(next);
                    bank=next;
                    // A manual command was issued from the previously drawn mixer.
                    ShowEvent(e,manualMute,e.manual?previousLayer:bank);
                }
                // A layer key on the desktop changes the final snapshot without
                // emitting a separate MIDI packet. It follows already queued MIDI.
                if(!initial && bank!=reply.layer)ShowLayer(reply.layer);
            } finally {gatheringIndicators=false;pending=indicatorBuffer.Take();}
            if(pending.HasValue)DisplayIndicator(pending.Value);
        }
        internal static bool CurrentSignal(Midi input,uint session) {
            return input!=null && session!=0 && input.Online && !input.NeedsConfirmation && input.Inbox.State.Session==session;
        }
        void ShowEvent(EngineLink.Signal e,bool manualMute=false,int? eventBank=null) {
            if(e.reload){profile=Profile.Load(Profile.PathName); UpdateLevels();Invalidate();return;}
            if(e.hint!=null){
                Say(e.hint);
                if(overlayOptions.Enabled)OfferIndicator(AssignmentIndicator(e.hint,e.hold));
                else if(!Visible && trayIcon!=null)trayIcon.ShowBalloonTip(1500,"MiVol",e.hint,ToolTipIcon.None);
                return;
            }
            var extra=e.i==0?null:extras[e.i-1];
            if(e.i!=0&&extra==null)return;
            var p=Engine.Unpack(e.raw,e.word);
            int local=e.manual && e.idx>=0 && e.idx<levels.Length?e.idx:-1;
            int bank=eventBank??IndicatorEvents.EventBank(e,layer);
            int displayChannel=local>=0 && profile.Dial(Absolute(local))?local:-1;
            bool? continuous=null;
            if(p!=null&&extra==null&&!inDialog){
                touched=uptime.ElapsedMilliseconds;
                int index=p.Bank.HasValue?-1:profile.Match(p.Input);
                if(index>=0)continuous=profile.Dial(index);
                displayChannel=IndicatorEvents.Channel(index,continuous==true,profile.Custom,bank);
                if(index>=0&&(profile.Custom||index/33==layer)){
                    local=profile.Custom?index:index%33;
                    if(continuous==true){
                        var map=profile.At(index);
                        float start=incoming[index]??(levels[local]==null?.5f:levels[local].Value);
                        incoming[index]=Engine.DisplayPosition(p,map,start);
                        float target;
                        waiting[index]=IndicatorValue.TryPickup(e.result,out target);
                        if(waiting[index] && e.change==null && displayChannel>=0)
                            ShowPickup(displayChannel,incoming[index].Value,target,bank);
                    }
                    if(profile.Custom&&Visible&&monitor&&drag<0)ShowPage(grid.PageOf(index));
                    flash=local;flashEnd=DateTime.UtcNow.AddMilliseconds(450);
                } else if(displayChannel>=0 && e.change==null && overlayOptions.Enabled && overlayOptions.ShowPickup && !monitor) {
                    // An earlier bank's pickup is still a valid popup. Do not
                    // write its physical position into the active mixer.
                    float target;
                    if(IndicatorValue.TryPickup(e.result,out target))
                        ShowPickup(displayChannel,Engine.DisplayPosition(p,profile.At(index),target),target,bank);
                }
            }
            var source=extra==null?midi:extra.Midi;
            if(inDialog && p!=null && CurrentSignal(source,e.session)){
                if(studio!=null)studio.ControllerTouched();
                if(layoutEditor!=null){
                    if(layoutEditor.Source==(extra==null?midi:extra.Midi))layoutEditor.Observe(p);
                }else if(extra==null){
                    if(guide!=null)guide.Observe(p);
                    else if(editor!=null&&!p.Bank.HasValue)editor.Learn(p);
                }
            }
            applied=e.change!=null;
            if(e.change!=null){
                string id=(string)e.change[0];
                var current=new Level{Value=Convert.ToSingle(e.change[1]),Muted=(bool)e.change[2]};
                if(id=="softmaster")audio.Software.MirrorGain(current.Value);
                int channel=local>=0 && profile.Dial(Absolute(local))?local:-1;
                if(channel>=0)levels[channel]=current;
                if(extra!=null)ShowExtraValue(extra,p,id,current,e);
                else ShowLevel(id,current,displayChannel,null,IndicatorEvents.MuteAction(e,manualMute,continuous),bank);
                if(Visible&&!repaint.Enabled)repaint.Start();
            }
            else if(extra!=null && p!=null && !String.IsNullOrEmpty(e.result))ShowExtraValue(extra,p,null,null,e);
            if(inspector!=null&&!inspector.Paused&&e.session!=0){
                inspector.Result=String.IsNullOrEmpty(e.result)?null:e.result;
                if(p==null)inspector.Unsupported(e.raw,extra);
                else if(extra==null)inspector.Record(p);
                else if(extra.Layout!=null)inspector.RecordExtra(extra,p,extra.Layout.Match(p.Input));
            }
            if(Visible){
                // Let the strip show the channel name and meter for routine results.
                if(e.change!=null && local>=0 && RoutineLevel(e.result) && !Contrast) {
                    flash=local;flashEnd=DateTime.UtcNow.AddMilliseconds(450);
                } else if(!String.IsNullOrEmpty(e.result))Say(e.result);
                else if(monitor&&p!=null)Say("IN "+(e.i+1)+"   /   "+(p.Physical??p.Input)+"   ·   "+p.Value);
                Invalidate();
            }
        }
        void DetachEditor() {
            if(inDialog||!Hosted)return;
            detach=true;quit=true;Close();
        }
    }
}
