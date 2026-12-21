using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed class Editor : Form {
        readonly Profile profile;
        readonly int index;
        readonly Midi midi;
        TextBox label, action;
        ComboBox choices, modes, ports;
        Label message, address;
        CheckBox startup;
        Button learn;
        bool listening, dial;
        string input;
        readonly Color mint=Color.FromArgb(98,236,194), panel=Color.FromArgb(41,47,56);
        class Option {
            public string Caption,Id;
            public override string ToString() { return Caption; }
        }
        T Place<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h); c.ForeColor=ForeColor; Controls.Add(c); return c;
        }
        Label Caption(string text,int y) {
            return Place(new Label {Text=text,TextAlign=ContentAlignment.MiddleLeft},26,y,438,26);
        }
        TextBox Field(string text,int y) {
            return Place(new TextBox {Text=text,BackColor=panel,BorderStyle=BorderStyle.FixedSingle,MaxLength=80},26,y,438,30);
        }
        ComboBox List(int y) {
            var list=Place(new ComboBox {BackColor=panel,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,
                DropDownWidth=550,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=24},26,y,438,30);
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0) return;
                bool selected=(e.State & DrawItemState.Selected)!=0 && (e.State & DrawItemState.ComboBoxEdit)==0;
                using(var brush=new SolidBrush(selected?mint:panel)) e.Graphics.FillRectangle(brush,e.Bounds);
                var bounds=Rectangle.Inflate(e.Bounds,-4,0);
                TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),e.Font,bounds,selected?BackColor:ForeColor,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
            };
            return list;
        }
        Button Btn(string title,int x,int y,int w,EventHandler click) {
            var b=Place(new Button {Text=title,FlatStyle=FlatStyle.Flat,BackColor=panel,Cursor=Cursors.Hand},x,y,w,36);
            b.FlatAppearance.BorderSize=0; b.Click+=click; return b;
        }
        void Add(string caption,string id) { choices.Items.Add(new Option {Caption=caption,Id=id}); }
        public Editor(Profile p,int slot,Audio a,Midi m) {
            profile=p; index=slot; midi=m;
            Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(22,25,30); ForeColor=Color.WhiteSmoke;
            FormBorderStyle=FormBorderStyle.FixedDialog; MinimizeBox=MaximizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent; AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
            int bottom=index<0?307:452;
            ClientSize=new Size(490,bottom+66);
            if(index<0) {
                Text="MiVol   /   Impostazioni";
                Caption("Ingresso MIDI",16); ports=List(46);
                ports.Items.Add("Automatico   ·   X-TOUCH MINI");
                ports.Items.AddRange(m.Ports);
                if(p.Port!="" && !ports.Items.Contains(p.Port)) ports.Items.Add(p.Port);
                ports.SelectedIndex=p.Port==""?0:ports.Items.IndexOf(p.Port);
                startup=Place(new CheckBox {Text="Avvia con Windows nell’area di notifica",Checked=Startup.Enabled},26,89,438,31);
                Caption("Con × MiVol rimane attivo vicino all’orologio.",133);
                Caption("Per chiuderlo, fai clic destro sull’icona e scegli Esci.",158);
                Caption("X-TOUCH MINI   ·   Standard, canale 11, layer A e B",198).ForeColor=mint;
                Caption("Per altri controller usa Modifica e poi MIDI Learn.",222);
                message=Caption(m.Status,259);
            } else {
                int pos=index%33;
                dial=pos<9;
                Text="MiVol   /   Layer "+(slot<33?"A":"B")+"   /   "+(pos<8?"Manopola "+(pos+1):pos==8?"Fader":pos<17?"Pressione "+(pos-8):"Tasto "+(pos-16));
                Binding s=p.Slots[index]; input=s.Input;
                Caption("Nome sul mixer",13); label=Field(s.Name,42); label.MaxLength=18;
                Caption(dial?"Sorgente audio":"Azione alla pressione",80); choices=List(109);
                if(dial) {
                    Add("Uscita predefinita","master"); Add("Microfono predefinito","mic"); Add("App in primo piano","focus");
                    Add("Suoni di Windows","system"); Add("Applicazione   ·   nome eseguibile","app:");
                    foreach(var name in a.Names.OrderBy(x=>x.Value)) Add(name.Value,name.Key);
                } else {
                    if(pos<17) Add("Mute del canale "+(pos-8),"channel:"+(pos-9));
                    Add("Scorciatoia da tastiera","key:"); Add("Mute microfono","mute:mic"); Add("Mute uscita","mute:master");
                    Add("Play / Pausa","key:MediaPlayPause"); Add("Traccia precedente","key:MediaPreviousTrack");
                    Add("Traccia successiva","key:MediaNextTrack"); Add("Nessuna azione","");
                }
                string id=s.Target;
                int selected=-1;
                for(int i=0;i<choices.Items.Count;i++) if(((Option)choices.Items[i]).Id==id) selected=i;
                if(selected==-1 && (dial?id.StartsWith("app:"):id.StartsWith("key:")))
                    selected=choices.Items.IndexOf(choices.Items.Cast<Option>().First(x=>x.Id==id.Substring(0,4)));
                if(selected==-1) { Add(s.Name+"   ·   "+id,id); selected=choices.Items.Count-1; }
                Caption(dial?"Nome processo, es. brave.exe":"Combinazione, es. Ctrl+Shift+S o Win+E",148);
                action=Field(id.StartsWith("app:")||id.StartsWith("key:")?id.Substring(4):"",177);
                choices.SelectedIndexChanged+=delegate {
                    var option=(Option)choices.SelectedItem;
                    action.Enabled=option.Id=="key:"||option.Id=="app:";
                    if(!action.Enabled) action.Text=option.Id.StartsWith("app:")||option.Id.StartsWith("key:")?option.Id.Substring(4):"";
                };
                choices.SelectedIndex=selected;
                if(dial) {
                    Caption("Risposta della manopola",217); modes=List(246);
                    modes.Items.AddRange(new[]{"Aggancio al volume attuale (consigliato)","Assoluto immediato","Relativo   ·   1 aumenta, 127 diminuisce"});
                    modes.SelectedIndex=s.Mode=="Relative"?2:s.Mode=="Direct"?1:0;
                } else {
                    Caption("Il controller invia la combinazione alla finestra attiva.",225);
                    Caption("Usa pulsanti momentanei con rilascio.",250);
                }
                address=Caption("",288); ShowInput();
                learn=Btn("MIDI Learn",26,325,159,delegate {
                    listening=!listening;
                    learn.Text=listening?"Annulla ascolto":"MIDI Learn";
                    message.Text=listening?(midi.Online?"Muovi o premi un controllo MIDI…":"In attesa di un ingresso MIDI…"):"";
                });
                Btn("Scollega",195,325,136,delegate { input=""; listening=false; ShowInput(); learn.Text="MIDI Learn"; message.Text=""; });
                message=Caption("",374); message.Height=67;
            }
            message.ForeColor=mint;
            var cancel=Btn("Annulla",212,bottom,116,delegate { DialogResult=DialogResult.Cancel; });
            var save=Btn("Salva",340,bottom,124,Save);
            save.BackColor=mint; save.ForeColor=BackColor;
            CancelButton=cancel; AcceptButton=save;
        }
        void ShowInput() { address.Text="MIDI    /    "+(input==""?"Non assegnato":input.Replace(":","   ·   ")); }
        public void Learn(Packet packet) {
            if(!listening || (dial && !packet.Input.StartsWith("CC:")) || (!dial && !packet.Press)) return;
            input=packet.Input; ShowInput(); listening=false; learn.Text="MIDI Learn";
            int duplicate=profile.Match(input);
            message.Text=duplicate>=0 && duplicate!=index?"Salvando, questo controllo verrà spostato da "+profile.Slots[duplicate].Name+".":"Controllo riconosciuto. Salva per confermare.";
        }
        void Save(object sender,EventArgs args) {
            string port=profile.Port;
            var snapshot=profile.Slots.Select(s=>s.Copy()).ToArray();
            try {
                if(index<0) {
                    profile.Port=ports.SelectedIndex==0?"":ports.Text;
                } else {
                    string target=((Option)choices.SelectedItem).Id;
                    string value=action.Text.Trim();
                    if(target=="key:") {
                        if(Hotkey.Parse(value)==null) { message.Text="Combinazione non valida. Prova Ctrl+Alt+M."; return; }
                        target+=value;
                    } else if(target=="app:") {
                        if(value.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) value=value.Substring(0,value.Length-4);
                        if(value.Length==0 || value.IndexOfAny(Path.GetInvalidFileNameChars())>=0) { message.Text="Inserisci solo il nome del processo."; return; }
                        target+=value;
                    }
                    int other=profile.Match(input);
                    if(other>=0 && other!=index) profile.Slots[other].Input="";
                    profile.Slots[index]=new Binding { Name=label.Text.Trim()==""?choices.Text:label.Text.Trim(),
                        Target=target,Input=input,Mode=!dial||modes.SelectedIndex==0?"Pickup":modes.SelectedIndex==1?"Direct":"Relative" };
                }
                profile.Save(Profile.PathName);
                if(index<0 && startup.Checked!=Startup.Enabled) Startup.Enabled=startup.Checked;
                DialogResult=DialogResult.OK;
            } catch(Exception e) { profile.Port=port; profile.Slots=snapshot; message.Text=e.Message; }
        }
    }
}
