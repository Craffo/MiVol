using System;

namespace MiVol {
    // A re-learn is staged separately. Seeing a duplicate never changes the
    // profile, and accepting it is still reversible until the editor saves.
    internal sealed class StudioLinkChoice {
        readonly Profile profile;
        readonly int slot;
        string candidate;
        int confirmed=-1;
        internal string Input {get; private set;}
        internal int Conflict {get; private set;}
        internal int TransferredFrom {get{return confirmed;}}
        internal string Preview {get{return candidate??Input;}}
        internal StudioLinkChoice(Profile p,int index){
            profile=p;slot=index;Input=p.At(index).Input;Conflict=-1;
        }
        internal void DiscardCandidate(){Conflict=-1;candidate=null;}
        internal void Observe(string address) {
            DiscardCandidate();
            int owner=profile.Match(address);
            if(owner>=0 && owner!=slot){
                candidate=address;Conflict=owner;
                return;
            }
            Input=address;confirmed=-1;
        }
        internal bool AcceptMove() {
            if(Conflict<0 || candidate==null || profile.Match(candidate)!=Conflict)return false;
            confirmed=Conflict;Input=candidate;DiscardCandidate();return true;
        }
        internal bool CanSave() {
            if(Conflict>=0)return false;
            int owner=profile.Match(Input);
            return owner<0 || owner==slot || owner==confirmed;
        }
        // Only called inside the existing snapshot/validate/save transaction.
        internal void Apply(Binding replacement) {
            if(!CanSave())throw new InvalidOperationException(L.T("Verifica il collegamento MIDI.","Check the MIDI address."));
            int owner=profile.Match(Input);
            if(owner>=0 && owner!=slot)profile.At(owner).Input="";
            replacement.Input=Input;profile.Assign(slot,replacement);
        }
    }
}
