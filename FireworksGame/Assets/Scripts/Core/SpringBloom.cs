using System;
namespace Fireworks
{
    public sealed partial class GameSim
    {
        double ColorBloom(PendingShot s,ChainJudge.Resolution r,ref double bonus)
        {
            lastFlower=Tick;
            var g=r.Group;
            var snap=s.Snap;
            if(s.Manual)Eco.Record(UpgradeId.Last,++g.ManualCount);
            if(!g.Colors.Contains(s.Shell))
            {
                g.Colors.Add(s.Shell);
                if(g.Colors.Count==3 && snap.Get(UpgradeId.Trinity)>0)WhiteFlower?.Invoke(s);
                if(g.Colors.Count==5 && Eco.Spring.palette.Count==0)
                    Eco.Spring.palette.AddRange(g.Colors);
                Eco.Record(UpgradeId.Recall,g.Colors.Count);
            }
            bool different=s.SpecialColor || r.Parent!=null && (r.Parent.Shell!=s.Shell || s.Shell==ShellType.Rainbow);
            g.Streak=different ? Math.Min(10,g.Streak+1) : 0;
            if(different)
            {
                bonus=Skills.ColorBonus(snap.L)+.1*snap.Get(UpgradeId.Bleed);
                if(snap.Get(UpgradeId.Cycle)>0)bonus*=1+.1*g.Streak;
            }
            if(s.Shell==ShellType.Purple)bonus=previousBonus;
            previousBonus=bonus;
            bool pink=s.Shell==ShellType.Pink;
            if(!s.Secondary && (pink || (s.V<.32 && snap.Get(UpgradeId.Ripple)>0)))
                pending.Add(new PendingShot {
                    Secondary=true, Id=nextShotId++, Snap=snap, U=s.U,V=s.V, Shell=s.Shell,
                    Size=pink ? s.Size : .72f, LaunchTick=Tick,BloomTick=Tick+(pink ? 36 : 1),
                    AutoMult=.5, Track=s.Track, LauncherId=s.LauncherId
                });
            return s.Shell==ShellType.Gold ? .5 : 1;
        }
    }
}
