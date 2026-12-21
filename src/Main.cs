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
[assembly: AssemblyVersion("0.1.1.0")]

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
            using (var single = new Mutex(false,@"Local\MiVol.Main")) {
                bool acquired;
                try { acquired=single.WaitOne(0); } catch (AbandonedMutexException) { acquired=true; }
                if (!acquired) {
                    if (!tray) PostMessage(FindWindow(null,Desk.Title),0x8101,IntPtr.Zero,IntPtr.Zero);
                    return;
                }
                try { using (var form = new Desk(tray,args.Contains("--monitor"))) Application.Run(form); }
                finally { single.ReleaseMutex(); }
            }
        }
    }

    partial class Desk : Form {
        public const string Title = "MiVol  ·  MIDI Mixer";
        Profile profile;
        Midi midi;
        Audio audio = new Audio();
        Level[] levels = new Level[9];
        Pickup[] pickups = new Pickup[66];
        readonly HashSet<string> pressed = new HashSet<string>();
        NotifyIcon trayIcon;
        Timer timer = new Timer();
        bool quit, startHidden, refreshing, editing, wasOnline;
        int layer, flash = -1;
        string notice="", connection="";
        DateTime until, flashEnd, nextScan;
        Editor editor;
        bool inDialog;
        bool monitor, mackie;
        public Desk(bool tray,bool listenOnly=false) {
            monitor=listenOnly;
            startHidden = tray;
            Text=Title; BackColor=Bg; DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            float dpi; using (Graphics g=CreateGraphics()) dpi=g.DpiX/96f;
            float fit=Math.Min(dpi,Math.Min((area.Width-45f)/W,(area.Height-90f)/H));
            ClientSize=new Size((int)(W*fit),(int)(H*fit));
            MinimumSize=new Size(780,490);
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            try {
                profile = File.Exists(Profile.PathName) ? Profile.Load(Profile.PathName) : null;
            } catch (Exception e) {
                MessageBox.Show("Profilo non leggibile. Salva una copia prima di modificare le assegnazioni.\n"+Profile.PathName+"\n"+e.Message, "MiVol");
            }
            profile=profile??Profile.Factory(false);
            midi=new Midi(data=>Post(()=>OnPacket(Packet.Decode(data,Midi.IsMini(midi.Status),layer))));
            timer.Tick+=delegate { Tick(); };
            Resize+=delegate {
                if (WindowState==FormWindowState.Minimized) Hide();
                Invalidate();
            };
        }
        protected override void SetVisibleCore(bool visible) {
            if (startHidden && visible) { startHidden=false; CreateHandleIfNeeded(); Begin(); visible=false; }
            base.SetVisibleCore(visible);
        }
        void CreateHandleIfNeeded() { if (!IsHandleCreated) CreateHandle(); }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            int dark=1; DwmSetWindowAttribute(Handle,20,ref dark,4);
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int len);
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x8101) { Restore(); return; }
            if(m.Msg==0x219 && midi!=null && m.WParam.ToInt32()==7) {
                midi.Reconnect(profile.Port); ResetInput(); nextScan=DateTime.MinValue;
            }
            base.WndProc(ref m);
        }
        public void Begin() {
            if (trayIcon!=null) return;
            var menu=new ContextMenuStrip();
            menu.Items.Add("Apri MiVol",null,delegate { Restore(); });
            menu.Items.Add("Ricollega MIDI",null,delegate { midi.Reconnect(profile.Port); ResetInput(); });
            menu.Items.Add("Esci",null,delegate { quit=true; Close(); });
            trayIcon=new NotifyIcon { Text="MiVol",Icon=Icon,ContextMenuStrip=menu,Visible=true };
            trayIcon.MouseClick+=delegate(object s,MouseEventArgs ev) { if(ev.Button==MouseButtons.Left) Restore(); };
            midi.Start(profile.Port); timer.Interval=350; timer.Start(); Scan();
        }
        protected override void OnLoad(EventArgs e) { base.OnLoad(e); Begin(); }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if (!quit && e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); return; }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) {
            if (disposing && !IsDisposed) {
                quit=true; timer.Dispose(); midi.Dispose(); audio.Dispose();
                if (trayIcon!=null) { trayIcon.Visible=false; trayIcon.ContextMenuStrip.Dispose(); trayIcon.Dispose(); }
                foreach (Font f in fonts.Values) f.Dispose();
            }
            base.Dispose(disposing);
        }
        void Restore() {
            if (inDialog) return;
            Show(); WindowState=FormWindowState.Normal; Activate(); Tick();
        }
        bool Post(Action action) {
            try { if (!quit && IsHandleCreated) { BeginInvoke(action); return true; } }
            catch (InvalidOperationException) {}
            return false;
        }
        bool first=true;
        void Scan() {
            if (refreshing) return;
            refreshing=true;
            ThreadPool.QueueUserWorkItem(delegate {
                var fresh=new Audio(); fresh.Refresh();
                if (!Post(delegate {
                    refreshing=false;
                    var old=audio; audio=fresh; old.Dispose();
                    if (!inDialog && profile.Slots[0].Target=="focus" && !File.Exists(Profile.PathName)
                        && audio.Read("sonar:Media")!=null) {
                        profile=Profile.Factory(true); ResetInput();
                    }
                    first=false;
                    nextScan=DateTime.UtcNow.AddSeconds(Visible ? 3 : 5);
                    UpdateLevels();
                    if (audio.Error!="") Say("Audio Windows  ·  "+audio.Error);
                    Invalidate();
                })) fresh.Dispose();
            });
        }
        void ResetInput() { Array.Clear(pickups,0,pickups.Length); pressed.Clear(); }
        void Tick() {
            timer.Interval=Visible ? 400 : 1700;
            if (wasOnline!=midi.Online || connection!=midi.Status) {
                wasOnline=midi.Online; connection=midi.Status;
                if(!wasOnline) mackie=false;
                ResetInput(); Invalidate();
                trayIcon.Text="MiVol · "+connection.Substring(0,Math.Min(45,connection.Length));
            }
            if ((first || DateTime.UtcNow>=nextScan) && (Visible || midi.Online) && drag<0) Scan();
            if (!Visible) return;
            if (DateTime.UtcNow>until && notice!="") { notice=""; Invalidate(); }
            if (DateTime.UtcNow>flashEnd && flash!=-1) { flash=-1; Invalidate(); }
            UpdateLevels();
        }
        void UpdateLevels() {
            for(int i=0;i<9;i++) {
                Level before=levels[i], now=audio.Read(profile.Slots[layer*33+i].Target);
                levels[i]=now;
                if ((before==null)!=(now==null) || (now!=null && before!=null &&
                    (before.Value!=now.Value || before.Muted!=now.Muted))) Invalidate();
            }
        }
        void Say(string msg) { notice=msg; until=DateTime.UtcNow.AddSeconds(4); Invalidate(); }
        void ChangeLayer(int bank) { drag=-1; Capture=false; layer=bank; UpdateLevels(); Invalidate(); }
        bool Apply(string target,float? volume,bool? mute) {
            if (!audio.Write(target,volume,mute)) { Say("Sorgente non disponibile. Avvia la riproduzione nell’app."); return false; }
            if(Visible) UpdateLevels();
            return true;
        }
        bool Toggle(string target) {
            Level now=audio.Read(target);
            if(now!=null) return Apply(target,null,!now.Muted);
            Say("Sorgente non disponibile. Controlla l’assegnazione.");
            return false;
        }
        internal void OnPacket(Packet p) {
            if(p==null) return;
            mackie=p.Physical!=null;
            if(p.Bank.HasValue) {
                if(p.Press) {
                    ChangeLayer(p.Bank.Value);
                    Say("MC   ·   "+p.Physical+"   /   Layer "+(layer==0?"A":"B"));
                }
                return;
            }
            if(inDialog) { if(editor!=null) editor.Learn(p); return; }
            string key=p.Physical??p.Input;
            if(!p.Press) pressed.Remove(key);
            int index=profile.Match(p.Input);
            if(index<0) { Say(p.Input+"   ·   Non assegnato. Usa Modifica e poi MIDI Learn."); return; }
            int bank=index/33;
            if(monitor) {
                if(bank!=layer) ChangeLayer(bank);
                flash=index%33; flashEnd=DateTime.UtcNow.AddMilliseconds(450);
                string value=p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):
                    Profile.IsDial(index)?p.Value+" / 127":p.Press?"premuto":"rilasciato";
                Say((mackie?"MC   ·   ":"")+key+"    /    Layer "+(bank==0?"A":"B")+"    /    "+profile.Slots[index].Name+"    ·    "+value);
                return;
            }
            if (!Profile.IsDial(index) && !p.Press) return;
            if(bank!=layer) ChangeLayer(bank);
            Binding s=profile.Slots[index];
            if (Profile.IsDial(index)) {
                string id=s.Target=="focus"?audio.Focus:s.Target;
                Level now=audio.Read(id);
                if (now==null) { Say(s.Name+"   ·   Nessuna sessione audio attiva"); return; }
                Pickup pickup=pickups[index]??(pickups[index]=new Pickup());
                float? value=p.Step.HasValue ? Math.Max(0,Math.Min(1,now.Value+p.Step.Value/100f)) :
                    pickup.Move(p.Value,now.Value,s.Mode,id);
                if (!value.HasValue) {
                    Say(s.Name+"   ·   Porta il controllo al "+Math.Round(now.Value*100)+"% per agganciarlo. Ora è al "+Math.Round(p.Value*100/127f)+"%.");
                    return;
                }
                if(!Apply(id,value,null)) return;
            } else {
                if (!pressed.Add(key)) return;
                if (s.Target.StartsWith("channel:")) {
                    if(!Toggle(profile.Slots[33*bank+int.Parse(s.Target.Substring(8))].Target)) return;
                }
                else if (s.Target.StartsWith("mute:")) { if(!Toggle(s.Target.Substring(5))) return; }
                else if (s.Target.StartsWith("key:") && !Hotkey.Send(s.Target.Substring(4))) { Say("Scorciatoia rifiutata da Windows."); return; }
            }
            flash=index%33; flashEnd=DateTime.UtcNow.AddMilliseconds(350);
            Say(key+"    /    "+s.Name+"    ·    "+(p.Step.HasValue?p.Step.Value.ToString("+0;-0;0"):p.Value.ToString()));
        }
        void Edit(int slot) {
            inDialog=true;
            try {
                using (editor=new Editor(profile,slot,audio,midi)) {
                    if (editor.ShowDialog(this)!=DialogResult.OK) return;
                    if (slot<0) midi.Reconnect(profile.Port);
                    ResetInput(); UpdateLevels(); Say("Impostazioni salvate");
                }
            } finally { editor=null; inDialog=false; pressed.Clear(); Invalidate(); }
        }
    }
}
