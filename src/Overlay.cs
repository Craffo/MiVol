using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiVol {
    // Local to the PC. An exported MIDI profile never changes display preferences.
    public sealed class OverlayOptions {
        public bool Enabled,Reduced,Gaming;
        public bool ShowVolume=true,ShowMute=true,ShowPickup=true,ShowLayer=true,ShowAssignments=true,ShowWarnings=true;
        public string[] Games=new string[0];
        public int Transparency=3;
        public string Style=StudioIndicator.Studio;
        public string Monitor="";
        public int X=100,Y=100,Scale=100,Duration=1600,Margin=28;
        public OverlayOptions Copy() {
            var copy=(OverlayOptions)MemberwiseClone();
            copy.Games=StudioGaming.Clean(Games);
            return copy;
        }
        internal double Alpha { get {return 1-Math.Max(0,Math.Min(80,Transparency))/100.0;} }
        public static string FileName { get {return Path.Combine(Path.GetDirectoryName(Profile.PathName),"overlay.json");} }
        public static OverlayOptions Load() {
            try {
                if(File.Exists(FileName)) {
                    var item=new JavaScriptSerializer().Deserialize<OverlayOptions>(File.ReadAllText(FileName));
                    item.Validate(); return item;
                }
            } catch(Exception) { }
            return new OverlayOptions{Reduced=true};
        }
        public void Validate() {
            Style=StudioIndicator.Normal(Style);
            Games=StudioGaming.Clean(Games);
            Transparency=Math.Max(0,Math.Min(80,Transparency));
            if(Monitor==null || Monitor.Length>256 || X<0 || X>100 || Y<0 || Y>100 ||
               Scale<70 || Scale>180 || Duration<500 || Duration>6000 || Margin<0 || Margin>120)
                throw new InvalidDataException(L.T("Impostazioni del mini display non valide.","Invalid overlay settings."));
        }
        public void Save() {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            string temp=FileName+".tmp";
            File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this));
            if(File.Exists(FileName))File.Replace(temp,FileName,null);else File.Move(temp,FileName);
        }
        public Screen Display() {
            if(Monitor=="cursor")return Screen.FromPoint(Cursor.Position);
            if(Monitor!="")foreach(var screen in Screen.AllScreens)if(screen.DeviceName==Monitor)return screen;
            return Screen.PrimaryScreen;
        }
        public Rectangle Bounds(Rectangle work,float dpi) {
            return At(work,dpi,X,Y);
        }
        // Invert the same travel used by Bounds, including the safety margin.
        internal void Place(Rectangle work,float dpi,Point origin) {
            var low=At(work,dpi,0,0);
            var high=At(work,dpi,100,100);
            if(high.Left>low.Left)X=Percent(origin.X-low.Left,high.Left-low.Left);
            if(high.Top>low.Top)Y=Percent(origin.Y-low.Top,high.Top-low.Top);
        }
        static int Percent(int offset,int travel) {
            return Math.Max(0,Math.Min(100,(int)Math.Round(offset*100d/travel)));
        }
        Rectangle At(Rectangle work,float dpi,int x,int y) {
            var size=StudioIndicator.Measure(Style,Reduced);
            float factor=Math.Min(Scale*dpi/100f,Math.Min(work.Width/(float)size.Width,work.Height/(float)size.Height));
            int w=Math.Max(1,(int)Math.Round(size.Width*factor)), h=Math.Max(1,(int)Math.Round(size.Height*factor));
            int pad=Math.Min((int)Math.Round(Margin*dpi),Math.Min((work.Width-w)/2,(work.Height-h)/2));
            return new Rectangle(work.Left+pad+(work.Width-w-2*pad)*x/100,
                                 work.Top+pad+(work.Height-h-2*pad)*y/100,w,h);
        }
    }

    // The volume and physical position always change on the first frame.
    // Only the disappearance animates. No timer is left running while hidden.
    static class IndicatorTiming {
        internal const int FadeMs=160;
        internal static byte LayerAlpha(double alpha) {
            return (byte)Math.Round(255*Math.Min(1,Math.Max(0,alpha)));
        }
        internal static int Duration(IndicatorKind action,int configured){
            return action==IndicatorKind.Volume || action==IndicatorKind.Pickup || action==IndicatorKind.Layer?
                configured:Math.Max(2000,configured);
        }
        internal static double Opacity(long afterHold,bool animate) {
            return Opacity(afterHold,animate,.97);
        }
        internal static double Opacity(long afterHold,bool animate,double alpha) {
            if(afterHold<0)return alpha;
            if(!animate || afterHold>=FadeMs)return 0;
            double t=afterHold/(double)FadeMs;
            return alpha*(1-t*t*(3-2*t));
        }
    }

    sealed class Overlay : Form {
        const int Transparent=0x20,Layered=0x80000,ToolWindow=0x80,NoActivate=0x8000000;
        readonly Timer timer=new Timer();
        readonly Stopwatch elapsed=new Stopwatch();
        int hold;
        double alpha=.97;
        int previousAlpha=-1;
        OverlayOptions gameCheck;
        int Delay(long remaining) {
            return (int)Math.Max(1,gameCheck==null?remaining:Math.Min(200,remaining));
        }
        readonly StudioIndicator painter=new StudioIndicator();
        IndicatorValue frame;
        string style;
        bool reduced;
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        // Keep WS_EX_LAYERED even at 0% transparency. Form.Opacity can
        // otherwise drop that style and compromise mouse click-through.
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool SetLayeredWindowAttributes(IntPtr window,uint key,byte opacity,uint flags);
        void PaintAlpha(double target) {
            if(!IsHandleCreated)return;
            byte next=IndicatorTiming.LayerAlpha(target);
            if(next==previousAlpha)return;
            if(SetLayeredWindowAttributes(Handle,0,next,2))previousAlpha=next;
            else System.Diagnostics.Trace.WriteLine("MiVol display alpha: "+Marshal.GetLastWin32Error());
        }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);previousAlpha=-1;PaintAlpha(alpha);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                cp.ExStyle|=NoActivate|ToolWindow|Transparent|Layered;
                return cp;
            }
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            base.WndProc(ref m);
        }
        public Overlay() {
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
            DoubleBuffered=true;BackColor=Color.FromArgb(20,24,31);
            timer.Tick+=delegate {
                long t=elapsed.ElapsedMilliseconds-hold;
                if(t<0) {
                    if(gameCheck!=null && StudioGaming.Blocks(gameCheck)){Dismiss();return;}
                    timer.Interval=Delay(-t);return;
                }
                double next=IndicatorTiming.Opacity(t,!SystemInformation.HighContrast && SystemInformation.IsMenuAnimationEnabled,alpha);
                if(next<=0) { Dismiss(); return; }
                timer.Interval=17;PaintAlpha(next);
            };
        }
        static GraphicsPath Round(float x,float y,float w,float h,float r) {
            var p=new GraphicsPath();
            float d=Math.Min(Math.Min(w,h),2*r);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        public void Dismiss() { timer.Stop();elapsed.Stop();gameCheck=null;Hide(); }
        public void Present(OverlayOptions prefs,string name,string context,Level level,bool mic,float dpi,string target=null,int number=0) {
            ShowValue(prefs,dpi,IndicatorValue.Volume(name,context,level,target??(mic?"mic":""),number));
        }
        public void Notify(OverlayOptions prefs,float dpi,string heading,string name,string hint,bool warning) {
            ShowValue(prefs,dpi,IndicatorValue.Message(heading,name,hint,warning?IndicatorKind.Warning:IndicatorKind.Info));
        }
        internal void ShowValue(OverlayOptions prefs,float dpi,IndicatorValue value,bool test=false) {
            frame=value;
            var rect=prefs.Bounds(prefs.Display().WorkingArea,dpi);
            string next=StudioIndicator.Normal(prefs.Style);
            if(Bounds!=rect || Region==null || style!=next || reduced!=prefs.Reduced) {
                style=next;reduced=prefs.Reduced;
                Bounds=rect;
                float radius=StudioIndicator.Radius(style,reduced)*Width/(float)StudioIndicator.Measure(style,reduced).Width;
                using(var shape=Round(0,0,Width,Height,radius))Region=new Region(shape);
            }
            int nextHold=IndicatorTiming.Duration(value.Kind,prefs.Duration);
            // Re-arm only if a new short level update would otherwise inherit
            // the longer timeout of a hint or an assignment confirmation.
            if(timer.Enabled && nextHold<hold-elapsed.ElapsedMilliseconds)timer.Stop();
            hold=nextHold;
            gameCheck=!test && prefs.Gaming && prefs.Games!=null && prefs.Games.Length>0?prefs:null;
            alpha=SystemInformation.HighContrast?1:prefs.Alpha;
            PaintAlpha(alpha);
            if(!Visible) { Show(); if(!IsWindowVisible(Handle))ShowWindow(Handle,4); }
            Invalidate();
            elapsed.Restart();if(!timer.Enabled){timer.Interval=Delay(hold);timer.Start();}
        }
        protected override void OnPaint(PaintEventArgs e) {
            painter.Draw(e.Graphics,ClientRectangle,style,frame,reduced);
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed) {timer.Dispose();painter.Dispose();}
            base.Dispose(disposing);
        }
    }
}
