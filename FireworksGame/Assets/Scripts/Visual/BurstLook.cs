namespace Fireworks
{
    /// <summary>나무 레벨에서 뽑아낸 꽃의 생김새. 성장은 크기·꽃잎·꼬리·겹으로 보인다.</summary>
    public struct BurstLook
    {
        public PathStyle Style;
        public bool Echo;
        public int Rays, Accent, Coda, Pattern, Show;
        public bool GoldTip, Willow;
        public int Petals, Radius, Trail, Value;
        public bool Layer2, Split, Glitter, Crown;
        /// <summary>모양 진화 단계 (Skills.FormName).</summary>
        public int Form;
        /// <summary>이 발이 피울 도감 모양.</summary>
        public Motif M1, M2;

        /// <summary>0(첫 불씨) ~ 1(불꽃 갈래 거의 완성). 섬광·연기·빛 번짐 크기에 쓴다.</summary>
        public float Growth;

        public static BurstLook From(ShotSnapshot s)
        {
            var b = new BurstLook
            {
                Style = s.Style, Echo = s.Echo, Pattern = s.Pattern, Show = s.Show,
                Rays = Skills.Rays(s.L),
                GoldTip = s.Get(UpgradeId.Tip) > 0,
                Willow = s.Style == PathStyle.Rain,
                Petals = Skills.Rays(s.L) / 2,
                Radius = s.Get(UpgradeId.Radius),
                Trail = s.Get(UpgradeId.Trail) + s.Get(UpgradeId.LongTrail),
                Value = s.Get(UpgradeId.Value),
                Layer2 = s.Get(UpgradeId.Layer2) > 0,
                Split = s.Get(UpgradeId.Split) > 0,
                Glitter = s.Get(UpgradeId.Glitter) > 0,
                Crown = s.Get(UpgradeId.Crown) > 0,
                Form = Skills.Form(s.L),
                M1 = s.M1,
                M2 = s.M2,
            };
            if (s.Style != PathStyle.None)
            {
                var first = UpgradeId.OrbitReach + 4*((int)s.Style - 1);
                b.Accent = s.Get(first) + s.Get(first+1);
                b.Coda = s.Get(first+2) + s.Get(first+3);
            }
            float g = b.Petals / 10f * 0.35f + b.Radius / 8f * 0.35f + b.Trail / 6f * 0.1f + (b.Layer2 ? 0.05f : 0) + (b.Split ? 0.05f : 0) + (b.Crown ? 0.1f : 0);
            b.Growth = g > 1f ? 1f : g;
            return b;
        }
    }
}
