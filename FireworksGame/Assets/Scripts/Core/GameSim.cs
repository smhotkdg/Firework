using System;
using System.Collections.Generic;

namespace Fireworks
{
    /// <summary>발사 순간의 나무 레벨 사본. 비행 중에 산 칸은 다음 발부터 적용된다.</summary>
    public struct ShotSnapshot
    {
        public PathStyle Style, Partner;
        public bool Echo;
        public int[] L;
        /// <summary>이 발이 피울 도감 모양 (없으면 None). 만개 등급이면 두 번째 모양도 함께.</summary>
        public Motif M1, M2;
        /// <summary>발사 순간의 영구 배율(밤 완주·별가루)과 도감 칸 수.</summary>
        public double Perm;
        public int MotifCount;
        public int ComboCount;
        public int Pattern, Show, WeatherMask;
        public int RadiusLevel => L[(int)UpgradeId.Radius];
        public int ValueLevel => L[(int)UpgradeId.Value];
        public int Get(UpgradeId id) => L[(int)id];
    }

    public sealed class PendingShot
    {
        public int Id;
        public ShellType Shell;
        public double U, V;
        public long LaunchTick;
        public long BloomTick;
        public int Track;      // 0 = 수동
        public int LauncherId;
        public bool Manual;
        public ShotSnapshot Snap;
        /// <summary>손으로 쏜 발의 세기: 자동 공연이 커질수록 함께 커진다 (발사 순간 고정).</summary>
        public int Packed=1;
        public float Size=1;
        public bool SpecialColor,Large,Dud,Secondary,OnBeat,Held,Wide;
        public double ManualPower = 1.0;
        /// <summary>연발의 몇 번째 발인지 (0 = 방아쇠를 당긴 첫 발).</summary>
        public int VolleyIndex;
        /// <summary>폭주 중에 쏜 발.</summary>
        public bool Frenzy;
        /// <summary>앞 손 발에서 0.5초 안에 이어 쏜 발 (연사). 연출을 가볍게 한다.</summary>
        public bool Rapid;
        /// <summary>자동 합동 발사: 이 주꽃이 대표하는 발사대 수.</summary>
        public int Weight = 1;
        /// <summary>발사 시점의 자동 수입 배율 (대수 달성 보너스).</summary>
        public double AutoMult = 1;
    }

    public sealed class BloomResult
    {
        public PendingShot Shot;
        public long Cheers;
        public long GoldGained;
        public double Multiplier;  // 실제 득점 배율 (C × D × ...)
        public int ChainN;
        public int ParentId = -1;
        public ShellType ParentShell;
        public bool SameSpot;
        public long ExpireTick;
        public int WindowTicks;
        public bool Jackpot, PetalHit;
    }

    /// <summary>
    /// 공연 시계 + 발사 대기열 + 정산. 렌더링과 무관한 순수 로직이며 60Hz 틱으로만 진행한다 (§12).
    /// </summary>
    /// <summary>밤을 넘길 때의 정산 결과 (보상 화면용).</summary>
    [Serializable]
    public struct NightReward
    {
        public int Night;           // 방금 마친 밤
        public long Cheers, Target;
        public int Dust;            // 새로 얻은 별가루
        public double OldMult, NewMult;
        public bool Final;          // 마지막 밤을 마쳤다
    }

    public sealed partial class GameSim
    {
        public PetalRound Petals;
        public long Tick { get; private set; }
        public readonly Economy Eco = new Economy();
        public readonly ChainJudge Chain = new ChainJudge();

        public int Night { get => Eco.Night; set => Eco.Night = value; }
        public long NightTarget => Eco.Target;
        public bool CyanUnlocked;
        public bool GoalReached;
        public bool FirstCompletionGranted;
        public int ManualPrimaryCount;
        /// <summary>황금 대박 사용 여부 (논리 테스트에서는 끈다).</summary>
        public bool Jackpots = true;
        public int JackpotCount;
        int manualSinceJackpot;
        public double AutoBonus => Eco.Gifts[(int)Legacy.Engineer] > 0 ? 2.0 : 1.0;
        public int AutoCount => Eco.Levels[(int)UpgradeId.AutoLauncher];

        // ---------- 밤 진행과 불꽃 도감 ----------
        public int NightsCleared;
        public int Stardust {get=>Eco.Spring.earned;set=>Eco.Spring.earned=value;}
        public double PermMult => NightRules.PermMult(NightsCleared, Stardust);
        public readonly List<Motif> Motifs = new List<Motif>();
        /// <summary>열린 조합 모양 (재료 두 개를 모두 모으면 생긴다).</summary>
        public readonly List<Motif> Combos = new List<Motif>();
        public int MotifPicks;
        public bool FinalCleared;
        public NightReward FinaleReward;
        public PathStyle FinaleStyle;
        public bool IsFinalNight => Night >= NightDefs.Target.Length - 1;

