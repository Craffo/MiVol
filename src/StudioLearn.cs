using System;
using System.Collections.Generic;
using System.Linq;

namespace MiVol {
    // One session per editor draft. Only the UI consumer handles packets here.
    // Neither Learn nor Test executes a mapping or touches the audio engine.
    internal sealed class StudioLearn {
        readonly ControlLayout draft;
        readonly int[] order;
        internal int Selected;
        internal bool Listening, AutoNext=true, Conflict;
        internal string Message="";
        internal readonly int[] Values;
        internal readonly bool[] Tested;
        internal int Active=-1;

        struct Change {
            public int Index, Value;
            public string Before, After;
            public bool Tested;
        }
        readonly Stack<Change> history=new Stack<Change>();
        internal IEnumerable<LayoutItem> Recent() {
            return history.Select(change=>draft.Items[change.Index]).Concat(draft.Items)
                .Where(c=>c.Map.Input!="").Distinct().Take(3);
        }
        internal bool CanUndo {get {return history.Count!=0;}}
        internal int FirstFree {
            get {
                foreach(int i in order)if(draft.Items[i].Map.Input=="")return i;
                return -1;
            }
        }

        // A single fader movement produces a stream of CC messages. End the
        // gesture at a button release or after a short gap in that stream.
        const uint QuietMs=350;
        int lastTick;
        string lastAddress,port;

        internal StudioLearn(ControlLayout draft) {
            this.draft=draft;port=draft.Port;
            int count=draft.Items.Count;
            Values=Enumerable.Repeat(-1,count).ToArray();
            Tested=new bool[count];
            var indices=Enumerable.Range(0,count);
            if(StudioGrid.IsFree(draft))
                indices=indices.OrderBy(i=>!draft.Items[i].Continuous)
                    .ThenBy(i=>draft.Items[i].Y).ThenBy(i=>draft.Items[i].X);
            order=indices.ToArray();
            Selected=count==0?-1:order[0];
        }

        void ClearNotice() {
            Message="";
            Conflict=false;
        }
        void Forget(int index) {
            Values[index]=-1;
            Tested[index]=false;
            if(Active==index)Active=-1;
        }
        // The modal editor receives a copy. Bring back only its assignments.
        // Reusing a MIDI address on a different control is a new link for both.
        internal bool ApplyAssignments(ControlLayout edited) {
            if(edited==null || draft.Port!=edited.Port || edited.Items.Count!=order.Length)return false;
            for(int i=0;i<order.Length;i++)
                if(edited.Items[i].Kind!=draft.Items[i].Kind)return false;
            edited.Validate();
            Pause();
            for(int i=0;i<order.Length;i++) {
                var cell=draft.Items[i];
                var next=edited.Items[i].Map;
                bool changed=cell.Map.Input!=next.Input;
                if(changed)history.Clear();
                if(changed || next.Input=="")Forget(i);
                cell.Map=next.Copy();
            }
            draft.Validate();
            return true;
        }
        internal void Pause() {
            if(port!=draft.Port){
                port=draft.Port;
                history.Clear();
                for(int i=0;i<order.Length;i++)Forget(i);
            }
            Listening=false;
            lastAddress=null;
            ClearNotice();
        }
        internal void Start(int selected) {
            Pause();
            if(selected<0)selected=FirstFree;
            if(selected>=0 && selected<order.Length) {
                Selected=selected;
                Listening=true;
            } else if(order.Length!=0 && FirstFree<0)Complete();
        }
        void Complete() {
            Pause();
            Message=L.T("Tutti i comandi sono collegati.","All controls linked.");
        }
        int NextFree() {
            int here=Array.IndexOf(order,Selected);
            for(int step=1;step<order.Length;step++) {
                int next=order[(here+step)%order.Length];
                if(draft.Items[next].Map.Input=="")return next;
            }
            return -1;
        }
        internal void Skip() {
            int next=NextFree();
            if(next>=0)Start(next);
            else if(FirstFree<0)Complete();
            else {
                Pause();
                Message=L.T("Resta solo questo comando da collegare.","Only this control remains to be linked.");
            }
        }
        internal void Undo() {
            if(!CanUndo)return;
            var change=history.Peek();
            // Undo only the MIDI address. A later source assignment belongs
            // to this control and must survive a correction in Learn.
            var cell=draft.Items[change.Index];
            if(cell.Map.Input!=change.After || draft.Match(change.Before)>=0) {
                history.Clear();
                Pause();
                Conflict=true;
                Message=L.T("I collegamenti sono cambiati. Seleziona un comando.",
                    "Mappings have changed. Select a control.");
                return;
            }
            cell.Map.Input=change.Before;
            draft.Validate(); // rebuild the address lookup including the restored input
            history.Pop();
            Values[change.Index]=change.Value;
            Tested[change.Index]=change.Tested;
            Active=-1;
            Start(change.Index);
        }

