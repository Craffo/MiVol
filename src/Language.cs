using System;
using System.IO;
using System.Globalization;
using System.Windows.Forms;

namespace MiVol {
    static class L {
        public static volatile bool English;
        public static bool Guided,QuickAssign=true,PendingTest;
        static string FileName { get { return Path.Combine(Path.GetDirectoryName(Profile.PathName),"interface.ini"); } }
        public static string T(string it,string en) { return English?en:it; }

        public static void Load() {
            Guided=File.Exists(Profile.PathName);QuickAssign=true;PendingTest=false;
            English=!Guided && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="it";
            try {
                if(!File.Exists(FileName))return;
                var values=File.ReadAllLines(FileName);
                if(values.Length>0 && (values[0]=="it" || values[0]=="en"))English=values[0]=="en";
                if(values.Length>2)QuickAssign=values[2]!="hold-off";
                PendingTest=values.Length>3 && values[3]=="test-pending";
                Guided=StudioStart.Guided(Guided,values.Length>1?values[1]:null);
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        public static void Save() {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(FileName));
                string draft=FileName+".tmp";
                File.WriteAllLines(draft,new[]{T("it","en"),StudioStart.Marker(Guided),
                    QuickAssign?"hold-on":"hold-off",PendingTest?"test-pending":""});
                if(File.Exists(FileName))File.Replace(draft,FileName,null);else File.Move(draft,FileName);
            } catch(Exception e) {
                MessageBox.Show(T("Preferenze interfaccia non salvate.\n","Could not save interface preferences.\n")+e.Message,"MiVol");
            }
        }

        // Translate only known defaults at display time. Never rewrite a profile.
        public static string Label(Binding b) {
            if(!English)return b.Name;
            switch(b.Target+"|"+b.Name) {
                case "|Libero":return "Unassigned";
                case "softmaster|Master app":return "App master";
                case "focus|In primo piano":return "Active app";
                case "app:spotify|Musica":return "Music";
                case "mic|Microfono":case "mute:mic|Microfono":return "Microphone";
                case "system|Sistema":return "System";
                case "key:MediaPreviousTrack|Precedente":return "Previous";
                case "key:MediaPlayPause|Play / Pausa":return "Play / Pause";
                case "key:MediaNextTrack|Successivo":return "Next";
                case "sys:capture|Cattura":return "Screen snip";
                case "sys:folder|Esplora file":return "Files";
                case "key:Ctrl+C|Copia":return "Copy";
                case "key:Ctrl+V|Incolla":return "Paste";
                case "key:Ctrl+Z|Annulla":return "Undo";
                case "key:Ctrl+Y|Ripeti":return "Redo";
                case "key:Ctrl+S|Salva":return "Save";
                case "key:Win+V|Appunti":return "Clipboard";
                case "key:Ctrl+F|Cerca":return "Find";
                case "sys:previous|Cambia app":return "Switch app";
                case "key:Ctrl+T|Nuova scheda":return "New tab";
                case "key:Ctrl+Shift+T|Riapri scheda":return "Reopen tab";
                case "key:Alt+Left|Indietro":return "Back";
                case "key:Alt+Right|Avanti":return "Forward";
                case "key:F5|Ricarica":return "Reload";
                case "key:Ctrl+L|Indirizzo":return "Address";
                case "key:Ctrl+D|Preferiti":return "Bookmark";
                case "key:Win+Left|A sinistra":return "Snap left";
                case "key:Win+Right|A destra":return "Snap right";
                case "key:Win+Up|Ingrandisci":return "Maximize";
                case "key:Win+Down|Riduci":return "Minimize";
                case "key:Win+I|Impostazioni":return "Settings";
                case "key:Ctrl+Shift+Esc|Gestione att.":return "Task manager";
                default:return b.Name;
            }
        }
    }
}
