using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static void InterfaceLogic() {
            var p=Profile.Factory(false);
            p.Slots[8].Mode="Pickup";p.Slots[41].Target="app:example";
            Configure(p,"Other MIDI",0);
            Check(p.Port=="Other MIDI" && p.Slots[8].Mode=="Pickup" && p.Slots[41].Target=="app:example","Keep mappings");
            Configure(p,"",2);
            Check(p.Slots[8].Target=="softmaster" && p.Slots[41].Target=="softmaster" && p.Slots[8].Mode=="Direct","Software faders");
            Configure(p,"",1);
            Check(p.Slots[8].Target=="master" && p.Slots[41].Target=="master","Hardware faders");
            Check(p.Slots[8].Input=="CC:11:9" && p.Slots[41].Input=="CC:11:10","Keep fader MIDI");
            var lights=new Lighting();
            L.English=true;
            Check(lights.Title(1)=="Wave" && Lighting.Triggers[0]=="Foreground","English effects");
            Check(L.Label(p.Slots[25])=="Copy" && p.Slots[25].Name=="Copia","Translate without editing");
            Check(L.Label(new Binding {Name="Copia",Target="app:example"})=="Copia","User labels preserved");
            L.English=false;
            Check(lights.Title(1)=="Onda" && L.Label(p.Slots[25])=="Copia","Return to Italian");
            Check(order.Length==order.Distinct().Count(),"Unique keyboard order");
        }
        static void InterfaceDesktop(Desk d) {
            var msg=new Message();
            var root=d.AccessibilityObject;
            Check(root.GetChildCount()==order.Length,"Accessible controls");
            for(int i=0;i<order.Length;i++) {
                int id=order[i];var r=BoundsOf(id);
                Check(d.Hit(new PointF(r.Left+r.Width/2,r.Top+r.Height/2))==id,"Hit map "+id);
                Check(!String.IsNullOrEmpty(root.GetChild(i).Name),"Accessible name "+id);
                d.ProcessCmdKey(ref msg,Keys.Tab);
                Check(d.focusId==id,"Tab order "+id);
            }
            d.ProcessCmdKey(ref msg,Keys.Tab);Check(d.focusId==115,"Tab wraps to the controller selector");
            d.ProcessCmdKey(ref msg,Keys.Shift|Keys.Tab);Check(d.focusId==108,"Reverse Tab wraps to background");
            d.ProcessCmdKey(ref msg,Keys.Control|Keys.D2);Check(d.layer==1,"Keyboard bank B");
            d.ProcessCmdKey(ref msg,Keys.Control|Keys.D1);Check(d.layer==0,"Keyboard bank A");
            d.ProcessCmdKey(ref msg,Keys.Escape);
            Check(d.focusId==-1,"Reset navigation");
            L.Guided=false;d.ScheduleWelcome(true);Check(d.welcome,"Setup for new profiles");
            d.ScheduleWelcome(false);Check(!d.welcome,"Monitor skips setup");
            L.Guided=true;d.ScheduleWelcome(true);Check(!d.welcome,"Keep existing setup");
            foreach(bool en in new[]{true,false}) {
                L.English=en;
                using(d.guide=new Guide(d)) {
                    d.guide.Opacity=0;d.guide.StartPosition=FormStartPosition.Manual;
                    d.guide.Location=new Point(-16000,-16000);d.guide.Show();
                    d.OnPacket(Packet.Decode(0x7f5590,true,0));d.guide.RefreshLive();
                    Check(d.layer==0 && d.pressed.Count==0,"Passive guide");
                    Check(d.guide.Controls.OfType<Label>().Any(x=>x.Text.Contains("Note 1/85")),"Guide signal");
                    d.guide.Next();d.guide.Next();
                    Check(d.guide.Controls.OfType<Button>().Any(x=>x.Text==L.T("Salva e chiudi","Save and close")),"Final step");
                    d.guide.Close();
                }
                d.guide=null;
                using(var editor=new Editor(d.profile,25,d.audio,d.midi))
                    Check(editor.Controls.OfType<TextBox>().Any(x=>x.Text==L.T("Copia","Copy")),"Localized editor");
                using(d.inspector=new Inspector(d)) {
                    var view=d.inspector;
                    d.SetMonitor(true);
                    d.OnPacket(Packet.Decode(0x7f5e90,true,0));
                    d.OnPacket(Packet.Decode(0x005e80,true,0));view.RefreshLive();
                    Check(view.Count==2 && view.Outcome.Contains(L.T("Nessuna azione","No action")),"Release preserves result");
                    for(int i=0;i<1024;i++)d.OnPacket(Packet.Decode(0x0110b0,true,0));
                    view.RefreshLive();
                    Check(view.Count==Inspector.Limit,"Bounded events");
                    view.Clear(); d.Receive(0x0001c0);view.RefreshLive();
                    Check(view.Count==1 && view.Outcome.Contains("CC"),"Unsupported MIDI event");
                    view.Clear(); view.Paused=true;
                    d.OnPacket(Packet.Decode(0x7f5590,true,0));view.RefreshLive();
                    Check(d.layer==1 && view.Count==0,"Pause log only");
                    view.Paused=false;d.SetMonitor(false);
                    d.OnPacket(Packet.Decode(0x7f7f9a));view.RefreshLive();
                    Check(view.Count==1 && view.Outcome.Contains("MIDI Learn"),"Unknown mapping");
                    d.ChangeLayer(0);d.ResetInput();
                }
                d.inspector=null;
            }
        }
    }
}
