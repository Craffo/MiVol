using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MiVol {
    sealed partial class OverlayEditor {
        readonly List<Control>[] pages={new List<Control>(),new List<Control>(),new List<Control>()};
        readonly Button[] tabs=new Button[3];
        readonly Button[] samples=new Button[6];
        int addingTo=-1,selectedSample;
        ListBox gameList;
        TextBox exe;
        Label gameState;
        Button removeGame;
        void BuildTabs() {
            var names=new[]{L.T("Aspetto","Appearance"),L.T("Eventi","Events"),"Gaming"};
            for(int i=0;i<tabs.Length;i++){
                int page=i;
                tabs[i]=Key(names[i],580+i*107,84,102,40,false,delegate{SelectPage(page);});
                tabs[i].AccessibleRole=AccessibleRole.PageTab;
            }
        }
        void Mark(Button b,bool active) {
            var metal=b as StudioButton;
            if(metal!=null)metal.Dark=active;
            else {
                b.FlatStyle=FlatStyle.Flat;
                b.BackColor=active?SystemColors.Highlight:SystemColors.Control;
                b.ForeColor=active?SystemColors.HighlightText:SystemColors.ControlText;
            }
            b.AccessibleDescription=active?L.T("Selezionato","Selected"):null;
        }
        void SelectPage(int selected) {
            SuspendLayout();
            for(int i=0;i<pages.Length;i++) {
                Mark(tabs[i],selected==i);
                foreach(var c in pages[i])c.Visible=selected==i;
            }
            ResumeLayout(false);
            if(selected==1)SelectSample(selectedSample);
            else {desktop.Example=IndicatorValue.Sample();Changed();}
        }
        internal static IndicatorValue SampleFor(int index) {
            var example=IndicatorValue.Sample();
            switch(index){
                case 1:return IndicatorValue.Volume(L.T("Microfono","Microphone"),"LAYER A   /   CH 08",
                    new Level{Value=.74f,Muted=true},"mic",8);
                case 2:
                    example=IndicatorValue.Volume("Discord","FADER 03",new Level{Value=.58f},"app:discord",3);
                    example.Kind=IndicatorKind.Pickup;example.Physical=.24f;break;
                case 3:return IndicatorValue.Message("X-TOUCH MINI","Layer B","",IndicatorKind.Layer);
                case 4:return IndicatorValue.Message("MiVol","Spotify",L.T("App assegnata","App assigned"),IndicatorKind.Confirm);
                case 5:return IndicatorValue.Message("MiVol",L.T("Assegnazione annullata","Assignment cancelled"),"",IndicatorKind.Warning);
            }
            return example;
        }
        void SelectSample(int index) {
            selectedSample=index;
            desktop.Example=SampleFor(index);
            for(int i=0;i<samples.Length;i++) {
                Mark(samples[i],i==index);
                samples[i].AccessibleDescription=(string)samples[i].Tag+(i==index?L.T(" · In anteprima"," · Previewed"):"");
            }
            Changed();
        }
        void BuildEvents() {
            Caption(L.T("Quando mostrare il display","When to show the display"),580,134,316,28,strong);
            string[] labels={L.T("Volume","Volume"),L.T("Muto e riattivazione","Mute and unmute"),L.T("Aggancio","Pickup"),
                "Layer",L.T("Assegnazioni","Assignments"),L.T("Avvisi","Warnings")};
            string[] hints={L.T("Variazioni del livello audio","Audio level changes"),L.T("Microfono, app e uscite","Microphone, apps and outputs"),
                L.T("Fader e volume da allineare","Fader and volume out of sync"),L.T("Cambio banco sul controller","Controller bank changes"),
                L.T("Richieste e conferme","Prompts and confirmations"),L.T("Annullamenti e scadenze","Cancellations and timeouts")};
            bool[] enabled={draft.ShowVolume,draft.ShowMute,draft.ShowPickup,draft.ShowLayer,draft.ShowAssignments,draft.ShowWarnings};
            Action<bool>[] set={v=>draft.ShowVolume=v,v=>draft.ShowMute=v,v=>draft.ShowPickup=v,
                v=>draft.ShowLayer=v,v=>draft.ShowAssignments=v,v=>draft.ShowWarnings=v};
            for(int i=0;i<labels.Length;i++) {
                int n=i,y=171+i*58;
                var check=Put(new CheckBox{Checked=enabled[i],Text=labels[i],BackColor=Color.Transparent,
                    Font=strong,ForeColor=Ink,AccessibleDescription=hints[i],Cursor=Cursors.Hand},580,y,219,25);
                check.CheckedChanged+=delegate{set[n](check.Checked);Changed();};
                Caption(hints[i],599,y+23,217,23,small).ForeColor=Dim;
                samples[i]=Key(L.T("Vedi","View"),819,y+5,77,36,false,delegate{SelectSample(n);});
                samples[i].Tag=labels[i];
            }
        }
        void BuildGaming() {
            var enabled=Put(new CheckBox{Text=L.T("Modalità gaming","Gaming mode"),Checked=draft.Gaming,Font=strong,
                ForeColor=Ink,BackColor=Color.Transparent,Cursor=Cursors.Hand},580,137,316,30);
            enabled.CheckedChanged+=delegate{draft.Gaming=enabled.Checked;GameStatus();Changed();};
            Caption(L.T("Nascondi il popup solo quando uno di questi giochi è in primo piano. Il mixer resta attivo.",
                "Hide the popup only while one of these games has focus. The mixer stays active."),580,169,316,58,body).ForeColor=Dim;
            Caption(L.T("Nome del gioco (.exe)","Game filename (.exe)"),580,239,316,24,strong);
            exe=Put(new TextBox{Font=body,AccessibleName=L.T("Nome del gioco (.exe)","Game filename (.exe)"),MaxLength=32767,
                BackColor=contrast?SystemColors.Window:Color.FromArgb(242,244,246),
                ForeColor=contrast?SystemColors.WindowText:Ink,BorderStyle=BorderStyle.FixedSingle},580,274,202,28);

            Key(L.T("Aggiungi","Add"),792,268,104,37,false,delegate{AddGame(exe.Text);});
            gameList=Put(new ListBox{Font=body,IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=BorderStyle.FixedSingle,
                BackColor=contrast?SystemColors.Window:Color.FromArgb(242,244,246),
                ForeColor=contrast?SystemColors.WindowText:Ink,AccessibleName=L.T("Giochi selezionati","Selected games")},580,317,316,115);
            if(!contrast) {
                gameList.DrawMode=DrawMode.OwnerDrawFixed;
                gameList.ItemHeight=P(35);
                gameList.DrawItem+=GameItem;
            }
            gameList.Items.AddRange(draft.Games);
            gameList.SelectedIndexChanged+=delegate{if(removeGame!=null)removeGame.Enabled=gameList.SelectedIndex>=0;};
            gameList.KeyDown+=delegate(object sender,KeyEventArgs e) {
                if(e.KeyCode==Keys.Delete){e.Handled=true;RemoveGame();}
            };
            Key(L.T("Sfoglia…","Browse…"),580,443,151,38,false,BrowseGame);
            removeGame=Key(L.T("Rimuovi","Remove"),740,443,156,38,false,RemoveGame);
            removeGame.Enabled=false;
            gameState=Caption("",580,486,316,36,small);
            GameStatus();
        }
        void GameItem(object sender,DrawItemEventArgs e) {
            if(e.Index<0 || e.Index>=gameList.Items.Count)return;
            var area=e.Bounds;
            bool on=(e.State&DrawItemState.Selected)!=0;
            var fore=on?Color.White:Ink;
            var g=e.Graphics;
            using(var paper=new SolidBrush(on?Color.FromArgb(43,49,59):gameList.BackColor))g.FillRectangle(paper,area);
            int y=area.Top+area.Height/2,x=area.Left+P(12);
            var state=g.Save();
            try {
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var icon=new Rectangle(x,y-P(7),P(24),P(14));
                using(var path=StudioChrome.Round(icon,P(6)))
                using(var shell=new SolidBrush(on?Color.FromArgb(204,182,255):Ink))g.FillPath(shell,path);
                var accent=on?Ink:Color.White;
                using(var pen=new Pen(accent,Math.Max(1f,1.5f*factor))) {
                    g.DrawLine(pen,x+P(4),y,x+P(10),y);g.DrawLine(pen,x+P(7),y-P(3),x+P(7),y+P(3));
                }
                using(var pen=new SolidBrush(accent)) {
                    g.FillEllipse(pen,x+P(14),y,P(3),P(3));g.FillEllipse(pen,x+P(17),y-P(3),P(3),P(3));
                }
                area.X+=P(46);area.Width-=P(55);
                StudioChrome.Print(g,gameList.GetItemText(gameList.Items[e.Index]),strong,area,fore,false);
            } finally {g.Restore(state);}
            if(gameList.Focused)e.DrawFocusRectangle();
        }
        void GameStatus() {
            gameState.ForeColor=Dim;
            gameState.Text=draft.Games.Length==0?L.T("Aggiungi un gioco o scegli Sfoglia.","Add a game or choose Browse."):
                !draft.Gaming?L.T("Modalità gaming disattivata.","Game list kept while mode is off."):
                L.T("Al cambio di finestra il popup torna attivo.","The popup is available again when you switch away.");
        }
        bool AddGame(string raw) {
            string item=StudioGaming.Normalize(raw);
            if(item.Length==0) {
                gameState.Text=L.T("Indica un file .exe, ad esempio Orion.exe.","Enter a name ending in .exe, e.g. Orion.exe.");
                gameState.ForeColor=contrast?Ink:StudioChrome.Error;
                return false;
            }
            int found=Array.FindIndex(draft.Games,g=>String.Equals(g,item,StringComparison.OrdinalIgnoreCase));
            if(found<0) {
                found=gameList.Items.Add(item);
                UpdateGames();
            }
            gameList.SelectedIndex=found;
            exe.Clear();GameStatus();return true;
        }
        void RemoveGame() {
            int i=gameList.SelectedIndex;
            if(i<0)return;
            gameList.Items.RemoveAt(i);
            gameList.SelectedIndex=Math.Min(i,gameList.Items.Count-1);
            removeGame.Enabled=gameList.SelectedIndex>=0;
            UpdateGames();GameStatus();
        }
        void UpdateGames() {
            draft.Games=new string[gameList.Items.Count];
            gameList.Items.CopyTo(draft.Games,0);
            Changed();
        }
        void BrowseGame() {
            try {
                using(var dialog=new OpenFileDialog{Title=L.T("Scegli il gioco","Choose game"),
                    Filter=L.T("Programmi (*.exe)|*.exe","Programs (*.exe)|*.exe"),
                    CheckFileExists=true,RestoreDirectory=true}) {
                    if(dialog.ShowDialog(this)==DialogResult.OK)AddGame(dialog.SafeFileName);
                }
            } catch(Exception ex){ErrorNote(ex);}
        }
    }
}