        public bool HasMotif(Motif m) => Motifs.Contains(m);

        /// <summary>모양을 도감에 넣는다. 이번에 새로 열린 조합 모양을 돌려준다.</summary>
        public List<Motif> AddMotif(Motif m)
        {
            var made = new List<Motif>();
            if (m == Motif.None || Motifs.Contains(m) || MotifDefs.IsCombo(m)) return made;
            Motifs.Add(m);
            Eco.Forms.Add(m);
            MotifPicks++;
            for (int i = 0; i < ComboDefs.Count; i++)
            {
                var c = ComboDefs.Result[i];
                if (Combos.Contains(c) || !Motifs.Contains(ComboDefs.A[i]) || !Motifs.Contains(ComboDefs.B[i])) continue;
                Combos.Add(c);
                made.Add(c);
            }
            return made;
        }

        /// <summary>
        /// 하늘에 실제로 피는 모양 목록: 열린 조합 + 아직 어느 조합에도 쓰이지 않은 모양.
        /// 조합이 열리면 재료 두 모양은 합쳐진 모양으로 바뀌어 핀다.
        /// </summary>
        public List<Motif> ShowList()
        {
            var list = new List<Motif>(Combos);
            foreach (var m in Motifs)
            {
                bool used = false;
                foreach (var c in Combos)
                {
                    int i = ComboDefs.IndexOf(c);
                    if (ComboDefs.A[i] == m || ComboDefs.B[i] == m) { used = true; break; }
                }
                if (!used) list.Add(m);
            }
            return list;
        }

        /// <summary>이 모양을 고르면 완성되는 조합 (없으면 None).</summary>
        public Motif ComboCompletedBy(Motif m)
        {
            foreach (int i in ComboDefs.RecipesWith(m))
                if (!Combos.Contains(ComboDefs.Result[i]) && Motifs.Contains(ComboDefs.Partner(i, m))) return ComboDefs.Result[i];
            return Motif.None;
        }

