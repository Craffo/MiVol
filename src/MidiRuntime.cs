using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        const int MidiReady=0x8102;
        IntPtr midiWindow;
        readonly Action<uint,int> deliverMidi;
        readonly Action quarantineMidi;
        uint observedSession;
        bool sleeping;
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);

        bool WakeMidi() {return WakePort(0);}
        bool WakePort(int slot) {
            IntPtr target=Interlocked.CompareExchange(ref midiWindow,IntPtr.Zero,IntPtr.Zero);
            return target!=IntPtr.Zero && PostMessage(target,MidiReady+slot,IntPtr.Zero,IntPtr.Zero);
        }
        protected override void OnHandleDestroyed(EventArgs e) {
            Interlocked.Exchange(ref midiWindow,IntPtr.Zero);
            base.OnHandleDestroyed(e);
        }
        void StopFeedback() {
            leds.Publish("",null);
            ledActive=false;lastLeds=null;effect=-1;leds.Reset();
        }
        void PowerChange(bool suspend) {
            if(sleeping==suspend)return;
            sleeping=suspend;midi.Suspend(suspend);DiscardExtras();
            StopFeedback();ResetInput();CheckConnection();
            if(!suspend)nextScan=DateTime.MinValue;
        }
        void CheckConnection() {
            uint session=midi.Inbox.State.Session;
            bool online=midi.Online;
            string name=midi.Status;
            if(observedSession==session && wasOnline==online && connection==name)return;
            if(!online && ledActive)StopFeedback();
            observedSession=session;
            PortChanged(online,name);
            if(trayIcon!=null)trayIcon.Text="MiVol · "+name.Substring(0,Math.Min(45,name.Length));
        }
        void DeliverMidi(uint session,int data) {
            if(quit || sleeping || !midi.Online || session!=midi.Inbox.State.Session)return;
            // Do this on the first input, even when unplug and replug fit within
            // one UI timer interval and the display name did not change.
            if(session!=observedSession || !wasOnline)CheckConnection();
            if(session==observedSession && midi.Online)Receive(data);
        }
        void QuarantineMidi() {
            bool wasActive=!monitor;
            SetMonitor(true);
            string warning=L.T("Coda MIDI piena. Azioni sospese. Verifica F2 prima di terminare la prova.",
                "MIDI queue full. Actions paused. Check F2 before ending MIDI test.");
            Say(warning);
            if(wasActive && !Visible && trayIcon!=null)trayIcon.ShowBalloonTip(4000,"MiVol",warning,ToolTipIcon.Warning);
        }
    }
}
