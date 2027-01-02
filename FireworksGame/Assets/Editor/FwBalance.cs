using System.Collections.Generic;
using System.Text;
using UnityEditor;

namespace Fireworks.EditorTools
{
    /// <summary>
    /// 경제 시뮬레이션: -executeMethod Fireworks.EditorTools.FwBalance.RunBatch → Logs/balance.txt
    /// 세 전략(손으로 연쇄 / 보통 / 자동 관람)이 밤마다 목표에 닿는 시간을 잰다.
    /// </summary>
    public static partial class FwBalance
    {
        enum Style { Active, Casual, Idle }

        public static void RunBatch()
        {
            WriteBalance();
            EditorApplication.Exit(0);
        }

        public static void WriteBalance()
        {
            FestivalTuning.Load();
            var sb = new StringBuilder();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-calibrate") >= 0)
            {
                var keep = (long[])NightDefs.Target.Clone();
                Run(Style.Active, sb, Minutes);
                System.Array.Copy(keep, NightDefs.Target, keep.Length);
            }
            foreach (Style st in new[] { Style.Active, Style.Casual, Style.Idle })
            {
                var sim=Run(st,sb,null);
                if(st==Style.Active && sim.FinalCleared)
                {
                    var saved=FestivalSave.Capture(sim).Restore();
                    if(!saved.Eco.Spring.Unlock(0))throw new System.InvalidOperationException("Missing stardust");
                    var next=FestivalSave.Next(FestivalSave.Capture(saved).Restore(),Legacy.Engineer);
                    if(next.Night!=1 || next.Eco.Gold!=120 || next.Stardust!=sim.Stardust || next.FinalCleared)
                        throw new System.InvalidOperationException("Second festival");
                    sb.AppendLine("FESTIVAL LOOP PASS");
                }
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-matrix")>=0)
            {
                var roots=new[]{UpgradeId.Sparkler,UpgradeId.Rope,UpgradeId.Sketch};
                for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)
                {
                    sb.AppendLine($"Screens {i} {j}");
                    Run(Style.Active,sb,null,prints:new[]{UpgradeId.OneBloom+i,UpgradeId.OneBloom+j},limbs:roots,
                        forks:new[]{UpgradeId.Cycle,UpgradeId.High,UpgradeId.Still,UpgradeId.Couple,UpgradeId.Unison});
                }
            }
            System.IO.File.WriteAllText("Logs/balance.txt", sb.ToString());
        }

        /// <summary>보정: 활발한 플레이 기준 밤마다 이 시간(분)이 걸리도록 목표를 잡는다.</summary>
        static readonly double[] Minutes = { 0, 3, 11.6, 12, 14, 17, 20, 23, 25, 27, 30 };

        static UpgradeId[] ReadIds(string option)
        {
            var args=System.Environment.GetCommandLineArgs();
            int index=System.Array.IndexOf(args,option);
            return index<0?System.Array.Empty<UpgradeId>():System.Array.ConvertAll(args[index+1].Split(','),
                v=>(UpgradeId)System.Enum.Parse(typeof(UpgradeId),v,true));
        }

