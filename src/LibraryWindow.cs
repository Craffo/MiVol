using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed class LibraryWindow:ToolWindow {
            readonly ControllerLibrary library;
            readonly ControlLayout draft;
            readonly ListBox list;
            readonly Label title,source,details,message;
            readonly PictureBox map;
            readonly Button use,delete,online,local,close;
            readonly TextBox filter;
            string[] community;
            string remoteId;
            ControllerTemplate preview;
            bool busy;
            int page;
            internal ControllerTemplate Chosen;
            internal LibraryWindow(Desk d,ControllerLibrary catalog,ControlLayout current,int observed=-1):base(d,852,554,500) {
                Text="MiVol   /   "+L.T("Libreria controller","Controller library");
                library=catalog;draft=current;
                LineOfText(L.T("Profili controller","Controller profiles"),24,14,282,46,Ink,2);
                ActionButton(L.T("Condividi layout","Share layout"),310,18,154,delegate {
                    using(var window=new ContributionWindow(desk,draft,true,observed,ReportModel(draft.Port)))
                        window.ShowDialog(this);
                });
                local=ActionButton(L.T("Sul PC","On this PC"),474,18,142,ShowLocal);
                online=ActionButton("Community   ↗",626,18,200,delegate {Download(null);});
                filter=Put(new TextBox{BackColor=Panel,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle,
                    AccessibleName=L.T("Cerca profilo","Search profiles")},24,86,306,30);
                LineOfText(L.T("CERCA","SEARCH"),24,60,280,23,Dim,1);
                filter.TextChanged+=delegate {Populate(null);};
                list=Put(new ListBox{BackColor=Panel,ForeColor=Ink,BorderStyle=BorderStyle.None,
                    IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=Px(45),
                    AccessibleName=L.T("Profili","Profiles")},24,125,306,274);
                list.DrawItem+=DrawEntry;
                list.SelectedIndexChanged+=delegate {page=0;preview=list.SelectedItem as ControllerTemplate;remoteId=list.SelectedItem as string;Render();};
                title=LineOfText("",356,70,470,40,Ink,2);
                source=LineOfText("",357,115,470,28,Mint,1);
                map=Put(new PictureBox{BackColor=Panel},356,155,470,148);
                map.Paint+=DrawPreview;
                map.Cursor=Cursors.Hand;
                map.Click+=delegate {
                    if(preview==null)return;
                    page=(page+1)%new LayoutGrid(preview.Layout).Pages;Render();
                };
                details=LineOfText("",356,310,470,89,Dim);
                message=LineOfText("",24,408,802,60,Dim);
                ActionButton(L.T("Importa…","Import…"),24,490,128,Import);
                ActionButton(L.T("Esporta layout…","Export layout…"),162,490,170,Export);
                delete=ActionButton(L.T("Rimuovi","Remove"),346,490,108,Remove);
                delete.ForeColor=Red;
                close=ActionButton(L.T("Chiudi","Close"),466,490,106,Close);
                use=ActionButton("",582,490,244,UseSelected,true);
                ShowLocal();
            }
            void DrawEntry(object sender,DrawItemEventArgs e) {
                if(e.Index<0)return;
                object entry=list.Items[e.Index];var c=entry as ControllerTemplate;
                bool selected=(e.State&DrawItemState.Selected)!=0;
                using(var brush=new SolidBrush(selected?C(0x22423e):Panel))e.Graphics.FillRectangle(brush,e.Bounds);
                string name=c==null?entry.ToString().Replace("-"," "):c.Model;
                if(c!=null && c.Matches(draft.Port))name="●  "+name;
                var r=e.Bounds;r.Inflate(-Px(10),0);
                TextRenderer.DrawText(e.Graphics,name,Font,r,selected?Mint:Ink,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
            void DrawPreview(object sender,PaintEventArgs e) {
                if(preview==null)return;
                var grid=new LayoutGrid(preview.Layout);
                for(int i=grid.Starts[page];i<grid.Starts[page+1];i++) {
                    var r=grid.Cells[i];var cell=preview.Layout.Items[i];
                    int x=Px(13)+(r.X-32)*Px(444)/1092,y=Px(11)+(r.Y-154)*Px(126)/428;
                    int w=r.Width*Px(444)/1092,h=r.Height*Px(126)/428;
                    e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using(var fill=new SolidBrush(Edge))e.Graphics.FillRectangle(fill,x,y,w,h);
                    int cx=x+w/2,cy=y+h/2;
                    using(var pen=new Pen(cell.Kind=="Fader"?Mint:cell.Kind=="Knob"?Tint[2]:Amber,Math.Max(1,Px(2)))) {
                        if(cell.Kind=="Fader") {
                            e.Graphics.DrawLine(pen,cx,y+Px(6),cx,y+h-Px(6));
                            e.Graphics.DrawRectangle(pen,cx-Px(8),cy-Px(2),Px(16),Px(4));
                        } else if(cell.Kind=="Knob") {
                            int rad=Math.Min(Px(14),Math.Min(w,h)/3);
                            e.Graphics.DrawArc(pen,cx-rad,cy-rad,rad*2,rad*2,135,270);
                        } else e.Graphics.DrawLine(pen,cx-Px(6),cy,cx+Px(6),cy);
                    }
                }
            }
            void ShowLocal() {
                community=null;filter.Clear();Populate(null);
                message.ForeColor=library.Skipped>0?Amber:Dim;
                message.Text=library.Skipped>0?L.T("File locali non validi ignorati   ·   ","Skipped invalid local files   ·   ")+library.Skipped:
                    L.T("I profili condivisi contengono solo controlli MIDI. Community consulta GitHub su richiesta.",
                        "Shared profiles only contain MIDI controls. Community connects to GitHub on request.");
            }
            void Populate(ControllerTemplate select) {
                string query=filter.Text.Trim();
                list.BeginUpdate();list.Items.Clear();preview=null;remoteId=null;
                if(community==null) {
                    foreach(var c in library.All.OrderByDescending(c=>c.Matches(draft.Port)).ThenBy(c=>c.Model))
                        if(c.Title.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(c);
                } else foreach(var slug in community)
                    if(slug.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(slug);
                if(list.Items.Count>0)list.SelectedIndex=select!=null && list.Items.Contains(select)?list.Items.IndexOf(select):0;
                list.EndUpdate();Render();
            }
            void Render() {
                local.ForeColor=community==null?Mint:Ink;online.ForeColor=community!=null?Mint:Ink;
                use.Enabled=!busy && (preview!=null || remoteId!=null);
                use.Text=preview!=null?L.T("Usa nel layout","Use in layout"):L.T("Scarica anteprima","Download preview");
                delete.Visible=preview!=null && preview.LocalFile!=null;
                map.Invalidate();
                if(preview==null) {
                    title.Text=remoteId!=null?remoteId.Replace("-"," "):L.T("Nessun risultato","No results");
                    source.Text=remoteId==null?"":"GitHub   /   Craffo/MiVol";
                    details.Text=remoteId==null?"":L.T("Scarica per controllare modello, modalità e disposizione prima di aggiungerlo.","Preview the model, mode and layout before adding it.");
                    return;
                }
                var layout=preview.Layout;
                title.Text=preview.Model;
                source.Text=(remoteId!=null?"Community":preview.LocalFile==null?L.T("Incluso","Built in"):L.T("Locale","Local"))+"   /   "+preview.Mode;
                var items=layout.Items;int pages=new LayoutGrid(layout).Pages;
                details.Text=items.Count(i=>i.Kind=="Fader")+" fader    ·    "+items.Count(i=>i.Kind=="Knob")+L.T(" manopole"," knobs")+
                    "    ·    "+items.Count(i=>i.Kind=="Button")+L.T(" tasti"," buttons")+
                    "\n"+items.Count(i=>i.Map.Input!="")+" / "+items.Count+L.T(" indirizzi MIDI"," MIDI addresses")+"    ·    "+
                    L.T("Pagina ","Page ")+(page+1)+" / "+pages+(pages>1?L.T("   ·   Clic per sfogliare","   ·   Click to browse"):"")+
                    "\n"+(preview.Ports.Length==0?L.T("Scelta manuale","Manual selection"):L.T("Porte   ·   ","Ports   ·   ")+String.Join(", ",preview.Ports));
            }
            void Error(Exception ex) {message.ForeColor=Red;message.Text=ex.Message;}
            void Import() {
                using(var file=new OpenFileDialog{Filter=L.T("Controller MiVol (*.json)|*.json","MiVol controller (*.json)|*.json")}) {
                    if(file.ShowDialog(this)!=DialogResult.OK)return;
                    try {
                        var item=library.Install(ControllerTemplate.Load(file.FileName));
                        ShowLocal();Populate(item);
                        message.Text=L.T("Profilo aggiunto sul PC. Usa nel layout per provarlo.","Added locally. Choose Use in layout to test it.");
                    } catch(Exception ex){Error(ex);}
                }
            }
            void Export() {
                using(var form=new ShareWindow(desk,draft,library)) {
                    if(form.ShowDialog(this)!=DialogResult.OK)return;
                    ShowLocal();Populate(form.Saved);
                    message.Text=L.T("File esportato e aggiunto alla libreria locale. Nessun caricamento automatico.","Exported and added locally. Nothing was uploaded.");
                }
            }
            void Remove() {
                if(preview==null || preview.LocalFile==null || MessageBox.Show(this,L.T("Rimuovere la copia dalla libreria locale?","Remove the local library copy?"),
                    "MiVol",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                try {library.Remove(preview);ShowLocal();} catch(Exception ex){Error(ex);}
            }
            void UseSelected() {
                if(preview==null) {if(remoteId!=null)Download(remoteId);return;}
                try {Chosen=remoteId==null?preview:library.Install(preview);DialogResult=DialogResult.OK;}
                catch(Exception ex) {Error(ex);}
            }
            void Download(string slug) {
                if(busy)return;
                busy=true;
                foreach(Control c in Controls)if(c is Button && c!=close)c.Enabled=false;
                filter.Enabled=list.Enabled=false;
                message.ForeColor=Mint;message.Text=L.T("Lettura da GitHub…","Reading from GitHub…");
                ThreadPool.QueueUserWorkItem(delegate {
                    string[] names=null;ControllerTemplate item=null;
                    try {
                        string json=CommunityCatalog.Fetch(slug);
                        if(slug==null)names=CommunityCatalog.Names(json);else item=ControllerTemplate.Parse(json);
                    } catch(Exception) {}
                    try {BeginInvoke(new Action(delegate {
                        if(IsDisposed)return;
                        busy=false;foreach(Control c in Controls)c.Enabled=true;
                        bool ok=names!=null || item!=null;
                        if(names!=null){community=names;filter.Clear();Populate(null);}
                        if(item!=null){page=0;preview=item;}
                        message.ForeColor=ok?Dim:Amber;
                        message.Text=ok?L.T("GitHub   ·   Usa nel layout aggiunge una copia locale. Verifica gli indirizzi in Prova MIDI.",
                            "GitHub   ·   Use in layout adds a local copy. Verify addresses in MIDI test."):
                            L.T("Catalogo non disponibile o file non valido. Puoi usare la libreria locale e importare da file.",
                                "Catalogue unavailable or invalid file. Local profiles and file import remain available.");
                        Render();
                    }));} catch(InvalidOperationException) {}
                });
            }
        }

        sealed class ShareWindow:ToolWindow {
            internal ControllerTemplate Saved;
            public ShareWindow(Desk d,ControlLayout layout,ControllerLibrary library):base(d,578,426,500) {
                Text="MiVol   /   "+L.T("Esporta controller","Export controller");
                LineOfText(L.T("Condividi il layout","Share your layout"),24,12,530,48,Ink,2);
                var model=Field(L.T("Marca e modello","Make and model"),66);
                var mode=Field(L.T("Modalità o variante","Mode or variant"),130);
                var port=Field(L.T("Nome porta per il riconoscimento automatico (facoltativo)","Port alias for automatic detection (optional)"),194);
                mode.MaxLength=48;mode.Text="MIDI";
                var note=LineOfText(L.T("Include disposizione e dati MIDI. App, scorciatoie, nomi dei controlli e porta locale rimangono privati. I campi qui sopra saranno pubblici se condividi il file.",
                    "Includes layout and MIDI data. Apps, shortcuts, control labels and local port stay private. The fields above are public if you share the file."),24,260,526,85,Dim);
                ActionButton(L.T("Annulla","Cancel"),212,362,128,Close);
                ActionButton(L.T("Salva file…","Save file…"),352,362,200,delegate {
                    try {
                        if(String.IsNullOrWhiteSpace(model.Text)) {model.Focus();return;}
                        var aliases=port.Text.Trim()==""?new string[0]:new[]{port.Text.Trim()};
                        string json=ControllerTemplate.Export(layout,model.Text.Trim(),mode.Text.Trim(),aliases);
                        using(var file=new SaveFileDialog{Filter="MiVol controller (*.mivol.json)|*.mivol.json",FileName="controller.mivol.json"}) {
                            if(file.ShowDialog(this)!=DialogResult.OK)return;
                            File.WriteAllText(file.FileName,json,new UTF8Encoding(false));
                            Saved=library.Install(ControllerTemplate.Parse(json));DialogResult=DialogResult.OK;
                        }
                    } catch(Exception ex){note.Text=ex.Message;note.ForeColor=Red;}
                },true);
            }
            TextBox Field(string caption,int y) {
                LineOfText(caption,24,y,530,24,Mint,1);
                return Put(new TextBox{AccessibleName=caption,MaxLength=64,BackColor=Panel,ForeColor=Ink},24,y+26,528,30);
            }
        }
    }
}
