using System;
using System.Collections.Generic;

namespace Fireworks
{
    public sealed partial class Economy
    {
        public readonly HashSet<Motif> Forms=new HashSet<Motif>();
        static readonly Motif[] arts={Motif.Heart,Motif.Star,Motif.Crossette,Motif.Jellyfish,Motif.Butterfly,
            Motif.Galaxy,Motif.Strobe,Motif.Smile,Motif.Atom,Motif.Comet};
        public bool Known(UpgradeId id)=>id<UpgradeId.HeartArt || id>UpgradeId.CometArt || Forms.Contains(arts[id-UpgradeId.HeartArt]);
        public static bool Art(PendingShot s,UpgradeId id)
        {
            if(s.Snap.Get(id)==0)return false;
            var form=arts[id-UpgradeId.HeartArt];
            bool Has(Motif m)
            {
                int k=ComboDefs.IndexOf(m);
                return m==form || k>=0 && (ComboDefs.A[k]==form || ComboDefs.B[k]==form);
            }
            return Has(s.Snap.M1)||Has(s.Snap.M2);
        }
    }

    public sealed partial class GameSim
    {
        public SkyGuest Wish1,Wish2;
        public double FerryX=>.5+.38*Math.Sin(Tick*.0018);
        public readonly List<double> Lamps=new List<double>();
        public long FishUntil,WaveUntil,RiseUntil;
        public double PondX;
        int best;
        long nextWish=1,flyUntil;
        void Bonus(PendingShot src,double x,double y,int delay,float size=.5f,ShellType? color=null,Motif shape=Motif.None)
        {
            if(src.Secondary)return;
            var snap=src.Snap;
            if(shape!=Motif.None)snap.M1=shape;
            pending.Add(new PendingShot{Secondary=true,Snap=snap,Shell=color??src.Shell,Id=nextShotId++,Size=size,
                LaunchTick=Tick,BloomTick=Tick+delay,U=Math.Clamp(x,0,1),V=Math.Clamp(y,0,1),AutoMult=.45});
        }

        void RiverTick()
        {
            if(Eco.Enabled(UpgradeId.Wish) && Tick>=nextWish)
            {
                long i=Tick/2700;
                Wish1=new SkyGuest{Open=true,X=PetalRound.U(i),Y=PetalRound.V(i),R=.14};
                Wish2=new SkyGuest{Open=Eco.Enabled(UpgradeId.Friend),X=1-Wish1.X,Y=1-Wish1.Y,R=.14};
                nextWish=Tick+2700;
            }
            if(Tick%480==0 && Eco.Enabled(UpgradeId.Ferry))
            {
                var boat=new PendingShot{Id=nextShotId++,U=FerryX,V=.26,LaunchTick=Tick,BloomTick=Tick+Rules.FlightTicks,
                    Secondary=true,Snap=CurrentSnapshot(),Shell=ShellType.Gold,Size=.78f};
                if(Eco.Enabled(UpgradeId.BoatHeart))boat.Snap.M1=Motif.Heart;
                pending.Add(boat);
                Launched?.Invoke(boat);
            }
        }
        void RiverBloom(PendingShot s,ChainJudge.Resolution r)
        {
            if(s.Secondary)return;
            var a=s.Snap;
            if(a.Get(UpgradeId.Wish)>0 && (Wish1.Hit(s)||Wish2.Hit(s)))
            {
                if(Wish1.Hit(s))Wish1.Open=false;else Wish2.Open=false;
                Eco.Pay(1200);
                Eco.Record(UpgradeId.Friend,Eco.Spring.progress[(int)UpgradeId.Friend]+1);
            }
            if(s.Manual && a.Get(UpgradeId.Little)>0 && ManualPrimaryCount%5==4)Bonus(s,s.U+.04,s.V+.08,18);
            if(r.N>best)
            {
                best=r.N;
                if(a.Get(UpgradeId.Diary)>0 && best>=2)Bonus(s,s.U,s.V,30);
            }
            if(s.V<.32 && a.Get(UpgradeId.Lantern)>0)
            {
                PondX=s.U;
                Lamps.Add(s.U);
                if(a.Get(UpgradeId.Wave)>0)
                {
                    WaveUntil=Tick+90;
                    foreach(var x in Lamps)if(Math.Abs(x-s.U)<.14 && x!=s.U)Bonus(s,x,.12,30,.25f);
                }
                if(Lamps.Count>=10)
                {
                    RiseUntil=Tick+180;
                    foreach(var x in Lamps)Bonus(s,x,.28,15,.32f);
                    Lamps.Clear();
                    Eco.Record(UpgradeId.Parade,Eco.Spring.progress[(int)UpgradeId.Parade]+10);
                    if(a.Get(UpgradeId.Parade)>0)
                        for(int i=0;i<4;i++)if(laneActive[i])laneNext[i]=Tick+1+i*5;
                }
            }
            if(a.Get(UpgradeId.Fish)>0 && (s.Size>1 || r.N>=5)){FishUntil=Tick+72;PondX=s.U;}
            if(Economy.Art(s,UpgradeId.HeartArt))Eco.CheerTicks=300;
            if(Economy.Art(s,UpgradeId.StarArt))
                for(int i=0;i<5;i++)Bonus(s,s.U+.08*Math.Sin(1.257*i),s.V+.13*Math.Cos(1.257*i),12,.22f);
            if(Economy.Art(s,UpgradeId.CrossArt))
                for(int i=0;i<4;i++)Bonus(s,s.U+.11*Math.Sin(1.571*i),s.V+.17*Math.Cos(1.571*i),14,.26f);
            if(Economy.Art(s,UpgradeId.StrobeArt))
                for(int i=1;i<=3;i++)Bonus(s,s.U,s.V,24*i);
            if(Economy.Art(s,UpgradeId.ButterflyArt))flyUntil=Tick+180;
            if(Economy.Art(s,UpgradeId.SmileArt)){nextWish=Tick+1;RequestUntil=Tick+1;}
        }
    }
}
