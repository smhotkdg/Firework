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
        Six, Halo, Tip, LongTrail, Willow, Mat, Market, Boat,
        OrbitReach, OrbitLink, OrbitPair, OrbitZenith,
        RainDrift, RainHand, RainVeil, RainEncore,
        GoldStalls, GoldAuto, GoldCrowd, GoldNova,
        Prism, CometDust, Chorus, Craftsmen,
        Saturn, Binary, Helix, Eclipse,
        Fountain, Curtain, Crossing, Waterfall,
        Daisy, Palm, Peony, Bouquet,
        Sakura, Bleed, Wash, Bridge, Mirror, Solo, Cycle, Trinity, Aurora, Recall, Big, Beat, Tempo, Ripple, High, Refund, Ember, Last,
        Meteor, FullMoon, Frequent, Cloud, Breeze, Still, CatchStar, Milky, Photo, CheerTeam, Snacks, Family, Couple, Balcony, Word, Request, RoundSong, Unison, Baton, FourColors, ChorusFast, Soloist, Rest, Orchestra,
        Wish, Little, Diary, Friend, Lantern, Wave, Ferry, Fish, Fog, Parade, HeartArt, StarArt, CrossArt, JellyArt, ButterflyArt, GalaxyArt, StrobeArt, SmileArt, AtomArt, CometArt,
        PaintCloud, BeatPay, PhotoColors, TrailSong, LunarShot, Encore, Cascade, FlowerRain, Field, WaterChoir, WishLamp, BoatHeart, ButterflySong, CloudGalaxy, OneBloom, HandsOff, MonoFilm, Rich, CrowdBurst, SlowSky,
        Seed, Link, MoonPin, Kite, Strand, CurtainLight, WishBalloon, Crane, Dusk, MySky, Sparkler, Geyser, Spinner, Crackers, FireLoop, Relight, Rope, Spread, EmberRain, Drift, Raft, AllRopes, LineArt, SkyRope,
        TwoTone, Fuse, ShellPair, FiveRounds, Dud, Horizon, Whistle, Thunder, Clack, EchoHill, Drum, Sing,
        SmokeInk, HaloMist, PathMist, ColorSmoke, Shade, ClearAir, PetalRain, Shower, Gust, Snow, MoonRing, Fan,
        Sketch, Letter, Countdown, NameArt, Reply, TitleArt, Rival, Topic, Jury, Borrow, Match, Team,
    }

    /// <summary>나무의 네 갈래. 색과 방향이 갈래를 알려 준다.</summary>
    public enum Branch { Bloom = 0, Value = 1, Chain = 2, Auto = 3, Fire = 4 }

    public enum BudKind { 성장, 규칙, 융합, 갈림, 병풍, 과제, 연출 }
    public sealed class UpgradeDef
    {
        public BudKind Kind;
        public string Region, Effect;
        public bool Spring => Region!=null;
        public bool Selectable => Kind==BudKind.갈림 || Kind==BudKind.병풍;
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
            if (UpgradeDefs.IsWorkshop(Id)) return Math.Clamp((night-1)*4+(night>=8?2:0)+(night>=9?2:0)+(night>=10?4:0), 0, Max);
            if (UpgradeDefs.IsSpecialty(Id)) return Math.Clamp(night - UnlockNight + 1, 0, Max);
            if (CapBase < 0) return Max;
            return Math.Min(Max, CapBase + (int)Math.Floor(CapPerNight * (night - 1) + 1e-9));
        }
        public long UnlockTotalCheers;
        public int Percent;
        public long Milestone
        {
            get
            {
                long start=NightDefs.UnlockAt(UnlockNight);
                return start+(NightDefs.Target[UnlockNight]-start)/100*Percent;
            }
        }
        public UpgradeId[] Parents = new UpgradeId[0];
        public int ParentMin = 1;     // 부모 칸이 이 레벨 이상이어야 열린다
        public float X, Y;            // 나무 화면 좌표 (가운데 불씨 기준)
        public int Applause;
        public double ValueMult = 1;  // 한 번 사는 칸의 점수 배율
        public bool IsCount;          // 대수를 늘리는 칸 (자동 발사대)

        /// <summary>구매 가격 = 올림(첫 가격 × 증가율^L). 부동소수 잡음을 제거한 뒤 올림한다.</summary>
        /// <summary>뒤 밤에 열리는 단계일수록 비싸진다: 그 밤 목표의 크기(첫 밤 대비)^지수 만큼.</summary>
        public static double NightCostPower = 0;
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
            if (UpgradeDefs.IsWorkshop(Id)) return Economy.Tier(level);
            if (UpgradeDefs.IsSpecialty(Id)) return UnlockNight + level;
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
        static UpgradeDef Bud(UpgradeId id,string region,string name,BudKind kind,int rank,int max,int price,
            int x,int y,string effect,params UpgradeId[] parents) => new UpgradeDef {
                Id=id, Name=name, Short=name.Replace(" ",""), Region=region, Kind=kind, Effect=effect,
                UnlockNight=rank, First=kind==BudKind.과제 ? 0 : price, Max=max, Rate=1.75, Parents=parents,
                X=x, Y=y, Branch=x<0 ? Branch.Bloom : Branch.Fire
            };

        public static bool IsSpecialty(UpgradeId id) => id >= UpgradeId.OrbitReach && id <= UpgradeId.GoldNova;
        public static bool IsWorkshop(UpgradeId id) => id >= UpgradeId.Prism && id <= UpgradeId.Craftsmen;
        public static bool IsShow(UpgradeId id) => id >= UpgradeId.Saturn && id <= UpgradeId.Bouquet;
        public static PathStyle ShowStyle(UpgradeId id) => (PathStyle)(1+(id-UpgradeId.Saturn)/4);
        public static int ShowNumber(UpgradeId id) => 1+(id-UpgradeId.Saturn);
        static UpgradeDef Show(UpgradeId id, string name, string label, UpgradeId parent, int rank, int gold) =>
            new UpgradeDef { Id=id, Name=name, Short=label, Branch=Branch.Bloom, First=gold,
                Parents=P(parent), UnlockNight=rank };

        static UpgradeDef Workshop(UpgradeId id, string name, double first) =>
            new UpgradeDef { Id=id, Name=name, Short=name, Branch=Branch.Bloom,
                First=first, Rate=1.285, Max=44, UnlockNight=2 };

        static UpgradeDef Specialty(UpgradeId id, string name, UpgradeId parent, int night, int price) =>
            new UpgradeDef { Id = id, Name = name, Short = name, Branch = Branch.Bloom,
                First = price, Rate = 2.8, Max = 3, Parents = P(parent), UnlockNight = night };

        static UpgradeId[] P(params UpgradeId[] p) => p;

        // 왼쪽 위: 불꽃 · 오른쪽 위: 가치 · 왼쪽 아래: 연쇄 · 오른쪽 아래: 자동
        public static readonly UpgradeDef[] All =
        {
            new UpgradeDef { Id = UpgradeId.Radius, Name = "넓은반경", Short = "반경", Branch = Branch.Bloom, First = 18, X = -310, Y = 35, Applause = 7, Max = 8, Rate = 2, Parents = P(UpgradeId.Six) },
            new UpgradeDef { Id = UpgradeId.Value, Name = "꽃의가치", Short = "가치", Branch = Branch.Value, First = 80, X = 465, Y = 70, Applause = 0, Max = 30, Rate = 1.55, Parents = P(UpgradeId.Market) },
            new UpgradeDef { Id = UpgradeId.AutoLauncher, Name = "자동발사대", Short = "자동", Branch = Branch.Auto, First = 20, X = 165, Y = -105, Applause = 0, Max = 60, Rate = 1.45, Parents = P(UpgradeId.Petals), IsCount = true },
            new UpgradeDef { Id = UpgradeId.Petals, Name = "세갈래", Short = "세갈래", Branch = Branch.Bloom, First = 5, X = 0, Y = 0, Applause = 5 },
            new UpgradeDef { Id = UpgradeId.Trail, Name = "첫꼬리", Short = "꼬리", Branch = Branch.Bloom, First = 6, X = -145, Y = 225, Applause = 5, Parents = P(UpgradeId.Petals) },
            new UpgradeDef { Id = UpgradeId.Layer2, Name = "겹꽃", Short = "겹꽃", Branch = Branch.Bloom, First = 80, X = -470, Y = 110, Applause = 24, Parents = P(UpgradeId.Halo, UpgradeId.Radius) },
            new UpgradeDef { Id = UpgradeId.Split, Name = "갈래잔불", Short = "갈래", Branch = Branch.Bloom, First = 135, X = -615, Y = 35, Applause = 30, Parents = P(UpgradeId.Layer2) },
            new UpgradeDef { Id = UpgradeId.Glitter, Name = "반짝임", Short = "반짝", Branch = Branch.Bloom, First = 55, X = -465, Y = 286, Applause = 15, Parents = P(UpgradeId.Tip) },
            new UpgradeDef { Id = UpgradeId.Crown, Name = "흰왕관", Short = "왕관", Branch = Branch.Bloom, First = 180, X = -665, Y = 225, Applause = 50, Parents = P(UpgradeId.Layer2, UpgradeId.Glitter) },
            new UpgradeDef { Id = UpgradeId.Gold, Name = "좌판개선", Short = "좌판", Branch = Branch.Value, First = 90, X = 465, Y = 235, Applause = 0, Max = 10, Rate = 2, Parents = P(UpgradeId.Market) },
            new UpgradeDef { Id = UpgradeId.Jackpot, Name = "황금대박", Short = "대박", Branch = Branch.Value, First = 250, X = 635, Y = 145, Applause = 0, Max = 5, Rate = 3, Parents = P(UpgradeId.Gold) },
            new UpgradeDef { Id = UpgradeId.Ignite, Name = "빠른점화", Short = "점화", Branch = Branch.Fire, First = 45, X = 0, Y = -145, Applause = 0, Max = 8, Rate = 1.95, Parents = P(UpgradeId.Petals) },
            new UpgradeDef { Id = UpgradeId.Cyan, Name = "청록고리", Short = "청록", Branch = Branch.Chain, First = 60, X = -170, Y = -110, Applause = 0, Parents = P(UpgradeId.Six) },
            new UpgradeDef { Id = UpgradeId.Linger, Name = "긴여운", Short = "여운", Branch = Branch.Chain, First = 90, X = -330, Y = -110, Applause = 0, Max = 5, Rate = 2.3, Parents = P(UpgradeId.Cyan) },
            new UpgradeDef { Id = UpgradeId.Harmony, Name = "색의조화", Short = "조화", Branch = Branch.Chain, First = 150, X = -330, Y = -255, Applause = 0, Max = 5, Rate = 2.4, Parents = P(UpgradeId.Cyan) },
            new UpgradeDef { Id = UpgradeId.ChainCap, Name = "연쇄상한", Short = "상한", Branch = Branch.Chain, First = 500, X = -515, Y = -195, Applause = 0, Max = 4, Rate = 3.5, Parents = P(UpgradeId.Linger, UpgradeId.Harmony) },
            new UpgradeDef { Id = UpgradeId.Reload, Name = "빠른장전", Short = "장전", Branch = Branch.Auto, First = 200, X = 340, Y = -90, Applause = 0, Max = 6, Rate = 2.5, Parents = P(UpgradeId.AutoLauncher), ParentMin = 3 },
            new UpgradeDef { Id = UpgradeId.Tuning, Name = "정교한조율", Short = "조율", Branch = Branch.Auto, First = 350, X = 335, Y = -235, Applause = 0, Max = 5, Rate = 2.7, Parents = P(UpgradeId.AutoLauncher), ParentMin = 5 },
            new UpgradeDef { Id = UpgradeId.Magazine, Name = "탄창", Short = "탄창", Branch = Branch.Fire, First = 260, X = -85, Y = -275, Applause = 0, Max = 4, Rate = 3, Parents = P(UpgradeId.Ignite) },
            new UpgradeDef { Id = UpgradeId.Rapid, Name = "빠른연사", Short = "연사", Branch = Branch.Fire, First = 700, X = -190, Y = -395, Applause = 0, Max = 4, Rate = 2.8, Parents = P(UpgradeId.Magazine) },
            new UpgradeDef { Id = UpgradeId.Volley, Name = "연발", Short = "연발", Branch = Branch.Fire, First = 2400, X = 95, Y = -275, Applause = 0, Max = 4, Rate = 3.4, Parents = P(UpgradeId.Ignite), ParentMin = 2 },
            new UpgradeDef { Id = UpgradeId.Frenzy, Name = "꽃불폭주", Short = "폭주", Branch = Branch.Fire, First = 30000, X = 0, Y = -395, Applause = 0, Max = 4, Rate = 4, Parents = P(UpgradeId.Magazine, UpgradeId.Volley) },
            new UpgradeDef { Id = UpgradeId.Six, Name = "여섯갈래", Short = "여섯", Branch = Branch.Bloom, First = 8, X = -150, Y = 65, Applause = 6, Parents = P(UpgradeId.Petals) },
            new UpgradeDef { Id = UpgradeId.Halo, Name = "열두빛고리", Short = "고리", Branch = Branch.Bloom, First = 35, X = -310, Y = 165, Applause = 12, Parents = P(UpgradeId.Six) },
            new UpgradeDef { Id = UpgradeId.Tip, Name = "금빛끝", Short = "금빛", Branch = Branch.Bloom, First = 22, X = -295, Y = 305, Applause = 8, Parents = P(UpgradeId.Trail) },
            new UpgradeDef { Id = UpgradeId.LongTrail, Name = "긴꼬리", Short = "긴꼬리", Branch = Branch.Bloom, First = 24, X = 0, Y = 250, Applause = 9, Parents = P(UpgradeId.Trail) },
            new UpgradeDef { Id = UpgradeId.Willow, Name = "버드나무", Short = "버들", Branch = Branch.Bloom, First = 90, X = 140, Y = 320, Applause = 25, Parents = P(UpgradeId.LongTrail) },
            new UpgradeDef { Id = UpgradeId.Mat, Name = "돗자리", Short = "돗자리", Branch = Branch.Value, First = 12, X = 165, Y = 100, Applause = 0, Parents = P(UpgradeId.Petals) },
            new UpgradeDef { Id = UpgradeId.Market, Name = "야시장", Short = "시장", Branch = Branch.Value, First = 45, X = 310, Y = 170, Applause = 0, Parents = P(UpgradeId.Mat) },
            new UpgradeDef { Id = UpgradeId.Boat, Name = "관람선", Short = "배", Branch = Branch.Value, First = 150, X = 315, Y = 315, Applause = 0, Max = 8, Rate = 2.1, Parents = P(UpgradeId.Market), UnlockNight = 2 },
            Specialty(UpgradeId.OrbitReach, "긴 궤도", UpgradeId.Halo, 2, 180),
            Specialty(UpgradeId.OrbitLink, "이어진 별", UpgradeId.Halo, 4, 1300),
            Specialty(UpgradeId.OrbitPair, "교차 고리", UpgradeId.OrbitReach, 6, 8400),
            Specialty(UpgradeId.OrbitZenith, "천구", UpgradeId.OrbitLink, 8, 55000),
            Specialty(UpgradeId.RainDrift, "긴 여운", UpgradeId.Willow, 2, 180),
            Specialty(UpgradeId.RainHand, "소나기", UpgradeId.Willow, 4, 1300),
            Specialty(UpgradeId.RainVeil, "비의 장막", UpgradeId.RainDrift, 6, 8400),
            Specialty(UpgradeId.RainEncore, "쌍폭포", UpgradeId.RainHand, 8, 55000),
            Specialty(UpgradeId.GoldStalls, "등불 장터", UpgradeId.Glitter, 2, 180),
            Specialty(UpgradeId.GoldAuto, "꽃지기", UpgradeId.Glitter, 4, 1300),
            Specialty(UpgradeId.GoldCrowd, "꽃잔치", UpgradeId.GoldStalls, 6, 8400),
            Specialty(UpgradeId.GoldNova, "금빛 화관", UpgradeId.GoldAuto, 8, 55000),
            Workshop(UpgradeId.Prism, "빛의 조색", 75),
            Workshop(UpgradeId.CometDust, "혜성 가루", 90),
            Workshop(UpgradeId.Chorus, "합주 악보", 120),
            Workshop(UpgradeId.Craftsmen, "장인 조합", 155),
            Show(UpgradeId.Saturn, "토성의 고리", "토성", UpgradeId.Halo, 1, 85),
            Show(UpgradeId.Binary, "쌍성 궤도", "쌍성", UpgradeId.Saturn, 3, 650),
            Show(UpgradeId.Helix, "은하 나선", "은하", UpgradeId.Binary, 5, 5500),
            Show(UpgradeId.Eclipse, "개기일식", "일식", UpgradeId.Helix, 8, 65000),
            Show(UpgradeId.Fountain, "비단 분수", "분수", UpgradeId.Willow, 1, 85),
            Show(UpgradeId.Curtain, "유성 장막", "유성", UpgradeId.Fountain, 3, 650),
            Show(UpgradeId.Crossing, "교차 혜성", "교차", UpgradeId.Curtain, 5, 5500),
            Show(UpgradeId.Waterfall, "은빛 낙수", "낙수", UpgradeId.Crossing, 8, 65000),
            Show(UpgradeId.Daisy, "들국화", "국화", UpgradeId.Glitter, 1, 85),
            Show(UpgradeId.Palm, "황금 야자", "야자", UpgradeId.Daisy, 3, 650),
            Show(UpgradeId.Peony, "겹모란", "모란", UpgradeId.Palm, 5, 5500),
            Show(UpgradeId.Bouquet, "꽃다발", "꽃다발", UpgradeId.Peony, 8, 65000),
            Bud(UpgradeId.Sakura, "단청", "분홍 겹벚꽃", BudKind.규칙, 3, 1, 650, -1230, 1290, "분홍 탄 해금. 0.6초 뒤 같은 자리에서 한 번 더 피고 연쇄가 1 늘어난다", UpgradeId.Cyan),
            Bud(UpgradeId.Bleed, "단청", "물감 번짐", BudKind.성장, 3, 5, 650, -1230, 1445, "다른 색을 이을 때 배율 +0.1", UpgradeId.Sakura),
            Bud(UpgradeId.Wash, "단청", "수채 하늘", BudKind.연출, 3, 1, 650, -1415, 1310, "최근에 터진 색이 밤하늘에 옅게 번져 남는다", UpgradeId.Sakura),
            Bud(UpgradeId.Bridge, "단청", "금빛 다리", BudKind.규칙, 4, 1, 1800, -1415, 1465, "금색 탄 해금. 점수는 절반이지만 다음 꽃을 두 배 오래 기다린다", UpgradeId.Bleed),
            Bud(UpgradeId.Mirror, "단청", "보라 거울", BudKind.규칙, 4, 1, 1800, -1600, 1330, "보라 탄 해금. 직전 꽃이 받은 색 보너스를 복사한다", UpgradeId.Bleed),
            Bud(UpgradeId.Solo, "단청", "단색 고집", BudKind.갈림, 4, 1, 1800, -1600, 1485, "같은 색을 5발씩 묶어 쏘고, 다섯 번째 발은 점수 3배", UpgradeId.Bleed),
            Bud(UpgradeId.Cycle, "단청", "무지개 순환", BudKind.갈림, 4, 1, 1800, -1785, 1350, "매 발 색이 바뀌고, 다른 색이 이어질수록 +10%씩 쌓인다", UpgradeId.Bleed),
            Bud(UpgradeId.Trinity, "단청", "삼원색", BudKind.규칙, 5, 1, 5500, -1785, 1505, "한 연쇄에 세 가지 색이 모이면 흰 대형 꽃이 덤으로 핀다", UpgradeId.Bridge, UpgradeId.Mirror),
            Bud(UpgradeId.Aurora, "단청", "오로라", BudKind.규칙, 6, 1, 13000, -1970, 1370, "10발마다 무지개 탄. 어떤 색과 만나도 다른 색으로 친다", UpgradeId.Trinity),
            Bud(UpgradeId.Recall, "단청", "색 기억", BudKind.과제, 6, 1, 13000, -1970, 1525, "한 연쇄에 다섯 색을 담으면 열림. 자동 발사대가 그 색 순서를 따라 쏜다", UpgradeId.Aurora),
            Bud(UpgradeId.Big, "장단", "큰 탄", BudKind.규칙, 3, 1, 650, 440, 1290, "우클릭 또는 LT로 장전된 탄을 한 발에 담는다. 담은 수만큼 커진다", UpgradeId.Magazine),
            Bud(UpgradeId.Beat, "장단", "정박", BudKind.규칙, 3, 1, 650, 440, 1445, "앞 꽃이 피는 순간에 맞춰 쏘면 환호 +30%", UpgradeId.Ignite),
            Bud(UpgradeId.Tempo, "장단", "박자 감각", BudKind.성장, 3, 5, 650, 625, 1310, "정박으로 인정하는 시간 +0.02초", UpgradeId.Beat),
            Bud(UpgradeId.Ripple, "장단", "물 위 꽃", BudKind.갈림, 4, 1, 1800, 625, 1465, "낮은 하늘에서 피면 수면에 비친 꽃도 연쇄에 들어간다", UpgradeId.Beat),
            Bud(UpgradeId.High, "장단", "높은 꽃", BudKind.갈림, 4, 1, 1800, 810, 1330, "높은 하늘에서 피면 크기와 연결 거리가 커진다", UpgradeId.Beat),
            Bud(UpgradeId.Refund, "장단", "되쏘기", BudKind.규칙, 6, 1, 13000, 810, 1485, "5연쇄 이상이 끊기면 바로 한 발을 돌려받는다. 10초마다 한 번", UpgradeId.Big),
            Bud(UpgradeId.Ember, "장단", "불씨 저장", BudKind.성장, 6, 4, 13000, 995, 1350, "쉬는 동안 폭주 게이지가 덜 식는다", UpgradeId.Tempo),
            Bud(UpgradeId.Last, "장단", "마지막 한 발", BudKind.과제, 6, 1, 13000, 995, 1505, "직접 12연쇄를 만들면 열림. 폭주가 끝날 때 대형 꽃이 저절로 터진다", UpgradeId.Refund),
            Bud(UpgradeId.Meteor, "달맞이", "유성", BudKind.규칙, 5, 1, 5500, -360, 1330, "20초마다 유성이 지나간다. 맞히면 그 발의 환호 2배와 금화", UpgradeId.Cyan),
            Bud(UpgradeId.FullMoon, "달맞이", "보름달", BudKind.규칙, 5, 1, 5500, -360, 1485, "2분마다 달이 뜬다. 달 앞에서 핀 꽃은 +50%", UpgradeId.Cyan),
            Bud(UpgradeId.Frequent, "달맞이", "잦은 손님", BudKind.성장, 5, 5, 5500, -545, 1350, "모든 손님의 등장 간격 -8%", UpgradeId.Meteor),
            Bud(UpgradeId.Cloud, "달맞이", "뭉게구름", BudKind.규칙, 6, 1, 13000, -545, 1505, "구름 속에서 피면 구름이 그 색으로 물들고, 8초 동안 안의 꽃이 모두 이어진다", UpgradeId.FullMoon),
            Bud(UpgradeId.Breeze, "달맞이", "산들바람", BudKind.갈림, 6, 1, 13000, -730, 1370, "꽃이 바람을 따라 흘러가며 멀리 있는 꽃과도 이어진다", UpgradeId.Cloud),
            Bud(UpgradeId.Still, "달맞이", "고요한 밤", BudKind.갈림, 6, 1, 13000, -730, 1525, "같은 자리에 겹쳐 쏴도 연쇄가 끊기지 않는다", UpgradeId.Cloud),
            Bud(UpgradeId.CatchStar, "달맞이", "별똥 줍기", BudKind.규칙, 7, 1, 30000, -915, 1390, "유성을 세 번 연속 맞히면 별가루 1개. 명성 단계마다 한 번", UpgradeId.Frequent),
            Bud(UpgradeId.Milky, "달맞이", "은하수", BudKind.과제, 7, 1, 30000, -915, 1545, "손님을 30번 맞히면 열림. 은하수가 뜨고 손님 둘이 함께 온다", UpgradeId.CatchStar),
            Bud(UpgradeId.Photo, "나루 장터", "사진사", BudKind.규칙, 5, 1, 5500, -1590, 600, "30초마다 사진을 찍는다. 그 순간 떠 있는 꽃 수만큼 금화를 번다", UpgradeId.Market),
            Bud(UpgradeId.CheerTeam, "나루 장터", "응원단", BudKind.규칙, 5, 1, 5500, -1590, 755, "5연쇄마다 3초 동안 관객 소비 2배", UpgradeId.Market),
            Bud(UpgradeId.Snacks, "나루 장터", "야식 수레", BudKind.성장, 5, 10, 5500, -1775, 620, "손님 한 명당 초당 +0.04금", UpgradeId.Photo),
            Bud(UpgradeId.Family, "나루 장터", "가족석", BudKind.갈림, 6, 1, 13000, -1775, 775, "좌석 +50%", UpgradeId.Snacks),
            Bud(UpgradeId.Couple, "나루 장터", "연인석", BudKind.갈림, 6, 1, 13000, -1960, 640, "좌석 -25%, 한 명당 소비 2배", UpgradeId.Snacks),
            Bud(UpgradeId.Balcony, "나루 장터", "입석", BudKind.성장, 7, 5, 30000, -1960, 795, "단계마다 좌석 +20%", UpgradeId.CheerTeam),
            Bud(UpgradeId.Word, "나루 장터", "입소문", BudKind.규칙, 7, 1, 30000, -2145, 660, "처음 보여 주는 모양마다 10초 동안 대기 손님도 돈을 쓴다. 최대 좌석 수만큼", UpgradeId.Balcony),
            Bud(UpgradeId.Request, "나루 장터", "신청곡", BudKind.규칙, 7, 1, 30000, -2145, 815, "관객이 연출 하나를 신청한다. 90초 안에 쏘면 1분치 수입", UpgradeId.Word),
            Bud(UpgradeId.RoundSong, "풍물", "돌림노래", BudKind.갈림, 7, 1, 30000, 1250, 730, "네 줄이 같은 모양을 옆으로 차례차례 이어 쏜다", UpgradeId.AutoLauncher),
            Bud(UpgradeId.Unison, "풍물", "한목소리", BudKind.갈림, 7, 1, 30000, 1250, 885, "네 줄이 여덟 박마다 동시에 쏴 한 연쇄로 묶인다", UpgradeId.AutoLauncher),
            Bud(UpgradeId.Baton, "풍물", "지휘봉", BudKind.규칙, 7, 1, 30000, 1435, 750, "자동 발사대가 마지막으로 직접 쏜 자리를 따라간다", UpgradeId.AutoLauncher),
            Bud(UpgradeId.FourColors, "풍물", "화음", BudKind.성장, 7, 5, 30000, 1435, 905, "네 줄의 색이 모두 다르면 자동 환호 +8%", UpgradeId.Baton),
            Bud(UpgradeId.ChorusFast, "풍물", "후렴", BudKind.규칙, 8, 1, 65000, 1620, 770, "직접 6연쇄를 만들면 5초 동안 자동 발사가 두 배 빨라진다", UpgradeId.FourColors),
            Bud(UpgradeId.Soloist, "풍물", "독주자", BudKind.규칙, 8, 1, 65000, 1620, 925, "한 줄은 선택하지 않은 다른 주력으로 쏜다", UpgradeId.Baton),
            Bud(UpgradeId.Rest, "풍물", "쉼표", BudKind.규칙, 8, 1, 65000, 1805, 790, "하늘이 2초 동안 비면 다음 자동 발사가 3배 강해진다", UpgradeId.Soloist),
            Bud(UpgradeId.Orchestra, "풍물", "대합주", BudKind.과제, 8, 1, 65000, 1805, 945, "자동 발사대 25대를 모으면 열림. 60초마다 8초 합동 공연", UpgradeId.Rest),
            Bud(UpgradeId.Wish, "두 아이", "아이의 소원", BudKind.규칙, 2, 1, 125, 1300, 255, "45초마다 아이가 하늘 한 곳을 가리킨다. 그곳에 꽃을 피우면 20초치 수입", UpgradeId.Petals),
            Bud(UpgradeId.Little, "두 아이", "작은 불꽃", BudKind.규칙, 2, 1, 125, 1300, 410, "다섯 번 쏠 때마다 아이들이 작은 불꽃을 쏘아 연쇄를 이어 준다", UpgradeId.Petals),
            Bud(UpgradeId.Diary, "두 아이", "그림일기", BudKind.규칙, 2, 1, 125, 1485, 275, "연쇄 기록을 넘으면 아이가 그린 모양으로 마지막 꽃이 한 번 더 핀다", UpgradeId.Little),
            Bud(UpgradeId.Friend, "두 아이", "새 친구", BudKind.과제, 2, 1, 125, 1485, 430, "소원을 다섯 번 들어주면 열림. 소원이 한 번에 두 개씩 나온다", UpgradeId.Wish),
            Bud(UpgradeId.Lantern, "유등 강", "유등", BudKind.규칙, 3, 1, 650, -1560, 170, "낮게 핀 꽃이 등불을 남긴다. 열 개가 모이면 떠올라 하늘의 꽃을 잇는다", UpgradeId.Mat),
            Bud(UpgradeId.Wave, "유등 강", "잔물결", BudKind.규칙, 3, 1, 650, -1560, 325, "꽃이 수면에 비치면 물결이 퍼지고, 닿은 등불을 다시 켠다", UpgradeId.Lantern),
            Bud(UpgradeId.Ferry, "유등 강", "나룻배", BudKind.규칙, 5, 1, 5500, -1745, 190, "강을 오가는 배가 불꽃을 쏜다. 쏘는 위치가 계속 달라진다", UpgradeId.Lantern),
            Bud(UpgradeId.Fish, "유등 강", "물고기 떼", BudKind.규칙, 5, 1, 5500, -1745, 345, "밝은 꽃을 보고 물고기가 뛰어오른다. 물보라가 옆 꽃까지 이어 준다", UpgradeId.Wave),
            Bud(UpgradeId.Fog, "유등 강", "물안개", BudKind.규칙, 7, 1, 30000, -1930, 210, "수면 가까운 꽃빛이 안개에 오래 남아 다음 꽃을 기다려 준다", UpgradeId.Ferry),
            Bud(UpgradeId.Parade, "유등 강", "유등 행렬", BudKind.과제, 7, 1, 30000, -1930, 365, "유등 100개를 띄우면 열림. 등불이 줄지어 흐르며 자동 발사대를 하나씩 깨운다", UpgradeId.Fog),
            Bud(UpgradeId.HeartArt, "모양 특기", "하트", BudKind.규칙, 4, 1, 1800, -780, 1730, "터진 뒤 5초 동안 관객 소비 2배", UpgradeId.Petals),
            Bud(UpgradeId.StarArt, "모양 특기", "별", BudKind.규칙, 4, 1, 1800, -780, 1885, "다섯 끝에 불씨가 남아 다음 꽃의 시작점이 된다", UpgradeId.Petals),
            Bud(UpgradeId.CrossArt, "모양 특기", "크로셋", BudKind.규칙, 6, 1, 13000, -595, 1750, "네 갈래 끝이 각각 가장 가까운 꽃과 이어진다", UpgradeId.Petals),
            Bud(UpgradeId.JellyArt, "모양 특기", "해파리", BudKind.규칙, 6, 1, 13000, -595, 1905, "촉수가 내려오는 동안 연쇄가 끊기지 않는다", UpgradeId.Petals),
            Bud(UpgradeId.ButterflyArt, "모양 특기", "나비", BudKind.규칙, 9, 1, 260000, -410, 1770, "핀 뒤 3초 동안 날아가 멀리 있는 꽃과 이어진다", UpgradeId.Petals),
            Bud(UpgradeId.GalaxyArt, "모양 특기", "은하", BudKind.규칙, 9, 1, 260000, -410, 1925, "주변 꽃을 끌어당겨 한 연쇄로 모은다", UpgradeId.Petals),
            Bud(UpgradeId.StrobeArt, "모양 특기", "점멸", BudKind.규칙, 9, 1, 260000, -225, 1790, "세 번 깜빡이고, 그때마다 연결 시간이 새로 시작된다", UpgradeId.Petals),
            Bud(UpgradeId.SmileArt, "모양 특기", "웃는 얼굴", BudKind.규칙, 10, 1, 720000, -225, 1945, "다음 소원과 신청곡이 바로 나온다", UpgradeId.Petals),
            Bud(UpgradeId.AtomArt, "모양 특기", "원자", BudKind.규칙, 10, 1, 720000, -40, 1810, "궤도에 닿은 자동 꽃을 직접 쏜 꽃으로 친다", UpgradeId.Petals),
            Bud(UpgradeId.CometArt, "모양 특기", "혜성", BudKind.규칙, 10, 1, 720000, -40, 1965, "꼬리가 지나간 길의 꽃을 모두 잇는다", UpgradeId.Petals),
            Bud(UpgradeId.PaintCloud, "매듭", "물든 구름", BudKind.융합, 7, 1, 30000, -1150, 2515, "두 색으로 물든 구름은 삼원색 조건을 바로 채운다", UpgradeId.Cloud, UpgradeId.Mirror),
            Bud(UpgradeId.BeatPay, "매듭", "박수 박자", BudKind.융합, 7, 1, 30000, -1150, 2670, "정박마다 관객 수입 0.5초치", UpgradeId.Beat, UpgradeId.CheerTeam),
            Bud(UpgradeId.PhotoColors, "매듭", "색 사진", BudKind.융합, 8, 1, 65000, -965, 2535, "사진 금화에 떠 있는 색의 수를 곱한다", UpgradeId.Photo, UpgradeId.Trinity),
            Bud(UpgradeId.TrailSong, "매듭", "유성 합주", BudKind.융합, 8, 1, 65000, -965, 2690, "유성이 지나가면 네 줄이 그 길을 따라 쏜다", UpgradeId.Meteor, UpgradeId.Baton),
            Bud(UpgradeId.LunarShot, "매듭", "달빛 탄", BudKind.융합, 8, 1, 65000, -780, 2555, "달 앞에서 큰 탄이 터지면 하늘의 모든 꽃을 한 번 잇는다", UpgradeId.FullMoon, UpgradeId.Big),
            Bud(UpgradeId.Encore, "매듭", "앙코르", BudKind.융합, 8, 1, 65000, -780, 2710, "신청에 성공한 모양을 자동 발사대가 세 번 따라 쏜다", UpgradeId.Request, UpgradeId.ChorusFast),
            Bud(UpgradeId.Cascade, "매듭", "토성 폭포", BudKind.융합, 9, 1, 260000, -595, 2575, "고리가 풀리며 빛줄기로 쏟아진다. 궤도와 폭포 효과를 함께 받는다", UpgradeId.Helix, UpgradeId.Crossing),
            Bud(UpgradeId.FlowerRain, "매듭", "꽃비", BudKind.융합, 9, 1, 260000, -595, 2730, "떨어지는 빛 끝마다 꽃이 핀다. 폭포와 화원 효과를 함께 받는다", UpgradeId.Crossing, UpgradeId.Peony),
            Bud(UpgradeId.Field, "매듭", "별꽃밭", BudKind.융합, 10, 1, 720000, -410, 2595, "꽃잎이 별자리로 이어진다. 화원과 궤도 효과를 함께 받는다", UpgradeId.Peony, UpgradeId.Helix),
            Bud(UpgradeId.WaterChoir, "매듭", "물 위 합창", BudKind.융합, 10, 1, 720000, -410, 2750, "대합주 동안 수면에 비친 꽃도 점수를 낸다", UpgradeId.Ripple, UpgradeId.Orchestra),
            Bud(UpgradeId.WishLamp, "이음매", "소원 유등", BudKind.융합, 9, 1, 260000, 850, 1770, "아이의 소원 + 유등. 이룬 소원만큼 등불이 함께 떠오른다", UpgradeId.Wish, UpgradeId.Lantern),
            Bud(UpgradeId.BoatHeart, "이음매", "배 위의 고백", BudKind.융합, 9, 1, 260000, 850, 1925, "하트 + 나룻배. 배가 지나간 자리에 하트가 차례로 핀다", UpgradeId.HeartArt, UpgradeId.Ferry),
            Bud(UpgradeId.ButterflySong, "이음매", "나비 합주", BudKind.융합, 10, 1, 720000, 1035, 1790, "나비 + 지휘봉. 네 발사 줄이 나비를 따라 쏜다", UpgradeId.ButterflyArt, UpgradeId.Baton),
            Bud(UpgradeId.CloudGalaxy, "이음매", "구름 은하", BudKind.융합, 10, 1, 720000, 1035, 1945, "은하 + 뭉게구름. 구름이 은하 팔을 따라 하늘 전체로 퍼진다", UpgradeId.GalaxyArt, UpgradeId.Cloud),
            Bud(UpgradeId.OneBloom, "병풍", "한 송이의 밤", BudKind.병풍, 9, 1, 260000, 1450, 1290, "자동 발사대의 힘을 모두 직접 쏜 꽃에 싣는다 / 자동 발사대가 쉰다", UpgradeId.Orchestra),
            Bud(UpgradeId.HandsOff, "병풍", "손을 놓은 밤", BudKind.병풍, 9, 1, 260000, 1450, 1445, "자동 발사대마다 갈림 효과를 둘 다 받는다 / 직접 쏘면 10초 동안 꺼진다", UpgradeId.Orchestra),
            Bud(UpgradeId.MonoFilm, "병풍", "흑백 영화", BudKind.병풍, 9, 1, 260000, 1635, 1310, "연쇄 최고 배율 2배 / 색 보너스가 사라지고 하늘이 흑백이 된다", UpgradeId.Still),
            Bud(UpgradeId.Rich, "병풍", "황금 관객", BudKind.병풍, 9, 1, 260000, 1635, 1465, "관객 수입 3배 / 모든 환호 -30%", UpgradeId.Snacks),
            Bud(UpgradeId.CrowdBurst, "병풍", "천 송이", BudKind.병풍, 10, 1, 720000, 1820, 1330, "한 번에 두 배로 쏜다 / 꽃 크기와 한 발 점수가 60%로 준다", UpgradeId.Trinity),
            Bud(UpgradeId.SlowSky, "병풍", "느린 하늘", BudKind.병풍, 10, 1, 720000, 1820, 1485, "연결 시간 3배, 꽃이 오래 머문다 / 발사 간격이 두 배로 늘어난다", UpgradeId.High),
            Bud(UpgradeId.Seed, "하늘 수놓기", "별 심기", BudKind.규칙, 2, 1, 125, 300, 2100, "직접 쏜 꽃이 진 자리에 별이 하나씩 남는다. 별 세 개에 닿은 꽃은 연쇄가 1 늘어난다", UpgradeId.Petals),
            Bud(UpgradeId.Link, "하늘 수놓기", "별 잇기", BudKind.규칙, 3, 1, 650, 300, 2255, "심은 별을 선으로 이어 나만의 그림을 만든다. 선에 닿은 꽃끼리 이어진다", UpgradeId.Seed),
            Bud(UpgradeId.MoonPin, "하늘 수놓기", "달 걸기", BudKind.규칙, 4, 1, 1800, 485, 2120, "달의 자리와 모양을 고른다. 초승달에 걸린 꽃은 오래 머문다", UpgradeId.Seed),
            Bud(UpgradeId.Kite, "하늘 수놓기", "연 날리기", BudKind.규칙, 5, 1, 5500, 485, 2275, "긴 꼬리를 단 연이 난다. 꼬리에 스친 꽃을 이어 준다", UpgradeId.Link),
            Bud(UpgradeId.Strand, "하늘 수놓기", "등불 줄", BudKind.규칙, 5, 1, 5500, 670, 2140, "하늘에 등불 줄을 건다. 꽃이 스칠 때마다 켜지고, 다 켜지면 관객이 돈을 더 쓴다", UpgradeId.MoonPin),
            Bud(UpgradeId.CurtainLight, "하늘 수놓기", "빛 커튼", BudKind.규칙, 6, 1, 13000, 670, 2295, "물결치는 빛을 드리운다. 지나간 불꽃의 색이 커튼 색으로 바뀐다", UpgradeId.Kite),
            Bud(UpgradeId.WishBalloon, "하늘 수놓기", "풍등", BudKind.규칙, 7, 1, 30000, 855, 2160, "관객의 소원을 담아 천천히 떠오른다. 가까이에서 꽃이 피면 특별 수입을 준다", UpgradeId.Strand),
            Bud(UpgradeId.Crane, "하늘 수놓기", "종이학 떼", BudKind.규칙, 8, 1, 65000, 855, 2315, "꽃이 피면 날아올라 다른 자리로 불씨를 옮긴다", UpgradeId.CurtainLight),
            Bud(UpgradeId.Dusk, "하늘 수놓기", "하늘 물감", BudKind.규칙, 9, 1, 260000, 1040, 2180, "노을, 깊은 밤, 새벽 중 하늘빛을 고른다. 점수에는 영향이 없다", UpgradeId.Crane),
            Bud(UpgradeId.MySky, "하늘 수놓기", "나만의 하늘", BudKind.과제, 10, 1, 720000, 1040, 2335, "장식 다섯 개를 모두 놓으면 열림. 피날레에서 꾸민 장식이 차례로 불꽃이 되어 터진다", UpgradeId.Dusk),
            Bud(UpgradeId.Sparkler, "손불꽃놀이", "스파클러", BudKind.규칙, 3, 1, 650, 1710, 145, "커서를 움직이면 빛의 선이 남고, 다음 꽃이 그 선을 따라 퍼진다", UpgradeId.Wish),
            Bud(UpgradeId.Geyser, "손불꽃놀이", "분수 폭죽", BudKind.규칙, 4, 1, 1800, 1710, 300, "부두 양쪽에서 불꽃 분수가 솟아 낮은 꽃과 이어진다", UpgradeId.Sparkler),
            Bud(UpgradeId.Spinner, "손불꽃놀이", "팽이 불꽃", BudKind.규칙, 5, 1, 5500, 1895, 165, "부두를 돌며 지나간 자리의 관객을 일으켜 세운다. 일어난 관객은 돈을 더 쓴다", UpgradeId.Sparkler),
            Bud(UpgradeId.Crackers, "손불꽃놀이", "여섯 방 딱총", BudKind.규칙, 6, 1, 13000, 1895, 320, "10초마다 작은 불꽃 여섯 발이 일정한 박자로 올라간다", UpgradeId.Geyser),
            Bud(UpgradeId.FireLoop, "손불꽃놀이", "쥐불놀이", BudKind.규칙, 7, 1, 30000, 2080, 185, "커서로 원을 그리면 불 고리가 생기고, 안의 꽃이 모두 이어진다", UpgradeId.Spinner),
            Bud(UpgradeId.Relight, "손불꽃놀이", "마지막 한 줄기", BudKind.규칙, 8, 1, 65000, 2080, 340, "연쇄가 끊긴 뒤 스파클러 하나가 남아 한 번 되살릴 수 있다", UpgradeId.FireLoop),
            Bud(UpgradeId.Rope, "낙화놀이", "낙화 줄", BudKind.규칙, 3, 1, 650, -2300, 130, "강 위에 줄이 걸린다. 낮은 꽃이 닿으면 불씨가 비처럼 흘러내린다", UpgradeId.Lantern),
            Bud(UpgradeId.Spread, "낙화놀이", "옮겨붙기", BudKind.규칙, 4, 1, 1800, -2300, 285, "타는 줄 가까이에 꽃을 피우면 옆줄로 불이 번진다", UpgradeId.Rope),
            Bud(UpgradeId.EmberRain, "낙화놀이", "불씨 비", BudKind.규칙, 5, 1, 5500, -2485, 150, "떨어진 불씨가 강 위의 유등을 켠다", UpgradeId.Rope),
            Bud(UpgradeId.Drift, "낙화놀이", "바람 타기", BudKind.규칙, 6, 1, 13000, -2485, 305, "바람이 불씨를 실어 날라 반대편 줄에도 불을 붙인다", UpgradeId.Spread),
            Bud(UpgradeId.Raft, "낙화놀이", "줄 실은 뗏목", BudKind.규칙, 7, 1, 30000, -2670, 170, "타는 줄이 강을 따라 움직인다", UpgradeId.EmberRain),
            Bud(UpgradeId.AllRopes, "낙화놀이", "줄불 완성", BudKind.과제, 8, 1, 65000, -2670, 325, "모든 줄을 동시에 태우면 열림. 강 전체가 하나의 연쇄가 된다", UpgradeId.Raft),
            Bud(UpgradeId.LineArt, "이음", "빛으로 그린 장식", BudKind.융합, 6, 1, 13000, 1500, 1840, "커서로 그린 빛의 선이 하늘 장식으로 남는다", UpgradeId.Sparkler, UpgradeId.Link),
            Bud(UpgradeId.SkyRope, "이음", "하늘 낙화", BudKind.융합, 6, 1, 13000, 1500, 1995, "하늘의 등불 줄에서도 불씨가 쏟아져 강 위의 줄에 불을 붙인다", UpgradeId.Rope, UpgradeId.Strand),
            Bud(UpgradeId.TwoTone, "화약 장인", "별 빚기", BudKind.규칙, 3, 1, 650, 2050, 1370, "큰 탄에 색 두 개를 넣어 터지는 동안 색이 바뀐다", UpgradeId.Big),
            Bud(UpgradeId.Fuse, "화약 장인", "긴 심지", BudKind.규칙, 4, 1, 1800, 2050, 1525, "오른쪽 버튼을 놓는 순간 큰 탄이 핀다. 피는 때를 직접 정한다", UpgradeId.TwoTone),
            Bud(UpgradeId.ShellPair, "화약 장인", "이중 껍질", BudKind.규칙, 5, 1, 5500, 2235, 1390, "큰 탄이 진 자리에서 다른 모양이 한 번 더 핀다", UpgradeId.TwoTone),
            Bud(UpgradeId.FiveRounds, "화약 장인", "다섯 방", BudKind.규칙, 6, 1, 13000, 2235, 1545, "큰 탄이 다섯 번 나뉘어 터지고, 한 번마다 연쇄가 오른다", UpgradeId.ShellPair),
            Bud(UpgradeId.Dud, "화약 장인", "불발탄", BudKind.규칙, 7, 1, 30000, 2420, 1410, "가끔 터지지 않고 강에 떨어진다. 근처에서 꽃을 피우면 두 배 크기로 솟는다", UpgradeId.Fuse),
            Bud(UpgradeId.Horizon, "화약 장인", "하늘을 덮는 탄", BudKind.규칙, 8, 1, 65000, 2420, 1565, "1분 동안 모아 하늘 절반을 채우는 한 발을 쏜다", UpgradeId.FiveRounds),
            Bud(UpgradeId.Whistle, "소리 불꽃", "휘파람탄", BudKind.규칙, 3, 1, 650, 1980, 730, "올라가는 소리가 끝나는 순간에 맞춰 쏘면 정박이 된다", UpgradeId.Beat),
            Bud(UpgradeId.Thunder, "소리 불꽃", "천둥탄", BudKind.규칙, 4, 1, 1800, 1980, 885, "큰 소리에 하늘의 꽃들이 한 번 더 빛난다", UpgradeId.Whistle),
            Bud(UpgradeId.Clack, "소리 불꽃", "딱딱이", BudKind.규칙, 5, 1, 5500, 2165, 750, "타닥타닥 다섯 번 터지며 따라 쏠 박자를 만든다", UpgradeId.Whistle),
            Bud(UpgradeId.EchoHill, "소리 불꽃", "산울림", BudKind.규칙, 6, 1, 13000, 2165, 905, "2초 뒤 산 너머에서 같은 모양의 작은 꽃이 핀다", UpgradeId.Thunder),
            Bud(UpgradeId.Drum, "소리 불꽃", "북장단", BudKind.규칙, 7, 1, 30000, 2350, 770, "정박을 여덟 번 맞추면 모든 발사대가 한꺼번에 쏜다", UpgradeId.Clack),
            Bud(UpgradeId.Sing, "소리 불꽃", "떼창", BudKind.규칙, 8, 1, 65000, 2350, 925, "관객이 박자를 따라 부르는 동안 한 번 틀려도 연쇄가 이어진다", UpgradeId.Drum),
            Bud(UpgradeId.SmokeInk, "봄 안개", "물드는 연기", BudKind.규칙, 3, 1, 650, -2300, 1190, "꽃이 진 자리에 연기가 남고, 다음 꽃의 색이 비쳐 두 색으로 친다", UpgradeId.Sakura),
            Bud(UpgradeId.HaloMist, "봄 안개", "연기 고리", BudKind.규칙, 4, 1, 1800, -2300, 1345, "떠다니는 고리 안으로 쏘면 꽃이 고리 모양으로 커진다", UpgradeId.SmokeInk),
            Bud(UpgradeId.PathMist, "봄 안개", "연기 길", BudKind.규칙, 5, 1, 5500, -2485, 1210, "연기가 닿아 있는 두 꽃은 멀어도 이어진다", UpgradeId.SmokeInk),
            Bud(UpgradeId.ColorSmoke, "봄 안개", "색 연막", BudKind.규칙, 6, 1, 13000, -2485, 1365, "큰 탄이 색 연기를 깔고, 안에서 핀 꽃은 그 색이 된다", UpgradeId.HaloMist),
            Bud(UpgradeId.Shade, "봄 안개", "그림자 꽃", BudKind.규칙, 7, 1, 30000, -2670, 1230, "연기가 짙을 때 쏘면 뒤쪽 연기에 큰 그림자 꽃이 하나 더 핀다", UpgradeId.PathMist),
            Bud(UpgradeId.ClearAir, "봄 안개", "걷히는 하늘", BudKind.규칙, 8, 1, 65000, -2670, 1385, "연기가 걷히는 순간 가려졌던 꽃이 모두 다시 빛난다", UpgradeId.Shade),
            Bud(UpgradeId.PetalRain, "봄날씨", "벚꽃비", BudKind.규칙, 3, 1, 650, -1500, 1790, "떨어지는 꽃잎과 겹쳐 터지면 환호 2배. 벚꽃 호수의 판정을 쓴다", UpgradeId.Meteor),
            Bud(UpgradeId.Shower, "봄날씨", "봄비", BudKind.규칙, 4, 1, 1800, -1500, 1945, "비가 꽃불을 아래로 길게 늘여 낮은 꽃불과 잇는다", UpgradeId.PetalRain),
            Bud(UpgradeId.Gust, "봄날씨", "꽃샘바람", BudKind.규칙, 5, 1, 5500, -1685, 1810, "진 꽃불의 불씨가 꽃잎처럼 날아 다른 자리에서 다시 핀다", UpgradeId.PetalRain),
            Bud(UpgradeId.Snow, "봄날씨", "봄눈", BudKind.규칙, 6, 1, 13000, -1685, 1965, "늦은 눈송이가 빛을 품어 꽃불이 오래 남는다", UpgradeId.Shower),
            Bud(UpgradeId.MoonRing, "봄날씨", "달무리", BudKind.규칙, 7, 1, 30000, -1870, 1830, "달 둘레의 고리 안에서 핀 꽃불이 모두 이어진다", UpgradeId.Gust),
            Bud(UpgradeId.Fan, "봄날씨", "날씨 부채", BudKind.규칙, 8, 1, 65000, -1870, 1985, "F로 부채를 부쳐 다음 날씨를 고르고, 지난 날씨의 효과 하나를 남긴다", UpgradeId.MoonRing),
            Bud(UpgradeId.Sketch, "하늘 글씨", "이어 그리기", BudKind.규칙, 3, 1, 650, -2300, 710, "직접 쏜 다섯 꽃을 순서대로 이으면 그 모양의 큰 불꽃이 한 번 더 터진다", UpgradeId.Sakura),
            Bud(UpgradeId.Letter, "하늘 글씨", "첫 글자", BudKind.규칙, 4, 1, 1800, -2300, 865, "자동 발사대가 점을 찍어 글자를 쓴다", UpgradeId.Sketch),
            Bud(UpgradeId.Countdown, "하늘 글씨", "카운트다운", BudKind.규칙, 5, 1, 5500, -2485, 730, "3, 2, 1에 맞춰 쏘면 마지막에 큰 꽃이 터진다", UpgradeId.Sketch),
            Bud(UpgradeId.NameArt, "하늘 글씨", "이름 쓰기", BudKind.규칙, 6, 1, 13000, -2485, 885, "플레이어가 정한 이름이 하늘에 뜨고, 획마다 연쇄가 이어진다", UpgradeId.Letter),
            Bud(UpgradeId.Reply, "하늘 글씨", "관객의 답장", BudKind.규칙, 7, 1, 30000, -2670, 750, "관객이 낱말을 보내고, 완성하면 신청곡 보상을 받는다", UpgradeId.Countdown),
            Bud(UpgradeId.TitleArt, "하늘 글씨", "축제의 이름", BudKind.과제, 8, 1, 65000, -2670, 905, "글자를 열 번 완성하면 열림. 피날레 마지막에 내 축제 이름이 뜬다", UpgradeId.Reply),
            Bud(UpgradeId.Rival, "건넛마을 겨루기", "강 건너 도전장", BudKind.규칙, 3, 1, 650, -1600, 2190, "경쟁 팀이 불꽃을 쏜다. 더 긴 연쇄로 답하면 손님을 데려온다", UpgradeId.Photo),
            Bud(UpgradeId.Topic, "건넛마을 겨루기", "오늘의 주제", BudKind.규칙, 4, 1, 1800, -1600, 2345, "색이나 모양 주제가 나오고, 맞춰 쏘면 심사 점수를 얻는다", UpgradeId.Rival),
            Bud(UpgradeId.Jury, "건넛마을 겨루기", "까다로운 심사", BudKind.규칙, 5, 1, 5500, -1785, 2210, "같은 모양을 반복하지 않는 동안 심사 점수가 쌓인다", UpgradeId.Rival),
            Bud(UpgradeId.Borrow, "건넛마을 겨루기", "기술 빌리기", BudKind.규칙, 6, 1, 13000, -1785, 2365, "이기면 붙이지 않은 가지의 칸 하나를 이번 축제 동안 쓴다", UpgradeId.Topic),
            Bud(UpgradeId.Match, "건넛마을 겨루기", "맞불", BudKind.규칙, 7, 1, 30000, -1970, 2230, "경쟁 팀의 꽃 옆에 쏘면 두 꽃이 하나로 합쳐진다", UpgradeId.Jury),
            Bud(UpgradeId.Team, "건넛마을 겨루기", "합동 무대", BudKind.과제, 8, 1, 0, -1970, 2385, "다섯 번 이기면 열림. 경쟁 팀이 발사대 한 줄이 되어 함께 쏜다", UpgradeId.Borrow),
        };

        static UpgradeDefs()
        {
            // Release each cluster over a reputation band. Recipes always require both ingredients.
            void Spread(params UpgradeId[] group)
            {
                for(int k=0;k<group.Length;k++)Get(group[k]).Percent=(k+1)*100/(group.Length+1);
            }
            Spread(UpgradeId.Little,UpgradeId.Diary);
            Spread(UpgradeId.Beat,UpgradeId.Link,UpgradeId.Wave);
            Spread(UpgradeId.StarArt,UpgradeId.Mirror,UpgradeId.MoonPin,UpgradeId.HeartArt);
            Spread(UpgradeId.FullMoon,UpgradeId.Photo,UpgradeId.Ferry,UpgradeId.CheerTeam,UpgradeId.Kite,UpgradeId.Strand,UpgradeId.Fish);
            Spread(UpgradeId.Refund,UpgradeId.Cloud,UpgradeId.Aurora,UpgradeId.CurtainLight);
            Get(UpgradeId.LineArt).Percent=29;
            Get(UpgradeId.SkyRope).Percent=68;
            Get(UpgradeId.Crackers).Percent=52;
            Spread(UpgradeId.Baton,UpgradeId.Fog,UpgradeId.Word,UpgradeId.BeatPay,UpgradeId.PaintCloud,UpgradeId.Request,UpgradeId.WishBalloon);
            Spread(UpgradeId.ChorusFast,UpgradeId.PhotoColors,UpgradeId.Soloist,UpgradeId.TrailSong,UpgradeId.Crane,UpgradeId.LunarShot,UpgradeId.Encore,UpgradeId.Rest);
            Spread(UpgradeId.ButterflyArt,UpgradeId.Cascade,UpgradeId.MonoFilm,UpgradeId.GalaxyArt,UpgradeId.WishLamp,UpgradeId.StrobeArt,UpgradeId.FlowerRain,UpgradeId.Rich,UpgradeId.Dusk,UpgradeId.BoatHeart);
            Spread(UpgradeId.SmileArt,UpgradeId.WaterChoir,UpgradeId.AtomArt,UpgradeId.Field,UpgradeId.ButterflySong,UpgradeId.CrowdBurst,UpgradeId.CometArt,UpgradeId.CloudGalaxy,UpgradeId.SlowSky);
            Cap(UpgradeId.Boat, 0, 1, 2);
            Cap(UpgradeId.Radius, 2, .75);
            Cap(UpgradeId.Value, 3, 3);
            Cap(UpgradeId.Ignite, 2, 1);
            Get(UpgradeId.Split).UnlockNight = 4;
            Get(UpgradeId.Crown).UnlockNight = 8;
        }

        public static UpgradeDef Get(UpgradeId id) => All[(int)id];

        static void Cap(UpgradeId id, int first, double perNight, int unlockNight = 1)
        {
            var d = All[(int)id];
            d.CapBase = first;
            d.CapPerNight = perNight;
            d.UnlockNight = unlockNight;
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

        public static double BaseValue(int[] lv)
        {
            int points = 10;
            foreach (var d in UpgradeDefs.All) points += d.Applause * L(lv, d.Id);
            return points * Math.Pow(1.18, L(lv, UpgradeId.Value));
        }

        public static int Rays(int[] lv) => L(lv, UpgradeId.Halo) > 0 ? 12 :
            L(lv, UpgradeId.Six) > 0 ? 6 : L(lv, UpgradeId.Petals) > 0 ? 3 : 1;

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
        // 모양 진화: 불꽃 갈래에 쓴 단계 합계가 기준을 넘을 때마다 꽃의 형태가 바뀐다 (최대 합계 19)
        public static readonly int[] FormAt = { 0, 5, 8, 11, 14, 17, 19 };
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
            L(lv, UpgradeId.Six) + L(lv, UpgradeId.Halo) + L(lv, UpgradeId.Tip) + L(lv, UpgradeId.LongTrail) + L(lv, UpgradeId.Willow)
            + L(lv, UpgradeId.Petals) + L(lv, UpgradeId.Radius) + L(lv, UpgradeId.Trail)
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
            "금빛 잎줄기 아래로 쏟아지는 꽃불 폭포",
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
        // 표시 경계도 실제 지급 판정(부동소수점 오차 보정 포함)을 그대로 사용한다.
        public static long NextDustAt(long cheers, long target)
        {
            int current = Stardust(cheers, target);
            if (target <= 0 || Stardust(long.MaxValue, target) <= current) return 0;
            long lo = Math.Max(0, cheers), hi = long.MaxValue;
            while (hi - lo > 1)
            {
                long mid = lo + (hi - lo) / 2;
                if (Stardust(mid, target) > current) hi = mid;
                else lo = mid;
            }
            return hi;
        }

        /// <summary>별가루 하나마다 모든 환호 +10% (영구, 합연산).</summary>
        public const double DustValue = 0.10;
        public static double PermMult(int cleared, int dust) => Math.Pow(ClearMult, cleared) * (1.0 + DustValue * dust);
    }

    public static class NightDefs
    {
        public static readonly long[] Target = { 0, 1140, 950000, 21500000, 330000000, 4900000000, 38500000000, 285000000000, 1750000000000, 13000000000000, 59400000000000 };
        public static readonly string[] NameKo = { "", "꽃망울 골목", "마을 봄밤", "강변 누각", "달빛 나루", "유등 강", "삼짇날 잔치", "풍물 마당", "팔도 꽃놀이", "궁궐의 밤", "만개한 봄밤" };
        public static long UnlockAt(int rank) => Target[Math.Clamp(rank-1,0,Target.Length-1)];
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
        public const double AutoFactor = 0.5;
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
        public static readonly int[] Milestones = { 2, 5, 10, 25, 40, 60 };

        public static double MilestoneMult(int count) => 1.0;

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
