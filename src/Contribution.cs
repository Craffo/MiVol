using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace MiVol {
    internal sealed class ContributionResult {
        internal string Text="", Error="", Url="", Json="";
        internal bool Ready=false, TooLong=false, Free=false;
        internal int Linked=0, Total=0;
    }

    // Produces a local draft only. URLs are constants, never interpolated form data.
    internal sealed class Contribution {
        const string FeedbackUrl="https://github.com/Craffo/MiVol/issues/new?title=%5BStudio%2004%5D%20Feedback";
        const string LayoutUrl="https://github.com/Craffo/MiVol/issues/new?template=controller.md";
        const string GuideUrl="https://github.com/Craffo/MiVol/blob/main/profiles/README.md";
        const int InlineLimit=48000;
        static readonly string Version=typeof(Contribution).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;

        internal bool Share=false, English=false, Consent=false, RowsForBeta=false;
        internal string Model="", Mode="", Windows="", Note="", Credit="", Alias="";
        internal int Outcome=0, Suggestion=0, Source=0, Evidence=0, Observed=-1;
        internal ControlLayout Layout=null;

        string T(string it,string en) {return English?en:it;}
        static string Trim(string s) {return (s??"").Trim();}
        static string Quote(string s) {
            // Contain user notes inside a single Markdown code span.
            return "`"+Regex.Replace(s,@"[\p{C}\u2028\u2029]+"," ").Replace('`','\'').Replace('@','＠')+"`";
        }
        static bool PublicName(string value,int length) {
            if(value.Length>length || !value.Any(Char.IsLetterOrDigit))return false;
            // Known hardware legends include SLIDER/KNOB and A/B. Reject paths,
            // links, e-mail addresses and control characters in public metadata.
            var clean=Regex.Replace(value,@"(?i)\b(SLIDER/KNOB|A/B|IN/OUT|USB/MIDI|MIDI/USB|CC/NOTE)\b","MIDI");
            clean=Regex.Replace(clean,@"(?<=\d)\.(?=\d)","");
            return !Regex.IsMatch(clean,@"[^\p{L}\p{M}\p{N} _+#&'’·,()\[\]–—-]|\]\s*\(");
        }
        static bool ModelAlias(string alias) {
            if(!PublicName(alias,64))return false;
            var key=ControllerTemplate.Key(alias);
            return key.Length>=3 && key.Any(Char.IsLetter) &&
                !Regex.IsMatch(key,@"\A(?:USB|MIDI|DEVICE|CONTROLLER|KEYBOARD|PORT|INTERFACE|INPUT|OUTPUT|IN|OUT|[0-9])+\z");
        }
        internal ContributionResult Build() {
            var result=new ContributionResult { Url=Share?LayoutUrl:FeedbackUrl };
            var text=new StringBuilder("MiVol Studio 04 · "+Version);
            string model=Trim(Model),mode=Trim(Mode),note=Trim(Note);
            if(model.Length!=0)text.Append(" · "+Quote(model));
            if(mode.Length!=0)text.Append(" · "+Quote(mode));
            if(!PublicName(model,64))result.Error=L.T("Indica il modello senza dati personali.","Enter a public controller model.");
            else if((Share || mode.Length!=0) && !PublicName(mode,48))result.Error=L.T("Indica la modalità MIDI.","Enter the MIDI mode.");
            if(Share)Proposal(result,text,model,mode);
            else Feedback(result,text);
            if(note.Length!=0)text.AppendLine("  ").Append((!Share && Outcome==4?T("Blocco","Blocked at"):T("Note","Notes"))+" — "+Quote(note));
            if(result.Error=="" && (note.Length==0 || note.Length>2000))
                result.Error=L.T("Descrivi la prova in 1–2000 caratteri.","Describe your test in 1–2000 characters.");
            if(Share) {
                if(Consent)text.AppendLine().AppendLine().Append(T("Propongo il layout per la libreria pubblica di MiVol.",
                    "I would like to contribute this layout to the public MiVol library."));
                else if(result.Error=="")result.Error=L.T("Controlla il contenuto e conferma la proposta.","Review the contents and confirm your proposal.");
                if(result.TooLong)text.AppendLine().AppendLine().Append(T(
                    "Layout oltre 48.000 caratteri. Salva il file .mivol.json e includilo nella pull request.",
                    "Layout exceeds 48,000 characters. Save the .mivol.json file and include it in the pull request."));
                else if(result.Json!="")text.AppendLine().AppendLine().AppendLine("```json").Append(result.Json).Append("```");
            }
            result.Ready=result.Error=="";
            result.Text=text.ToString();
            return result;
        }

        void Feedback(ContributionResult result,StringBuilder text) {
            var win=Trim(Windows);
            if(win!="")text.Append(" · "+(win.StartsWith("Windows ",StringComparison.OrdinalIgnoreCase)?"":"Windows ")+Quote(win));
            string[] suggestion=English?new[]{"Not checked","Correct","Wrong model","No suggestion","Custom layout"}:
                new[]{"Non controllato","Corretto","Modello errato","Nessun suggerimento","Layout personalizzato"};
            string[] outcome=English?new[]{"","All tested controls responded","Some controls responded","No response","Blocked before testing"}:
                new[]{"","Tutti i comandi provati hanno risposto","Solo alcuni comandi hanno risposto","Nessuna risposta","Blocco prima della prova"};
            bool validSuggestion=Suggestion>=0 && Suggestion<suggestion.Length,validOutcome=Outcome>0 && Outcome<outcome.Length;
            if(validSuggestion)text.AppendLine("  ").Append("F3 — "+suggestion[Suggestion]);
            if(validOutcome)text.AppendLine("  ").Append(T("Esito","Result")+" — "+outcome[Outcome]);
            if(result.Error!="")return;
            if(win=="" || win.Length>48)result.Error=L.T("Specifica la versione di Windows.","Specify the Windows version.");
            else if(!validOutcome || !validSuggestion)result.Error=L.T("Scegli l’esito della prova.","Choose a test result.");
        }

        // Cache only the public hardware projection, never app assignments or local
        // labels. Compare MIDI fields too, so edits to a live draft invalidate it.
        ControllerTemplate cached;
        string json;
        bool Unchanged(string model,string mode,string alias) {
            if(cached==null || cached.Model!=model || cached.Mode!=mode || (cached.Ports.FirstOrDefault()??"")!=alias ||
                cached.Layout.Columns!=Layout.Columns || cached.Layout.Items.Count!=Layout.Items.Count)return false;
            for(int i=0;i<Layout.Items.Count;i++) {
                var a=Layout.Items[i];var b=cached.Layout.Items[i];
                if(a.Kind!=b.Kind || a.X!=b.X || a.Y!=b.Y || a.NewRow!=b.NewRow || a.Map.Input!=b.Map.Input ||
                    a.Map.Mode!=b.Map.Mode || a.Map.Reverse!=b.Map.Reverse || a.Map.Step!=b.Map.Step)return false;
            }
            return true;
        }
        void Proposal(ContributionResult result,StringBuilder text,string model,string mode) {
            if(Layout==null || Layout.Items==null || Layout.Items.Count==0 || Layout.Items.Count>512 ||
                Layout.Items.Any(item=>item==null || item.Map==null)) {
                result.Error=L.T("Scegli un layout da 1 a 512 comandi.","Choose a layout with 1 to 512 controls.");
                return;
            }
            result.Total=Layout.Items.Count;
            result.Linked=Layout.Items.Count(item=>!String.IsNullOrEmpty(item.Map.Input));
            result.Free=StudioGrid.IsFree(Layout);
            text.AppendLine().AppendLine().Append(T("Proposta di profilo","Controller proposal")+" · "+result.Linked+"/"+result.Total+
                T(" comandi mappati"," mapped controls"));
            if(Observed>=0 && Observed<=result.Total)
                text.AppendLine("  ").Append(T("Prova in questa sessione · segnali ricevuti da ","This session · signals received from ")+
                    Observed+"/"+result.Total+T(" comandi"," controls"));
            if(result.Free)text.AppendLine("  ").Append(T("MiVol.Controller/2 · Incompatibile con la Beta 6.",
                "MiVol.Controller/2 · Incompatible with Beta 6."));
            else if(RowsForBeta)text.AppendLine("  ").Append(T("Copia a righe per Beta 6 · posizioni libere omesse.",
                "Beta 6 row copy · free positions omitted."));
            if(result.Error!="")return;
            var alias=Trim(Alias);
            if(alias!="" && !ModelAlias(alias)) {
                result.Error=L.T("Usa un alias specifico del modello o lascialo vuoto.","Use a model-specific alias or leave it blank.");
                return;
            }
            if(result.Linked==0) {
                result.Error=L.T("Mappa almeno un comando in MIDI Learn.","Map at least one control with MIDI Learn.");
                return;
            }
            if(!Unchanged(model,mode,alias)) {
                try {
                    var copy=Layout.Copy();
                    var aliases=alias==""?new string[0]:new[]{alias};
                    var exported=ControllerTemplate.Export(copy,model,mode,aliases);
                    cached=ControllerTemplate.Parse(exported);
                    json=exported.Replace("\n","\r\n");
                } catch(InvalidDataException ex){result.Error=ex.Message;return;}
            }
            result.Json=json;
            result.TooLong=json.Length>InlineLimit;
            if(result.TooLong)result.Url=GuideUrl;
            string[] source=English?new[]{"","MIDI Learn","Manufacturer documentation","Based on an existing profile","Other"}:
                new[]{"","MIDI Learn","Manuale del produttore","Profilo esistente","Altro"};
            string[] evidence=English?new[]{"","Physical device, partial test","Physical device, all controls","Simulation only","Not tested yet"}:
                new[]{"","Hardware reale, prova parziale","Hardware reale, tutti i comandi","Solo simulazione","Ancora da provare"};
            if(Source>0 && Source<source.Length)text.AppendLine("  ").Append(T("Origine","Source")+" — "+source[Source]);
            else result.Error=L.T("Indica l’origine della mappatura.","Select the mapping source.");
            if(Evidence>0 && Evidence<evidence.Length)text.AppendLine("  ").Append(T("Prova","Test")+" — "+evidence[Evidence]);
            else if(result.Error=="")result.Error=L.T("Indica la verifica effettuata.","Select the test performed.");
            var credit=Trim(Credit);
            if(credit!="" && (credit.Length>48 || !credit.Any(Char.IsLetterOrDigit) || Regex.IsMatch(credit,@"[^\p{L}\p{M}\p{N} _-]")))
                result.Error=L.T("Nickname fino a 48 caratteri, solo lettere, numeri, spazi, - o _.","Nickname up to 48 characters, only letters, numbers, spaces, - or _.");
            else if(credit!="")text.AppendLine("  ").Append(T("Menzione pubblica richiesta","Requested public credit")+" — "+Quote(credit));
        }
    }
}
