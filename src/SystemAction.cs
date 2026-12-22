using System;
using System.IO;
using System.Diagnostics;

namespace MiVol {
    static class SystemAction {
        static readonly DesktopToggle windows=new DesktopToggle();
        public static bool MinimizedByDesktop(IntPtr h) { return windows.Contains(h); }
        public static string Run(string id,IntPtr mixer) {
#if EDITOR
            throw new InvalidOperationException();
#else
            try {
                switch(id) {
                    case "sys:capture":
                        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","SnippingTool.exe");
                        if(!File.Exists(path)) path=Path.Combine(Environment.SystemDirectory,"SnippingTool.exe");
                        if(!File.Exists(path))return Hotkey.Send("Win+Shift+S",false,mixer);
                        using(Process.Start(new ProcessStartInfo(path,"/clip"){UseShellExecute=false})) {}
                        break;
                    case "sys:folder":
                        var home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                        using(Process.Start(new ProcessStartInfo(home){UseShellExecute=true,Verb="open"})) {}
                        break;
                    case "sys:desktop": return windows.Toggle();
                    case "sys:previous": return DesktopToggle.Previous(mixer);
                    default: return L.T("Comando di sistema sconosciuto","Unknown system action");
                }
                return L.T("Inviato al sistema","Sent to system");
            } catch(Exception e) { return L.T("Azioni Windows · ","Windows actions · ")+e.GetBaseException().Message; }
#endif
        }
    }
}
