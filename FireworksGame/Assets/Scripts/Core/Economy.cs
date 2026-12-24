using System;
namespace Fireworks
{
    /// <summary>수입 장부: 환호, 금화, 잔여분, 강화 레벨 (§7, §12).</summary>
    public sealed class Economy
    {
        public long NightCheers;   // 현재 밤의 환호
        public long TotalCheers;   // 런 전체 누적
        public long Gold;
        public long Remainder;     // 10 미만 잔여 환호 (런 전체 합산)
        public readonly int[] Levels = new int[UpgradeDefs.All.Length];
        /// <summary>현재 밤 (단계 상한과 해금에 쓴다).</summary>
        public int Night = 1;

        public int CapOf(UpgradeId id) => UpgradeDefs.Get(id).CapAt(Night);
        /// <summary>끝까지 다 올렸다 (밤이 지나도 더 오르지 않는다).</summary>
        public bool IsFullyMaxed(UpgradeId id) => Levels[(int)id] >= UpgradeDefs.Get(id).Max;

        public int RadiusLevel => Levels[(int)UpgradeId.Radius];
        public int ValueLevel => Levels[(int)UpgradeId.Value];

        /// <summary>환호를 더하고 얻은 금화 수를 돌려준다. 환호 합계 10마다 금화 1.</summary>
        public long AddCheers(long cheers) => AddCheers(cheers, 1.0);

        /// <summary>금화 주머니: 금화로 바꿀 때만 환호를 부풀린다 (환호 자체는 그대로).</summary>
        public long AddCheers(long cheers, double goldMult)
        {
            if (cheers <= 0) return 0;
            NightCheers += cheers;
            TotalCheers += cheers;
            Remainder += goldMult == 1.0 ? cheers : (long)Math.Floor(cheers * goldMult + 1e-9);
            long g = Remainder / 10;
            Remainder %= 10;
            Gold += g;
            return g;
        }

        /// <summary>이번 밤의 상한에 닿았다.</summary>
        public bool IsMaxed(UpgradeId id) => Levels[(int)id] >= CapOf(id);

        public long NextCost(UpgradeId id) => UpgradeDefs.Get(id).Cost(Levels[(int)id]);

        public bool IsOpen(UpgradeId id) => UpgradeDefs.Get(id).UnlockNight <= Night && UpgradeDefs.ParentsMet(UpgradeDefs.Get(id), Levels);

        public bool CanBuy(UpgradeId id) => !IsMaxed(id) && IsOpen(id) && Gold >= NextCost(id);

        /// <summary>원자적 구매. 연타해도 잔액이 음수가 되지 않는다.</summary>
        public bool TryBuy(UpgradeId id)
        {
            if (!CanBuy(id)) return false;
            Gold -= NextCost(id);
            Levels[(int)id]++;
            return true;
        }

        public void GrantFreeLevel(UpgradeId id)
        {
            if (!IsFullyMaxed(id)) Levels[(int)id]++;
        }
    }
}
