namespace Fireworks
{
    // One target per five seconds. Both the sight and the reward use the scheduled bloom tick.
    public sealed class PetalRound
    {
        public const int Period = 300, Center = 195, Margin = 27;
        public const double RadiusU = .052, RadiusV = .14;
        public int Hits { get; private set; }
        public long LastHit { get; private set; } = -1;

        public static double U(long cycle) => (cycle % 5) switch
        {
            0 => .34, 1 => .64, 2 => .46, 3 => .73, _ => .25
        };
        public static double V(long cycle) => cycle % 2 == 0 ? .43 : .57;

        public static bool Inside(long cycle, double u, double v)
        {
            double x = (u - U(cycle)) / RadiusU, y = (v - V(cycle)) / RadiusV;
            return x * x + y * y <= 1.000000001;
        }

        public bool Open(long tick) => tick / Period > LastHit && System.Math.Abs(tick % Period - Center) <= Margin;

        public bool TryCatch(PendingShot shot)
        {
            long cycle = shot.BloomTick / Period;
            if (!shot.Manual || shot.VolleyIndex != 0 || !Open(shot.BloomTick) || !Inside(cycle, shot.U, shot.V))
                return false;
            LastHit = cycle;
            Hits++;
            return true;
        }
    }
}
