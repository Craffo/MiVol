using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    // A mute button and a fader can return the very same level and mute flag.
    // Route the action that produced the frame, never the state of the speaker.
    internal static class IndicatorEvents {
        // The host stamps MIDI events after handling the gesture. Hints,
        // reloads and manual writes have no bank and cannot imply layer A.
        internal static int EventBank(EngineLink.Signal signal,int previous) {
            return signal.bank==0 || signal.bank==1?signal.bank.Value:previous;
        }
        internal static int Channel(int index,bool continuous,bool custom,int bank) {
            if(index<0 || !continuous)return -1;
            return custom?index:index/33==bank?index%33:-1;
        }
        internal static string MiniSource(int channel,int bank) {
            return "LAYER "+(bank==0?"A":"B")+"   /   "+(channel==8?"FADER":channel>=0?"CH "+(channel+1).ToString("00"):"MIXER");
        }
        internal static bool MuteAction(EngineLink.Signal signal,bool manualMute,bool? continuous) {
            if(signal.manual)return manualMute;
            // A CC can be a button. A short Mini press can arrive on release
            // with idx = -1. Prefer the actual binding for both cases.
            if(continuous.HasValue)return !continuous.Value;
            return (signal.word&255)==2; // Note, if the mapping has just changed
        }
        internal static bool Allows(OverlayOptions options,IndicatorKind kind,bool muteAction,bool monitor) {
            if(!options.Enabled || (monitor && kind!=IndicatorKind.Warning))return false;
            switch(kind) {
                case IndicatorKind.Volume:return muteAction?options.ShowMute:options.ShowVolume;
                case IndicatorKind.Pickup:return options.ShowPickup;
                case IndicatorKind.Layer:return options.ShowLayer;
                case IndicatorKind.Warning:return options.ShowWarnings;
                case IndicatorKind.Info:
                case IndicatorKind.Hold:
                case IndicatorKind.Confirm:return options.ShowAssignments;
                default:return false;
            }
        }
    }

    // One visible update per engine reply. Warnings must survive an unrelated
    // level change later in the same reply. No timer is required for coalescing.
    internal struct IndicatorBuffer {
        // A hold is provisional. If it is cancelled before the batch ends,
        // keep the previous eligible frame instead of dropping it as well.
        IndicatorValue? latest,hold;
        public bool Offer(IndicatorValue item,OverlayOptions options,bool muteAction,bool monitor) {
            if(!IndicatorEvents.Allows(options,item.Kind,muteAction,monitor)) {
                // A filtered cancellation, timeout or overflow still ends the
                // assignment. It must not replace the previous eligible frame.
                if(item.Kind==IndicatorKind.Warning && hold.HasValue)hold=null;
                return false;
            }
            Offer(item);
            return true;
        }
        public void Offer(IndicatorValue item) {
            if(latest.HasValue && latest.Value.Kind==IndicatorKind.Warning && item.Kind!=IndicatorKind.Warning)return;
            if(item.Kind==IndicatorKind.Hold){hold=item;return;}
            if(hold.HasValue)hold=null;
            latest=item;
        }
        public bool CancelHold(ref bool showingHold) {
            hold=null;
            bool dismiss=showingHold;
            showingHold=false;
            return dismiss;
        }
        public IndicatorValue? Take() {
            var current=hold??latest;
            if(hold.HasValue)hold=null;
            latest=null;return current;
        }
    }
    partial class Desk {
        bool gatheringIndicators,showingHold;
        IndicatorBuffer indicatorBuffer;
        void OfferIndicator(IndicatorValue item,bool muteAction=false) {
            if(quit || inDialog)return;
            if(!indicatorBuffer.Offer(item,overlayOptions,muteAction,monitor)) {
                if(item.Kind==IndicatorKind.Warning && showingHold)ClearIndicatorHold();
                return;
            }
            if(!gatheringIndicators)DisplayIndicator(indicatorBuffer.Take().Value);
        }
        void DisplayIndicator(IndicatorValue item) {
            // An unavailable display must not be interpreted as a failed engine request.
            try {
                // Foreground checks belong here, once per surviving batch.
                // Manual previews use their own Overlay and bypass this path.
                if(StudioGaming.Blocks(overlayOptions)) {
                    if(overlay!=null && !overlay.IsDisposed && overlay.Visible)overlay.Dismiss();
                    showingHold=false;
                    return;
                }
                if(overlay==null || overlay.IsDisposed)overlay=new Overlay();
                overlay.ShowValue(overlayOptions,overlayDpi,item);
                showingHold=item.Kind==IndicatorKind.Hold;
            } catch(Exception error) {
                System.Diagnostics.Trace.WriteLine("MiVol display: "+error.Message);
                Say(L.T("Mini display non disponibile","Mini display unavailable"));
            }
        }
        void ClearIndicatorHold() {
            if(!indicatorBuffer.CancelHold(ref showingHold))return;
            try {
                if(overlay!=null && !overlay.IsDisposed && overlay.Visible)overlay.Dismiss();
            } catch(Exception error) {
                System.Diagnostics.Trace.WriteLine("MiVol display: "+error.Message);
            }
        }
        void ShowLayer(int? eventBank=null) {
            if(!overlayOptions.Enabled || monitor || profile.Custom)return;
            if(!overlayOptions.ShowLayer){ClearIndicatorHold();return;}
            OfferIndicator(IndicatorValue.Message(midi.Status,"Layer "+((eventBank??layer)==0?"A":"B"),"",IndicatorKind.Layer));
        }
        static IndicatorValue AssignmentIndicator(string text,bool held) {
            if(held)return IndicatorValue.Message(L.T("ASSEGNA","ASSIGN"),text,
                L.T("Rilascia per assegnare · Ruota per annullare","Release to assign · Turn to cancel"),IndicatorKind.Hold);
            if(text.StartsWith("OK · ",StringComparison.Ordinal))
                return IndicatorValue.Message("MiVol",text.Substring(5),L.T("App assegnata","App assigned"),IndicatorKind.Confirm);
            bool overflow=text.StartsWith("MIDI overflow",StringComparison.Ordinal);
            if(text=="Tempo scaduto / Timed out")text=L.T("Tempo scaduto","Timed out");
            if(text=="Assegnazione annullata / Cancelled"||text=="Annullato / Cancelled")
                text=L.T("Assegnazione annullata","Assignment cancelled");
            if(overflow)text=L.T("Troppi eventi MIDI","Too many MIDI events");
            return IndicatorValue.Message("MiVol",text,overflow?L.T("Prova MIDI attiva","MIDI test active"):"",
                IndicatorKind.Warning);
        }
        static bool RoutineLevel(string message) {
            if(message=="Mute")return true;
            if(String.IsNullOrEmpty(message)||message.Length>4||!message.EndsWith("%",StringComparison.Ordinal))return false;
            int volume;
            return Int32.TryParse(message.Substring(0,message.Length-1),out volume) && volume>=0 && volume<=100;
        }
        string IndicatorSource(int channel,ExtraInput source,int bank){
            if(source!=null)return "IN "+(source.Slot+2)+"   /   "+(source.Layout==null?"MIDI":source.Layout.Port);
            if(profile.Custom)return channel>=0?"MIDI   /   "+profile.Layout.Items[channel].Caption:"MIDI";
            return IndicatorEvents.MiniSource(channel,bank);
        }
        int IndicatorNumber(int channel) {
            if(channel<0)return 0;
            return profile.Custom?profile.Layout.Items[channel].Number:channel+1;
        }
        void ShowPickup(int local,float physical,float target,int? eventBank=null) {
            if(!overlayOptions.Enabled||!overlayOptions.ShowPickup||monitor||inDialog||quit)return;
            int bank=eventBank??layer;
            int index=profile.Custom?local:bank*33+local;
            var map=profile.At(index);
            var value=IndicatorValue.Volume(profile.LabelAt(index),IndicatorSource(local,null,bank),new Level{Value=target},
                map.Target,IndicatorNumber(local));
            value.Kind=IndicatorKind.Pickup;value.Physical=IndicatorValue.Unit(physical);
            OfferIndicator(value);
        }
        // A secondary input has its own layout. Its MIDI address may be
        // identical to one on the primary controller.
        void ShowExtraValue(ExtraInput source,Packet p,string id,Level changed,EngineLink.Signal signal,float? localPickup=null) {
            if(source==null || source.Layout==null || !overlayOptions.Enabled || monitor || inDialog || quit)return;
            if(changed==null && !overlayOptions.ShowPickup)return;
            int index=p==null?-1:source.Layout.Match(p.Input);
            bool muteAction=signal!=null && IndicatorEvents.MuteAction(signal,false,
                index<0?(bool?)null:source.Layout.Items[index].Continuous);
            if(index<0){if(changed!=null)ShowLevel(id,changed,-1,source,muteAction);return;}
            if(changed!=null && !(muteAction?overlayOptions.ShowMute:overlayOptions.ShowVolume))return;
            var cell=source.Layout.Items[index];
            var binding=cell.Map;
            float target=localPickup.GetValueOrDefault();
            bool pickup=changed==null && cell.Continuous &&
                (localPickup.HasValue || (signal!=null && IndicatorValue.TryPickup(signal.result,out target)));
            if(changed==null && !pickup)return;
            int number=cell.Number;
            if(number<=0){
                for(int i=0;i<=index;i++)if(source.Layout.Items[i].Kind==cell.Kind)number++;
            }
            string context="IN "+(source.Slot+2).ToString("00")+"   /   "+cell.Title+" "+number;
            string name=L.Label(binding);
            if(binding.Target=="focus" && id!=null && id.StartsWith("app:"))name=id.Substring(4);
            if(String.IsNullOrWhiteSpace(name))name=cell.Title+" "+number;
            var frame=IndicatorValue.Volume(name,context,changed??new Level{Value=target},binding.Target,number);
            if(pickup) {
                frame.Kind=IndicatorKind.Pickup;
                frame.Physical=IndicatorValue.Unit(Engine.DisplayPosition(p,binding,target));
            }
            OfferIndicator(frame,muteAction);
        }
        void ShowLevel(string target,Level level,int channel,ExtraInput source,bool muteAction,int? eventBank=null) {
            if(level==null || !overlayOptions.Enabled || monitor || inDialog || quit)return;
            if(!(muteAction?overlayOptions.ShowMute:overlayOptions.ShowVolume))return;
            int bank=eventBank??layer;
            int index=profile.Custom?channel:bank*33+channel;
            string name=channel>=0?profile.LabelAt(index):"";
            if(target=="focus")target=audio.Focus;
            target=target??"";
            if(channel>=0 && profile.At(index).Target=="focus" && target.StartsWith("app:"))
                name=target.Substring(4);
            if(name=="")name=target=="master"?L.T("Audio Windows","Windows audio"):target=="mic"?L.T("Microfono","Microphone"):
                target=="softmaster"?L.T("Master app","App master"):target.StartsWith("app:")?target.Substring(4):"Volume";
            string tint=channel>=0?profile.At(index).Target:target;
            if(String.IsNullOrEmpty(tint))tint=target;
            OfferIndicator(IndicatorValue.Volume(name,IndicatorSource(channel,source,bank),level,tint,IndicatorNumber(channel)),muteAction);
        }
    }
}
