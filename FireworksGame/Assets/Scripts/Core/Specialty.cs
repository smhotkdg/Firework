namespace Fireworks
{
    // Four consecutive entries per equipped style. Never reorder saved UpgradeId values.
    public static class Specialty
    {
        public static readonly UpgradeId[] Roots = { UpgradeId.Halo, UpgradeId.Willow, UpgradeId.Glitter };
        public static PathStyle Style(UpgradeId id) =>
            (PathStyle)(1 + ((int)id - (int)UpgradeId.OrbitReach) / 4);

        public static int Level(ShotSnapshot shot, UpgradeId id) =>
            Active(shot,Style(id)) ? shot.Get(id) : 0;

        public static double Bonus(ShotSnapshot shot, bool manual, int chain, bool alternate)
        {
            double value=1;
            foreach(var style in styles)if(Active(shot,style))value+=Part(shot,style,manual,chain,alternate)-1;
            return value;
        }
        static readonly PathStyle[] styles={PathStyle.Orbit,PathStyle.Rain,PathStyle.Gold};
        static bool Active(ShotSnapshot s,PathStyle style) => s.Style==style || s.Partner==style ||
            (style!=PathStyle.Gold && s.Get(UpgradeId.Cascade)>0) ||
            (style!=PathStyle.Orbit && s.Get(UpgradeId.FlowerRain)>0) ||
            (style!=PathStyle.Rain && s.Get(UpgradeId.Field)>0);

        static double Part(ShotSnapshot shot,PathStyle style,bool manual,int chain,bool alternate)
        {
            if (style == PathStyle.Orbit)
                return 1 + (chain >= 3 ? .10 * shot.Get(UpgradeId.OrbitLink) : 0)
                    + (alternate ? .18 * shot.Get(UpgradeId.OrbitPair) : 0)
                    + (chain >= 6 ? .25 * shot.Get(UpgradeId.OrbitZenith) : 0);
            if (style == PathStyle.Rain && manual)
                return 1 + .09 * shot.Get(UpgradeId.RainHand)
                    + (chain >= 2 ? .13 * shot.Get(UpgradeId.RainVeil) : 0)
                    + (shot.M1 != Motif.None ? .6 * shot.Get(UpgradeId.RainEncore) : 0);
            if (style == PathStyle.Gold)
                return 1 + (manual ? 0 : .12 * shot.Get(UpgradeId.GoldAuto))
                    + .01 * System.Math.Min(12,shot.MotifCount) * shot.Get(UpgradeId.GoldCrowd)
                    + (shot.M2 != Motif.None ? .8 * shot.Get(UpgradeId.GoldNova) : 0);
            return 1;
        }
    }
}
