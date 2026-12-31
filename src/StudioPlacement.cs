using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class OverlayEditor {
        void BuildPlacement() {
            desktop.EnablePlacement(dpi,Changed);
            var hint=Caption(L.T("Trascina il popup o fai clic in un punto.","Drag the popup or click a spot."),24,448,355,30,body);
            hint.ForeColor=Dim;
            var enlarge=Put(new CheckBox{BackColor=Color.Transparent,ForeColor=Ink,Font=small,
                Text=L.T("Ingrandisci anteprima","Enlarge preview"),Cursor=Cursors.Hand},388,449,168,28);
            enlarge.CheckedChanged+=delegate{desktop.Enlarged=enlarge.Checked;desktop.Invalidate();};
            string name=L.T("Trasparenza (%)","Transparency (%)");
            Caption(name,24,484,142,32,strong);
            var value=Put(new NumericUpDown{Minimum=0,Maximum=80,Increment=1,Value=draft.Transparency,Font=strong,
                AccessibleName=name,TextAlign=HorizontalAlignment.Center,BorderStyle=BorderStyle.FixedSingle,
                BackColor=contrast?SystemColors.Window:Color.FromArgb(242,244,246),
                ForeColor=contrast?SystemColors.WindowText:Ink},464,487,92,28);
            var slide=Put(new TransparencyTrack{Input=value,AccessibleName=name},165,482,282,36);
            value.ValueChanged+=delegate{draft.Transparency=(int)value.Value;slide.Invalidate();Changed();};
        }
        // The spinner is the keyboard and accessibility counterpart of the track.
        sealed class TransparencyTrack:Control {
            internal NumericUpDown Input;
            internal TransparencyTrack(){
                SetStyle(ControlStyles.SupportsTransparentBackColor,true);
                BackColor=Color.Transparent;DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=false;
            }
            int Pad { get {return Math.Max(4,Height/3);} }
            void MoveTo(int x) {
                if(Input!=null)Input.Value=Math.Max(0,Math.Min(80,(int)Math.Round((x-Pad)*80.0/Math.Max(1,Width-2*Pad))));
            }
            protected override void OnMouseDown(MouseEventArgs e) {
                base.OnMouseDown(e);
                if(e.Button==MouseButtons.Left){if(Visible)Capture=true;MoveTo(e.X);}
            }
            protected override void OnMouseMove(MouseEventArgs e) {
                base.OnMouseMove(e);
                if(Capture && e.Button==MouseButtons.Left)MoveTo(e.X);
            }
            protected override void OnMouseUp(MouseEventArgs e) {
                if(e.Button==MouseButtons.Left)Capture=false;
                base.OnMouseUp(e);
            }
            protected override void OnPaint(PaintEventArgs e) {
                if(Input==null || Height<6 || Width<=2*Pad)return;
                bool hc=SystemInformation.HighContrast;
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                int cy=Height/2,h=Math.Max(3,Height/6),d=Pad*2-2;
                int x=Pad+(int)Math.Round((Width-2*Pad)*(double)Input.Value/80);
                using(var p=new Pen(hc?SystemColors.ControlText:Color.FromArgb(63,71,81),h)) {
                    p.StartCap=p.EndCap=LineCap.Round;
                    g.DrawLine(p,Pad,cy,Width-Pad,cy);
                    p.Color=hc?SystemColors.Highlight:Color.FromArgb(122,99,180);
                    if(x>Pad)g.DrawLine(p,Pad,cy,x,cy);
                }
                var knob=new Rectangle(x-d/2,cy-d/2,d,d);
                using(var brush=new LinearGradientBrush(knob,hc?SystemColors.Highlight:Color.White,
                    hc?SystemColors.Highlight:Color.FromArgb(176,185,196),90f))g.FillEllipse(brush,knob);
                using(var edge=new Pen(hc?SystemColors.ControlText:StudioChrome.Ink,Math.Max(1,Height/28))) {
                    g.DrawEllipse(edge,knob);
                    g.DrawLine(edge,x,cy-d/5,x,cy+d/5);
                }
            }
        }

        internal sealed partial class MiniScreen:Control {
            internal IndicatorValue Example=IndicatorValue.Sample();
            internal Size ScreenSize=new Size(1600,900);
            internal bool Enlarged=true;
            Action moved;
            float displayDpi=1;
            bool dragging;
            Point grab,last;
            internal void EnablePlacement(float dpi,Action update) {
                moved=update;displayDpi=dpi;Enlarged=false;
                TabStop=true;SetStyle(ControlStyles.Selectable,true);
                AccessibleName=L.T("Posizione del mini display","Mini display position");
                AccessibleDescription=L.T("Sposta con le frecce. Con Maiusc sposti del 5%.","Use arrows to move. Hold Shift to step by 5%.");
            }
            internal Rectangle Scene {
                get {
                    var r=Rectangle.Inflate(ClientRectangle,-2,-2);
                    if(moved==null || r.Width<=0 || r.Height<=0)return r;
                    float ratio=Math.Min(r.Width/(float)ScreenSize.Width,r.Height/(float)ScreenSize.Height);
                    int w=Math.Max(1,(int)Math.Round(ScreenSize.Width*ratio)),h=Math.Max(1,(int)Math.Round(ScreenSize.Height*ratio));
                    return new Rectangle(r.Left+(r.Width-w)/2,r.Top+(r.Height-h)/2,w,h);
                }
            }
            internal Rectangle WorkArea {
                get {var r=Scene;r.Height=r.Height*284/305;return r;}
            }
            internal float Zoom {
                get {
                    var r=Scene;
                    float actual=displayDpi*r.Width/ScreenSize.Width;
                    return Enlarged?Math.Max(actual,Math.Min(r.Width/650f,r.Height/365f)):actual;
                }
            }
            internal Rectangle Popup {get{return prefs.Bounds(WorkArea,Zoom);}}
            void Reposition(Point pointer) {
                int x=prefs.X,y=prefs.Y;
                prefs.Place(WorkArea,Zoom,new Point(pointer.X-grab.X,pointer.Y-grab.Y));
                if(x!=prefs.X || y!=prefs.Y)moved();
            }
            protected override void OnMouseDown(MouseEventArgs e) {
                base.OnMouseDown(e);
                if(moved==null || e.Button!=MouseButtons.Left || !WorkArea.Contains(e.Location))return;
                if(Visible){Focus();Capture=true;}
                dragging=true;last=e.Location;
                var popup=Popup;
                bool inside=popup.Contains(e.Location);
                grab=inside?new Point(e.X-popup.Left,e.Y-popup.Top):new Point(popup.Width/2,popup.Height/2);
                Cursor=Cursors.SizeAll;
                if(!inside)Reposition(last);
                Invalidate();
            }
            protected override void OnMouseMove(MouseEventArgs e) {
                base.OnMouseMove(e);
                if(moved==null)return;
                if(dragging && last!=e.Location) {
                    last=e.Location;Reposition(last);
                }
                Cursor=dragging || Popup.Contains(e.Location)?Cursors.SizeAll:WorkArea.Contains(e.Location)?Cursors.Cross:Cursors.Default;
            }
            protected override void OnMouseUp(MouseEventArgs e) {
                if(e.Button==MouseButtons.Left && dragging){
                    if(last!=e.Location)Reposition(e.Location);
                    dragging=false;Capture=false;Invalidate();
                }
                base.OnMouseUp(e);
            }
            protected override void OnMouseCaptureChanged(EventArgs e) {
                base.OnMouseCaptureChanged(e);
                if(dragging && !Capture){dragging=false;Invalidate();}
            }
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
            protected override bool ProcessCmdKey(ref Message msg,Keys key) {
                if(Nudge(key))return true;
                return base.ProcessCmdKey(ref msg,key);
            }
            internal bool Nudge(Keys key) {
                if(moved==null || (key&(Keys.Alt|Keys.Control))!=0)return false;
                int step=(key&Keys.Shift)!=0?5:1;
                switch(key&Keys.KeyCode) {
                    case Keys.Up:prefs.Y=Math.Max(0,prefs.Y-step);break;
                    case Keys.Down:prefs.Y=Math.Min(100,prefs.Y+step);break;
                    case Keys.Left:prefs.X=Math.Max(0,prefs.X-step);break;
                    case Keys.Right:prefs.X=Math.Min(100,prefs.X+step);break;
                    default:return false;
                }
                moved();return true;
            }
            void DrawSample(Graphics g,Rectangle bounds,bool hc) {
                DrawPreview(g,bounds,prefs,indicator,Example,hc);
            }
            internal static void DrawPreview(Graphics g,Rectangle bounds,OverlayOptions options,StudioIndicator painter,
                IndicatorValue sample,bool hc) {
                var size=StudioIndicator.Measure(options.Style,options.Reduced);
                int w=Math.Max(bounds.Width,size.Width),h=Math.Max(bounds.Height,size.Height);
                using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
                using(var layer=Graphics.FromImage(bitmap))
                using(var blend=new ImageAttributes()) {
                    painter.Draw(layer,new Rectangle(0,0,w,h),options.Style,sample,options.Reduced);
                    var matrix=new ColorMatrix{Matrix33=hc?1:(float)options.Alpha};
                    blend.SetColorMatrix(matrix);
                    var state=g.Save();
                    try {
                        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        g.DrawImage(bitmap,bounds,0,0,w,h,GraphicsUnit.Pixel,blend);
                    } finally {g.Restore(state);}
                }
            }
            void DrawHandles(Graphics g,Rectangle r,bool hc) {
                if(moved==null || !(dragging || Focused))return;
                r.Inflate(4,4);
                using(var ink=new Pen(hc?SystemColors.Highlight:Color.White,1.5f)) {
                    int d=Math.Max(4,Math.Min(8,r.Height/3));
                    foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1}) {
                        int x=sx==1?r.Left:r.Right,y=sy==1?r.Top:r.Bottom;
                        g.DrawLines(ink,new[]{new Point(x+sx*d,y),new Point(x,y),new Point(x,y+sy*d)});
                    }
                }
            }
        }
    }
}
