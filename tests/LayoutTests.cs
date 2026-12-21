using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static void RejectLayout(ControlLayout layout,string reason) {
            try {layout.Validate();}catch(InvalidDataException){Check(true,reason);return;}
            Check(false,reason);
        }
        static void LayoutLogic() {
            var p=Profile.Factory(false);
            p.Port="Original";p.Version=2;
            var layout=p.Layout=ControlLayout.Create(5,0,3);
            p.CurrentPort="Other MIDI";p.Validate();
            var view=new LayoutGrid(layout);
            Check(view.Pages==1 && view.Cells[4].Top==view.Cells[0].Top && view.Cells[5].Top>view.Cells[4].Bottom,"Five sliders and three pads");
            Check(!p.Dial(5) && p.Dial(4) && p.Match("CC:11:1")==-1,"Custom types and independent namespace");
            Check(!layout.Learn(0,Packet.Universal(0x7f2090)),"No note for fader");
            Check(layout.Learn(0,Packet.Universal(0x0010b0)) && p.Match("CC:1:16")==0,"Zero-valued CC and raw wire ID");
            Check(!layout.Learn(1,Packet.Universal(0x7f10b0)),"No stealing during sequential learn");
            Check(!layout.Learn(5,Packet.Universal(0x402080)) && layout.Learn(5,Packet.Universal(0x7f2090)),"Ignore release");
            Check(layout.Learn(6,Packet.Universal(0x7f11b0)) && !layout.Learn(7,Packet.Universal(0x0001b0)),"Button CC edge");
            var bend=Packet.Universal(0x407fe7);
            Check(bend.Value==64 && bend.Input=="Pitch:8:0" && layout.Learn(2,bend) && !layout.Learn(7,bend),"Pitch by channel");
            p.At(0).Name="Channel";p.At(0).Target="focus";
            p.At(5).Target="mute:mic";
            layout.Move(0,7);
            Check(p.Match("CC:1:16")==7 && p.At(7).Target=="focus" && !p.Dial(4),"Moving keeps input and action");
            layout.Remove(0);Check(p.Match("CC:1:16")==6,"Remove shifts routing");
            var clone=layout.Copy();clone.Items[0].Map.Input="CC:1:16";RejectLayout(clone,"Duplicate import");
            clone=layout.Copy();clone.Items[0].Map.Input="CC:17:1";RejectLayout(clone,"Invalid channel");
            clone=layout.Copy();clone.Items[0].Map.Target="sys:desktop";RejectLayout(clone,"No actions on faders");
            clone=layout.Copy();clone.Items[0].Kind="Other";RejectLayout(clone,"Invalid kind");
            clone=layout.Copy();clone.Columns=0;RejectLayout(clone,"No empty rows");
            var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
            try {
                p.Save(path);var loaded=Profile.Load(path);
                Check(loaded.Custom && loaded.CurrentPort=="Other MIDI" && loaded.Match("CC:1:16")==6 && loaded.At(6).Name=="Channel","Layout round trip");
                loaded.Layout.Enabled=false;
                Check(loaded.Match("CC:11:1")==0 && loaded.Port=="Original" && loaded.Bindings.Count()==66,"Mini intact");
                loaded.Layout.Enabled=true;Check(loaded.Match("CC:1:16")==6,"Back to custom layout");
            } finally {File.Delete(path);}
            var big=ControlLayout.Create(42,39,48);
            for(int i=0;i<big.Items.Count;i++) {
                big.Items[i].NewRow=i%11==0;
                Check(big.Learn(i,Packet.Universal(0x7f00b0+(i%128)*256+i/128)),"Large learn "+i);
            }
            big.Validate();
            Check(big.Match("CC:2:0")==128,"Multiple channels above slot 66");
            foreach(int columns in new[]{1,3,8}) {
                big.Columns=columns;view=new LayoutGrid(big);
                for(int i=0;i<view.Cells.Length;i++) {
                    var r=view.Cells[i];int page=view.PageOf(i);
                    Check(r.Width>=126 && r.Height>=61 && r.Right<=1124 && r.Bottom<=582 &&
                        view.Hit(page,new Point(r.Left+r.Width/2,r.Top+r.Height/2))==i,"Grid bounds "+i);
                    if(i>0 && big.Items[i].NewRow)Check(view.PageOf(i-1)!=page || view.Cells[i-1].Bottom<=r.Top,"Row break");
                }
            }
        }

        static void LayoutDesktop(Desk d) {
            var original=d.profile;bool monitor=d.monitor;
            var testPath=Profile.PathName;
            try {
                var p=d.profile=Profile.Factory(false);p.Version=2;
                p.Layout=ControlLayout.Create(5,0,3);p.Layout.Port=d.midi.Port;
                d.LoadSurface();d.SetMonitor(true);
                using(d.layoutEditor=new LayoutWindow(d)) {
                    var w=d.layoutEditor;
                    w.Opacity=0;w.StartPosition=FormStartPosition.Manual;w.Location=new Point(-16000,-16000);w.Show();
                    w.Controls.OfType<Button>().Single(b=>b.Text=="MIDI Learn").PerformClick();
                    for(int i=0;i<5;i++){d.Receive(0x2101b0+i*256);d.Receive(0x3101b0+i*256);}
                    for(int i=0;i<3;i++){d.Receive(0x7f2090+i*256);d.Receive(0x002080+i*256);}
                    Check(w.Controls.OfType<Label>().Any(l=>l.Text.StartsWith("Tutti i controlli")),"Sequential learn with repeated CC");
                    Check(p.Layout.Items.All(c=>c.Map.Input=="") && d.flash<0,"Uncommitted edits stay passive");
                    w.Controls.OfType<Button>().Single(b=>b.Text=="Salva e prova").PerformClick();
                    Check(w.DialogResult==DialogResult.OK && Profile.Load(testPath).Match("Note:1:34")==7,"Designer saves learned addresses");
                    w.Close();
                }
                d.layoutEditor=null;
                using(var edit=new Editor(p,4,d.audio,d.midi)) {
                    edit.Opacity=0;edit.StartPosition=FormStartPosition.Manual;edit.Location=new Point(-16000,-16000);edit.Show();
                    edit.Controls.OfType<TextBox>().Single(b=>b.MaxLength==18).Text="Sample";
                    edit.Controls.OfType<Button>().Single(b=>b.Text=="Salva").PerformClick();
                    Check(edit.DialogResult==DialogResult.OK && Profile.Load(testPath).At(4).Name=="Sample","Custom mapping round trip");
                    edit.Close();
                }
                using(var reload=new Desk(false)) {
                    Check(reload.profile.Custom && reload.grid.Cells.Length==8 && reload.profile.Match("Note:1:34")==7,"Restart custom profile");
                }
                for(int i=0;i<8;i++) {
                    int raw=i<5?0x4001b0+i*256:0x7f2090+(i-5)*256;
                    p.Layout.Learn(i,Packet.Universal(raw));d.Receive(raw);
                    Check(d.flash==i && (i>=5 || d.incoming[i]>.50f) && d.layer==0,"Monitor cell "+i);
                }
                var root=d.AccessibilityObject;
                Check(root.GetChildCount()==d.Order.Length,"Dynamic accessible item count");
                for(int i=0;i<d.Order.Length;i++) {
                    int id=d.Order[i];var r=d.ActualBounds(id);
                    Check(d.Hit(new PointF(r.Left+r.Width/2,r.Top+r.Height/2))==id && root.GetChild(i).Name!="","Custom hit "+id);
                }
                using(var bitmap=new Bitmap(W,H))
                using(var graphics=Graphics.FromImage(bitmap))d.OnPaint(new PaintEventArgs(graphics,new Rectangle(0,0,W,H)));
                p.Layout=ControlLayout.Create(80,0,1);p.Layout.Port=d.midi.Port;
                p.Layout.Learn(79,Packet.Universal(0x7f10b0));p.Layout.Learn(80,Packet.Universal(0x7f2090));
                d.LoadSurface();d.Receive(0x7f10b0);
                Check(d.incoming[79]==1 && d.flash==79 && d.page==0,"Hidden routing beyond 66 without paging UI");
                d.ShowPage(d.grid.Pages-1);
                Check(d.Order.Contains(280) && !d.Order.Contains(200),"Visible page only");
                using(var e=new Editor(p,80,d.audio,d.midi))
                    Check(e.Text.Contains("Tasto 1"),"Large button editor");
                using(var e=new Editor(p,79,d.audio,d.midi))
                    Check(e.Text.Contains("80"),"Large fader editor");
                d.SetMonitor(false);
                d.Receive(0x7f2090);d.Receive(0x7f2090);
                Check(d.pressed.Count==1 && d.flash==80,"Button debounce");
                d.Receive(0x002080);Check(d.pressed.Count==0,"Note off");
            } finally {
                File.Delete(testPath);File.Delete(testPath+".bak");
                d.layoutEditor=null;d.profile=original;d.monitor=monitor;d.LoadSurface();
            }
        }
    }
}
