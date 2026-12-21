using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Media;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static int checks;
        static void Check(bool success, string message) {
            if(!success) throw new Exception(message);
            checks++;
        }
        static void Logic() {
            foreach(bool sonar in new [] {false,true}) {
                Profile p=Profile.Factory(sonar);
                p.Validate();
                for(int i=0;i<66;i++) {
                    var item=p.Slots[i];
                    Check(p.Match(item.Input)==i,"Unique mapping");
                    if(item.Target.StartsWith("key:")) Check(Hotkey.Parse(item.Target.Substring(4))!=null,"Invalid default "+item.Target);
                }
                Check(p.Match(Packet.Decode(0x7f01ba).Input)==0,"A dial");
                Check(p.Match(Packet.Decode(0x7f09ba).Input)==8,"A fader");
                Check(p.Match(Packet.Decode(0x7f0aba).Input)==41,"B fader");
                Check(p.Match(Packet.Decode(0x7f12ba).Input)==40,"B dial");
                Check(p.Match(Packet.Decode(0x7f009a).Input)==9,"A push");
                Check(p.Match(Packet.Decode(0x7f2f9a).Input)==65,"B button");
                Check(p.Match(Packet.Decode(0x7f0190).Input)<0,"Channel isolation");
                Check(!Packet.Decode(0x002f9a).Press && !Packet.Decode(0x7f2f8a).Press,"Release");
                Check(Packet.Decode(0x7f01ca)==null,"Program change ignored");
                var f=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".json");
                try {
                    p.Save(f); p.Slots[0].Name="È"; p.Save(f);
                    Check(Profile.Load(f).Slots[0].Name=="È","Round trip");
                    Check(Profile.Load(f+".bak").Slots[0].Name!="È","Backup");
                    p.Slots[1].Input=p.Slots[0].Input;
                    bool failed=false;
                    try { p.Validate(); } catch(InvalidDataException) { failed=true; }
                    Check(failed,"Reject duplicate inputs");
                } finally { File.Delete(f); File.Delete(f+".bak"); }
            }
            var pickup=new Pickup();
            Check(pickup.Move(0,.5f,"Pickup","a")==null,"No jump from zero");
            Check(pickup.Move(66,.5f,"Pickup","a").HasValue,"Crossing");
            Check(pickup.Move(69,66/127f,"Pickup","a").HasValue,"Latch");
            Check(!pickup.Move(70,.9f,"Pickup","a").HasValue,"External change");
            Check(pickup.Move(114,.9f,"Pickup","a").HasValue,"Rearm");
            Check(!pickup.Move(113,.1f,"Pickup","b").HasValue,"New source");
            Check(pickup.Move(127,0,"Direct","c")==1,"Direct");
            Check(pickup.Move(1,1,"Relative","c")==1 && pickup.Move(127,0,"Relative","c")==0,"Clamp");
            Check(Hotkey.Parse("Win+F12").Length==2 && Hotkey.Parse("Ctrl+Alt+9").Length==3,"Shortcuts");
            Check(Hotkey.Parse("Win+Win+A")==null && Hotkey.Parse("Ctrl+")==null && Hotkey.Parse("foo")==null,"Bad keys");
        }
        [STAThread] static int Main(string[] args) {
            try {
                Logic();
                if(args.Contains("--desktop")) DesktopTest();
                if(args.Contains("--audio")) SilentSession();
                Console.WriteLine("OK - "+checks+" checks"); return 0;
            } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
        static void SilentSession() {
            // A second of PCM silence. Only change the test executable's own session.
            using (var stream=new MemoryStream())
            using (var writer=new BinaryWriter(stream)) {
                const int size=88200;
                writer.Write(0x46464952); writer.Write(36+size); writer.Write(0x45564157);
                writer.Write(0x20746d66); writer.Write(16); writer.Write((short)1);
                writer.Write((short)1); writer.Write(44100); writer.Write(88200);
                writer.Write((short)2); writer.Write((short)16);
                writer.Write(0x61746164); writer.Write(size); writer.Write(new byte[size]); stream.Position=0;
                using(var sound=new SoundPlayer(stream))
                using(var d=new Desk(false)) {
                    sound.PlayLooping();
                    string id="app:"+Process.GetCurrentProcess().ProcessName;
                    d.profile=Profile.Factory(false); d.profile.Slots[0].Target=id;
                    d.profile.Slots[0].Mode="Direct";
                    for(int i=0;i<20 && d.audio.Read(id)==null;i++) {
                        System.Threading.Thread.Sleep(100); d.audio.Refresh();
                    }
                    var original=d.audio.Read(id); Check(original!=null,"Missing test session");
                    try {
                        d.OnPacket(Packet.Decode(0x2401ba));
                        Check(Math.Abs(d.audio.Read(id).Value-36/127f)<.001f,"CC volume");
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted!=original.Muted,"Press to mute");
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted!=original.Muted,"Ignore duplicate");
                        d.OnPacket(Packet.Decode(0x00008a));
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted==original.Muted,"Second press");
                    } finally {
                        d.audio.Write(id,original.Value,original.Muted); sound.Stop();
                    }
                }
            }
        }
        static void DesktopTest() {
            Application.EnableVisualStyles();
            using(var d=new Desk(true))
            using(var clock=new System.Windows.Forms.Timer {Interval=100}) {
                // Keep this test isolated from physical MIDI hardware.
                d.profile=Profile.Factory(true);
                d.profile.Port="__MiVol_test_no_port__";
                d.Opacity=0;
                d.StartPosition=FormStartPosition.Manual;
                d.Location=new System.Drawing.Point(-16000,-16000);
                int ticks=0;
                Exception error=null;
                clock.Tick+=delegate {
                    try {
                        if(++ticks>100) throw new Exception("Startup timeout");
                        if(d.first || d.trayIcon==null || d.midi.Status=="Ricerca MIDI…") return;
                        Check(!d.Visible && d.trayIcon.Visible,"Hidden startup");
                        d.Restore(); Check(d.Visible,"Restore");
                        d.Close(); Check(!d.Visible && !d.IsDisposed,"Minimize to tray");
                        d.profile=Profile.Factory(true);
                        d.profile.Slots[65].Target="";
                        d.OnPacket(Packet.Decode(0x7f2f9a));
                        Check(d.layer==1 && d.pressed.Count==1,"Dispatch");
                        d.OnPacket(Packet.Decode(0x7f2f9a));
                        Check(d.pressed.Count==1,"No repeat");
                        d.OnPacket(Packet.Decode(0x002f9a));
                        Check(d.pressed.Count==0,"Released");
                        Console.WriteLine("Audio entries: "+d.audio.Names.Count+" "+d.audio.Error);
                    } catch(Exception e) { error=e; }
                    clock.Stop(); d.quit=true; d.Close(); Application.ExitThread();
                };
                clock.Start(); Application.Run(d);
                if(error!=null) throw error;
            }
        }
    }
}