        /// <summary>아직 없는 모양 중 셋을 결정적으로 뽑는다 (같은 진행이면 같은 후보).</summary>
        public List<Motif> MotifChoices(int count = 3)
        {
            var pool = new List<Motif>();
            for (int i = 1; i <= MotifDefs.Count; i++) if (!Motifs.Contains((Motif)i)) pool.Add((Motif)i);
            var rng = new Random(MotifPicks * 7919 + Night * 131 + 3);
            var res = new List<Motif>();
            // 첫 고르기는 눈에 확 띄는 모양부터 보여 준다
            if (MotifPicks == 0)
                foreach (var m in new[] { Motif.Heart, Motif.Saturn, Motif.Star })
                    if (pool.Remove(m)) res.Add(m);
            while (res.Count < count && pool.Count > 0)
            {
                int k = rng.Next(pool.Count);
                res.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return res;
        }

        /// <summary>
        /// 다음 밤으로: 비행 중인 발을 모두 이번 밤에 정산하고, 완주 배율과 별가루를 더한 뒤 새 밤을 연다.
        /// 금화·강화·자동 발사대·도감은 그대로 남고 환호와 연쇄만 0에서 시작한다 (§5).
        /// </summary>
        public NightReward AdvanceNight()
        {
            if (FinalCleared) return FinaleReward;
            volleyQ.Clear();
            FrenzyUntil = 0;
            Heat = 0;
            SettleAll();
            var r = new NightReward { Night = Night, Cheers = Eco.NightCheers, Target = NightTarget, OldMult = PermMult };
            // A prior performance can already cover the next milestone. Show the
            // cumulative result without awarding dust again for the same applause.
            if (Eco.TotalCheers - Eco.NightCheers >= Eco.GoalTotal)
            {
                r.Cheers = Eco.TotalCheers;
                r.Target = Eco.GoalTotal;
            }
            r.Dust = NightRules.Stardust(Eco.NightCheers, NightTarget);
            if((Night==3 || Night==5 || Night==7) && Eco.Spring.tickets+Eco.Spring.limbs.Count<3)
            {
                Eco.Spring.tickets++;
                if(Night==3)
                {
                    if(Eco.Level(UpgradeId.Petals)==0)Eco.GrantFreeLevel(UpgradeId.Petals);
                    if(Eco.Level(UpgradeId.Mat)==0)Eco.GrantFreeLevel(UpgradeId.Mat);
                }
            }
            NightsCleared++;
            if(IsFinalNight)
            {
                r.Dust+=3;Eco.Spring.festivals++;
                foreach(var d in UpgradeDefs.All)
                    if(Eco.Level(d.Id)>0 && !Eco.Spring.known.Contains(d.Id))Eco.Spring.known.Add(d.Id);
            }
            Eco.Spring.Earn(r.Dust);
            r.NewMult = PermMult;
            if (IsFinalNight)
            {
                FinalCleared = true;
                r.Final = true;
                FinaleReward = r;
                FinaleStyle = Eco.Style;
            }
            else { Night++; Eco.KeepOldGoal = false; Eco.CarriedGoal = 0; }
            Eco.NightCheers = 0;
            GoalReached = false;
            Chain.Clear();
            return r;
        }

        /// <summary>대기 중인 발을 개화 순서대로 즉시 정산한다.</summary>
        public void SettleAll()
        {
            pending.Sort((a, b) =>
            {
                int c = a.BloomTick.CompareTo(b.BloomTick);
                if (c != 0) return c;
                c = a.Track.CompareTo(b.Track);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            var list = new List<PendingShot>(pending);
            pending.Clear();
            foreach (var p in list) ResolveBloom(p);
        }

        /// <summary>이 발이 피울 모양: 손으로 쏜 발은 도감을 차례로 돌고, 자동은 발 ID로 고른다.</summary>
        void ChooseMotifs(ref ShotSnapshot snap, int id, bool manual)
        {
            snap.Perm = PermMult;
            snap.MotifCount = Motifs.Count;
            snap.ComboCount = Combos.Count;
            bool special = snap.Style != PathStyle.None || Eco.HasLegacy;
            if (special && (Skills.Rays(snap.L) == 1 || (manual ? ManualShots : id) % 4 != 3))
            {
                snap.M1 = snap.M2 = Motif.None;
                return;
            }
            var show = ShowList();
            int n = show.Count;
            if (n == 0) { snap.M1 = snap.M2 = Motif.None; return; }
            // The album advances once per special shot, even with an even number of shapes.
            int idx = manual ? (special ? ManualShots / 4 : ManualShots) % n : (int)(((uint)id * 2654435761u) % (uint)n);
            snap.M1 = show[idx];
            snap.M2 = Skills.Form(snap.L) >= 6 && n >= 2 ? show[(idx + 1 + (manual ? 0 : id % Math.Max(1, n - 1))) % n] : Motif.None;
            if (snap.M2 == snap.M1) snap.M2 = Motif.None;
        }

        readonly long[] laneNext = new long[AutoRules.Lanes];
        readonly int[] laneCycle = new int[AutoRules.Lanes];
        readonly bool[] laneActive = new bool[AutoRules.Lanes];
        long autoShotCount;
        // ---------- 손 발사: 탄창 · 연사 · 연발 · 폭주 ----------
        public int Charges = 1;
        long nextChargeTick;
        long nextShotTick;
        public int ManualShots { get; internal set; }
        ShellType lastManualShell = ShellType.Cyan;
        long lastManualLaunchTick = -9999;
        /// <summary>폭주 게이지 (쏜 발 수). HeatMax에 닿으면 폭주.</summary>
        public double Heat;
        public long FrenzyUntil;
        public bool InFrenzy => Tick < FrenzyUntil;
        public float Heat01 => InFrenzy ? (float)(FrenzyUntil - Tick) / Math.Max(1, Skills.FrenzyTicks(Eco.Levels)) : (float)Math.Min(1.0, Heat / Rules.HeatMax);
        public bool FrenzyUnlocked => Eco.Levels[(int)UpgradeId.Frenzy] > 0;
        public int MaxCharges => Skills.MaxCharges(Eco.Levels);
        struct Queued { public long Tick; public ShellType Shell; public double U, V, Power; public int Index; public bool Frenzy; public ShotSnapshot Snap; }
        readonly List<Queued> volleyQ = new List<Queued>();
        public event Action FrenzyStarted;
        int nextShotId = 1;
        readonly List<PendingShot> pending = new List<PendingShot>();
        readonly List<PendingShot> due = new List<PendingShot>();

        public event Action<PendingShot> Launched;
        public event Action<BloomResult> Bloomed;
        public event Action<ShellType> ShellUnlocked;
        public event Action GoalReachedEvent;
        public event Action<string> Notice;
        /// <summary>자동 발사대 대수 이정표 달성 (대수, 새 배율).</summary>
        public event Action<int, double> AutoMilestone;

        public IReadOnlyList<PendingShot> Pending => pending;

        public bool ManualReady => Tick >= nextShotTick && (InFrenzy || Charges > 0);
        public int ManualCooldown => Skills.ManualCooldownTicks(Eco.Levels)*(Eco.Enabled(UpgradeId.SlowSky)?2:1);

        /// <summary>다음 한 발이 장전되기까지 0..1 (1 = 탄창이 가득).</summary>
        public float ManualReadiness
        {
            get
            {
                if (InFrenzy || Charges >= MaxCharges) return 1f;
                long remain = nextChargeTick - Tick;
                return Math.Max(0f, Math.Min(1f, 1f - (float)remain / ManualCooldown));
            }
        }

        /// <summary>장전: 탄창이 비어 있으면 장전 시간마다 한 발씩 채운다.</summary>
        void StepCharges()
        {
            int max = MaxCharges;
            if (Charges > max) Charges = max;
            if (Charges >= max) { nextChargeTick = 0; return; }
            if (nextChargeTick <= 0) nextChargeTick = Tick + ManualCooldown;
            if (Tick >= nextChargeTick)
            {
                Charges++;
                nextChargeTick = Charges < max ? Tick + ManualCooldown : 0;
            }
        }

        void StepHeat()
        {
            if (InFrenzy) return;
            if (Tick - lastManualLaunchTick > 40 && Heat > 0) Heat = Math.Max(0, Heat - 5.0 / (1+.35*Eco.Level(UpgradeId.Ember)) / Rules.TickRate);
            if (FrenzyUnlocked && Heat >= Rules.HeatMax)
            {
                Heat = 0;
                FrenzyUntil = Tick + Skills.FrenzyTicks(Eco.Levels);
                FrenzyStarted?.Invoke();
            }
        }

        public bool IsUnlocked(ShellType s)
        {
            switch (s)
            {
                case ShellType.Red: return true;
                case ShellType.Pink: return Eco.Enabled(UpgradeId.Sakura);
                case ShellType.Gold: return Eco.Enabled(UpgradeId.Bridge);
                case ShellType.Purple: return Eco.Enabled(UpgradeId.Mirror);
                case ShellType.Rainbow: return Eco.Enabled(UpgradeId.Aurora);
                case ShellType.Cyan: return CyanUnlocked || Eco.Levels[(int)UpgradeId.Cyan] > 0;
                default: return false;
            }
        }

        public double ConnectDistanceFor(ShotSnapshot snap) => Rules.BaseConnect + Rules.ConnectPerRadiusLevel * snap.RadiusLevel + .025 * Specialty.Level(snap, UpgradeId.OrbitReach);

        public static int WindowTicksFor(ShellType shell) => Rules.BaseWindowTicks + ShellDefs.WindowBonusTicks(shell);
        public static int WindowTicksFor(ShellType shell, ShotSnapshot snap) => (WindowTicksFor(shell) + Skills.WindowBonusTicks(snap.L) + 12 * Specialty.Level(snap, UpgradeId.RainDrift))*(snap.Get(UpgradeId.SlowSky)>0?3:1)*(shell==ShellType.Gold?2:1);

        public ShotSnapshot CurrentSnapshot() => new ShotSnapshot { Style = Eco.Style, Partner=Eco.Spring.Has(StarGift.Partner)?(Eco.Style==PathStyle.Orbit?PathStyle.Gold:PathStyle.Orbit):PathStyle.None, Pattern = Eco.Pattern, Show = Eco.ShowFor(manualTriggerCount), WeatherMask=WeatherBits(),L = Eco.ActiveLevels() };

        /// <summary>손 발사 (버튼 하나): 색은 저절로 번갈아 바뀐다.</summary>
        public PendingShot TryFireManual(double u, double v) => TryFireManual(NextManualShell(), u, v);

        /// <summary>청록이 열리면 손 발은 빨강과 청록을 번갈아 쏜다 (다른 색 연결 보너스).</summary>
        public ShellType NextManualShell() => PickColor(ManualShots, IsUnlocked(ShellType.Cyan) && lastManualShell == ShellType.Red ? ShellType.Cyan : ShellType.Red, false);

        /// <summary>
        /// 방아쇠 한 번. 탄창에서 한 발을 꺼내고(폭주 중에는 무한), 연발이면 뒤따르는 발을 조준점 둘레로 예약한다.
        /// 탄종, 도착 위치, 강화 상태는 이 순간 고정한다.
        /// </summary>
        public PendingShot TryFireManual(ShellType shell, double u, double v) => Shoot(shell,u,v,false);
        public PendingShot TryBig(double u,double v) => Eco.Enabled(UpgradeId.Big) && Charges>0 ? Shoot(NextManualShell(),u,v,true) : null;
        PendingShot Shoot(ShellType shell,double u,double v,bool big)
        {
            if (!ManualReady) return null;
            if (!IsUnlocked(shell)) shell = ShellType.Red;
            bool frenzy = InFrenzy;
            int packed=big ? Charges : 1;
            if (!frenzy || big)
            {
                if (Charges >= MaxCharges) nextChargeTick = Tick + ManualCooldown;
                Charges-=packed;
            }
            var L = Eco.Levels;
            nextShotTick = Tick + (frenzy ? Rules.FrenzyGapTicks : Skills.RapidGap(L));
            double power = ManualPowerNow();
            var snap = CurrentSnapshot();
            if (!frenzy) Heat += 1; // 게이지는 방아쇠를 당긴 횟수로 찬다
            var first = LaunchManual(shell, u, v, power, 0, frenzy, snap,packed,big);
            int count = big ? 1 : Skills.VolleyCount(L);
            if (frenzy) count = Math.Min(count, 2);
            double baseAng = (manualTriggerCount * 2.399) % (Math.PI * 2);
            manualTriggerCount++;
            for (int k = 1; k < count; k++)
            {
                double ang = baseAng + k * Math.PI * 2 / Math.Max(2, count - 1);
                double r = Rules.VolleySpread * (0.8 + 0.25 * (k % 2));
                volleyQ.Add(new Queued
                {
                    Tick = Tick + k * Rules.VolleyGapTicks, Shell = shell, Power = power, Index = k, Frenzy = frenzy, Snap = snap,
                    U = u + Math.Cos(ang) * r / 1.6, V = v + Math.Sin(ang) * r,
                });
            }
            return first;
        }

        int manualTriggerCount;

        PendingShot LaunchManual(ShellType shell, double u, double v, double power, int index, bool frenzy, ShotSnapshot snap,int packed=1,bool large=false)
        {
            if (index > 0) shell = NextManualShell();
            lastManualShell = shell;
            bool rapid = index > 0 || frenzy || Tick - lastManualLaunchTick < 30;
            if (rapid && index == 0)
            {
                // 꾹 누른 연사는 조준점 둘레로 살짝 흩뿌려 꽃이 한 점에 겹치지 않게 한다
                var jr = new Random(nextShotId * 7907 + 13);
                double ang = jr.NextDouble() * Math.PI * 2, rr = 0.03 + 0.05 * jr.NextDouble();
                u += Math.Cos(ang) * rr / 1.6;
                v += Math.Sin(ang) * rr;
            }
            if (index>0) snap.Show = 0;
            snap.L = (int[])snap.L.Clone();
            var s = new PendingShot
            {
                Id = nextShotId++, Shell = shell, U = Clamp01(u), V = Clamp01(v),
                LaunchTick = Tick, BloomTick = Tick + Rules.FlightTicks,
                Track = 0, LauncherId = 0, Manual = true, Snap = snap,
                Large=large,Packed=packed, ManualPower = power*packed, VolleyIndex = index, Frenzy = frenzy,
                Rapid = rapid,
            };
            int echoes = Eco.Gifts[(int)Legacy.Echo];
            s.Snap.Echo = echoes > 0 && ManualShots % 4 == 3;
            if (s.Snap.Echo) s.ManualPower *= 1 + 0.5 * echoes;
            ChooseMotifs(ref s.Snap, s.Id, true);
            ApplyPrint(s);
            Prepare(s,ManualShots);
            PowderLaunch(s);
            ManualShots = ManualShots == int.MaxValue ? 0 : ManualShots + 1;
            pending.Add(s);
            lastManualLaunchTick = Tick;
            Launched?.Invoke(s);
            return s;
        }

        void StepVolley()
        {
            for (int i = 0; i < volleyQ.Count; i++)
            {
                var q = volleyQ[i];
                if (q.Tick > Tick) continue;
                LaunchManual(q.Shell, q.U, q.V, q.Power, q.Index, q.Frenzy, q.Snap);
                volleyQ.RemoveAt(i);
                i--;
            }
        }

        /// <summary>논리 시계를 1틱 진행한다.</summary>
        public void Step()
        {
            Tick++;
            SpringTick();
            GuestTick();
            RiverTick();
            PlayTick();
            SoundTick();
            WeatherTick();
            VillageTick();
            Eco.StepIncome();
            due.Clear();
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].BloomTick <= Tick)
                {
                    due.Add(pending[i]);
                    pending.RemoveAt(i);
                }
            }
            if (due.Count > 1)
            {
                due.Sort((a, b) =>
                {
                    int c = a.BloomTick.CompareTo(b.BloomTick);
                    if (c != 0) return c;
                    c = a.Track.CompareTo(b.Track);
                    if (c != 0) return c;
                    c = a.LauncherId.CompareTo(b.LauncherId);
                    return c != 0 ? c : a.Id.CompareTo(b.Id);
                });
            }
            StepCharges();
            StepVolley();
            StepHeat();
            StepAuto();
            for (int i = 0; i < due.Count; i++) ResolveBloom(due[i]);
            Chain.Prune(Tick);
        }

