using System;
using UnityEngine;

namespace Fireworks
{
    /// <summary>탄종. 연출 모양과 색을 함께 뜻한다 (§6.2).</summary>
    public enum ShellType { Red = 0, Cyan = 1, Pink = 2, Gold = 3, Purple = 4, Rainbow = 5 }

    public static class ShellDefs
    {
        public static readonly Color[] Main =
        {
            Hex("#FF5349"), // 불씨꽃
            Hex("#55F4D1"), // 물결
            Hex("#FF65AC"), // 겹벚꽃
            Hex("#FFC462"), // 버드나무
            Hex("#A489FF"), // 메아리
            Hex("#85DFFF"), // 오로라
        };

        public static readonly string[] NameKo = { "빨강 · 불씨꽃", "청록 · 물결", "분홍 · 겹벚꽃", "금색 · 버드나무", "보라 · 메아리", "무지개 · 오로라" };
        public static readonly string[] ShortKo = { "불씨꽃", "청록 고리", "겹벚꽃", "버드나무", "메아리", "오로라" };

        public static Color MainColor(ShellType s) => Main[(int)s];

        /// <summary>이 꽃 자체의 연결 가능 시간 보너스(틱). 청록 +0.8초.</summary>
        public static int WindowBonusTicks(ShellType s) => s == ShellType.Cyan ? 48 : 0;

        /// <summary>이 꽃을 부모로 하는 연결 거리 보너스. 청록 +0.10.</summary>
        public static double ParentConnectBonus(ShellType s) => s == ShellType.Cyan ? 0.10 : 0.0;

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }

    /// <summary>불꽃 나무의 칸. 배열 순서가 곧 저장 순서이므로 끝에만 추가한다.</summary>
    public enum UpgradeId
    {
        Radius = 0, Value = 1, AutoLauncher = 2,
        Petals = 3, Trail = 4, Layer2 = 5, Split = 6, Glitter = 7, Crown = 8,
        Gold = 9, Jackpot = 10, Ignite = 11,
        Cyan = 12, Linger = 13, Harmony = 14, ChainCap = 15,
        Reload = 16, Tuning = 17,
        Magazine = 18, Rapid = 19, Volley = 20, Frenzy = 21,
    }

    /// <summary>나무의 네 갈래. 색과 방향이 갈래를 알려 준다.</summary>
    public enum Branch { Bloom = 0, Value = 1, Chain = 2, Auto = 3, Fire = 4 }

    public sealed class UpgradeDef
    {
        public UpgradeId Id;
        public string Name;
        public string Short;          // 나무 칸 안의 짧은 이름
        public Branch Branch;
        public double First;
        public double Rate = 1;
        public int Max = 1;
        public int UnlockNight = 1;
        /// <summary>밤마다 열리는 단계 상한: 첫 밤 CapBase, 밤이 지날 때마다 CapPerNight씩 늘어 Max까지.</summary>
        public int CapBase = -1;
        public double CapPerNight;
        public int CapAt(int night)
        {
            if (CapBase < 0) return Max;
            return Math.Min(Max, CapBase + (int)Math.Floor(CapPerNight * (night - 1) + 1e-9));
        }
        public long UnlockTotalCheers;
        public UpgradeId[] Parents = new UpgradeId[0];
        public int ParentMin = 1;     // 부모 칸이 이 레벨 이상이어야 열린다
        public float X, Y;            // 나무 화면 좌표 (가운데 불씨 기준)
        public double ValueMult = 1;  // 한 번 사는 칸의 점수 배율
        public bool IsCount;          // 대수를 늘리는 칸 (자동 발사대)

