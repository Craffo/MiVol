using System;
using System.Drawing;

namespace MiVol {
    partial class Desk {
        static readonly Rectangle StripWindow=new Rectangle(32,603,460,36);
        // Messages, pickup and level updates all occupy this one display.
        // Never elide the control code or the numeric value to fit a long name.
        void StripText(string tag,string message,Color tint,Level level=null) {
            var r=StripWindow;
            float y=MidY(r),x=r.Left+113;
            Type(tag,r.Left+5,y,89,14,tint,"mono");
            Line(White(56),1,r.Left+98,y-9,r.Left+98,y+9);
            float width=r.Right-x-14;
            if(level!=null) {
                width-=160;
                int start=r.Right-163;
                if(level.Muted)Speaker(start+76,y,16,tint,true);
                else {
                    int units=(int)Math.Round(level.Value*24);
                    using(var on=new SolidBrush(tint))
                    using(var off=new SolidBrush(White(43)))
                        for(int i=0;i<24;i++)g.FillRectangle(i<units?on:off,start+i*4,y-4,2.7f,8);
                }
                Type(level.Muted?L.T("Muto","Mute"):Pct(level.Value),r.Right-62,y,54,16,tint,"bold");
            }
            Type(message,x,y,width,15,Ice,"bold",false,12);
        }
        bool NeedsPickup(int i) {
            int k=Absolute(i);
            return levels[i]!=null && incoming[k].HasValue && waiting[k];
        }
        string StripCode(int i){
            if(profile.Custom) {
                var item=profile.Layout.Items[i];
                return (item.Kind=="Knob"?"ENC":item.Kind=="Button"?L.T("TASTO","KEY"):"FADER")+" "+item.Number.ToString("00");
            }
            string control=i==8?"MASTER":i<8?"CH "+(i+1).ToString("00"):i<17?"P "+(i-8).ToString("00"):
                L.T("T ","K ")+(i-16).ToString("00");
            return (layer==0?"A":"B")+" / "+control;
        }
        void StripChannel(int i,bool pickup) {
            var map=profile.At(Absolute(i));
            var level=i<levels.Length?levels[i]:null;
            var tint=StudioPanel.TargetTint(map.Target,profile.Custom?profile.Layout.Items[i].Number:i+1);
            string caption=L.Label(map);
            if(String.IsNullOrEmpty(caption))caption=L.T("Da assegnare","Unassigned");
            if(pickup) {
                bool up=incoming[Absolute(i)].Value<level.Value;
                string direction=up?L.T("Sali al ","Move up to "):L.T("Scendi al ","Move down to ");
                string action=direction+Pct(level.Value)+L.T(" per l’aggancio"," for pickup");
                if(caption.Length>14)caption=caption.Substring(0,13)+"…";
                StripText(StripCode(i),caption+"   /   "+action,tint);
            } else StripText(StripCode(i),caption,tint,level);
        }
        void StatusGlass() {
            var r=StripWindow;
            Box(r.Left-2,r.Top,r.Width+4,r.Height+2,9,White(176));
            Relief(Rectangle.Inflate(r,1,0),8,C(0x2a2f34),C(0x15191e),C(0x121519),75);
            Outline(Rectangle.Inflate(r,0,-1),7,White(15));
            // Current actions and engine errors must remain visible even if the pointer
            // stays on the button that started them.
            if(connecting||linkFailed){
                string info=connecting?MonitorCaption:notice!=""?notice:L.T("Scollegato   /   Premi Ricollega","Offline   /   Press Reconnect");
                StripText(L.T("MOTORE","ENGINE"),info,AmberLed);return;
            }
            if(notice!="" && !notice.StartsWith("Pickup",StringComparison.Ordinal)){
                StripText(monitor?"TEST":"MiVol",notice,monitor?AmberLed:Ice);return;
            }
            int active=drag>=0?drag:flash;
            int first=profile.Custom?grid.Starts[page]:0;
            int end=profile.Custom?grid.Starts[page+1]:9;
            if(!editing && !monitor && midi.Online && active>=first && active<(profile.Custom?end:33)){
                StripChannel(active,active<end&&NeedsPickup(active));return;
            }
            int tool=focusId>=0?focusId:hover;
            if(tool>=101 && tool<200){
                string key=tool==109?"F1":tool==110?"F2":tool==112?"F3":tool==115?"F4":tool==101?"Ctrl + ,":
                    tool==102?"Ctrl + 1":tool==103?"Ctrl + 2":tool==113?"PgUp":tool==114?"PgDn":"MiVol";
                string caption=tool==109?L.T("Guida","Guide"):tool==110?L.T("Diagnostica","Diagnostics"):
                    tool==112?L.T("Disposizione e MIDI Learn","Layout and MIDI Learn"):
                    tool==115 && midi.Online&&!String.IsNullOrWhiteSpace(midi.Status)&&midi.Status.Length>25?midi.Status:
                    tool==115?L.T("Seleziona gli ingressi MIDI","Select MIDI inputs"):ItemName(tool);
                StripText(key,caption,ScreenOff);return;
            }
            if(focusId>=0){StripText("MiVol",ItemName(focusId),Ice);return;}
            if(editing){
                StripText(L.T("MAPPA","MAP"),hover>=0?ItemName(hover):
                    L.T("Scegli un comando da modificare","Select a control to edit"),BlueLed);return;
            }
            if(!midi.Online){
                StripText("OFFLINE",L.T("Scegli un ingresso MIDI con F4","Choose a MIDI input with F4"),AmberLed);return;
            }
            if(monitor){
                StripText("MIDI TEST",L.T("Azioni sospese","Actions paused"),AmberLed);return;
            }
            for(int i=first;i<end;i++)if(NeedsPickup(i)){StripChannel(i,true);return;}
            if(hover>=0){StripText("MiVol",ItemName(hover),Ice);return;}
            StripText("MIDI IN",L.T("In ascolto","Listening"),GreenLed);
        }
    }
}
