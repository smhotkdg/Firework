using System;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        PendingShot fuse;
        int beatsHit;
        long whistleTick=-999,dudUntil,giantAt=3600;
        double dudX;
        public event Action<int> Crack;
        public bool Armed=>fuse!=null;
        public bool HoldBig(double u,double v)
        {
            if(Armed)return false;
            var s=TryBig(u,v);
            if(s==null)return false;
            if(s.Snap.Get(UpgradeId.Fuse)>0){fuse=s;pending.Remove(s);}
            return true;
        }
        public void LetGo()
        {
            if(fuse==null)return;
            fuse.BloomTick=Tick+1;
            pending.Add(fuse);
            fuse=null;
        }
        void SoundTick()
        {
            if(Eco.Enabled(UpgradeId.Clack) && Tick%600<120 && Tick%24==0)
            {
                Crack?.Invoke(1);
                whistleTick=Tick;
            }
            if(Tick==whistleTick && Eco.Enabled(UpgradeId.Thunder))
            {
                Crack?.Invoke(2);
                if(Chain.Active.Count>0)
                {
                    var p=Chain.Active[Chain.Active.Count-1];
                    WhiteFlower?.Invoke(new PendingShot{U=p.U,V=p.V,Snap=CurrentSnapshot(),Id=p.Id});
                }
            }
        }
        void PowderLaunch(PendingShot s)
        {
            if(!s.Manual)return;
            var a=s.Snap;
            if(a.Get(UpgradeId.Whistle)>0)
            {
                if(Math.Abs(Tick-whistleTick)<=9 && !s.OnBeat){s.OnBeat=true;s.ManualPower*=1.3;}
                whistleTick=s.BloomTick;
                Crack?.Invoke(0);
            }
            if(a.Get(UpgradeId.Horizon)>0 && Tick>=giantAt)
            {
                giantAt=Tick+3600;s.Size=3;s.ManualPower*=2;
            }
            if(a.Get(UpgradeId.Dud)>0 && s.Id%19==3){s.Dud=true;s.V=0;}
            if(s.OnBeat && a.Get(UpgradeId.Drum)>0 && ++beatsHit%8==0)
                for(int i=0;i<laneNext.Length;i++)laneNext[i]=Tick;
        }
        void PowderBloom(PendingShot s)
        {
            if(s.Secondary)return;
            var a=s.Snap;
            if(a.Get(UpgradeId.Dud)>0 && Tick<dudUntil && Math.Abs(s.U-dudX)<.13 && s.V<.33)
            {
                dudUntil=0;Bonus(s,dudX,.17,6,2);
            }
            if(s.Manual && a.Get(UpgradeId.EchoHill)>0)Bonus(s,1-s.U,.4,120,.55f);
            if(!s.Large)return;
            if(a.Get(UpgradeId.TwoTone)>0)Bonus(s,s.U,s.V,14,.85f,ShellType.Purple);
            if(a.Get(UpgradeId.ShellPair)>0)Bonus(s,s.U,s.V,65,.88f,ShellType.Pink,Motif.Star);
            if(a.Get(UpgradeId.FiveRounds)>0)
                for(int i=1;i<=4;i++)Bonus(s,s.U+.018*i,s.V,12*i,.65f);
        }
    }
}