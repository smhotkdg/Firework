using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Fireworks.EditorTools
{
    public static partial class FwBalance
    {
        sealed class RunTrace
        {
            public string Label;
            public StringBuilder Csv;
            public int StartAuto, StartMotifs, StartCombos;
            readonly List<UpgradeId> opening = new List<UpgradeId>();
            long mat = -1, market = -1, auto = -1;

            public void Buy(GameSim sim, UpgradeId id)
            {
                if (opening.Count < 10) opening.Add(id);
                if (id == UpgradeId.Mat) mat = sim.Tick;
                if (id == UpgradeId.Market) market = sim.Tick;
                if (id == UpgradeId.AutoLauncher && auto < 0) auto = sim.Tick;
            }

            public void Night(GameSim sim, NightReward r, int buys, long start)
            {
                Require(r.Cheers >= r.Target && sim.NightsCleared == r.Night, Label + " night " + r.Night);
                Csv.AppendLine($"{Label},{r.Night},{sim.Tick-start},{sim.Tick},{StartAuto},{StartMotifs},{StartCombos}," +
                    $"{mat},{market},{auto},{sim.AutoCount},{buys},{sim.ManualShots},{sim.Motifs.Count},{sim.Combos.Count}," +
                    $"{sim.Stardust},{sim.Eco.Gold},{string.Join("|", opening)}");
            }
        }

        static void Require(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException("Repeat check failed: " + detail);
        }

        // Go through the game's on-disk JSON format without touching the player's save.
        static GameSim Reload(GameSim sim, string path)
        {
            FestivalSave.Capture(sim).WriteTo(path);
            var copy = JsonUtility.FromJson<FestivalSave>(File.ReadAllText(path)).Restore();
            Require(copy.FinalCleared == sim.FinalCleared && copy.Night == sim.Night &&
                copy.NightsCleared == sim.NightsCleared && copy.Stardust == sim.Stardust &&
                copy.Eco.Gold == sim.Eco.Gold && copy.Eco.TotalCheers == sim.Eco.TotalCheers &&
                copy.ManualShots == sim.ManualShots && copy.FinaleStyle == sim.FinaleStyle &&
                copy.FinaleReward.Cheers == sim.FinaleReward.Cheers &&
                copy.Eco.Levels.SequenceEqual(sim.Eco.Levels) && copy.Eco.Gifts.SequenceEqual(sim.Eco.Gifts) &&
                copy.Motifs.SequenceEqual(sim.Motifs) && copy.Combos.SequenceEqual(sim.Combos), "save round trip");
            return copy;
        }

        public static void RepeatBatch()
        {
            FestivalTuning.Load();
            Directory.CreateDirectory("Logs");
            string path = Path.Combine("Logs", "repeat-" + Guid.NewGuid().ToString("N") + ".json");
            var csv = new StringBuilder("strategy,run,night,night_ticks,total_ticks,start_auto,start_motifs,start_combos,mat_tick,market_tick,first_auto_buy_tick,auto,buys,manual_shots,motifs,combos,dust,gold,first_ten_buys\n");
            try
            {
                foreach (Style style in Enum.GetValues(typeof(Style)))
                {
                    GameSim Complete(GameSim start, string run)
                    {
                        var trace = new RunTrace { Label = style + "," + run, Csv = csv, StartAuto = start.AutoCount,
                            StartMotifs = start.Motifs.Count, StartCombos = start.Combos.Count };
                        var end = Run(style, new StringBuilder(), null, start, trace);
                        Require(end.FinalCleared && end.NightsCleared == NightDefs.Target.Length - 1, trace.Label);
                        return Reload(end, path);
                    }

                    var first = Complete(new GameSim(), "First");
                    // Album-only counterfactual, not a selectable reward.
                    var album = new GameSim();
                    foreach (var m in first.Motifs) album.AddMotif(m);
                    Complete(album, "Album");
                    foreach (Legacy gift in Enum.GetValues(typeof(Legacy)))
                    {
                        var next = Reload(FestivalSave.Next(first, gift), path);
                        Require(next.Night == 1 && next.NightsCleared == 0 && next.Stardust == first.Stardust && next.Eco.Spring.spent==first.Eco.Spring.spent &&
                            next.Eco.TotalCheers == 0 && next.Eco.Gold == 0 && next.ManualShots == 0 &&
                            next.Eco.Gifts.Sum() == 1 && next.Eco.Gifts[(int)gift] == 1 &&
                            next.AutoCount == (gift == Legacy.Engineer ? 1 : 0) &&
                            next.Motifs.SequenceEqual(first.Motifs) && next.Combos.SequenceEqual(first.Combos), gift.ToString());
                        var second = Complete(next, gift.ToString());
                        var third = Reload(FestivalSave.Next(second, gift), path);
                        Require(third.Eco.Gifts[(int)gift] == 2 && third.Motifs.SequenceEqual(second.Motifs), "stack " + gift);
                    }
                }
                File.WriteAllText("Logs/repeat.csv", csv.ToString());
                Debug.Log("REPEAT PASS");
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                File.Delete(path + ".tmp");
            }
            EditorApplication.Exit(0);
        }
    }
}