        static GameSim Run(Style style, StringBuilder sb, double[] calibrate, GameSim start = null, RunTrace trace = null,
            UpgradeId[] prints=null, UpgradeId[] limbs=null,UpgradeId[] forks=null)
        {
            var sim = start ?? new GameSim();
            prints??=ReadIds("-screens");
            limbs??=ReadIds("-branches");
            forks??=ReadIds("-forks");
            var focus=ReadIds("-prefer");
            var selected=new HashSet<UpgradeId>(focus);
            foreach(var id in focus)foreach(var parent in UpgradeDefs.Get(id).Parents)selected.Add(parent);
            sb.AppendLine("== " + style + " ==");
            long maxTicks = 60L * 60 * 60 * 12; // 12시간
            long nightStart = 0;
            int buys = 0, afterTen = 0;
            long longestGap = 0;
            long lastRule=0,ruleGap=0;
            int k = 0;
            int lastForm = 0;
            long lastBuy = 0;
            int ai = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-scale");
            if (ai >= 0) UpgradeDef.NightCostPower = double.Parse(System.Environment.GetCommandLineArgs()[ai + 1], System.Globalization.CultureInfo.InvariantCulture);
            if (calibrate != null) { UpgradeDef.CostTargets = (long[])NightDefs.Target.Clone(); sb.AppendLine("(calibrate)"); /* Retain the prior workshop distribution. */ }
            var found = new List<long> { NightDefs.Target[1] };
            while (sim.Tick < maxTicks && !sim.FinalCleared)
            {
                if (calibrate != null && sim.Night > 1 && sim.Tick - nightStart >= (long)(calibrate[sim.Night] * 3600))
                {
                    long t = sim.Eco.TotalCheers;
                    NightDefs.Target[sim.Night] = t;
                    found.Add(t);
                    sim.GoalReached = true;
                }
                if (calibrate != null && sim.Tick % 600 == 0 && sim.Tick <= 3600 * 3 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-verbose") >= 0)
                {
                    var L = sim.Eco.Levels;
                    sb.AppendLine($"  t={sim.Tick / 60,4}s cheers={sim.Eco.TotalCheers,16:#,0} gold={sim.Eco.Gold,14:#,0} val={L[(int)UpgradeId.Value]} pet={L[(int)UpgradeId.Petals]} auto={L[(int)UpgradeId.AutoLauncher]} rel={L[(int)UpgradeId.Reload]} tun={L[(int)UpgradeId.Tuning]} gold+={L[(int)UpgradeId.Gold]} jack={L[(int)UpgradeId.Jackpot]} cap={L[(int)UpgradeId.ChainCap]} harm={L[(int)UpgradeId.Harmony]} form={Skills.Form(L)} motifs={sim.Motifs.Count} B={Skills.BaseValue(L):0}");
                }
                // 손 발사 (버튼 하나): 활발한 플레이는 계속 누르고 있고, 보통은 3초에 1초만 누르고, 관람은 첫 밤만 쏜다
                bool fire = style == Style.Active || (style == Style.Casual && sim.Tick % 180 < 60) || (style == Style.Idle && sim.Night == 1);
                if ((fire || sim.Resting) && sim.ManualReady)
                {
                    double u = 0.5 + 0.06 * System.Math.Cos(k * 2.4), v = 0.55 + 0.06 * System.Math.Sin(k * 2.4);
                    if (sim.TryFireManual(u, v) != null) k++;
                }
                sim.Step();
                // 1초마다 살 수 있는 가장 싼 칸을 산다
                if (sim.Tick % 60 == 0)
                {
                    for (int guard = 0; guard < 20; guard++)
                    {
                        UpgradeDef best = null;
                        long bc = long.MaxValue;
                        foreach (var d in UpgradeDefs.All)
                        {
                            if (!sim.Eco.CanBuy(d.Id)) continue;
                            long c = sim.Eco.NextCost(d.Id);
                            // 관람형은 자동 발사대를 먼저 산다
                            if (style == Style.Idle && d.Branch == Branch.Auto) c /= 8;
                            if(selected.Contains(d.Id))c=0;
                            if (c < bc) { bc = c; best = d; }
                        }
                        if (best == null) break;
                        if (!sim.Eco.TryBuy(best.Id)) throw new System.InvalidOperationException("Purchase failed");
                        trace?.Buy(sim, best.Id);
                        if(best.Kind==BudKind.병풍 && System.Array.IndexOf(prints,best.Id)>=0)
                            sim.Eco.Equip(best.Id);
                        if(best.Kind==BudKind.갈림)
                            foreach(var fork in forks)
                                if(SpringState.Group(fork)==SpringState.Group(best.Id) && sim.Eco.Level(fork)>0)
                                    sim.Eco.Equip(fork);
                        if(sim.Eco.Level(best.Id)==1 && (best.Kind==BudKind.규칙 || best.Kind==BudKind.융합 || best.Kind==BudKind.병풍 || (!best.Spring && best.Max==1)))
                        {
                            if(sim.Tick-lastRule>3600*5)sb.AppendLine($"break {sim.Tick/3600.0:F1} {best.Id} {(sim.Tick-lastRule)/3600.0:F2}");
                            ruleGap=System.Math.Max(ruleGap,sim.Tick-lastRule);
                            lastRule=sim.Tick;
                        }
                        if (UpgradeDefs.IsWorkshop(best.Id) && sim.Eco.Craft%12==0)
                            sb.AppendLine($"pattern {sim.Eco.Patterns} at {sim.Tick/3600.0:F1} min");
                        if (sim.Tick > 36000)
                        {
                            longestGap = System.Math.Max(longestGap,sim.Tick-System.Math.Max(lastBuy,36000));
                            afterTen++;
                        }
                        lastBuy = sim.Tick;
                        sim.OnPurchased(best.Id);
                        buys++;
                        int f = Skills.Form(sim.Eco.Levels);
                        while (lastForm < f) { lastForm++; var ch = sim.MotifChoices(); if (ch.Count > 0) sim.AddMotif(ch[0]); }
                    }
                }
                if(calibrate!=null && sim.Night>1)sim.GoalReached=found.Count>=sim.Night;
                if (sim.GoalReached)
                {
                    double min = (sim.Tick - nightStart) / 3600.0;
                    var r = sim.AdvanceNight();
                    var state=sim.Eco.Spring;
                    if(state.tickets>0)
                    {
                        var options=state.Cards(sim.Eco);
                        if(state.limbs.Count<limbs.Length)
                        {
                            var root=limbs[state.limbs.Count];
                            if(System.Array.IndexOf(SpringState.Roots,root)<0 || state.limbs.Contains(root) ||
                               !sim.Eco.IsOpen(UpgradeDefs.Get(root).Parents[0]))throw new System.ArgumentException("Unavailable branch "+root);
                            state.limbs.Add(root);state.tickets--;sb.AppendLine("fixed "+root);
                        }
                        else if(options.Count>0 && state.Pick(sim.Eco,options[0]))sb.AppendLine("branch "+options[0]);
                    }
                    var ch = sim.MotifChoices();
                    if (!r.Final && ch.Count > 0) sim.AddMotif(ch[0]);
                    trace?.Night(sim, r, buys, nightStart);
                    double lastFrac = (lastBuy - nightStart) / (double)System.Math.Max(1, sim.Tick - nightStart);
                    sb.AppendLine($"night {r.Night,2}: {min,6:0.0} min  lastbuy {lastFrac,4:0%}  (total {sim.Tick / 3600.0,6:0.0})  target {r.Target,12:#,0}  dust +{r.Dust}  perm x{r.NewMult:0.##}  auto {sim.AutoCount}  buys {buys}  form {Skills.Form(sim.Eco.Levels)}  motifs {sim.Motifs.Count}  combos {sim.Combos.Count}  fire {sim.Eco.Levels[(int)UpgradeId.Ignite]}/{sim.Eco.Levels[(int)UpgradeId.Magazine]}/{sim.Eco.Levels[(int)UpgradeId.Rapid]}/{sim.Eco.Levels[(int)UpgradeId.Volley]}/{sim.Eco.Levels[(int)UpgradeId.Frenzy]}  gold {sim.Eco.Gold:#,0}");
                    nightStart = sim.Tick;
                }
            }
            if (calibrate != null) { sb.AppendLine("targets: " + string.Join(", ", found)); UpgradeDef.CostTargets = NightDefs.Target; }
            longestGap = System.Math.Max(longestGap,sim.Tick-System.Math.Max(lastBuy,36000));
            sb.AppendLine($"Rule gap {System.Math.Max(ruleGap,sim.Tick-lastRule)/3600.0:F2}m");
            sb.AppendLine($"After 10 min: {afterTen} purchases, longest gap {longestGap/60.0:F1}s");
            if (!sim.FinalCleared) sb.AppendLine($"stopped at night {sim.Night}, cheers {sim.Eco.NightCheers:#,0} / {sim.NightTarget:#,0}");
            return sim;
        }
        static long Nice(long v)
        {
            if (v < 100) return v;
            double p = System.Math.Pow(10, System.Math.Floor(System.Math.Log10(v)) - 1);
            return (long)(System.Math.Round(v / p) * p);
        }
    }
}
