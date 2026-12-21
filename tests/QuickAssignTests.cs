using System;
using System.IO;
using System.Linq;

namespace MiVol {
    partial class Desk {
        static void QuickLogic() {
            var p=Profile.Factory(false);
            for(int bank=0;bank<2;bank++)for(int n=0;n<8;n++) {
                int slot=33*bank+n;
                var packet=Packet.Decode(0x7f2090+(n<<8),true,bank);
                Check(QuickSlot(p,p.Match(packet.Input),packet)==slot,"MC quick assignment");
                packet=Packet.Decode(0x7f009a+((24*bank+n)<<8));
                Check(QuickSlot(p,p.Match(packet.Input),packet)==slot,"Standard quick assignment");
            }
            var press=Packet.Decode(0x7f2090,true,0);
            p.Slots[9].Target="key:F1";
            Check(QuickSlot(p,9,press)<0,"Keep custom press");
            p.Slots[9].Target="channel:0";p.Slots[0].Input="CC:2:7";
            Check(QuickSlot(p,9,press)<0,"Keep learned controller mapping");
            Check(!CanAssign("") && !CanAssign("ApplicationFrameHost") && !CanAssign("Bad,App"),"Reject unusable identifiers");
            Check(CaptionFor("Emby.Client.WinUI")=="Emby" && CaptionFor("game.launcher")=="game.launcher","Readable app names");
            var old=p.Slots[0];old.Ring=2;old.Step=7;old.Reverse=true;
            var next=AppBinding(old,"Emby.Client.WinUI");
            Check(next.Target=="app:Emby.Client.WinUI" && next.Input==old.Input && next.Ring==2 &&
                next.Step==7 && next.Reverse && old.Target=="focus","Keep knob configuration");
            bool failed=false;
            try {SaveBinding(p,0,next,"\0");}catch(ArgumentException){failed=true;}
            Check(failed && p.Slots[0]==old,"Failed save leaves the old binding intact");
        }

        static void QuickDesktop() {
            string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".json");
            try {
                using(var d=new Desk(false)) {
                    d.profile=Profile.Factory(false);d.profile.Lights.Enabled=false;
                    d.overlayOptions.Enabled=false;d.quickPath=file;
                    d.midi.Status="X-TOUCH MINI";d.midi.Online=true;
                    int pid=12345678;
                    d.activeProcess=()=>pid;d.processName=i=>"Emby.Client.WinUI";
                    var down=Packet.Decode(0x7f2090,true,1);
                    var up=Packet.Decode(0x002080,true,1);
                    d.SetMonitor(true);d.OnPacket(down);d.OnPacket(up);
                    Check(d.holdSlot==-1 && !d.holdTimer.Enabled && !File.Exists(file),"No assignment in monitor");
                    d.SetMonitor(false);
                    var old=d.profile.Slots[33];
                    d.OnPacket(down);d.OnPacket(down);
                    Check(d.holdSlot==33 && d.holdTimer.Enabled && d.layer==1,"Arm once in background");
                    d.holdStart-=HoldMs+20;d.PreviewHold();
                    Check(!File.Exists(file) && d.holdApp=="Emby.Client.WinUI","Preview leaves profile unchanged");
                    d.OnPacket(up);
                    var saved=Profile.Load(file);
                    Check(!d.holdTimer.Enabled && saved.Slots[33].Target=="app:Emby.Client.WinUI" && saved.Slots[33].Name=="Emby","Release saves on B");
                    Check(saved.Slots[0].Target=="focus" && saved.Slots[41].Target=="master" && saved.Slots[42].Target=="channel:0","Keep other assignments");
                    d.UndoQuick();
                    Check(Profile.Load(file).Slots[33].Target==old.Target && !d.CanUndoQuick(),"Tray undo");
                    d.OnPacket(down);d.holdStart-=HoldMs+20;d.PreviewHold();pid++;
                    d.OnPacket(up);
                    Check(d.profile.Slots[33]==old && !d.CanUndoQuick(),"Focus change cancels");
                    d.OnPacket(down);d.holdStart-=HoldMs+20;d.PreviewHold();
                    d.OnPacket(Packet.Decode(0x0110b0,true,1));d.OnPacket(Packet.Decode(0x0110b0,true,1));d.OnPacket(up);
                    Check(d.holdSlot<0 && d.blockedKnob<0 && !d.incoming[33].HasValue && d.profile.Slots[33]==old,"Cancel turn never moves the channel");
                    d.OnPacket(down);d.holdStart-=CancelMs+20;d.PreviewHold();d.OnPacket(up);
                    Check(d.holdSlot<0 && !d.holdTimer.Enabled && d.profile.Slots[33]==old,"Timeout");
                    d.OnPacket(down);d.PortChanged(false,"Offline");d.OnPacket(up);
                    Check(d.holdSlot<0 && !d.holdTimer.Enabled && d.profile.Slots[33]==old,"Disconnect cancels");
                    d.midi.Online=false;
                }
            } finally {
                foreach(string entry in new[]{file,file+".bak",file+".tmp"})if(File.Exists(entry))File.Delete(entry);
            }
        }
    }
}
