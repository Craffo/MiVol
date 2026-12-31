using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        LayoutGrid grid;
        int page;
        int[] pageOrder;
        int[] Order {get{return pageOrder??order;}}
        int Absolute(int local) {return profile.Custom?local:layer*33+local;}
        Rectangle ActualBounds(int id) {return id<200?BoundsOf(id):Contrast?grid.Cells[id-200]:MixerBoardRect(grid.Cells[id-200]);}

        void LoadSurface() {
            int n=profile.Custom?profile.Layout.Items.Count:66;
            levels=new Level[profile.Custom?n:9];
            pickups=new Pickup[n]; incoming=new float?[n];waiting=new bool[n];
            drag=focusId=flash=hover=-1; Capture=false; layer=page=0;editing=false;
            grid=profile.Custom?new LayoutGrid(profile.Layout):null;
            pageOrder=null;
            ResetInput();
            if(profile.Custom) {
                mackie=standard=preferMC=false;
                if(ledActive)SyncLights();
                ShowPage(0);
            }
        }
        void ShowPage(int next) {
            if(grid==null || next<0 || next>=grid.Pages || (page==next && pageOrder!=null))return;
            page=next;drag=focusId=hover=-1;Capture=false;
            var ids=new List<int>{115,105,112,104,101};
            for(int i=grid.Starts[page];i<grid.Starts[page+1];i++)ids.Add(200+i);
            if(page>0)ids.Add(113);
            if(page+1<grid.Pages)ids.Add(114);
            ids.AddRange(new[]{109,110,111,108});
            pageOrder=ids.ToArray();
            RefreshBoard();Invalidate();
            if(IsHandleCreated)AccessibilityNotifyClients(AccessibleEvents.Reorder,-1);
        }
        void RefreshBoard() {
            if(!Visible)return;
            for(int i=grid.Starts[page];i<grid.Starts[page+1];i++) {
                string id=profile.At(i).Target;
                Level old=levels[i];
                Level now=levels[i]=id==""?null:profile.Dial(i)?audio.Read(id):
                    id.StartsWith("mute:")?audio.Read(id.Substring(5)):null;
                if((old==null)!=(now==null) || (old!=null && now!=null &&
                    (old.Muted!=now.Muted || old.Value!=now.Value)))Invalidate();
            }
        }
        void PressBoard(int i,PointF p,MouseButtons button) {
            var r=ActualBounds(200+i);
            if(editing || button==MouseButtons.Right || !profile.Dial(i) || profile.At(i).Target=="" || p.Y<r.Top+(Contrast?42:MixerHeaderHeight(r))) {
                Edit(i);return;
            }
            if(monitor || button!=MouseButtons.Left)return;
            if(levels[i]==null){Edit(i);return;}
            if(p.Y>=r.Bottom-(Contrast?34:MixerMuteHeight(r))){
                if(Contrast||MixerMute(r).Contains(Point.Truncate(p)))Toggle(profile.At(i).Target,i);
                return;
            }
            if(profile.Layout.Items[i].Kind=="Fader" && (p.Y>BoardRail(i).Bottom+18 || p.Y<BoardRail(i).Top-18 || Math.Abs(p.X-r.Left-r.Width/2)>48))return;
            drag=i;initial=levels[i].Value;y0=p.Y;moved=false;Capture=true;
        }
        void DragBoard(int i,float y) {
            float value=profile.Layout.Items[i].Kind=="Fader"?RailValue(BoardRail(i),y):initial+(y0-y)/175;
            Apply(profile.At(i).Target,Math.Max(0,Math.Min(1,value)),null,i);
        }
        void BoardFooter() {
            if(grid.Pages==1) {
                TextAt(monitor?L.T("Prova MIDI   ·   Azioni sospese","MIDI test   ·   Actions paused"):
                    L.T("F3   ·   Disposizione e MIDI Learn","F3   ·   Layout and MIDI Learn"),704,633,416,14,monitor?Amber:Dim,"bold");
                return;
            }
            TextAt(L.T("Pagina","Page")+"  "+(page+1)+" / "+grid.Pages,706,633,218,14,Dim,"bold");
            for(int id=113;id<=114;id++) {
                var r=BoundsOf(id);
                bool on=id==113?page>0:page+1<grid.Pages;
                Box(r.X,r.Y,r.Width,r.Height,8,hover==id?Edge:Panel,Edge);
                TextAt(id==113?"←":"→",r.X,633,r.Width,19,on?Mint:Faint,"bold");
            }
        }
        void DrawBoard() {
            for(int i=grid.Starts[page];i<grid.Starts[page+1];i++) {
                var item=profile.Layout.Items[i];
                var r=grid.Cells[i];
                var level=levels[i];
                int x=r.X,y=r.Y,w=r.Width,h=r.Height,cx=x+w/2;
                bool hot=flash==i || drag==i || hover==200+i;
                bool signal=incoming[i].HasValue && (monitor || level==null || waiting[i]);
                bool muted=level!=null && level.Muted;
                Color tag=Tint[(i*2)%Tint.Length];
                Color accent=signal?C(0x75d4ff):muted?Red:level==null?Faint:tag;
                Box(x,y,w,h,12,hot?C(0x242c34):Panel,hot?tag:Edge);
                string address=item.Map.Input==""?"+ MIDI":item.Map.Input;
                string name=profile.LabelAt(i);
                if(!item.Continuous) {
                    int mid=y+h/2;
                    Dot(x+18,mid,4,muted?Red:hot || item.Map.Target!=""?Mint:Faint);
                    TextAt(name,x+26,mid-10,w-34,15,Ink,"bold",w>=170);
                    TextAt(address,x+26,mid+11,w-34,12,hot?Mint:Dim,"mono",w>=170);
                    continue;
                }
                TextAt(address,x+4,y+15,w-8,12,signal?accent:tag,"mono");
                TextAt(name,x+5,y+35,w-10,16,Ink,"bold");
                float val=signal?incoming[i].Value:level==null?0:level.Value;
                string amount=level==null && !signal?"—":Math.Round(val*100)+"%";
                if(item.Kind=="Fader") {
                    int bottom=r.Bottom-74,span=h-134;
                    for(int t=0;t<=10;t++) {
                        float tick=bottom-t*span/10f;
                        Line(t%5==0?Dim:C(0x57616d),1,cx-36,tick,cx-(t%5==0?19:27),tick);
                        Line(t%5==0?Dim:C(0x57616d),1,cx+36,tick,cx+(t%5==0?19:27),tick);
                    }
                    float thumb=bottom-val*span;
                    Box(cx-5,y+54,10,span+12,5,Bg);
                    Line(accent,4,cx,thumb,cx,bottom);
                    if(signal && level!=null) {
                        float target=bottom-level.Value*span;
                        Line(Amber,3,cx-38,target,cx-17,target);
                    }
                    Box(cx-21,thumb-9,42,18,5,accent);
                    Line(Bg,2,cx-14,thumb,cx+14,thumb);
                    TextAt(amount,x,r.Bottom-51,w,20,accent,"bold");
                } else {
                    int cy=y+46+(h-78)/2,rad=Math.Min(56,Math.Min(w/2-9,(h-86)/2));
                    Ring(cx,cy,rad,Edge,270,5);
                    Ring(cx,cy,rad,accent,270*val,5);
                    TextAt(amount,x,cy,w,rad<30?14:19,accent,"bold");
                }
                int bw=Math.Min(134,w-18);
                Box(cx-bw/2,r.Bottom-34,bw,27,6,muted?C(0x482d34):C(0x282e37));
                string caption=item.Map.Target==""?L.T("Configura","Set up"):level==null?L.T("In attesa","Waiting"):
                    signal?(monitor?"Win ":val<level.Value?"↑ ":"↓ ")+Math.Round(level.Value*100)+"%":muted?L.T("Muto","Muted"):"Mute";
                TextAt(caption,x+6,r.Bottom-21,w-12,13,muted?Red:Dim,"bold");
            }
        }
    }
}
