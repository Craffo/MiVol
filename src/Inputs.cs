using System;
using System.Collections.Generic;

namespace MiVol {
    partial class Desk {
        readonly ExtraInput[] extras=new ExtraInput[Profile.ExtraCount];
        sealed class ExtraInput {
            internal readonly int Slot;
            internal readonly Midi Midi;
            internal readonly Action<uint,int> Deliver;
            internal ControlLayout Layout;
            internal readonly HashSet<string> Down=new HashSet<string>();
            internal Pickup[] Pickups;
            internal uint Observed;
            internal ExtraInput(Desk owner,int slot,IMidiInput driver) {
                Slot=slot;
                Midi=owner.midi.Attach(slot,()=>owner.WakePort(slot+1),driver);
                Deliver=(generation,data)=>owner.ReceiveExtra(this,generation,data);
            }
            internal void Reset() {
                Midi.Inbox.DiscardPending();
                Down.Clear();
                if(Pickups!=null)Array.Clear(Pickups,0,Pickups.Length);
            }
            internal void Bind(ControlLayout layout,bool confirm) {
                Reset();
                Layout=layout;
                Pickups=layout==null?null:new Pickup[layout.Items.Count];
                Midi.Reconnect(layout==null?Midi.CustomPort(""):layout.Port,confirm);
            }
        }
        ExtraInput Extra(int slot,IMidiInput driver=null) {
            return extras[slot]??(extras[slot]=new ExtraInput(this,slot,driver));
        }
        void BindInputs() {
            for(int i=0;i<extras.Length;i++) {
                var layout=profile.Additional[i];
                if(layout!=null || extras[i]!=null)Extra(i).Bind(layout,false);
            }
        }
        void DiscardExtras() {
            foreach(var input in extras)if(input!=null)input.Reset();
        }
        bool AnyOnline {
            get {
                if(midi.Online)return true;
                foreach(var e in extras)if(e!=null && e.Layout!=null && e.Midi.Online)return true;
                return false;
            }
        }
        void RetryInputs(bool handleChanged=false) {
            if(midi!=null)midi.Inbox.RetryNotification(handleChanged);
            foreach(var e in extras)if(e!=null)e.Midi.Inbox.RetryNotification(handleChanged);
        }
        void ReconnectAll(bool confirm) {
            if(Hosted){if(linkFailed)RecoverEngine();else Request(new {op="reconnect"});return;}
            Reconnect(guide==null && layoutEditor==null?ActivePort:midi.Port,confirm);
            foreach(var e in extras)if(e!=null) {
                e.Reset();e.Midi.Reconnect(e.Midi.Port,confirm);
            }
        }
        void ReceiveExtra(ExtraInput e,uint session,int data) {
            if(quit || sleeping || !e.Midi.Online || session!=e.Midi.Inbox.State.Session)return;
            if(e.Observed!=session) {
                e.Observed=session;e.Down.Clear();
                if(e.Pickups!=null)Array.Clear(e.Pickups,0,e.Pickups.Length);
            }
            var p=Packet.Universal(data);
            if(inDialog || layoutEditor!=null) {
                if(layoutEditor!=null && layoutEditor.Source==e.Midi && p!=null)layoutEditor.Observe(p);
                return;
            }
            if(e.Layout==null || (welcome && Visible))return;
            var view=inspector;
            if(p==null) {
                if(view!=null && !view.Paused)view.Unsupported(data,e);
                return;
            }
            int index=e.Layout.Match(p.Input);
            if(view!=null)view.Result=null;
            if(index>=0 && !monitor)DispatchExtra(e,index,p);
            if(view!=null && !view.Paused && inspector==view)view.RecordExtra(e,p,index);
            if(Visible && monitor)Say("IN "+(e.Slot+2)+"   /   "+p.Input+"   ·   "+p.Value);
        }
        void DispatchExtra(ExtraInput e,int index,Packet p) {
            var cell=e.Layout.Items[index];
            var b=cell.Map;
            if(!cell.Continuous) {
                if(!p.Press){e.Down.Remove(p.Input);return;}
                if(!e.Down.Add(p.Input))return;
                if(b.Target.StartsWith("mute:"))Toggle(b.Target.Substring(5),-1,e);
                else ExecuteShortcut(b,-1);
                return;
            }
            if(b.Target=="")return;
            string target=b.Target=="focus"?audio.Focus:b.Target;
            if(b.Mode=="Direct") {
                float direct=Position(p,b,0);
                if(Apply(target,direct,null,-1,e) && (Visible || inspector!=null))
                    Say("IN "+(e.Slot+2)+"   /   "+L.Label(b)+"   ·   "+Math.Round(direct*100)+"%");
                return;
            }
            var now=audio.Read(target);
            if(now==null) {
                if(Visible || inspector!=null)Say(L.T("Sorgente non disponibile","Source unavailable"));
                return;
            }
            var pickup=e.Pickups[index]??(e.Pickups[index]=new Pickup());
            float? value=b.Mode=="Relative"?Position(p,b,now.Value):
                pickup.Move(b.Reverse?127-p.Value:p.Value,now.Value,b.Mode,target);
            if(!value.HasValue) {
                ShowExtraValue(e,p,null,null,null,now.Value);
                if(Visible || inspector!=null)Say("IN "+(e.Slot+2)+L.T("   ·   Aggancia al ","   ·   Match ")+Math.Round(now.Value*100)+"%");
                return;
            }
            if(Apply(target,value,null,-1,e) && (Visible || inspector!=null))
                Say("IN "+(e.Slot+2)+"   /   "+L.Label(b)+"   ·   "+Math.Round(value.Value*100)+"%");
        }
        bool ExecuteShortcut(Binding b,int local) {
            bool system=b.Target.StartsWith("sys:");
            if(!system && !b.Target.StartsWith("key:"))return false;
            if(local>=0) {flash=local;flashEnd=DateTime.UtcNow.AddMilliseconds(450);}
            Say(system?L.Label(b)+"   ·   "+SystemAction.Run(b.Target,Handle):
                Hotkey.Send(b.Target.Substring(4),b.VirtualKeys,inspector!=null && inspector.ContainsFocus?inspector.Handle:Handle));
            return true;
        }
    }
}
