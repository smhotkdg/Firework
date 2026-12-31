using System;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        int autoSequence;
        long lastFlower=-999, nextRefund;
        double previousBonus=1;
        public event Action<PendingShot> WhiteFlower;

        ShellType PickColor(int seq, ShellType fallback, bool automatic)
        {
            if(Eco.Enabled(UpgradeId.Aurora) && seq%10==9)return ShellType.Rainbow;
            var order=Eco.Spring.palette;
            if(automatic && Eco.Enabled(UpgradeId.Recall) && order.Count>0)return order[seq%order.Count];
            if(!Eco.Enabled(UpgradeId.Sakura))return fallback;
            int n=1;
            for(int k=1;k<5;k++)if(IsUnlocked((ShellType)k))n++;
            int i=(Eco.Enabled(UpgradeId.Solo)?seq/5:seq)%n;
            for(int k=0;k<5;k++)if(IsUnlocked((ShellType)k) && i--==0)return (ShellType)k;
            return fallback;
        }

        void Prepare(PendingShot s,int seq)
        {
            var snap=s.Snap;
            if(s.Manual){conductorX=s.U;conductorY=s.V;}
            if(snap.Get(UpgradeId.Solo)>0 && seq%5==4)
            {
                s.ManualPower*=3;
                s.AutoMult*=3;
            }
            s.Size=1+.22f*(s.Packed-1);
            if(s.V>.68 && snap.Get(UpgradeId.High)>0)s.Size*=1.35f;
            if(s.Manual && snap.Get(UpgradeId.Beat)>0 && Tick-lastFlower<=6+1.2*snap.Get(UpgradeId.Tempo))
                {s.OnBeat=true;s.ManualPower*=1.3;}
        }

        void SpringTick()
        {
            if(Tick==FrenzyUntil && Eco.Enabled(UpgradeId.Last))
                pending.Add(new PendingShot {Id=nextShotId++, Shell=ShellType.Red, Snap=CurrentSnapshot(),
                    U=.5,V=.6,LaunchTick=Tick,BloomTick=Tick,Secondary=true, Size=2,AutoMult=3});
            if(Tick<nextRefund || !Eco.Enabled(UpgradeId.Refund))return;
            foreach(var n in Chain.Active)
                if(n.ExpireTick<Tick && Chain.Broken(n,Tick))
                {
                    Charges=Math.Min(Charges+1,MaxCharges);
                    nextRefund=Tick+600;
                    break;
                }
        }
    }
}
