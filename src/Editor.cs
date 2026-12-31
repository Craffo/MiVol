using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class Editor : Form {
        readonly Profile profile;
        readonly int index;
        readonly Midi midi;
        TextBox label, action;
        ComboBox choices, modes, ports,lights;
        NumericUpDown step;
        CheckBox reverse,virtualKeys;
        Label message;
        CheckBox startup;
        Button learn;
        bool listening, dial, checkingImport;
        string pickedTarget;
        public bool Loaded,ExitRequested;
        Profile imported;
        StudioLinkChoice link;
        class Option {
            public string Caption,Id;
            public override string ToString() { return Caption; }
        }
        void Add(string caption,string id) { choices.Items.Add(new Option {Caption=caption,Id=id}); }
        readonly bool draftOnly;
        public Editor(Profile p,int slot,Audio a,Midi m,Action<IWin32Window> overlay=null,bool draft=false,float previewScale=0,Func<OverlayOptions> displaySettings=null,Action<IWin32Window> feedback=null) {
            draftOnly=draft;
            profile=p; index=slot; midi=m;
            if(slot>=0){BuildMapping(a,previewScale);return;}
            BuildSettings(overlay,displaySettings,previewScale,feedback);
        }
        void Export(object sender,EventArgs args) {
            using(var dlg=new SaveFileDialog { Filter=L.T("Profili MiVol (*.json)|*.json","MiVol profiles (*.json)|*.json"),FileName="MiVol.json",DefaultExt="json" }) {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try { profile.Save(dlg.FileName); message.Text=L.T("Profilo corrente esportato.","Current profile exported."); }
                catch(Exception e) { message.Text=e.Message; }
            }
        }
        void Import(object sender,EventArgs args) {
            using(var dlg=new OpenFileDialog { Filter=L.T("Profili MiVol (*.json)|*.json","MiVol profiles (*.json)|*.json"),CheckFileExists=true }) {
                if(checkingImport || dlg.ShowDialog(this)!=DialogResult.OK)return;
                try {
                    var candidate=Profile.Load(dlg.FileName);
                    checkingImport=true;apply.Enabled=false;message.ForeColor=Dim;
                    message.Text=L.T("Controllo delle app su questo PC…","Checking apps on this PC…");
                    AppCatalog.Scan(new string[0],delegate(AppCatalog found) {
                        try { BeginInvoke(new Action(delegate {
                            if(IsDisposed)return;
                            FinishImport(candidate,found);
                        })); }catch(InvalidOperationException) {}
                    });
                } catch(Exception e) { checkingImport=false;apply.Enabled=true;message.ForeColor=hc?Ink:StudioChrome.Error;message.Text=e.Message; }
            }
        }
        void Save(object sender,EventArgs args) {
            if(checkingImport || (index>=0 && (listening || !link.CanSave())))return;
            string port=profile.Port;
            int version=profile.Version;
            var oldLayout=profile.Layout==null?null:profile.Layout.Copy();
            var oldLights=profile.Lights;var oldAdditional=profile.Additional;
            var snapshot=profile.Slots.Select(s=>s.Copy()).ToArray();
            try {
                if(index<0) {
                    if(imported!=null) { profile.Additional=imported.Additional;profile.Port=imported.Port;profile.Layout=imported.Layout;profile.Version=imported.Version; profile.Lights=imported.Lights; profile.Slots=imported.Slots; }
                    profile.CurrentPort=ports.SelectedIndex==0?"":ports.Text;
                } else {
                    string target=((Option)choices.SelectedItem).Id;
                    string value=action.Text.Trim();
                    if(target=="softmaster" && target!=profile.At(index).Target && label.Text==L.Label(profile.At(index))) label.Text="Master app";
                    if(target=="key:") {
                        if(Hotkey.Parse(value)==null) { message.Text=L.T("Combinazione non valida. Prova Ctrl+Alt+M.","Invalid shortcut. Try Ctrl+Alt+M."); return; }
                        target+=value;
                    } else if(target.EndsWith("app:") || target.EndsWith("group:")) {
                        if(pickedTarget==null || !pickedTarget.StartsWith(target) || AppCatalog.Names(pickedTarget).Any(String.IsNullOrWhiteSpace)) {
                            message.Text=L.T("Premi Scegli app e seleziona un’app del PC.","Click Choose app and select a local app."); return;
                        }
                        target=pickedTarget;
                    }
                    link.Apply(new Binding { Name=label.Text==L.Label(profile.At(index)) && target==profile.At(index).Target?profile.At(index).Name:label.Text.Trim()==""?(target==""?"":choices.Text):label.Text.Trim(),
                        Ring=!profile.Custom && dial?lights.SelectedIndex:0,Lamp=!profile.Custom && !dial?lights.SelectedIndex:0,Step=dial?(int)step.Value:1,Reverse=dial && reverse.Checked,
                        VirtualKeys=!dial && virtualKeys.Checked,
                        Target=target,Mode=!dial||modes.SelectedIndex==0?"Pickup":modes.SelectedIndex==1?"Direct":"Relative" });
                }
                if(index<0 && !previewSettings && startup.Enabled && startup.Checked!=Startup.Enabled) Startup.Enabled=startup.Checked;
                if(draftOnly)profile.Validate();
                else if(index>=0 || imported!=null || (oldLayout!=null && oldLayout.Enabled?oldLayout.Port:port)!=profile.CurrentPort) profile.Save(Profile.PathName);
                Loaded=imported!=null;
                DialogResult=DialogResult.OK;
            } catch(Exception e) { profile.Additional=oldAdditional;profile.Layout=oldLayout;profile.Version=version;profile.Port=port; profile.Lights=oldLights; profile.Slots=snapshot; message.Text=e.Message; }
        }
    }
}
