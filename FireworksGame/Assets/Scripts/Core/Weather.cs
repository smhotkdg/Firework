using System;
namespace Fireworks
{
    public sealed partial class GameSim
    {
        public SkyGuest Smoke;
        public ShellType SmokeColor;
        public long SmokeUntil;
        int smokeDepth;
        public int Weather=>Eco.Enabled(UpgradeId.Fan)?Eco.Spring.weather:(int)(Tick/1200%5);
        public void Fan()
        {
            if(!Eco.Enabled(UpgradeId.Fan))return;
            Eco.Spring.weather=(Weather+1)%5;
        }
        public bool Season(int k)=>Eco.Enabled(UpgradeId.PetalRain+k) && (k==Weather ||
            (Eco.Enabled(UpgradeId.Fan)&&k==(Weather+4)%5));
        void WeatherTick()
        {
            if(Smoke.Open && Tick>=SmokeUntil)
            {
                Smoke.Open=false;smokeDepth=0;
                if(Eco.Enabled(UpgradeId.ClearAir))
                    foreach(var n in Chain.Active)
                        if(ChainJudge.Dist(n.U,n.V,Smoke.X,Smoke.Y)<Smoke.R)
                            WhiteFlower?.Invoke(new PendingShot{Snap=CurrentSnapshot(),Id=n.Id,U=n.U,V=n.V});
            }
        }
        void Mist(PendingShot s)
        {
            if(s.Secondary)return;
            var a=s.Snap;
            if(a.Get(UpgradeId.SmokeInk)>0)
            {
                if(Smoke.Hit(s))
                {
                    if(a.Get(UpgradeId.ColorSmoke)>0 && tintFog)s.Shell=SmokeColor;
                    s.SpecialColor=true;
                    if(a.Get(UpgradeId.HaloMist)>0){s.Size*=1.4f;s.Snap.M1=Motif.Saturn;}
                    if(a.Get(UpgradeId.PathMist)>0)s.Wide=true;
                    if(a.Get(UpgradeId.Shade)>0 && smokeDepth>=3)Bonus(s,s.U+.04,s.V+.04,14,1.4f,ShellType.Purple);
                }
                else smokeDepth=0;
                smokeDepth++;
                tintFog=s.Large && a.Get(UpgradeId.ColorSmoke)>0;
                SmokeUntil=Tick+300;SmokeColor=s.Shell;
                Smoke=new SkyGuest{Open=true,X=s.U,Y=s.V,R=tintFog?.34:.19};
            }
            bool Has(int k)=>(a.WeatherMask&(1<<k))!=0;
            if(Has(0) && PetalRound.Inside(Tick/PetalRound.Period,s.U,s.V)){s.ManualPower*=2;s.AutoMult*=2;}
            if(Has(1)){s.Snap.M2=Motif.Willow;if(s.V<.45)s.Wide=true;}
            if(Has(2))Bonus(s,s.U+.13,s.V-.12,42);
            if(Has(3))s.Held=true;
            if(Has(4) && ChainJudge.Dist(.72,.73,s.U,s.V)<.3)s.Wide=true;
        }
        bool tintFog;
        int WeatherBits()
        {
            int mask=0;
            for(int i=0;i<5;i++)if(Season(i))mask|=1<<i;
            return mask;
        }
    }
}