        /// <summary>구매 가격 = 올림(첫 가격 × 증가율^L). 부동소수 잡음을 제거한 뒤 올림한다.</summary>
        /// <summary>뒤 밤에 열리는 단계일수록 비싸진다: 그 밤 목표의 크기(첫 밤 대비)^지수 만큼.</summary>
        public static double NightCostPower = 0.9;
        /// <summary>가격 계산에 쓰는 밤 목표 (보정 도구가 바꿔 쓸 수 있다).</summary>
        public static long[] CostTargets = NightDefs.Target;

        public static double NightScale(int night)
        {
            if (night <= 1) return 1.0;
            night = Math.Min(night, CostTargets.Length - 1);
            return Math.Pow((double)CostTargets[night] / CostTargets[1], NightCostPower);
        }

        /// <summary>이 단계가 처음 열리는 밤.</summary>
        public int NightOfLevel(int level)
        {
            if (CapBase < 0 || level < CapBase || CapPerNight <= 0) return Math.Max(1, UnlockNight);
            return 1 + (int)Math.Ceiling((level + 1 - CapBase) / CapPerNight - 1e-9);
        }

        public long Cost(int level)
        {
            double raw = First * Math.Pow(Rate, level) * NightScale(NightOfLevel(level));
            return (long)Math.Ceiling(Math.Round(raw, 6));
        }
    }

    public static class UpgradeDefs
    {
        static UpgradeId[] P(params UpgradeId[] p) => p;

