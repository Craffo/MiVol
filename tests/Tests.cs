using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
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
                    p.Save(f); p.Slots[0].Name="È";
                    p.Lights.Rules.Add(new Cue { App="Game1",Effect=3,Trigger=2 });
                    p.Slots[1].Step=3; p.Slots[21].Lamp=7; p.Save(f);
                    var q=Profile.Load(f);
                    Check(q.Lights.Rules[0].App=="Game1" && q.Slots[21].Lamp==7 && q.Slots[1].Step==3,"Lighting round trip");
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
            Check(Midi.IsMini("2- X-TOUCH MINI") && !Midi.IsMini("X-TOUCH ONE"),"Mini port only");
            Check(Packet.Decode(0x4310b0,false,0).Input=="CC:1:16","Other devices unmodified");
            Check(Packet.Decode(0x4310b0,true,0).Step==-3 && Packet.Decode(0x0110b0,true,1).Step==1,"Signed MC steps");
            Check(Packet.Decode(0x4010b0,true,0)==null,"No movement");
            Check(Packet.Decode(0x7f5490,true,1).Bank==0 && Packet.Decode(0x7f5590,true,0).Bank==1,"MC layers");
            var map=Profile.Factory(true);
            int[] notes={32,33,34,35,36,37,38,39,89,90,40,41,42,43,44,45,87,88,91,92,86,93,94,95};
            for(int bank=0;bank<2;bank++) {
                for(int n=0;n<8;n++)
                    Check(map.Match(Packet.Decode(0x0110b0+(n<<8),true,bank).Input)==33*bank+n,"MC encoder");
                var fader=Packet.Decode(0x7f00e8,true,bank);
                Check(map.Match(fader.Input)==33*bank+8 && fader.Value==127,"MC fader");
                for(int n=0;n<notes.Length;n++) {
                    var down=Packet.Decode(0x7f0090+(notes[n]<<8),true,bank);
                    var up=Packet.Decode(0x90+(notes[n]<<8),true,bank);
                    Check(map.Match(down.Input)==33*bank+9+n && down.Press && !up.Press,"MC note");
                }
            }
        }
        static void LightTests() {
            var p=Profile.Factory(true);
            Lighting s=p.Lights;
            Level[] levels=Enumerable.Range(0,9).Select(i=>new Level {Value=i/8f,Muted=i==7}).ToArray();
            Func<string,Level> read=id=>id=="mic"?levels[7]:id=="master"?levels[8]:null;
            LedFrame f=LedFrame.Build(p,0,levels,read,s,0);
            Check(f.Values[0]==0 && f.Values[4]==38 && f.Values[7]==42,"Volume to bar");
            Check(f.Values[8]==127 && f.Values[9]==0 && f.Protected[0] && f.Protected[1],"Microphone and master LEDs");
            Check(f.Values[24]==127 && f.Values[25]==0 && LedFrame.Build(p,1,levels,read,s,0).Values[25]==127,"Bank lights");
            Check(LedFrame.Message(0,43)==0x2b30b0 && LedFrame.Message(8,127)==0x7f5990,"Physical MIDI messages");
            Check(LedFrame.Ring(null,1,false)==0 && LedFrame.Ring(levels[8],1,false)==43,"Unavailable and max");
            Check(LedFrame.Ring(levels[7],2,false)==10 && LedFrame.Ring(levels[7],1,true)==0,"Dot and mute");
            var output=new int[26];
            for(int effect=0;effect<Lighting.Patterns.Length;effect++) {
                f.Effect=effect;
                bool ok=true;
                for(int time=0;time<8000;time+=91) {
                    f.Render(time,output);
                    ok &= output[8]==127 && output[9]==0 && output[24]==127 && output[25]==0;
                    ok &= output.Take(8).All(v=>v>=0 && v<=43);
                }
                Check(ok,"Effect preserves mute states");
            }
            p.Slots[20].Lamp=9; s.Mute=2;
            f=LedFrame.Build(p,0,levels,read,s,1);
            Check(f.Values[11]==1 && f.Protected[3],"Custom mute with blink");
            s.Mute=1; f=LedFrame.Build(p,0,levels,read,s,0);
            Check(f.Values[8]==0 && f.Values[9]==127,"Inverted indicator");
            p.Slots[0].Input="CC:11:2"; p.Slots[1].Input="CC:11:1";
            Check(LedFrame.Build(p,0,levels,read,s,0).Values[0]==33,"Follow remapped encoder");
            var t=new Triggers();
            var running=new Dictionary<string,int>();
            s.Rules.Add(new Cue {App="game",Trigger=2,Effect=3});
            s.Rules.Add(new Cue {App="game",Trigger=0,Effect=2});
            s.Rules.Add(new Cue {App="game",Trigger=1,Effect=4});
            Check(t.Select(s,"",running,0)==-1,"No rule");
            running.Add("game",123);
            Check(t.Select(s,"GAME",running,1500)==3,"Start priority");
            Check(t.Select(s,"game",running,9500)==2,"Foreground after intro");
            Check(t.Select(s,"editor",running,9800)==4,"Background rule");
            running.Clear();Check(t.Select(s,"",running,11000)==-1,"Process exit");
        }
        [STAThread] static int Main(string[] args) {
            try {
                Logic(); LightTests();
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
                        string group="group:"+id.Substring(4)+",__nonexistent__";
                        Check(d.audio.Write(group,.6f,null) && Math.Abs(d.audio.Read(group).Value-.6f)<.001f,"Group with inactive member");
                        d.audio.Write(id,original.Value,null);
                        d.monitor=true;
                        d.OnPacket(Packet.Decode(0x7f2090,true,0));
                        d.OnPacket(Packet.Decode(0x0310b0,true,0));
                        Check(d.audio.Read(id).Muted==original.Muted && d.audio.Read(id).Value==original.Value,"Monitor is passive");
                        d.monitor=false;
                        d.audio.Write(id,.5f,null);
                        d.OnPacket(Packet.Decode(0x4310b0,true,0));
                        Check(Math.Abs(d.audio.Read(id).Value-.47f)<.001f,"MC reverse direction");
                        d.profile.Slots[0].Reverse=true; d.profile.Slots[0].Step=2;
                        d.OnPacket(Packet.Decode(0x0110b0,true,0));
                        Check(Math.Abs(d.audio.Read(id).Value-.45f)<.001f,"Custom step and reverse");
                        d.OnPacket(Packet.Decode(0x4110b0,true,0));
                        d.profile.Slots[0].Reverse=false; d.profile.Slots[0].Step=1;
                        d.OnPacket(Packet.Decode(0x0310b0,true,0));
                        Check(Math.Abs(d.audio.Read(id).Value-.5f)<.001f,"MC forward direction");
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
                        d.profile=Profile.Factory(true);
                        d.touched=-61000;
                        d.UpdateLevels();
                        Check(d.touched==-61000,"Audio polling leaves idle timer intact");
                        d.monitor=true;
                        d.OnPacket(Packet.Decode(0x0110b0,true,0));
                        Check(d.touched>=0,"Physical activity resets idle timer");
                        d.monitor=false;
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