        public int AutoPeriodTicks => Skills.AutoPeriodTicks(Eco.Levels)*(Eco.Enabled(UpgradeId.SlowSky)?2:1);

        /// <summary>
        /// 자동 공연. 레인마다 일정한 박자로 쏘고, 아직 살아 있는 최근 꽃 가까이에 겨눠
        /// 스스로 연쇄를 잇는다. 청록이 열리면 부모와 다른 색을 골라 색 보너스도 얻는다.
        /// </summary>
        void StepAuto()
        {
            int n = AutoCount;
            if (n <= 0 || Resting) return;
            int lanes = AutoRules.ActiveLanes(n);
            Eco.Record(UpgradeId.Orchestra,n);
            int period = Math.Max(1,AutoPeriodTicks/((Tick<fastUntil || Concert)?2:1));
            if(laneActive[0] && Tick>=laneNext[0] && ++beats%8==0 && Eco.Enabled(UpgradeId.Unison))
            {
                for(int k=0;k<lanes;k++)laneNext[k]=Tick;
            }
            for (int lane = 0; lane < lanes; lane++)
            {
                if (!laneActive[lane])
                {
                    laneActive[lane] = true;
                    // 새 레인은 기존 레인 사이 박자에 끼워 넣는다
                    laneNext[lane] = Tick + 30 + (period * lane) / AutoRules.Lanes % period;
                }
                if (Tick < laneNext[lane]) continue;
                laneNext[lane] = Tick + period;
                FireAuto(lane, AutoRules.LaneWeight(n, lane));
            }
        }

