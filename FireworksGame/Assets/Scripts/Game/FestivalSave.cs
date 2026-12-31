using System;
using System.IO;
using UnityEngine;

namespace Fireworks
{
    [Serializable]
    public sealed class FestivalSave
    {
        static readonly long[] PreviousTargets = {0,1140,330000,2200000,24000000,160000000,
            1200000000,5800000000,49000000000,220000000000,570000000000};
        public int version = 1;
        public int night, cleared, dust, jackpots, manualShots, pattern, pinnedShow;
        public long total, cheers, gold, remainder, utc, carriedGoal;
        public SpringState spring;
        public int[] levels, gifts, pendingForms;
        public Motif[] motifs;
        public PathStyle style;
        public bool final, firstGift, keepOldGoal;
        // Night == 0이면 대기 중인 정산 없음. 이전 v1 파일도 기본값으로 읽힌다.
        public NightReward pendingNight, finaleReward;
        public PathStyle finaleStyle;
        // 첫날 관찰과 지역 체험에서 별도 임시 저장을 사용한다. 장면을 다시 열어도 같은 회차를 유지한다.
        public static readonly bool Lake = Array.IndexOf(Environment.GetCommandLineArgs(), "-fwlake") >= 0;
        public static readonly bool Playtest = Lake || Array.IndexOf(Environment.GetCommandLineArgs(), "-fwplaytest") >= 0;
        static readonly string trialName = "festival-test-" + Guid.NewGuid().ToString("N") + ".json";
        public static string FileName => Playtest
            ? Path.Combine(Application.temporaryCachePath, trialName)
            : Path.Combine(Application.persistentDataPath, "festival.json");

        public static FestivalSave Capture(GameSim sim, NightReward pending = default, int[] forms = null)
        {
            var e = sim.Eco;
            return new FestivalSave {
                night = sim.Night, pattern = e.ChosenPattern, pinnedShow = e.PinnedShow, keepOldGoal = e.KeepOldGoal, carriedGoal = e.CarriedGoal, cleared = sim.NightsCleared, dust = sim.Stardust, jackpots = sim.JackpotCount, manualShots = sim.ManualShots,
                total = e.TotalCheers, cheers = e.NightCheers, gold = e.Gold, remainder = e.Remainder,
                spring = e.Spring.Copy(), levels = (int[])e.Levels.Clone(), gifts = (int[])e.Gifts.Clone(), motifs = sim.Motifs.ToArray(),
                style = e.Style, final = sim.FinalCleared, firstGift = sim.FirstCompletionGranted,
                finaleReward = sim.FinaleReward, finaleStyle = sim.FinaleStyle,
                pendingNight = pending, pendingForms = forms, utc = DateTime.UtcNow.Ticks
            };
        }

