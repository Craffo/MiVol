using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        void OpenInputs() {
            if(inDialog)return;
            bool primary;
            inDialog=true;ResetInput();
            try {
                using(var window=new InputWindow(this)) {
                    window.ShowDialog(this);primary=window.Primary;
                }
            } finally {inDialog=false;ResetInput();UpdateLevels();Invalidate();}
            if(primary)OpenLayout();
        }
        sealed class InputWindow:ToolWindow {
            readonly Label[] titles=new Label[4],states=new Label[4],badges=new Label[4];
            readonly Button[] edit=new Button[4],remove=new Button[4];
            readonly Label note;
            internal bool Primary;
            internal InputWindow(Desk owner):base(owner,790,550,450) {
                Text="MiVol   /   "+L.T("Controller MIDI","MIDI controllers");
                LineOfText(L.T("Controller MIDI","MIDI controllers"),26,14,500,40,Ink,2);
                LineOfText("F4    /    MULTI MIDI",602,21,161,29,Mint,1).TextAlign=ContentAlignment.MiddleRight;
                LineOfText(L.T("Fino a quattro ingressi indipendenti. Le azioni sono sospese durante la configurazione.",
                    "Up to four independent inputs. Actions are paused while configuring devices."),26,59,736,32,Dim);
                for(int i=0;i<4;i++) {
                    int slot=i,y=107+85*i;
                    badges[i]=LineOfText("IN 0"+(i+1),26,y,75,64,Mint,1);
                    badges[i].BackColor=Panel;badges[i].TextAlign=ContentAlignment.MiddleCenter;
                    titles[i]=LineOfText("",118,y,347,31,Ink);
                    states[i]=LineOfText("",118,y+30,355,30,Dim,1);
                    edit[i]=ActionButton("",475,y+13,154,delegate{ConfigureSlot(slot);});
                    if(i==0)LineOfText(L.T("Principale","Primary"),640,y+12,122,38,Dim,1).TextAlign=ContentAlignment.MiddleCenter;
                    else remove[i]=ActionButton(L.T("Rimuovi","Remove"),641,y+13,122,delegate{Remove(slot);});
                }
                note=LineOfText("",26,457,558,72,Dim,1);
                ActionButton(L.T("Chiudi","Close"),609,474,154,Close,true);
                pulse.Tick+=delegate{RefreshState();};RefreshState();pulse.Start();
            }
            void RefreshState() {
                for(int i=0;i<4;i++) {
                    var layout=i==0?desk.profile.Layout:desk.profile.Additional[i-1];
                    var input=i==0?desk.midi:desk.extras[i-1]==null?null:desk.extras[i-1].Midi;
                    bool empty=i>0 && layout==null;
                    bool online=!empty && input!=null && input.Online;
                    string name=i==0?desk.profile.CurrentPort:empty?"":layout.Port;
                    titles[i].Text=empty?L.T("Ingresso libero","Available input"):online?input.Status:
                        name!=""?name:i==0 && !desk.profile.Custom?"X-TOUCH MINI   /   Auto":L.T("Seleziona porta","Select port");
                    badges[i].ForeColor=empty?Faint:online?Mint:Amber;
                    states[i].Text=empty?L.T("Layout, libreria e MIDI Learn","Layout, library and MIDI Learn"):
                        (online?"Online":input==null?"Offline":input.Status)+"   ·   "+
                        (i==0 && !desk.profile.Custom?"A + B":layout.Items.Count+L.T(" controlli"," controls"));
                    edit[i].Text=i==0?"Layout   F3":empty?L.T("+  Aggiungi","+  Add"):L.T("Configura","Configure");
                    edit[i].ForeColor=empty?Mint:Ink;
                    if(i>0)remove[i].Visible=!empty;
                }
                note.Text=desk.monitor?L.T("Prova MIDI attiva per tutti gli ingressi. Chiudi e premi F2 per verificare i segnali, poi scegli Termina prova.",
                    "All inputs in MIDI test. Close and press F2 to check signals, then select End test."):
                    L.T("Usa una porta diversa per ogni ingresso. Il salvataggio attiva Prova MIDI per tutti i controller.",
                    "Use a different port for each input. Saving starts MIDI test for all controllers.");
            }
            void ConfigureSlot(int i) {
                if(i==0){Primary=true;Close();return;}
                int slot=i-1;
                var input=desk.Extra(slot);
                pulse.Stop();
                try {
                    using(desk.layoutEditor=new LayoutWindow(desk,slot)) {
                        if(desk.layoutEditor.ShowDialog(this)==DialogResult.OK)desk.SetMonitor(true);
                    }
                } finally {
                    desk.layoutEditor=null;
                    input.Bind(desk.profile.Additional[slot],false);
                    RefreshState();pulse.Start();
                }
            }
            void Remove(int i) {
                if(MessageBox.Show(this,L.T("Rimuovere il layout e tutte le assegnazioni di questo ingresso?",
                    "Remove this input's layout and all its mappings?"),"IN 0"+(i+1),MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                try {desk.profile.SaveAdditional(i-1,null);}
                catch(Exception e){MessageBox.Show(this,e.Message,"MiVol");return;}
                desk.Extra(i-1).Bind(null,false);desk.SetMonitor(true);RefreshState();
            }
        }
    }
}
