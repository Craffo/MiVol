using System;
using System.Linq;

namespace MiVol {
    internal static class ContributionTests {
        internal static void Run() {
            int checks=0;
            Action<bool,string> check=delegate(bool ok,string label) {
                if(!ok)throw new InvalidOperationException("Contribution: "+label);
                checks++;
            };
            var d=ControlLayout.Create(5,0,3,5);
            d.DisplayName="Private hardware";d.Port="Private port";
            for(int i=0;i<8;i++) {
                var b=d.Items[i].Map;
                b.Input=i<5?"CC:1:"+(i+1):"Note:1:"+(i+31);
                b.Target=i<5?"app:private":"key:Ctrl+S";
                b.Name="Private label";b.Ring=12;b.Lamp=4;
            }
            d.Validate();
            var form=new Contribution { Model="Controller DIY 5+3",Mode="CC 1–5 · Notes 36–38",Layout=d,
                Windows="11",Outcome=2,Suggestion=4,Note="Fader 1 OK, button 2 press only.",
                Credit="Tester123",Source=1,Evidence=1,Observed=2 };
            var feedback=form.Build();
            check(feedback.Ready && feedback.Json=="" && feedback.Text.Contains("Solo alcuni"),"valid feedback");
            check(!feedback.Text.Contains("Tester123") && !feedback.Text.Contains("CC:1:1") && !feedback.Text.Contains("2/8"),"feedback excludes layout fields");
            check(feedback.Url.EndsWith("title=%5BStudio%2004%5D%20Feedback") && !feedback.Text.Contains("Beta 6"),"preview version");
            form.Outcome=4;form.Note="Setup\n```\r\n@all";form.Mode="";form.English=true;
            var blocked=form.Build();
            check(blocked.Ready && blocked.Text.Contains("Blocked at") && !blocked.Text.Contains("F2"),"blocked before testing");
            check(!blocked.Text.Contains("@all") && !blocked.Text.Contains("```") && blocked.Url==feedback.Url,"single span, fixed URL");
            form.Outcome=0;check(!form.Build().Ready,"missing outcome");
            form.Outcome=1;form.Suggestion=-1;check(!form.Build().Ready,"bad suggestion");
            form.Suggestion=1;form.Windows="";check(!form.Build().Ready,"missing Windows");
            form.Windows="Windows 10";form.Note="    ";check(!form.Build().Ready,"missing note");
            form.Note=new string('x',2001);check(!form.Build().Ready,"long note");
            form.Note="Test";form.Model="";check(!form.Build().Ready,"missing model");

            form.Share=true;form.Model="Controller DIY 5+3";form.Windows="NeverShareWindows";form.Note="Fader 1 and button 2";
            check(!form.Build().Ready,"missing mode");form.Mode="MIDI";
            var before=form.Build();
            check(!before.Ready && before.Json.Length>0,"local export independent of consent");
            form.Consent=true;
            var share=form.Build();
            check(share.Ready && share.Linked==8 && share.Total==8 && !share.Free && !share.TooLong,"5+3 proposal");
            check(share.Text.Contains("signals received from 2/8 controls") && share.Text.Contains("8/8 mapped controls"),"observed separate from mapped");
            form.Observed=0;check(form.Build().Text.Contains("signals received from 0/8"),"observed zero");
            form.Observed=9;check(!form.Build().Text.Contains("signals received"),"out-of-range observation");
            form.Observed=-1;check(!form.Build().Text.Contains("signals received"),"no observations available");
            check(share.Url.EndsWith("template=controller.md") && share.Text.Contains("```json\r\n"+share.Json+"```"),"exact public JSON");
            check(share.Text.Contains("Tester123") && !share.Json.Contains("Tester123") && !share.Text.Contains("NeverShareWindows"),"opt-in credit only in text");
            foreach(var secret in new[]{"Private","app:","key:","Lamp","Ring","Target","DisplayName"})
                check(share.Text.IndexOf(secret,StringComparison.OrdinalIgnoreCase)<0,"private field "+secret);
            var parsed=ControllerTemplate.Parse(share.Json);
            check(parsed.Layout.Items.Count==8 && parsed.Ports.Length==0 && parsed.Layout.Items[5].Map.Input=="Note:1:36","round trip");
            check(d.Items[0].Map.Target=="app:private" && d.Port=="Private port" && d.Items[5].Map.Lamp==4,"original retained");
            form.Credit="name@example.org";check(!form.Build().Ready && !form.Build().Text.Contains("example.org"),"private nickname");
            form.Credit="";form.Evidence=3;
            var simulated=form.Build();
            check(!simulated.Text.Contains("Tester123") && simulated.Text.Contains("Simulation only") && simulated.Json==share.Json,"independent evidence");
            form.Evidence=0;check(!form.Build().Ready,"missing test type");
            form.Evidence=4;form.Source=5;check(!form.Build().Ready,"bad source");
            form.Source=3;
            foreach(var alias in new[]{"USB MIDI 01","MIDIIN2","2 - MIDI Device","USB-MIDI","C:\\Users\\p","john@example.org","name\r\nabc","XY","1234","https://example.org","A\u202EB"}) {
                form.Alias=alias;
                var rejected=form.Build();
                check(!rejected.Ready && rejected.Json=="","invalid alias "+alias);
            }
            foreach(var alias in new[]{"MIDIIN2 (LPMiniMK3 MIDI)","nanoKONTROL2 1 SLIDER/KNOB","APC mini mk2 MIDI 1"}) {
                form.Alias=alias;
                var r=form.Build();
                check(r.Ready && ControllerTemplate.Parse(r.Json).Ports.Single()==alias,"explicit alias");
            }
            form.Alias="";
            d.Items[0].Map.Input="";
            check(form.Build().Linked==7 && !form.Build().Json.Contains("CC:1:1\""),"remapped draft");
            d.Items[0].Map.Input=d.Items[1].Map.Input;
            check(!form.Build().Ready && form.Build().Json=="","no stale JSON after duplicate mapping");
            d.Items[0].Map.Input="CC:1:11";d.Items[0].Map.Step=5;
            check(ControllerTemplate.Parse(form.Build().Json).Layout.Items[0].Map.Step==5,"updated response");
            check(StudioGrid.Arrange(d,0),"free fixture");
            var free=form.Build();
            check(free.Free && free.Ready && free.Text.Contains("Incompatible with Beta 6") && free.Json.Contains("MiVol.Controller/2"),"v2 warning");
            check(ControllerTemplate.Parse(free.Json).Layout.Items[7].Y==d.Items[7].Y,"free layout positions");
            form.Layout=d.Copy();StudioGrid.Rows(form.Layout);form.RowsForBeta=true;
            var legacy=form.Build();
            var restored=ControllerTemplate.Parse(legacy.Json).Layout;
            check(legacy.Ready && !legacy.Free && legacy.Json.Contains("MiVol.Controller/1") &&
                legacy.Text.Contains("free positions omitted") && !legacy.Json.Contains("\"X\""),"legacy copy marked");
            check(restored.Items.Select(x=>x.Map.Input).SequenceEqual(d.Items.Select(x=>x.Map.Input)) &&
                restored.Items.Select(x=>x.Map.Step).SequenceEqual(d.Items.Select(x=>x.Map.Step)),"row routing and response preserved");
            form.Layout=d;form.RowsForBeta=false;
            check(form.Build().Json==free.Json,"return to original free layout");
            foreach(var bad in new[]{"{\"Name\":\"backup\",\"Layout\":{}}",free.Json.Replace("\"Kind\":","\"Target\":\"app:private\",\"Kind\":")}) {
                bool refused=false;
                try {ControllerTemplate.Parse(bad);}catch(System.IO.InvalidDataException){refused=true;}
                check(refused,"personal fields rejected on file import");
            }
            form.Layout=null;check(!form.Build().Ready,"missing layout");
            form.Layout=ControlLayout.Create(0,0,1);check(!form.Build().Ready,"unmapped layout");
            form.Layout=ControlLayout.Create(0,0,512);
            for(int i=0;i<512;i++)form.Layout.Items[i].Map.Input="Note:"+(i/128+1)+":"+(i%128);
            var many=form.Build();
            check(many.Ready && many.TooLong && many.Linked==512 && many.Url.EndsWith("/profiles/README.md"),"large file route");
            check(!many.Text.Contains("```json") && many.Text.Contains("pull request") &&
                ControllerTemplate.Parse(many.Json).Layout.Items.Count==512,"large file remains exportable");
            form.Layout.Add("Button");check(!form.Build().Ready,"too many controls");
            Console.WriteLine("OK - "+checks+" contribution checks");
        }
    }
}
