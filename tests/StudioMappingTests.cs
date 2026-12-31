using System;
using System.IO;
using System.Linq;

namespace MiVol {
    partial class Desk {
        static void StudioMappingLogic(){
            var mini=Profile.Factory(false);mini.Validate();
            var free=Profile.Factory(false);
            free.Layout=ControlLayout.Create(5,0,3,5);
            free.Layout.Port="Studio map";free.Version=free.Schema;
            for(int i=0;i<8;i++)free.At(i).Input=i<5?"CC:1:"+(20+i):"Note:1:"+(36+i-5);
            free.Validate();
            foreach(var p in new[]{free,mini}){
                string old=p.At(2).Input;
                string other=p.At(0).Input;
                Check(old!=""&&other!=""&&old!=other,"Independent mapping addresses");
                var edit=new StudioLinkChoice(p,2);
                edit.Observe(other);
                Check(!edit.CanSave() && edit.Conflict==0 && edit.Input==old && edit.Preview==other,"Duplicate remains staged");
                bool refused=false;
                try {edit.Apply(p.At(2).Copy());}catch(InvalidOperationException){refused=true;}
                Check(refused && p.Match(old)==2 && p.Match(other)==0,"Save cannot steal an address");
                edit.DiscardCandidate();
                Check(edit.CanSave() && edit.Input==old && !edit.AcceptMove(),"Discard candidate");
                edit.Observe(other);Check(edit.AcceptMove()&&edit.CanSave(),"Confirm explicit transfer");
                Check(p.Match(old)==2 && p.Match(other)==0,"Closing before save preserves both mappings");
                edit.Observe(old);Check(edit.TransferredFrom<0 && edit.CanSave(),"A new input cancels a staged transfer");
                edit.Apply(p.At(2).Copy());p.Validate();
                Check(p.Match(other)==0 && p.Match(old)==2,"The original address still belongs to the first channel");
                edit.Observe(other);edit.AcceptMove();edit.Apply(p.At(2).Copy());p.Validate();
                Check(p.At(0).Input=="" && p.Match(other)==2 && p.Match(old)==-1,"Commit changes only selected pair");
                var unmap=new StudioLinkChoice(p,2);unmap.Observe("");
                Check(p.Match(other)==2,"Unlink stays pending until save");
                unmap.Apply(p.At(2).Copy());p.Validate();
                Check(p.Match(other)==-1 && p.At(2).Input=="","Confirmed unlink");
            }
        }
    }
}
