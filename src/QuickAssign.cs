using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

namespace MiVol {
    // Only the original X-TOUCH encoder push/mute pairs support the hold gesture.
    // The timer is armed by a press, never by polling the keyboard or foreground app.
    partial class Desk {
        internal const int HoldMs=1000,CancelMs=6000;
        readonly Timer holdTimer=new Timer();
        Func<int> activeProcess=Audio.ActivePid;
        Func<int,string> processName=Audio.ProcessName;
        string quickPath=Profile.PathName;
        int holdSlot=-1,holdPid;
        int blockedKnob=-1;
        string blockedKey;
        long blockedUntil;
        string holdKey,holdApp;
        long holdStart;
        int undoSlot=-1;
        Binding previousAssignment,quickAssignment;

        static int QuickSlot(Profile p,int index,Packet packet) {
            if(index<0 || index%33<9 || index%33>16)return -1;
            int knob=index%33-9,bank=index/33;
            if(p.Slots[index].Target!="channel:"+knob || packet.Input!="Note:11:"+(24*bank+knob))return -1;
            int slot=bank*33+knob;
            return p.Slots[slot].Input=="CC:11:"+(1+10*bank+knob)?slot:-1;
        }
        static bool CanAssign(string app) {
            if(String.IsNullOrWhiteSpace(app) || app.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
               app.Contains(","))return false;
            switch(app.ToLowerInvariant()) {
                case "dwm":case "shellexperiencehost":case "applicationframehost":
                case "startmenuexperiencehost":case "lockapp":case "logonui":
                    return false;
                default:return true;
            }
        }
        static string CaptionFor(string app) {
            const string client=".Client.WinUI";
            if(app.EndsWith(client,StringComparison.OrdinalIgnoreCase) && app.Length>client.Length)
                app=app.Substring(0,app.Length-client.Length);
            return app.Substring(0,Math.Min(18,app.Length));
        }
        static Binding AppBinding(Binding old,string app) {
            var next=old.Copy();
            next.Name=CaptionFor(app);
            next.Target="app:"+app;
            return next;
        }
        void QuickMessage(int slot,string title,string hint,bool warning=false) {
            string tag="LAYER "+(slot<33?"A":"B")+"    /    CH "+(1+slot%33).ToString("00");
            Say(tag+"    /    "+title+"    ·    "+hint);
            if(overlayOptions.Enabled) {
                var kind=warning?IndicatorKind.Warning:holdApp!=null?IndicatorKind.Hold:IndicatorKind.Info;
                OfferIndicator(IndicatorValue.Message(tag,title,hint,kind));
            } else if(!Visible && trayIcon!=null) {
                trayIcon.ShowBalloonTip(2000,"MiVol   /   "+tag,title+"\n"+hint,ToolTipIcon.None);
            }
        }
        void CancelHold() {
            if(holdSlot<0)return;
            holdTimer.Stop();
            // A filtered preview must not dismiss a level or warning from another input.
            if(holdApp!=null)ClearIndicatorHold();
            holdSlot=-1;holdKey=null;holdApp=null;
        }
        bool HeldInput(Packet p,string key) {
            if(blockedKnob>=0) {
                if(key==blockedKey || uptime.ElapsedMilliseconds>=blockedUntil)blockedKnob=-1;
                else if(p.Input==profile.Slots[blockedKnob].Input)return true;
            }
            if(holdSlot<0)return false;
            if(key==holdKey) {
                if(!p.Press)FinishHold();
                return true;
            }
            if(!p.Press && !p.Input.StartsWith("CC:"))return false;
            int slot=holdSlot;
            bool turn=p.Input==profile.Slots[slot].Input;
            if(turn) {
                blockedKnob=slot;blockedKey=holdKey;blockedUntil=holdStart+CancelMs;
            }
            CancelHold();
            QuickMessage(slot,L.T("Assegnazione annullata","Assignment cancelled"),
                L.T("Controllo invariato","Mapping unchanged"),true);
            return turn;
        }
        uint holdSession;
        void StartHold(int slot,string key) {
            holdSession=midi.Inbox.State.Session;
            holdSlot=slot;holdKey=key;holdPid=activeProcess();holdStart=uptime.ElapsedMilliseconds;
            holdTimer.Interval=HoldMs;holdTimer.Start();
            if(inspector!=null)inspector.Result=L.T("Rilascia per mute, tieni premuto per assegnare.","Release to mute, hold to assign.");
        }
        bool HoldValid() {
            return holdSlot>=0 && holdSession==midi.Inbox.State.Session && !monitor && !editing && !inDialog && !quit && midi.Online &&
                Midi.IsMini(midi.Status) && holdSlot/33==layer && L.QuickAssign;
        }
        void PreviewHold() {
            holdTimer.Stop();
            if(!HoldValid()) {CancelHold();return;}
            long elapsed=uptime.ElapsedMilliseconds-holdStart;
            if(elapsed<HoldMs) {holdTimer.Interval=(int)(HoldMs-elapsed);holdTimer.Start();return;}
            if(elapsed>=CancelMs || !ReadCandidate()) {
                int slot=holdSlot;CancelHold();
                QuickMessage(slot,L.T("Assegnazione annullata","Assignment cancelled"),
                    elapsed>=CancelMs?L.T("Tempo scaduto · Rilascia la manopola","Timed out · Release the knob"):L.T("Porta in primo piano l’app da collegare","Focus the app you want to assign"),true);return;
            }
            QuickMessage(holdSlot,CaptionFor(holdApp),L.T("Rilascia per collegare · Ruota per annullare","Release to assign · Turn to cancel"));
            holdTimer.Interval=(int)(CancelMs-elapsed);holdTimer.Start();
        }
        bool ReadCandidate() {
            if(holdPid<=0 || holdPid!=activeProcess())return false;
            using(var self=Process.GetCurrentProcess())if(holdPid==self.Id)return false;
            string name=processName(holdPid);
            if(!CanAssign(name) || (holdApp!=null && name!=holdApp))return false;
            holdApp=name;return true;
        }
        void FinishHold() {
            if(!HoldValid()) {CancelHold();return;}
            int slot=holdSlot;long elapsed=uptime.ElapsedMilliseconds-holdStart;
            if(elapsed<HoldMs && holdApp==null) {
                CancelHold();
                Toggle(profile.Slots[slot].Target,slot%33);
                return;
            }
            bool valid=elapsed<CancelMs && holdApp!=null && ReadCandidate();
            string app=holdApp;CancelHold();
            if(!valid) {
                QuickMessage(slot,L.T("Assegnazione annullata","Assignment cancelled"),
                    L.T("Tieni attiva la stessa app","Keep the same app in focus"),true);return;
            }
            AssignApp(slot,app);
        }
        void AssignApp(int slot,string app) {
            var old=profile.Slots[slot];
            var next=AppBinding(old,app);
            if(String.Equals(old.Target,next.Target,StringComparison.OrdinalIgnoreCase)) {
                QuickMessage(slot,L.Label(old),L.T("App già collegata","Already assigned"));return;
            }
            if(old.Target=="softmaster" && audio.Software.Gain<1 &&
                Array.FindAll(profile.Slots,b=>b.Target=="softmaster").Length==1) {
                QuickMessage(slot,L.T("Master app attivo","App master active"),
                    L.T("Usa Modifica per cambiare il master","Use Edit to change the master"),true);return;
            }
            if(!SaveQuick(slot,next))return;
            previousAssignment=old;quickAssignment=next;undoSlot=slot;
            QuickMessage(slot,next.Name,audio.Read(next.Target)==null?
                L.T("Collegata · In attesa di audio","Assigned · Waiting for audio"):
                L.T("Collegata · Annulla dal menu MiVol","Assigned · Undo in MiVol tray menu"));
        }
        static void SaveBinding(Profile p,int slot,Binding next,string path) {
            var old=p.Slots[slot];p.Slots[slot]=next;
            try {p.Save(path);}
            catch {p.Slots[slot]=old;throw;}
        }
        bool SaveQuick(int slot,Binding next) {
            try {SaveBinding(profile,slot,next,quickPath);}
            catch(Exception e) {
                QuickMessage(slot,L.T("Salvataggio non riuscito","Could not save"),e.Message,true);return false;
            }
            pickups[slot]=null;incoming[slot]=null;waiting[slot]=false;
            UpdateLevels();Invalidate();
            return true;
        }
        bool CanUndoQuick() {
            if(Hosted)return remote.Latest.undo>=0 && !monitor && !inDialog;
            return undoSlot>=0 && profile.Slots[undoSlot]==quickAssignment && !monitor && !inDialog;
        }
        void UndoQuick() {
            if(!CanUndoQuick())return;
            if(Hosted){Request(new {op="undo"});return;}
            CancelHold();
            if(!SaveQuick(undoSlot,previousAssignment))return;
            QuickMessage(undoSlot,L.Label(previousAssignment),L.T("Assegnazione ripristinata","Previous assignment restored"));
            undoSlot=-1;previousAssignment=quickAssignment=null;
        }
        void QuickMenu(ContextMenuStrip menu) {
            var enabled=menu.Items.Add(L.T("Tieni premuta una manopola per collegare l’app","Hold a knob to assign the active app")) as ToolStripMenuItem;
            var undo=menu.Items.Add("",null,delegate {UndoQuick();});
            enabled.Click+=delegate {CancelHold(); L.QuickAssign=!L.QuickAssign;L.Save();if(Hosted)Request(new {op="quick",enabled=L.QuickAssign});};
            menu.Opening+=delegate {
                enabled.Visible=!profile.Custom;enabled.Checked=L.QuickAssign;enabled.Enabled=!inDialog;
                undo.Visible=!profile.Custom && CanUndoQuick();
                if(undo.Visible)undo.Text=Hosted?L.T("Annulla assegnazione rapida","Undo quick assignment"):L.T("Ripristina ","Restore ")+L.Label(previousAssignment).Replace("&","&&")+
                    "   /   "+(undoSlot<33?"A":"B")+(undoSlot%33+1);
            };
        }
    }
}
