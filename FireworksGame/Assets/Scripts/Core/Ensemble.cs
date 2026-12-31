using System;

namespace Fireworks
{
    public sealed partial class GameSim
    {
        readonly ShellType?[] laneColors=new ShellType?[4];
        long lastAuto;
        double conductorX=.5,conductorY=.5;
        int beats;
        Motif roundMotif;
        void Ensemble(PendingShot s,int lane)
        {
            var snap=s.Snap;
            if(snap.Get(UpgradeId.Baton)>0){s.U=conductorX;s.V=conductorY;}
            if(snap.Get(UpgradeId.RoundSong)>0)
            {
                if(lane==0)roundMotif=snap.M1;
                s.Snap.M1=roundMotif;
                s.U=Math.Clamp(s.U-.12+.08*lane,.03,.97);
                s.V=conductorY;
            }
            if(snap.Get(UpgradeId.Soloist)>0 && lane==3)
                s.Snap.Style=snap.Style==PathStyle.Rain ? PathStyle.Gold : PathStyle.Rain;
            if(snap.Get(UpgradeId.Rest)>0 && Tick-Math.Max(lastAuto,lastFlower)>=120)s.AutoMult*=3;
            if(Concert)s.AutoMult*=1.5;
            if(repeatLeft>0 && snap.Get(UpgradeId.Encore)>0){repeatLeft--;s.Snap.Show=repeatShow;}
            if(snap.Get(UpgradeId.TrailSong)>0 && Meteor.Open){s.U=Meteor.X;s.V=Meteor.Y;}
            if(snap.Get(UpgradeId.ButterflySong)>0 && Tick<flyUntil)
            {
                s.U=.5+.3*Math.Cos(Tick*.018);
                s.V=.5+.2*Math.Sin(Tick*.036);
            }
            lastAuto=Tick;
            laneColors[lane]=s.Shell;
            int mask=0;
            foreach(var color in laneColors)if(color.HasValue)mask|=1<<(int)color.Value;
            int count=0;
            for(;mask!=0;mask&=mask-1)count++;
            if(count==4)s.AutoMult*=1+.08*snap.Get(UpgradeId.FourColors);
        }
    }
}
