using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;
using System.Reflection;
[assembly: AssemblyTitle("MiVol")]
// Direct csc builds otherwise inherit the legacy .NET 4.0 networking defaults.
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyVersion("0.9.0.0")]
[assembly: AssemblyInformationalVersion("0.9.0-preview.2")]

namespace MiVol {
    static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
        [STAThread] static void Main(string[] args) {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool tray = args.Contains("--tray");
            using (var single = new Mutex(false,@"Local\MiVol.Editor09")) {
                bool acquired;
                try { acquired=single.WaitOne(0); } catch (AbandonedMutexException) { acquired=true; }
                if (!acquired) {
                    if (!tray) {
                        var window=FindWindow(null,Desk.Title);
                        if(window!=IntPtr.Zero)PostMessage(window,0x8101,IntPtr.Zero,IntPtr.Zero);
#if STUDIO_PROFILE
                        else {
                            L.Load();
                            MessageBox.Show(L.T("Un’altra versione di MiVol è già aperta. Per usare Studio 04, esci dall’altra versione dall’area di notifica.",
                                "Another MiVol editor is already open. To use Studio 04, exit the other version from the tray first."),"MiVol   /   Studio 04");
                        }
#endif
                    }
                    return;
                }
                L.Load();
                try { using (var form = new Desk(tray,args.Contains("--monitor"))) {
                    if(args.Contains("--mc")) form.AssumeMC();
                    if(!L.Guided)L.Save();
                    form.ScheduleWelcome(!args.Contains("--monitor"));
                    form.AttachEngine(args.Contains("--mc"));
                    Application.Run(form);
                } }
                catch(Exception ex) {
                    MessageBox.Show(L.T("Chiudi eventuali versioni precedenti ed estrai tutto lo ZIP.\n",
                        "Exit previous versions and extract the entire ZIP.\n")+ex.GetBaseException().Message,"MiVol");
                }
                finally { single.ReleaseMutex(); }
            }
        }
    }

    partial class Desk : Form {
#if STUDIO_PROFILE
        public const string Title = "MiVol Studio 04  ·  MIDI Mixer";
#else
        public const string Title = "MiVol  ·  MIDI Mixer";
#endif
        Profile profile;
        Overlay overlay;
        OverlayOptions overlayOptions=OverlayOptions.Load();
        float overlayDpi=1;
        void OpenOverlay(IWin32Window owner) {
            CancelHold();bool old=inDialog; inDialog=true;
            if(overlay!=null)overlay.Dismiss();
            try {
                using(var window=new OverlayEditor(overlayOptions,overlayDpi))
                    if(window.ShowDialog(owner)==DialogResult.OK)overlayOptions=window.Result;
            } finally { inDialog=old;pressed.Clear(); }
        }
        Midi midi;
        string ActivePort {get{return profile.Custom?Midi.CustomPort(profile.Layout.Port):profile.Port;}}
        Audio audio = new Audio();
        Level[] levels = new Level[9];
        float?[] incoming=new float?[66];
        bool[] waiting=new bool[66];
        readonly Timer repaint=new Timer { Interval=16 };
        Pickup[] pickups = new Pickup[66];
        readonly HashSet<string> pressed = new HashSet<string>();
        NotifyIcon trayIcon;
        Timer timer = new Timer();
        bool quit, startHidden, refreshing, editing, wasOnline;
        int layer, flash = -1;
        string notice="", connection="";
        DateTime until, flashEnd, nextScan;
        Editor editor;
        bool dialogOpen;
        bool inDialog {
            get {return dialogOpen;}
            set {
                if(value==dialogOpen)return;
                dialogOpen=value;
                if(Hosted)Request(new {op=value?"pause":"resume"});
                if(midi!=null)midi.Inbox.DiscardPending();
                DiscardExtras();
            }
        }
        bool monitor, mackie, preferMC;
        public void ScheduleWelcome(bool allowed) {
            // The first engine handshake must already be in test mode. On tray
            // startup OnShown is deferred until the mixer is actually opened.
            welcome=allowed && !profile.Custom && !L.Guided && !monitor;
            if(welcome || L.PendingTest)monitor=true;
        }
        public void AssumeMC() { if(profile.Custom)return; preferMC=mackie=true; }
        void PortChanged(bool online,string name) {
            wasOnline=online; connection=name;
            standard=false;
            mackie=online && preferMC && !profile.Custom && Midi.IsMini(name);
            flash=-1;
            ResetInput(); Invalidate();
        }
        readonly LedOutput leds=new LedOutput();
        readonly Stopwatch uptime=Stopwatch.StartNew();
        long touched, nextRules;
        Triggers triggers=new Triggers();
        int rule=-1, effect=-1;
        bool ledActive, standard, pollingRules;
        Lighting preview;
        LedSequence liveSequence;
        LedFrame lastLeds;
        int demo=-1;
        LightStudio studio;
        string ledCaption="";
        void Touch() {
            touched=uptime.ElapsedMilliseconds;
            if(studio!=null)studio.ControllerTouched();
            demo=-1;
            if(effect>0) SyncLights();
        }
        void SyncLights() {
            var cfg=preview??profile.Lights;
            bool ready=!profile.Custom && layoutEditor==null && cfg.Enabled && midi.Online && Midi.IsMini(midi.Status) &&
                (mackie || (!standard && (cfg.Instant || demo>=0 || liveSequence!=null)));
            string caption;
            if(!ready) {
                lastLeds=null;
                if(ledActive) leds.Publish("",null);
                ledActive=false; effect=-1;
                caption=!cfg.Enabled?L.T("Disattivati","Disabled"):standard?"Standard":L.T("Attesa MC","Awaiting MC");
            } else {
                long idle=uptime.ElapsedMilliseconds-touched;
                effect=demo>=0?demo:inDialog?0:cfg.IdleEffect(idle,rule);
                ledActive=true;
                var frame=LedFrame.Build(profile,layer,levels,audio.Read,cfg,effect);
                if(liveSequence!=null) frame.Sequence=liveSequence;
                lastLeds=frame;
                if(!Hosted)leds.Publish(midi.Status,frame);
                else if(inDialog && !receiving && (guide!=null || preview!=null || liveSequence!=null)) {
                    var values=new int[26];frame.Render(uptime.ElapsedMilliseconds,values);
                    Request(new {op="led",values=values});
                }
                caption=leds.Connected?cfg.Title(effect):leds.Status;
                if(!inDialog && rule<0 && cfg.Idle>0 && leds.Connected) {
                    if(effect==0)caption=Lighting.TimeLeft(cfg.Seconds*1000L-idle)+" · "+cfg.Title(cfg.Idle);
                    else if(effect==6)caption=L.T("Riposo","Rest");
                    else if(cfg.RestSeconds>0)caption=cfg.Title(effect)+" · "+Lighting.TimeLeft((cfg.Seconds+cfg.RestSeconds)*1000L-idle);
                }
            }
            if(caption!=ledCaption) { ledCaption=caption; Invalidate(); }
        }
        void OpenSequences() {
            inDialog=true; ResetInput();
            try {
                using(var window=new SequenceEditor(profile,seq=>{ liveSequence=seq; SyncLights(); },
                    ()=>lastLeds,()=>!profile.Lights.Enabled?L.T("LED disattivati","LEDs disabled"):standard?L.T("Richiede MC","MC required"):
                    !midi.Online?"Offline":!Midi.IsMini(midi.Status)?L.T("Porta non MC","Non-MC port"):leds.Connected?L.T("Collegati","Connected"):leds.Status)) {
                    if(window.ShowDialog(this)==DialogResult.OK) {
                        triggers=new Triggers(); nextRules=0; rule=-1;
                        Say(L.T("Sequenze salvate. Puoi usarle in Luci ed effetti.","Sequences saved. Select them in Lights and effects."));
                    }
                }
            } finally { liveSequence=null; inDialog=false; UpdateLevels(); Invalidate(); }
        }
        void OpenLights() {
            inDialog=true; ResetInput();
            try {
                using(var window=new LightStudio(profile,delegate(Lighting draft,int pattern) {
                    preview=draft; demo=pattern; SyncLights();
                },()=>lastLeds)) {
                    studio=window;
                    if(window.ShowDialog(this)==DialogResult.OK) {
                        triggers=new Triggers(); nextRules=0; rule=-1;
                        Say(L.T("Luci e regole salvate","Lights and rules saved"));
                    }
                }
            } finally { studio=null; preview=null; demo=-1; inDialog=false; UpdateLevels(); Invalidate(); }
        }
        public Desk(bool tray,bool listenOnly=false) {
            monitor=listenOnly;
            audio.Software=new SoftMaster(Path.Combine(Path.GetDirectoryName(Profile.PathName),"channel-levels.json"));
            startHidden = tray;
            Text=Title; BackColor=Bg; DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            float dpi; using (Graphics g=CreateGraphics()) dpi=g.DpiX/96f;
            overlayDpi=dpi;
            float fit=Math.Min(dpi,Math.Min((area.Width-45f)/W,(area.Height-90f)/H));
            ClientSize=new Size((int)(W*fit),(int)(H*fit));
            MinimumSize=new Size(780,490);
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            try {
                profile = File.Exists(Profile.PathName) ? Profile.Load(Profile.PathName) : null;
            } catch (Exception e) {
                monitor=true;
                MessageBox.Show(L.T("Prova MIDI attiva. Profilo non leggibile. Salva una copia prima di modificare le assegnazioni.\n","MIDI test active. Unreadable profile. Back it up before editing mappings.\n")+Profile.PathName+"\n"+e.Message, "MiVol");
            }
            profile=profile??Profile.Factory(false);
            if(profile.Custom)LoadSurface();
            midi=new Midi(WakeMidi);
            deliverMidi=DeliverMidi;quarantineMidi=QuarantineMidi;
            holdTimer.Tick+=delegate {PreviewHold();};
            repaint.Tick+=delegate { repaint.Stop(); UpdateLevels(); };
            timer.Tick+=delegate { Tick(); };
            Resize+=delegate {
                if (WindowState==FormWindowState.Minimized && !SystemAction.MinimizedByDesktop(Handle)) Background();
                Invalidate();
            };
        }
        protected override void SetVisibleCore(bool visible) {
            if (startHidden && visible) { startHidden=false; CreateHandleIfNeeded(); Begin(); visible=false; UnloadIfHidden(); }
            base.SetVisibleCore(visible);
        }
        void CreateHandleIfNeeded() { if (!IsHandleCreated) CreateHandle(); }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            System.Threading.Interlocked.Exchange(ref midiWindow,Handle);
            if(Hosted && remote.Latest!=null)Post(delegate {Request(new {op="window",window=Handle.ToInt64()});});
            RetryInputs(true);
            int dark=1; DwmSetWindowAttribute(Handle,20,ref dark,4);
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int len);
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x8110 && Hosted) {
                if(!quit && !linkFailed && remoteClock.Interval>20)remoteClock.Interval=16;
                return;
            }
            if(m.Msg>=MidiReady && m.Msg<=MidiReady+Profile.ExtraCount) {
                if(quit || midi==null)return;
                if(m.Msg==MidiReady)midi.Inbox.Drain(deliverMidi,quarantineMidi);
                else {
                    var input=extras[m.Msg-MidiReady-1];
                    if(input!=null)input.Midi.Inbox.Drain(input.Deliver,quarantineMidi);
                }
                return;
            }
            if(!Hosted && m.Msg==0x218 && midi!=null && !quit) {
                int power=m.WParam.ToInt32();
                if(power==4)PowerChange(true);
                if(power==18 || power==7)PowerChange(false);
            }
            if(m.Msg==0x8101) { Restore(); return; }
            if(!Hosted && m.Msg==0x219 && !quit && midi!=null && m.WParam.ToInt32()==7) {
                ReconnectAll(false); nextScan=DateTime.MinValue;
            }
            base.WndProc(ref m);
        }
        void Background() {
            if(inDialog) return;
            if(inspector!=null)inspector.Close();
            Capture=false; drag=-1; hover=-1; editing=false;
            Hide(); UnloadIfHidden();
        }
        void UnloadIfHidden() {
            if(Hosted && !overlayOptions.Enabled && !linkFailed)
                Post(delegate {if(!Visible && !quit)DetachEditor();});
        }
        ContextMenuStrip TrayMenu() {
            var menu=new ContextMenuStrip();
            menu.Items.Add(L.T("Apri MiVol","Open MiVol"),null,delegate { Restore(); });
            if(Hosted)menu.Items.Add(L.T("Solo motore · Chiudi interfaccia","Engine only · Close editor"),null,delegate {DetachEditor();});
            var hide=menu.Items.Add(L.T("In background","Background"),null,delegate { Background(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Guida iniziale","Setup"),null,delegate { if(!inDialog) {Restore(); OpenGuide();} });
            menu.Items.Add(L.T("Diagnostica","Diagnostics"),null,delegate { if(!inDialog) {Restore(); OpenInspector();} });
            menu.Items.Add(L.T("Feedback e profili","Feedback and profiles"),null,delegate {
                if(!inDialog){Restore();ShowFeedback(this);}
            });
            menu.Items.Add(L.T("Impostazioni","Settings"),null,delegate { if(!inDialog) { Restore(); Edit(-1); } });
            QuickMenu(menu);
            menu.Items.Add("Mini display",null,delegate { if(!inDialog)OpenOverlay(null); });
            var sequences=menu.Items.Add(L.T("Editor LED","LED editor"),null,delegate { if(!inDialog) { Restore(); OpenSequences(); } });
            var effects=menu.Items.Add(L.T("Luci ed effetti","Lights and effects"),null,delegate { if(!inDialog) { Restore(); OpenLights(); } });
            menu.Items.Add(L.T("Controller MIDI   ·   F4","MIDI controllers   ·   F4"),null,delegate {if(!inDialog){Restore();OpenInputs();}});
            var reconnect=menu.Items.Add("",null,delegate { if(!inDialog)ReconnectAll(true); });
            menu.Items.Add(new ToolStripSeparator());
            var startup=new ToolStripMenuItem(L.T("Avvia con Windows","Start with Windows"));
            menu.Items.Add(startup);
            menu.Opening+=delegate {
                reconnect.Text=linkFailed?L.T("Ricollega motore","Reconnect engine"):L.T("Ricollega MIDI","Reconnect MIDI");
                reconnect.Enabled=!inDialog && !connecting;
                hide.Visible=Visible;
                effects.Visible=sequences.Visible=!profile.Custom;
                startup.Enabled=!inDialog;
                try { startup.Checked=Startup.Enabled; }
                catch(Exception) { startup.Enabled=false; }
            };
            startup.Click+=delegate {
                if(inDialog)return;
                try { Startup.Enabled=!startup.Checked; startup.Checked=Startup.Enabled; }
                catch(Exception e) { MessageBox.Show(L.T("Avvio automatico non aggiornato.\n","Could not update startup.\n")+e.Message,"MiVol"); }
            };
            menu.Items.Add(L.T("Esci","Exit"),null,delegate { if(!inDialog) { quit=true; Close(); } });
            return menu;
        }
        public void Begin() {
            if (trayIcon!=null) return;
            var menu=TrayMenu();
            trayIcon=new NotifyIcon { Text="MiVol",Icon=Icon,ContextMenuStrip=menu,Visible=true };
            trayIcon.MouseClick+=delegate(object s,MouseEventArgs ev) { if(ev.Button==MouseButtons.Left) Restore(); };
            if(!Hosted){BindInputs();midi.Start(ActivePort);} timer.Interval=350; timer.Start(); Scan();
        }
        protected override void OnLoad(EventArgs e) { base.OnLoad(e); Begin(); }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            if(welcome) {
                Post(delegate {
                    welcome=false;
                    if(!quit && Visible && !inDialog && !L.Guided)ChooseController();
                });
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if (!quit && e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Background(); return; }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) {
            if (disposing && !IsDisposed) {
                quit=true; CancelHold(); holdTimer.Dispose(); timer.Dispose(); repaint.Dispose(); midi.Dispose(); leds.Dispose();
                if(overlay!=null)overlay.Dispose();
                remoteClock.Dispose();
                if(Hosted) {
                    if(!detach && !linkFailed)try {remote.Exchange(new {op="quit"});} catch {}
                    remote.Dispose();
                } else audio.Software.Restore(audio.Channels);
                audio.Dispose();
                if (trayIcon!=null) { trayIcon.Visible=false; trayIcon.ContextMenuStrip.Dispose(); trayIcon.Dispose(); }
                centered.Dispose();aligned.Dispose();
                mixerLeft.Dispose();mixerCenter.Dispose();
                ReleasePlate();
                if(plateTile!=null)plateTile.Dispose();
                foreach (Font f in fonts.Values) f.Dispose();
            }
            base.Dispose(disposing);
        }
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
        void Restore() {
            if (inDialog) return;
            WindowState=FormWindowState.Normal; Show();
            if(!IsWindowVisible(Handle)) ShowWindow(Handle,5);
            Activate(); Tick();
        }
        bool Post(Action action) {
            try { if (!quit && IsHandleCreated) { BeginInvoke(action); return true; } }
            catch (InvalidOperationException) {}
            return false;
        }
        bool first=true;
        string lastMasterWarning;
        AppCatalog factoryApps;
        bool triedCatalog,defaultsReady;
        void FilterDefaults() {
            if((inDialog && guide==null) || File.Exists(Profile.PathName))return;
            if(factoryApps!=null) {
                if(factoryApps.Items.Any())factoryApps.RemoveUnavailable(profile);
                factoryApps=null; defaultsReady=true; UpdateLevels(); Invalidate();
            }
            if(triedCatalog)return;
            triedCatalog=true;
            var sound=audio.Names.Keys.Where(k=>k.StartsWith("app:")).Select(k=>k.Substring(4)).ToArray();
            AppCatalog.Scan(sound,delegate(AppCatalog apps) { Post(delegate { factoryApps=apps; FilterDefaults(); }); });
        }
        void Scan() {
            if (refreshing) return;
            refreshing=true;
            ThreadPool.QueueUserWorkItem(delegate {
                var fresh=new Audio(); fresh.Refresh();
                if (!Post(delegate {
                    refreshing=false;
                    var old=audio;
                    bool followMaster=!monitor && profile.Bindings.Any(s=>s.Target=="softmaster");
                    fresh.TakeOver(old,!Hosted && followMaster);
                    audio=fresh; old.Dispose();
                    if (!profile.Custom && (!inDialog || guide!=null) && profile.Slots[0].Target=="focus" && !File.Exists(Profile.PathName)
                        && audio.Read("sonar:Media")!=null) {
                        profile=Profile.Factory(true); triedCatalog=defaultsReady=false; ResetInput();
                    }
                    if((first || !triedCatalog || factoryApps!=null) && !File.Exists(Profile.PathName))FilterDefaults();
                    first=false;
                    nextScan=DateTime.UtcNow.AddSeconds(audio.Software.Gain<1 ? 1 : Visible ? 3 : 5);
                    UpdateLevels();
                    string warning=followMaster ? audio.Software.Error : null;
                    if (audio.Error!="") Say("Audio Windows  ·  "+audio.Error);
                    else if (!String.IsNullOrEmpty(warning) && warning!=lastMasterWarning)
                        Say(L.T("Master app   ·   ","App master   ·   ")+warning);
                    lastMasterWarning=warning;
                    Invalidate();
                })) fresh.Dispose();
            });
        }
        void ResetInput() {
            CancelHold();blockedKnob=-1;
            Array.Clear(pickups,0,pickups.Length); pressed.Clear();
            Array.Clear(incoming,0,incoming.Length); Array.Clear(waiting,0,waiting.Length);
        }
        static float Position(Packet p,Binding s,float start) {
            return Engine.Position(p,s,start);
        }
        string[] lastInputs;
        void SuggestController() {
            if(!Visible || inDialog || welcome)return;
            var inputs=midi.Ports;
            if(lastInputs!=null && lastInputs.SequenceEqual(inputs))return;
            lastInputs=inputs;
            if(inputs.Length==0 || (midi.Online && inputs.Contains(midi.Status)))return;
            var catalog=new ControllerLibrary();
            string selected=catalog.Detect(inputs);
            if(selected!="" && catalog.Matches(selected).Count==0)return;
            Say(catalog.Describe(inputs)+"   /   Layout F3");
        }
        void Tick() {
            if(Hosted && !Visible && !inDialog){timer.Interval=1500;return;}
            SuggestController();
            timer.Interval=!profile.Custom && midi.Online && profile.Lights.Enabled ? 250 : Visible ? 400 : 1250;
            CheckConnection();
            RetryInputs();
            if ((first || DateTime.UtcNow>=nextScan) && (Visible || AnyOnline || audio.Software.Gain<1) && drag<0) Scan();
            if(!Hosted && !profile.Custom && midi.Online && profile.Lights.Enabled && !pollingRules && profile.Lights.Rules.Count>0 && uptime.ElapsedMilliseconds>=nextRules) {
                nextRules=uptime.ElapsedMilliseconds+1200;
                var resolver=triggers; var settings=profile.Lights; pollingRules=true;
                ThreadPool.QueueUserWorkItem(delegate {
                    int selected=-1;
                    try { selected=resolver.Poll(settings,uptime.ElapsedMilliseconds); }
                    catch(System.ComponentModel.Win32Exception) {}
                    catch(InvalidOperationException) {}
                    Post(delegate { if(resolver==triggers) rule=selected; pollingRules=false; });
                });
            }
            if (!Visible && !ledActive && !midi.Online) return;
            if (!Visible && !ledActive && (profile.Custom || !profile.Lights.Enabled)) return;
            if (DateTime.UtcNow>until && notice!="") { notice=""; Invalidate(); }
            if (DateTime.UtcNow>flashEnd && flash!=-1) { flash=-1; Invalidate(); }
            UpdateLevels();
        }
        void UpdateLevels() {
            if(profile.Custom) { RefreshBoard();return; }
            for(int i=0;i<9;i++) {
                Level before=levels[i], now=audio.Read(profile.Slots[layer*33+i].Target);
                levels[i]=now;
                if ((before==null)!=(now==null) || (now!=null && before!=null &&
                    (before.Value!=now.Value || before.Muted!=now.Muted))) Invalidate();
            }
            SyncLights();
        }
        void Say(string msg) { if(inspector!=null)inspector.Result=msg; notice=msg; until=DateTime.UtcNow.AddSeconds(4); Invalidate(); }
        void ChangeLayer(int bank) {
            bool localChange=!Hosted && layer!=bank;
            if(Hosted)Request(new {op="layer",slot=bank});
            CancelHold();drag=-1;flash=-1;Capture=false;layer=bank;UpdateLevels();Invalidate();
            if(localChange)ShowLayer();
        }
        bool Apply(string target,float? volume,bool? mute,int channel=-1,ExtraInput source=null) {
            // The engine echoes a level, not the action. Carry mute intent only
            // for the manual event in this reply, never for queued MIDI events.
            if(Hosted)return Request(new {op="write",channel=channel,target=target=="focus"?audio.Focus:target,
                value=volume.HasValue?(float?)Math.Max(0,Math.Min(1,volume.Value)):null,mute=mute},mute.HasValue);
            if (!audio.Write(target,volume,mute)) {
                Say(target=="softmaster"?L.T("Master software   ·   ","Software master   ·   ")+audio.Software.Error:L.T("Sorgente non disponibile. Avvia la riproduzione nell’app.","Source unavailable. Start playback in the app."));
                return false;
            }
            applied=true;
            if(target=="softmaster" && audio.Software.Gain<1 && nextScan>DateTime.UtcNow.AddSeconds(1))
                nextScan=DateTime.UtcNow.AddSeconds(1);
            if(Visible || ledActive || overlayOptions.Enabled || inspector!=null) {
                var now=audio.Read(target);
                ShowLevel(target,now,channel,source,mute.HasValue);
                if(profile.Custom) { if(channel>=0)levels[channel]=now; }
                else for(int i=0;i<9;i++) {
                    string assigned=profile.Slots[layer*33+i].Target;
                    if(String.Equals(assigned,target,StringComparison.OrdinalIgnoreCase) ||
                        (assigned=="focus" && target==audio.Focus)) levels[i]=now;
                }
                Invalidate();
                if((Visible || ledActive) && !repaint.Enabled) repaint.Start();
            }
            return true;
        }
        bool Toggle(string target,int channel=-1,ExtraInput source=null) {
            Level now=audio.Read(target);
            if(now!=null) {
                bool ok=Apply(target,null,!now.Muted,channel,source);
                if(ok && inspector!=null) {
                    var current=audio.Read(target);
                    Say(current==null?L.T("Stato non disponibile","Status unavailable"):
                        current.Muted?L.T("Muto","Muted"):L.T("Audio attivo","Unmuted"));
                }
                return ok;
            }
            Say(L.T("Sorgente non disponibile. Controlla l’assegnazione.","Source unavailable. Check your mapping."));
            return false;
        }
        void Dispatch(Packet p) {
            if(p==null || (welcome && Visible)) return;
            if(layoutEditor!=null) {if(layoutEditor.Source==midi)layoutEditor.Observe(p);return;}
            if(!profile.Custom && p.Physical!=null) { mackie=true; standard=false; }
            else if(!profile.Custom && p.Input!=null && p.Input.Contains(":11:")) { standard=true; mackie=preferMC=false; }
            Touch();
            if(!profile.Custom && !ledActive && mackie) SyncLights();
            if(guide!=null) { guide.Observe(p);return; }
            if(p.Bank.HasValue) {
                if(!profile.Custom && p.Press) {
                    ChangeLayer(p.Bank.Value);
                    Say("MC   ·   "+p.Physical+"   /   Layer "+(layer==0?"A":"B"));
                }
                return;
            }
            if(inDialog) { if(editor!=null) editor.Learn(p); return; }
            string key=p.Physical??p.Input;
            if(!p.Press)pressed.Remove(key);
            if((holdSlot>=0 || blockedKnob>=0) && HeldInput(p,key))return;
            int index=profile.Match(p.Input);
            if(index<0) { Say(p.Input+L.T("   ·   Non assegnato. Usa Modifica e poi MIDI Learn.","   ·   Unmapped. Use Edit then MIDI Learn.")); return; }
            int bank=profile.Custom?0:index/33, local=profile.Custom?index:index%33;
            Binding s=profile.At(index);
            if(profile.Custom && Visible && monitor && drag<0 && (p.Press || profile.Dial(index)))ShowPage(grid.PageOf(index));
            if(bank!=layer && (p.Press || profile.Dial(index))) ChangeLayer(bank);
            if(profile.Dial(index)) {
                var level=levels[local];
                float start=incoming[index]??(level==null?.5f:level.Value);
                incoming[index]=Position(p,s,start);
                if(Visible){flash=local; flashEnd=DateTime.UtcNow.AddMilliseconds(450);Invalidate();}
            }
            if(monitor) {
                if(bank!=layer)return;
                flash=local; flashEnd=DateTime.UtcNow.AddMilliseconds(450);
                string value=p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):
                    profile.Dial(index)?p.Value+" / 127":p.Press?L.T("premuto","pressed"):L.T("rilasciato","released");
                Say((mackie?"MC   ·   ":"")+key+(profile.Custom?"":"    /    Layer "+(bank==0?"A":"B"))+"    /    "+profile.LabelAt(index)+"    ·    "+value);
                return;
            }
            if (!profile.Dial(index) && !p.Press) return;
            if (profile.Dial(index)) {
                string id=s.Target=="focus"?audio.Focus:s.Target;
                // Direct faders already contain the complete value. Avoid two COM
                // reads before each absolute write. Apply still reads back for UI/LEDs.
                if(!p.Step.HasValue && s.Mode=="Direct" && s.Target!="" && !Visible && inspector==null) {
                    waiting[index]=false;
                    Apply(id,incoming[index],null,local);
                    return;
                }
                Level now=audio.Read(id);
                if(s.Target=="") { Say(L.T("Controllo libero   ·   Scegli una sorgente in Modifica.","Unmapped   ·   Select a source in Edit.")); return; }
                if (now==null) {
                    Say(id=="master"?L.T("Nessuna uscita predefinita. Controlla l’audio di Windows.","No default output. Check Windows audio settings."):
                        L.Label(s)+L.T("   ·   Segnale MIDI ricevuto. Avvia la riproduzione nell’app.","   ·   MIDI received. Start playback in the app."));
                    return;
                }
                Pickup pickup=pickups[index]??(pickups[index]=new Pickup());
                float? value=p.Step.HasValue || s.Mode=="Relative" ?
                    Position(p,s,now.Value) :
                    pickup.Move(s.Reverse?127-p.Value:p.Value,now.Value,s.Mode,id);
                waiting[index]=!value.HasValue;
                if (!value.HasValue) {
                    ShowPickup(local,incoming[index].Value,now.Value);
                    Say(L.T("Aggancio   ·   ","Pickup   ·   ")+(incoming[index].Value<now.Value?L.T("Sali","Move up"):L.T("Scendi","Move down"))+L.T(" al "," to ")+Math.Round(now.Value*100)+L.T("%   ·   Ora ","%   ·   Now ")+Math.Round(incoming[index].Value*100)+"%");
                    return;
                }
                incoming[index]=value;
                if(!Apply(id,value,null,local)) return;
                if(!Visible && inspector==null)return;
                if(id=="softmaster") {
                    if(!audio.HasOutput) {
                        Say(L.T("Master app   ·   In attesa dell’uscita audio","App master   ·   Waiting for audio output"));
                        return;
                    }
                    Say(L.T("Master software   ·   ","Software master   ·   ")+Math.Round(audio.Software.Gain*100)+"%   /   "+audio.Software.Applied+L.T(" sessioni  "," sessions  ")+audio.Software.Error);
                } else if(id=="master" && audio.FixedVolume) {
                    Say(L.T("Uscita a volume fisso. Scegli Master software in Modifica.","Fixed output. Select Software master in Edit."));
                } else if(id=="master" && Visible) {
                    var actual=levels[local];
                    Say(actual==null?L.T("Volume Windows non disponibile","Windows volume unavailable"):
                        "Windows "+Math.Round(actual.Value*100)+"%"+(actual.Muted?L.T(" · Muto"," · Muted"):"")+"   /   "+audio.MasterName);
                } else Say(L.Label(s)+"    /    "+Math.Round(value.Value*100)+"%   ·   "+key);
                return;
            } else {
                if (!pressed.Add(key)) return;
                if(!profile.Custom && L.QuickAssign && !editing && midi.Online && Midi.IsMini(midi.Status)) {
                    int knob=QuickSlot(profile,index,p);
                    if(knob>=0) { StartHold(knob,key);return; }
                }
                if (!profile.Custom && s.Target.StartsWith("channel:")) {
                    int ch=s.Target[8]-'0';
                    if(!Toggle(profile.Slots[33*bank+ch].Target,ch)) return;
                }
                else if (s.Target.StartsWith("mute:")) { if(!Toggle(s.Target.Substring(5),profile.Custom?index:-1)) return; }
                else if(ExecuteShortcut(s,local))return;
            }
            flash=local; flashEnd=DateTime.UtcNow.AddMilliseconds(350);
            if(inspector!=null && inspector.Result!=null)return;
            Say(key+"    /    "+L.Label(s)+"    ·    "+(p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):p.Value.ToString()));
        }
        void Edit(int slot) {
            CancelHold();inDialog=true;
            try {
                using (editor=new Editor(profile,slot,audio,midi,OpenOverlay,false,0,delegate{return overlayOptions;},delegate(IWin32Window parent){ShowFeedback(parent);})) {
                    if (editor.ShowDialog(this)!=DialogResult.OK) {
                        if(editor.ExitRequested) Post(delegate { quit=true; Close(); });
                        return;
                    }
                    if (slot<0) {
                        if(editor.Loaded || midi.Port!=ActivePort) Reconnect(ActivePort);
                        triggers=new Triggers(); nextRules=0; rule=-1;
                        if(editor.Loaded) { RequireTest(true);BindInputs();LoadSurface(); }
                    }
                    if(!Hosted && !monitor && !profile.Bindings.Any(slotBinding=>slotBinding.Target=="softmaster"))audio.Software.Restore(audio.Channels);
                    ResetInput(); UpdateLevels(); Say(editor.Loaded?L.T("Profilo caricato in Prova MIDI. Verifica le assegnazioni prima di attivarlo.","Profile loaded in MIDI test. Verify mappings before activating."):L.T("Impostazioni salvate","Settings saved"));
                }
            } finally { editor=null; inDialog=false; pressed.Clear(); Invalidate(); }
        }
    }
}
