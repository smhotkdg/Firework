using UnityEngine;

namespace Fireworks
{
    public sealed partial class Hud
    {
        readonly Color[] inks = { Mats.Hex("#285B95"), Mats.Hex("#75458D"), Mats.Hex("#905506") };
        static readonly string[] Effects =
        {
            "연결 거리 +0.025", "3연쇄부터 환호 +10%", "다른 색 연결 +18%", "6연쇄부터 환호 +25%",
            "연결 시간 +0.2초", "직접 발사 환호 +9%", "직접 연쇄 환호 +13%", "직접 쏜 도감 꽃 +60%",
            "손님당 초당 +0.03금", "자동 발사 환호 +12%", "도감당 +1% (최대 12%)", "두 모양 동시 개화 +80%"
        };

        // Positions belong to this view. Saved upgrade IDs and economic branches stay unchanged.
        static Vector2 TreePosition(UpgradeId id)
        {
            if (UpgradeDefs.IsSpecialty(id))
            {
                int k = id - UpgradeId.OrbitReach;
                // The central anchors run Halo, Glitter, Willow from top to bottom.
                int row = k<4 ? 0 : k<8 ? 2 : 1;
                return new Vector2(k%4 < 2 ? -685 : -840, 315-126*(row*2+k%2));
            }
            if (UpgradeDefs.IsWorkshop(id))
                return new Vector2(846, 169-154*(id-UpgradeId.Prism));
            return id switch
            {
                UpgradeId.Petals => Vector2.zero,
                UpgradeId.Six => new Vector2(-180,212),
                UpgradeId.Halo => new Vector2(-530,230),
                UpgradeId.Radius => new Vector2(-245,88),
                UpgradeId.Layer2 => new Vector2(-386,90),
                UpgradeId.Crown => new Vector2(-530,98),
                UpgradeId.Split => new Vector2(-245,-50),
                UpgradeId.Trail => new Vector2(-140,-178),
                UpgradeId.Tip => new Vector2(-354,-135),
                UpgradeId.Glitter => new Vector2(-530,-40),
                UpgradeId.LongTrail => new Vector2(-325,-291),
                UpgradeId.Willow => new Vector2(-530,-258),
                UpgradeId.Cyan => new Vector2(-42,307),
                UpgradeId.Linger => new Vector2(90,307),
                UpgradeId.Harmony => new Vector2(90,175),
                UpgradeId.ChainCap => new Vector2(224,290),
                UpgradeId.Mat => new Vector2(144,0),
                UpgradeId.Market => new Vector2(300,0),
                UpgradeId.Value => new Vector2(470,-39),
                UpgradeId.Gold => new Vector2(470,-176),
                UpgradeId.Jackpot => new Vector2(625,-176),
                UpgradeId.Boat => new Vector2(470,-314),
                UpgradeId.AutoLauncher => new Vector2(141,-194),
                UpgradeId.Reload => new Vector2(295,-142),
                UpgradeId.Tuning => new Vector2(295,-288),
                UpgradeId.Ignite => new Vector2(290,140),
                UpgradeId.Magazine => new Vector2(448,285),
                UpgradeId.Rapid => new Vector2(610,285),
                UpgradeId.Volley => new Vector2(448,141),
                UpgradeId.Frenzy => new Vector2(610,141),
                _ => new Vector2(UpgradeDefs.Get(id).X, UpgradeDefs.Get(id).Y)
            };
        }

        Color NodeInk(UpgradeDef d)
        {
            if (UpgradeDefs.IsSpecialty(d.Id)) return inks[(d.Id-UpgradeId.OrbitReach)/4];
            if (UpgradeDefs.IsWorkshop(d.Id)) return Mats.Hex("#42615F");
            return Economy.StyleFor(d.Id) switch
            {
                PathStyle.Orbit => inks[0],
                PathStyle.Gold => inks[2],
                PathStyle.None => BranchCol[(int)d.Branch],
                _ => inks[1]
            };
        }

        static readonly string[] shortNames = { "궤도","별잇기","교차","천구","여운","소나기","장막","쌍폭포",
            "장터","꽃지기","잔치","화관","조색","혜성","합주","장인" };
        static string TreeName(UpgradeDef d) => d.Id < UpgradeId.OrbitReach ? d.Short : shortNames[d.Id-UpgradeId.OrbitReach];
        static long NextUnlock(UpgradeDef d,int lv) => UpgradeDefs.IsWorkshop(d.Id) ?
            Economy.WorkshopGoal(lv) : NightDefs.UnlockAt(d.NightOfLevel(lv));
    }
}