        // 왼쪽 위: 불꽃 · 오른쪽 위: 가치 · 왼쪽 아래: 연쇄 · 오른쪽 아래: 자동
        public static readonly UpgradeDef[] All =
        {
            new UpgradeDef { Id = UpgradeId.Radius, Name = "꽃 크기", Short = "크기", Branch = Branch.Bloom, First = 40, Rate = 2.2, Max = 8, Parents = P(UpgradeId.Petals), X = -340, Y = 70 },
            new UpgradeDef { Id = UpgradeId.Value, Name = "꽃의 가치", Short = "가치", Branch = Branch.Value, First = 30, Rate = 1.75, Max = 50, X = 170, Y = 120 },
            new UpgradeDef { Id = UpgradeId.AutoLauncher, Name = "자동 발사대", Short = "자동", Branch = Branch.Auto, First = 50, Rate = 1.32, Max = 60, IsCount = true, X = 170, Y = -120 },

            new UpgradeDef { Id = UpgradeId.Petals, Name = "꽃잎 수", Short = "꽃잎", Branch = Branch.Bloom, First = 15, Rate = 1.9, Max = 10, X = -170, Y = 120 },
            new UpgradeDef { Id = UpgradeId.Trail, Name = "긴 꼬리", Short = "꼬리", Branch = Branch.Bloom, First = 35, Rate = 2.1, Max = 6, Parents = P(UpgradeId.Petals), X = -330, Y = 235 },
            new UpgradeDef { Id = UpgradeId.Layer2, Name = "두 겹 꽃", Short = "두 겹", Branch = Branch.Bloom, First = 800, ValueMult = 1.25, Parents = P(UpgradeId.Radius), ParentMin = 2, X = -510, Y = 60 },
            new UpgradeDef { Id = UpgradeId.Split, Name = "갈래 잔불", Short = "갈래", Branch = Branch.Bloom, First = 6000, ValueMult = 1.3, Parents = P(UpgradeId.Layer2), X = -680, Y = 110 },
            new UpgradeDef { Id = UpgradeId.Glitter, Name = "반짝이는 끝", Short = "반짝", Branch = Branch.Bloom, First = 1200, ValueMult = 1.2, Parents = P(UpgradeId.Trail), ParentMin = 2, X = -500, Y = 260 },
            new UpgradeDef { Id = UpgradeId.Crown, Name = "흰 왕관", Short = "왕관", Branch = Branch.Bloom, First = 40000, ValueMult = 1.5, Parents = P(UpgradeId.Split, UpgradeId.Glitter), X = -690, Y = 300 },

            new UpgradeDef { Id = UpgradeId.Gold, Name = "금화 주머니", Short = "금화", Branch = Branch.Value, First = 80, Rate = 2.0, Max = 10, Parents = P(UpgradeId.Value), X = 340, Y = 70 },
            new UpgradeDef { Id = UpgradeId.Jackpot, Name = "황금 대박", Short = "대박", Branch = Branch.Value, First = 250, Rate = 3.0, Max = 5, Parents = P(UpgradeId.Gold), X = 510, Y = 130 },
            new UpgradeDef { Id = UpgradeId.Ignite, Name = "빠른 점화", Short = "점화", Branch = Branch.Fire, First = 45, Rate = 1.95, Max = 8, X = 0, Y = -140 },

            new UpgradeDef { Id = UpgradeId.Cyan, Name = "청록 고리", Short = "청록", Branch = Branch.Chain, First = 60, X = -170, Y = -120 },
            new UpgradeDef { Id = UpgradeId.Linger, Name = "긴 여운", Short = "여운", Branch = Branch.Chain, First = 90, Rate = 2.3, Max = 5, Parents = P(UpgradeId.Cyan), X = -340, Y = -70 },
            new UpgradeDef { Id = UpgradeId.Harmony, Name = "색의 조화", Short = "조화", Branch = Branch.Chain, First = 150, Rate = 2.4, Max = 5, Parents = P(UpgradeId.Cyan), X = -330, Y = -235 },
            new UpgradeDef { Id = UpgradeId.ChainCap, Name = "연쇄 상한", Short = "상한", Branch = Branch.Chain, First = 500, Rate = 3.5, Max = 4, Parents = P(UpgradeId.Linger, UpgradeId.Harmony), X = -510, Y = -150 },

            new UpgradeDef { Id = UpgradeId.Reload, Name = "빠른 장전", Short = "장전", Branch = Branch.Auto, First = 200, Rate = 2.5, Max = 6, Parents = P(UpgradeId.AutoLauncher), ParentMin = 3, X = 340, Y = -70 },
            new UpgradeDef { Id = UpgradeId.Tuning, Name = "정교한 조율", Short = "조율", Branch = Branch.Auto, First = 350, Rate = 2.7, Max = 5, Parents = P(UpgradeId.AutoLauncher), ParentMin = 5, X = 330, Y = -235 },

            // 아래: 발사. 한 발씩 → 탄창 → 빠른 연사 → 연발 → 폭주
            new UpgradeDef { Id = UpgradeId.Magazine, Name = "탄창", Short = "탄창", Branch = Branch.Fire, First = 260, Rate = 3.0, Max = 4, Parents = P(UpgradeId.Ignite), X = -95, Y = -255 },
            new UpgradeDef { Id = UpgradeId.Rapid, Name = "빠른 연사", Short = "연사", Branch = Branch.Fire, First = 700, Rate = 2.8, Max = 4, Parents = P(UpgradeId.Magazine), X = -190, Y = -370 },
            new UpgradeDef { Id = UpgradeId.Volley, Name = "연발", Short = "연발", Branch = Branch.Fire, First = 2400, Rate = 3.4, Max = 4, Parents = P(UpgradeId.Ignite), ParentMin = 2, X = 95, Y = -255 },
            new UpgradeDef { Id = UpgradeId.Frenzy, Name = "불꽃 폭주", Short = "폭주", Branch = Branch.Fire, First = 30000, Rate = 4.0, Max = 4, Parents = P(UpgradeId.Magazine, UpgradeId.Volley), X = 0, Y = -370 },
        };

        public static UpgradeDef Get(UpgradeId id) => All[(int)id];

        static void Cap(UpgradeId id, int first, double perNight, int unlockNight = 1)
        {
            var d = All[(int)id];
            d.CapBase = first;
            d.CapPerNight = perNight;
            d.UnlockNight = unlockNight;
        }

