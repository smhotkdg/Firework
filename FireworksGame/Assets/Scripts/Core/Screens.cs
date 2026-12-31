using System;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        int repeatShow, repeatLeft;
        public bool HandsActive => Eco.Enabled(UpgradeId.HandsOff) && Tick-lastManualLaunchTick>=600;
        public bool Resting => Eco.Enabled(UpgradeId.OneBloom);
        void ApplyPrint(PendingShot s)
        {
            var snap=s.Snap;

            if(snap.Get(UpgradeId.OneBloom)>0 && s.Manual)
            {
                double amount=Skills.AutoFactor(snap.L)*AutoCount*AutoRules.MilestoneMult(AutoCount)*AutoBonus*
                    ManualCooldown/Skills.AutoPeriodTicks(snap.L);
                s.ManualPower+=amount;
                s.Size*=1.25f;
            }
            if(snap.Get(UpgradeId.Rich)>0){s.ManualPower*=.7;s.AutoMult*=.7;}
            if(snap.Get(UpgradeId.CrowdBurst)>0)
            {
                s.Size*=.6f;
                s.ManualPower*=.6;s.AutoMult*=.6;
                pending.Add(new PendingShot{Id=nextShotId++,Secondary=true,Snap=snap,Shell=s.Shell,Manual=s.Manual,
                    LaunchTick=Tick,BloomTick=s.BloomTick,Size=s.Size,U=s.U>.5?s.U-.06:s.U+.06,V=s.V,
                    Track=s.Track,Weight=s.Weight,AutoMult=s.AutoMult,ManualPower=s.ManualPower,VolleyIndex=1});
            }
        }

        void Knots(PendingShot s)
        {
            var a=s.Snap;
            if(a.Get(UpgradeId.BeatPay)>0 && s.OnBeat)Eco.Pay(30);
            if(a.Get(UpgradeId.LunarShot)>0 && Moon.Hit(s) && s.Packed>1)Chain.Merge(.5,.5,2);
            if(s.Secondary)return;
            if(a.Get(UpgradeId.WishLamp)>0 && (Wish1.Hit(s)||Wish2.Hit(s)))RiseUntil=Tick+180;
            if(a.Get(UpgradeId.WaterChoir)>0 && Concert && s.V<.32 && a.Get(UpgradeId.Ripple)>0)
                Bonus(s,s.U,.04,20);
            if(a.Get(UpgradeId.PaintCloud)>0 && Cloud.Hit(s) && CloudTint.HasValue && s.Shell!=CloudTint)
                WhiteFlower?.Invoke(s);
            if(a.Get(UpgradeId.CloudGalaxy)>0 && Economy.Art(s,UpgradeId.GalaxyArt))wideCloud=Tick+300;
        }
        long wideCloud;
    }
}