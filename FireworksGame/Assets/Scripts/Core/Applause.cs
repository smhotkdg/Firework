using System;
namespace Fireworks
{
    public sealed partial class GameSim
    {
        // Overlapping bursts share the same audience. Marginal cheers diminish within a beat.
        static readonly double[] Volume={0,0,160,2500,26000,340000,2200000,14000000,62000000,320000000,1200000000};
        double volume,credited;
        long cycle=-1;
        double Applause(double raw)
        {
            int band=Eco.Standing;
            if(band==1 || raw<=0)return raw;
            if(Tick-lastManualLaunchTick>300 && AutoCount>0)raw*=2.65;
            if(Tick/120!=cycle){cycle=Tick/120;volume=credited=0;}
            double unit=Volume[band]*2;
            volume+=raw;
            double total=volume<=unit ? volume : unit*(1+(Math.Pow(volume/unit,.32)-1)/.32);
            double delta=total-credited;
            credited=total;
            return delta;
        }
    }
}
