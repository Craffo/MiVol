using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MiVol {
    // Positive values are bars, negative values are single dots. Zero is dark.
    public sealed class LedStep {
        public int Ms=250, Keys;
        public int[] Rings=new int[8];
        public LedStep Copy() { return new LedStep { Ms=Ms, Keys=Keys, Rings=(int[])Rings.Clone() }; }
        public bool Lit(int i) { return (Keys&(1<<i))!=0; }
        public void Set(int i,bool on) { if(on) Keys|=1<<i; else Keys&=~(1<<i); }
        public void Apply(int[] values,bool[] reserved,bool protect) {
            for(int i=0;i<8;i++) values[i]=Rings[i]>0?32+Rings[i]:-Rings[i];
            for(int i=0;i<16;i++) if(!protect || !reserved[i]) values[8+i]=Lit(i)?127:0;
        }
    }

    public sealed class LedSequence {
        public const int Limit=128;
        public string Name=L.T("Nuovo effetto","New effect");
        public bool Loop=true, Protect=true;
        public List<LedStep> Frames=new List<LedStep>();
        public LedSequence Copy() {
            return new LedSequence { Name=Name,Loop=Loop,Protect=Protect,Frames=Frames.Select(f=>f.Copy()).ToList() };
        }
        public void Validate() {
            if(String.IsNullOrWhiteSpace(Name) || Name.Length>32 || Frames==null || Frames.Count<1 || Frames.Count>Limit ||
                Frames.Any(f=>f==null || f.Ms<50 || f.Ms>30000 || f.Keys<0 || f.Keys>65535 ||
                f.Rings==null || f.Rings.Length!=8 || f.Rings.Any(v=>v < -11 || v>11)))
                throw new InvalidDataException(L.T("Sequenza LED non valida.","Invalid LED sequence."));
        }
        public int Duration() { return Frames.Sum(f=>f.Ms); }
        public int At(long elapsed,out int delay) {
            long t=Math.Max(0,elapsed);
            if(Loop)t%=Duration();
            for(int i=0;i<Frames.Count;i++) {
                if(t<Frames[i].Ms) { delay=Frames[i].Ms-(int)t; return i; }
                t-=Frames[i].Ms;
            }
            delay=-1; return -1;
        }
        public static LedSequence Example() {
            var seq=new LedSequence { Name=L.T("Marea","Tide") };
            for(int k=0;k<8;k++) {
                var f=new LedStep { Ms=220 };
                for(int i=0;i<8;i++) {
                    int n=(int)Math.Round(6+5*Math.Sin((i-k)*Math.PI/4));
                    f.Rings[i]=n;
                    f.Set(i,n>=9); f.Set(i+8,n>=6);
                }
                seq.Frames.Add(f);
            }
            return seq;
        }
    }
}
