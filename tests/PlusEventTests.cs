using System;

namespace MiVol {
    // Pure event routing. No Desk, overlay, engine, foreground query or device.
    internal static class PlusEventTests {
        internal static int Run() {
            int checks=0;
            Action<bool,string> check=delegate(bool ok,string label) {
                if(!ok)throw new InvalidOperationException("Mini display: "+label);
                checks++;
            };
            var options=new OverlayOptions{Enabled=true};
            var fader=new EngineLink.Signal{word=0x1f160101,idx=2,result="Mute",
                change=new object[]{"app:spotify",.72f,true}};
            var button=new EngineLink.Signal{word=0x7f240101,idx=5,i=1,result="72%",
                change=new object[]{"app:spotify",.72f,false}};
            var release=new EngineLink.Signal{word=0x00000b02,idx=-1,result="72%"};
            var manual=new EngineLink.Signal{manual=true,idx=2,result="72%"};
            check(!IndicatorEvents.MuteAction(fader,false,true),"moving a muted fader is still volume");
            check(IndicatorEvents.MuteAction(button,false,false),"secondary CC button unmutes");
            check(IndicatorEvents.MuteAction(release,false,false),"short Mini release");
            check(IndicatorEvents.MuteAction(release,false,null),"Note after map reload");
            check(IndicatorEvents.MuteAction(manual,true,null),"manual unmute");
            check(!IndicatorEvents.MuteAction(manual,false,null),"manual fader");
            check(!IndicatorEvents.MuteAction(fader,true,true),"manual intent cannot leak to queued MIDI");
            var level=IndicatorValue.Sample();
            var muted=level;muted.Muted=true;
            var pickup=level;pickup.Kind=IndicatorKind.Pickup;
            var warning=IndicatorValue.Message("MiVol","MIDI overflow","",IndicatorKind.Warning);
            var hold=IndicatorValue.Message("MiVol","Spotify","",IndicatorKind.Hold);
            var confirmed=IndicatorValue.Message("MiVol","Spotify","",IndicatorKind.Confirm);
            var info=IndicatorValue.Message("MiVol","Spotify","",IndicatorKind.Info);
            var layer=IndicatorValue.Message("MiVol","Layer B","",IndicatorKind.Layer);
            var frames=new[]{level,muted,level,muted,pickup,layer,hold,confirmed,info,warning};
            var toggles=new[]{false,false,true,true,false,false,false,false,false,false};
            var flags=new[]{1,1,2,2,4,8,16,16,16,32};
            var queue=new IndicatorBuffer();
            for(int i=0;i<frames.Length;i++)
                check(queue.Offer(frames[i],options,toggles[i],false),"events enabled by default");
            check(queue.Take().Value.Kind==IndicatorKind.Warning,"warning retained");
            for(int mask=0;mask<64;mask++) {
                options.ShowVolume=(mask&1)!=0;options.ShowMute=(mask&2)!=0;
                options.ShowPickup=(mask&4)!=0;options.ShowLayer=(mask&8)!=0;
                options.ShowAssignments=(mask&16)!=0;options.ShowWarnings=(mask&32)!=0;
                for(int i=0;i<frames.Length;i++) {
                    bool expected=(mask&flags[i])!=0;
                    bool accepted=queue.Offer(frames[i],options,toggles[i],false);
                    var item=queue.Take();
                    check(accepted==expected && item.HasValue==expected &&
                        (!expected || (item.Value.Kind==frames[i].Kind && item.Value.Muted==frames[i].Muted)),
                        "independent switches, mask "+mask+", event "+i);
                }
            }
            options.ShowWarnings=false;
            queue.Offer(warning,options,false,false);
            queue.Offer(level,options,false,false);
            check(queue.Take().Value.Kind==IndicatorKind.Volume,"filtered warning cannot mask a level");
            options.ShowWarnings=true;options.ShowVolume=false;
            queue.Offer(layer,options,false,false);
            queue.Offer(level,options,false,false);
            check(queue.Take().Value.Kind==IndicatorKind.Layer,"filtered volume cannot replace layer");
            queue.Offer(level,options,IndicatorEvents.MuteAction(button,false,false),false);
            queue.Offer(muted,options,IndicatorEvents.MuteAction(fader,true,true),false);
            check(!queue.Take().Value.Muted,"muted fader cannot replace an unmute event");
            queue.Offer(warning,options,false,false);
            queue.Offer(confirmed,options,false,false);
            check(queue.Take().Value.Kind==IndicatorKind.Warning && !queue.Take().HasValue,"batch priority and reset");
            options.ShowVolume=true;
            // The final mixer snapshot is B. The first volume event happened
            // on A, before the layer button, and keeps its original context.
            fader.bank=0;
            var changeBank=new EngineLink.Signal{bank=1,word=0x7f010104,idx=-1};
            int before=IndicatorEvents.EventBank(fader,0);
            int after=IndicatorEvents.EventBank(changeBank,before);
            check(before==0 && after==1,"MIDI bank transition");
            check(IndicatorEvents.EventBank(manual,after)==1 &&
                IndicatorEvents.EventBank(new EngineLink.Signal{hint="OK · Spotify"},after)==1 &&
                IndicatorEvents.EventBank(new EngineLink.Signal{reload=true},after)==1,"missing bank is not A");
            int local=IndicatorEvents.Channel(2,true,false,before);
            var first=level;first.Context=IndicatorEvents.MiniSource(local,before);
            check(first.Context=="LAYER A   /   CH 03","old bank keeps channel context");
            check(IndicatorEvents.Channel(2,true,false,after)<0 &&
                IndicatorEvents.Channel(35,true,false,after)==2 &&
                IndicatorEvents.Channel(35,true,true,after)==35,"Mini banks and custom index");
            check(IndicatorEvents.Channel(42,false,false,after)<0,"not a continuous control");
            queue.Offer(first,options,false,false);
            if(before!=after)queue.Offer(layer,options,false,false);
            check(queue.Take().Value.Kind==IndicatorKind.Layer,"later layer wins over old volume");
            options.ShowLayer=false;
            queue.Offer(first,options,false,false);
            if(before!=after)queue.Offer(layer,options,false,false);
            check(queue.Take().Value.Context=="LAYER A   /   CH 03","hidden change retains earlier volume on A");
            options.ShowLayer=true;
            var second=level;second.Context=IndicatorEvents.MiniSource(8,after);
            queue.Offer(layer,options,false,false);queue.Offer(second,options,false,false);
            check(queue.Take().Value.Context=="LAYER B   /   FADER","a later B fader wins");
            options.ShowWarnings=false;
            bool showingHold=false;
            queue.Offer(hold,options,false,false);
            queue.Offer(warning,options,false,false);
            check(!queue.Take().HasValue,"cancelled prompt is not presented");
            check(!queue.CancelHold(ref showingHold),"no visible hold to dismiss");
            showingHold=true;
            queue.Offer(first,options,false,false);
            queue.Offer(hold,options,false,false);
            bool filtered=!queue.Offer(warning,options,false,false);
            check(filtered && queue.CancelHold(ref showingHold) && !showingHold,"dismiss earlier visible hold");
            check(queue.Take().Value.Context==first.Context,"reveal previous eligible volume");
            queue.Offer(hold,options,false,false);queue.Offer(second,options,false,false);
            check(!queue.CancelHold(ref showingHold) && queue.Take().Value.Context==second.Context,
                "preserve unrelated visible and queued levels");
            queue.Offer(hold,options,false,false);
            check(queue.Take().Value.Kind==IndicatorKind.Hold,"uncancelled hold remains visible");
            options.ShowWarnings=true;
            for(int i=0;i<frames.Length;i++)
                check(queue.Offer(frames[i],options,toggles[i],true)==(frames[i].Kind==IndicatorKind.Warning),
                    "only warnings during MIDI test");
            queue.Take();
            options.Enabled=false;
            for(int i=0;i<frames.Length;i++)
                check(!queue.Offer(frames[i],options,toggles[i],false),"global switch");
            check(!queue.Take().HasValue,"no popup requested by disabled events");
            return checks;
        }
    }
}