        void FireAuto(int lane, int weight)
        {
            if (weight <= 0) return;
            int id = nextShotId++;
            var rng = new Random(id * 92821 + 7);
            long bloomTick = Tick + Rules.FlightTicks;
            // 개화 시점에도 연결 가능한 가장 최근 꽃
            // 겨눌 기준: 개화 시점에도 연결 가능한 가장 최근 꽃, 또는 그보다 먼저 필 비행 중인 발
            bool has = false;
            long refTick = long.MinValue;
            double pu = 0, pv = 0;
            ShellType ps = ShellType.Red;
            foreach (var nd in Chain.Active)
                if (nd.ExpireTick >= bloomTick + 2 && nd.BloomTick > refTick) { has = true; refTick = nd.BloomTick; pu = nd.U; pv = nd.V; ps = nd.Shell; }
            foreach (var p in pending)
                if (p.BloomTick < bloomTick && p.BloomTick > refTick) { has = true; refTick = p.BloomTick; pu = p.U; pv = p.V; ps = p.Shell; }

            double u, v;
            ShellType shell = ShellType.Red;
            if (has)
            {
                double ang = rng.NextDouble() * Math.PI * 2;
                double dist = 0.16 + rng.NextDouble() * 0.16;
                u = pu + Math.Cos(ang) * dist / 1.6;
                v = pv + Math.Sin(ang) * dist;
                if (u < 0.08 || u > 0.92) u = pu - Math.Cos(ang) * dist / 1.6;
                if (v < 0.12 || v > 0.92) v = pv - Math.Sin(ang) * dist;
                // 연쇄가 한쪽 구석으로 흘러가지 않게 하늘 중앙 쪽으로 당긴다
                u += (0.5 - u) * 0.22;
                v += (0.56 - v) * 0.22;
                if (IsUnlocked(ShellType.Cyan)) shell = ps == ShellType.Red ? ShellType.Cyan : ShellType.Red;
            }
            else
            {
                u = 0.2 + rng.NextDouble() * 0.6;
                v = 0.3 + rng.NextDouble() * 0.5;
                if (IsUnlocked(ShellType.Cyan) && (laneCycle[lane] & 1) == 1) shell = ShellType.Cyan;
            }
            // 레인의 발사대들을 번갈아 쓴다 (연출용 ID)
            int lanes = AutoRules.ActiveLanes(AutoCount);
            int perLane = Math.Max(1, weight);
            int launcherIdx = lane + lanes * (laneCycle[lane] % perLane);
            laneCycle[lane]++;
            autoShotCount++;

            var s = new PendingShot
            {
                Id = id, Shell = shell, U = Clamp01(u), V = Clamp01(v),
                LaunchTick = Tick, BloomTick = bloomTick,
                Track = 1 + lane, LauncherId = 1 + launcherIdx, Manual = false, Snap = CurrentSnapshot(),
                Weight = weight, AutoMult = AutoRules.MilestoneMult(AutoCount) * AutoBonus,
            };
            s.Shell=PickColor(autoSequence,shell,true);
            if(HandsActive)
                foreach(var d in UpgradeDefs.All)
                    if(d.Kind==BudKind.갈림)s.Snap.L[(int)d.Id]=Eco.Level(d.Id);
            Prepare(s,autoSequence++);
            s.Snap.Show = Eco.ShowFor(id/9);
            ChooseMotifs(ref s.Snap, s.Id, false);
            Ensemble(s,lane);
            ApplyPrint(s);
            pending.Add(s);
            Launched?.Invoke(s);
        }

