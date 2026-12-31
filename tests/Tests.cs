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
            using(var self=Process.GetCurrentProcess()) {
                Check(Audio.ProcessName(self.Id)==self.ProcessName,"Resolve current audio app");
                Check(Audio.ProcessName(0)=="","No app for system PID");
            }
            var opts=new OverlayOptions();
            Check(!opts.Enabled,"Overlay is opt-in");
            foreach(var area in new[]{new System.Drawing.Rectangle(-1080,-836,1080,1872),new System.Drawing.Rectangle(0,0,1920,1032),new System.Drawing.Rectangle(12,30,320,138)}) {
                for(int pos=0;pos<9;pos++) {
                    opts.X=pos%3*50;opts.Y=pos/3*50;
                    var rect=opts.Bounds(area,1.5f);
                    Check(area.Contains(rect),"OSD inside work area");
                    if(area.Width==1920 && pos==8)Check(rect.Right==area.Right-42 && rect.Bottom==area.Bottom-42,"OSD bottom right margin");
                }
            }
            opts.Monitor="__absent__"; opts.Validate();
            opts.Scale=0;
            bool rejected=false;try{opts.Validate();}catch(InvalidDataException){rejected=true;}
            Check(rejected,"Invalid display scaling");
            var idleCfg=new Lighting{Idle=3,Seconds=60,RestSeconds=90};
            Check(idleCfg.IdleEffect(59999,-1)==0 && idleCfg.IdleEffect(60000,-1)==3,"Precise controller idle threshold");
            Check(idleCfg.IdleEffect(149999,-1)==3 && idleCfg.IdleEffect(150000,-1)==6,"Rest starts after animation");
            Check(idleCfg.IdleEffect(0,2)==0 && idleCfg.IdleEffect(4999,2)==0 && idleCfg.IdleEffect(5000,2)==2,"Touch takes priority for five seconds");
            Check(idleCfg.IdleEffect(170000,4)==4 && idleCfg.IdleEffect(170000,0)==0,"App rule overrides rest");
            Check(Lighting.TimeLeft(59999)=="01:00" && Lighting.TimeLeft(1)=="00:01" && Lighting.TimeLeft(-1)=="00:00","Time display");
            idleCfg.RestSeconds=0;
            Check(idleCfg.IdleEffect(9000000,-1)==3,"Legacy profiles do not expire");
            idleCfg.Idle=0;
            Check(idleCfg.IdleEffect(9000000,-1)==0,"Idle disabled");
            var balanced=SoftMaster.Scale(new[]{.3f,.6f},.5f);
            Check(SoftMaster.Matches(balanced,new[]{.15f,.30f}),"Master preserves L/R balance");
            Check(!SoftMaster.Matches(balanced,new[]{.16f,.31f}),"External channel change");
            var available=new AppCatalog();
            available.Add("Emby.Client.WinUI","Emby",null,false,false);
            available.Add("Emby.Client.WinUI",null,null,true,true);
            available.Add("vlc","VLC",null,false,false);
            Check(available.Items.Count()==2 && available.Has("emby.client.winui"),"Merge installed apps and active sessions");
            Check(available.Items.Single(a=>a.Audio).Name=="Emby","Keep friendly name");
            var bindings=Profile.Factory(false);
            bindings.Slots[0].Target="app:Emby.Client.WinUI";
            bindings.Slots[8].Target="group:vlc,Emby.Client.WinUI";
            bindings.Slots[9].Target="mute:app:Emby.Client.WinUI";
            bindings.Slots[10].Target="mute:group:unknown,vlc";
            bindings.Lights.Rules.Add(new Cue{App="absent"});
            available.RemoveUnavailable(bindings);
            Check(bindings.Slots[0].Target!="" && bindings.Slots[8].Target!="" && bindings.Slots[9].Target!="","Available mixer sources");
            Check(bindings.Slots[10].Target=="" && bindings.Lights.Rules.Count==0,"Drop absent app links and rules");
            Check(bindings.Slots[17].Target=="mute:mic" && bindings.Slots[32].Target=="sys:previous","System actions unaffected");
            Check(Startup.Command(@"C:\Test Folder\MiVol.exe")=="\"C:\\Test Folder\\MiVol.exe\" --tray","Quoted hidden startup");
            foreach(bool sonar in new [] {false,true}) {
                Profile p=Profile.Factory(sonar);
                p.Validate();
                Check(p.Slots[33+16+12].Target=="key:Win+Down","Layer B window shortcut");
                int[] pads={89,90,40,41,42,43,44,45,87,88,91,92,86,93,94,95};
                string[] expected={"mute:mic","mute:master","key:MediaPreviousTrack","key:MediaPlayPause",
                    "key:MediaNextTrack","sys:capture","sys:folder","sys:desktop","key:Ctrl+C","key:Ctrl+V",
                    "key:Ctrl+Z","key:Ctrl+Y","key:Ctrl+S","key:Win+V","key:Ctrl+F","sys:previous"};
                for(int n=0;n<pads.Length;n++) {
                    var packet=Packet.Decode(0x7f0090+(pads[n]<<8),true,0);
                    Check(p.Slots[p.Match(packet.Input)].Target==expected[n],"Layer A action "+(n+1));
                }
                for(int i=0;i<66;i++) {
                    var item=p.Slots[i];
                    Check(p.Match(item.Input)==i,"Unique mapping");
                    if(item.Target.StartsWith("key:")) {
                        var keys=Hotkey.Parse(item.Target.Substring(4));
                        Check(keys!=null,"Invalid default "+item.Target);
                        var packets=Hotkey.Build(keys,false,IntPtr.Zero);
                        for(int j=0;j<keys.Length;j++) {
                            var down=packets[j];var up=packets[packets.Length-1-j];
                            Check((down.key!=0 || down.scan!=0) && down.key==up.key && down.scan==up.scan &&
                                (down.flags|2)==up.flags,"Matched key up: "+item.Target);
                        }
                    }
                }
                Check(p.Match(Packet.Decode(0x7f01ba).Input)==0,"A dial");
                Check(p.Match(Packet.Decode(0x7f09ba).Input)==8,"A fader");
                Check(p.Match(Packet.Decode(0x7f0aba).Input)==41,"B fader");
                foreach(int i in new[]{8,41})Check(p.Slots[i].Target=="master" && p.Slots[i].Mode=="Direct","Direct master preset");
                for(int b=0;b<2;b++)for(int v=0;v<=127;v++){
                    var packet=Packet.Decode(0xe8+(v<<16),true,b);
                    Check(p.Match(packet.Input)==8+33*b && packet.Value==v,"MC fader full range");
                }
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
            var scan=Hotkey.Build(Hotkey.Parse("Ctrl+Left"),false,IntPtr.Zero);
            Check(scan[0].flags==8 && scan[0].scan==29 && scan[1].flags==9,"Left Ctrl plus extended arrow");
            var vk=Hotkey.Build(Hotkey.Parse("Ctrl+Left"),true,IntPtr.Zero);
            Check(vk[0].flags==0 && vk[0].key==162 && vk[1].key==37,"Compatibility keys");
            var media=Hotkey.Build(Hotkey.Parse("MediaPlayPause"),false,IntPtr.Zero);
            Check(media[0].key==179 && media[0].flags==1 && media[1].flags==3,"Media keys");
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
            var repeat=LedFrame.Build(p,0,levels,read,s,0);
            Check(f.SameOutput(repeat) && !f.SameOutput(null),"Suppress only duplicate frames");
            repeat.Protected[3]=true;
            Check(!f.SameOutput(repeat),"Mute protection changes reach the writer");
            repeat.Protected[3]=false;repeat.Effect++;
            Check(!f.SameOutput(repeat),"Start selected animation");
            repeat.Effect--;repeat.Values[24]=0;
            Check(!f.SameOutput(repeat),"Send changed bank");
            repeat.Values[24]=127;repeat.Sequence=LedSequence.Example();
            Check(!repeat.SameOutput(repeat),"Publish live sequence edits");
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
        static void SequenceTests() {
            var seq=LedSequence.Example();
            seq.Validate(); int wait;
            seq.Frames[0].Ms=125;seq.Frames[1].Ms=770;
            Check(seq.At(0,out wait)==0 && wait==125,"Timeline starts at first step");
            Check(seq.At(124,out wait)==0 && wait==1,"Last millisecond");
            Check(seq.At(125,out wait)==1 && wait==770,"Exact frame change");
            Check(seq.At(895,out wait)==2 && wait==220,"Variable frame duration");
            Check(seq.At(seq.Duration()*5000L+125,out wait)==1,"No loop drift");
            seq.Loop=false;
            Check(seq.At(seq.Duration(),out wait)==-1 && wait==-1,"One shot ends");
            var c=seq.Copy(); c.Frames[0].Rings[0]=-11;
            Check(seq.Frames[0].Rings[0]!=-11,"Independent copies");
            var draft=c.Frames[0]; draft.Set(15,true); draft.Set(0,false);
            var frame=new LedFrame {Sequence=c};
            frame.Values[8]=127;frame.Values[24]=127;frame.Protected[0]=true;
            var values=new int[26];
            Check(frame.Render(0,values)==125 && values[0]==11 && values[23]==127 && values[8]==127 && values[24]==127,"Dots, protection and last pad");
            c.Protect=false;draft.Rings[0]=11;
            frame.Render(0,values);
            Check(values[0]==43 && values[8]==0,"All pads editable");
            Check(frame.Render(c.Duration(),values)==-1 && values.SequenceEqual(frame.Values),"Restores mixer");
            c.Frames[0].Ms=0;
            bool failed=false;try { c.Validate(); }catch(InvalidDataException){failed=true;}
            Check(failed,"Unsafe duration rejected");
            var p=Profile.Factory(false);var cfg=p.Lights;
            cfg.Sequences.Add(seq); c=seq.Copy();c.Name="Test";cfg.Sequences.Add(c);
            cfg.Idle=Lighting.Patterns.Length+1;
            cfg.Rules.Add(new Cue{App="demo",Effect=cfg.Idle-1});
            var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".json");
            try {
                p.Save(file);
                var loaded=Profile.Load(file).Lights;
                Check(loaded.Title(loaded.Idle)=="Test" && loaded.Sequence(loaded.Idle).Frames[0].Ms==125,"Custom pattern saved");
                loaded.RemoveSequence(0);loaded.Validate();
                Check(loaded.Title(loaded.Idle)=="Test" && loaded.Rules[0].Effect==0,"Remove and reindex");
            }finally{File.Delete(file);}
        }
        [STAThread] static int Main(string[] args) {
            Profile.DataDirectory=Path.Combine(Path.GetTempPath(),"MiVol.Tests."+Guid.NewGuid().ToString("N"));
            try {
                Check(Engine.Compatible(),"Engine ABI");
                if(args.Length==2 && args[0]=="--soak-minutes") {
                    EngineSoak(int.Parse(args[1]));return 0;
                }
                if(args.Length==2 && args[0]=="--bench-inputs") {
                    benchInputs=int.Parse(args[1]);
                    if(benchInputs<1 || benchInputs>4)throw new ArgumentOutOfRangeException();
                    SilentSession();return 0;
                }
                if(args.Length==1 && args[0]=="--r00") {
                    OutputChangeTests.Run(true);
                    return 0;
                }
                Logic(); StudioGridTests.Run(); StudioLearnTests.Run(); StudioMixerLogic(); StudioIndicatorLogic(); StudioMappingLogic(); StudioStartTests.Run(); LightTests(); SequenceTests(); InterfaceLogic(); LayoutLogic(); LibraryLogic(); QuickLogic(); MidiSessionTests(); MultiLogic();
                ContributionTests.Run();
                OutputChangeTests.Run(false);
                OutputChangeTests.Recovery();
                Compatibility(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","tests","fixtures","v1"));
                if(args.Contains("--desktop"))Application.EnableVisualStyles();
                // The desktop test shuts down its STA message loop. Exercise the
                // real silent session before that shutdown so queued MIDI can run.
                if(args.Contains("--pipe-test"))EngineProtocol();
                if(args.Contains("--engine-test")) { EngineRecovery();engineTest=true;SilentSession();engineTest=false; }
                if(args.Contains("--audio"))SilentSession();
                if(args.Contains("--desktop")) {DesktopTest(); QuickDesktop();}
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
                    d.overlayOptions.Enabled=false;
                    sound.PlayLooping();
                    string id="app:"+Process.GetCurrentProcess().ProcessName;
                    d.profile=Profile.Factory(false); d.profile.Slots[0].Target=id;
                    d.profile.Slots[0].Mode="Direct";
                    for(int i=0;i<20 && d.audio.Read(id)==null;i++) {
                        System.Threading.Thread.Sleep(100); d.audio.Refresh();
                    }
                    var original=d.audio.Read(id); Check(original!=null,"Missing test session");
                    try {
                        if(engineTest){IsolatedEngine(d,id);return;}
                        if(benchInputs>0){BenchmarkInputs(d,id);return;}
                        var ch=d.audio.OwnChannel;
                        Check(ch!=null,"Test session channel control missing");
                        uint channels; ch.Count(out channels);
                        var initial=new float[channels]; var observed=new float[channels];
                        ch.GetAll(channels,initial);
                        d.audio.Channels.Clear(); d.audio.Channels.Add("self",ch);
                        var recovery=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".json");
                        d.audio.Software=new SoftMaster(recovery);
                        try {
                            foreach(int bank in new[]{0,1}) {
                                d.profile.Slots[8+bank*33].Target="softmaster";
                                foreach(int v in new[]{10,45,95,0,127,64}) {
                                    d.OnPacket(Packet.Decode(0xe8+(v<<16),true,bank));
                                    ch.GetAll(channels,observed);
                                    Check(SoftMaster.Matches(observed,SoftMaster.Scale(initial,v/127f)),"Effective channel gain");
                                    Check(Math.Abs(d.audio.Read("softmaster").Value-v/127f)<.001f,"On-screen master");
                                    Check(d.audio.Read(id).Value==original.Value && d.audio.Read(id).Muted==original.Muted,"App slider and mute untouched");
                                }
                            }
                            Check(File.Exists(recovery),"Channel recovery saved");
                            var resumed=new SoftMaster(recovery);
                            resumed.Resume(d.audio.Channels);
                            Check(Math.Abs(resumed.Gain-64/127f)<.001f,"Recover software master level");
                            Check(resumed.Set(d.audio.Channels,.4f),"Recover interrupted control");
                            ch.GetAll(channels,observed);
                            Check(SoftMaster.Matches(observed,SoftMaster.Scale(initial,.4f)),"No double attenuation");
                            resumed.Restore(d.audio.Channels);
                            ch.GetAll(channels,observed);
                            Check(SoftMaster.Matches(initial,observed) && !File.Exists(recovery),"Restore on exit");
                        } finally {
                            d.audio.Software=new SoftMaster(null);
                            Guid context=Guid.Empty;ch.SetAll(channels,initial,ref context);
                            if(File.Exists(recovery))File.Delete(recovery);
                        }
                        d.ChangeLayer(0);d.ResetInput();
                        string group="group:"+id.Substring(4)+",__nonexistent__";
                        Check(d.audio.Write(group,.6f,null) && Math.Abs(d.audio.Read(group).Value-.6f)<.001f,"Group with inactive member");
                        d.audio.Write(id,original.Value,null);
                        d.monitor=true;
                        d.profile.Slots[8].Target=id;
                        d.OnPacket(Packet.Decode(0x4000e8,true,0));
                        Check(Math.Abs(d.incoming[8].Value-64/127f)<.001f,"Monitor fader moves");
                        d.OnPacket(Packet.Decode(0x4210b0,true,0));
                        var prev=d.incoming[0].Value;
                        d.OnPacket(Packet.Decode(0x7f2090,true,0));
                        d.OnPacket(Packet.Decode(0x0310b0,true,0));
                        Check(d.incoming[0].Value>prev,"Monitor encoder moves");
                        Check(d.audio.Read(id).Muted==original.Muted && d.audio.Read(id).Value==original.Value,"Monitor is passive");
                        d.monitor=false;
                        d.ResetInput();
                        d.profile.Slots[41].Target=id;
                        foreach(int bank in new[]{0,1}) {
                            d.audio.Write(id,1f,null);
                            foreach(int sample in new[]{28,29,30,31,32,63,100,127,0}) {
                                d.OnPacket(Packet.Decode(0xe8+(sample<<16),true,bank));
                                Check(!d.waiting[8+33*bank] && Math.Abs(d.audio.Read(id).Value-sample/127f)<.001f,"Direct fader without crossing");
                            }
                            d.OnPacket(Packet.Decode(0xba+((9+bank)<<8)+(44<<16),false,bank));
                            Check(Math.Abs(d.audio.Read(id).Value-44/127f)<.001f,"Direct Standard fader");
                        }
                        d.profile.Slots[8].Mode="Pickup";
                        d.audio.Write(id,.5f,null);
                        d.OnPacket(Packet.Decode(0x2000e8,true,0));
                        Check(d.waiting[8] && Math.Abs(d.audio.Read(id).Value-.5f)<.001f,"Show input while waiting for pickup");
                        d.OnPacket(Packet.Decode(0x4000e8,true,0));
                        Check(!d.waiting[8] && Math.Abs(d.audio.Read(id).Value-64/127f)<.001f,"Fader captures");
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
                        using(d.inspector=new Inspector(d)) {
                            d.OnPacket(Packet.Decode(0x2401ba));
                            d.inspector.RefreshLive();
                            Check(d.inspector.Outcome.Contains("28%"),"Observed audio volume");
                        }
                        d.inspector=null;
                        Check(Math.Abs(d.audio.Read(id).Value-36/127f)<.001f,"CC volume");
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted!=original.Muted,"Press to mute");
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted!=original.Muted,"Ignore duplicate");
                        d.OnPacket(Packet.Decode(0x00008a));
                        d.OnPacket(Packet.Decode(0x7f009a));
                        Check(d.audio.Read(id).Muted==original.Muted,"Second press");
                        d.ResetInput();d.midi.Online=true;d.midi.Status="X-TOUCH MINI";
                        d.profile.Lights.Enabled=false;
                        d.OnPacket(Packet.Decode(0x7f2090,true,0));
                        Check(d.holdSlot==0 && d.audio.Read(id).Muted==original.Muted,"Hold never mutes on press");
                        d.OnPacket(Packet.Decode(0x002080,true,0));
                        Check(d.holdSlot<0 && d.audio.Read(id).Muted!=original.Muted,"Tap toggles mute on release");
                        L.QuickAssign=false;
                        d.OnPacket(Packet.Decode(0x7f2090,true,0));
                        Check(d.holdSlot<0 && d.audio.Read(id).Muted==original.Muted,"Opt out restores immediate mute");
                        L.QuickAssign=true;d.midi.Online=false;
                        d.profile=Profile.Factory(false);d.profile.Version=2;
                        var layout=d.profile.Layout=ControlLayout.Create(5,0,3);
                        layout.Items[4].Map=new Binding{Target=id,Input="CC:1:16",Mode="Direct"};
                        layout.Items[5].Map=new Binding{Target="mute:"+id,Input="Note:1:32"};
                        d.LoadSurface();d.SetMonitor(true);
                        var before=d.audio.Read(id);
                        d.Receive(0x3010b0);d.Receive(0x7f2090);d.Receive(0x002080);
                        Check(d.audio.Read(id).Value==before.Value && d.audio.Read(id).Muted==before.Muted,"Custom test mode stays passive");
                        d.SetMonitor(false);
                        d.Receive(0x3010b0);
                        Check(Math.Abs(d.audio.Read(id).Value-48/127f)<.001f,"Fifth fader controls the test session");
                        d.Receive(0x7f2090);d.Receive(0x002080);
                        Check(d.audio.Read(id).Muted!=before.Muted,"Custom first button mutes");
                        d.Receive(0x7f2090);d.Receive(0x002080);
                        Check(d.audio.Read(id).Muted==before.Muted,"Custom first button unmutes");
                        layout.Move(4,7);d.LoadSurface();
                        d.Receive(0x2010b0);
                        Check(Math.Abs(d.audio.Read(id).Value-32/127f)<.001f,"Reordered fader keeps the session");
                        var rail=d.BoardRail(7);
                        d.DragBoard(7,rail.Bottom-rail.Height*.25f);
                        Check(Math.Abs(d.audio.Read(id).Value-.25f)<.001f,"Custom mouse fader uses visible track");
                        MultiAudio(d,id);
                    } finally {
                        d.audio.Write(id,original.Value,original.Muted); sound.Stop();
                    }
                }
            }
        }
        static void DesktopTest() {
            MidiSessionDesktop(); MultiDesktop();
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
                        InterfaceDesktop(d); LayoutDesktop(d);
                        using(var isolated=new Desk(false))LibraryDesktop(isolated);
                        var osdOptions=new OverlayOptions{Enabled=true,Monitor="__removed__"};
                        Check(osdOptions.Display().Primary,"OSD monitor fallback");
                        using(var window=new OverlayEditor(osdOptions,1)) {
                            Check(window.Controls.OfType<Button>().Count(b=>b.AccessibleName!=null)==9,"OSD positions");
                        }
                        Check(d.trayIcon.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Any(item=>item.Text=="Avvia con Windows"),"Tray startup menu");
                        Check(d.Hit(Contrast?new System.Drawing.PointF(616,634):new System.Drawing.PointF(1046,621))==108,"Background button");
                        using(var settings=new Editor(d.profile,-1,d.audio,d.midi)) {
                            Check(settings.Controls.OfType<CheckBox>().Any(c=>c.Text.Contains("Avvia con Windows") && c.Checked==Startup.Enabled),"Startup preference");
                            Check(settings.Controls.OfType<Button>().Any(b=>b.Text=="Esci da MiVol"),"Exit without tray");
                        }
                        d.AssumeMC();d.PortChanged(false,"Offline");d.PortChanged(true,"X-TOUCH MINI");
                        Check(d.mackie,"Keep explicit MC across USB reconnection");
                        d.PortChanged(false,"Offline");d.PortChanged(true,"Other MIDI");
                        Check(!d.mackie,"Never assume MC for a different controller");
                        d.profile=Profile.Factory(true);
                        d.touched=-61000;
                        d.UpdateLevels();
                        Check(d.touched==-61000,"Audio polling leaves idle timer intact");
                        d.OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,10,10,120));
                        d.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,1,1,0));
                        Check(d.touched==-61000,"PC input leaves MIDI idle timer intact");
                        d.monitor=true;
                        d.OnPacket(Packet.Decode(0x0110b0,true,0));
                        Check(d.touched>=0,"Physical activity resets idle timer");
                        d.monitor=false;
                        d.Restore(); Check(d.Visible,"Restore");
                        d.Background(); Check(!d.Visible && d.timer.Enabled && d.trayIcon.Visible,"Hidden mixer still running");
                        d.Restore(); Check(d.Visible && d.WindowState==FormWindowState.Normal,"Restore from background");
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
