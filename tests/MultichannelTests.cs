using System;

namespace MiVol {
    static partial class OutputChangeTests {
        sealed class MultiChannel : ChannelVolume {
            readonly float[] basis,levels;
            public float Expected=1;
            public MultiChannel(int count) {
                basis=new float[count];
                for(int i=0;i<count;i++)basis[i]=i==0 ? 1f : (i==count-1 ? 0f : (i+1f)/count);
                levels=(float[])basis.Clone();
            }
            public void Count(out uint count) {count=(uint)basis.Length;}
            public void SetOne() {throw new NotSupportedException();}
            public void GetOne() {throw new NotSupportedException();}
            public void SetAll(uint count,float[] values,ref Guid context) {
                Require(count==basis.Length && values.Length==basis.Length,"invalid multichannel write");
                Array.Copy(values,levels,values.Length);
            }
            public void GetAll(uint count,float[] values) {
                Require(count==basis.Length && values.Length==basis.Length,"invalid multichannel read");
                Array.Copy(levels,values,values.Length);
            }
            public void Check() {
                for(int i=0;i<basis.Length;i++) {
                    Require(Near(levels[i],basis[i]*Expected),"incorrect channel scaling or inactive endpoint changed");
                    if(Expected==0 || basis[i]==0)Require(levels[i]==0,"lost exact channel silence");
                }
            }
        }

        static void MultichannelSweep() {
            int[] sizes={1,2,6,8};
            var outputs=new MultiChannel[sizes.Length];
            var keys=new string[sizes.Length];
            for(int i=0;i<sizes.Length;i++) {
                outputs[i]=new MultiChannel(sizes[i]);
                keys[i]=SoftMaster.SessionKey("endpoint"+i,"same-app","same-instance");
            }
            var p=Profile.Factory(false);
            p.Slots[8].Target=p.Slots[41].Target="softmaster";
            var pickup=new[]{new Pickup(),new Pickup()};
            var audio=new Audio {Software=new SoftMaster(null)};
            float desired=1;
            try {
                for(int step=0;step<2048;step++) {
                    int bank=(step/128)%2, raw=(step*37)%128;
                    int index=(step/5)%outputs.Length;
                    bool available=step%17!=0;
                    var next=new Audio();
                    if(available)next.Channels.Add(keys[index],outputs[index]);
                    next.TakeOver(audio); audio.Dispose(); audio=next;
                    if(available)outputs[index].Expected=desired;
                    foreach(var output in outputs)output.Check();
                    var packet=Packet.Decode(0xe8+(raw<<16),true,bank);
                    var slot=p.Slots[p.Match(packet.Input)];
                    var move=pickup[bank].Move(packet.Value,audio.Software.Gain,slot.Mode,slot.Target);
                    Require(move.HasValue && audio.Write(slot.Target,move,null),"multichannel move");
                    desired=raw/127f;
                    Require(Near(audio.Software.Gain,desired),"gesture lost during output change");
                    if(available)outputs[index].Expected=desired;
                    foreach(var output in outputs)output.Check();
                }
            } finally {audio.Dispose();}
            Console.WriteLine("OK - 2048 MC fader events on both layers, 1/2/6/8 channels and output gaps");
        }
    }
}
