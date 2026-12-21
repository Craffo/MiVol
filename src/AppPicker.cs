using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed class AppPicker : Form {
        readonly TextBox search=new TextBox();
        readonly ListView list=new ListView();
        readonly Label info=new Label();
        readonly Button confirm=new Button(), refresh=new Button();
        readonly HashSet<string> selected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly string[] audio;
        readonly bool group;
        bool updating;
        AppCatalog catalog;
        public LocalApp[] Selection;
        public AppPicker(bool multiple,string[] initial,string[] audioKeys) {
            group=multiple; audio=audioKeys; selected.UnionWith(initial);
            Text=group?L.T("MiVol   /   Gruppo di app","MiVol   /   App group"):L.T("MiVol   /   Scegli app","MiVol   /   Choose app");
            Font=new Font("Segoe UI",10); StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            BackColor=Color.FromArgb(22,25,30); ForeColor=Color.WhiteSmoke; ClientSize=new Size(650,483);
            AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            var dark=Color.FromArgb(38,43,51); var mint=Color.FromArgb(98,236,194);
            var title=new Label{Text=L.T("Cerca per nome o eseguibile","Search by name or executable"),ForeColor=mint};
            title.SetBounds(20,14,610,23);
            search.SetBounds(20,42,486,30); search.BackColor=dark; search.ForeColor=ForeColor; search.BorderStyle=BorderStyle.FixedSingle;
            list.SetBounds(20,85,610,324); list.BackColor=dark; list.ForeColor=ForeColor; list.BorderStyle=BorderStyle.None;
            list.View=View.Details; list.HeaderStyle=ColumnHeaderStyle.Nonclickable;
            list.FullRowSelect=true; list.MultiSelect=false; list.CheckBoxes=group; list.HideSelection=false;
            list.Columns.Add("App",215); list.Columns.Add(L.T("Eseguibile","Executable"),220); list.Columns.Add(L.T("Stato","Status"),148);
            info.SetBounds(20,418,328,56); info.TextAlign=ContentAlignment.MiddleLeft;
            var cancel=new Button{Text=L.T("Annulla","Cancel"),DialogResult=DialogResult.Cancel};
            cancel.SetBounds(358,428,118,36); confirm.SetBounds(488,428,142,36); confirm.Text=L.T("Scegli","Select");
            refresh.SetBounds(518,38,112,34); refresh.Text=L.T("Aggiorna","Refresh");
            foreach(var b in new[]{confirm,refresh,cancel}) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0; b.BackColor=dark; }
            confirm.BackColor=mint; confirm.ForeColor=BackColor;
            Controls.AddRange(new Control[]{title,search,refresh,list,info,cancel,confirm}); AcceptButton=confirm; CancelButton=cancel;
            search.TextChanged+=delegate{ Filter(); };
            search.KeyDown+=delegate(object o,KeyEventArgs e) { if(e.KeyCode==Keys.Down && list.Items.Count>0) { list.Focus(); list.Items[0].Selected=true; e.SuppressKeyPress=true; } };
            list.ItemChecked+=delegate(object o,ItemCheckedEventArgs e) {
                if(updating || !group)return;
                string key=((LocalApp)e.Item.Tag).Key;
                if(e.Item.Checked)selected.Add(key);else selected.Remove(key);
                UpdateStatus();
            };
            list.SelectedIndexChanged+=delegate{
                if(updating || group)return;
                selected.Clear();
                if(list.SelectedItems.Count>0)selected.Add(((LocalApp)list.SelectedItems[0].Tag).Key);
                UpdateStatus();
            };
            list.DoubleClick+=delegate { if(!group && confirm.Enabled)confirm.PerformClick(); };
            confirm.Click+=delegate{
                Selection=catalog.Items.Where(a=>selected.Contains(a.Key)).OrderBy(a=>a.Name).ToArray();
                if(Selection.Length>=(group?2:1))DialogResult=DialogResult.OK;
            };
            refresh.Click+=delegate { Reload(); };
            Shown+=delegate { search.Focus(); Reload(); };
        }
        void Reload() {
            confirm.Enabled=refresh.Enabled=list.Enabled=false;
            info.Text=L.T("Ricerca delle app sul PC…","Searching this PC…"); catalog=null;
            AppCatalog.Scan(audio,delegate(AppCatalog found) {
                try { BeginInvoke(new Action(delegate {
                    if(IsDisposed)return;
                    catalog=found; selected.RemoveWhere(k=>!catalog.Has(k));
                    list.Enabled=refresh.Enabled=true; Filter();
                })); }catch(InvalidOperationException) {}
            });
        }
        void UpdateStatus() {
            if(catalog==null)return;
            confirm.Enabled=group?selected.Count>=2:selected.Count==1;
            info.Text=list.Items.Count==0?L.T("Nessun risultato. Apri l’app e premi Aggiorna.","No matches. Open the app and click Refresh."):
                group?L.T("Selezionate ","Selected ")+selected.Count+L.T(" app   /   Minimo 2"," apps   /   At least 2"):list.Items.Count+L.T(" app   ·   Il volume richiede una sessione audio."," apps   ·   Volume requires an audio session.");
        }
        void Filter() {
            if(catalog==null)return;
            updating=true; list.BeginUpdate();
            try {
                list.Items.Clear();
                string q=search.Text.Trim();
                ListViewItem match=null;
                foreach(var app in catalog.Items.Where(a=>(a.Name+" "+a.Key+".exe").IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0)
                        .OrderByDescending(a=>a.Audio).ThenByDescending(a=>a.Running).ThenBy(a=>a.Name)) {
                    var item=new ListViewItem(new[]{app.Name,app.Key+".exe",app.Status}){Tag=app};
                    list.Items.Add(item);
                    if(selected.Contains(app.Key)) { if(group)item.Checked=true; else match=item; }
                }
                if(!group) {
                    selected.Clear();
                    if(match==null && list.Items.Count==1)match=list.Items[0];
                    if(match!=null) { match.Selected=true; match.EnsureVisible(); selected.Add(((LocalApp)match.Tag).Key); }
                }
            } finally { list.EndUpdate(); updating=false; }
            UpdateStatus();
        }
    }
}
