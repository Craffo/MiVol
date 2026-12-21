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
        public bool Enabled;
        public string Monitor="";
        public int X=100,Y=100,Scale=100,Duration=1600,Margin=28;
        public OverlayOptions Copy() { return (OverlayOptions)MemberwiseClone(); }
        public static string FileName { get {return Path.Combine(Path.GetDirectoryName(Profile.PathName),"overlay.json");} }
        public static OverlayOptions Load() {
            try {
                if(File.Exists(FileName)) {
                    var item=new JavaScriptSerializer().Deserialize<OverlayOptions>(File.ReadAllText(FileName));
                    item.Validate(); return item;
                }
            } catch(Exception) { }
            return new OverlayOptions();
        }
        public void Validate() {
            if(Monitor==null || Monitor.Length>256 || X<0 || X>100 || Y<0 || Y>100 ||
               Scale<70 || Scale>180 || Duration<500 || Duration>6000 || Margin<0 || Margin>120)
                throw new InvalidDataException(L.T("Impostazioni dell’indicatore non valide.","Invalid overlay settings."));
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
            float factor=Math.Min(Scale*dpi/100f,Math.Min(work.Width/326f,work.Height/86f));
            int w=Math.Max(1,(int)Math.Round(326*factor)), h=Math.Max(1,(int)Math.Round(86*factor));
            int pad=Math.Min((int)Math.Round(Margin*dpi),Math.Min((work.Width-w)/2,(work.Height-h)/2));
            return new Rectangle(work.Left+pad+(work.Width-w-2*pad)*X/100,
                                 work.Top+pad+(work.Height-h-2*pad)*Y/100,w,h);
        }
    }

    sealed class Overlay : Form {
        const int Transparent=0x20,Layered=0x80000,ToolWindow=0x80,NoActivate=0x8000000;
        readonly Timer timer=new Timer();
        readonly Stopwatch elapsed=new Stopwatch();
        int hold;
        string title="",detail="",note;
        float volume;
        bool muted,microphone;
        readonly Font nameFont=new Font("Segoe UI Semibold",17,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font smallFont=new Font("Segoe UI Semibold",10.5f,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font valueFont=new Font("Segoe UI Semibold",25,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font symbol=new Font("Segoe MDL2 Assets",20,FontStyle.Regular,GraphicsUnit.Pixel);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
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
            DoubleBuffered=true;BackColor=Color.FromArgb(20,24,31);Opacity=.97;
            timer.Tick+=delegate {
                long t=elapsed.ElapsedMilliseconds-hold;
                if(t<0) { timer.Interval=(int)Math.Max(1,-t);return; }
                if(t>=160) { Dismiss(); return; }
                timer.Interval=17; Opacity=.97*(1-t/160.0);
            };
        }
        static GraphicsPath Round(float x,float y,float w,float h,float r) {
            var p=new GraphicsPath();
            float d=Math.Min(Math.Min(w,h),2*r);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        public void Dismiss() { timer.Stop();elapsed.Stop();Hide(); }
        public void Present(OverlayOptions prefs,string name,string context,Level level,bool mic,float dpi) {
            note=null;
            title=name;detail=context;volume=Math.Max(0,Math.Min(1,level.Value)); muted=level.Muted;microphone=mic;
            ShowPanel(prefs,dpi,prefs.Duration);
        }
        public void Notify(OverlayOptions prefs,float dpi,string heading,string name,string hint,bool warning) {
            title=name;detail=heading;note=hint;muted=warning;microphone=false;
            ShowPanel(prefs,dpi,Math.Max(2000,prefs.Duration));
        }
        void ShowPanel(OverlayOptions prefs,float dpi,int duration) {
            var rect=prefs.Bounds(prefs.Display().WorkingArea,dpi);
            if(Bounds!=rect || Region==null) {
                Bounds=rect;
                using(var shape=Round(0,0,Width,Height,17*Width/326f))Region=new Region(shape);
            }
            hold=duration;
            if(Opacity<.96)Opacity=.97;
            if(!Visible) { Show(); if(!IsWindowVisible(Handle))ShowWindow(Handle,4); }
            Invalidate();
            elapsed.Restart(); if(!timer.Enabled){timer.Interval=hold;timer.Start();}
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            g.ScaleTransform(ClientSize.Width/326f,ClientSize.Height/86f);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Color accent=muted?Color.FromArgb(255,131,129):microphone?Color.FromArgb(165,178,255):Color.FromArgb(98,236,194);
            using(var border=new Pen(Color.FromArgb(56,65,77)))
            using(var color=new SolidBrush(accent))
            using(var soft=new SolidBrush(Color.FromArgb(26,accent)))
            using(var track=new SolidBrush(Color.FromArgb(53,61,72)))
            using(var text=new SolidBrush(Color.FromArgb(245,248,251)))
            using(var outline=Round(.5f,.5f,325,85,17))
            using(var rail=Round(64,62,243,6,3))
            using(var align=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}) {
                g.DrawPath(border,outline);
                g.FillEllipse(soft,14,22,40,40);
                if(note!=null) {
                    g.DrawString(muted?"\uE7BA":"\uE73E",symbol,color,new RectangleF(14,22,40,40),align);
                    align.Alignment=StringAlignment.Near;
                    g.DrawString(detail,smallFont,color,new RectangleF(62,8,248,18),align);
                    g.DrawString(title,nameFont,text,new RectangleF(61,25,249,28),align);
                    g.DrawString(note,smallFont,text,new RectangleF(62,54,248,20),align);
                    return;
                }
                string icon=microphone?"\uE720":muted||volume==0?"\uE74F":volume<.34?"\uE993":volume<.68?"\uE994":"\uE995";
                g.DrawString(icon,symbol,color,new RectangleF(14,22,40,40),align);
                align.Alignment=StringAlignment.Near;
                g.DrawString(muted?L.T("MUTO   /   ","MUTED   /   ")+detail:detail,smallFont,color,new RectangleF(62,10,174,18),align);
                g.DrawString(title,nameFont,text,new RectangleF(61,26,174,28),align);
                align.Alignment=StringAlignment.Far;
                g.DrawString(Math.Round(volume*100)+"%",valueFont,muted?color:text,new RectangleF(224,16,87,38),align);
                g.FillPath(track,rail);
                if(volume>0)using(var bar=Round(64,62,Math.Max(2,243*volume),6,3))g.FillPath(color,bar);
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed) {
                timer.Dispose();nameFont.Dispose();smallFont.Dispose();valueFont.Dispose();symbol.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
