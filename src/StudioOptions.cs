using System;
using System.Linq;
namespace MiVol {
    sealed partial class Editor {
        int FillActions(Audio a,Profile p,int slot,Binding s){
            if(dial) {
                Add(a.FixedVolume?L.T("Uscita Windows   ·   volume fisso","Windows output   ·   fixed volume"):L.T("Uscita predefinita","Default output"),"master");
                Add(L.T("Master software   ·   app sull’uscita predefinita","Software master   ·   apps on default output"),"softmaster"); Add(L.T("Microfono predefinito","Default microphone"),"mic"); Add(L.T("App attiva   ·   segue la finestra in primo piano","Active app   ·   follows foreground window"),"focus");
                Add(L.T("Suoni di Windows","System sounds"),"system"); Add(L.T("Applicazione fissa","Fixed application"),"app:");
                Add(L.T("Gruppo di app","App group"),"group:");
                foreach(var name in a.Names.Where(pair=>!pair.Key.StartsWith("app:")).OrderBy(x=>x.Value)) Add(name.Value,name.Key);
                Add(L.T("Nessuna sorgente","No source"),"");
            } else {
                if(!p.Custom)for(int i=0;i<8;i++) Add("Mute "+(i+1)+"   ·   "+L.Label(p.Slots[slot/33*33+i]),"channel:"+i);
                Add(L.T("Scorciatoia da tastiera","Keyboard shortcut"),"key:"); Add(L.T("Mute microfono","Mute microphone"),"mute:mic"); Add(L.T("Mute uscita","Mute output"),"mute:master");
                Add(L.T("Mute applicazione","Mute app"),"mute:app:"); Add(L.T("Mute gruppo di app","Mute group"),"mute:group:");
                Add(L.T("Play / Pausa","Play / Pause"),"key:MediaPlayPause"); Add(L.T("Traccia precedente","Previous track"),"key:MediaPreviousTrack");
                Add(L.T("Traccia successiva","Next track"),"key:MediaNextTrack");
                Add(L.T("Cattura schermo","Screen snip"),"sys:capture"); Add(L.T("Apri cartella utente","Open home folder"),"sys:folder");
                Add(L.T("Riduci e ripristina le finestre","Minimize and restore windows"),"sys:desktop"); Add(L.T("App precedente (Alt+Tab)","Previous app (Alt+Tab)"),"sys:previous");
                Add(L.T("Nessuna azione","No action"),"");
            }
            string id=s.Target;
            int selected=-1;
            for(int i=0;i<choices.Items.Count;i++) if(((Option)choices.Items[i]).Id==id) selected=i;
            string[] initial=AppCatalog.Names(id);
            if(initial.Length>0) {
                pickedTarget=id;
                string kind=id.Substring(0,id.LastIndexOf(':')+1);
                selected=choices.Items.IndexOf(choices.Items.Cast<Option>().FirstOrDefault(x=>x.Id==kind));
            }
            if(selected==-1 && !dial && id.StartsWith("key:"))
                selected=choices.Items.IndexOf(choices.Items.Cast<Option>().First(x=>x.Id=="key:"));
            if(selected==-1) { Add(s.Name+"   ·   "+id,id); selected=choices.Items.Count-1; }
            return selected;
        }
        void FillLights(Profile p,int slot,int pos,Binding s){
            if(dial) lights.Items.AddRange(new[]{L.T("Stile globale","Global style"),L.T("Barra di volume","Volume bar"),L.T("Punto singolo","Single dot"),L.T("Spento","Off")});
            else {
                lights.Items.AddRange(new[]{L.T("Automatico   ·   segue l’azione mute","Automatic   ·   follow mute action"),L.T("Spento, anche negli effetti","Off, even during effects")});
                for(int i=0;i<9;i++) lights.Items.Add("Mute "+(i==8?"fader":(i+1).ToString())+"   ·   "+L.Label(p.Slots[slot/33*33+i]));
                lights.Items.AddRange(new[]{L.T("Mute microfono predefinito","Default microphone mute"),L.T("Mute uscita predefinita","Default output mute")});
            }
            lights.SelectedIndex=dial?s.Ring:s.Lamp;
            lights.Enabled=pos<8 || pos>=17;
        }
    }
}