        /// <summary>밤 진행 속도: 한 밤 안에서는 상한까지만 자라고, 새 밤이 상한을 연다.</summary>
        static UpgradeDefs()
        {
            Cap(UpgradeId.Petals, 4, 1);
            Cap(UpgradeId.Radius, 3, 1);
            Cap(UpgradeId.Trail, 2, 0.75);
            Cap(UpgradeId.Value, 6, 5);
            Cap(UpgradeId.Gold, 2, 1);
            Cap(UpgradeId.Jackpot, 1, 0.5);
            Cap(UpgradeId.Ignite, 3, 0.7);
            Cap(UpgradeId.Magazine, 1, 0.5);
            Cap(UpgradeId.Rapid, 1, 0.5);
            Cap(UpgradeId.Volley, 1, 0.5, 2);
            Cap(UpgradeId.Frenzy, 1, 0.5, 3);
            Cap(UpgradeId.Linger, 2, 0.4);
            Cap(UpgradeId.Harmony, 2, 0.4);
            Cap(UpgradeId.ChainCap, 1, 0.4);
            Cap(UpgradeId.AutoLauncher, 8, 6);
            Cap(UpgradeId.Reload, 2, 0.5);
            Cap(UpgradeId.Tuning, 1, 0.5);
            All[(int)UpgradeId.Glitter].UnlockNight = 2;
            All[(int)UpgradeId.Split].UnlockNight = 3;
            All[(int)UpgradeId.Crown].UnlockNight = 5;
        }

        /// <summary>부모 칸 조건을 모두 채웠는가.</summary>
        public static bool ParentsMet(UpgradeDef d, int[] levels)
        {
            foreach (var p in d.Parents) if (levels[(int)p] < d.ParentMin) return false;
            return true;
        }
    }

    /// <summary>나무 레벨 → 실제 효과. 논리와 연출이 같은 값을 쓴다.</summary>
    public static class Skills
    {
        public static int L(int[] lv, UpgradeId id) => lv[(int)id];

        /// <summary>기본점 B = 100 × 1.18^가치 × (1 + 0.1 × 꽃잎) × 한 번 사는 칸들의 배율.</summary>
        public static double BaseValue(int[] lv)
        {
            double b = 100.0 * Math.Pow(1.18, L(lv, UpgradeId.Value)) * (1.0 + 0.1 * L(lv, UpgradeId.Petals));
            foreach (var d in UpgradeDefs.All)
                if (d.ValueMult != 1 && lv[(int)d.Id] > 0) b *= d.ValueMult;
            return b;
        }

