using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        // Shared shell for modal sheets. Only paint while the sheet is visible.
        class StudioToolWindow:ToolWindow {
            readonly int sheetWidth,sheetHeight;
            readonly Font keyFont;
            protected readonly bool high=SystemInformation.HighContrast;
            protected Color TextColor {get{return high?SystemColors.ControlText:StudioChrome.Ink;}}
            protected Color LightText {get{return high?SystemColors.ControlText:StudioChrome.Dim;}}
            protected Color Good {get{return high?SystemColors.ControlText:StudioChrome.Green;}}
            protected Color Attention {get{return high?SystemColors.ControlText:Color.FromArgb(141,74,16);}}
            protected readonly Label headingLabel;
            protected static string T(string it,string en){return L.T(it,en);}
            protected StudioToolWindow(Desk owner,int width,int height,int interval,float scale=0):base(owner,width,height,interval,scale) {
                sheetWidth=width;sheetHeight=height;
                BackColor=high?SystemColors.Control:StudioChrome.Paper;ForeColor=TextColor;DoubleBuffered=true;
                keyFont=new Font("Segoe UI Semibold",15*factor,GraphicsUnit.Pixel);
                headingLabel=Note("",73,11,width-208,42,2);
            }
            protected Label Note(string value,int x,int y,int w,int h,int size=0,bool light=false){
                var lab=LineOfText(value,x,y,w,h,light?LightText:TextColor,size);
                lab.BackColor=Color.Transparent;
                return lab;
            }
            protected Button Key(string name,int x,int y,int w,int h,Action action,bool main=false) {
                Button b=high?new Button{FlatStyle=FlatStyle.System}:new StudioButton{Dark=main};
                b.Text=name;b.Font=keyFont;
                b.Click+=delegate {action();};
                return Put(b,x,y,w,h);
            }
            protected ComboBox Options(string name,int x,int y,int w) {
                return Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=high?FlatStyle.System:FlatStyle.Flat,
                    BackColor=high?SystemColors.Window:Color.FromArgb(245,247,249),ForeColor=high?SystemColors.WindowText:TextColor,
                    DropDownWidth=Px(Math.Max(w,400)),AccessibleName=name,MaxDropDownItems=12},x,y,w,32);
            }
            protected override void OnPaintBackground(PaintEventArgs e) {
                if(high || ClientSize.Width<=0 || ClientSize.Height<=0){base.OnPaintBackground(e);return;}
                var g=e.Graphics;
                using(var brush=new LinearGradientBrush(ClientRectangle,Color.FromArgb(231,234,237),Color.FromArgb(194,201,207),38))
                    g.FillRectangle(brush,ClientRectangle);
                using(var pen=new Pen(Color.FromArgb(57,36,45,54)))
                    foreach(int y in new[]{65,sheetHeight-76}) {
                        g.DrawLine(pen,Px(24),Px(y),Px(sheetWidth-24),Px(y));
                        g.DrawLine(Pens.WhiteSmoke,Px(24),Px(y)+1,Px(sheetWidth-24),Px(y)+1);
                    }
                var saved=g.Save();g.ScaleTransform(factor,factor);g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var paint=new SolidBrush(StudioChrome.Ink))for(int i=0;i<5;i++){
                    int x=28+i*7,y=22+(i==1?-7:i==3?8:i==4?-3:0);
                    g.FillPolygon(paint,new[]{new Point(x,y),new Point(x+5,y),new Point(x,y+21),new Point(x-5,y+21)});
                }
                g.Restore(saved);
            }
            protected override void Dispose(bool disposing) {
                if(disposing && !IsDisposed && keyFont!=null)keyFont.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
