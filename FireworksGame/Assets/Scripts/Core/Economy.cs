using System;
namespace Fireworks
{
    /// <summary>수입 장부: 환호, 금화, 잔여분, 강화 레벨 (§7, §12).</summary>
    public enum PathStyle { None, Orbit, Rain, Gold }
    public enum Legacy { Engineer, Echo, Patron }

    public sealed partial class Economy
    {
        public PathStyle Style;
        public int[] Gifts = new int[Enum.GetValues(typeof(Legacy)).Length];
        public bool HasLegacy => Gifts[(int)Legacy.Engineer] > 0 || Gifts[(int)Legacy.Echo] > 0 || Gifts[(int)Legacy.Patron] > 0;
        public static PathStyle StyleFor(UpgradeId id) => id == UpgradeId.Halo ? PathStyle.Orbit :
            id == UpgradeId.Willow ? PathStyle.Rain : id == UpgradeId.Glitter ? PathStyle.Gold : PathStyle.None;
        public static string StyleName(PathStyle style) => style == PathStyle.Orbit ? "별의 궤도" :
            style == PathStyle.Rain ? "비단 폭포" : style == PathStyle.Gold ? "황금 화원" : "첫 불씨";
        // Zero rotates through owned shows in the active style. Other values pin a single show.
        public int PinnedShow { get; private set; }
        public bool RestoreShow(int number)
        {
            if (number < 0 || number > UpgradeDefs.ShowNumber(UpgradeId.Bouquet)) return false;
            if (number != 0)
            {
                var id = UpgradeId.Saturn+(number-1);
                if (Level(id)==0 || UpgradeDefs.ShowStyle(id)!=Style) return false;
            }
            PinnedShow = number;
            return true;
        }

        public int ShowFor(int sequence)
        {
            if (Style==PathStyle.None) return 0;
            if (PinnedShow!=0) return PinnedShow;
            int start = ((int)Style-1)*4;
            int count = 0;
            while (count<4 && Level(UpgradeId.Saturn+start+count)>0) count++;
            return count==0 ? 0 : start+1+sequence%count;
        }

        void ChangeStyle(PathStyle style)
        {
            if (style!=Style) PinnedShow=0;
            Style = style;
        }

        public bool Equip(UpgradeId id)
        {
            if (UpgradeDefs.Get(id).Selectable && Level(id)>0) return Choose(id);
            if (UpgradeDefs.IsShow(id) && Level(id)>0)
            {
                ChangeStyle(UpgradeDefs.ShowStyle(id));
                int number = UpgradeDefs.ShowNumber(id);
                PinnedShow = PinnedShow==number ? 0 : number;
                return true;
            }
            var style = StyleFor(id);
            if (style == PathStyle.None || Level(id) == 0) return false;
            ChangeStyle(style);
            return true;
        }
        public long NightCheers;   // 현재 밤의 환호
        public long TotalCheers;   // 런 전체 누적
        public long Gold;
        public long Remainder;     // 금화 소수 잔액 (60틱 × 100단위)
        public readonly int[] Levels = new int[UpgradeDefs.All.Length];
        /// <summary>현재 밤 (단계 상한과 해금에 쓴다).</summary>
        public int Night = 1;
        public bool KeepOldGoal;
        public int ChosenPattern; // zero follows the newest unlocked pattern
        public static readonly string[] PatternNames = { "기본", "초승달", "물수제비", "클로버", "나선 은하", "파도", "눈송이",
            "여덟 꽃잎", "쌍둥이별", "별비", "왕관", "연꽃", "오로라" };
        public int Craft => Level(UpgradeId.Prism)+Level(UpgradeId.CometDust)+Level(UpgradeId.Chorus)+Level(UpgradeId.Craftsmen);
        public int Patterns => Math.Min(12,Craft/12);
        public int Pattern => ChosenPattern > 0 && ChosenPattern <= Patterns ? ChosenPattern : Patterns;
        public bool SelectPattern(int pattern)
        {
            if (pattern < 0 || pattern > Patterns) return false;
            ChosenPattern = pattern;
            return true;
        }
        static readonly long[] OldTargets = { 0,1140,140000,690000,2900000,14000000,56000000,
            190000000,900000000,3300000000,23000000000 };
        public long CarriedGoal;
        // Night is the saved reward cursor. Purchasing follows lifetime applause in this festival,
        // even if a player keeps performing without claiming rewards.
        public int Standing
        {
            get
            {
                int rank = Night;
                while (rank < NightDefs.Target.Length-1 && TotalCheers >= NightDefs.Target[rank]) rank++;
                return rank;
            }
        }
        public long CurrentGoal => KeepOldGoal && Night < OldTargets.Length ? OldTargets[Night] : CarriedGoal;
        public long Target => CurrentGoal > 0 ? CurrentGoal :
            Math.Max(1, NightDefs.Target[Night] - Math.Max(0,TotalCheers-NightCheers));
        public long GoalTotal => CurrentGoal > 0 ? Math.Max(0,TotalCheers-NightCheers)+CurrentGoal : NightDefs.Target[Night];