        static bool Usable(Packet p) {
            return p!=null && !p.Bank.HasValue && !String.IsNullOrEmpty(p.Input) && p.Value>=0 && p.Value<=127;
        }
        internal static string Address(string input) {
            var pieces=input.Split(':');
            if(pieces.Length!=3)return input;
            string kind=pieces[0]=="Note"?L.T("Nota","Note"):pieces[0];
            return (kind=="Pitch"?"Pitch Bend":kind+" "+pieces[2])+" · CH "+pieces[1];
        }
        int ReadValue(int index, Packet p) {
            var cell=draft.Items[index];
            if(!cell.Continuous)return p.Press?100:0;
            float start=Values[index]<0?.5f:Values[index]/100f;
            return (int)Math.Round(Engine.DisplayPosition(p,cell.Map,start)*100);
        }
        internal bool Receive(Packet p) {return Receive(p,Environment.TickCount);}
        internal bool Receive(Packet p,int tick) {
            if(!Listening || !Usable(p))return false;
            var cell=draft.Items[Selected];
            int used=draft.Match(p.Input);
            // CC zero is a valid continuous position, but also the release
            // of a momentary CC button. A release must never fill a new slot.
            bool button=used>=0?!draft.Items[used].Continuous:!cell.Continuous;
            if(!p.Press && (p.Input.StartsWith("Note:",StringComparison.Ordinal) ||
                (button && p.Input.StartsWith("CC:",StringComparison.Ordinal)))) {
                if(lastAddress==p.Input)lastAddress=null;
                return false;
            }
            bool burst=lastAddress==p.Input && unchecked((uint)(tick-lastTick))<QuietMs;
            lastAddress=p.Input;
            lastTick=tick;
            if(burst)return false;
            if(used>=0 && used!=Selected) {
                Conflict=true;
                Message=Address(p.Input)+L.T(" è già collegato a "," is already linked to ")+draft.Items[used].Caption+".";
                return true;
            }
            string prior=cell.Map.Input;
            if(!draft.Learn(Selected,p)) {
                Conflict=true;
                Message=cell.Continuous?L.T("Muovi un fader o una manopola (CC o Pitch Bend).",
                    "Move a fader or knob (CC or Pitch Bend)."):
                    L.T("Premi un tasto (Nota o CC momentaneo).","Press a button (Note or momentary CC).");
                return true;
            }
            ClearNotice();
            if(prior!=p.Input) {
                history.Push(new Change{Index=Selected,Before=prior,After=p.Input,
                    Value=Values[Selected],Tested=Tested[Selected]});
                Forget(Selected);
            }
            Values[Selected]=ReadValue(Selected,p);
            int next=NextFree();
            if(next<0)Complete();
            else if(AutoNext)Selected=next;
            else Pause();
            return true;
        }

        internal void ResetTest() {
            Pause();
            Active=-1;
            Array.Clear(Tested,0,Tested.Length);
        }
        internal bool Test(Packet p) {
            if(Listening || !Usable(p) || order.Length==0)return false;
            int index=draft.Match(p.Input);
            if(index<0)return false;
            var cell=draft.Items[index];
            if(!cell.Continuous && !p.Press) {
                if(!Tested[index] || Values[index]==0)return false;
                Values[index]=0;
                return true;
            }
            int value=ReadValue(index,p);
            if(Active==index && Tested[index] && Values[index]==value)return false;
            ClearNotice();
            Values[index]=value;
            Tested[index]=true;
            Active=index;
            return true;
        }
    }
}
