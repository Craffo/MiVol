using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        Guide guide;
        Inspector inspector;
        bool welcome;

        void SwitchLanguage() {
            if(inspector!=null)inspector.Close();
            L.English=!L.English;
            notice="";
            if(trayIcon!=null) {
                var old=trayIcon.ContextMenuStrip;
                trayIcon.ContextMenuStrip=TrayMenu();
                old.Dispose();
            }
            L.Save();
            UpdateLevels(); Invalidate();
        }

        void OpenGuide(string selectedPort=null) {
            if(inDialog)return;
            if(!L.Guided && !profile.Custom && selectedPort==null){ ChooseController();return; }
            if(profile.Custom) {
                MessageBox.Show(this,L.T("F3   ·   Scegli la porta MIDI, disponi i controlli e avvia MIDI Learn.\n\nClic destro per assegnare app, gruppi e azioni. Se Prova MIDI è attiva, premi Termina prova per usare i comandi.\n\nUsa Pagina su e Pagina giù per cambiare vista. I controlli delle altre pagine restano attivi. F2 apre la diagnostica.",
                    "F3   ·   Choose a MIDI port, arrange controls and start MIDI Learn.\n\nRight-click to assign apps, groups and actions. If MIDI test is on, press End test to enable actions.\n\nPage Up and Page Down switch views. Other pages stay active. F2 opens diagnostics."),"MiVol   /   Layout MIDI");
                return;
            }
            ControlLayout nextLayout=null;
            inDialog=true; ResetInput();
            try {
                using(guide=new Guide(this,selectedPort)) {
                    guide.ShowDialog(this);
                    if(guide.Customize)nextLayout=guide.CustomDraft();
                    if(guide.Dismissed) { L.Guided=true;if(monitor)L.PendingTest=true;L.Save(); }
                }
            } finally {
                guide=null; inDialog=false; demo=-1;
                if(midi.Port!=profile.Port)Reconnect(profile.Port);
                ResetInput(); UpdateLevels(); Invalidate();
            }
            if(nextLayout!=null)OpenLayout(nextLayout);
        }
        void Reconnect(string port,bool explicitChoice=false) {
            midi.Reconnect(port,explicitChoice);
            if(Hosted && inDialog)Request(new {op="learn",slot=0,name=port,raw=layoutEditor!=null,confirm=explicitChoice});
            StopFeedback();ResetInput();
        }
        // Keep the entire saved mapping unless a specific replacement is selected.
        static void Configure(Profile p,string port,int choice) {
            p.Port=port;
            if(choice==0)return;
            for(int i=8;i<66;i+=33) {
                var b=p.Slots[i];
                if(b.Target=="master" || b.Target=="softmaster") {
                    if(b.Name=="Master" || b.Name=="Master app")b.Name=choice==2?"Master app":"Master";
                } else b.Name=choice==2?"Master app":"Master";
                b.Target=choice==2?"softmaster":"master"; b.Mode="Direct";
            }
        }

        class ToolWindow:Form {
            protected readonly Desk desk;
            protected readonly Timer pulse=new Timer();
            protected readonly float factor;
            readonly Font heading,body,small;
            protected ToolWindow(Desk owner,int width,int height,int interval,float previewScale=0) {
                desk=owner;
                if(previewScale>0)factor=previewScale;
                else {
                    var area=Screen.FromControl(owner).WorkingArea;
                    factor=Math.Min(owner.overlayDpi,Math.Min((area.Width-36f)/width,(area.Height-78f)/height));
                }
                AutoScaleMode=AutoScaleMode.None;
                BackColor=Bg; ForeColor=Ink; Icon=owner.Icon;
                FormBorderStyle=FormBorderStyle.FixedDialog; ShowInTaskbar=false;
                MaximizeBox=MinimizeBox=false; StartPosition=FormStartPosition.CenterParent;
                ClientSize=new Size(Px(width),Px(height));
                heading=new Font("Segoe UI Semibold",24*factor,GraphicsUnit.Pixel);
                body=new Font("Segoe UI",15*factor,GraphicsUnit.Pixel);
                small=new Font("Segoe UI Semibold",13*factor,GraphicsUnit.Pixel);
                Font=body; pulse.Interval=interval;
                KeyPreview=true;
                KeyDown+=delegate(object sender,KeyEventArgs e) {
                    if(e.KeyCode==Keys.Escape){ e.SuppressKeyPress=true; Close(); }
                };
            }
            protected override void OnHandleCreated(EventArgs e) {
                base.OnHandleCreated(e);int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);
            }
            protected int Px(int n) { return (int)Math.Round(factor*n); }
            protected T Put<T>(T c,int x,int y,int w,int h) where T:Control {
                c.TabIndex=Controls.Count;c.SetBounds(Px(x),Px(y),Px(w),Px(h));Controls.Add(c);return c;
            }
            protected Label LineOfText(string text,int x,int y,int w,int h,Color color,int size=0) {
                return Put(new Label{Text=text,UseMnemonic=false,AutoEllipsis=true,
                    TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,Font=size==1?small:size==2?heading:body},x,y,w,h);
            }
            protected Button ActionButton(string text,int x,int y,int w,Action action,bool primary=false) {
                var b=Put(new Button{FlatStyle=FlatStyle.Flat,Text=text,Cursor=Cursors.Hand,
                    ForeColor=primary?Bg:Ink,BackColor=primary?Mint:Panel},x,y,w,38);
                b.FlatAppearance.BorderSize=0;
                b.Click+=delegate { action(); };return b;
            }
            protected override void Dispose(bool disposing) {
                if(disposing && !IsDisposed) { pulse.Dispose();heading.Dispose();body.Dispose();small.Dispose(); }
                base.Dispose(disposing);
            }
        }

        sealed partial class Guide:StudioToolWindow {
            public void Next() {
                if(page<2) {page++;Render();return;}
                var p=desk.profile;
                if(choice!=0 || p.Port!=selected) {
                    if(choice==1 && desk.audio.Software.Gain<1 && MessageBox.Show(this,
                        L.T("Master app è sotto il 100%. Abbassa il volume fisico prima di ripristinare i livelli delle app. Continuare?",
                            "App master is below 100%. Lower your hardware volume before restoring app levels. Continue?"),
                        "MiVol",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                    if(!File.Exists(Profile.PathName) && !desk.defaultsReady) {
                        MessageBox.Show(this,L.T("Verifica app in corso. Riprova tra poco.","Checking local apps. Try again shortly."),"MiVol");return;
                    }
                    var port=p.Port;var a=p.Slots[8].Copy();var b=p.Slots[41].Copy();
                    try {
                        Configure(p,selected,choice);
                        p.Save(Profile.PathName);
                    } catch(Exception e) {
                        p.Port=port;p.Slots[8]=a;p.Slots[41]=b;
                        MessageBox.Show(this,e.Message,"MiVol");return;
                    }
                    if(!desk.Hosted && !p.Bindings.Any(s=>s.Target=="softmaster"))desk.audio.Software.Restore(desk.audio.Channels);
                }
                Dismissed=true; Close();
            }
        }
    }
}