        // Spread all four workshop tracks across each reputation band.
        public static int Tier(int level)=>level<24?2+level/4:level<30?8:level<36?9:10;
        static int Start(int band)=>band<=8?(band-2)*4:band==9?30:36;
        static int Width(int band)=>band<8?4:band<10?6:8;
        public static long WorkshopGoal(int level, UpgradeId id=UpgradeId.Prism)
        {
            int band=Tier(level);
            long start=NightDefs.Target[band-1],end=NightDefs.Target[band];
            int position=(level-Start(band))*4+(id-UpgradeId.Prism);
            return start+(long)((end-start)*(double)position/(4*Width(band)));
        }
        public int WorkshopCap=>BandCap(UpgradeId.Prism);
        int BandCap(UpgradeId id)
        {
            int rank=Standing;
            if(rank<2)return 0;
            int cap=Start(rank),end=cap+Width(rank);
            while(cap<end && TotalCheers>=WorkshopGoal(cap,id))cap++;
            return cap;
        }
        public int CapOf(UpgradeId id) => UpgradeDefs.IsWorkshop(id) ? BandCap(id) : UpgradeDefs.Get(id).CapAt(Standing);
        /// <summary>끝까지 다 올렸다 (밤이 지나도 더 오르지 않는다).</summary>
        public bool IsFullyMaxed(UpgradeId id) => Levels[(int)id] >= UpgradeDefs.Get(id).Max;

        public int RadiusLevel => Levels[(int)UpgradeId.Radius];
        public int ValueLevel => Levels[(int)UpgradeId.Value];

        public int Level(UpgradeId id) => Levels[(int)id];
        int Seats => Level(UpgradeId.Boat) > 0 ? 25 << Level(UpgradeId.Boat) :
            Level(UpgradeId.Market) > 0 ? 25 : Level(UpgradeId.Mat) > 0 ? 10 : 5;
        public long Demand => TotalCheers < 240 ? 2 + TotalCheers / 30 :
            TotalCheers < 1140 ? 10 + (TotalCheers - 240) / 60 : 25 + (TotalCheers - 1140) / 120;
        public int Guests => (int)Math.Min(Capacity, Demand);
        public long Waiting => Demand - Guests;
        public long UntilGuest => TotalCheers < 240 ? 30 - TotalCheers % 30 :
            TotalCheers < 1140 ? 60 - (TotalCheers - 240) % 60 : 120 - (TotalCheers - 1140) % 120;
        int BaseCents => Level(UpgradeId.Craftsmen)*2 + (Style == PathStyle.Gold ? Level(UpgradeId.GoldStalls)*3 : 0) + (25 + 5 * Gifts[(int)Legacy.Patron] + 5 * Level(UpgradeId.Market)) * (5 + Level(UpgradeId.Gold)) / 5;
        public double Income => TotalCheers == 0 ? 0 : Audience * Cents / 100.0;
        public bool Special => Level(UpgradeId.Glitter) + Level(UpgradeId.Layer2) + Level(UpgradeId.Willow) > 0;
        public UpgradeId? NextSeat()
        {
            if (Guests < Capacity) return null;
            var id = Seats < 10 ? UpgradeId.Mat : Seats < 25 ? UpgradeId.Market : UpgradeId.Boat;
            return IsOpen(id) && !IsMaxed(id) ? id : null;
        }