        /// <summary>강화 구매 후 호출: 자동 대수 이정표를 알린다.</summary>
        long jackpotGuaranteeAt = -1;

        public void OnPurchased(UpgradeId id)
        {
            CheckProgress();
            if (id == UpgradeId.Cyan && !CyanUnlocked)
            {
                CyanUnlocked = true;
                ShellUnlocked?.Invoke(ShellType.Cyan);
                return;
            }
            // 황금 대박을 처음 사면 두 번째 수동 발에서 반드시 한 번 보여 준다
            if (id == UpgradeId.Jackpot && Eco.Levels[(int)id] == 1 && JackpotCount == 0)
            {
                jackpotGuaranteeAt = ManualPrimaryCount + 2;
                return;
            }
            if (id != UpgradeId.AutoLauncher) return;
            int n = AutoCount;
            foreach (var t in AutoRules.Milestones)
                if (n == t) AutoMilestone?.Invoke(n, AutoRules.MilestoneMult(n));
        }

        /// <summary>자동 공연의 대략적인 초당 환호 (연쇄 제외 기준값). 상점 안내용.</summary>
        public double AutoBasePerSecond(int count)
        {
            if (count <= 0) return 0;
            double B = Skills.BaseValue(Eco.Levels);
            return B * Skills.AutoFactor(Eco.Levels) * count * AutoRules.MilestoneMult(count) * AutoBonus * Rules.TickRate / AutoPeriodTicks;
        }

