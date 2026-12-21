using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        int focusId=-1;
        static readonly int[] order={109,110,111,105,102,103,104,101,0,1,2,3,4,5,6,7,8,
            9,10,11,12,13,14,15,16,99,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,108,107,106};
        void Tool(int id,int x,int w,string label,string key,bool icon=false) {
            bool active=id==110 && inspector!=null;
            Box(x,105,w,34,8,hover==id?Edge:active?C(0x203831):Panel,active?Mint:Edge);
            TextAt(label,x+5,121,w-43,14,Ink,"bold");
            TextAt(key,x+w-40,122,34,icon?15:13,Mint,icon?"icon":"mono");
        }
        void ActivateTool(int id) {
            if(inDialog)return;
            switch(id) {
                case 101:Edit(-1);break;
                case 102:case 103:ChangeLayer(id-102);break;
                case 104:editing=!editing;notice="";Invalidate();break;
                case 105:SetMonitor(!monitor);break;
                case 106:OpenLights();break;
                case 107:OpenSequences();break;
                case 108:Background();break;
                case 109:OpenGuide();break;
                case 110:OpenInspector();break;
                case 111:SwitchLanguage();break;
            }
        }
        void ActivateItem(int id,bool space) {
            if(inDialog)return;
            if(id>=101) { ActivateTool(id); return; }
            int slot=id==99?8:id;
            if(space && !editing && slot<17) {
                if(monitor)return;
                if(slot>=9) {
                    var target=profile.Slots[layer*33+slot].Target;
                    if(!target.StartsWith("channel:")) {Edit(layer*33+slot);return;}
                    slot=target[8]-'0';
                }
                Toggle(profile.Slots[layer*33+slot].Target,slot);
            } else Edit(layer*33+slot);
        }
        void SelectItem(int index) {
            int pos=(index+order.Length)%order.Length;
            focusId=order[pos];Invalidate();
            AccessibilityNotifyClients(AccessibleEvents.Focus,pos);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keys) {
            if(inDialog)return base.ProcessCmdKey(ref msg,keys);
            switch(keys) {
                case Keys.F1:OpenGuide();return true;
                case Keys.F2:OpenInspector();return true;
                case Keys.Control|Keys.Oemcomma:Edit(-1);return true;
                case Keys.Control|Keys.D1:case Keys.Control|Keys.D2:ChangeLayer((keys&Keys.KeyCode)==Keys.D1?0:1);return true;
                case Keys.Escape:focusId=-1;editing=false;Invalidate();return true;
                case Keys.Tab:case Keys.Right:case Keys.Left:case Keys.Shift|Keys.Tab:
                    bool back=keys==Keys.Left || keys==(Keys.Shift|Keys.Tab);
                    SelectItem(focusId==-1?(back?order.Length-1:0):Array.IndexOf(order,focusId)+(back?-1:1));return true;
                case Keys.Enter:case Keys.Space:
                    if(focusId>=0) { ActivateItem(focusId,keys==Keys.Space);return true; }
                    break;
                case Keys.Up:case Keys.Down:case Keys.Add:case Keys.Subtract:case Keys.Oemplus:case Keys.OemMinus:
                case Keys.Shift|Keys.Oemplus:
                    if(focusId>=0 && focusId<=8 && levels[focusId]!=null && !monitor && !editing) {
                        bool down=keys==Keys.Down || keys==Keys.Subtract || keys==Keys.OemMinus;
                        Apply(profile.Slots[layer*33+focusId].Target,levels[focusId].Value+(down?-.02f:.02f),null,focusId);
                        AccessibilityNotifyClients(AccessibleEvents.ValueChange,Array.IndexOf(order,focusId));
                        return true;
                    }
                    break;
            }
            return base.ProcessCmdKey(ref msg,keys);
        }
        static Rectangle BoundsOf(int id) {
            switch(id) {
                case 8:return new Rectangle(1008,153,116,373);
                case 99:return new Rectangle(1019,534,94,33);
                case 101:return new Rectangle(1082,23,42,40);
                case 102:case 103:return new Rectangle(662+100*(id-102),27,100,32);
                case 104:return new Rectangle(884,23,174,40);
                case 105:return new Rectangle(479,23,156,40);
                case 106:return new Rectangle(865,617,259,34);
                case 107:return new Rectangle(703,617,149,34);
                case 108:return new Rectangle(540,617,150,34);
                case 109:return new Rectangle(737,105,123,34);
                case 110:return new Rectangle(869,105,158,34);
                case 111:return new Rectangle(1036,105,88,34);
            }
            if(id<8)return new Rectangle(32+id*121,153,111,160);
            if(id<17)return new Rectangle(43+(id-9)*121,321,89,33);
            return new Rectangle(32+(id-17)%8*121,437+(id-17)/8*77,111,67);
        }
        string ItemName(int id) {
            switch(id) {
                case 99:return "Mute fader";
                case 101:return L.T("Impostazioni","Settings");
                case 102:return "Layer A";
                case 103:return "Layer B";
                case 104:return editing?L.T("Fine","Done"):L.T("Modifica","Edit");
                case 105:return monitor?L.T("Termina prova","End test"):L.T("Prova MIDI","MIDI test");
                case 106:return L.T("Luci ed effetti","Lights and effects");
                case 107:return L.T("Editor LED","LED editor");
                case 108:return L.T("In background","Background");
                case 109:return L.T("Guida F1","Setup F1");
                case 110:return L.T("Diagnostica F2","Diagnostics F2");
                case 111:return L.T("Lingua, passa a English","Language, switch to Italiano");
            }
            return (id<8?L.T("Manopola ","Knob ")+(id+1):id==8?"Fader":id<17?L.T("Pressione ","Press ")+(id-8):
                L.T("Tasto ","Button ")+(id-16))+"   "+L.Label(profile.Slots[layer*33+id]);
        }
        protected override AccessibleObject CreateAccessibilityInstance() { return new MixerAccess(this); }
        sealed class MixerAccess:ControlAccessibleObject {
            readonly Desk d;
            readonly AccessibleObject[] items=new AccessibleObject[order.Length];
            public MixerAccess(Desk desk):base(desk) { d=desk; }
            public override int GetChildCount() {return order.Length;}
            public override AccessibleObject GetChild(int i) {
                if(i<0 || i>=order.Length)return null;
                return items[i]??(items[i]=new ItemAccess(d,i));
            }
            public override AccessibleObject GetFocused() {return d.ContainsFocus?GetChild(Array.IndexOf(order,d.focusId)):null;}
            public override AccessibleObject HitTest(int x,int y) {
                var p=d.PointToClient(new Point(x,y));
                int id=d.Hit(new PointF((p.X-d.ox)/d.scale,(p.Y-d.oy)/d.scale));
                return GetChild(Array.IndexOf(order,id))??base.HitTest(x,y);
            }
        }
        sealed class ItemAccess:AccessibleObject {
            readonly Desk d; readonly int id,index;
            public ItemAccess(Desk desk,int i) {d=desk;index=i;id=order[i];}
            public override AccessibleObject Parent {get{return d.AccessibilityObject;}}
            public override string Name {get{return d.ItemName(id);}}
            public override string Value {
                get {
                    if(id>8)return null;
                    var l=d.levels[id];
                    return l==null?L.T("In attesa","Waiting"):Math.Round(l.Value*100)+"%"+(l.Muted?L.T(" Muto"," Muted"):"");
                }
            }
            public override AccessibleRole Role {get{return id<9?AccessibleRole.Slider:AccessibleRole.PushButton;}}
            public override AccessibleStates State {
                get {return AccessibleStates.Focusable|(d.ContainsFocus && d.focusId==id?AccessibleStates.Focused:0)|
                    (id==102+d.layer || (id==104 && d.editing) || (id==105 && d.monitor)?AccessibleStates.Pressed:0);}
            }
            public override Rectangle Bounds {
                get {
                    var r=BoundsOf(id);
                    return d.RectangleToScreen(Rectangle.Round(new RectangleF(d.ox+d.scale*r.X,d.oy+d.scale*r.Y,d.scale*r.Width,d.scale*r.Height)));
                }
            }
            public override string DefaultAction {get{return id<33?L.T("Modifica","Edit"):L.T("Attiva","Activate");}}
            public override void DoDefaultAction() { d.Post(()=>d.ActivateItem(id,id==99)); }
            public override void Select(AccessibleSelection flags) {
                if((flags&AccessibleSelection.TakeFocus)!=0)d.Post(()=>{d.Focus();d.SelectItem(index);});
            }
        }
    }
}
