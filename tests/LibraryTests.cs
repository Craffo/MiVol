using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        static void RejectController(string json,string reason) {
            try {ControllerTemplate.Parse(json);}
            catch(InvalidDataException) {Check(true,reason);return;}
            Check(false,reason);
        }
        static void LibraryLogic() {
            Check(AppDomain.CurrentDomain.SetupInformation.TargetFrameworkName==".NETFramework,Version=v4.8","Use .NET 4.8 network defaults for GitHub");
            var lib=new ControllerLibrary();
            var k=lib.Matches("2- nanoKONTROL2").Single();
            var a=lib.Matches("APC MINI MK2").Single();
            var n=lib.Matches("Launchpad Mini [MK3] MIDI").Single();
            Check(k.Layout.Items.Count==40 && k.Layout.Match("CC:1:0")==8 && k.Layout.Match("CC:1:71")==39,"Korg CC strips");
            Check(a.Layout.Items.Count==90 && a.Layout.Match("CC:1:56")==8 && a.Layout.Match("Note:1:56")==26 &&
                a.Layout.Match("Note:1:0")==82,"APC faders, switches and orientation");
            Check(n.Layout.Items.Count==80 && n.Layout.Match("Note:1:81")==0 && n.Layout.Match("Note:1:18")==63 &&
                n.Layout.Match("CC:1:91")==64,"Novation Programmer layout");
            Check(lib.Matches("APC mini").Count==0 && lib.Matches("LPMiniMK3 DAW").Count==0 &&
                lib.Matches("nanoKONTROL2 emulator").Count==0,"No partial model matches");
            Check(lib.Detect(new[]{"X-TOUCH MINI","nanoKONTROL2"})=="" && lib.Detect(new[]{"Unknown","APC mini mk2"})=="APC mini mk2","Choose unique match only");
            Check(lib.Detect(new[]{"APC mini mk2","APC mini mk2"})=="" && lib.Detect(new string[0])=="","Avoid duplicate input names");
            var user=ControlLayout.Create(1,1,1,4);
            user.Port="Personal Port";user.Items[1].NewRow=true;
            user.Items[0].Map=new Binding{Input="CC:3:7",Target="app:private",Name="Private Label",Step=3,Reverse=true};
            user.Items[1].Map=new Binding{Input="Pitch:8:0",Mode="Relative"};
            user.Items[2].Map=new Binding{Input="Note:2:5",Target="key:Ctrl+Q",VirtualKeys=true};
            string json=ControllerTemplate.Export(user,"My console","Custom",new[]{"MIDIBOX"});
            Check(!json.Contains("Personal") && !json.Contains("Target") && !json.Contains("Private") &&
                !json.Contains("app:") && !json.Contains("Ctrl") && !json.Contains("VirtualKeys"),"Export privacy");
            var template=ControllerTemplate.Parse(json);
            var cloned=template.ApplyTo("Local input");
            Check(cloned.Port=="Local input" && cloned.Columns==4 && cloned.Items[1].NewRow &&
                cloned.Items[0].Map.Reverse && cloned.Items[0].Map.Step==3 && cloned.Items[1].Map.Mode=="Relative" &&
                cloned.Items.All(c=>c.Map.Target=="" && c.Map.Name==""),"Surface-only round trip");
            cloned.Remove(0);Check(template.Layout.Items.Count==3,"Template isolation");
            RejectController(json.Replace("Controller/1","Controller/2"),"Unknown schema");
            RejectController(json.Replace("Pitch:8:0","CC:3:7"),"Duplicate address");
            RejectController(json.Replace("Pitch:8:0","CC:0:7"),"Bad channel");
            RejectController(json.Replace("\"Kind\":","\"Target\":\"sys:desktop\",\"Kind\":"),"No actions accepted");
            RejectController(json.Replace("\"Format\":","\"Path\":\"x\",\"Format\":"),"Reject local profile fields");
            RejectController(json.Replace("\"Columns\": 4","\"Columns\": \"4\""),"No type coercion");
            RejectController(new string(' ',ControllerTemplate.Limit+1),"Bounded input");
            bool invalid=false;
            try {CommunityCatalog.Names("[\"../example\"]");}catch(InvalidDataException){invalid=true;}
            Check(invalid,"Community IDs must be slugs");
            var directory=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","profiles","community");
            var ids=CommunityCatalog.Names(File.ReadAllText(Path.Combine(directory,"index.json")));
            Check(ids.Length==Directory.GetFiles(directory,"*.mivol.json").Length,"Community index covers every profile");
            foreach(string id in ids) {
                var item=ControllerTemplate.Load(Path.Combine(directory,id+".mivol.json"));
                Check(ControllerTemplate.Parse(item.Serialize()).Layout.Items.Count==item.Layout.Items.Count,"Community read "+id);
            }
            int initial=lib.All.Count;
            var saved=lib.Install(template);
            string broken=Path.Combine(ControllerLibrary.Folder,"broken.mivol.json");
            try {
                Check(lib.Install(ControllerTemplate.Parse(json))==saved && lib.All.Count==initial+1,"Deduplicate imports");
                File.WriteAllText(broken,"{}");
                var reload=new ControllerLibrary();
                Check(reload.Skipped==1 && reload.Matches("Midi Box").Single().Title==saved.Title,"Ignore broken files and retain aliases");
                var second=lib.Install(ControllerTemplate.Parse(json.Replace("Custom","Alternative")));
                Check(lib.Matches("MIDIBOX").Count==2,"Offer both variants");
                lib.Remove(second);lib.Remove(k);
                Check(lib.All.Contains(k),"Built-ins cannot be deleted");
            } finally {File.Delete(broken);lib.Remove(saved);}
            Check(!File.Exists(saved.LocalFile),"Local removal");
        }
        static void LibraryDesktop(Desk d) {
            var previous=d.profile;var ports=d.midi.Ports;
            try {
                d.profile=Profile.Factory(false);d.midi.Ports=new string[0];
                using(var window=new LayoutWindow(d)) {
                    Check(window.Draft.Items.Count==8 && window.Draft.Port=="","Layout works offline");
                    d.midi.Ports=new[]{"nanoKONTROL2"};window.RefreshPorts();
                    Check(window.Draft.Port=="nanoKONTROL2" && window.Draft.Items.Count==40,"Hotplug proposes exact template");
                    window.Draft.Items[0].Map.Name="Keep";
                    d.midi.Ports=new[]{"APC mini mk2"};window.RefreshPorts();
                    Check(window.Draft.Items[0].Map.Name=="Keep","Hotplug preserves draft");
                }
                d.midi.Ports=new[]{"APC mini mk2","LPMiniMK3 MIDI"};
                using(var window=new LayoutWindow(d)) {
                    Check(window.Draft.Port=="" && window.Draft.Items.Count==8,"Multiple controller selection");
                    window.Controls.OfType<ComboBox>().Single().SelectedIndex=2;
                    Check(window.Draft.Items.Count==80 && window.Draft.Port=="LPMiniMK3 MIDI","Explicit port recognition");
                }
                d.midi.Ports=new[]{"nanoKONTROL2"};
                d.profile.Layout=ControlLayout.Create(2,0,1);d.profile.Layout.Port="nanoKONTROL2";
                using(var window=new LayoutWindow(d))
                    Check(window.Draft.Items.Count==3,"Do not override saved layout");
                using(var w=new LibraryWindow(d,new ControllerLibrary(),d.profile.Layout)) {
                    w.Opacity=0;w.StartPosition=FormStartPosition.Manual;w.Location=new System.Drawing.Point(-16000,-16000);w.Show();
                    var list=w.Controls.OfType<ListBox>().Single();
                    Check(((ControllerTemplate)list.SelectedItem).Model=="Korg nanoKONTROL2","Detected profile first");
                    w.Controls.OfType<TextBox>().Single().Text="akai";
                    Check(list.Items.Count==1,"Library search");
                    w.Controls.OfType<Button>().Single(b=>b.Text=="Usa nel layout").PerformClick();
                    Check(w.Chosen.Model=="Akai APC mini mk2" && d.profile.Layout.Items.Count==3,"Selection does not replace active profile");
                    w.Close();
                }
            } finally {
                d.midi.Ports=ports;d.profile=previous;
                if(d.midi.Port!=d.ActivePort)d.Reconnect(d.ActivePort);
            }
        }
    }
}
