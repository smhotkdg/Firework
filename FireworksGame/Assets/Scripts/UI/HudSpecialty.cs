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
        static readonly string[] ShowHints = {
            "푸른 구체에 기울어진 얼음 고리가 감깁니다.", "좌우 두 별이 각각 새 고리를 피웁니다.",
            "두 줄기 별빛이 중심에서 바깥으로 감겨 나갑니다.", "빛의 테두리가 닫히며 불꽃이 바깥으로 솟습니다.",
            "보랏빛 물줄기가 부채처럼 솟아오릅니다.", "하늘을 가로질러 유성이 차례로 쏟아집니다.",
            "두 혜성 무리가 엇갈려 반대편에서 흩어집니다.", "쏟아지던 은빛 물줄기 끝에 잔꽃이 튑니다.",
            "노란 꽃술 주위로 가느다란 꽃잎이 열립니다.", "금빛 줄기가 위로 솟아 야자 잎으로 갈라집니다.",
            "세 겹 꽃잎이 시간차를 두고 피어납니다.", "다섯 갈래 끝에서 작은 꽃이 다시 터집니다."
        };

        static Vector2 TreePosition(UpgradeId id)
        {
            if (UpgradeDefs.IsShow(id))
            {
                int k = id-UpgradeId.Saturn;
                return new Vector2(-685-155*(k%4), k<4 ? 372 : k<8 ? -372 : 0);
            }
            if (UpgradeDefs.IsSpecialty(id))
            {
                int k = id - UpgradeId.OrbitReach;
                // The central anchors run Halo, Glitter, Willow from top to bottom.
                int row = k<4 ? 0 : k<8 ? 2 : 1;
                return new Vector2(k%4 < 2 ? -685 : -840, 496-124*(row*3+k%2*2));
            }
            if (UpgradeDefs.IsWorkshop(id))
                return new Vector2(846, 169-154*(id-UpgradeId.Prism));
            return id switch
            {
                UpgradeId.Petals => Vector2.zero,
                UpgradeId.Six => new Vector2(-180,263),
                UpgradeId.Halo => new Vector2(-530,356),
                UpgradeId.Radius => new Vector2(-245,88),
                UpgradeId.Layer2 => new Vector2(-390,152),
                UpgradeId.Crown => new Vector2(-530,155),
                UpgradeId.Split => new Vector2(-245,-50),
                UpgradeId.Trail => new Vector2(-140,-178),
                UpgradeId.Tip => new Vector2(-354,-135),
                UpgradeId.Glitter => new Vector2(-530,-12),
                UpgradeId.LongTrail => new Vector2(-325,-291),
                UpgradeId.Willow => new Vector2(-530,-340),
                UpgradeId.Cyan => new Vector2(-42,402),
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
            if (UpgradeDefs.IsShow(d.Id)) return inks[(d.Id-UpgradeId.Saturn)/4];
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
        static string TreeName(UpgradeDef d) => d.Id < UpgradeId.OrbitReach || UpgradeDefs.IsShow(d.Id) ? d.Short : shortNames[d.Id-UpgradeId.OrbitReach];
        static long NextUnlock(UpgradeDef d,int lv) => UpgradeDefs.IsWorkshop(d.Id) ?
            Economy.WorkshopGoal(lv) : NightDefs.UnlockAt(d.NightOfLevel(lv));
    }
}
