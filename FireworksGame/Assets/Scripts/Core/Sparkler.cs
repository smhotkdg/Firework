using System;
using System.Collections.Generic;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        public readonly List<Ornament> Trace=new List<Ornament>();
        public readonly long[] Ropes=new long[3];
        public long LoopUntil;
        public double CursorX=.5,CursorY=.5;
        long lastMove;
        int lights;
        public double RopeX(int i)=>.2+.3*i+(Eco.Enabled(UpgradeId.Raft)?.05*Math.Sin(Tick*.013):0);
        public void Aim(double x,double y)
        {
            CursorX=x;CursorY=y;
        }

        void PlayTick()
        {
            Eco.Record(UpgradeId.MySky,Eco.Spring.decor.Count);
            if(Eco.Enabled(UpgradeId.Sparkler))
            {
                if(Tick-lastMove>150)Trace.Clear();
                if(Tick%3==0 && (Trace.Count==0 || ChainJudge.Dist(CursorX,CursorY,Trace[Trace.Count-1].x,Trace[Trace.Count-1].y)>.025))
                {
                    lastMove=Tick;
                    if(Trace.Count>=36)Trace.RemoveAt(0);
                    Trace.Add(new Ornament(UpgradeId.Seed,CursorX,CursorY));
                    if(Eco.Enabled(UpgradeId.LineArt) && Tick%12==0)Eco.Spring.Star(CursorX,CursorY);
                    if(Eco.Enabled(UpgradeId.FireLoop) && Trace.Count>9)
                    {
                        double area=0;
                        for(int i=Trace.Count-2;i>=0;i--)
                        {
                            area+=(Trace[i].x-CursorX)*(Trace[i+1].y-CursorY)-(Trace[i].y-CursorY)*(Trace[i+1].x-CursorX);
                            if(Math.Abs(area)>.035 && ChainJudge.Dist(Trace[i].x,Trace[i].y,CursorX,CursorY)<.15)
                                LoopUntil=Tick+180;
                        }
                    }
                }
                if(Eco.Enabled(UpgradeId.Spinner) && Tick%360==0)Eco.CheerTicks=120;
                if(Eco.Enabled(UpgradeId.Crackers) && Tick%600<90 && Tick%15==0)
                    pending.Add(new PendingShot{Id=nextShotId++,Snap=CurrentSnapshot(),U=.36+.055*(Tick%600/15),V=.17,Shell=ShellType.Pink,
                        Secondary=true,Size=.38f,BloomTick=Tick+15});
            }
            if(Eco.Enabled(UpgradeId.Rope))
            {
                int count=0;
                for(int i=0;i<3;i++)if(Ropes[i]>Tick)
                {
                    count++;
                    if(Tick%60==0 && Eco.Enabled(UpgradeId.EmberRain))
                    {
                        Lamps.Add(RopeX(i));
                        if(Lamps.Count>=10)
                        {
                            Lamps.Clear();RiseUntil=Tick+180;
                            Eco.Record(UpgradeId.Parade,Eco.Spring.progress[(int)UpgradeId.Parade]+10);
                        }
                    }
                    if(Tick%120==0 && Eco.Enabled(UpgradeId.Drift) && Ropes[2-i]<Tick)Ropes[2-i]=Tick+180;
                }
                Eco.Record(UpgradeId.AllRopes,count);
            }
        }

        void PlayBloom(PendingShot s)
        {
            if(s.Secondary)return;
            var a=s.Snap;
            var state=Eco.Spring;
            if(a.Get(UpgradeId.Seed)>0)
            {
                int nearby=0;
                foreach(var star in state.stars)if(star.Close(s,.11))nearby++;
                if(nearby>=3)Bonus(s,s.U,s.V,1,.3f);
                if(a.Get(UpgradeId.Link)>0)
                    for(int i=1;i<state.stars.Count;i++)
                    {
                        var p=state.stars[i-1];var q=state.stars[i];
                        double dx=q.x-p.x,dy=q.y-p.y;
                        double t=Math.Clamp(((s.U-p.x)*dx+(s.V-p.y)*dy)/(dx*dx+dy*dy+1e-8),0,1);
                        if(ChainJudge.Dist(p.x+t*dx,p.y+t*dy,s.U,s.V)<.06)s.Wide=true;
                    }
                if(s.Manual)state.Star(s.U,s.V);
            }
            foreach(var o in state.decor)if(a.Get(o.id)>0 && o.Close(s))
            {
                switch(o.id)
                {
                    case UpgradeId.MoonPin:s.Held=state.moonStyle==0;break;
                    case UpgradeId.Kite:s.Wide=true;break;
                    case UpgradeId.Strand:
                        if(++lights>=5){lights=0;Eco.CheerTicks=360;}
                        if(a.Get(UpgradeId.SkyRope)>0)Ropes[1]=Tick+300;
                        break;
                    case UpgradeId.CurtainLight:s.Shell=ShellType.Purple;break;
                    case UpgradeId.WishBalloon:Eco.Pay(180);break;
                    case UpgradeId.Crane:Bonus(s,s.U+.15,s.V+.08,25);break;
                }
            }
            if(a.Get(UpgradeId.Sparkler)>0)
            {
                if(s.Manual && Trace.Count>2)
                {
                    for(int i=0;i<Trace.Count;i+=6)Bonus(s,Trace[i].x,Trace[i].y,5+i,.32f);
                    Trace.Clear();
                }
                if(Tick<LoopUntil || (a.Get(UpgradeId.Geyser)>0 && s.V<.2))s.Wide=true;
                if(a.Get(UpgradeId.Relight)>0 && Chain.Active.Count==0)Bonus(s,s.U,s.V,18);
            }
            if(a.Get(UpgradeId.Rope)>0 && s.V<.27)
            {
                int i=Math.Clamp((int)(s.U*3),0,2);
                if(Ropes[i]>Tick && a.Get(UpgradeId.Spread)>0)Ropes[(i+1)%3]=Tick+240;
                Ropes[i]=Tick+300;
                if(a.Get(UpgradeId.AllRopes)>0)s.Wide=true;
            }
        }
    }
}
