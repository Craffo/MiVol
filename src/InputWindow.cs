using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        void OpenInputs() {
            if(inDialog)return;
            bool primary,diagnostics;
            inDialog=true;ResetInput();
            try {
                using(var window=new InputWindow(this)) {
                    window.ShowDialog(this);primary=window.Primary;diagnostics=window.Diagnostics;
                }
            } finally {inDialog=false;ResetInput();UpdateLevels();Invalidate();}
            if(primary)OpenLayout();
            else if(diagnostics)OpenInspector();
        }

        internal sealed class InputWindow:Form {
            const int FrameW=904,FrameH=578,Rows=1+Profile.ExtraCount;
            readonly Desk desk;
            readonly Timer pulse;
            readonly ToolTip tip;
            readonly StudioInputCard[] cards=new StudioInputCard[Rows];
            readonly Button[] edit=new Button[Rows],remove=new Button[Rows];
            readonly Label note,total;
            readonly Font body,strong,heading,small;
            readonly float factor;
            readonly bool hc=SystemInformation.HighContrast;
            internal bool Primary,Diagnostics;
            Color Fore {get{return hc?SystemColors.ControlText:StudioChrome.Ink;}}
            Color Subtle {get{return hc?SystemColors.ControlText:StudioChrome.Dim;}}
            int Px(int n) {return (int)Math.Round(factor*n);}
            static string T(string it,string en){return L.T(it,en);}
            TControl Put<TControl>(TControl item,int x,int y,int w,int h) where TControl:Control {
                item.TabIndex=Controls.Count;
                item.SetBounds(Px(x),Px(y),Px(w),Px(h));Controls.Add(item);return item;
            }
            Label Line(string text,int x,int y,int w,int h,Font font,bool dim=false){
                return Put(new Label{Text=text,UseMnemonic=false,BackColor=Color.Transparent,ForeColor=dim?Subtle:Fore,
                    Font=font,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);
            }
            Button Key(string text,int x,int y,int w,Action action,bool dark=false){
                Button b=hc?new Button{FlatStyle=FlatStyle.System}:new StudioButton{Dark=dark};
                b.Font=strong;b.Text=text;b.Cursor=Cursors.Hand;
                b.Click+=delegate{action();};
                return Put(b,x,y,w,42);
            }

            // Positive previewScale selects a passive, completely isolated instance.
            // No Desk, MIDI handles, timers, screen enumeration or profile I/O required.
            internal InputWindow(Desk owner,float previewScale=0) {
                if(previewScale>0)factor=previewScale;
                else {
                    if(owner==null)throw new ArgumentNullException("owner");
                    desk=owner;
                    var area=Screen.FromControl(owner).WorkingArea;
                    factor=Math.Max(.75f,Math.Min(owner.overlayDpi,Math.Min((area.Width-36f)/FrameW,(area.Height-78f)/FrameH)));
                    Icon=owner.Icon;
                    tip=new ToolTip{ShowAlways=true,InitialDelay=450,ReshowDelay=100};
                }
                AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
                FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowInTaskbar=false;
                StartPosition=FormStartPosition.CenterParent;
                body=new Font("Segoe UI",15*factor,GraphicsUnit.Pixel);
                strong=new Font("Segoe UI Semibold",15*factor,GraphicsUnit.Pixel);
                heading=new Font("Segoe UI Semibold",24*factor,GraphicsUnit.Pixel);
                small=new Font("Segoe UI",14*factor,GraphicsUnit.Pixel);
                Font=body;ForeColor=Fore;BackColor=hc?SystemColors.Control:StudioChrome.Paper;
                ClientSize=new Size(Px(FrameW),Px(FrameH));
                string title=T("Controller MIDI","MIDI controllers");
                Text="MiVol   /   "+title;
                SuspendLayout();
                Line(title,74,11,483,43,heading);
                total=Line("",560,12,320,43,strong,true);
                total.TextAlign=ContentAlignment.MiddleRight;
                Line(T("Il mixer mostra l’ingresso principale. Durante la configurazione, le azioni di tutti gli ingressi sono sospese.",
                    "The mixer shows the primary input. Actions on all inputs are paused during setup."),24,73,856,29,body,true);

                for(int i=0;i<Rows;i++) {
                    int slot=i,y=112+95*i;
                    cards[i]=Put(new StudioInputCard(i,factor),24,y,574,84);
                    edit[i]=Key("",613,y+20,267,delegate{ConfigureSlot(slot);},i==0);
                    if(i>0)remove[i]=Key(T("Rimuovi","Remove"),762,y+20,118,delegate{Remove(slot);});
                }
                note=Line("",24,503,565,61,small,true);
                Key(T("Diagnostica   F2","Diagnostics   F2"),613,513,153,OpenDiagnostics);
                CancelButton=Key(T("Chiudi","Close"),774,513,106,Close,true);
                ResumeLayout(false);
                if(desk!=null) {
                    pulse=new Timer{Interval=450};
                    pulse.Tick+=delegate{RefreshState();};RefreshState();pulse.Start();
                }
            }

            internal void Preview(Profile sample,string[] names,bool[] online,bool[] conflicts,bool testing,bool failed=false) {
                if(desk!=null)throw new InvalidOperationException("Not a preview");
                int connected=0,configured=0;bool verify=false;
                for(int i=0;i<Rows;i++)
                    SetRow(i,sample,names[i],online[i],conflicts[i],failed,ref connected,ref configured,ref verify);
                Summary(connected,configured,verify,testing,failed);
            }
            void RefreshState() {
                int connected=0,configured=0;bool verify=false;
                for(int i=0;i<Rows;i++) {
                    var input=i==0?desk.midi:desk.extras[i-1]==null?null:desk.extras[i-1].Midi;
                    SetRow(i,desk.profile,input==null?"":input.Status,input!=null&&input.Online,
                        input!=null&&input.NeedsConfirmation,desk.linkFailed,ref connected,ref configured,ref verify);
                }
                Summary(connected,configured,verify,desk.monitor,desk.linkFailed);
            }
            void SetRow(int i,Profile profile,string live,bool online,bool conflict,bool failed,
                ref int connected,ref int configured,ref bool verify) {
                bool mini=i==0&&!profile.Custom;
                var layout=i==0?(mini?null:profile.Layout):profile.Additional[i-1];
                bool empty=i>0&&layout==null;
                var status=empty?StudioInputCard.State.Available:failed?StudioInputCard.State.Unavailable:
                    conflict?StudioInputCard.State.Conflict:online?StudioInputCard.State.Online:StudioInputCard.State.Offline;
                if(!empty)configured++;
                if(status==StudioInputCard.State.Online)connected++;
                if(status==StudioInputCard.State.Conflict)verify=true;

                string port=i==0?profile.CurrentPort:empty?"":layout.Port;
                string name=empty?T("Ingresso libero","Available input"):
                    status==StudioInputCard.State.Online&&!String.IsNullOrWhiteSpace(live)?live:
                    !String.IsNullOrWhiteSpace(port)?port:mini?"X-TOUCH MINI   /   Auto":T("Scegli una porta","Choose a port");
                string state;
                switch(status) {
                    case StudioInputCard.State.Available:
                        state=T("Aggiungi un controller con MIDI Learn o dalla libreria.","Add a controller with MIDI Learn or from the library.");
                        break;
                    case StudioInputCard.State.Conflict:
                        state=T("Porta ambigua   /   Verifica con F2","Ambiguous port   /   Check with F2");
                        break;
                    case StudioInputCard.State.Unavailable:
                        state=T("Motore scollegato","Engine offline");
                        break;
                    case StudioInputCard.State.Offline:
                        state=String.IsNullOrWhiteSpace(live)||live==name?"Offline":live;
                        break;
                    default:
                        if(mini)state="Online   /   Layer A + B";
                        else {
                            int count=layout.Items.Count;
                            string caption=String.IsNullOrWhiteSpace(layout.DisplayName)||layout.DisplayName==name?"":"   /   "+layout.DisplayName;
                            state="Online   /   "+count+(count==1?T(" controllo"," control"):T(" controlli"," controls"))+caption;
                        }
                        break;
                }
                cards[i].Describe(status,name,state,mini,layout);
                string text=i==0?"Layout   F3":empty?T("+  Aggiungi controller","+  Add controller"):T("Configura","Configure");
                string access=cards[i].AccessibleName+"   "+state;
                if(edit[i].Text!=text)edit[i].Text=text;
                if(edit[i].AccessibleDescription!=access){
                    edit[i].AccessibleName=text+"   "+cards[i].AccessibleName;
                    edit[i].AccessibleDescription=access;
                    if(tip!=null)tip.SetToolTip(cards[i],name+Environment.NewLine+state);
                }
                if(i==0)return;
                edit[i].Width=Px(empty?267:141);
                remove[i].Visible=!empty;
                string removeName=remove[i].Text+"   "+cards[i].AccessibleName;
                if(remove[i].AccessibleName!=removeName)remove[i].AccessibleName=removeName;
            }
            void Summary(int connected,int configured,bool verify,bool testing,bool failed){
                total.Text=connected+" / "+Rows+T(" ingressi online"," inputs online");
                note.ForeColor=!hc&&(verify||failed)?StudioChrome.Error:Subtle;
                note.Text=failed?T("Chiudi questa finestra e premi Ricollega sul mixer per ripristinare il motore.",
                    "Close this window and press Reconnect in the mixer to restore the engine."):
                    verify?T("Lascia collegato solo il controller desiderato. Apri Diagnostica e premi Ricollega.",
                        "Leave only the intended controller connected. Open Diagnostics and press Reconnect."):
                    testing?T("Prova MIDI attiva per tutti i controller. Verifica i segnali in Diagnostica, poi premi Termina prova nel mixer.",
                        "All controllers are in MIDI test. Check signals in Diagnostics, then select End test in the mixer."):
                    connected!=configured?T("Controlla la porta dell’ingresso offline. Le assegnazioni restano salvate anche se il dispositivo è scollegato.",
                        "Check the offline input’s port. Mappings stay saved while the device is disconnected."):
                    T("Usa una porta diversa per ogni controller. Quando salvi, tutti gli ingressi passano in Prova MIDI.",
                        "Use a different port for each controller. Saving puts all inputs in MIDI test.");
            }
            protected override bool ProcessCmdKey(ref Message msg,Keys key) {
                if(key==Keys.F3){ConfigureSlot(0);return true;}
                if(key==Keys.F2){OpenDiagnostics();return true;}
                return base.ProcessCmdKey(ref msg,key);
            }
            void OpenDiagnostics() {
                if(desk==null)return;
                Diagnostics=true;Close();
            }
            void ConfigureSlot(int i) {
                if(desk==null)return;
                if(i==0){Primary=true;Close();return;}
                int slot=i-1;
                var input=desk.Extra(slot);
                pulse.Stop();
                try {
                    using(desk.layoutEditor=new LayoutWindow(desk,slot)) {
                        if(desk.layoutEditor.ShowDialog(this)==DialogResult.OK)desk.RequireTest(false);
                    }
                } finally {
                    desk.layoutEditor=null;
                    input.Bind(desk.profile.Additional[slot],false);
                    RefreshState();pulse.Start();
                }
            }
            void Remove(int i) {
                if(desk==null||i<=0||i>=Rows||desk.profile.Additional[i-1]==null)return;
                string heading="IN "+(i+1).ToString("00")+"    /    "+desk.profile.Additional[i-1].Port;
                if(MessageBox.Show(this,T("Rimuovere il layout e tutte le assegnazioni di questo ingresso?",
                    "Remove this input’s layout and all its mappings?"),heading,MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                try {desk.profile.SaveAdditional(i-1,null);}
                catch(Exception e){MessageBox.Show(this,e.Message,"MiVol");return;}
                desk.Extra(i-1).Bind(null,false);desk.RequireTest(false);RefreshState();
                edit[i].Focus();
            }
            protected override void OnPaintBackground(PaintEventArgs e) {
                if(body==null || ClientSize.Width<1 || ClientSize.Height<1){base.OnPaintBackground(e);return;}
                var g=e.Graphics;
                if(hc)base.OnPaintBackground(e);
                else using(var metal=new LinearGradientBrush(ClientRectangle,Color.FromArgb(230,233,235),Color.FromArgb(193,199,205),35f))
                    g.FillRectangle(metal,ClientRectangle);
                using(var pen=new Pen(hc?SystemColors.ControlText:Color.FromArgb(58,36,45,54))){
                    foreach(int row in new[]{65,496}){
                        g.DrawLine(pen,Px(24),Px(row),Px(880),Px(row));
                        if(!hc)g.DrawLine(Pens.WhiteSmoke,Px(24),Px(row)+1,Px(880),Px(row)+1);
                    }
                }
                var saved=g.Save();
                g.ScaleTransform(factor,factor);g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var paint=new SolidBrush(Fore))for(int i=0;i<5;i++){
                    int x=28+i*7,y=22+(i==1?-7:i==3?8:i==4?-3:0);
                    g.FillPolygon(paint,new[]{new Point(x,y),new Point(x+5,y),new Point(x,y+21),new Point(x-5,y+21)});
                }
                g.Restore(saved);
            }
            protected override void Dispose(bool disposing) {
                if(disposing && !IsDisposed) {
                    if(pulse!=null)pulse.Dispose();
                    if(tip!=null)tip.Dispose();
                    if(body!=null)body.Dispose();
                    if(heading!=null)heading.Dispose();
                    if(small!=null)small.Dispose();
                    if(strong!=null)strong.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
