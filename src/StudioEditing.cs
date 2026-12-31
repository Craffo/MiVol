using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        sealed partial class LayoutWindow {
            int origin=-1,dropIndex=-1;
            Point grab,landing;
            Rectangle drop;
            bool dropOK;

            void NewLayout(int faders,int knobs,int buttons){
                if(!ConfirmReplace())return;
                var copy=ControlLayout.Create(faders,knobs,buttons,faders+knobs+buttons<=8?5:8);
                copy.Port=draft.Port;
                int preset=faders==5&&buttons==3?1:-1;
                if(preset>=0)StudioGrid.Arrange(copy,preset);
                Replace(copy,0,preset);
            }
            void Replace(ControlLayout copy,int index,int p=-1) {
                if(undo.Count>=20)undo.RemoveAt(0);
                undo.Add(draft);draft=copy;pattern=p;autoFill=false;phase=0;
                Reflow(index);
            }
            void UndoLayout() {
                if(undo.Count==0)return;
                string port=draft.Port;draft=undo[undo.Count-1];undo.RemoveAt(undo.Count-1);
                draft.Port=port;pattern=-1;Reflow(selected);
            }
            void NoSpace(){
                Notice(T("Spazio insufficiente. Aggiungi colonne o passa a «Usa righe» per più pagine.",
                    "Not enough space. Add columns or use rows for more pages."),true);
            }
            void Arrange(int p) {
                var copy=draft.Copy();
                if(StudioGrid.Arrange(copy,p))Replace(copy,selected,p);else NoSpace();
            }
            void Columns(int change) {
                var copy=draft.Copy();
                if(!Free)copy.Columns+=change;
                else if(!StudioGrid.Resize(copy,copy.Columns+change)){NoSpace();return;}
                Replace(copy,selected);
            }
            void RowMode() {
                var copy=draft.Copy();
                if(Free)StudioGrid.Rows(copy);else copy.Items[selected].NewRow=!copy.Items[selected].NewRow;
                Replace(copy,selected);
            }
            void Reorder(int target) {
                if(target==selected||target<0||target>=draft.Items.Count)return;
                var copy=draft.Copy();copy.Move(selected,target);Replace(copy,target);
            }
            void Append(string kind) {
                var copy=draft.Copy();
                if(!Free)copy.Add(kind);
                else if(!StudioGrid.Add(copy,kind)){NoSpace();return;}
                Replace(copy,copy.Items.Count-1);
            }
            void Remove(string kind) {
                int i=Selected!=null&&Selected.Kind==kind?selected:draft.Items.FindLastIndex(a=>a.Kind==kind);
                if(i<0)return;
                var map=draft.Items[i].Map;
                if((map.Input!=""||map.Target!=""||map.Name!="")&&
                    MessageBox.Show(this,T("Rimuovere il controllo e le sue assegnazioni?","Remove control and its mappings?"),
                    "MiVol",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                var copy=draft.Copy();copy.Remove(i);Replace(copy,i);
            }
            void Insert(Point location) {
                var field=StudioPanel.Field(canvas.ClientRectangle);
                if(!field.Contains(location))return;
                int col=(location.X-field.X)*draft.Columns/field.Width;
                int row=(location.Y-field.Y)*5/field.Height*2;
                using(var menu=new ContextMenuStrip()) {
                    foreach(string type in new[]{"Fader","Knob","Button"}) {
                        var trial=draft.Copy();
                        if(!StudioGrid.AddAt(trial,type,col,row))continue;
                        menu.Items.Add("+ "+trial.Items.Last().Title,null,delegate {
                            if(phase==0)Replace(trial,trial.Items.Count-1);
                        });
                    }
                    if(menu.Items.Count>0)ShowChoices(menu,24+(int)(location.X/factor),83+(int)(location.Y/factor));
                }
            }
            Rectangle Cell(int i) {return StudioPanel.Cell(canvas.ClientRectangle,model.Cells[i]);}
            int HitCell(Point p) {
                if(model!=null)for(int i=model.Starts[Page];i<model.Starts[Page+1];i++)if(Cell(i).Contains(p))return i;
                return -1;
            }
            void ClearDrag(){
                origin=dropIndex=-1;drop=Rectangle.Empty;dropOK=false;canvas.Invalidate();
            }
            void PreviewMove(Point p) {
                if(origin<0)return;
                if(!Free) {
                    int i=HitCell(p);if(i==dropIndex)return;
                    dropIndex=i;dropOK=i>=0;drop=i<0?Rectangle.Empty:Cell(i);
                } else {
                    var item=draft.Items[origin];var r=StudioPanel.Field(canvas.ClientRectangle);
                    int x=item.X+(int)Math.Round((p.X-grab.X)*draft.Columns/(double)r.Width);
                    int y=item.Y+(int)Math.Round((p.Y-grab.Y)*10.0/r.Height);
                    int h=StudioGrid.Height(item.Kind);
                    var to=new Point(x,y);if(to==landing && !drop.IsEmpty)return;
                    landing=to;
                    dropOK=x>=0 && x<draft.Columns && y>=0 && y+h<=10 && StudioGrid.Move(draft.Copy(),origin,x,y);
                    drop=StudioPanel.Cell(canvas.ClientRectangle,new Rectangle(32+1104*x/draft.Columns,154+y*44,1104/draft.Columns-12,h*44-12));
                }
                canvas.Invalidate();
            }
            void BindCanvas() {
                canvas.Paint+=delegate(object sender,PaintEventArgs e) {
                    StudioPanel.Draw(e.Graphics,canvas.ClientRectangle,draft,model,Page,phase,selected,
                        session.Listening,session.Conflict,session.Values,session.Tested,
                        phase==3?session.Active:-1,drop,dropOK);
                };
                canvas.MouseDown+=delegate(object sender,MouseEventArgs e) {
                    tabs[phase].Focus();
                    int i=HitCell(e.Location);
                    if(i<0){if(phase==0&&Free&&e.Button==MouseButtons.Left)Insert(e.Location);return;}
                    if(e.Button==MouseButtons.Right){selected=i;Phase(2);Assign();return;}
                    if(e.Button!=MouseButtons.Left)return;
                    SelectItem(i);
                    if(phase==0){origin=i;grab=e.Location;canvas.Capture=true;}
                };
                canvas.MouseMove+=delegate(object sender,MouseEventArgs e){PreviewMove(e.Location);};
                canvas.MouseUp+=delegate(object sender,MouseEventArgs e) {
                    if(origin<0)return;
                    PreviewMove(e.Location);var item=Selected;
                    bool moved=dropOK;int target=dropIndex;var pos=landing;
                    ClearDrag();canvas.Capture=false;
                    if(!moved)return;
                    if(!Free)Reorder(target);
                    else if(item.X!=pos.X||item.Y!=pos.Y)MoveCell(pos.X,pos.Y);
                };
                canvas.MouseCaptureChanged+=delegate{if(!canvas.Capture)ClearDrag();};
                canvas.DoubleClick+=delegate {if(phase==2 && selected>=0)Assign();};
            }
            void MoveCell(int x,int y) {
                var copy=draft.Copy();
                if(StudioGrid.Move(copy,selected,x,y))Replace(copy,selected);
                else Notice(T("Posizione occupata o fuori griglia. Prova un altro spazio.","Occupied or outside the grid. Try another position."),true);
            }
            protected override bool ProcessCmdKey(ref Message msg,Keys key) {
                if(origin>=0 && key==Keys.Escape){ClearDrag();canvas.Capture=false;return true;}
                if(!ports.ContainsFocus && !(ActiveControl is TextBoxBase)) {
                    if(phase==0&&key==(Keys.Control|Keys.Z)){UndoLayout();return true;}
                    if(selected>=0) {
                        if(phase==0 && key==Keys.Delete){Remove(Selected.Kind);return true;}
                        if(key==Keys.Left||key==Keys.Right){SelectItem(selected+(key==Keys.Left?-1:1));return true;}
                        if(key==Keys.PageDown || key==Keys.PageUp) {
                            int target=Page+(key==Keys.PageDown?1:-1);
                            if(target>=0&&target<model.Pages)SelectItem(model.Starts[target]);
                            return true;
                        }
                        if(phase==0&&Free&&(key&Keys.Modifiers)==Keys.Control){
                            var code=key&Keys.KeyCode;
                            int x=code==Keys.Left?-1:code==Keys.Right?1:0,y=code==Keys.Up?-1:code==Keys.Down?1:0;
                            if(x!=0||y!=0){MoveCell(Selected.X+x,Selected.Y+y);return true;}
                        }
                    }
                }
                return base.ProcessCmdKey(ref msg,key);
            }
        }
    }
}
