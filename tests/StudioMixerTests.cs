using System;
using System.Collections.Generic;
using System.Drawing;

namespace MiVol {
    partial class Desk {
        static void CheckMixerRail(Rectangle rail,Rectangle owner) {
            Check(rail.Height>0 && rail.Width>0 && owner.Contains(rail),"Fader travel inside channel");
            Check(RailValue(rail,rail.Bottom)==0f && RailValue(rail,rail.Top)==1f,"Rail endpoints 0% and 100%");
            Check(Math.Abs(RailValue(rail,rail.Bottom-rail.Height*.25f)-.25f)<.00001f,"Rail 25% from bottom");
            Check(RailValue(rail,rail.Bottom+12)==0f && RailValue(rail,rail.Top-12)==1f,"Clamp beyond travel");
        }

        static void CheckMixerAreas(List<Rectangle> areas) {
            var surface=new Rectangle(0,0,W,H);
            for(int i=0;i<areas.Count;i++) {
                var area=areas[i];
                Check(area.Width>0 && area.Height>0 && surface.Contains(area),"Mixer hit area inside surface");
                for(int j=0;j<i;j++)
                    Check(!area.IntersectsWith(areas[j]),"Overlapping mixer hit areas "+j+" and "+i);
            }
        }

        static void CheckMixerGrid(ControlLayout layout) {
            layout.Validate();
            var grid=new LayoutGrid(layout);
            for(int pageIndex=0;pageIndex<grid.Pages;pageIndex++) {
                var areas=new List<Rectangle>{StripWindow};
                foreach(int id in new[]{109,110,111,112,115,105,104,101,108})areas.Add(MixerRect(id));
                if(pageIndex>0)areas.Add(MixerRect(113));
                if(pageIndex+1<grid.Pages)areas.Add(MixerRect(114));
                for(int i=grid.Starts[pageIndex];i<grid.Starts[pageIndex+1];i++) {
                    var item=layout.Items[i];
                    var cell=grid.Cells[i];
                    var r=MixerBoardRect(cell);
                    Check(r.Left==cell.Left && r.Width==cell.Width,"Board projection retains columns");
                    Check(r.Top>=GlassTop && r.Bottom<=MixerRect(108).Top,"Controls clear the toolbar and footer");
                    if(StudioGrid.IsFree(layout)) {
                        Check(r.Top==GlassTop+52*item.Y && r.Height==52*StudioGrid.Height(item.Kind)-12,
                            "Free placement preserves half-button offsets and gutters");
                    }
                    if(item.Continuous) {
                        var mute=MixerMute(r);
                        Check(r.Contains(mute) && mute.Top>r.Top+MixerHeaderHeight(r) &&
                            mute.Left+mute.Width/2==r.Left+r.Width/2,"Mute is centered below the display");
                    }
                    if(item.Kind=="Fader") {
                        var rail=MixerRail(r);
                        CheckMixerRail(rail,r);
                        Check(rail.Top-18>=r.Top+MixerHeaderHeight(r) && rail.Bottom+18<r.Bottom-MixerMuteHeight(r),
                            "Fader thumb clears readout and mute at both limits");
                    }
                    areas.Add(r);
                }
                CheckMixerAreas(areas);
            }
        }

        static void StudioMixerLogic() {
            Check(order[0]==115 && order[order.Length-1]==108,"Tab starts at the port and ends at background");
            var mini=new List<Rectangle>{StripWindow};
            foreach(int id in order)mini.Add(MixerRect(id));
            CheckMixerAreas(mini);
            foreach(var bank in new[]{new[]{115,102,103,105,112,104,101},new[]{107,106,109,110,111,108}}){
                for(int n=1;n<bank.Length;n++){
                    Check(MixerRect(bank[n-1]).Right<=MixerRect(bank[n]).Left,"Console tools follow panel order");
                    Check(Array.IndexOf(order,bank[n-1])<Array.IndexOf(order,bank[n]),"Tab follows the panel");
                }
            }
            var master=MixerRect(8);
            var mute=MixerRect(99);
            CheckMixerRail(MasterRail,master);
            Check(master.Bottom<=mute.Top && master.Left+master.Width/2==mute.Left+mute.Width/2,
                "Mini master mute is separate and centered");
            for(int i=0;i<8;i++) {
                var knob=MixerRect(i);
                var press=MixerRect(i+9);
                Check(knob.Bottom<=press.Top && knob.Left+knob.Width/2==press.Left+press.Width/2,
                    "Mini encoder and press targets align");
                Check(MixerRect(i+17).Left==knob.Left && MixerRect(i+25).Left==knob.Left,
                    "Both Mini shortcut rows follow the controller columns");
            }
            Check(MixerRect(-1).IsEmpty && MixerRect(1000).IsEmpty,"Unknown controls have no hit box");

            var board=ControlLayout.Create(5,0,3);
            for(int pattern=0;pattern<3;pattern++) {
                Check(StudioGrid.Arrange(board,pattern),"Build 5+3 preset");
                CheckMixerGrid(board);
            }
            Check(StudioGrid.Move(board,6,5,3) && StudioGrid.Move(board,0,1,0),"Offset a side key and swap two faders");
            CheckMixerGrid(board);
            var mixed=ControlLayout.Create(2,5,7);
            Check(StudioGrid.Arrange(mixed,2),"Build mixed controller");
            CheckMixerGrid(mixed);
            // Legacy rows may reuse positions on different pages.
            CheckMixerGrid(ControlLayout.Create(17,8,24));
        }
    }
}
