using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        // Draw only cached mixer data. The audio and MIDI paths never depend on a paint.
        struct Readout {
            public float Level,Position;
            public bool Visible,Muted,Hot,Follow,Pickup;
            public Color Accent;
            public string Name,Detail;
        }
        Readout ReadChannel(int index,int ordinal,bool fader) {
            var b=profile.At(Absolute(index));var level=levels[index];
            var input=incoming[Absolute(index)];
            bool follow=input.HasValue&&(monitor||level==null||waiting[Absolute(index)]);
            var result=new Readout{
                Muted=level!=null&&level.Muted,Hot=(flash==index||drag==index)&&!editing,
                Follow=follow,Pickup=follow&&level!=null&&!monitor,Visible=follow||level!=null,
                Name=L.Label(b),Detail="",Accent=StudioPanel.TargetTint(b.Target,ordinal)
            };
            result.Position=follow?input.Value:level!=null?level.Value:0;
            result.Level=level!=null?level.Value:result.Position;
            if(result.Name=="")result.Name=b.Target==""?L.T("Assegna","Assign"):b.Target;
            if(!result.Visible)result.Accent=ScreenOff;
            if(!result.Visible)result.Detail=b.Target==""?L.T("Configura","Set up"):L.T("In attesa","Waiting");
            else if(result.Pickup)
                result.Detail=(fader?"Fader ":"MIDI ")+Pct(result.Position)+(result.Position<result.Level?" ↑":" ↓");
            else if(follow)
                result.Detail=level==null?"MIDI":"Win  "+Pct(result.Level);
            else if(b.Target=="master"&&audio.FixedVolume)result.Detail=L.T("Uscita fissa","Fixed output");
            return result;
        }
        void Glass(Rectangle r) {
            Box(r.Left-2,r.Top+1,r.Width+4,r.Height+1,14,White(178));
            Relief(Rectangle.Inflate(r,2,0),14,C(0x282c32),C(0x14181d),C(0x121519),75);
            Outline(Rectangle.Inflate(r,1,-1),13,White(18));
        }
        void NumberDisplay(Rectangle area,Readout v,bool large,bool separator,bool highlight) {
            int w=area.Width,h=area.Height;
            float mid=MidX(area),cy=MidY(area);
            bool details=v.Detail!="";
            Color num=v.Hot?Carbon:v.Accent,caption=v.Hot?Carbon:Ice;
            var inner=Rectangle.Inflate(area,-3,-5);
            if(v.Hot)Relief(inner,9,ControlPaint.Light(v.Accent,.3f),v.Accent,Color.Transparent,61);
            else if(highlight)Box(inner.Left,inner.Top,inner.Width,inner.Height,9,White(16));
            if(separator&&!v.Hot)Line(White(41),1,area.Left,area.Y+h*.17f,area.Left,area.Bottom-h*.17f);
            int size=large?44:38;
            if(h<100)size=Math.Max(18,(int)(h*.36f));
            int title=large?19:16;
            if(h<90)title=h<60?12:14;
            if(details)size=(int)(size*.88f);
            if(h<70) {
                Type(v.Name,area.Left+4,cy-h*.23f,w-8,title,caption);
                string compact=!v.Visible?"—":v.Pickup?Pct(v.Position)+" → "+Pct(v.Level):
                    v.Follow?"MIDI "+Pct(v.Position):Pct(v.Level);
                Type(compact,area.Left+5,cy+h*.20f,w-10,size,num);
            } else {
                float ty=cy-h*(details?.295f:.205f),ny=cy+h*(details?.02f:.169f);
                Type(v.Name,area.Left+6,ty,w-12,title,caption);
                string value=!v.Visible?"—":Math.Round(100*(v.Follow&&!v.Pickup?v.Position:v.Level)).ToString();
                if(v.Visible) {
                    int small=(int)(size*.48f);
                    float valueWidth=g.MeasureString(value,Face(size,"bold"),1000,StringFormat.GenericTypographic).Width;
                    float unitWidth=g.MeasureString("%",Face(small,"bold"),1000,StringFormat.GenericTypographic).Width;
                    float x=mid-(valueWidth+unitWidth+3)/2;
                    using(var brush=new SolidBrush(num)){
                        g.DrawString(value,Face(size,"bold"),brush,x,ny-size*.665f,StringFormat.GenericTypographic);
                        g.DrawString("%",Face(small,"bold"),brush,x+valueWidth+3,ny+size*.343f-small,StringFormat.GenericTypographic);
                    }
                } else Type("—",area.X,ny,w,size,num);
                if(details)Type(v.Detail,area.X+4,cy+h*.302f,w-8,large?13:12,v.Hot?Carbon:C(0xd2dce6),"mono");
            }
            if(v.Muted && h>60){
                float y=area.Bottom-10;
                Color ink=v.Hot?Carbon:v.Accent;
                for(int j=-3;j<=3;j++)Line(ink,1.9f,mid+5*j-1.6f,y+2,mid+5*j+1.6f,y-2);
            }
        }
        bool MiniKeyMuted(Binding binding){
            string target=binding.Target;
            if(target.StartsWith("channel:")){
                int n=target.Length>8?target[8]-'0':-1;
                return n>=0 && n<9 && levels[n]!=null && levels[n].Muted;
            }
            if(!target.StartsWith("mute:"))return false;
            target=target.Substring(5);
            for(int i=0;i<9;i++)
                if(profile.Slots[layer*33+i].Target==target && levels[i]!=null)return levels[i].Muted;
            return false;
        }
        void MixerMini() {
            Glass(new Rectangle(30,GlassTop,1096,GlassHeight));
            for(int i=0;i<=8;i++){
                var r=MixerRect(i);
                bool master=i==8;
                var v=ReadChannel(i,i+1,master);
                var area=new Rectangle(r.Left-5,GlassTop,master?125:121,GlassHeight);
                if(i==7)area.Width+=8;
                NumberDisplay(area,v,false,i>0,hover==i||editing);
                if(master){
                    Divide(994,211,582);
                    Type("MASTER",r.Left,215,r.Width,13,Engraved,"mono");
                    Track(MasterRail,v.Position,v.Level,v.Accent,v.Muted,v.Follow&&levels[i]!=null);
                    TransparentKey(MixerRect(99),"",v.Muted,"",hover==99||flash==99,true);
                } else {
                    int button=i+9;
                    var press=profile.Slots[layer*33+button];
                    float cx=MidX(r);
                    Dial(cx,MiniDialY,MiniDialRadius,v.Position,v.Accent,v.Muted,v.Pickup?(float?)v.Level:null);
                    bool linked=press.Target=="channel:"+i;
                    string custom=linked?"":L.Label(press);
                    if(!linked&&String.IsNullOrEmpty(custom))custom=L.T("Assegna","Assign");
                    TransparentKey(MixerRect(button),(i+1).ToString("00"),MiniKeyMuted(press),custom,
                        hover==button||flash==button,true);
                }
            }
            Groove(32,982,388);
            for(int i=0;i<16;i++){
                int pad=17+i;
                var binding=profile.Slots[layer*33+pad];
                ActionKey(MixerRect(pad),binding,i+1,MiniKeyMuted(binding),flash==pad,hover==pad||editing);
            }
        }
        // Grid positions need not be in visual order. Merge only contiguous
        // displays of equal height. Empty columns always remain empty.
        int Neighbour(int index,int side) {
            var cell=grid.Cells[index];
            for(int j=grid.Starts[page];j<grid.Starts[page+1];j++){
                var other=grid.Cells[j];
                if(other.Y!=cell.Y || other.Height!=cell.Height || !profile.Dial(j))continue;
                if(side<0?other.Right+12==cell.Left:cell.Right+12==other.Left)return j;
            }
            return -1;
        }
        void MixerBoard() {
            int first=grid.Starts[page],last=grid.Starts[page+1];
            for(int i=first;i<last;i++) {
                if(!profile.Dial(i)||Neighbour(i,-1)>=0)continue;
                var r=ActualBounds(i+200);int n=i,right;
                while((right=Neighbour(n,1))>=0)n=right;
                Glass(new Rectangle(r.X, r.Y,ActualBounds(n+200).Right-r.Left,MixerHeaderHeight(r)));
            }
            for(int i=first;i<last;i++) {
                int id=i+200;var r=ActualBounds(id);var c=profile.Layout.Items[i];
                bool over=hover==id,hot=flash==i;
                var level=levels[i];
                if(!c.Continuous){
                    var pad=r;pad.Inflate(-1,-3);
                    ActionKey(pad,c.Map,c.Number,level!=null&&level.Muted,hot,over||editing);
                } else {
                    bool left=Neighbour(i,-1)>=0,right=Neighbour(i,1)>=0;
                    bool fader=c.Kind=="Fader";
                    var v=ReadChannel(i,c.Number,fader);
                    int head=MixerHeaderHeight(r),bottom=MixerMuteHeight(r);
                    var glass=Rectangle.FromLTRB(left?r.X-6:r.X,r.Y,right?r.Right+6:r.Right,r.Y+head);
                    NumberDisplay(glass,v,r.Width>155&&head>=100,left,over||editing);
                    if(left)Divide(r.X-6,r.Top+head+16,r.Bottom-3);
                    var travel=BoardRail(i);
                    if(fader)Track(travel,v.Position,v.Level,v.Accent,v.Muted,v.Follow&&level!=null);
                    else {
                        float available=r.Height-head-bottom;
                        float cy=r.Top+head+available*.5f;
                        float radius=Math.Max(14,Math.Min(57,Math.Min(available*.415f,r.Width*.42f)));
                        Dial(MidX(r),cy,radius,v.Position,v.Accent,v.Muted,v.Pickup?(float?)v.Level:null);
                    }
                    var mute=MixerMute(r);
                    TransparentKey(mute,c.Number.ToString("00"),v.Muted,"",over,false);
                }
                if(editing||over)Outline(Rectangle.Inflate(r,2,2),11,editing?C(0x637b93):Shade(52));
            }
        }
    }
}
