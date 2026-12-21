using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    sealed class OverlayEditor:Form {
        readonly OverlayOptions draft;
        readonly Overlay preview=new Overlay();
        readonly string[] ids;
        readonly Color mint=Color.FromArgb(98,236,194),panel=Color.FromArgb(41,47,56);
        readonly Button[] spots=new Button[9];
        readonly Label note;
        readonly float factor;
        bool ready;
        public OverlayOptions Result { get {return draft;} }
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h); c.ForeColor=ForeColor;Controls.Add(c);return c;
        }
        Label Caption(string text,int x,int y,int w) {
            var c=Put(new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft},x,y,w,25);
            c.ForeColor=Color.FromArgb(186,197,211);return c;
        }
        Button Btn(string text,int x,int y,int w,int h,Action click) {
            var btn=Put(new Button{FlatStyle=FlatStyle.Flat,Text=text,BackColor=panel,Cursor=Cursors.Hand},x,y,w,h);
            btn.FlatAppearance.BorderSize=0;btn.Click+=delegate { click(); };return btn;
        }
        NumericUpDown Number(int x,int y,int min,int max,int value,int step,Action<int> change) {
            var c=Put(new NumericUpDown{Minimum=min,Maximum=max,Increment=step,Value=value,BackColor=panel,BorderStyle=BorderStyle.FixedSingle},x,y,87,28);
            c.ValueChanged+=delegate{change((int)c.Value);Changed();};return c;
        }
        public OverlayEditor(OverlayOptions prefs,float dpi) {
            draft=prefs.Copy();factor=dpi;
            Font=new Font("Segoe UI",10);ForeColor=Color.WhiteSmoke;BackColor=Color.FromArgb(20,23,29);
            Text=L.T("MiVol   /   Indicatore volume","MiVol   /   Volume overlay");FormBorderStyle=FormBorderStyle.FixedDialog;
            AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterParent;MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            ClientSize=new Size(538,477);
            var active=Put(new CheckBox{Checked=draft.Enabled,Text=L.T("Mostra l’indicatore quando uso MiVol","Show overlay when using MiVol")},24,16,490,30);
            active.ForeColor=mint;active.CheckedChanged+=delegate {draft.Enabled=active.Checked;if(draft.Enabled)ShowSample();else preview.Dismiss();};
            Caption(L.T("Schermo","Display"),24,57,465);
            var monitor=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel},24,86,490,29);
            var screens=Screen.AllScreens;
            ids=new string[2+screens.Length];ids[0]="";ids[1]="cursor";
            monitor.Items.Add(L.T("Schermo principale","Primary display"));monitor.Items.Add(L.T("Segui il puntatore","Follow pointer"));
            for(int i=0;i<screens.Length;i++) {
                var s=screens[i];ids[2+i]=s.DeviceName;
                monitor.Items.Add(s.DeviceName.Replace(@"\\.\DISPLAY",L.T("Schermo ","Display "))+"    ·    "+s.Bounds.Width+" × "+s.Bounds.Height+
                    (s.Primary?L.T("    ·    Principale","    ·    Primary"):s.Bounds.Height>s.Bounds.Width?L.T("    ·    Verticale","    ·    Portrait"):""));
            }
            int current=Array.IndexOf(ids,draft.Monitor);
            if(current<0) { monitor.Items.Add(L.T("Schermo scollegato    ·    uso il principale","Display disconnected    ·    using primary"));current=ids.Length; }
            monitor.SelectedIndex=current;
            monitor.SelectedIndexChanged+=delegate {
                int i=monitor.SelectedIndex;
                draft.Monitor=i==ids.Length?prefs.Monitor:ids[i]; Changed();
            };
            Caption(L.T("Posizione","Position"),24,137,211);
            var names=new[]{L.T("Alto a sinistra","Top left"),L.T("Alto al centro","Top center"),L.T("Alto a destra","Top right"),L.T("Centro a sinistra","Middle left"),L.T("Centro","Center"),L.T("Centro a destra","Middle right"),L.T("Basso a sinistra","Bottom left"),L.T("Basso al centro","Bottom center"),L.T("Basso a destra","Bottom right")};
            for(int i=0;i<9;i++){
                int n=i;
                spots[i]=Btn("●",24+i%3*76,172+i/3*48,70,42,delegate {draft.X=n%3*50;draft.Y=n/3*50;Changed();});
                spots[i].AccessibleName=names[i];
            }
            Caption(L.T("Durata (ms)","Duration (ms)"),274,171,142); Number(427,172,500,6000,draft.Duration,100,v=>draft.Duration=v);
            Caption(L.T("Dimensione (%)","Size (%)"),274,219,146); Number(427,220,70,180,draft.Scale,10,v=>draft.Scale=v);
            Caption(L.T("Margine (px)","Margin (px)"),274,267,146); Number(427,268,0,120,draft.Margin,4,v=>draft.Margin=v);
            note=Caption("",24,324,490);note.Height=56;
            Btn(L.T("Prova","Test"),24,413,126,37,ShowSample);
            CancelButton=Btn(L.T("Annulla","Cancel"),252,413,124,37,delegate{DialogResult=DialogResult.Cancel;});
            var save=Btn(L.T("Salva","Save"),388,413,126,37,delegate {
                try {draft.Save();DialogResult=DialogResult.OK;}catch(Exception ex){note.Text=ex.Message;}
            });save.BackColor=mint;save.ForeColor=BackColor;AcceptButton=save;
            Changed();ready=true;
        }
        void Changed() {
            for(int i=0;i<spots.Length;i++){
                bool on=draft.X==i%3*50 && draft.Y==i/3*50;
                spots[i].BackColor=on?mint:panel;spots[i].ForeColor=on?BackColor:Color.FromArgb(122,139,158);
            }
            note.Text=L.T("La prova simula un livello senza cambiare l’audio. La finestra lascia passare i clic e si chiude da sola.","Preview leaves audio unchanged. The overlay ignores clicks and hides automatically.");
            if(ready)ShowSample();
        }
        void ShowSample() {
            preview.Present(draft,L.T("Master app","App master"),"LAYER A   /   FADER",new Level{Value=.64f},false,factor);
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed)preview.Dispose();
            base.Dispose(disposing);
        }
    }
}