        public static double GoldMult(int[] lv) => 1.0 + 0.2 * L(lv, UpgradeId.Gold);
        /// <summary>한 발 장전 시간: 1.15초에서 점화 단계마다 ×0.87 (8단계 0.38초).</summary>
        public static int ManualCooldownTicks(int[] lv) => (int)Math.Round(Rules.ManualCooldownTicks * Math.Pow(0.87, L(lv, UpgradeId.Ignite)));
        /// <summary>탄창: 장전된 발을 모아 뒀다가 몰아 쏜다.</summary>
        public static int MaxCharges(int[] lv) => 1 + L(lv, UpgradeId.Magazine);
        /// <summary>탄창에서 다음 발까지의 최소 간격 (틱).</summary>
        public static readonly int[] RapidGapTicks = { 16, 12, 9, 7, 5 };
        public static int RapidGap(int[] lv) => RapidGapTicks[Math.Min(L(lv, UpgradeId.Rapid), RapidGapTicks.Length - 1)];
        /// <summary>연발: 한 번 당기면 나가는 발 수.</summary>
        public static int VolleyCount(int[] lv) => 1 + L(lv, UpgradeId.Volley);
        /// <summary>폭주 지속 시간 (틱): 3초 + 단계마다 1초.</summary>
        public static int FrenzyTicks(int[] lv) => L(lv, UpgradeId.Frenzy) <= 0 ? 0 : (2 + L(lv, UpgradeId.Frenzy)) * Rules.TickRate;
        public static int WindowBonusTicks(int[] lv) => 9 * L(lv, UpgradeId.Linger);
        public static double ColorBonus(int[] lv) => 1.5 + 0.15 * L(lv, UpgradeId.Harmony);
        public static int ChainCap(int[] lv) => Rules.ChainStepCap + 2 * L(lv, UpgradeId.ChainCap);
        public static double AutoFactor(int[] lv) => Rules.AutoFactor + 0.04 * L(lv, UpgradeId.Tuning);
        public static int AutoPeriodTicks(int[] lv) => (int)Math.Round(AutoRules.BasePeriodTicks * Math.Pow(0.88, L(lv, UpgradeId.Reload)));
        public static double JackpotChance(int[] lv) => L(lv, UpgradeId.Jackpot) <= 0 ? 0 : 0.03 + 0.015 * (L(lv, UpgradeId.Jackpot) - 1);
        // 모양 진화: 불꽃 갈래에 쓴 단계 합계가 기준을 넘을 때마다 꽃의 형태가 바뀐다 (최대 합계 28)
        public static readonly int[] FormAt = { 0, 3, 7, 11, 16, 21, 27 };
        /// <summary>꽃 등급: 불꽃 갈래가 자랄수록 기본 꽃 자체가 진화한다. 등급이 오를 때마다 새 모양 하나를 고른다.</summary>
        public static readonly string[] FormName = { "불씨", "국화", "모란", "금빛 모란", "겹꽃", "왕관", "만개" };
        public static readonly string[] FormDesc =
        {
            "작은 첫 꽃",
            "빛 꼬리가 길어진다",
            "가운데 흰 꽃술이 핀다",
            "꽃잎이 타며 금빛으로 바뀐다",
            "꽃이 진 자리에서 한 번 더 핀다",
            "끝에서 탁탁 터지는 금빛 왕관",
            "모양 두 개가 한 번에 핀다",
        };

        public static int BloomScore(int[] lv) =>
            L(lv, UpgradeId.Petals) + L(lv, UpgradeId.Radius) + L(lv, UpgradeId.Trail)
            + L(lv, UpgradeId.Layer2) + L(lv, UpgradeId.Split) + L(lv, UpgradeId.Glitter) + L(lv, UpgradeId.Crown);

        public static int Form(int[] lv)
        {
            int sc = BloomScore(lv), f = 0;
            for (int i = 0; i < FormAt.Length; i++) if (sc >= FormAt[i]) f = i;
            return f;
        }

        public static double JackpotMult(int[] lv) => 10.0 + 2.0 * Math.Max(0, L(lv, UpgradeId.Jackpot) - 1);
    }

    /// <summary>불꽃 도감의 모양. 밤을 넘기거나 꽃 등급이 오를 때 셋 중 하나를 골라 모은다.</summary>
    public enum Motif
    {
        None = 0, Saturn, Star, Heart, Willow, Palm, Crossette, Butterfly, Atom, Pinwheel, Smile, Crystal, Strobe, Jellyfish, Galaxy, Comet,
        // 조합 진화: 재료 두 모양을 모두 모으면 하나로 합쳐진 새 모양이 열린다
        RingHeart, MeteorShower, GoldFall, StarButterfly, CrystalAtom, StrobeWheel, LoveSmile, DeepJelly, CrossStar, RingComet,
    }

