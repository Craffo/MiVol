using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace MiVol {
    // Limit this fallback to normal minimizable windows on the current desktop.
    sealed class DesktopToggle {
        delegate bool Visitor(IntPtr h, IntPtr context);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visitor callback, IntPtr context);
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int index);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int relation);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
        struct Entry {
            internal IntPtr H;
            internal uint Pid;
        }
        readonly List<Entry> hidden=new List<Entry>();
        public bool Contains(IntPtr h) { return hidden.Exists(e=>e.H==h); }
        static bool Here(IntPtr h) {
            int cloaked;
            return IsWindowVisible(h) && DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked==0;
        }
        int Restore() {
            int count=0;
            for(int i=hidden.Count-1;i>=0;i--) {
                var old=hidden[i];
                uint pid;
                if(GetWindowThreadProcessId(old.H,out pid)!=0 && pid==old.Pid && IsIconic(old.H) &&
                        Here(old.H) && ShowWindowAsync(old.H,9)) count++;
            }
            hidden.Clear();
            return count;
        }
        static List<Entry> Candidates() {
            // Skip owned windows, tool palettes, cloaked windows and windows without a minimize button.
            var candidates=new List<Entry>();
            EnumWindows(delegate(IntPtr h,IntPtr ctx) {
                uint pid;
                if(!IsIconic(h) && IsWindowEnabled(h) && GetWindow(h,4)==IntPtr.Zero &&
                   (GetWindowLongW(h,-16)&0x20000)!=0 && (GetWindowLongW(h,-20)&0x80)==0 &&
                   Here(h) && GetWindowThreadProcessId(h,out pid)!=0)
                    candidates.Add(new Entry{H=h,Pid=pid});
                return true;
            },IntPtr.Zero);
            return candidates;
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        public static string Previous(IntPtr mixer) {
            IntPtr active=GetForegroundWindow();
            foreach(var e in Candidates()) {
                if(e.H==active)continue;
                if(active!=GetForegroundWindow())return L.T("Finestra cambiata. Riprova.","Window changed. Try again.");
                if(SetForegroundWindow(e.H))return L.T("App precedente · attivata","Previous app activated");
                if(GetForegroundWindow()!=active)return L.T("Finestra cambiata.","Window changed.");
                return Hotkey.Send("Alt+Tab",false,mixer);
            }
            return Hotkey.Send("Alt+Tab",false,mixer);
        }
        public string Toggle() {
            if(hidden.Count>0) return L.T("Ripristino finestre · ","Windows restored · ")+Restore();
            foreach(var e in Candidates()) if(ShowWindowAsync(e.H,6)) hidden.Add(e);
            return L.T("Riduzione finestre · ","Windows minimized · ")+hidden.Count;
        }
    }
}