        public GameSim Restore()
        {
            if (version != 1 || levels == null || gifts == null || motifs == null ||
                night < 1 || night >= NightDefs.Target.Length || levels.Length > UpgradeDefs.All.Length ||
                gifts.Length > Enum.GetValues(typeof(Legacy)).Length || gold < 0 || total < 0)
                throw new InvalidDataException("지원하지 않는 저장 형식");
            if (!Enum.IsDefined(typeof(PathStyle), finaleStyle) ||
                (finaleReward.Night != 0 && (!final || !finaleReward.Final || finaleReward.Night != night ||
                 finaleReward.Target <= 0 || finaleReward.Cheers < finaleReward.Target || finaleReward.Dust < 0)))
                throw new InvalidDataException("잘못된 피날레 기록");
            if (pendingForms != null)
                foreach (int form in pendingForms)
                    if (form < 1 || form >= Skills.FormName.Length) throw new InvalidDataException("잘못된 진화 보상");
            if (remainder < 0 || remainder >= 100 * Rules.TickRate || pendingNight.Dust < 0 || manualShots < 0 || cheers < 0 || cheers > total || dust < 0 || cleared < 0 || jackpots < 0 ||
                !Enum.IsDefined(typeof(PathStyle), style) || utc < 0 || utc > DateTime.MaxValue.Ticks ||
                (pendingNight.Night != 0 && (final || pendingNight.Night != night - 1 ||
                 pendingNight.Target <= 0 || pendingNight.Cheers < pendingNight.Target || pendingNight.Final)))
                throw new InvalidDataException("잘못된 축제 진행 기록");
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] < 0 || levels[i] > UpgradeDefs.All[i].Max)
                    throw new InvalidDataException("강화 단계 범위 초과");
            foreach (int gift in gifts)
                if (gift < 0) throw new InvalidDataException("영구 보상 범위 초과");
            foreach (var m in motifs)
                if ((int)m < 1 || (int)m > MotifDefs.Count) throw new InvalidDataException("잘못된 도감 번호");
            var sim = new GameSim { Night = night, NightsCleared = cleared, Stardust = dust,
                JackpotCount = jackpots, ManualShots = manualShots, FirstCompletionGranted = firstGift, FinalCleared = final,
                FinaleReward = finaleReward, FinaleStyle = finaleReward.Final ? finaleStyle : style };
            var e = sim.Eco;
            Array.Copy(levels, e.Levels, levels.Length);
            if(spring!=null)
            {
                if(spring.earned!=dust && spring.earned!=0)throw new InvalidDataException("별가루 합계 오류");
                spring.earned=dust;
                spring.Validate(e);
                e.Spring=spring.Copy();
            }
            if(final && e.Spring.festivals==0)e.Spring.festivals=1;
            Array.Copy(gifts, e.Gifts, gifts.Length);
            e.Style = style;
            if (!e.RestoreShow(pinnedShow)) throw new InvalidDataException("보유하지 않은 연출");
            if (!e.SelectPattern(pattern)) throw new InvalidDataException("해금하지 않은 공방 연출");
            // Pre-specialty saves retain the current night's target even across another reload.
            e.KeepOldGoal = keepOldGoal || (levels.Length <= (int)UpgradeId.OrbitReach && cheers > 0);
            if (carriedGoal < 0 || carriedGoal > long.MaxValue-total) throw new InvalidDataException("목표 범위 초과");
            e.CarriedGoal = carriedGoal;
            if (!e.KeepOldGoal && levels.Length == (int)UpgradeId.Prism && cheers > 0)
                e.CarriedGoal = PreviousTargets[night];
            e.TotalCheers = total;
            e.NightCheers = cheers;
            e.Gold = gold;
            e.Remainder = remainder;
            foreach (var m in motifs) sim.AddMotif(m);
            sim.CheckProgress();
            return sim;
        }

        public static GameSim Next(GameSim completed, Legacy reward)
        {
            if (!completed.FinalCleared) throw new InvalidOperationException();
            var sim = new GameSim();
            var e = sim.Eco;
            completed.Eco.Gifts.CopyTo(e.Gifts, 0);
            e.Spring.Carry(completed.Eco.Spring);
            e.Spring.Inherit(completed.Eco.Spring);
            if(e.Spring.Has(StarGift.Cash))e.Gold=120;
            if(e.Spring.Has(StarGift.Seat))e.GrantFreeLevel(UpgradeId.Mat);
            if(e.Spring.Has(StarGift.Practice))e.GrantFreeLevel(UpgradeId.Ignite);
            e.Gifts[(int)reward]++;
            e.Levels[(int)UpgradeId.AutoLauncher] = Math.Min(UpgradeDefs.Get(UpgradeId.AutoLauncher).Max,
                e.Gifts[(int)Legacy.Engineer]+(e.Spring.Has(StarGift.Launcher)?1:0));
            foreach (var m in completed.Motifs) sim.AddMotif(m);
            return sim;
        }

        public void ResetWithBackup(string path)
        {
            // Keep this snapshot separate from the rotating autosave backup.
            string backup = path + ".reset-" + DateTime.UtcNow.Ticks;
            WriteTo(backup);
            Capture(new GameSim()).WriteTo(path);
        }

        public void Write()
        {
            if (!Playtest && File.Exists(FileName) && !File.Exists(FileName+".preSpring"))
                File.Copy(FileName, FileName+".preSpring");
            WriteTo(FileName);
        }

        public void WriteTo(string path)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(this));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
    }
}
