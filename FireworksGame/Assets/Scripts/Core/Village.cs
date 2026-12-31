using System;
using System.Collections.Generic;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        public readonly List<Ornament> SketchPoints=new List<Ornament>();
        public List<Ornament> Letters=new List<Ornament>();
        public int InkCount,Opponent,Judges,Wins;
        public SkyGuest Challenge;
        public long InkUntil;
        public string SkyWord;
        Motif prior;
        int timerHits;
        public int Countdown=>Tick%1800<180?3-(int)(Tick%1800/60):0;
        void VillageTick()
        {
            if(Eco.Enabled(UpgradeId.Rival) && Tick%900==1)
            {
                Opponent=(int)(3+Tick/900%7);
                Judges=0;
                Challenge=new SkyGuest{Open=true,X=.74,Y=.52,R=.18};
                pending.Add(new PendingShot{Secondary=true,Id=nextShotId++,Snap=CurrentSnapshot(),U=.74,V=.52,
                    BloomTick=Tick+45,Shell=ShellType.Cyan,AutoMult=0,Size=.8f});
            }
            if(Eco.Enabled(UpgradeId.Team) && AutoCount>0 && !Resting && Tick%150==0)FireAuto(3,1);
            if(!Eco.Enabled(UpgradeId.Letter))return;
            if(Tick>InkUntil)
            {
                SkyWord=Eco.Enabled(UpgradeId.Reply) && Tick/900%2==1 ? "봄꽃" : Eco.Enabled(UpgradeId.NameArt)?Eco.Spring.title:"봄";
                Letters=HangulDots.Write(SkyWord);InkCount=0;
                InkUntil=Tick+899;timerHits=0;
            }
        }
        void VillageBloom(PendingShot s,ChainJudge.Resolution r)
        {
            if(s.Secondary)return;
            var a=s.Snap;
            if(Challenge.Open && a.Get(UpgradeId.Rival)>0)
            {
                if(a.Get(UpgradeId.Topic)>0 && s.Shell==ShellType.Pink)Judges+=2;
                if(a.Get(UpgradeId.Jury)>0 && prior!=a.M1)Judges++;
                prior=a.M1;
                if(a.Get(UpgradeId.Match)>0 && Challenge.Hit(s))Bonus(s,.74,.52,8,1.4f);
                if(r.N+Judges>Opponent)
                {
                    Challenge.Open=false;Wins++;Eco.WordTicks=300;
                    Eco.Record(UpgradeId.Team,Wins);
                    if(a.Get(UpgradeId.Borrow)>0)
                        foreach(var root in SpringState.Roots)if(!Eco.Spring.limbs.Contains(root))
                        {Eco.GrantFreeLevel(root);break;}
                }
            }
            if(a.Get(UpgradeId.Sketch)>0 && s.Manual)
            {
                SketchPoints.Add(new Ornament(UpgradeId.Sketch,s.U,s.V));
                if(SketchPoints.Count==5)
                {
                    int k=1;
                    foreach(var p in SketchPoints)Bonus(s,p.x,p.y,k++*5,1.2f);
                    SketchPoints.Clear();
                }
            }
            if(a.Get(UpgradeId.Countdown)>0 && Countdown==3-timerHits && Countdown>0 && s.Manual && ++timerHits==3)
                Bonus(s,.5,.68,12,2);
            if(!s.Manual && a.Get(UpgradeId.Letter)>0 && InkCount<Letters.Count)
            {
                var p=Letters[InkCount];
                Bonus(s,p.x,p.y,5,.25f);
                InkCount=Math.Min(InkCount+8,Letters.Count);
                if(InkCount==Letters.Count)
                {
                    Eco.Record(UpgradeId.TitleArt,Eco.Spring.progress[(int)UpgradeId.TitleArt]+1);
                    if(SkyWord=="봄꽃" && a.Get(UpgradeId.Reply)>0)Eco.Pay(3600);
                }
            }
        }
    }
}