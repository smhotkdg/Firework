using System;
using System.IO;
using UnityEngine;

namespace Fireworks
{
    [Serializable]
    public sealed class FestivalSave
    {
        public int version = 1;
        public int night, cleared, dust, jackpots;
        public long total, cheers, gold, remainder, utc;
        public int[] levels, gifts, pendingForms;
        public Motif[] motifs;
        public PathStyle style;
        public bool final, firstGift;
        public static string FileName => Path.Combine(Application.persistentDataPath, "festival.json");

        public static FestivalSave Capture(GameSim sim)
        {
            var e = sim.Eco;
            return new FestivalSave {
                night = sim.Night, cleared = sim.NightsCleared, dust = sim.Stardust, jackpots = sim.JackpotCount,
                total = e.TotalCheers, cheers = e.NightCheers, gold = e.Gold, remainder = e.Remainder,
                levels = (int[])e.Levels.Clone(), gifts = (int[])e.Gifts.Clone(), motifs = sim.Motifs.ToArray(),
                style = e.Style, final = sim.FinalCleared, firstGift = sim.FirstCompletionGranted,
                utc = DateTime.UtcNow.Ticks
            };
        }

        public GameSim Restore()
        {
            if (version != 1 || levels == null || gifts == null || motifs == null ||
                night < 1 || night >= NightDefs.Target.Length || levels.Length > UpgradeDefs.All.Length ||
                gifts.Length > Enum.GetValues(typeof(Legacy)).Length || gold < 0 || total < 0)
                throw new InvalidDataException("지원하지 않는 저장 형식");
            var sim = new GameSim { Night = night, NightsCleared = cleared, Stardust = dust,
                JackpotCount = jackpots, FirstCompletionGranted = firstGift, FinalCleared = final };
            var e = sim.Eco;
            Array.Copy(levels, e.Levels, levels.Length);
            Array.Copy(gifts, e.Gifts, gifts.Length);
            e.Style = style;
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
            e.Gifts[(int)reward]++;
            e.Levels[(int)UpgradeId.AutoLauncher] = Math.Min(UpgradeDefs.Get(UpgradeId.AutoLauncher).Max,
                e.Gifts[(int)Legacy.Engineer]);
            foreach (var m in completed.Motifs) sim.AddMotif(m);
            return sim;
        }

        public void Write()
        {
            string temp = FileName + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(this));
            if (File.Exists(FileName)) File.Replace(temp, FileName, FileName + ".bak");
            else File.Move(temp, FileName);
        }
    }
}