        /// <summary>손맛 배율: 손으로 계속 쏘면 자동 공연 초당 환호의 ManualShare만큼을 더 번다.</summary>
        public const double ManualShare = 0.1;

        public double ManualPowerNow()
        {
            int n = AutoCount;
            if (n <= 0) return 1.0;
            double autoPerTick = Skills.AutoFactor(Eco.Levels) * n * AutoRules.MilestoneMult(n) / AutoPeriodTicks;
            // 기준은 처음 장전 시간: 점화·연발로 더 빨리 쏠수록 손 수입이 그만큼 늘어난다
            return 1.0 + ManualShare * autoPerTick * Rules.ManualCooldownTicks;
        }

        long pendingMilliCheers;
        void ResolveBloom(PendingShot s)
        {
            if(s.Dud){dudX=s.U;dudUntil=Tick+600;return;}
            Mist(s);
            PowderBloom(s);
            Knots(s);
            PlayBloom(s);
            int window = WindowTicksFor(s.Shell,s.Snap);
            if(s.Snap.Get(UpgradeId.Fog)>0 && s.V<.32)window+=120;
            if(Economy.Art(s,UpgradeId.JellyArt))window+=180;
            if(Economy.Art(s,UpgradeId.AtomArt) && !s.Secondary && !s.Manual && Chain.FindParent(Tick,s.U,s.V,.22,out _)!=null)s.Manual=true;
            bool cloudy=s.Snap.Get(UpgradeId.Cloud)>0 && Cloud.Hit(s);
            bool together=!s.Manual && (s.Snap.Get(UpgradeId.Unison)>0 && beats%8==0 || s.Snap.Get(UpgradeId.Orchestra)>0 && Concert);
            bool drifting=s.Snap.Get(UpgradeId.Breeze)>0;
            if(s.Held || s.Snap.Get(UpgradeId.Sing)>0 && s.OnBeat)window+=180;
            if(s.Wide){together=true;Chain.Merge(.5,.5,2);}
            if(cloudy)window=Math.Max(window,480);
            double reach=together?2:cloudy?.45:ConnectDistanceFor(s.Snap)*s.Size+(drifting?.12:0);
            if(Economy.Art(s,UpgradeId.GalaxyArt) || Economy.Art(s,UpgradeId.CometArt))
            {
                reach=2;
                Chain.Merge(s.U,s.V,Economy.Art(s,UpgradeId.GalaxyArt)?.4:.15,Economy.Art(s,UpgradeId.CometArt));
            }
            if(Tick<flyUntil || Tick<FishUntil)reach+=.3;
            var res = Chain.Resolve(s.Id,s.BloomTick,s.U,s.V,s.Shell,reach,window,
                together || cloudy || s.SpecialColor || s.Secondary || s.Shell==ShellType.Rainbow || s.Snap.Get(UpgradeId.Still)>0);

            RiverBloom(s,res);
            VillageBloom(s,res);
            double B = Skills.BaseValue(s.Snap.L);
            double A = s.Manual ? s.ManualPower * (s.Frenzy ? Rules.FrenzyMult : 1.0) : Skills.AutoFactor(s.Snap.L) * s.Weight * s.AutoMult;
            double C = 1.0 + 0.25 * Math.Min(res.N - 1, Skills.ChainCap(s.Snap.L));
            double D = (res.Parent != null && res.Parent.Shell != s.Shell) ? Skills.ColorBonus(s.Snap.L) : 1.0;
            double G = ColorBloom(s,res,ref D), F = GuestsBloom(s,res); // M2 이후: 금색, 피날레
            // 영구 배율(밤 완주·별가루) × 도감 칸 수
            if(s.Snap.Get(UpgradeId.MonoFilm)>0)
            {
                D=1;
                C=Math.Min(C*2,1+.25*(res.N-1));
            }
            double R = (s.Snap.Perm > 0 ? s.Snap.Perm : 1.0) * (1.0 + MotifDefs.ValuePerMotif * s.Snap.MotifCount + MotifDefs.ValuePerCombo * s.Snap.ComboCount);
            bool jackpot = !s.Secondary && RollJackpot(s);
            double J = jackpot ? Skills.JackpotMult(s.Snap.L) : 1.0;
            bool petalHit = Petals != null && Petals.TryCatch(s);
            double mult = C * D * G * F * R * J * (petalHit ? 2 : 1)
                * Specialty.Bonus(s.Snap, s.Manual, res.N, D > 1)
                * (1 + .03*s.Snap.Get(UpgradeId.Prism)
                    + (s.Manual ? .055*s.Snap.Get(UpgradeId.CometDust) : .05*s.Snap.Get(UpgradeId.Chorus)));
            long units = Economy.Sum((long)Math.Min(9.22e18, Math.Round(Applause(B * A * mult) * 1000)),pendingMilliCheers);
            long cheers = units / 1000;
            pendingMilliCheers = units % 1000;

            var br = new BloomResult
            {
                Shot = s,
                Cheers = cheers,
                Multiplier = mult,
                ChainN = res.N,
                ParentId = res.Parent?.Id ?? -1,
                ParentShell = res.Parent?.Shell ?? s.Shell,
                SameSpot = res.SameSpot,
                ExpireTick = s.BloomTick + window,
                WindowTicks = window,
                Jackpot = jackpot,
                PetalHit = petalHit,
            };
            br.GoldGained = Eco.AddCheers(cheers, s.Manual && s.VolleyIndex == 0);
            if (s.Manual && s.Snap.Echo) br.GoldGained += Eco.EchoIncome();
            if (s.Manual && !s.Secondary) ManualPrimaryCount++;

            Bloomed?.Invoke(br);
            CheckProgress();
        }

