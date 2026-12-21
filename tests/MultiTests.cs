using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static void MultiLogic() {
            var p=Profile.Factory(false);
            p.Additional[0]=TestBoard("Pad","app:first");
            p.Additional[1]=TestBoard("Knob","softmaster");
            p.Version=p.Schema;
            string file=Path.Combine(Profile.DataDirectory,"ports.json");
            p.Save(file);
            var saved=Profile.Load(file);
            Check(saved.Version==3 && saved.Bindings.Any(b=>b.Target=="softmaster"),"Additional master participates in recovery");
            Check(saved.Additional[0].Match("CC:1:16")==0 && saved.Additional[1].Items[0].Map.Target=="softmaster","Same CC distinct layouts");
            foreach(string name in new[]{"","PAD","X-TOUCH MINI","\0"}) {
                bool bad=false;
                try {p.SaveAdditional(2,TestBoard(name,"master"));}catch(InvalidDataException){bad=true;}
                Check(bad && p.Additional[2]==null && p.Schema==3,"Invalid extra, atomic rollback");
            }
            p.Additional[0]=p.Additional[1]=null;
            Check(p.Schema==1,"Removing extra inputs restores original format");
            var list=new[]{"X-TOUCH MINI","Pad","Knob","Fader"};
            var drivers=list.Select(n=>new FakeInput{Inputs=list}).ToArray();
            using(var owner=new Midi(()=>true,drivers[0])) {
                var ports=new Midi[4];ports[0]=owner;
                for(int i=1;i<4;i++) {
                    ports[i]=owner.Attach(i-1,()=>true,drivers[i]);
                    ports[i].Reconnect(list[i]);
                }
                Check(owner.PollAll() && ports.All(m=>m.Online),"Four simultaneous ports");
                Check(drivers[0].Scans==1 && drivers.Skip(1).All(f=>f.Scans==0),"Single enumeration");
                uint first=drivers[0].Token,second=drivers[1].Token;
                drivers[0].Inputs=new[]{list[0],list[2],list[3]};
                Check(!owner.PollAll() && !ports[1].Online && ports[3].Online,"One input offline");
                for(int i=0;i<10;i++) {
                    foreach(var f in drivers)f.Inputs=i%2==0?list.Reverse().ToArray():list;
                    Check(owner.PollAll() && drivers[1].Token!=second && drivers[0].Token==first,"Independent reopening");
                    second=drivers[1].Token;
                    drivers[0].Inputs=new[]{list[0],list[1],list[1],list[2],list[3]};
                    Check(!owner.PollAll() && ports[1].NeedsConfirmation && ports[2].Online,"Only ambiguous port stops");
                    ports[1].Reconnect("Pad",true);
                }
                foreach(var f in drivers)f.Inputs=list;
                owner.PollAll();owner.Suspend(true);owner.PollAll();
                Check(ports.All(m=>!m.Online && m.Inbox.State.Session==0),"Group sleep");
                owner.Suspend(false);Check(owner.PollAll() && ports.All(m=>m.Online),"Group wake");
                for(int n=0;n<100;n++) {
                    for(int i=0;i<1000;i++)
                        for(int j=0;j<4;j++)ports[j].Inbox.Push(drivers[j].Token,100000*j+1000*n+i);
                    for(int j=0;j<4;j++) {
                        int expected=100000*j+1000*n;
                        while(ports[j].Inbox.State.Pending>0)ports[j].Inbox.Drain((s,value)=>{
                            if(s!=drivers[j].Token || value!=expected++)throw new Exception("Crossed MIDI input");
                        },()=>{throw new Exception("Unexpected overload");});
                    }
                }
                Check(ports.All(m=>m.Inbox.Completed==100000 && m.Inbox.State.Overruns==0),"400k ordered inputs");
            }
            Check(drivers.All(f=>f.Closes==f.Opens),"Release all handles");
            Console.WriteLine("OK - 4 independent MIDI inputs, one worker scan, reconnect, 400000 ordered messages");
        }

        static void MultiDesktop() {
            using(var d=new Desk(false,true)) {
                var handle=d.Handle;
                d.profile=Profile.Factory(false);d.profile.Lights.Enabled=false;
                d.midi.Ports=new[]{"X-TOUCH MINI","Pad"};
                var extra=d.Extra(0,new FakeInput());
                d.inDialog=true;
                using(d.layoutEditor=new LayoutWindow(d,0)) {
                    var w=d.layoutEditor;
                    w.Opacity=0;w.StartPosition=FormStartPosition.Manual;
                    w.Location=new System.Drawing.Point(-16000,-16000);w.Show();
                    var ports=w.Controls.OfType<ComboBox>().Single();
                    Check(!ports.Items.Contains("X-TOUCH MINI") && ports.Items.Contains("Pad"),"Reserve primary port");
                    ports.SelectedIndex=1;Application.DoEvents();
                    w.Controls.OfType<Button>().Single(b=>b.Text=="MIDI Learn").PerformClick();
                    d.Receive(0x4104b0);
                    Check(w.Draft.Items.All(x=>x.Map.Input==""),"Primary cannot learn into other layout");
                    extra.Midi.Online=true;extra.Midi.Status="Pad";
                    extra.Midi.Inbox.Push(extra.Midi.Inbox.StartSession(),0x4001b0);
                    Application.DoEvents();
                    Check(w.Draft.Items[0].Map.Input=="CC:1:1","Learn from selected port only");
                    var fileBefore=File.Exists(Profile.PathName)?File.ReadAllText(Profile.PathName):null;
                    w.BeginInvoke(new Action(delegate {
                        var editor=Application.OpenForms.OfType<Editor>().Single();
                        editor.Controls.OfType<TextBox>().Single(b=>b.MaxLength==18).Text="Studio";
                        editor.Controls.OfType<ComboBox>().First().SelectedIndex=1;
                        editor.Controls.OfType<Button>().Single(b=>b.Text=="Salva").PerformClick();
                    }));
                    w.Controls.OfType<Button>().Single(b=>b.Text=="Assegna app o azione").PerformClick();
                    Check(w.Draft.Items[1].Map.Name=="Studio" && w.Draft.Items[1].Map.Target=="softmaster","Secondary assignment editor");
                    Check(fileBefore==(File.Exists(Profile.PathName)?File.ReadAllText(Profile.PathName):null),"Draft did not overwrite primary file");
                    w.Controls.OfType<Button>().Single(b=>b.Text=="Salva e prova").PerformClick();
                    var restored=Profile.Load(Profile.PathName);
                    Check(w.DialogResult==DialogResult.OK && restored.Additional[0].Port=="Pad" &&
                        restored.Additional[0].Items[1].Map.Name=="Studio" && !restored.Custom,"Save standalone layout");
                    w.Close();
                }
                d.layoutEditor=null;d.inDialog=false;
                var layout=d.profile.Additional[0];layout.Items[0].Map.Name="Local only";
                extra.Bind(layout,false);extra.Midi.Online=true;extra.Midi.Status="Pad";
                uint session=extra.Midi.Inbox.StartSession();
                using(d.inspector=new Inspector(d)) {
                    extra.Midi.Inbox.Push(session,0x3901b0);Application.DoEvents();
                    string report=d.inspector.ReportText();
                    Check(report.Contains("#2.") && report.Contains("CC:1:1 [57]") && !report.Contains("Pad") && !report.Contains("Local only"),"Anonymous port in report");
                    Check(d.incoming.All(v=>!v.HasValue) && d.layer==0,"Extra leaves Mini state untouched");
                }
                d.inspector=null;
                d.SetMonitor(false);
                for(int n=0;n<=MidiInbox.Capacity;n++)extra.Midi.Inbox.Push(session,0x4101b0);
                Application.DoEvents();Check(d.monitor,"Extra overload protects mixer");
                d.profile.SaveAdditional(0,null);
                File.Delete(Profile.PathName);
            }
        }

        static void MultiAudio(Desk d,string target) {
            var state=d.audio.Read(target);
            var primary=d.midi.Inbox;
            var extra=d.Extra(0,new FakeInput());
            var buttons=ControlLayout.Create(0,0,1);
            buttons.Port="Pad";
            buttons.Items[0].Map=new Binding{Input="CC:1:16",Target="mute:"+target};
            buttons.Validate();
            extra.Bind(buttons,false);
            d.profile.Layout=TestBoard("Fader",target);d.LoadSurface();
            d.midi.Online=extra.Midi.Online=true;
            d.midi.Status="Fader";extra.Midi.Status="Pad";
            uint one=primary.StartSession(),two=extra.Midi.Inbox.StartSession();
            primary.Push(one,0x2a10b0);
            extra.Midi.Inbox.Push(two,0x7f10b0);
            extra.Midi.Inbox.Push(two,0x7f10b0);
            Application.DoEvents();
            var now=d.audio.Read(target);
            Check(Math.Abs(now.Value-42/127f)<.001f && now.Muted!=state.Muted,"Same CC changes volume and mute independently");
            primary.Push(one,0x0010b0);extra.Midi.Inbox.Push(two,0x7f10b0);
            Application.DoEvents();
            Check(d.audio.Read(target).Muted==now.Muted,"A release does not reset B");
            extra.Midi.Inbox.Push(two,0x0010b0);extra.Midi.Inbox.Push(two,0x7f10b0);
            Application.DoEvents();
            Check(d.audio.Read(target).Muted==state.Muted,"B releases and re-triggers");
            extra.Midi.Inbox.EndSession();
            primary.Push(one,0x3010b0);extra.Midi.Inbox.Push(two,0x0010b0);
            Application.DoEvents();
            Check(Math.Abs(d.audio.Read(target).Value-48/127f)<.001f && extra.Midi.Inbox.State.Stale==1,"A still works while B disconnected");
            d.midi.Online=extra.Midi.Online=false;
        }
    }
}
