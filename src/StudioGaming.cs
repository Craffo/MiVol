using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace MiVol {
    internal static class StudioGaming {
        // Only the Windows executable name belongs in overlay preferences.
        // Never resolve or open a user-provided path, including a network path.
        internal static string Normalize(string item) {
            if(String.IsNullOrWhiteSpace(item))return "";
            string path=item.Trim();
            if(path.Length>=2 && path[0]=='"' && path[path.Length-1]=='"')
                path=path.Substring(1,path.Length-2);
            if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return "";
            int start=0;
            for(int i=0;i<path.Length;i++) {
                char c=path[i];
                if(c=='\\' || c=='/'){start=i+1;continue;}
                if(c==':' && i==1 && ((path[0]>='A'&&path[0]<='Z') || (path[0]>='a'&&path[0]<='z')) &&
                    (path[2]=='\\' || path[2]=='/'))continue;
                if(Char.IsControl(c) || "<>:\"|?*".IndexOf(c)>=0)return "";
            }
            int length=path.Length-start;
            if(length<=4 || length>255 || Char.IsWhiteSpace(path[start]))return "";
            int end=start+length-4;
            int k=start;
            while(k<end && (path[k]=='.' || Char.IsWhiteSpace(path[k])))k++;
            if(k==end)return "";
            return path.Substring(start);
        }

        internal static string[] Clean(string[] items) {
            if(items==null || items.Length==0)return new string[0];
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result=new List<string>();
            foreach(string item in items) {
                string name=Normalize(item);
                if(name.Length!=0 && seen.Add(name))result.Add(name);
            }
            return result.ToArray();
        }

        internal static bool Matches(string[] games,string foreground) {
            if(games==null || games.Length==0)return false;
            string name=Normalize(foreground);
            if(name.Length==0)return false;
            foreach(string item in games)
                if(String.Equals(name,Normalize(item),StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }

        // Audio.Foreground() can fall back to a .NET process enumeration.
        // Ask Windows only for the current foreground PID, with limited query rights.
        [DllImport("kernel32.dll")]
        static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int id);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle process,uint flags,StringBuilder name,ref int length);

        // Only the UI thread routes popups. Reuse just the decision during a
        // burst, never an open handle, title or path. The foreground PID is
        // still read on each batch, so Alt+Tab invalidates the cache at once.
        internal sealed class Decision {
            string[] previousGames;
            int previousPid,tick;
            bool blocked;
            internal bool Lookup(string[] games,int pid,int now,Func<int,string> resolve) {
                if(pid<=0)return false;
                if(previousPid==pid && ReferenceEquals(games,previousGames) && unchecked((uint)(now-tick))<250u)
                    return blocked;
                blocked=Matches(games,resolve(pid));
                previousGames=games;previousPid=pid;tick=now;
                return blocked;
            }
        }
        static readonly Decision active=new Decision();
        static readonly Func<int,string> resolveProcess=ProcessPath;
        static string ProcessPath(int pid) {
            using(var process=OpenProcess(0x1000,false,pid)) {
                if(process.IsInvalid)return null;
                int length=512;
                var path=new StringBuilder(length);
                if(!QueryFullProcessImageName(process,0,path,ref length)) {
                    if(Marshal.GetLastWin32Error()!=122)return null; // ERROR_INSUFFICIENT_BUFFER
                    length=32768;path.EnsureCapacity(length);
                    if(!QueryFullProcessImageName(process,0,path,ref length))return null;
                }
                return path.ToString();
            }
        }
        internal static bool Blocks(OverlayOptions prefs) {
            if(prefs==null || !prefs.Gaming || prefs.Games==null)return false;
            var games=prefs.Games;
            int i=0;
            while(i<games.Length && Normalize(games[i]).Length==0)i++;
            if(i==games.Length)return false;
            try {
                return active.Lookup(games,Audio.ActivePid(),Environment.TickCount,resolveProcess);
            } catch(Exception) { return false; }
        }
    }
}
