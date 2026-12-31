using System;

namespace MiVol {
    // Synthetic UI packets only. No driver, process, clock delay or audio endpoint.
    internal static class StudioLearnTests {
        static Packet P(string input,int v) {
            return new Packet{Input=input,Value=v,Press=v!=0};
        }
        static void Check(bool ok,string text) {
            if(!ok)throw new InvalidOperationException("Studio Learn: "+text);
        }
        internal static void Run() {
            Sequence();
            Corrections();
            Buttons();
            PassiveTest();
            AssignmentRoundTrip();
        }
        static void Sequence() {
            var d=ControlLayout.Create(5,0,3);
            Check(StudioGrid.Arrange(d,2) && StudioGrid.Move(d,0,1,0),"side layout with swapped faders");
            new LayoutGrid(d);
            var learn=new StudioLearn(d);
            learn.Start(-1);
            Check(learn.Selected==1 && learn.Listening,"start in visual order");
            Check(!learn.Receive(null) && !learn.Receive(new Packet{Bank=1}),"ignore non-controls");
            Check(!learn.Receive(P("Note:1:36",0)),"ignore note release while learning faders");
            Check(learn.Receive(P("Note:1:36",127)) && learn.Conflict && learn.Selected==1,"wrong type");
            Check(learn.Receive(P("CC:1:20",0),100) && learn.Selected==0 && !learn.Conflict,"zero is valid fader data");
            for(int t=120;t<=900;t+=20)Check(!learn.Receive(P("CC:1:20",t/10),t),"fader stream");
            Check(learn.Receive(P("CC:1:20",42),1400) && learn.Conflict && learn.Message.Contains("CC 20"),"duplicate after quiet period");
            Check(d.Match("CC:1:20")==1 && d.Items[0].Map.Input=="","conflict preserves previous mapping");
            Check(learn.Receive(P("CC:1:21",64)) && learn.Selected==2 && !learn.Conflict,"recover from duplicate");
            for(int n=2;n<5;n++)Check(learn.Receive(P("CC:1:"+(20+n),64),1450+n*10) && learn.Selected==n+1,"next control");
            Check(!learn.Receive(P("CC:1:24",0),1500) && !learn.Receive(P("CC:1:24",4),1520),
                "tail of fader stream at zero while waiting for the first button");
            for(int n=0;n<3;n++) {
                string note="Note:1:"+(36+n);
                Check(learn.Receive(P(note,127)) && d.Match(note)==5+n,"assign on press");
                Check(!learn.Receive(P(note,0)),"one link per press");
            }
            Check(!learn.Listening && learn.FirstFree==-1 && !learn.Conflict,"finish");
            learn.Start(-1);
            Check(!learn.Listening,"no implicit overwrite");
            learn.Undo();
            Check(learn.Selected==7 && learn.Listening && d.Match("Note:1:38")==-1,"undo reopens last slot");
            learn.Undo();
            Check(learn.Selected==6 && d.Match("Note:1:37")==-1 && d.Match("Note:1:36")==5,"undo chain");
            learn.Skip();
            Check(learn.Selected==7 && learn.Listening,"skip one");
            learn.Skip();
            Check(learn.Selected==6 && learn.Listening,"wrap to first free");
        }
        static void Corrections() {
            var d=ControlLayout.Create(1,1,0);
            d.Items[0].Map.Input="CC:2:5";
            var learn=new StudioLearn(d){AutoNext=false};
            learn.Start(0);
            Check(learn.Receive(P("Pitch:2:0",127)) && learn.Values[0]==100 && !learn.Listening,"manual advance");
            Check(!learn.Receive(P("CC:3:8",50)) && d.Match("Pitch:2:0")==0 && d.Match("CC:2:5")==-1,"paused");
            d.Items[0].Map.Target="app:spotify";
            learn.Undo();
            Check(d.Match("CC:2:5")==0 && d.Match("Pitch:2:0")==-1 && d.Items[0].Map.Target=="app:spotify",
                "restore old address only");
            Check(!learn.CanUndo && learn.Values[0]==-1 && learn.Listening,"restore previous feedback");
            learn.Pause();
            Check(!learn.Conflict && learn.Message=="" && !learn.Listening,"clear notices");
            learn.Start(-1);
            Check(learn.Selected==1 && learn.Receive(P("CC:3:5",50)) && !learn.Listening,"same CC on another channel");
            d.Validate();
        }
        static void Buttons() {
            var d=ControlLayout.Create(1,0,2);
            d.Move(1,0);
            var learn=new StudioLearn(d);
            learn.Start(-1);
            Check(learn.Selected==0 && !learn.Receive(P("CC:1:64",0)),"row order, ignore button up");
            Check(learn.Receive(P("Pitch:1:0",64)) && learn.Conflict,"pitch not a button");
            Check(learn.Receive(P("CC:1:64",127),Int32.MaxValue-5) && learn.Selected==1,"learn momentary CC");
            Check(!learn.Receive(P("CC:1:64",127),Int32.MinValue+5),"burst across tick wrap");
            Check(!learn.Receive(P("CC:1:64",0)) && !learn.Conflict && learn.Selected==1,"release crossing into fader");
            Check(learn.Receive(P("CC:1:64",127)) && learn.Conflict,"new press, duplicate");
            learn.Pause();
            Check(learn.Test(P("CC:1:64",127)) && learn.Tested[0] && learn.Values[0]==100,"button test");
            Check(!learn.Test(P("CC:1:64",127)) && learn.Test(P("CC:1:64",0)) && learn.Values[0]==0,"release updates once");
        }
        static void AssignmentRoundTrip() {
            var d=ControlLayout.Create(2,1,1,4);
            d.Port="Panel A";
            Check(StudioGrid.Arrange(d,1),"arrange assignment fixture");
            new LayoutGrid(d);
            var learn=new StudioLearn(d);
            learn.Start(-1);
            Check(learn.Receive(P("CC:1:20",127)) && learn.Receive(P("CC:1:21",64)) &&
                learn.Receive(P("CC:1:22",32)) && learn.Receive(P("Note:1:36",127)),"learn complete fixture");
            var editor=d.Copy();
            editor.Items[0].Map.Name="Spotify";
            editor.Items[0].Map.Target="app:spotify";
            Check(learn.ApplyAssignments(editor) && learn.CanUndo && learn.Values[0]==100,
                "assignment preserves Learn feedback and undo");
            Check(learn.Active==-1 && !Array.Exists(learn.Tested,b=>b),"Learn is not a passive test");
            Check(learn.Test(P("CC:1:20",0)) && learn.Test(P("Note:1:36",127)) &&
                learn.Test(P("CC:1:22",127)) && learn.Test(P("CC:1:21",127)),"verify each MIDI address");
            editor=d.Copy();
            editor.Items[1].Map.Name="Active app";
            editor.Items[1].Map.Target="focus";
            Check(learn.ApplyAssignments(editor) && learn.Active==1 && Array.TrueForAll(learn.Tested,b=>b)
                && learn.Values[0]==0 && learn.Values[1]==100,"renaming preserves zero, position and checks");
            editor.Items[1].Map.Name="Changed after save";
            Check(d.Items[1].Map.Name=="Active app" && d.Items[1].Map.Target=="focus","independent binding copy");
            editor=d.Copy();
            editor.Items[0].Map.Input="CC:1:21";
            editor.Items[1].Map.Input="";
            Check(learn.ApplyAssignments(editor) && learn.Active==-1 && learn.Values[0]==-1 && learn.Values[1]==-1
                && !learn.Tested[0] && !learn.Tested[1] && !learn.CanUndo,"reassigning clears both changed inputs");
            Check(learn.Tested[2] && learn.Values[2]==100 && learn.Tested[3] && learn.Values[3]==100
                && d.Match("CC:1:20")==-1 && d.Match("CC:1:21")==0,"unrelated checks survive and routes are rebuilt");
            Check(learn.Test(P("CC:1:21",0)) && learn.Active==0,"new route works at zero");
            learn.Start(0);
            Check(learn.Receive(P("CC:1:24",127)) && learn.Active==-1 && !learn.Tested[0] &&
                learn.Values[0]==100,"relearn invalidates old check even when a value arrives");
            learn.Pause();
            Check(learn.Tested[2] && learn.Tested[3],"pausing alone retains unrelated checks");
            learn.ResetTest();
            Check(learn.Active==-1 && !Array.Exists(learn.Tested,b=>b),"explicit restart clears all checks");
            Check(learn.Test(P("CC:1:22",127)),"test after restart");
            d.Port="Panel B";learn.Pause();
            Check(learn.Active==-1 && !Array.Exists(learn.Tested,b=>b) && Array.TrueForAll(learn.Values,v=>v==-1),
                "matching addresses on a different port have no prior readings");
        }
        static void PassiveTest() {
            var d=ControlLayout.Create(1,1,1);
            d.Items[0].Map=new Binding{Input="CC:1:5",Reverse=true};
            d.Items[1].Map=new Binding{Input="CC:1:6",Mode="Relative",Step=3};
            d.Items[2].Map=new Binding{Input="Note:1:7",Target="key:Ctrl+C"};
            var learn=new StudioLearn(d);
            Check(!learn.Test(null) && !learn.Test(P("CC:2:5",0)) && !learn.Test(P("Note:1:7",0)),"ignore stray packets");
            Check(learn.Active==-1 && !learn.Tested[2],"release cannot check off a button");
            Check(learn.Test(P("CC:1:5",0)) && learn.Values[0]==100 && learn.Tested[0],"reverse fader");
            Check(!learn.Test(P("CC:1:5",0)),"skip redundant repaint");
            Check(learn.Test(P("CC:1:6",1)) && learn.Values[1]==53,"relative increment");
            Check(learn.Test(P("CC:1:6",127)) && learn.Values[1]==50,"relative decrement");
            Check(learn.Test(P("Note:1:7",76)) && learn.Values[2]==100,"button responds to velocity");
            Check(learn.Test(P("CC:1:5",127)) && learn.Test(P("Note:1:7",0)) && learn.Active==0,
                "button release does not steal focus");
            learn.ResetTest();
            Check(!learn.Tested[0] && !learn.Tested[1] && !learn.Tested[2] && learn.Active==-1,"repeat test");
            learn.Start(2);
            Check(!learn.Test(P("Note:1:7",96)) && !learn.Tested[2],"learn and test are exclusive");
        }
    }
}
