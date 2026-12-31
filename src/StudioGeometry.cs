using System;
using System.Drawing;

namespace MiVol {
    partial class Desk {
        // Logical units shared by paint, pointer input, keyboard focus and MSAA.
        const int GlassTop=80,GlassHeight=109,MiniDialY=263,MiniDialRadius=51;
        static Rectangle MixerRect(int id) {
            switch(id) {
                case 8:return new Rectangle(1008,GlassTop,116,456);
                case 99:return new Rectangle(1022,545,88,36);
                case 101:return new Rectangle(1076,19,49,47);
                case 102:case 103:return new Rectangle(550+55*(id-102),24,54,36);
                case 104:return new Rectangle(945,23,111,38);
                case 105:return new Rectangle(690,23,137,38);
                case 106:return new Rectangle(624,601,149,40);
                case 107:return new Rectangle(507,601,114,40);
                case 108:return new Rectangle(968,601,157,40);
                case 109:return new Rectangle(791,601,47,40);
                case 110:return new Rectangle(842,601,47,40);
                case 111:return new Rectangle(893,601,54,40);
                case 112:return new Rectangle(828,23,116,38);
                case 113:return new Rectangle(510,601,47,40);
                case 114:return new Rectangle(722,601,47,40);
                case 115:return new Rectangle(185,17,278,50);
            }
            if(id<0 || id>=33)return Rectangle.Empty;
            if(id<8)return new Rectangle(32+id*121,GlassTop,111,250);
            if(id<17)return new Rectangle(43+(id-9)*121,337,89,34);
            return new Rectangle(32+(id-17)%8*121,404+(id-17)/8*96,111,82);
        }
        static Rectangle MixerBoardRect(Rectangle cell) {
            // Project the existing logical grid into the space below the glass.
            int y=GlassTop+(cell.Y-154)*520/440;
            int bottom=GlassTop+(cell.Bottom+12-154)*520/440-12;
            return Rectangle.FromLTRB(cell.Left,y,cell.Right,bottom);
        }
        static int MixerHeaderHeight(Rectangle cell) {
            return Math.Min(GlassHeight,Math.Max(47,cell.Height*28/100));
        }
        static int MixerMuteHeight(Rectangle cell) {return Math.Min(40,cell.Height/6);}
        static Rectangle MixerMute(Rectangle cell) {
            int height=MixerMuteHeight(cell);
            return new Rectangle(cell.Left+cell.Width/2-42,cell.Bottom-height+1,84,height-2);
        }
        static Rectangle MixerRail(Rectangle cell) {
            int pad=cell.Height<285?20:31;
            int top=cell.Top+MixerHeaderHeight(cell)+pad;
            int end=cell.Bottom-MixerMuteHeight(cell)-pad;
            return new Rectangle(cell.Left,top,cell.Width,Math.Max(1,end-top));
        }
        static float RailValue(Rectangle rail,float y) {
            return Math.Max(0,Math.Min(1,(rail.Bottom-y)/rail.Height));
        }
        static Rectangle MasterRail {
            get{return Contrast?new Rectangle(1008,235,116,240):new Rectangle(1008,244,116,269);}
        }
        Rectangle BoardRail(int i) {
            var r=grid.Cells[i];
            return Contrast?new Rectangle(r.X,r.Y+60,r.Width,r.Height-134):MixerRail(MixerBoardRect(r));
        }
        int MixerHit(PointF p) {
            if(p.X<0 || p.Y<0 || p.X>=W || p.Y>=H)return -1;
            var point=Point.Truncate(p);
            foreach(int id in Order)if(ActualBounds(id).Contains(point))return id;
            return -1;
        }
    }
}
