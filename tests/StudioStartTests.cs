using System;
using System.Collections.Generic;
using System.Linq;

namespace MiVol {
    internal static class StudioStartTests {
        static void Check(bool success,string detail) {
            if(!success)throw new InvalidOperationException("StudioStart: "+detail);
        }

        static ControllerTemplate Model(string mode,string alias) {
            return new ControllerTemplate{Model="Studio Box",Mode=mode,Ports=new[]{alias},
                Layout=ControlLayout.Create(5,0,3,5)};
        }

        internal static void Run() {
            Check(!StudioStart.Guided(false,null) && !StudioStart.Guided(false,""),"first launch");
            Check(StudioStart.Guided(true,null) && StudioStart.Guided(true,"") &&
                StudioStart.Guided(true,"legacy"),"legacy profile retained");
            Check(StudioStart.Marker(false)=="pending" && StudioStart.Marker(true)=="done","preference tokens");
            foreach(bool exists in new[]{false,true}) {
                Check(!StudioStart.Guided(exists,StudioStart.Marker(false)),"deferred setup survives profile creation");
                Check(StudioStart.Guided(exists,StudioStart.Marker(true)),"explicit completion survives restart");
            }

            var profile=Profile.Factory(false);
            var none=StudioStart.Resolve(profile,null,null);
            Check(none.Kind==StudioStart.Route.None && none.Count==0 && none.Ports.Length==0 &&
                none.Port=="" && none.Template==null,"no controller");
            var invalid=new[]{null,"","   ","\0","USB\0MIDI"};
            Check(StudioStart.Resolve(profile,invalid,null).Kind==StudioStart.Route.None,"ignore invalid inputs");
            foreach(string item in invalid)
                Check(!StudioStart.CanUse(profile,invalid,item),"null, empty, whitespace or NUL cannot bind");
            var mini=StudioStart.Resolve(profile,new[]{"2- X-TOUCH MINI"},null);
            Check(mini.Kind==StudioStart.Route.Mini && mini.Port=="2- X-TOUCH MINI" && mini.MatchCount==0,
                "dedicated Mini surface");
            Check(!StudioStart.CanUse(profile,mini.Ports,"") && !StudioStart.CanUse(profile,mini.Ports,null) &&
                !StudioStart.CanUse(profile,null,mini.Port),"automatic or absent port is not a manual choice");
            var usb=new[]{"USB MIDI 01"};
            var generic=StudioStart.Resolve(profile,usb,null);
            Check(generic.Kind==StudioStart.Route.Generic && generic.Port==usb[0] &&
                generic.Ports.Length==1 && generic.Template==null,"unknown device offers a layout");
            Check(StudioStart.Resolve(profile,usb,null,"").Kind==StudioStart.Route.Choose,"clearing a selection persists");
            Check(StudioStart.Resolve(profile,usb,null,"USB MIDI 02").Kind==StudioStart.Route.Missing,
                "hotplug does not replace the selected device");
            Check(StudioStart.Resolve(profile,usb,null,"usb midi 01").Port==usb[0],"use the enumerated spelling");

            var both=new[]{"USB MIDI 01","X-TOUCH MINI"};
            var choices=StudioStart.Resolve(profile,both,null);
            Check(choices.Kind==StudioStart.Route.Choose && choices.Port=="" && choices.Ports.SequenceEqual(both),
                "unknown input next to Mini is a deliberate choice");
            Check(StudioStart.Resolve(profile,both,null,both[0]).Kind==StudioStart.Route.Generic &&
                StudioStart.Resolve(profile,both,null,both[1]).Kind==StudioStart.Route.Mini,"explicit model choice");
            var duplicates=new[]{"MIDI IN","midi in"};
            var conflict=StudioStart.Resolve(profile,duplicates,null);
            Check(conflict.Kind==StudioStart.Route.Ambiguous && conflict.Count==2 && conflict.DuplicateCount==2 &&
                conflict.Ports.Length==0 && conflict.Port=="","duplicate physical names");
            Check(!StudioStart.CanUse(profile,duplicates,"MIDI IN") &&
                StudioStart.Resolve(profile,duplicates,null,"MIDI IN").Kind==StudioStart.Route.Ambiguous,
                "explicit choice cannot disambiguate duplicate ports");
            var mixed=new[]{"MIDI IN","midi in","X-TOUCH MINI"};
            Check(StudioStart.Resolve(profile,mixed,null).Kind==StudioStart.Route.Choose &&
                StudioStart.CanUse(profile,mixed,"x-touch mini"),"do not guess on a mixed ambiguous scan");

            var first=Model("A","Studio Box");
            var catalog=new List<ControllerTemplate>{first};
            Func<string,List<ControllerTemplate>> lookup=name=>catalog.Where(item=>item.Matches(name)).ToList();
            var specific=new[]{"3- STUDIO_BOX"};
            var known=StudioStart.WithMatches(profile,specific,lookup);
            Check(known.Kind==StudioStart.Route.Library && known.MatchCount==1 &&
                known.Template==first && known.Port==specific[0],"exact model alias with port prefix");
            Check(StudioStart.WithMatches(profile,new[]{"Studio Box XL"},lookup).Kind==StudioStart.Route.Generic,
                "partial aliases never choose a model");
            var twins=new[]{"1- Studio Box","2- Studio Box"};
            Check(StudioStart.WithMatches(profile,twins,lookup).Kind==StudioStart.Route.Choose &&
                StudioStart.WithMatches(profile,twins,lookup,twins[1]).Port==twins[1],
                "numbered endpoints remain distinct");
            catalog.Add(Model("B","Studio-Box"));
            var ambiguous=StudioStart.WithMatches(profile,specific,lookup);
            Check(ambiguous.Kind==StudioStart.Route.Ambiguous && ambiguous.Port==specific[0] &&
                ambiguous.MatchCount==2 && ambiguous.Template==null,"one device needs a model choice");
            catalog.Add(Model("Unsafe override","X-TOUCH MINI"));
            Check(StudioStart.WithMatches(profile,mini.Ports,lookup).Kind==StudioStart.Route.Mini,
                "Mini has priority over model aliases");

            profile.Port="x-touch mini";
            var restored=StudioStart.Resolve(profile,both,null);
            Check(restored.Kind==StudioStart.Route.Mini && restored.SavedPort==profile.Port &&
                restored.Port==both[1],"recover the saved Mini by name");
            var saved=ControlLayout.Create(5,0,3,5);
            saved.Port="usb midi 01";
            saved.Items[0].Map.Target="app:example";
            profile.Layout=saved;
            var custom=StudioStart.Resolve(profile,both,null);
            Check(custom.Kind==StudioStart.Route.Generic && custom.Port==both[0] && custom.SavedPort==saved.Port,
                "the saved custom primary takes priority");
            var missing=StudioStart.Resolve(profile,new[]{both[1]},null);
            Check(missing.Kind==StudioStart.Route.Missing && missing.Port=="" && missing.SavedPort==saved.Port &&
                missing.Ports.SequenceEqual(new[]{both[1]}),"do not silently switch to a different device");
            Check(StudioStart.Resolve(profile,both,null,both[1]).Kind==StudioStart.Route.Mini &&
                StudioStart.Resolve(profile,both,null).Port==both[0],"preview does not change the stored primary");
            Check(!StudioStart.CanUse(profile,new string[0],saved.Port) && StudioStart.CanUse(profile,both,saved.Port),
                "recheck unplug and return before committing");
            Check(profile.Layout==saved && saved.Items[0].Map.Target=="app:example" && saved.Port=="usb midi 01" &&
                profile.Port=="x-touch mini" && first.Layout.Port=="","suggestions never change profiles or templates");

            var extra=ControlLayout.Create(0,0,1);
            extra.Port=both[1];
            profile.Additional[2]=extra;
            var reserved=StudioStart.Resolve(profile,both,null,"X-TOUCH MINI");
            Check(reserved.Kind==StudioStart.Route.Busy && reserved.Port=="" && reserved.BusyCount==1 &&
                reserved.Count==2 && reserved.Ports.SequenceEqual(usb) &&
                !StudioStart.CanUse(profile,both,"x-touch mini"),"reserved extra is not available for primary");
            saved.Port="";
            Check(StudioStart.Resolve(profile,new[]{both[1]},null).Kind==StudioStart.Route.Busy,
                "all connected inputs are already used");
            Check(StudioStart.Resolve(profile,both,null).Port==both[0],"only free input");
            saved.Port=both[1];
            Check(StudioStart.Resolve(profile,both,null).Kind==StudioStart.Route.Busy,
                "a conflicting saved port cannot displace another controller");
        }
    }
}
