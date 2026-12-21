using System;
using System.Runtime.InteropServices;

namespace MiVol {
    // All calls use scalar values. Neither side owns memory from the other.
    static class Engine {
        const string Library="mivol_engine.dll";
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
        static extern uint mivol_abi();
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
        static extern ulong mivol_decode(uint data,uint mode,uint bank);
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
        static extern float mivol_position(float start,int value,uint mode,int step,uint reverse);
        public static bool Compatible() {
            try {
                return mivol_abi()==1 && mivol_decode(0x7f01b0,2,0)==0x000100007f010101UL &&
                    mivol_position(0,127,0,1,0)==1;
            }
            catch(DllNotFoundException) {return false;}
            catch(EntryPointNotFoundException) {return false;}
            catch(BadImageFormatException) {return false;}
        }
        // Cache bounded wire addresses on first use instead of formatting on every tick.
        static readonly string[] addresses=new string[3*16*128],physical=new string[384];
        public static Packet Decode(int data,uint mode,int bank) {
            ulong word=mivol_decode((uint)data,mode,(uint)bank);
            if(word==0)return null;
            int kind=(byte)word,ch=(byte)(word>>8),number=(byte)(word>>16);
            var p=new Packet{Value=(byte)(word>>24),Press=(word>>48)!=0};
            int step=unchecked((sbyte)(word>>32));
            if(step!=0)p.Step=step;
            if(kind==4)p.Bank=number;
            else {
                int i=((kind-1)*16+ch-1)*128+number;
                p.Input=addresses[i]??(addresses[i]=(kind==1?"CC:":kind==2?"Note:":"Pitch:")+ch+":"+number);
            }
            if(((word>>40)&1)!=0) {
                int n=(data>>8)&127,type=data&240;
                int key=type==224?256:type==176?128+n:n;
                p.Physical=physical[key]??(physical[key]=type==224?"Pitch 9":(type==176?"CC 1/":"Note 1/")+n);
            }
            return p;
        }
        public static float Position(Packet p,Binding b,float start) {
            return mivol_position(start,p.Step??p.Value,p.Step.HasValue?2u:b.Mode=="Relative"?1u:0u,b.Step,b.Reverse?1u:0u);
        }
    }
}
