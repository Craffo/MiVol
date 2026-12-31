using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace MiVol {
    internal static class StudioGridTests {
        static void Check(bool success,string detail) {
            if(!success)throw new InvalidOperationException("StudioGrid: "+detail);
        }
        static void Reject(Action operation,string detail) {
            try {operation();}catch(InvalidDataException) {return;}
            throw new InvalidOperationException("StudioGrid accepted "+detail);
        }
        static void VerifyCells(ControlLayout layout) {
            layout.Validate();
            var grid=new LayoutGrid(layout);
            Check(grid.Pages==1 && grid.Starts[1]==layout.Items.Count,"one page");
            for(int i=0;i<grid.Cells.Length;i++) {
                var r=grid.Cells[i];
                Check(r.Left>=32 && r.Top>=154 && r.Right<=1124 && r.Bottom<=582,"surface bounds");
                Check(grid.Hit(0,new Point(r.Left+r.Width/2,r.Top+r.Height/2))==i,"hit matches routing");
                for(int j=0;j<i;j++)Check(!grid.Cells[j].IntersectsWith(r),"overlap");
            }
        }
        internal static void Run() {
            var json=new JavaScriptSerializer();
            var old=json.Deserialize<ControlLayout>("{\"Columns\":4,\"Items\":[{\"Kind\":\"Fader\"},{\"Kind\":\"Button\"}]}");
            old.Validate();
            Check(!StudioGrid.IsFree(old) && old.Items.All(c=>c.X==-1 && c.Y==-1),"unmodified row layout");
            var layout=ControlLayout.Create(5,0,3);
            Check(StudioGrid.Arrange(layout,1) && layout.Columns==5,"spaced preset");
            Check(layout.Items.Skip(5).Select(c=>c.X).SequenceEqual(new[]{0,2,4}),"spaced buttons");
            Check(layout.Items[5].Y==8 && new LayoutGrid(layout).Hit(0,new Point(350,550))==-1,"unoccupied slot");
            VerifyCells(layout);
            Check(StudioGrid.Arrange(layout,0) && layout.Items.Skip(5).Select(c=>c.X).SequenceEqual(new[]{1,2,3}),"center buttons");
            Check(StudioGrid.Arrange(layout,2) && layout.Columns==6 && layout.Items.Skip(5).All(c=>c.X==5) &&
                layout.Items.Skip(5).Select(c=>c.Y).SequenceEqual(new[]{0,4,8}),"right buttons");
            VerifyCells(layout);
            var cell=layout.Items[1];
            cell.Map.Target="app:private";
            Check(layout.Learn(1,new Packet{Input="CC:1:21",Press=true}),"learn input");
            Check(StudioGrid.Move(layout,1,2,0) && layout.Items[2].X==1 && cell.X==2 &&
                layout.Match("CC:1:21")==1 && layout.Items[1]==cell && cell.Map.Target=="app:private","swap retains mapping");
            Check(StudioGrid.Move(layout,6,5,3),"offset by half a button");
            var before=layout.Copy();
            Check(!StudioGrid.Move(layout,6,1,0),"move into fader");
            Check(!StudioGrid.Move(layout,6,-1,3),"negative x");
            Check(!StudioGrid.Move(layout,6,5,9),"oversized y");
            Check(!StudioGrid.Resize(layout,4),"narrow resize");
            Check(!StudioGrid.AddAt(layout,"Button",5,2),"overlap add");
            Check(layout.Columns==before.Columns && layout.Items.Count==before.Items.Count &&
                layout.Items.Select((c,i)=>c.X==before.Items[i].X && c.Y==before.Items[i].Y && c.Map.Input==before.Items[i].Map.Input &&
                    c.Kind==before.Items[i].Kind && c.Map.Target==before.Items[i].Map.Target).All(ok=>ok),"reject without mutation");
            Check(StudioGrid.Resize(layout,5) && layout.Items.Take(5).All(c=>c.Y==0),"fit controls from removed column");
            Check(StudioGrid.Add(layout,"Button") && StudioGrid.AddAt(layout,"Button",4,8) &&
                !StudioGrid.Add(layout,"Button"),"fill final two slots");
            VerifyCells(layout);

            layout.DisplayName="private studio";
            var profile=Profile.Factory(false);profile.Layout=layout;profile.Version=profile.Schema;
            var loaded=json.Deserialize<Profile>(json.Serialize(profile));
            loaded.Validate();
            Check(loaded.Layout.DisplayName=="private studio" && loaded.Layout.Items[1].X==2 && loaded.At(1).Target=="app:private" &&
                loaded.Match("CC:1:21")==1,"local profile round trip");
            var clone=layout.Copy();
            StudioGrid.Rows(clone);
            Check(!StudioGrid.IsFree(clone) && StudioGrid.IsFree(layout) && clone.Match("CC:1:21")==1,"rows and clone isolation");
            clone.Items[0].Y=0;
            Reject(clone.Validate,"missing X");
            clone=layout.Copy();clone.Items[0].X=clone.Items[1].X;
            Reject(clone.Validate,"duplicate coordinates");
            clone=layout.Copy();clone.Items[1].Y=Int32.MaxValue;
            Reject(clone.Validate,"oversized Y");
            const string model="Studio";
            var template=ControllerTemplate.Export(layout,model,"Grid",new string[0]);
            Check(template.Contains("MiVol.Controller/2") && !template.Contains("private"),"export geometry only");
            var shared=ControllerTemplate.Parse(template).ApplyTo("Example");
            Check(shared.Items[1].X==2 && shared.Items[1].Map.Target=="" && shared.Match("CC:1:21")==1,"grid template");
            VerifyCells(shared);
            Reject(delegate {ControllerTemplate.Parse(template.Replace("Controller/2","Controller/1"));},"coordinates on row format");
            Reject(delegate {ControllerTemplate.Parse(template.Replace("\"Y\":0,",""));},"missing Y in grid template");
            Reject(delegate {ControllerTemplate.Parse(template.Replace("\"Y\":0","\"Y\":\"0\""));},"coordinate coercion");
            Reject(delegate {ControllerTemplate.Parse(template.Replace("\"Y\":0","\"Target\":\"sys:desktop\",\"Y\":0"));},"actions in grid template");
            var blank=ControlLayout.Create(0,0,0,3);
            Check(StudioGrid.AddAt(blank,"Knob",1,2) && StudioGrid.Add(blank,"Fader") && StudioGrid.Add(blank,"Button"),"build from scratch");
            VerifyCells(blank);
            var large=ControlLayout.Create(9,8,8);
            Check(!StudioGrid.Arrange(large,1) && !StudioGrid.IsFree(large) && new LayoutGrid(large).Pages>1,"preserve large paged layouts");
            for(int i=0;i<3;i++) {
                var other=ControlLayout.Create(2,5,7);
                Check(StudioGrid.Arrange(other,i),"mixed controller");
                VerifyCells(other);
            }
        }
    }
}
