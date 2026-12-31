using System;
using System.Drawing;
using System.Web.Script.Serialization;

namespace MiVol {
    partial class Desk {
        static void StudioIndicatorLogic(){
            var json=new JavaScriptSerializer();
            var legacy=json.Deserialize<OverlayOptions>("{\"Enabled\":true,\"X\":0,\"Margin\":13}");
            legacy.Validate();
            Check(PlusEventTests.Run()>640,"Individual and combined display filters");
            Check(PlusGamingTests.Run()>10,"Game name and exclusion rules");
            Check(legacy.ShowVolume && legacy.ShowMute && legacy.ShowLayer && legacy.ShowPickup &&
                legacy.ShowWarnings && legacy.ShowAssignments && !legacy.Gaming && legacy.Games.Length==0 &&
                legacy.Transparency==3 && legacy.Alpha==.97,"Legacy display keeps existing events and opacity");
            var free=new OverlayOptions{Reduced=true,Transparency=25,Gaming=true,ShowPickup=false,ShowLayer=false,
                Games=new[]{@"C:\Games\Orion.exe","ORION.exe",null,"game.zip"},X=73,Y=32};
            free.Validate();
            var round=json.Deserialize<OverlayOptions>(json.Serialize(free));
            Check(round.X==73 && round.Y==32 && round.Games.Length==1 && round.Games[0]=="Orion.exe" &&
                round.Gaming && !round.ShowLayer && !round.ShowPickup && round.Alpha==.75,"Local settings round trip");
            var draft=round.Copy();draft.Games[0]="Other.exe";
            Check(round.Games[0]=="Orion.exe","Game edits are transactional");
            Check(IndicatorTiming.LayerAlpha(1)==255 && IndicatorTiming.LayerAlpha(.75)==191 &&
                IndicatorTiming.LayerAlpha(.20)==51 && IndicatorTiming.LayerAlpha(0)==0,"Full layered opacity range");
            Check(IndicatorTiming.Opacity(0,true,.75)==.75 && IndicatorTiming.Opacity(80,true,.75)==.375 &&
                IndicatorTiming.Opacity(160,true,.75)==0,"Fade starts from chosen opacity");
            foreach(int transparency in new[]{-1,0,3,50,80,81}){
                draft.Transparency=transparency;draft.Validate();
                Check(draft.Transparency==Math.Min(80,Math.Max(0,transparency)),"Opacity range");
            }
            foreach(var work in new[]{new Rectangle(-1920,56,1920,1024),new Rectangle(500,-70,810,1440)}){
                var corner=round.Bounds(work,1.25f).Location;
                draft.Place(work,1.25f,corner);
                Check(draft.X==73 && draft.Y==32,"Preserve free position on a secondary display");
                draft.Place(work,1.25f,new Point(-6000,7000));
                Check(draft.X==0 && draft.Y==100,"Clamp drag past corner");
                draft.Place(new Rectangle(0,0,20,20),1,new Point(5,5));
                Check(draft.X==0,"No movement on a blocked axis");
            }
            Check(legacy.Enabled && legacy.Style=="Studio" && legacy.X==0 && legacy.Margin==13,
                "Pre-style indicator preferences are preserved");
            Check(!legacy.Reduced,"Existing indicator settings keep the original layout");
            Check(StudioIndicator.Measure("Studio",true)==new Size(212,50) &&
                StudioIndicator.Measure("Compact",true)==new Size(174,40) &&
                StudioIndicator.Measure("Minimal",true)==new Size(148,32),"Reduced dimensions");
            legacy.Style="Future";legacy.Validate();
            Check(legacy.Style=="Studio" && legacy.Enabled && legacy.X==0,"Unknown skin is local to the style field");
            var displays=new[]{new Rectangle(-1920,56,1920,1024),new Rectangle(0,-100,2300,1340),
                new Rectangle(1920,-450,1080,1872),new Rectangle(30,40,251,90)};
            foreach(bool reduced in new[]{false,true})
            foreach(string skin in new[]{"Studio","Compact","Minimal"}) {
                var p=new OverlayOptions{Style=skin,Reduced=reduced};
                Check(json.Deserialize<OverlayOptions>(json.Serialize(p)).Reduced==reduced,"Reduced setting roundtrip");
                var copy=p.Copy();
                copy.Style="Other";Check(p.Style==skin,"Selection changes only draft");
                Check(json.Deserialize<OverlayOptions>(json.Serialize(p)).Style==skin,"Overlay roundtrip");
                foreach(var display in displays) foreach(float dpi in new[]{.75f,1,1.25f,1.5f,2})
                    foreach(int scale in new[]{70,100,180})for(int point=0;point<9;point++){
                        p.Scale=scale;p.X=point%3*50;p.Y=point/3*50;p.Margin=point%2==0?120:0;
                        var r=p.Bounds(display,dpi);
                        Check(display.Contains(r) && r.Width>=1 && r.Height>=1,"Overlay remains in usable area");
                        if(p.X==50)Check(Math.Abs((r.Left-display.Left)-(display.Right-r.Right))<=1,"Centered overlay");
                    }
            }
            float target;
            Check(IndicatorValue.TryPickup("Pickup · 58%",out target)&&Math.Abs(target-.58f)<.001f,"Read pickup engine position");
            Check(IndicatorValue.TryPickup("Pickup · 100%",out target)&&target==1,"Maximum pickup");
            Check(IndicatorValue.TryPickup("Pickup · 0%",out target)&&target==0,"Minimum pickup");
            foreach(string bad in new[]{"Pickup · 110%","Pickup · -5%",null,"Offline","Pickup · ","72%"})
                Check(!IndicatorValue.TryPickup(bad,out target),"Ignore other results");
            Check(RoutineLevel("72%")&&RoutineLevel("Mute")&&!RoutineLevel("Offline")&&!RoutineLevel("Pickup · 72%"),"Status priorities");
            Check(IndicatorTiming.Duration(IndicatorKind.Hold,500)==2000 &&
                IndicatorTiming.Duration(IndicatorKind.Warning,6000)==6000,"Readable confirmations");
            Check(IndicatorTiming.Duration(IndicatorKind.Volume,500)==500 &&
                IndicatorTiming.Duration(IndicatorKind.Layer,1600)==1600,"Volume follows duration");
            Check(IndicatorTiming.Opacity(-1,false)==.97 && IndicatorTiming.Opacity(0,false)==0,"Reduced motion");
            Check(IndicatorTiming.Opacity(0,true)==.97 && IndicatorTiming.Opacity(160,true)==0,"Full first frame and silent timer end");
            double fade=1;
            for(int t=0;t<=IndicatorTiming.FadeMs;t++){
                double current=IndicatorTiming.Opacity(t,true);
                Check(current<fade && current>=0,"No rebound during fade");
                fade=current;
            }
            var feedback=new IndicatorBuffer();
            Check(!feedback.Take().HasValue,"No stale frame");
            feedback.Offer(IndicatorValue.Message("","Layer A","",IndicatorKind.Layer));
            feedback.Offer(IndicatorValue.Sample());
            Check(feedback.Take().Value.Kind==IndicatorKind.Volume&&!feedback.Take().HasValue,"Latest input in batch");
            feedback.Offer(AssignmentIndicator("Tempo scaduto / Timed out",false));
            feedback.Offer(IndicatorValue.Sample());
            Check(feedback.Take().Value.Kind==IndicatorKind.Warning,"Do not mask a timeout");
            Check(AssignmentIndicator("Spotify",true).Kind==IndicatorKind.Hold,"Pending assignment");
            Check(AssignmentIndicator("OK · Spotify",false).Kind==IndicatorKind.Confirm,"Assignment confirmed");
            Check(AssignmentIndicator("Annullato / Cancelled",false).Kind==IndicatorKind.Warning,"Assignment cancelled");
        }
    }
}
