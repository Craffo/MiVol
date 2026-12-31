using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MiVol {
    partial class Desk {
        // A report takes a snapshot only on request. Do not inspect MIDI logs,
        // personal profile names or the names of running applications.
        void ShowFeedback(IWin32Window owner,int input=1) {
            CancelHold();bool previous=inDialog;
            try {
                inDialog=true;
                var layout=input>1 && input-2<profile.Additional.Length?profile.Additional[input-2]:profile.Custom?profile.Layout:null;
                string port=layout!=null?layout.Port:input==1?midi.Status:"";
                using(var window=new ContributionWindow(this,layout,false,-1,ReportModel(port)))
                    window.ShowDialog(owner);
            } finally {inDialog=previous;pressed.Clear();}
        }

        static string ReportModel(string port) {
            // Only defaults bundled with the executable can supply a name.
            if(Midi.IsMini(port))return "X-TOUCH MINI";
            if(String.IsNullOrWhiteSpace(port))return "";
            var assembly=typeof(Desk).Assembly;
            string match="";
            foreach(string name in assembly.GetManifestResourceNames().Where(n=>n.StartsWith("Controllers."))){
                using(var stream=assembly.GetManifestResourceStream(name)){
                    var item=ControllerTemplate.Parse(ControllerTemplate.Read(stream));
                    if(!item.Matches(port))continue;
                    if(match!="" && match!=item.Model)return "";
                    match=item.Model;
                }
            }
            return match;
        }

        sealed class ContributionWindow:StudioToolWindow {
            readonly Contribution report=new Contribution();
            readonly List<Control> feedback=new List<Control>(),sharing=new List<Control>();
            readonly Button quick,share,copy,open,save,load,review;
            readonly TextBox device,variant,observations,model,mode,alias,credit,notes,preview;
            readonly ComboBox windows,outcome,suggestion,source,evidence,language;
            readonly CheckBox consent,compatible;
            readonly Label guidance,status,description,previewTitle;
            ControlLayout original,rows;
            readonly Font mono;
            readonly ReportStrip strip;
            ContributionResult result;
            bool updating=true;
            bool shareTab;
            bool fromFile,jsonView;
            internal ContributionWindow(Desk owner,ControlLayout current,bool propose,int observed,string known,float scale=0)
                :base(owner,960,648,500,scale) {
                SuspendLayout();
                headingLabel.Width=Px(308);headingLabel.Text="MiVol   /   Community";
                Text="MiVol   /   "+T("Feedback e profili","Feedback and profiles");
                quick=Key("Feedback",389,13,137,40,delegate{SelectTab(false);});
                share=Key(T("Condividi layout","Share layout"),534,13,192,40,delegate{SelectTab(true);});
                load=Key(T("Apri .mivol.json…","Open .mivol.json…"),734,13,202,40,LoadFile);
                strip=Put(new ReportStrip(factor,high),24,79,912,83);
                original=current==null?null:current.Copy();
                report.Observed=observed;
                int first=Controls.Count;
                device=EditField(T("Controller","Controller"),24,175,286,64);
                device.Text=known;
                windows=SelectField("Windows",321,175,138,new[]{T("Scegli…","Select…"),"10","11"});
                windows.SelectedIndex=WindowsVersion();
                variant=EditField(T("Modalità MIDI  ·  facoltativa","MIDI mode  ·  optional"),24,237,435,48);
                suggestion=SelectField(T("Profilo in F3","Profile in F3"),24,299,211,new[]{
                    T("Non controllato","Not checked"),T("Corretto","Correct"),T("Modello errato","Wrong model"),
                    T("Nessun suggerimento","No suggestion"),T("Layout personale","Custom layout")});
                outcome=SelectField(T("Comandi provati","Controls tested"),246,299,213,new[]{
                    T("Scegli l’esito…","Select result…"),T("Tutti rispondono","All responded"),
                    T("Solo alcuni","Some responded"),T("Nessuna risposta","No response"),T("Prova bloccata","Blocked before test")});
                observations=EditField(T("Cosa hai provato o dove ti sei bloccato?","What did you try or where did you get stuck?"),24,364,435,2000,110);
                Note(T("Basta anche un solo comando. Evita nomi personali, percorsi e registri della diagnostica.",
                    "One control is enough. Leave out personal names, paths and diagnostic logs."),24,505,435,54,1,true);
                feedback.AddRange(Controls.Cast<Control>().Skip(first));
                first=Controls.Count;
                model=EditField(T("Marca e modello","Make and model"),24,175,246,64);model.Text=known;
                mode=EditField(T("Modalità","Mode"),281,175,178,48);mode.Text="MIDI";
                alias=EditField(T("Alias porta  ·  facoltativo","Port alias  ·  optional"),24,237,211,64);
                credit=EditField(T("Nickname  ·  facoltativo","Nickname  ·  optional"),246,237,213,48);
                source=SelectField(T("Origine del layout","Layout source"),24,299,211,new[]{
                    T("Scegli…","Select…"),"MIDI Learn",T("Manuale produttore","Manufacturer manual"),
                    T("Profilo esistente","Existing profile"),T("Altro","Other")});
                evidence=SelectField(T("Verifica eseguita","Test performed"),246,299,213,new[]{
                    T("Scegli…","Select…"),T("Hardware · parziale","Hardware · partial"),T("Hardware · completa","Hardware · complete"),
                    T("Solo simulazione","Simulation only"),T("Ancora da provare","Not tested yet")});
                notes=EditField(T("Comandi provati ed eventuali limiti","Controls tested and known issues"),24,364,435,2000,72);
                description=Note("",24,467,435,45,1,true);
                consent=Put(new CheckBox{Text=T("Ho controllato i dati e propongo il layout per la libreria pubblica di MiVol.",
                    "I reviewed the data and would like to contribute this layout to the public MiVol library."),
                    ForeColor=TextColor,BackColor=Color.Transparent,AutoSize=false,UseMnemonic=false},24,515,435,50);
                sharing.AddRange(Controls.Cast<Control>().Skip(first));
                previewTitle=Note(T("Anteprima del testo","Text preview"),491,173,241,34,1);
                review=Key("",491,172,226,35,delegate{jsonView=!jsonView;UpdatePreview();});
                language=Options(T("Lingua del testo","Report language"),740,176,196);
                language.Items.AddRange(new[]{T("Testo in italiano","Italian report"),T("Testo in inglese","English report")});
                language.SelectedIndex=L.English?1:0;
                mono=new Font("Consolas",14*factor,GraphicsUnit.Pixel);
                preview=Put(new TextBox{ReadOnly=true,Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,
                    BackColor=high?SystemColors.Window:StudioChrome.Ink,ForeColor=high?SystemColors.WindowText:Color.WhiteSmoke,
                    BorderStyle=BorderStyle.FixedSingle,Font=mono,AccessibleName=T("Testo da copiare","Text to copy"),MaxLength=500000},
                    491,216,445,231);
                guidance=Note("",491,457,445,76,1,true);
                save=Key(T("Salva .mivol.json…","Save .mivol.json…"),491,525,195,38,SaveLayout);
                compatible=Put(new CheckBox{Text=T("Copia a righe per Beta 6","Beta 6 row copy"),
                    AccessibleDescription=T("Omette le posizioni libere solo nella copia. Mantiene i comandi MIDI.",
                        "Omits free positions only in the copy. Keeps MIDI controls."),
                    BackColor=Color.Transparent,ForeColor=TextColor},698,523,238,42);
                compatible.CheckedChanged+=Changed;
                status=Note("",24,583,421,53,1,true);
                CancelButton=Key(T("Chiudi","Close"),455,587,109,42,Close);
                copy=Key(T("Copia testo","Copy text"),572,587,159,42,delegate{CopyText();},true);
                open=Key("",739,587,197,42,OpenSite);
                foreach(var c in feedback.Concat(sharing)) {
                    if(c is ComboBox)((ComboBox)c).SelectedIndexChanged+=Changed;
                    if(c is TextBox)c.TextChanged+=Changed;
                }
                language.SelectedIndexChanged+=Changed;
                consent.CheckedChanged+=delegate{if(!updating)RefreshResult();};
                updating=false;SelectTab(propose);
                ResumeLayout(false);
            }
            static int WindowsVersion(){
                // Environment.OSVersion can return compatibility versions on .NET Framework.
                try {
                    int build;
                    var value=Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","");
                    if(Int32.TryParse(value as string,out build))return build>=22000?2:build>=10240?1:0;
                }catch(System.Security.SecurityException){} catch(IOException){} catch(UnauthorizedAccessException){}
                return 0;
            }
            TextBox EditField(string title,int x,int y,int width,int length,int height=29) {
                Note(title,x,y,width,23,1,true);
                return Put(new TextBox{AccessibleName=title,MaxLength=length,AutoSize=false,Multiline=height>29,
                    ScrollBars=height>29?ScrollBars.Vertical:ScrollBars.None,AcceptsReturn=height>29,
                    BackColor=high?SystemColors.Window:Color.FromArgb(248,249,250),ForeColor=high?SystemColors.WindowText:TextColor,
                    BorderStyle=BorderStyle.FixedSingle},x,y+26,width,height);
            }
            ComboBox SelectField(string title,int x,int y,int width,string[] items) {
                Note(title,x,y,width,23,1,true);
                var select=Options(title,x,y+26,width);select.Items.AddRange(items);select.SelectedIndex=0;
                return select;
            }
            void SelectTab(bool proposed) {
                shareTab=proposed;
                jsonView=false;
                foreach(var c in feedback)c.Visible=!proposed;
                foreach(var c in sharing)c.Visible=proposed;
                if(!high){((StudioButton)quick).Dark=!proposed;((StudioButton)share).Dark=proposed;}
                else {quick.Enabled=proposed;share.Enabled=!proposed;}
                preview.Height=Px(proposed?231:259);
                guidance.Top=Px(proposed?452:485);
                guidance.Height=Px(proposed?70:78);
                ActiveControl=proposed?(Control)model:device;
                RefreshResult();
            }
            void Changed(object sender,EventArgs e) {
                if(updating)return;
                updating=true;
                if(shareTab || sender==language)consent.Checked=false;
                updating=false;RefreshResult();
            }
            void RefreshResult() {
                bool s=shareTab;
                report.Share=s;report.English=language.SelectedIndex==1;
                report.Model=s?model.Text:device.Text;report.Mode=s?mode.Text:variant.Text;
                report.Note=s?notes.Text:observations.Text;
                report.Windows=windows.SelectedIndex>0?windows.Text:"";
                report.Suggestion=suggestion.SelectedIndex;report.Outcome=outcome.SelectedIndex;
                report.Alias=alias.Text;report.Credit=credit.Text;
                report.Source=source.SelectedIndex;report.Evidence=evidence.SelectedIndex;report.Consent=consent.Checked;
                compatible.Visible=s && original!=null && StudioGrid.IsFree(original);
                report.RowsForBeta=s && compatible.Checked && original!=null && StudioGrid.IsFree(original);
                if(report.RowsForBeta && rows==null){
                    // Strip only presentation coordinates on a private copy.
                    rows=original.Copy();StudioGrid.Rows(rows);
                }
                report.Layout=report.RowsForBeta?rows:original;
                result=report.Build();
                bool empty=s && report.Layout==null;
                strip.ShowState(s,fromFile,result,report.Observed,report.RowsForBeta);
                if(s) {
                    foreach(var c in sharing)if(!(c is Label))c.Enabled=!empty;
                    if(empty)ActiveControl=load;
                    description.Text=empty?T("Per condividere serve un layout personalizzato. Puoi crearlo con F3 o aprire un file .mivol.json.",
                        "Sharing requires a custom layout. Create one in F3 or open a .mivol.json file."):
                        T("Alias e nickname saranno pubblici. Lascia vuoti entrambi per ometterli. Escludi nomi personali.",
                        "Alias and credit are public. Leave both blank to omit them. Exclude personal names.");
                    description.ForeColor=empty?Attention:LightText;
                }
                save.Visible=s && !empty;
                UpdatePreview();
                guidance.Text=!s?T("Copia il testo in un commento su Reddit o incollalo su GitHub. Solo tu puoi pubblicarlo. MiVol non allega i log.",
                    "Copy the text into a Reddit comment or paste it on GitHub. You decide when to post. MiVol does not attach logs."):
                    empty?T("Solo i layout MIDI sono supportati. Le assegnazioni di app e scorciatoie restano sul PC.",
                        "Only MIDI layouts are supported. App assignments and shortcuts stay on your PC."):
                    result.TooLong?T("Layout esteso. Salva il file e allegalo tramite pull request. «Copia testo» include solo la descrizione. Apri la guida per i dettagli.",
                        "Large layout. Save the file for a pull request. Copy text includes only the description. See the guide for details."):
                    T("Il testo include il layout MIDI, senza app o scorciatoie. Copialo e incollalo nella proposta pubblica su GitHub.",
                        "Includes the MIDI layout without apps or shortcuts. Copy and paste into the public proposal on GitHub.");
                copy.Enabled=open.Enabled=result.Ready;
                open.Text=result.TooLong?T("Guida GitHub ↗","GitHub guide ↗"):T("Copia e apri GitHub ↗","Copy and open GitHub ↗");
                save.Enabled=result.Json!="";
                SetStatus(result.Ready?T("Pronto da copiare. Nessun dato inviato.","Ready to copy. Nothing sent."):
                    empty?T("Scegli un file di layout per iniziare.","Choose a layout file to begin."):result.Error,!result.Ready);
            }
            void UpdatePreview(){
                bool available=shareTab && result.Json!="";
                if(!available)jsonView=false;
                previewTitle.Visible=!available;review.Visible=available;
                review.Text=jsonView?T("Torna alla proposta","Back to proposal"):T("Controlla il file MIDI","Review MIDI file");
                preview.Text=shareTab && report.Layout==null?T("Apri un file .mivol.json oppure usa F3 → Prova → Condividi layout.\r\n\r\nIl backup delle impostazioni è personale. Non condividerlo.",
                    "Open a .mivol.json file or use F3 → Test → Share layout.\r\n\r\nYour settings backup is private. Do not share it."):jsonView?result.Json:result.Text;
                preview.Select(0,0);
                copy.Text=jsonView?T("Copia proposta","Copy proposal"):T("Copia testo","Copy text");
            }
            void SetStatus(string text,bool warning=false) {
                status.Text=text;status.ForeColor=warning?Attention:Good;
                status.AccessibleName=text;
            }
            bool CopyText() {
                if(!result.Ready)return false;
                if(jsonView){jsonView=false;UpdatePreview();}
                try {
                    Clipboard.SetText(result.Text,TextDataFormat.UnicodeText);
                    SetStatus(T("Copiato. Incolla il testo dove vuoi condividerlo.","Copied. Paste where you want to share it."));
                    return true;
                }catch(System.Runtime.InteropServices.ExternalException){
                    preview.Focus();preview.SelectAll();
                    SetStatus(T("Appunti occupati. Premi Ctrl+C per riprovare.","Clipboard busy. Press Ctrl+C to try again."),true);
                    return false;
                }
            }
            void OpenSite() {
                if(!result.Ready || (!result.TooLong && !CopyText()))return;
                try {
                    // Plain destination only. No draft, alias, or other user data in the URL.
                    System.Diagnostics.Process.Start(result.Url);
                    SetStatus(result.TooLong?T("Guida aperta. Nessun dato inviato.","Guide opened. Nothing sent."):
                        T("Testo copiato. Incollalo su GitHub e ricontrollalo prima di pubblicare.","Copied. Paste into GitHub and review before posting."));
                }catch(Exception){SetStatus(T("Browser non disponibile. Puoi comunque copiare il testo.","Browser unavailable. You can still copy the text."),true);}
            }
            void LoadFile() {
                using(var file=new OpenFileDialog{Filter=T("Layout MiVol (*.mivol.json)|*.mivol.json","MiVol layout (*.mivol.json)|*.mivol.json"),
                    RestoreDirectory=true,Multiselect=false}) {
                    if(file.ShowDialog(this)!=DialogResult.OK)return;
                    ControllerTemplate template;
                    try {template=ControllerTemplate.Load(file.FileName);}
                    catch(Exception){
                        SetStatus(T("File non valido. Scegli un layout MIDI, non il backup delle impostazioni.",
                            "Invalid file. Choose a MIDI layout, not a settings backup."),true);return;
                    }
                    if(report.Layout!=null && MessageBox.Show(this,T(
                        "Sostituire la proposta con il file scelto? Il controller e le assegnazioni del mixer resteranno invariati.",
                        "Replace the proposal with this file? Your mixer layout and assignments will stay unchanged."),
                        "MiVol",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                    UseFile(template);
                }
            }
            void UseFile(ControllerTemplate template) {
                updating=true;
                try {
                    fromFile=true;
                    original=template.Layout.Copy();rows=null;compatible.Checked=false;report.Observed=-1;
                    model.Text=template.Model;mode.Text=template.Mode;
                    credit.Clear();notes.Clear();alias.Clear();
                    consent.Checked=false;source.SelectedIndex=3;evidence.SelectedIndex=0;
                } finally {updating=false;}
                SelectTab(true);
                if(template.Ports.Length!=0)SetStatus(T("Alias del file omessi. Aggiungi solo un nome pubblico del modello.",
                    "File aliases omitted. Add only a public model name."),true);
            }
            void SaveLayout() {
                if(!shareTab || result.Json=="")return;
                using(var file=new SaveFileDialog{Filter="MiVol (*.mivol.json)|*.mivol.json",DefaultExt="mivol.json",
                    FileName="controller.mivol.json",RestoreDirectory=true}){
                    if(file.ShowDialog(this)!=DialogResult.OK)return;
                    try {
                        File.WriteAllText(file.FileName,result.Json,new UTF8Encoding(false));
                        SetStatus(T("Layout salvato sul PC. Nessun invio.","Layout saved on this PC. Nothing sent."));
                    }catch(Exception){SetStatus(T("Salvataggio non riuscito. Scegli un’altra cartella.","Could not save. Choose a different folder."),true);}
                }
            }
            protected override void Dispose(bool disposing) {
                if(disposing && !IsDisposed && mono!=null)mono.Dispose();
                base.Dispose(disposing);
            }
            sealed class ReportStrip:Control {
                readonly Font title,display;
                readonly float scale;
                readonly bool system;
                string message="",detail="",count="",unit="";
                public ReportStrip(float s,bool hc){
                    scale=s;system=hc;DoubleBuffered=true;
                    title=new Font("Segoe UI Semibold",22*s,GraphicsUnit.Pixel);
                    display=new Font("Consolas",21*s,FontStyle.Bold,GraphicsUnit.Pixel);
                    AccessibleRole=AccessibleRole.StaticText;
                }
                public void ShowState(bool layout,bool file,ContributionResult data,int seen,bool converted){
                    message=layout?T("Proponi un profilo","Contribute a profile"):T("Com’è andata la prova?","How did your test go?");
                    detail=layout?(file?T("Layout da file","Layout from file"):T("Layout del controller","Controller layout"))+
                        (data.Total==0?"":(converted?T("   /   Beta 6 · senza posizioni libere","   /   Beta 6 · free positions omitted"):
                        data.Free?T("   /   Griglia libera · richiede Studio 04","   /   Free grid · requires Studio 04"):
                        T("   /   Disposizione a righe","   /   Row layout"))+
                        (seen>=0?"   /   "+seen+" "+T("con segnale","with signal"):"")):
                        T("Anche un solo comando ci aiuta a verificare la compatibilità.","Even one control helps us check compatibility.");
                    count=layout?data.Total==0?"F3":data.Linked+" / "+data.Total:"F2";
                    unit=layout?data.Total==0?"LAYOUT":T("MAPPATI","MAPPED"):T("PROVA MIDI","MIDI TEST");
                    AccessibleName=message+" "+detail+" "+count+" "+unit;
                    Invalidate();
                }
                int U(int n){return (int)Math.Round(n*scale);}
                protected override void OnPaint(PaintEventArgs e) {
                    var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    if(system)g.Clear(SystemColors.Window);
                    else StudioChrome.Box(g,new Rectangle(0,0,Width-1,Height-1),U(10),Color.FromArgb(32,37,44),Color.FromArgb(46,52,60),Color.FromArgb(20,25,30));
                    var ink=system?SystemColors.WindowText:Color.WhiteSmoke;
                    var tint=system?ink:Color.FromArgb(202,177,255);
                    StudioChrome.Print(g,message,title,new Rectangle(U(20),U(8),Width-U(191),U(36)),ink,false);
                    StudioChrome.Print(g,detail,Font,new Rectangle(U(20),U(41),Width-U(176),U(32)),ink,false);
                    StudioChrome.Print(g,count,display,new Rectangle(Width-U(155),U(8),U(135),U(36)),tint,false,true);
                    StudioChrome.Print(g,unit,Font,new Rectangle(Width-U(155),U(41),U(135),U(32)),tint,false,true);
                }
                protected override void Dispose(bool disposing) {
                    if(disposing&&!IsDisposed){title.Dispose();display.Dispose();}
                    base.Dispose(disposing);
                }
            }
        }
    }
}
