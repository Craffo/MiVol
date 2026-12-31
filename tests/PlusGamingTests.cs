using System;

namespace MiVol {
    internal static class PlusGamingTests {
        internal static int Run() {
            int checks=0;
            Action<bool,string> check=delegate(bool ok,string message){
                if(!ok)throw new InvalidOperationException("StudioGaming: "+message);
                checks++;
            };
            check(StudioGaming.Normalize("  Arcade.exe  ")=="Arcade.exe","bare name");
            check(StudioGaming.Normalize("\"C:\\My Games\\Race 2.exe\"")=="Race 2.exe","quoted path");
            check(StudioGaming.Normalize("D:/Arcade/Flight.Sim.EXE")=="Flight.Sim.EXE","dots and capitals");
            check(StudioGaming.Normalize(@"\\server\games\Étoile.exe")=="Étoile.exe","pure UNC parsing");
            check(StudioGaming.Normalize(new string('x',251)+".exe").Length==255,"component length");
            foreach(string item in new[]{null,"","  ",".exe","...exe","*.exe","game","game.dll","game.exe.txt",
                "game.exe -fullscreen","\"game.exe","foo:game.exe","a|b.exe","a?b.exe","a\0b.exe",
                @"C:\Games\","C:\\bad\0\\game.exe",new string('x',252)+".exe"})
                check(StudioGaming.Normalize(item)=="","invalid entry");
            var list=new[]{@"C:\Games\Arcade.exe",null,"*.exe","arcade.EXE","Flight.Sim.exe","D:/Arcade/FLIGHT.sim.exe"};
            var clean=StudioGaming.Clean(list);
            check(clean.Length==2 && clean[0]=="Arcade.exe" && clean[1]=="Flight.Sim.exe","first spelling and order");
            check(list[0]==@"C:\Games\Arcade.exe" && list.Length==6,"input unmodified");
            check(StudioGaming.Clean(null).Length==0 && StudioGaming.Clean(new string[0]).Length==0,"empty list");
            check(StudioGaming.Matches(list,"ARCADE.EXE"),"case-insensitive executable");
            check(StudioGaming.Matches(clean,@"D:\Other\arcade.exe"),"same name from another directory");
            check(StudioGaming.Matches(clean,"flight.SIM.exe"),"multiple dots");
            foreach(string foreground in new[]{null,"","Arcade","OtherArcade.exe","ArcadeLauncher.exe","Arcade.exe.bak","*.exe"})
                check(!StudioGaming.Matches(list,foreground),"exact match only");
            check(!StudioGaming.Matches(null,"Arcade.exe"),"no list");
            check(!StudioGaming.Matches(new[]{null,"","*.exe"},""),"invalid names never match");
            // Only exercise guards that return before any Windows API call.
            check(!StudioGaming.Blocks(null),"missing preferences");
            check(!StudioGaming.Blocks(new OverlayOptions{Gaming=false,Games=clean}),"disabled");
            check(!StudioGaming.Blocks(new OverlayOptions{Gaming=true,Games=null}),"missing games");
            check(!StudioGaming.Blocks(new OverlayOptions{Gaming=true,Games=new string[0]}),"empty games");
            check(!StudioGaming.Blocks(new OverlayOptions{Gaming=true,Games=new[]{null,"","*.exe"}}),"invalid games");
            var decision=new StudioGaming.Decision();
            int reads=0;
            Func<int,string> resolve=pid=>{reads++;return pid==9?"Arcade.exe":pid==10?"Tool.exe":null;};
            int total=0;
            for(int i=0;i<10000;i++)
                if(decision.Lookup(clean,9,i/10,resolve))total++;
            check(total==10000 && reads==4,"one lookup per 250 ms with continuous input");
            check(!decision.Lookup(clean,10,999,resolve) && reads==5,"instant focus change");
            check(decision.Lookup(clean,9,999,resolve) && reads==6,"instant return to game");
            check(!decision.Lookup(new[]{"Other.exe"},9,999,resolve) && reads==7,"new rules bypass cached decision");
            check(!decision.Lookup(clean,11,1000,resolve),"unreadable foreground");
            check(!decision.Lookup(clean,0,1000,resolve) && reads==8,"no active process");
            check(decision.Lookup(clean,9,Int32.MaxValue-12,resolve) &&
                decision.Lookup(clean,9,Int32.MinValue+15,resolve) && reads==9,"tick wrap");
            return checks;
        }
    }
}
