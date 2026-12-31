using System;
using System.Collections.Generic;

namespace Fireworks
{
    public sealed partial class Economy
    {
        public int CheerTicks, WordTicks;
        int Audience => Guests+(WordTicks>0 ? (int)Math.Min(Waiting,Capacity) : 0);
        public void Pay(int ticks) => AddIncome(ticks);
        public int Capacity => (int)(Seats*(Enabled(UpgradeId.Family)?1.5:Enabled(UpgradeId.Couple)?.75:1)*(1+.2*Level(UpgradeId.Balcony)));
        int Cents => (Enabled(UpgradeId.Rich)?3:1)*(BaseCents+4*Level(UpgradeId.Snacks))*(Enabled(UpgradeId.Couple)?2:1)*(CheerTicks>0?2:1);
    }

    public struct SkyGuest
    {
        public bool Open;
        public double X,Y,R;
        public bool Hit(PendingShot shot) => Open && ChainJudge.Dist(X,Y,shot.U,shot.V)<=R;
    }

    public sealed partial class GameSim
    {
        public SkyGuest Meteor,Moon,Cloud;
        public ShellType? CloudTint;
        public int Request;
        public long RequestUntil;
        long meteorCycle=-1,cloudUntil,fastUntil;
        int streak;
        bool caught;
        readonly HashSet<Motif> displayed=new HashSet<Motif>();
        public bool Concert => Eco.Enabled(UpgradeId.Orchestra) && Tick%3600<480;

        void GuestTick()
        {
            if(Eco.CheerTicks>0)Eco.CheerTicks--;
            if(Eco.WordTicks>0)Eco.WordTicks--;
            if(Eco.Enabled(UpgradeId.Photo) && Tick%1800==0)
                {
                    int colors=0,mask=0;
                    foreach(var n in Chain.Active)mask|=1<<(int)n.Shell;
                    for(;mask!=0;mask&=mask-1)colors++;
                    Eco.Gold=Economy.Sum(Eco.Gold,Chain.Active.Count*(Eco.Enabled(UpgradeId.PhotoColors)?colors:1));
                }
            if(Eco.Enabled(UpgradeId.Request) && Tick>=RequestUntil)
            {
                int n=0;
                for(int i=1;i<=12;i++)
                    if(Eco.Level(UpgradeId.Saturn+i-1)>0 && (Tick/60+i*31)%++n==0)Request=i;
                RequestUntil=Tick+(n==0?60:5400);
            }
            if(!Eco.Enabled(UpgradeId.Meteor) && !Eco.Enabled(UpgradeId.FullMoon))return;
            int period=(1200-96*Eco.Level(UpgradeId.Frequent))*(Eco.Spring.Has(StarGift.Busy)?9:10)/10;
            long cycle=Tick/period;
            if(cycle!=meteorCycle)
            {
                if(!caught)streak=0;
                caught=false;
                meteorCycle=cycle;
            }
            double t=(Tick%period)/360.0;
            Meteor=new SkyGuest{Open=Eco.Enabled(UpgradeId.Meteor)&&t<1&&!caught,X=.1+.8*t,Y=.87-.45*t,R=.13};
            Moon=new SkyGuest{Open=Eco.Enabled(UpgradeId.FullMoon)&&(Tick%(period*6)<720 ||
                (Meteor.Open && Eco.Enabled(UpgradeId.Milky))),X=.72,Y=.73,R=.16};
            Cloud=new SkyGuest{Open=Eco.Enabled(UpgradeId.Cloud),X=.34+.16*Math.Sin(Tick*.0017),Y=.56,R=Tick<wideCloud?2:.21};
            if(Tick>=cloudUntil)CloudTint=null;
            if(Eco.Enabled(UpgradeId.Breeze))foreach(var node in Chain.Active)node.U+=.00065;
        }

        double GuestsBloom(PendingShot s,ChainJudge.Resolution r)
        {
            var a=s.Snap;
            double factor=1;
            int hits=0;
            if(a.Get(UpgradeId.Meteor)>0 && Meteor.Hit(s))
            {
                hits++;factor*=2;Eco.Gold=Economy.Sum(Eco.Gold,Math.Max(5,Eco.Guests));
                caught=true;Meteor.Open=false;
                if(++streak>=3 && a.Get(UpgradeId.CatchStar)>0 && Eco.Spring.starRank!=Eco.Standing)
                {
                    Eco.Spring.starRank=Eco.Standing;
                    Eco.Spring.Earn(1);
                    streak=0;
                }
            }
            if(a.Get(UpgradeId.FullMoon)>0 && Moon.Hit(s)){factor*=1.5;hits++;}
            if(a.Get(UpgradeId.Cloud)>0 && Cloud.Hit(s))
            {
                hits++;CloudTint=s.Shell;cloudUntil=Tick+480;
            }
            if(hits>0)Eco.Record(UpgradeId.Milky,Eco.Spring.progress[(int)UpgradeId.Milky]+hits);
            if(a.Get(UpgradeId.CheerTeam)>0 && r.N%5==0)Eco.CheerTicks=180;
            if(a.Get(UpgradeId.Word)>0)
            {
                if(a.M1!=Motif.None && displayed.Add(a.M1))Eco.WordTicks=600;
                if(a.M2!=Motif.None && displayed.Add(a.M2))Eco.WordTicks=600;
            }
            if(a.Get(UpgradeId.Request)>0 && Request!=0 && a.Show==Request && Tick<RequestUntil)
            {
                if(a.Get(UpgradeId.Encore)>0){repeatShow=Request;repeatLeft=3;}
                Eco.Pay(3600);Request=0;
            }
            if(a.Get(UpgradeId.ChorusFast)>0 && s.Manual && r.Group.ManualCount==6)fastUntil=Tick+300;
            return factor;
        }
    }
}
