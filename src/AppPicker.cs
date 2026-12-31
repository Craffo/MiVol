using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MiVol {
    sealed class AppPicker : Form {
        const int W=770,H=570,MarginX=24,Span=W-2*MarginX,Rows=6;
        readonly bool group,contrast=SystemInformation.HighContrast;
        readonly string[] audio;
        readonly AppCatalog demo;
        readonly HashSet<string> selected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Missing rows belong to the draft selection, never to the scanned
        // catalogue. They can be removed or recovered by a subsequent scan.
        readonly Dictionary<string,LocalApp> missing=new Dictionary<string,LocalApp>(StringComparer.OrdinalIgnoreCase);
        readonly float factor;
        readonly Font body,strong,heading,small,mono;
        readonly TextBox search;
        readonly ListBox list;
        readonly CheckBox only;
        readonly Label info,empty;
        readonly Button confirm,refresh,removeMissing;
        readonly Rectangle field,display;
        readonly string prompt;
        LocalApp[] apps=new LocalApp[0];
        LocalApp[] choices=new LocalApp[0];
        bool updating,busy;
        public LocalApp[] Selection;

        // Only the edit control belonging to this dialog receives this message.
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr control,int message,IntPtr wParam,string text);
        const int SetCueBanner=0x1501;
        int P(int n){return (int)Math.Round(factor*n);}
        Rectangle Area(int x,int y,int w,int h){return new Rectangle(P(x),P(y),P(w),P(h));}
        Color Ink {get{return contrast?SystemColors.ControlText:StudioChrome.Ink;}}
        Color Dim {get{return contrast?SystemColors.ControlText:StudioChrome.Dim;}}
        Color Paper {get{return contrast?SystemColors.Window:Color.FromArgb(244,246,248);}}
        Color TextInk {get{return contrast?SystemColors.WindowText:StudioChrome.Ink;}}
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.TabIndex=Controls.Count;c.Bounds=Area(x,y,w,h);Controls.Add(c);return c;
        }
        Button Key(string title,int x,int y,int w,bool primary,Action click) {
            Button key=contrast?new Button{FlatStyle=FlatStyle.System}:new StudioButton{Dark=primary};
            key.Text=title;key.Font=strong;key.Click+=delegate {click();};
            return Put(key,x,y,w,42);
        }
        public AppPicker(bool multiple,string[] initial,string[] audioKeys)
            :this(multiple,initial,audioKeys,null,1,true){}
        internal AppPicker(bool multiple,string[] initial,string[] audioKeys,AppCatalog demo,float scale)
            :this(multiple,initial,audioKeys,demo??new AppCatalog(),scale,false){}
        AppPicker(bool multiple,string[] initial,string[] audioKeys,AppCatalog sample,float scale,bool live) {
            group=multiple;audio=audioKeys??new string[0];demo=sample;
            if(initial!=null)selected.UnionWith(initial.Where(k=>!String.IsNullOrWhiteSpace(k)));
            // Switching from a group to a fixed app needs an explicit choice.
            if(!group && selected.Count>1)selected.Clear();
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
            MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            Text=group?L.T("MiVol   /   Gruppo di app","MiVol   /   App group"):L.T("MiVol   /   Scegli app","MiVol   /   Choose app");
            if(live){
                var work=Screen.FromPoint(Cursor.Position).WorkingArea;
                using(var gfx=CreateGraphics())scale=Math.Min(gfx.DpiX/96f,Math.Min((work.Width-40f)/W,(work.Height-90f)/H));
            }
            factor=Math.Min(5f,Math.Max(.75f,scale));
            body=new Font("Segoe UI",15*factor,GraphicsUnit.Pixel);
            strong=new Font("Segoe UI Semibold",15*factor,GraphicsUnit.Pixel);
            small=new Font("Segoe UI Semibold",13*factor,GraphicsUnit.Pixel);
            mono=new Font("Consolas",13*factor,GraphicsUnit.Pixel);
            heading=new Font("Segoe UI Semibold",24*factor,GraphicsUnit.Pixel);
            Font=body;ForeColor=Ink;BackColor=contrast?SystemColors.Control:StudioChrome.Paper;
            ClientSize=new Size(P(W),P(H));
            SuspendLayout();

            field=Area(24,79,505,42);
            display=Area(24,444,Span,52);
            prompt=L.T("Cerca per nome o eseguibile","Find by name or executable");
            search=Put(new TextBox{BorderStyle=BorderStyle.None,Font=body,BackColor=Paper,ForeColor=TextInk,
                AccessibleName=prompt,AccessibleDescription="Ctrl+F"},62,88,397,28);
            search.Top=field.Top+(field.Height-search.Height)/2;
            if(live)search.HandleCreated+=delegate {SendMessage(search.Handle,SetCueBanner,new IntPtr(1),prompt);};
            search.GotFocus+=delegate{Invalidate(field);};
            search.LostFocus+=delegate{Invalidate(field);};
            only=Put(new CheckBox{Text=group?L.T("Solo selezionate","Selected only"):L.T("Solo con audio","Audio sessions only"),
                Font=strong,ForeColor=Ink,Cursor=Cursors.Hand,BackColor=Color.Transparent},552,79,194,42);

            // Retain native scrolling, selection, keyboard and accessibility. MultiSimple
            // lets a row click or Space toggle an app without holding Ctrl.
            list=Put(new ListBox{IntegralHeight=false,BorderStyle=BorderStyle.None,Font=body,
                DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=P(46),FormattingEnabled=true,
                SelectionMode=group?SelectionMode.MultiSimple:SelectionMode.One,
                AccessibleName=L.T("Applicazioni","Applications"),BackColor=Paper,ForeColor=TextInk},25,152,Span-2,276);
            list.Height=Rows*list.ItemHeight;
            list.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var app=e.ListItem as LocalApp;
                if(app!=null)e.Value=app.Name+"   "+app.Key+".exe   "+RowStatus(app);
            };
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0 || e.Index>=list.Items.Count)return;
                DrawRow(e.Graphics,(LocalApp)list.Items[e.Index],e.Bounds,(e.State&DrawItemState.Selected)!=0);
                if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
            };
            empty=Put(new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleCenter,
                UseMnemonic=false,BackColor=Paper,ForeColor=TextInk},36,249,698,80);
            empty.BringToFront();
            refresh=Key(L.T("Aggiorna","Refresh"),610,13,136,false,Reload);
            refresh.AccessibleDescription="F5";
            info=Put(new Label{TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,
                Font=small,AutoEllipsis=true,BackColor=Color.Transparent,ForeColor=Dim},24,506,436,53);
            removeMissing=Key("",262,512,198,false,RemoveMissing);
            CancelButton=Key(L.T("Annulla","Cancel"),472,512,127,false,delegate{DialogResult=DialogResult.Cancel;});
            confirm=Key(L.T("Scegli","Select"),609,512,137,true,Confirm);
            AcceptButton=confirm;
            search.TextChanged+=delegate{
                Filter();
                if(!group && !busy && selected.Count==0 && search.TextLength>0 && list.Items.Count==1)
                    list.SelectedIndex=0;
            };
            search.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.KeyCode!=Keys.Down || busy || list.Items.Count==0)return;
                list.Focus();
                if(!group && list.SelectedIndex<0)list.SelectedIndex=0;
                e.SuppressKeyPress=true;
            };
            only.CheckedChanged+=delegate{Filter();};
            list.SelectedIndexChanged+=delegate {SelectionChanged();};
            list.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){
                if(!group && e.Button==MouseButtons.Left && list.IndexFromPoint(e.Location)>=0)Confirm();
            };
            Shown+=delegate {search.Focus();if(live)Reload();};
            if(live){busy=true;UpdateStatus();}else Reload();
            ResumeLayout(false);
        }

        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(field.Contains(e.Location) && e.Button==MouseButtons.Left)search.Focus();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key) {
            if(key==(Keys.Control|Keys.F)){search.Focus();search.SelectAll();return true;}
            if(key==Keys.F5){if(!busy)Reload();return true;}
            if(key==Keys.Enter && search.Focused && !busy && !group && missing.Count==0 && list.Items.Count==1) {
                list.SelectedIndex=0;Confirm();return true;
            }
            if(key==Keys.Escape && search.TextLength>0){search.Clear();search.Focus();return true;}
            if(key==Keys.Up && list.Focused && !group && list.SelectedIndex==0){search.Focus();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        void Confirm() {
            if(busy || !confirm.Enabled || missing.Count>0 || choices.Length!=selected.Count)return;
            Selection=(LocalApp[])choices.Clone();
            DialogResult=DialogResult.OK;
        }
        void Reload() {
            if(demo!=null){LoadApps(demo);return;}
            busy=true;UpdateStatus();
            AppCatalog.Scan(audio,delegate(AppCatalog found) {
                try { BeginInvoke(new Action(delegate {
                    if(!IsDisposed && !Disposing)LoadApps(found);
                })); }catch(InvalidOperationException) {}
            });
        }
        void LoadApps(AppCatalog catalog) {
            foreach(var key in selected){
                if(catalog.Has(key)){missing.Remove(key);continue;}
                if(missing.ContainsKey(key))continue;
                var previous=apps.FirstOrDefault(a=>String.Equals(a.Key,key,StringComparison.OrdinalIgnoreCase));
                missing.Add(key,new LocalApp{Key=key,Name=previous==null?key:previous.Name});
            }
            apps=catalog.Items.OrderByDescending(a=>a.Audio).ThenByDescending(a=>a.Running).ThenBy(a=>a.Name).ToArray();
            busy=false;Filter();
        }
        string RowStatus(LocalApp app) {
            return missing.ContainsKey(app.Key)?L.T("Non rilevata","Not detected"):app.Status;
        }
        void RemoveMissing() {
            if(busy || missing.Count==0)return;
            selected.ExceptWith(missing.Keys);
            missing.Clear();
            Filter();
        }
        void Filter() {
            if(busy || updating)return;
            string q=search.Text.Trim();
            var matches=missing.Values.OrderBy(a=>a.Name).Concat(apps)
                .Where(a=>(!only.Checked || (group?selected.Contains(a.Key):a.Audio)) &&
                (a.Name+" "+a.Key+".exe").IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).ToArray();
            updating=true;list.BeginUpdate();
            try {
                list.Items.Clear();
                list.Items.AddRange(matches);
                int first=-1;
                for(int i=0;i<matches.Length;i++) {
                    if(!selected.Contains(matches[i].Key))continue;
                    list.SetSelected(i,true);
                    if(first<0)first=i;
                    if(!group)break;
                }
                if(matches.Length>0)list.TopIndex=first>=Rows?first-Rows/2:0;
            } finally {list.EndUpdate();updating=false;}
            UpdateStatus();
        }
        void SelectionChanged() {
            if(updating || busy)return;
            if(group) {
                // A filtered-out app remains part of the group.
                foreach(LocalApp app in list.Items)selected.Remove(app.Key);
                foreach(LocalApp app in list.SelectedItems)selected.Add(app.Key);
            } else {
                selected.Clear();
                var app=list.SelectedItem as LocalApp;
                if(app!=null)selected.Add(app.Key);
            }
            int pending=missing.Count;
            foreach(var key in missing.Keys.Where(k=>!selected.Contains(k)).ToArray())missing.Remove(key);
            if(pending!=missing.Count || (group && only.Checked)){Filter();return;}
            UpdateStatus();
        }
        void UpdateStatus() {
            list.Enabled=refresh.Enabled=only.Enabled=!busy;
            choices=apps.Where(a=>selected.Contains(a.Key)).OrderBy(a=>a.Name).ToArray();
            bool unresolved=missing.Count>0;
            confirm.Enabled=!busy && !unresolved && choices.Length==selected.Count &&
                (group?choices.Length>=2:choices.Length==1 && list.SelectedIndex>=0);
            removeMissing.Visible=!busy && unresolved;
            removeMissing.Text=missing.Count>1?L.T("Rimuovi assenti","Remove missing")+" ("+missing.Count+")":L.T("Rimuovi assente","Remove missing");
            info.Width=P(!busy && unresolved?226:436);
            bool none=list.Items.Count==0;
            empty.Visible=none;
            list.TabStop=!none;
            if(busy) {
                info.Text=empty.Text=L.T("Ricerca delle app sul PC…","Searching this PC…");
            } else {
                empty.Text=group && only.Checked && selected.Count==0?
                    L.T("Disattiva «Solo selezionate» per scegliere le app.","Clear Selected only to choose apps."):
                    L.T("Nessun risultato. Cambia filtro o premi Aggiorna.","No results. Change the filter or click Refresh.");
                info.Text=unresolved?L.T("Premi Aggiorna o rimuovi le app non rilevate.","Refresh or remove the missing apps."):
                    apps.Length==0?L.T("Elenco non disponibile. Premi Aggiorna.","App list unavailable. Click Refresh."):
                    group?L.T("Scegli almeno due app. Fai clic o premi Spazio per selezionarle.",
                    "Choose at least two apps. Click or press Space to select them."):
                    L.T("Il volume si attiva quando l’app riproduce audio.","Volume control starts when the app plays audio.");
            }
            list.AccessibleDescription=(group?L.T("Selezionate ","Selected ")+selected.Count+"   ":"")+info.Text+
                (unresolved?"   "+String.Join(", ",missing.Keys):"");
            Invalidate();
        }

        void DrawRow(Graphics g,LocalApp app,Rectangle r,bool chosen) {
            var state=g.Save();
            try {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                bool absent=missing.ContainsKey(app.Key);
                var accent=absent?Color.FromArgb(255,195,116):StudioPanel.TargetTint("app:"+app.Key,app.Key.Length>0?Char.ToUpperInvariant(app.Key[0]):0);
                Color ink=chosen?(contrast?SystemColors.HighlightText:Color.White):TextInk;
                Color dim=contrast?ink:chosen?Color.FromArgb(203,213,225):Dim;
                Color status=contrast?ink:absent?(chosen?accent:StudioChrome.Error):app.Audio?(chosen?Color.FromArgb(128,235,191):StudioChrome.Green):chosen?dim:Dim;
                using(var brush=new SolidBrush(chosen?(contrast?SystemColors.Highlight:StudioChrome.Ink):Paper))
                    g.FillRectangle(brush,r);
                if(!contrast)using(var pen=new Pen(Color.FromArgb(30,90,100,110)))
                    g.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
                int y=r.Top+r.Height/2,x=r.Left+P(group?45:14);
                if(group) {
                    var square=new Rectangle(r.Left+P(13),y-P(8),P(16),P(16));
                    if(contrast)ControlPaint.DrawCheckBox(g,square,chosen?ButtonState.Checked:ButtonState.Normal);
                    else {
                        var fill=chosen?accent:Color.White;
                        StudioChrome.Box(g,square,P(4),fill,fill,chosen?accent:Color.FromArgb(120,130,140));
                        if(chosen)using(var check=new Pen(StudioChrome.Ink,2*factor){LineJoin=LineJoin.Round})
                            g.DrawLines(check,new[]{new Point(square.Left+P(3),y),new Point(square.Left+P(7),y+P(4)),
                                new Point(square.Left+P(13),y-P(4))});
                    }
                }
                // A stable source colour and monogram need no icon reads from executables.
                var tile=new Rectangle(x,y-P(15),P(30),P(30));
                var tileColor=contrast?ink:accent;
                StudioChrome.Box(g,tile,P(8),tileColor,tileColor,contrast?ink:Color.FromArgb(41,32,40,49));
                var initial=String.IsNullOrEmpty(app.Name)?"?":StringInfo.GetNextTextElement(app.Name).ToUpperInvariant();
                StudioChrome.Print(g,initial,strong,tile,contrast?(chosen?SystemColors.Highlight:SystemColors.Window):StudioChrome.Ink,true);
                int start=x+P(42),path=r.Left+P(287),lamp=r.Left+P(527);
                StudioChrome.Print(g,app.Name,strong,new Rectangle(start,r.Top,path-start-P(13),r.Height),ink,false);
                StudioChrome.Print(g,app.Key+".exe",mono,new Rectangle(path,r.Top,lamp-path-P(15),r.Height),dim,false);
                Color led=contrast?ink:absent?status:app.Audio?Color.FromArgb(14,183,123):app.Running?Color.FromArgb(215,145,35):Color.FromArgb(141,150,160);
                using(var spot=new SolidBrush(led))g.FillEllipse(spot,lamp,y-P(4),P(8),P(8));
                StudioChrome.Print(g,RowStatus(app),small,new Rectangle(lamp+P(16),r.Top,r.Right-lamp-P(47),r.Height),status,false);
                if(chosen && !group)using(var check=new Pen(contrast?ink:accent,2*factor){LineJoin=LineJoin.Round})
                    g.DrawLines(check,new[]{new Point(r.Right-P(28),y),new Point(r.Right-P(23),y+P(5)),new Point(r.Right-P(14),y-P(5))});
            } finally {g.Restore(state);}
        }
        void PaintSummary(Graphics g) {
            var count=choices.Length;
            string tag=group?L.T("GRUPPO","GROUP")+"   "+count:L.T("SORGENTE","SOURCE");
            string message=count==0?L.T("Nessuna app selezionata","No app selected"):
                String.Join("    ·    ",choices.Select(a=>a.Name));
            int hidden=Math.Max(0,count-list.SelectedIndices.Count);
            string status=group?(hidden>0?hidden+L.T(" fuori filtro"," hidden"):
                count<2?L.T("Minimo 2","Minimum 2"):L.T("Gruppo pronto","Group ready")):
                hidden>0?L.T("Fuori filtro","Filtered out"):count>0?choices[0].Status:"";
            var tint=count==1?StudioPanel.TargetTint("app:"+choices[0].Key,0):
                count>1?Color.FromArgb(148,236,205):Color.FromArgb(193,204,217);
            if(missing.Count>0){
                tag=missing.Count==1?L.T("ASSENTE","MISSING"):L.T("ASSENTI","MISSING")+"  "+missing.Count;
                message=String.Join("    ·    ",missing.Values.Select(a=>a.Name).OrderBy(n=>n));
                status=group?count+" / "+selected.Count+L.T(" disponibili"," available"):L.T("Non rilevata","Not detected");
                tint=Color.FromArgb(255,195,116);
            }
            if(busy){status="";message=L.T("Aggiornamento…","Refreshing…");}
            var bg=contrast?SystemColors.Window:Color.FromArgb(42,47,54);
            var fg=contrast?SystemColors.WindowText:Color.White;
            StudioChrome.Box(g,display,P(11),bg,contrast?bg:Color.FromArgb(21,24,29),contrast?fg:StudioChrome.Ink);
            StudioChrome.Print(g,tag,mono,Area(28,444,103,52),contrast?fg:tint,true);
            using(var border=new Pen(contrast?fg:Color.FromArgb(65,255,255,255)))
                g.DrawLine(border,P(135),P(457),P(135),P(483));
            StudioChrome.Print(g,message,strong,Area(151,444,status==""?575:424,52),fg,false);
            var statusColor=contrast?fg:hidden>0?Color.FromArgb(255,195,116):tint;
            StudioChrome.Print(g,status,small,Area(582,444,146,52),statusColor,false,true);
        }
        protected override void OnPaintBackground(PaintEventArgs e) {
            var g=e.Graphics;var rect=ClientRectangle;
            if(contrast || rect.Width<1 || rect.Height<1)base.OnPaintBackground(e);
            else using(var metal=new LinearGradientBrush(rect,Color.FromArgb(230,233,235),Color.FromArgb(194,200,206),36f))
                g.FillRectangle(metal,rect);
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var pen=new Pen(contrast?Ink:Color.FromArgb(55,36,45,54))){
                g.DrawLine(pen,P(24),P(66),P(W-24),P(66));
                if(!contrast)g.DrawLine(Pens.WhiteSmoke,P(24),P(66)+1,P(W-24),P(66)+1);
            }
            using(var brush=new SolidBrush(Ink))for(int i=0;i<5;i++){
                int x=28+7*i,y=25+(i==1?-7:i==3?8:i==4?-4:0);
                g.FillPolygon(brush,new[]{new Point(P(x),P(y)),new Point(P(x+5),P(y)),
                    new Point(P(x),P(y+20)),new Point(P(x-5),P(y+20))});
            }
            StudioChrome.Print(g,group?L.T("Gruppo di app","App group"):L.T("Scegli un’app","Choose an app"),
                heading,Area(73,13,328,42),Ink,false);
            int total=apps.Length+missing.Count;
            string count=busy?"":list.Items.Count+" / "+total+L.T(" app",total==1?" app":" apps");
            StudioChrome.Print(g,count,mono,Area(416,13,175,42),Dim,false,true);
            var edge=contrast?Ink:search.Focused?Color.FromArgb(53,91,155):Color.FromArgb(156,164,173);
            StudioChrome.Box(g,field,P(9),Paper,Paper,edge);
            using(var pen=new Pen(contrast?TextInk:Dim,1.8f*factor){EndCap=LineCap.Round}) {
                g.DrawEllipse(pen,P(37),P(92),P(12),P(12));
                g.DrawLine(pen,P(47),P(102),P(53),P(108));
            }
            StudioChrome.Print(g,"Ctrl+F",mono,Area(463,79,61,42),contrast?TextInk:Dim,true);
            StudioChrome.Print(g,"APP",mono,Area(group?112:81,122,189,30),Dim,false);
            StudioChrome.Print(g,L.T("ESEGUIBILE","EXECUTABLE"),mono,Area(312,122,208,30),Dim,false);
            StudioChrome.Print(g,L.T("STATO","STATUS"),mono,Area(552,122,146,30),Dim,false);
            using(var pen=new Pen(contrast?Ink:Color.FromArgb(130,143,156)))
                g.DrawRectangle(pen,list.Left-1,list.Top-1,list.Width+1,list.Height+1);
            PaintSummary(g);
        }

        // Hidden native children skip some WM_PRINTCLIENT content. The offscreen
        // fixture can replay exactly the same owner draw code at the child bounds.
        internal void DrawPreview(Control c,Bitmap bitmap) {
            if(demo==null || (c!=list && c!=search))return;
            using(var g=Graphics.FromImage(bitmap)) {
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                if(c==search){
                    using(var paper=new SolidBrush(Paper))g.FillRectangle(paper,c.Bounds);
                    bool blank=search.TextLength==0;
                    StudioChrome.Print(g,blank?prompt:search.Text,body,c.Bounds,blank&&!contrast?Dim:TextInk,false);
                    return;
                }
                var area=new Rectangle(list.Left,list.Top,list.ClientSize.Width,list.ClientSize.Height);
                g.SetClip(area);
                using(var fill=new SolidBrush(Paper))g.FillRectangle(fill,area);
                int start=Math.Max(0,list.TopIndex);
                for(int n=0;n<Rows && start+n<list.Items.Count;n++){
                    var row=new Rectangle(area.Left,area.Top+n*list.ItemHeight,area.Width,list.ItemHeight);
                    DrawRow(g,(LocalApp)list.Items[start+n],row,list.GetSelected(start+n));
                }
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing && !IsDisposed) {
                if(body!=null)body.Dispose();
                if(strong!=null)strong.Dispose();
                if(small!=null)small.Dispose();
                if(mono!=null)mono.Dispose();
                if(heading!=null)heading.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