    public static class MotifDefs
    {
        public const int Count = 15;
        public static readonly string[] Name =
        {
            "", "토성", "별", "하트", "버드나무", "야자수", "크로셋", "나비", "원자", "바람개비", "웃는 얼굴", "결정", "점멸", "해파리", "은하", "혜성",
            "행성 하트", "유성우", "황금 폭포", "별빛 나비", "결정 원자", "점멸 바람개비", "사랑 웃음", "심해 해파리", "별꽃 폭죽", "궤도 혜성",
        };
        public static readonly string[] Desc =
        {
            "",
            "꽃을 비스듬히 두르는 고리",
            "다섯 꼭짓점 별 윤곽",
            "화면을 향해 피는 하트",
            "길게 늘어지는 금빛 가지",
            "늘어지다 끝에서 네 갈래로 갈라지는 줄기",
            "별 하나하나가 열십자로 다시 갈라진다",
            "두 쌍의 날개가 펼쳐진다",
            "세 개의 궤도가 핵을 감싼다",
            "회전하며 퍼지는 네 날개",
            "하늘에 그려지는 웃는 얼굴",
            "다면체 꼭짓점이 빛나는 결정",
            "하얗게 깜빡이는 별 무리",
            "둥근 갓 아래로 촉수가 흐른다",
            "두 갈래 나선 팔과 반짝이 후광",
            "굵은 꼬리를 단 혜성 다발",
            "금빛 고리를 두른 분홍 하트",
            "별의 다섯 끝에서 유성이 쏟아진다",
            "금빛 잎줄기 아래로 쏟아지는 불꽃 폭포",
            "은하 몸통과 반짝이 날개의 나비",
            "금빛 궤도가 감싸는 얼음 결정",
            "깜빡이며 엇갈려 도는 두 바람개비",
            "하트 눈으로 웃는 얼굴",
            "금빛 촉수가 길게 늘어지는 해파리",
            "별 꼭짓점마다 열십자로 터진다",
            "고리를 따라 도는 혜성 무리",
        };
        public static bool IsCombo(Motif m) => (int)m > Count;
        /// <summary>도감 한 칸마다 기본점 +8%.</summary>
        public const double ValuePerMotif = 0.08;
        /// <summary>조합 하나마다 기본점 +20%.</summary>
        public const double ValuePerCombo = 0.20;
    }

    /// <summary>조합 진화 레시피: 재료 A + 재료 B → 조합 모양.</summary>
    public static class ComboDefs
    {
        public static readonly Motif[] Result = { Motif.RingHeart, Motif.MeteorShower, Motif.GoldFall, Motif.StarButterfly, Motif.CrystalAtom, Motif.StrobeWheel, Motif.LoveSmile, Motif.DeepJelly, Motif.CrossStar, Motif.RingComet };
        public static readonly Motif[] A = { Motif.Heart, Motif.Star, Motif.Willow, Motif.Butterfly, Motif.Atom, Motif.Pinwheel, Motif.Smile, Motif.Jellyfish, Motif.Crossette, Motif.Comet };
        public static readonly Motif[] B = { Motif.Saturn, Motif.Comet, Motif.Palm, Motif.Galaxy, Motif.Crystal, Motif.Strobe, Motif.Heart, Motif.Willow, Motif.Star, Motif.Saturn };
        public static int Count => Result.Length;

        public static int IndexOf(Motif combo) => Array.IndexOf(Result, combo);

        /// <summary>재료 하나가 들어가는 레시피들의 번호.</summary>
        public static System.Collections.Generic.IEnumerable<int> RecipesWith(Motif m)
        {
            for (int i = 0; i < Result.Length; i++) if (A[i] == m || B[i] == m) yield return i;
        }

        public static Motif Partner(int recipe, Motif m) => A[recipe] == m ? B[recipe] : A[recipe];
    }

    /// <summary>밤을 넘길 때의 영구 보상.</summary>
    public static class NightRules
    {
        /// <summary>밤 하나를 완주할 때마다 모든 환호 ×1.5 (영구, 곱연산).</summary>
        public const double ClearMult = 1.5;
        /// <summary>목표를 넘겨 번 환호는 별가루가 된다: 목표의 10배마다 3개.</summary>
        public static int Stardust(long cheers, long target)
        {
            if (target <= 0 || cheers <= target) return 0;
            return (int)Math.Floor(3.0 * Math.Log10((double)cheers / target) + 1e-9);
        }
        /// <summary>별가루 하나마다 모든 환호 +10% (영구, 합연산).</summary>
        public const double DustValue = 0.10;
        public static double PermMult(int cleared, int dust) => Math.Pow(ClearMult, cleared) * (1.0 + DustValue * dust);
    }

