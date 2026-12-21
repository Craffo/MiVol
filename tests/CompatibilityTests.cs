using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace MiVol {
    // Compile this file with the shipping src/*.cs only to replay the same
    // fixtures against a previous checkout. No form, port or audio device opens.
    internal static class ReplayV1 {
        public static int Main(string[] args) {
            if(args.Length!=1) { Console.Error.WriteLine("Usage: ReplayV1 <fixture directory>");return 2; }
            try { Desk.Compatibility(args[0]);return 0; }
            catch(Exception e) { Console.Error.WriteLine(e.Message);return 1; }
        }
    }

    partial class Desk {
        static void ExpectV1(bool condition,string context) {
            if(!condition)throw new InvalidDataException("Profile v1: "+context);
        }
        // Reflection order may change in .NET Framework after fields have been
        // accessed. JSON object order is immaterial, but slot and step order is not.
        static bool Equivalent(object before,object after) {
            var left=before as Dictionary<string,object>;
            var right=after as Dictionary<string,object>;
            if(left!=null)return right!=null && left.Count==right.Count &&
                left.All(item=>right.ContainsKey(item.Key) && Equivalent(item.Value,right[item.Key]));
            var a=before as object[];
            var b=after as object[];
            if(a!=null)return b!=null && a.Length==b.Length && a.Zip(b,Equivalent).All(ok=>ok);
            return Equals(before,after);
        }
        static string[][] Cases(string folder,string name) {
            return File.ReadAllLines(Path.Combine(folder,name+".tsv")).Skip(1)
                .Select(line=>line.Split('\t')).ToArray();
        }
        static void EventCases(Profile profile,string[][] rows) {
            var slots=new HashSet<string>();
            foreach(var r in rows) {
                var bytes=r[2].Split(' ').Select(x=>Convert.ToInt32(x,16)).ToArray();
                var packet=Packet.Decode(bytes[0] | bytes[1]<<8 | bytes[2]<<16,r[0]=="MC",int.Parse(r[1]));
                string context=r[0]+" "+r[1]+" "+r[2];
                ExpectV1(packet!=null && packet.Input==r[3],context+" address");
                int slot=profile.Match(packet.Input);
                ExpectV1(slot==int.Parse(r[4]) && profile.Slots[slot].Target==r[5],context+" destination");
                ExpectV1(packet.Value==int.Parse(r[6]) && packet.Press==(r[7]=="1"),context+" gesture");
                int? step=r[8]=="-"?(int?)null:int.Parse(r[8],CultureInfo.InvariantCulture);
                ExpectV1(packet.Step==step,context+" delta");
                if(packet.Press) {
                    int quick=QuickSlot(profile,slot,packet);
                    ExpectV1(quick==(r[9]=="-"?-1:int.Parse(r[9])),context+" hold");
                    slots.Add(r[0]+":"+slot);
                }
            }
            ExpectV1(rows.Length==360 && slots.Count==132,"missing input cases");
        }
        static void Frames(Profile profile,string[][] rows) {
            float[] values={1,.5f,0,.25f,.75f,1,1,.5f,1};
            var levels=values.Select(v=>new Level{Value=v}).ToArray();
            Func<string,Level> read=id=>new Level{Value=1,Muted=id=="mic"};
            foreach(var r in rows) {
                var frame=LedFrame.Build(profile,int.Parse(r[0]),levels,read,profile.Lights,int.Parse(r[1]));
                int[] output=new int[26];
                int delay=frame.Render(long.Parse(r[2]),output);
                var wire=r[4].Split(' ');
                string context="LED bank="+r[0]+" effect="+r[1]+" t="+r[2];
                ExpectV1(delay==int.Parse(r[3]) && wire.Length==26,context+" timing");
                for(int i=0;i<26;i++) {
                    int msg=LedFrame.Message(i,output[i]);
                    string bytes=String.Format(CultureInfo.InvariantCulture,"{0:X2}{1:X2}{2:X2}",msg&255,(msg>>8)&255,msg>>16);
                    ExpectV1(bytes==wire[i],context+" #"+i+" got "+bytes+" expected "+wire[i]);
                }
            }
            ExpectV1(rows.Length==16,"missing output cases");
        }
        static void RulesAndGestures(Profile p) {
            var lights=p.Lights;
            var triggers=new Triggers();
            var sessions=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            ExpectV1(triggers.Select(lights,"",sessions,0)==-1,"no rule");
            sessions.Add("FixtureStudio",3);
            ExpectV1(triggers.Select(lights,"",sessions,100)==2,"running");
            sessions.Add("FixtureGame",17);
            ExpectV1(triggers.Select(lights,"",sessions,120)==4,"launch priority");
            ExpectV1(triggers.Select(lights,"fixtureplayer",sessions,140)==7,"foreground priority");
            ExpectV1(triggers.Select(lights,"",sessions,8119)==4 && triggers.Select(lights,"",sessions,8120)==2,"launch expiry");
            ExpectV1(lights.IdleEffect(4999,4)==0 && lights.IdleEffect(5000,4)==4 &&
                lights.IdleEffect(9999,-1)==0 && lights.IdleEffect(10000,-1)==7 &&
                lights.IdleEffect(29999,-1)==7 && lights.IdleEffect(30000,-1)==6,"idle thresholds");
            ExpectV1(HoldMs==1000 && CancelMs==6000,"hold timers");
            var copy=AppBinding(p.Slots[0],"FixtureNew.Client.WinUI");
            ExpectV1(copy.Name=="FixtureNew" && copy.Target=="app:FixtureNew.Client.WinUI" &&
                copy.Step==3 && copy.Ring==2 && copy.Reverse && p.Slots[0].Target=="app:FixturePlayer","hold assignment");
            ExpectV1(Packet.Decode(0x7f5490,true,1).Bank==0 && Packet.Decode(0x7f5590,true,0).Bank==1,"bank switch");
            ExpectV1(Packet.Decode(0x4010b0,true,0)==null,"no phantom encoder move");
            var pickup=new Pickup();
            ExpectV1(!pickup.Move(10,.5f,"Pickup","fixture").HasValue &&
                pickup.Move(80,.5f,"Pickup","fixture")==80/127f,"pickup crossing");
        }
        static void OverlayCases() {
            var overlay=new OverlayOptions{Enabled=true};
            overlay.Validate();
            ExpectV1(overlay.Bounds(new Rectangle(0,0,1920,1040),1)==new Rectangle(1566,926,326,86),"primary 100%");
            ExpectV1(overlay.Bounds(new Rectangle(-1920,0,1920,1080),1.5f)==new Rectangle(-531,909,489,129),"left monitor 150%");
            overlay.X=overlay.Y=0;
            ExpectV1(overlay.Bounds(new Rectangle(0,0,2560,1440),2)==new Rectangle(56,56,652,172),"top left 200%");
        }
        internal static void Compatibility(string folder) {
            var p=Profile.Load(Path.Combine(folder,"studio.json"));
            var events=Cases(folder,"events");
            var frames=Cases(folder,"led");
            var serializer=new JavaScriptSerializer();
            string temp=Path.Combine(Path.GetTempPath(),"MiVol-v1-"+Guid.NewGuid().ToString("N")+".json");
            try {
                ExpectV1(p.Slots[0].Name=="Caffè 🎵" && p.Slots[28].VirtualKeys,"Unicode and keyboard mode");
                string original=serializer.Serialize(p);
                EventCases(p,events); Frames(p,frames); RulesAndGestures(p); OverlayCases();
                p.Save(temp);
                var reloaded=Profile.Load(temp);
                ExpectV1(Equivalent(serializer.DeserializeObject(original),
                    serializer.DeserializeObject(serializer.Serialize(reloaded))),"profile changed on round trip");
                EventCases(reloaded,events); Frames(reloaded,frames); RulesAndGestures(reloaded);
                var minimal=Profile.Load(Path.Combine(folder,"minimal.json"));
                ExpectV1(minimal.Slots.All(b=>b.Target=="" && b.Input=="") && minimal.Match("")==-1 &&
                    minimal.Lights.Sequences.Count==0 && minimal.Slots[65].Step==1,"empty legacy profile");
                minimal.Save(temp);
                ExpectV1(Profile.Load(temp).Slots.Length==66 && Profile.Load(temp+".bak").Lights.Sequences.Count==2,"backup");
            } finally {File.Delete(temp);File.Delete(temp+".bak");}
            Console.WriteLine("OK - v1: 2 profiles, 66 slots, 360 MIDI events, 16 LED frames, gestures, rules and overlay");
        }
    }
}