        // 선택한 연출에서 아직 사지 않은 첫 선행 노드를 찾는다.
        public UpgradeId? NextStep(UpgradeId goal)
        {
            if (Level(goal) > 0) return null;
            var def = UpgradeDefs.Get(goal);
            foreach (var parent in def.Parents)
                if (Level(parent) < def.ParentMin)
                    return Level(parent) == 0 ? NextStep(parent) : parent;
            return IsOpen(goal) ? goal : null;
        }

        public void StepIncome() => AddIncome(1);
        public long EchoIncome() => AddIncome(Rules.TickRate / 4);

        long AddIncome(int ticks)
        {
            if (TotalCheers == 0) return 0;
            const int unit = 100 * Rules.TickRate;
            Remainder += (long)Audience * Cents * ticks;
            long earned = Remainder / unit;
            Gold = Sum(Gold, earned);
            Remainder %= unit;
            return earned;
        }

        public long AddCheers(long cheers, bool tip = false)
        {
            if (cheers <= 0) return 0;
            NightCheers = Sum(NightCheers, cheers);
            TotalCheers = Sum(TotalCheers, cheers);
            if (tip) Gold = Sum(Gold, 2);
            return tip ? 2 : 0;
        }

        /// <summary>이번 밤의 상한에 닿았다.</summary>
        public bool IsMaxed(UpgradeId id) => Levels[(int)id] >= CapOf(id);

        public long NextCost(UpgradeId id)
        {
            // Gifted launchers count towards milestones but not the purchase price.
            int paid = Level(id);
            if (id == UpgradeId.AutoLauncher) paid = Math.Max(0, paid - Gifts[(int)Legacy.Engineer] - (Spring.Has(StarGift.Launcher)?1:0));
            return UpgradeDefs.Get(id).Cost(paid);
        }

        public bool IsOpen(UpgradeId id) => Spring.Visible(id) && Known(id) && (UpgradeDefs.Get(id).Percent==0 || TotalCheers>=UpgradeDefs.Get(id).Milestone) && UpgradeDefs.Get(id).UnlockNight <= Standing && UpgradeDefs.ParentsMet(UpgradeDefs.Get(id), Levels);

        public bool CanBuy(UpgradeId id) => !IsMaxed(id) && IsOpen(id) && Gold >= NextCost(id) && (Spring.progress[(int)id]>=Required(id) || (Spring.Has(StarGift.Key) && !Spring.usedKey));

        /// <summary>원자적 구매. 연타해도 잔액이 음수가 되지 않는다.</summary>
        public bool TryBuy(UpgradeId id)
        {
            if (!CanBuy(id)) return false;
            if(UpgradeDefs.Get(id).Kind==BudKind.과제)
            {
                if(Spring.progress[(int)id]<Required(id))Spring.usedKey=true;
                Spring.Medal(id);
            }
            Gold -= NextCost(id);
            Levels[(int)id]++;
            if (UpgradeDefs.Get(id).Kind==BudKind.갈림) Choose(id);
            else if (UpgradeDefs.IsShow(id)) ChangeStyle(UpgradeDefs.ShowStyle(id));
            else if (UpgradeDefs.IsSpecialty(id)) ChangeStyle(Specialty.Style(id));
            else if (Style == PathStyle.None) Equip(id);
            return true;
        }

        public void GrantFreeLevel(UpgradeId id)
        {
            if (!IsFullyMaxed(id)) Levels[(int)id]++;
        }
    }
}