    public static class NightDefs
    {
        public static readonly long[] Target = { 0, 1200000, 31000000, 670000000, 9000000000, 100000000000, 280000000000, 1300000000000, 3600000000000, 20000000000000, 56000000000000 };
        public static readonly string[] NameKo = { "", "부두의 두 손님", "맞은편에서 온 답장", "세 갈래 꽃", "야시장 개장", "물 위의 별", "등대의 신호", "다리 위의 합창", "별을 짜는 사람", "강을 따라 번진 빛", "불꽃이 머무는 밤" };
        public const long CyanUnlockCheers = 600;
    }

    /// <summary>논리 상수 (§4.2, §6.1).</summary>
    public static class Rules
    {
        public const int TickRate = 60;
        public const float TickDt = 1f / TickRate;
        public const int FlightTicks = 45;          // 0.75초
        public const int ManualCooldownTicks = 69;  // 1.15초
        public const int VolleyGapTicks = 5;        // 연발 사이 0.08초
        public const double VolleySpread = 0.13;   // 연발이 조준점 둘레로 벌어지는 거리
        public const int HeatMax = 24;              // 폭주까지 당겨야 할 방아쇠 수
        public const int FrenzyGapTicks = 6;        // 폭주 중 방아쇠 간격 0.1초
        public const double FrenzyMult = 1.5;       // 폭주 중 손 발 점수
        public const int BaseWindowTicks = 96;      // 1.6초
        public const double BaseConnect = 0.40;
        public const double ConnectPerRadiusLevel = 0.025;
        public const double SameSpotDistance = 0.05;
        public const int ChainStepCap = 4;        // 기본 최대 ×2. 연쇄 상한 칸으로 12까지
        public const double AutoFactor = 0.32;
    }

    /// <summary>
    /// 자동 발사대 (§8.1을 앞당긴 인크리멘탈 확장).
    /// 대수는 레인 4개로 나눠 합동 발사한다: 점수는 대수만큼, 화면의 주꽃 수는 레인 수로 제한.
    /// </summary>
    /// <summary>황금 대박: 가끔 터지는 ×10 주꽃. 첫 대박은 6번째 수동 발에서 보장, 20발 연속 실패 시 보장.</summary>
    public static class JackpotRules
    {
        public const double Mult = 10.0;
        public const double ManualChance = 0.05;
        public const double AutoChance = 0.012;
        public const int FirstAtManualShot = 6;
        public const int PityShots = 20;
    }

    public static class AutoRules
    {
        public const int Lanes = 4;
        public const int BasePeriodTicks = 210;              // 레인마다 3.5초에 한 번
        public static readonly int[] Milestones = { 5, 10, 25, 40, 60 };

        /// <summary>대수 달성 보너스: 달성한 이정표마다 자동 수입 ×2.</summary>
        public static double MilestoneMult(int count)
        {
            double m = 1;
            foreach (var t in Milestones) if (count >= t) m *= 2;
            return m;
        }

        public static int NextMilestone(int count)
        {
            foreach (var t in Milestones) if (count < t) return t;
            return -1;
        }

        public static int ActiveLanes(int count) => count < Lanes ? count : Lanes;

        /// <summary>레인 하나가 맡은 발사대 수. 남는 대수는 앞 레인부터 하나씩.</summary>
        public static int LaneWeight(int count, int lane)
        {
            int l = ActiveLanes(count);
            if (lane >= l) return 0;
            return count / l + (lane < count % l ? 1 : 0);
        }
    }
}
