using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    // All coordinates passed to Draw and returned from Cell are in canvas pixels.
    // LayoutGrid reserves 12 logical pixels at the end of each slot for the mixer.
    internal static class StudioPanel {
        static float Scale(Rectangle bounds) {
            return Math.Max(.25f,Math.Min(bounds.Width/802f,bounds.Height/500f));
        }

        internal static Rectangle Field(Rectangle bounds) {
            int pad=(int)Math.Round(10*Scale(bounds));
            bounds.Inflate(-pad,-pad);
            return bounds;
        }

        internal static Rectangle Cell(Rectangle bounds,Rectangle logical) {
            Rectangle field=Field(bounds);
            int gap=Math.Max(1,(int)Math.Round(3*Scale(bounds)));
            return Rectangle.FromLTRB(
                field.X+(logical.Left-32)*field.Width/1104+gap,
                field.Y+(logical.Top-154)*field.Height/440+gap,
                field.X+(logical.Right+12-32)*field.Width/1104-gap,
                field.Y+(logical.Bottom+12-154)*field.Height/440-gap);
        }

        internal static void Draw(Graphics g,Rectangle bounds,ControlLayout draft,LayoutGrid grid,
            int page,int phase,int selected,bool listening,bool conflict,int[] values,bool[] tested,
            int active,Rectangle drop,bool dropOK) {
            if(bounds.Width<20 || bounds.Height<20)return;
            GraphicsState old=g.Save();
            try {
                g.SetClip(bounds,CombineMode.Intersect);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var painter=new Painter(g,bounds)) {
                    painter.Background(phase==0);
                    if(phase==0 && draft.Items.Count==0)painter.Spaces(draft,grid,0,0);
                    else if(grid!=null && page>=0 && page<grid.Pages) {
                        int start=grid.Starts[page],end=grid.Starts[page+1];
                        if(phase==0 && StudioGrid.IsFree(draft))painter.Spaces(draft,grid,start,end);
                        if(phase!=0)painter.Glass(draft,grid,start,end);
                        for(int i=start;i<end;i++) {
                            var r=Cell(bounds,grid.Cells[i]);
                            if(r.Width<9 || r.Height<9 || !g.IsVisible(Rectangle.Inflate(r,10,10)))continue;
                            int value=values!=null && i<values.Length?values[i]:-1;
                            bool seen=tested!=null && i<tested.Length && tested[i];
                            painter.Control(r,draft.Items[i],phase,i==selected,listening,conflict,
                                Math.Min(100,value),seen,i==active);
                        }
                    }
                    if(!drop.IsEmpty)painter.Drop(drop,dropOK);
                }
            } finally {g.Restore(old);}
        }

        static Color C(int rgb) {return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
        static readonly Color Ink=C(0x191d22),Paper=C(0xf1f4f7),Muted=C(0x4c5661),
            Faint=C(0xbac2cc),Blue=C(0x305ba7),Mint=C(0x99edc7),Amber=C(0xffbf6a),Error=C(0xff9984);

        static readonly int[] Colors={0xffab76,0xb5ef7e,0xbfa1ff,0x6fd7ff,0x81eac1,0xffc36a,0x8cabff};
        static Color Tint(LayoutItem item) {
            return TargetTint(item.Map.Target,item.Number);
        }
        internal static Color TargetTint(string name,int number) {
            string target=name.ToLowerInvariant();
            switch(target) {
                case "mic":case "mute:mic":return C(0xff97ab);
                case "master":case "mute:master":case "softmaster":return C(0xffc36a);
                case "app:spotify":case "key:mediaplaypause":return C(0xbfa1ff);
                case "app:discord":return C(0x6fd7ff);
                case "app:emby.client.winui":case "app:vlc":return C(0xffab76);
                case "app:game":case "app:steamwebhelper":return C(0x81eac1);
                case "app:chrome":case "app:brave":case "app:msedge":return C(0xb5ef7e);
                case "focus":return C(0xf4e187);
                case "system":return C(0x8cabff);
                case "":return Faint;
            }
            return C(Colors[number%Colors.Length]);
        }

        static string Address(string[] parts) {
            if(parts.Length!=3)return "—";
            if(parts[0]=="Pitch")return "Pitch";
            return (parts[0]=="Note"?L.T("Nota","Note"):parts[0])+" "+parts[2];
        }

        sealed class Painter:IDisposable {
            readonly Graphics g;
            readonly Rectangle bounds;
            readonly float scale;
            readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
            internal Painter(Graphics canvas,Rectangle frame) {
                g=canvas;bounds=frame;scale=Scale(frame);
            }
            public void Dispose() {foreach(Font f in fonts.Values)f.Dispose();}
            int P(int n) {return Math.Max(1,(int)Math.Round(scale*n));}

            static GraphicsPath Round(Rectangle r,int radius) {
                var path=new GraphicsPath();
                int d=Math.Min(Math.Min(r.Width,r.Height),radius*2);
                if(d<2){path.AddRectangle(r);return path;}
                path.AddArc(r.Left,r.Top,d,d,180,90);
                path.AddArc(r.Right-d,r.Top,d,d,270,90);
                path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
                path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
                path.CloseFigure();return path;
            }
            void Box(Rectangle r,int radius,Color top,Color bottom,Color edge) {
                if(r.Width<1 || r.Height<1)return;
                using(var shape=Round(r,P(radius))) {
                    if(top==bottom) {
                        using(var b=new SolidBrush(top))g.FillPath(b,shape);
                    } else {
                        using(var b=new LinearGradientBrush(r,top,bottom,LinearGradientMode.Vertical))g.FillPath(b,shape);
                    }
                    if(edge.A!=0)using(var pen=new Pen(edge))g.DrawPath(pen,shape);
                }
            }
            void Fill(Rectangle r,int radius,Color color) {Box(r,radius,color,color,Color.Transparent);}
            void Outline(Rectangle r,int radius,Color color,float width,bool dashed=false) {
                if(r.Width<1 || r.Height<1)return;
                using(var path=Round(r,P(radius)))
                using(var pen=new Pen(color,Math.Max(1,width*scale))) {
                    if(dashed)pen.DashStyle=DashStyle.Dash;
                    g.DrawPath(pen,path);
                }
            }
            // The font cache lives only for this paint. No handles survive dialog disposal.
            void Label(Rectangle r,string text,int size,Color color,bool mono=false,bool left=false) {
                if(r.Width<4 || r.Height<5 || String.IsNullOrEmpty(text))return;
                int px=Math.Max(7,Math.Min(P(size),r.Height*4/5));
                int id=mono?-px:px;
                Font font;
                if(!fonts.TryGetValue(id,out font)) {
                    font=new Font(mono?"Consolas":"Segoe UI Semibold",px,mono?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                    fonts.Add(id,font);
                }
                var flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|
                    TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping;
                if(!left)flags|=TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(g,text,font,r,color,flags);
            }

            internal void Background(bool dots) {
                Rectangle shell=bounds;shell.Width-=2;shell.Height-=2;shell.X++;
                Rectangle lip=shell;lip.Y++;
                Fill(lip,17,Color.FromArgb(175,Color.White));
                Box(shell,17,C(0xc3c8ce),C(0xcbd0d5),Color.FromArgb(64,Ink));
                if(!dots)return;
                // Tile one dot instead of issuing thousands of draw calls during a drag.
                int step=P(12);
                using(var tile=new Bitmap(step,step)) {
                    using(var dot=Graphics.FromImage(tile))
                    using(var brush=new SolidBrush(Color.FromArgb(40,Muted))) {
                        dot.SmoothingMode=SmoothingMode.AntiAlias;
                        dot.FillEllipse(brush,P(5),P(5),P(2),P(2));
                    }
                    using(var brush=new TextureBrush(tile))
                    using(var clip=Round(Rectangle.Inflate(shell,-1,-1),P(17)))g.FillPath(brush,clip);
                }
            }

            internal void Spaces(ControlLayout draft,LayoutGrid grid,int start,int end) {
                int n=draft.Columns;
                for(int y=0;y<StudioGrid.Units;y+=2)for(int x=0;x<n;x++) {
                    int x1=1104*x/n,x2=1104*(x+1)/n;
                    var slot=new Rectangle(32+x1,154+y*44,x2-x1-12,76);
                    bool taken=false;
                    for(int j=start;j<end;j++)if(slot.IntersectsWith(grid.Cells[j])){taken=true;break;}
                    if(taken)continue;
                    Rectangle r=Cell(bounds,slot);r.Inflate(-P(2),-P(2));
                    Outline(r,10,Color.FromArgb(95,Muted),1,true);
                    int cx=r.X+r.Width/2,cy=r.Y+r.Height/2;
                    using(var pen=new Pen(Color.FromArgb(165,Muted),Math.Max(1,1.5f*scale))) {
                        g.DrawLine(pen,cx-P(8),cy,cx+P(8),cy);
                        g.DrawLine(pen,cx,cy-P(8),cx,cy+P(8));
                    }
                }
            }

            internal void Drop(Rectangle r,bool ok) {
                Color color=ok?Blue:C(0xae4336);
                Fill(r,11,Color.FromArgb(52,color));
                Outline(r,11,color,2,true);
            }

            int GlassHeight(Rectangle r,bool knob) {
                return Math.Min(P(knob?68:95),r.Height*(knob?39:31)/100);
            }
            // Build each continuous glass strip before drawing the controls. Adjacent
            // channels may have been swapped, so input order is not positional order.
            internal void Glass(ControlLayout d,LayoutGrid grid,int start,int end) {
                for(int pass=0;pass<2;pass++)for(int i=start;i<end;i++) {
                    var item=d.Items[i];if(!item.Continuous)continue;
                    var logical=grid.Cells[i];
                    var r=Cell(bounds,logical);
                    r.Height=GlassHeight(r,item.Kind=="Knob");
                    if(r.Height<1 || r.Width<1)continue;
                    if(pass==0){Box(r,11,C(0x252a30),C(0x171b20),Ink);continue;}
                    for(int j=start;j<end;j++) {
                        var prev=grid.Cells[j];
                        if(prev.Top!=logical.Top || prev.Right+12!=logical.Left || d.Items[j].Kind!=item.Kind)continue;
                        int left=Cell(bounds,prev).Right;
                        var join=Rectangle.FromLTRB(left-P(12),r.Top,r.Left+P(12),r.Bottom);
                        Box(join,0,C(0x252a30),C(0x171b20),Color.Transparent);
                        int x=(left+r.Left)/2;
                        using(var pen=new Pen(Color.FromArgb(49,Paper)))g.DrawLine(pen,x,r.Top+r.Height/7,x,r.Bottom-r.Height/7);
                        break;
                    }
                }
            }

            internal void Control(Rectangle r,LayoutItem item,int phase,bool selected,bool listening,
                bool conflict,int value,bool seen,bool active) {
                bool edit=phase==0,learn=phase==1,linked=item.Map.Input.Length!=0;
                bool hot=learn && selected && listening,live=phase==3 && active;
                bool bad=hot && conflict,knob=item.Kind=="Knob";
                var parts=item.Map.Input.Split(':');
                string address=Address(parts),num=item.Number.ToString("00"),name=item.Title+" "+num;
                string label=L.Label(item.Map);
                if(String.IsNullOrWhiteSpace(label))label=item.Map.Target==""?L.T("Assegna","Assign"):item.Map.Target;
                Color highlight=bad?Error:Amber;
                Color tint=edit?(selected?C(0xa6c8ff):Paper):learn?(hot?highlight:linked?Mint:C(0x838d97)):Tint(item);
                if(!item.Continuous) {
                    Button(r,phase,name,label,num,address,item.Map.Target,linked,hot,bad,seen,live,tint);
                } else {
                    if(edit)Outline(r,12,Color.FromArgb(51,Muted),1);
                    var glass=new Rectangle(r.X,r.Y,r.Width,GlassHeight(r,knob));
                    if(edit)Box(glass,11,C(0x252a30),C(0x15191e),Ink);
                    if(hot || live) {
                        var light=glass;light.Inflate(-P(2),-P(4));
                        Box(light,10,ControlPaint.Light(tint,.25f),tint,Color.Transparent);
                    }
                    string head=edit?item.Title:learn?name:label;
                    string text=edit?num:learn?(hot?(bad?L.T("Riprova","Retry"):knob?L.T("Ruota","Turn"):L.T("↕  Muovi","↕  Move")):
                        linked?"✓ "+address:L.T("Da collegare","Unlinked")):value>=0?value+"%":"—";
                    Display(glass,head,text,edit,learn,phase==2,hot,linked,live,knob,tint);
                    int fh=!knob && r.Height>P(145)?P(36):0;
                    var body=Rectangle.FromLTRB(r.Left+P(3),glass.Bottom,r.Right-P(3),r.Bottom-fh);
                    float ratio=value<0 || edit || (learn && !linked) ? .5f : value/100f;
                    if(knob)Knob(body,ratio,tint);
                    else Fader(body,ratio,tint);
                    if(fh>0) {
                        var foot=new Rectangle(r.X,r.Bottom-fh,r.Width,fh-P(6));
                        if(edit)Grip(foot,Color.FromArgb(130,Muted));
                        else {
                            string s=learn?(hot?L.T("IN ASCOLTO","LISTENING"):linked && parts.Length==3?"CH "+parts[1].PadLeft(2,'0'):"—"):
                                (seen && phase==3?"✓ ":"")+num+"  "+address;
                            Label(foot,s,12,seen && phase==3?C(0x166347):Muted,true);
                        }
                    }
                }
                if((selected && phase<3) || live) {
                    var color=bad?C(0xb9432b):hot?C(0xb0651d):learn && linked?C(0x1a7054):live?Color.FromArgb(105,Muted):Blue;
                    Outline(Rectangle.Inflate(r,1,1),12,Color.FromArgb(200,Paper),live?2:3);
                    Outline(r,12,color,live?1:2);
                    if(edit) {
                        var handle=new Rectangle(r.Left+r.Width/2-P(21),r.Top-P(7),P(42),P(19));
                        Fill(handle,6,Blue);Grip(handle,Paper);
                    }
                }
            }

            void Grip(Rectangle r,Color color) {
                int gap=P(7),d=P(3);
                using(var b=new SolidBrush(color))for(int j=0;j<4;j++)
                    g.FillEllipse(b,r.Left+(r.Width-3*gap-d)/2+j*gap,r.Top+(r.Height-d)/2,d,d);
            }

            void Display(Rectangle r,string head,string text,bool edit,bool learn,bool assign,bool hot,bool linked,
                bool live,bool knob,Color tint) {
                r.Inflate(-P(4),-P(4));
                Color fg=hot || live?Ink:Paper;
                if(r.Height<P(35)){Label(r,hot?text:head,13,fg);return;}
                int offset=learn?P(8):P(3);
                int h=r.Height*42/100;
                var top=new Rectangle(r.X,r.Top+offset,r.Width,h);
                var value=new Rectangle(r.X,r.Top+h,r.Width,r.Height-h-offset);
                Label(top,head,edit?14:16,edit?Faint:fg);
                if(learn)Label(value,text,hot?19:linked?16:13,hot?Ink:linked?Mint:Faint,linked && !hot);
                else if(assign && text!="—") {
                    int size=value.Width<P(99)?14:value.Width<P(130)?19:knob?21:24;
                    Label(value,"MIDI  "+text,size,tint);
                } else Label(value,text,knob?24:34,live?Ink:tint);
            }

            void Fader(Rectangle r,float ratio,Color tint) {
                int cx=r.X+r.Width/2,travel=Math.Min(P(28),r.Height/5);
                int top=r.Top+travel,bottom=r.Bottom-travel,h=bottom-top;
                if(h<6 || r.Width<14)return;
                int meterX=cx+Math.Min(P(48),r.Width/2-P(11));
                bool detailed=r.Width>=P(106) && h>=P(100);
                bool meter=r.Width>P(62);
                int thickness=Math.Min(P(5),r.Width/10);
                var track=new Rectangle(cx-thickness,top,thickness*2,h);
                var shadow=track;shadow.Offset(0,1);
                Fill(shadow,6,Color.FromArgb(160,Paper));
                Box(track,6,C(0x080a0c),C(0x181b1e),C(0x050607));
                int inset=Math.Min(P(8),h/11);top+=inset;bottom-=inset;h=bottom-top;
                int v=bottom-(int)Math.Round(ratio*h);
                int half=Math.Min(P(26),r.Width/2-(meter?P(19):P(3)));
                if(meter) {
                    int tw=P(8);
                    var bar=new Rectangle(meterX,top-P(3),tw,h+P(6));
                    Box(bar,4,C(0x1e2227),C(0x282e34),Ink);
                    if(v<bottom)Fill(new Rectangle(bar.Left+P(2),v,tw-2*P(2),bottom-v+P(1)),2,tint);
                }
                int ticks=h>P(96)?20:h>P(50)?8:4;
                using(var pen=new Pen(C(0x616d77))) {
                    for(int i=0;i<=ticks;i++) {
                        int y=top+h*i/ticks;
                        bool major=i%(ticks/4)==0;
                        int size=major?P(16):i%2==0?P(10):P(7);
                        int pad=P(14);
                        if(meter && meterX-cx>=size+pad+2) {
                            g.DrawLine(pen,cx-size-pad,y,cx-pad,y);
                            g.DrawLine(pen,cx+pad,y,cx+pad+size,y);
                        }
                        if(major && detailed)Label(new Rectangle(cx-P(58),y-P(8),P(24),P(16)),
                            (100-i*100/ticks).ToString(),11,Muted,true);
                    }
                }
                int hh=Math.Min(P(19),Math.Max(3,h/5));
                var cap=new Rectangle(cx-half,v-hh,half*2,hh*2);
                for(int j=3;j>0;j--) {
                    var blur=Rectangle.Inflate(cap,j,j);blur.Offset(0,P(j*2));
                    Fill(blur,6,Color.FromArgb(18+j*4,Color.Black));
                }
                var baseCap=cap;baseCap.Y+=P(3);
                Fill(baseCap,6,C(0x101215));
                Box(cap,6,C(0x474b50),C(0x22262b),C(0x0d0f12));
                using(var dark=new Pen(C(0x171b1e)))
                using(var light=new Pen(C(0x4c5055))) {
                    for(int off=P(8);off<hh-P(3);off+=P(4)) {
                        int x1=cap.Left+P(6),x2=cap.Right-P(6);
                        g.DrawLine(dark,x1,v-off,x2,v-off);
                        g.DrawLine(light,x1,v-off+1,x2,v-off+1);
                        g.DrawLine(dark,x1,v+off,x2,v+off);
                        g.DrawLine(light,x1,v+off+1,x2,v+off+1);
                    }
                }
                var stripe=new Rectangle(cap.X,v-P(2),cap.Width,P(4));
                Fill(Rectangle.Inflate(stripe,P(2),P(3)),1,C(0x1f2227));
                Fill(stripe,1,tint);
            }

            void Knob(Rectangle r,float ratio,Color tint) {
                int side=Math.Min(P(97),Math.Min(r.Width,r.Height)-P(13));
                if(side<8)return;
                float cx=r.Left+r.Width/2f,cy=r.Top+r.Height/2f;
                RectangleF circle=new RectangleF(cx-side/2f,cy-side/2f,side,side);
                using(var arc=new Pen(C(0x939ba3),P(4))) {
                    arc.StartCap=arc.EndCap=LineCap.Round;
                    g.DrawArc(arc,circle,135,270);
                    arc.Color=tint;
                    if(ratio>0)g.DrawArc(arc,circle,135,270*ratio);
                }
                circle.Inflate(-side*.1f,-side*.1f);
                var shadow=circle;shadow.Offset(0,P(4));
                using(var brush=new SolidBrush(Color.FromArgb(105,Ink)))g.FillEllipse(brush,shadow);
                using(var edge=new LinearGradientBrush(circle,C(0x575d64),C(0x111418),85f))g.FillEllipse(edge,circle);
                circle.Inflate(-side*.04f,-side*.04f);
                using(var face=new LinearGradientBrush(circle,C(0x484e54),C(0x1d2125),45f))g.FillEllipse(face,circle);
                using(var rim=new Pen(Ink))g.DrawEllipse(rim,circle);
                double angle=(135+270*ratio)*Math.PI/180;
                float dx=(float)Math.Cos(angle)*side,dy=(float)Math.Sin(angle)*side;
                using(var pen=new Pen(tint,P(3))) {
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawLine(pen,cx+dx*.17f,cy+dy*.17f,cx+dx*.31f,cy+dy*.31f);
                }
            }

            void Button(Rectangle r,int phase,string name,string label,string num,string address,string target,
                bool linked,bool hot,bool bad,bool seen,bool live,Color tint) {
                bool edit=phase==0,learn=phase==1,lit=learn?linked:phase==3 && (seen || live);
                r.Inflate(-P(4),-P(4));
                if(r.Width<9 || r.Height<9)return;
                var shadow=r;shadow.Y+=P(4);
                Fill(shadow,9,Color.FromArgb(55,Ink));
                shadow.Y-=P(2);Fill(shadow,9,C(0x121418));
                Box(r,9,hot?ControlPaint.Light(tint,.4f):C(0x3e4349),hot?tint:C(0x25292e),C(0x111418));
                Outline(Rectangle.Inflate(r,-1,-1),8,Color.FromArgb(33,Paper),1);
                int pad=Math.Min(P(13),r.Width/10);
                r.Inflate(-pad,-P(6));
                Color fg=hot?Ink:lit?tint:Paper;
                string main=edit?name:learn?(hot?(bad?L.T("Riprova","Retry"):L.T("Premi","Press")):linked?"✓ "+address:name):label;
                if(r.Height<P(37)){Label(r,main,14,fg);return;}
                int h=Math.Min(P(24),r.Height/2);
                var top=new Rectangle(r.Left,r.Top,r.Width,h);
                var bottom=new Rectangle(r.Left,r.Top+h,r.Width,r.Height-h);
                if(edit) {
                    int y=top.Top+h/2-P(5);
                    using(var pen=new Pen(Faint,Math.Max(1,scale))) {
                        g.DrawRectangle(pen,r.Left,y,P(13),P(10));
                        g.DrawLine(pen,r.Left+P(3),y+P(3),r.Left+P(6),y+P(3));
                        g.DrawLine(pen,r.Left,y+P(7),r.Left+P(13),y+P(7));
                    }
                } else {
                    var left=top;left.Width-=P(20);
                    Label(left,learn?(hot || linked?name:"—"):num,12,hot?Ink:Faint,true,true);
                }
                if(phase>=2 && (target.StartsWith("mute:") || target=="key:MediaPlayPause")) {
                    int x=r.Right-P(16),y=top.Top+h/2;
                    using(var pen=new Pen(fg,Math.Max(1,scale*1.35f))) {
                        if(target.StartsWith("mute:")) {
                            g.DrawPolygon(pen,new[]{new Point(x,y-P(2)),new Point(x+P(3),y-P(2)),
                                new Point(x+P(7),y-P(6)),new Point(x+P(7),y+P(6)),new Point(x+P(3),y+P(2)),new Point(x,y+P(2))});
                            g.DrawLine(pen,x+P(10),y-P(2),x+P(14),y+P(2));
                            g.DrawLine(pen,x+P(10),y+P(2),x+P(14),y-P(2));
                        } else {
                            g.DrawPolygon(pen,new[]{new Point(x,y-P(6)),new Point(x+P(7),y),new Point(x,y+P(6))});
                            g.DrawLine(pen,x+P(10),y-P(6),x+P(10),y+P(6));
                            g.DrawLine(pen,x+P(14),y-P(6),x+P(14),y+P(6));
                        }
                    }
                } else Fill(new Rectangle(r.Right-P(16),top.Top+h/2-P(2),P(16),P(4)),3,lit?tint:C(0x111518));
                if(bottom.Height>P(27))bottom.Y+=bottom.Height-P(27);
                bottom.Height=Math.Min(P(27),bottom.Height);
                Label(bottom,main,15,fg,learn && linked,true);
            }
        }
    }
}
