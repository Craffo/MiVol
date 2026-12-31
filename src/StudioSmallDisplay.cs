using System;
using System.Drawing;

namespace MiVol {
    internal sealed partial class StudioIndicator {
        // Reflow before DPI scaling, keeping the value larger than the caption.
        void DrawReduced(string style) {
            if(style==Minimal)SmallLine();
            else if(style==Compact)SmallCapsule();
            else SmallStudio();
        }
        void SmallStudio(){
            if(!contrast) {
                Block(new Rectangle(0,1,211,48),11,Ink(0x9ca5ae),Ink(0x636972),Dark(171));
                Block(new Rectangle(0,0,211,47),11,Ink(0xf0f2f4),Ink(0xb4bdc6),White(140),35);
                Block(new Rectangle(26,5,181,39),7,White(188),White(153),White(100));
                Block(new Rectangle(26,4,181,39),7,Ink(0x2a2e33),Ink(0x101419),Ink(0x0d1114),75);
            }
            var st=g.Save();
            g.TranslateTransform(4.5f,15f);g.ScaleTransform(.7f,.7f);Logo(0,0,contrast?InkText:Incised);g.Restore(st);
            if(!IsLevel){SmallNotice(34,23,165);return;}
            string top=Pickup?L.T("AGGANCIO ","PICKUP ")+Pct(value.Physical)+" "+Direction:value.Context;
            top=(top??"").Replace("   /   "," / ");
            Text(top,34,12,108,10,contrast?InkText:Pickup?tint:Sub,1,near,9);
            Text(value.Title,34,24,109,15,InkText,0,near,12);
            Text(Reading,141,20,58,value.Muted?16:21,tint,0,far,13);
            Segments(35,36,30,5.48f,3.6f);
        }
        void SmallCapsule() {
            if(!contrast) {
                Block(new Rectangle(0,0,173,39),13,Ink(0x383e45),Ink(0x13181e),Dark(204),65);
                Block(new Rectangle(1,1,171,37),12,White(13),Dark(47),White(55));
                Circle(20,21,14.9f,White(44));Circle(20,20,14.8f,Dark(205));
            }
            var st=g.Save();
            g.TranslateTransform(20,20);g.ScaleTransform(.69f,.69f);
            if(IsLevel)AppSymbol(0,0);else MessageIcon(0,0);
            g.Restore(st);
            if(!IsLevel){SmallNotice(39,20,126);return;}
            Text(value.Title,39,14,Pickup?57:75,14,InkText,0,near,11);
            string right=Pickup?Pct(value.Physical)+" "+Direction+" "+Pct(value.Amount):Reading;
            Text(right,Pickup?95:113,14,Pickup?69:51,Pickup?12:16,tint,0,far,11);
            Segments(40,27,24,5.22f,4.7f);
        }
        void SmallLine() {
            if(!contrast)Block(new Rectangle(0,0,147,31),9,Ink(0x2b3038),Ink(0x15181c),White(86),53);
            if(!IsLevel){SmallNotice(8,16,132);return;}
            Text(value.Title,9,13,Pickup?60:82,14,InkText,0,near,11);
            string right=Pickup?Pct(value.Physical)+" "+Direction+" "+Pct(value.Amount):Reading;
            Text(right,Pickup?68:88,13,Pickup?71:51,Pickup?12:15,tint,0,far,11);
            Rule(10,25,138,25,contrast?Color.FromArgb(95,InkText):White(55),2.6f);
            float endpoint=10+128*value.Amount;
            if(value.Muted){
                for(float x=10;x<endpoint-1;x+=5)Rule(x,26,x+1.6f,24,tint,1.65f);
            }else if(value.Amount>0)Rule(10,25,endpoint,25,tint,2.6f);
            if(Pickup){
                float at=10+128*value.Physical;
                Circle(at,25,3.4f,contrast?SystemColors.Window:Incised);Circle(at,25,2.1f,InkText);
            }
        }
        void SmallNotice(int x,int y,int width){
            string sub=value.Kind==IndicatorKind.Hold?L.T("Rilascia sì · Ruota no","Release yes · Turn no"):
                String.IsNullOrEmpty(value.Note)?value.Context:value.Note;
            if(value.Kind==IndicatorKind.Layer) {
                Text(value.Title,x,y,width/2,15,tint,0,near,12);
                Text(value.Context,x+width/2,y,width/2,10,contrast?InkText:Sub,1,far,9);
                return;
            }
            if(value.Kind==IndicatorKind.Warning && String.IsNullOrEmpty(value.Note)) {
                Text(value.Title,x,y,width,14,tint,0,middle,10);return;
            }
            Text(value.Title,x,y-6,width,13,InkText,0,near,11);
            Text(sub,x,y+7,width,11,tint,0,near,10);
        }
    }
}