        /// <summary>발 ID로 정해지는 결정적 추첨. 같은 입력이면 같은 대박이 나온다.</summary>
        bool RollJackpot(PendingShot s)
        {
            double chance = Skills.JackpotChance(s.Snap.L);
            if (!Jackpots || chance <= 0) return false;
            bool hit;
            if (s.Manual && s.VolleyIndex == 0 && !s.Frenzy)
            {
                manualSinceJackpot++;
                if (JackpotCount == 0 && jackpotGuaranteeAt >= 0 && ManualPrimaryCount + 1 >= jackpotGuaranteeAt) hit = true;
                else if (manualSinceJackpot >= JackpotRules.PityShots) hit = true;
                else hit = new Random(s.Id * 48271 + 11).NextDouble() < chance;
            }
            else
            {
                hit = JackpotCount > 0 && new Random(s.Id * 69621 + 5).NextDouble() < JackpotRules.AutoChance;
            }
            if (hit)
            {
                JackpotCount++;
                if (s.Manual) manualSinceJackpot = 0;
            }
            return hit;
        }

        public void CheckProgress()
        {
            if (!FinalCleared && !GoalReached && Eco.TotalCheers >= Eco.GoalTotal)
            {
                GoalReached = true;
                if (!FirstCompletionGranted)
                {
                    FirstCompletionGranted = true;
                    // §3: 첫 반경 강화를 아직 사지 않았다면 무료 지급, 이미 샀다면 30금화.
                    if (Eco.Levels[(int)UpgradeId.Petals] == 0)
                    {
                        Eco.GrantFreeLevel(UpgradeId.Petals);
                        Notice?.Invoke("첫 공연 선물 · 꽃잎 수 1단계");
                    }
                    else
                    {
                        Eco.Gold += 30;
                        Notice?.Invoke("첫 공연 선물 · 냥 30");
                    }
                }
                GoalReachedEvent?.Invoke();
            }
        }

        static double Clamp01(double x) => x < 0 ? 0 : (x > 1 ? 1 : x);
    }
}
