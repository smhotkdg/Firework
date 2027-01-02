using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Fireworks.EditorTools
{
    /// <summary>
    /// 논리 인수 테스트 (§16 중 M1 범위). 메뉴 FIREWORKS/Run Logic Tests 또는 -executeMethod Fireworks.EditorTools.FwTests.RunBatch
    /// </summary>
    public static class FwTests
    {
        static readonly List<string> log = new List<string>();
        static int fails;

        static void Check(string id, bool ok, string detail)
        {
            log.Add((ok ? "PASS " : "FAIL ") + id + "  " + detail);
            if (!ok) fails++;
        }

        static void CheckRecovery()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "recovery-" + Guid.NewGuid());
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir,"festival.json");
            try
            {
                Check("RECOVERY", SaveReview.Inspect(path).State == SaveReview.Status.Empty, "empty slot");
                Check("RECOVERY", SaveReview.Inspect(dir).State == SaveReview.Status.Unavailable, "inaccessible slot protected");
                var snapshot = FestivalSave.Capture(new GameSim());
                snapshot.gold = 170;
                snapshot.WriteTo(path + ".bak");
                var missing = SaveReview.Inspect(path);
                Check("RECOVERY", missing.State == SaveReview.Status.Recoverable && !File.Exists(path), "missing primary");
                missing.Apply();
                Check("RECOVERY", SaveReview.Inspect(path).Game.Eco.Gold == 170, "missing restored");
                File.WriteAllText(path,"{");
                var damaged = SaveReview.Inspect(path);
                Check("RECOVERY", damaged.State == SaveReview.Status.Recoverable && damaged.Source == ".bak" &&
                    File.ReadAllText(path) == "{", "inspection is read only");
                damaged.Apply();
                Check("RECOVERY", Directory.GetFiles(dir,"*.damaged-*").Any(f => File.ReadAllText(f) == "{") &&
                    SaveReview.Inspect(path + ".bak").Game.Eco.Gold == 170, "corrupt file and backup kept");
                snapshot.utc++;
                snapshot.gold = 250;
                snapshot.WriteTo(path + ".tmp");
                Check("RECOVERY", SaveReview.Inspect(path).Game.Eco.Gold == 170, "valid primary wins");
                File.WriteAllText(path,"{");
                var newer = SaveReview.Inspect(path);
                Check("RECOVERY", newer.Source == ".tmp" && newer.Data.gold == 250, "latest valid fallback");
                File.WriteAllText(path,"changed");
                bool stale = false;
                try { newer.Apply(); } catch (IOException) { stale = true; }
                Check("RECOVERY", stale && File.ReadAllText(path) == "changed", "stale review refused");
                SaveReview.Inspect(path).Apply();
                Check("RECOVERY", SaveReview.Inspect(path).Game.Eco.Gold == 250, "interrupted write recovered");
                snapshot.version = 2;
                File.WriteAllText(path,JsonUtility.ToJson(snapshot));
                var future = SaveReview.Inspect(path);
                bool locked = false;
                try { future.Apply(); } catch (InvalidOperationException) { locked = true; }
                Check("RECOVERY", locked && future.State == SaveReview.Status.Unsupported &&
                    File.ReadAllText(path) == JsonUtility.ToJson(snapshot), "newer version protected");
                File.WriteAllText(path,"{");
                File.WriteAllText(path + ".bak","{");
                File.WriteAllText(path + ".tmp","{");
                var broken = SaveReview.Inspect(path);
                Check("RECOVERY", broken.State == SaveReview.Status.Damaged, "no usable fallback");
                broken.Apply();
                Check("RECOVERY", SaveReview.Inspect(path).Game.Eco.Gold == 0 &&
                    File.ReadAllText(path + ".bak") == "{", "explicit restart");
                snapshot.version = 1;
                snapshot.pendingForms = new[] { 99 };
                File.WriteAllText(path, JsonUtility.ToJson(snapshot));
                Check("RECOVERY", SaveReview.Inspect(path).State == SaveReview.Status.Damaged, "invalid reward");
            }
            finally
            {
                foreach (string file in Directory.GetFiles(dir)) File.Delete(file);
                Directory.Delete(dir);
            }
        }

        static List<BloomResult> Capture(GameSim s)
        {
            var list = new List<BloomResult>();
            s.Bloomed += r => list.Add(r);
            return list;
        }

        static void Run(GameSim s, int ticks)
        {
            for (int i = 0; i < ticks; i++) s.Step();
        }

        [MenuItem("FIREWORKS/Run Logic Tests")]
        public static bool RunAll()
        {
            log.Clear();
            fails = 0;
            var springBuds=UpgradeDefs.All.Where(d=>d.Spring).ToList();
            Check("SN10-layout",springBuds.Count==142 && !springBuds.Any(a=>springBuds.Any(b=>
                a.Id!=b.Id && Math.Abs(a.X-b.X)<155 && Math.Abs(a.Y-b.Y)<137)),"142 positions");
            Check("SN10-catalog",UpgradeDefs.All.Length+SpringState.Prices.Length==214,"catalog");
            Check("SN10-large",Economy.Sum(long.MaxValue-1,200)==long.MaxValue,"saturating sum");
            {
                var s=new GameSim();
                s.Eco.Spring.Medal(UpgradeId.Last);s.Eco.Spring.Medal(UpgradeId.Last);
                Check("SN9-unique",s.Stardust==1 && !s.Eco.Spring.Unlock(0),"unique");
                s.Eco.Spring.festivals=1;
                s.Eco.Spring.Earn(6);
                double mult=s.PermMult;
                s.Eco.Spring.Unlock(0);
                var restored=FestivalSave.Capture(s).Restore();
                Check("SN9-spent",restored.PermMult==mult && restored.Eco.Spring.Balance==5 && restored.Stardust==7,"total");
                var state=new SpringState{festivals=4};
                state.Earn(34);
                bool ok=true;
                for(int k=0;k<14;k++)ok &= state.Unlock(k);
                Check("SN9-budget",ok && state.Balance==0,"four-festival budget of 34");
            }
            {
                var s=new SpringState();
                s.Rename("우리들의봄축제");
                Check("SN8-title",s.title.Length==6 && HangulDots.Write(s.title).Count>90,"Hangul");
                s.Rename("");
                Check("SN8-default",s.title=="봄밤","default");
            }
            {
                var sim=new GameSim();
                foreach(var id in new[]{UpgradeId.SmokeInk,UpgradeId.PetalRain,UpgradeId.Shower,UpgradeId.Fan})
                    sim.Eco.GrantFreeLevel(id);
                var shot=sim.TryFireManual(.45,.54);
                sim.Fan();
                Check("SN8-fan",shot.Snap.WeatherMask==1 && sim.CurrentSnapshot().WeatherMask==3,"carry");
                for(int i=0;i<Rules.FlightTicks+2;i++)sim.Step();
                Check("SN8-smoke",sim.Smoke.Open,"visible");
                for(int i=0;i<305;i++)sim.Step();
                Check("SN8-clear",!sim.Smoke.Open,"clear");
            }
            {
                var sim=new GameSim();
                foreach(var id in new[]{UpgradeId.Big,UpgradeId.Fuse,UpgradeId.FiveRounds,UpgradeId.Whistle})
                    sim.Eco.GrantFreeLevel(id);
                int n=0;
                sim.Bloomed+=b=>n++;
                sim.HoldBig(.5,.5);
                for(int i=0;i<90;i++)sim.Step();
                Check("SN8-fuse",n==0 && sim.Armed,"held");
                sim.LetGo();
                for(int i=0;i<60;i++)sim.Step();
                Check("SN8-five",n==5,"five shells");
            }
            {
                var s=new GameSim();
                var e=s.Eco;
                e.TotalCheers=NightDefs.UnlockAt(4);
                e.GrantFreeLevel(UpgradeId.Petals);e.GrantFreeLevel(UpgradeId.Mat);
                e.Spring.tickets=2;
                Check("SN7-order",e.Spring.Cards(e)[0]==UpgradeId.Sparkler && e.Spring.Cards(e)[1]==UpgradeId.Rope,"two guaranteed cards");
                Check("SN7-pick",e.Spring.Pick(e,UpgradeId.Sparkler) && !e.Spring.Pick(e,UpgradeId.Sparkler),"no repeats");
                for(int i=0;i<33;i++)e.Spring.Star(i/33.0,.5);
                for(int i=0;i<6;i++)e.Spring.Put(UpgradeId.MoonPin+i,.2,.5);
                var copy=FestivalSave.Capture(s).Restore().Eco.Spring;
                Check("SN7-save",copy.decor.Count==5 && copy.stars.Count==30 && copy.limbs.Count==1,"caps");
                s.FinalCleared=true;
                var next=FestivalSave.Next(s,Legacy.Echo);
                Check("SN7-carry",next.Eco.Spring.decor.Count==5 && !next.Eco.Enabled(UpgradeId.MoonPin) &&
                    next.Eco.Spring.limbs.Count==0,"visual only");
            }
            for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)
            {
                var s=new GameSim{Jackpots=false};
                var e=s.Eco;
                e.GrantFreeLevel(UpgradeId.Cyan);
                e.Levels[(int)UpgradeId.AutoLauncher]=25;
                foreach(var id in new[]{UpgradeId.OneBloom+i,UpgradeId.OneBloom+j})
                {
                    e.GrantFreeLevel(id); e.Equip(id);
                }
                int launches=0;
                s.Launched+=shot=>{if(!shot.Manual)launches++;};
                for(int t=0;t<3600;t++)
                {
                    if(s.ManualReady)s.TryFireManual(.45+.1*(t%2),.5);
                    s.Step();
                }
                Check("SN6-"+i+j,e.TotalCheers>0 && (launches==0)==(i==0) && e.Spring.choices.Count==2,
                    "score="+e.TotalCheers+" automatic="+launches);
            }
            {
                var s=new GameSim();
                var d=UpgradeDefs.Get(UpgradeId.HeartArt);
                s.Eco.GrantFreeLevel(UpgradeId.Petals);
                Check("SN5-hidden",Hud.Disclosure(s.Eco,d)==0,"unknown form");
                s.AddMotif(Motif.Heart);
                Check("SN5-bud",Hud.Disclosure(s.Eco,d)==1,"known form");
                s.Eco.GrantFreeLevel(UpgradeId.HeartArt);
                var shot=new PendingShot{Snap=s.CurrentSnapshot()};
                shot.Snap.M1=Motif.RingHeart;
                Check("SN5-combo",Economy.Art(shot,UpgradeId.HeartArt),"composite");
                s.Eco.GrantFreeLevel(UpgradeId.Wish);
                s.Step();
                s.TryFireManual(s.Wish1.X,s.Wish1.Y);
                for(int i=0;i<=Rules.FlightTicks;i++)s.Step();
                Check("SN5-wish",s.Eco.Spring.progress[(int)UpgradeId.Friend]==1,"wish");
            }
            {
                var sim=new GameSim();
                var e=sim.Eco;
                foreach(var id in new[]{UpgradeId.Sakura,UpgradeId.Solo,UpgradeId.Cycle,UpgradeId.Magazine,UpgradeId.Big})
                    e.GrantFreeLevel(id);
                e.Equip(UpgradeId.Solo);
                sim.Charges=2;
                var shot=sim.TryBig(.4,.5);
                e.Equip(UpgradeId.Cycle);
                Check("SN3-packed",shot!=null && shot.Packed==2 && sim.Charges==0,"large shell");
                Check("SN3-snapshot",shot.Snap.Get(UpgradeId.Solo)==1 && shot.Snap.Get(UpgradeId.Cycle)==0 &&
                    !e.Enabled(UpgradeId.Solo) && e.Enabled(UpgradeId.Cycle),"exclusive choice");
                var data=FestivalSave.Capture(sim);
                Check("SN3-choice",data.Restore().Eco.Enabled(UpgradeId.Cycle),"saved choice");
                data.spring.choices.Add(UpgradeId.Solo);
                bool rejected=false;
                try{data.Restore();} catch(System.IO.InvalidDataException){rejected=true;}
                Check("SN3-invalid",rejected,"two choices");
                sim=new GameSim();
                sim.Eco.GrantFreeLevel(UpgradeId.Sakura);
                int count=0,chain=0;
                sim.Bloomed+=b=>{count++;chain=b.ChainN;};
                sim.TryFireManual(ShellType.Pink,.5,.5);
                for(int i=0;i<180;i++)sim.Step();
                Check("SN3-pink",count==2 && chain==2,"single echo");
            }
            {
                var sim=new GameSim();
                var e=sim.Eco;
                foreach(var id in new[]{UpgradeId.Meteor,UpgradeId.Family,UpgradeId.Couple,UpgradeId.Request})
                    e.GrantFreeLevel(id);
                e.Equip(UpgradeId.Family);
                int seats=e.Capacity;
                var max=new Economy{Style=PathStyle.Gold,TotalCheers=1000000000};
                foreach(var d in UpgradeDefs.All)max.Levels[(int)d.Id]=d.Max;
                max.Equip(UpgradeId.Family);
                Debug.Log("SN4 income family="+max.Income);
                max.Equip(UpgradeId.Couple);
                max.WordTicks=max.CheerTicks=1;
                Debug.Log("SN4 income peak="+max.Income);
                e.Equip(UpgradeId.Couple);
                Check("SN4-seat",seats>e.Capacity && !e.Enabled(UpgradeId.Family),"switch");
                sim.Step();
                Check("SN4-request",sim.Request==0,"empty");
                e.GrantFreeLevel(UpgradeId.Saturn);
                for(int i=0;i<61;i++)sim.Step();
                Check("SN4-owned",sim.Request==1,"Saturn");
                double t=(sim.Tick+Rules.FlightTicks)/360.0;
                sim.TryFireManual(.1+.8*t,.87-.45*t);
                for(int i=0;i<Rules.FlightTicks+1;i++)sim.Step();
                Check("SN4-hit",e.Spring.progress[(int)UpgradeId.Milky]==1 && e.Gold>=7,"meteor");
            }
            FestivalTuning.Load();
            {
                var round = new PetalRound();
                Check("LAKE", !round.Open(167) && round.Open(168) && round.Open(222) && !round.Open(223), "timing edges");
                var shot = new PendingShot { BloomTick = 195, U = .34, V = .43 };
                Check("LAKE", !round.TryCatch(shot), "auto");
                shot.Manual = true;
                shot.VolleyIndex = 1;
                Check("LAKE", !round.TryCatch(shot), "volley");
                shot.VolleyIndex = 0;
                shot.U += PetalRound.RadiusU + .001;
                Check("LAKE", !round.TryCatch(shot), "outside");
                shot.U -= .001;
                Check("LAKE", round.TryCatch(shot) && !round.TryCatch(shot) && round.Hits == 1, "edge and duplicate");
                shot.BloomTick += 300;
                shot.U = .64;
                shot.V = .57;
                Check("LAKE", round.TryCatch(shot) && round.Hits == 2, "new position");
                BloomResult FireAt(int tick, bool lake)
                {
                    var sim = new GameSim { Jackpots = false, Petals = lake ? new PetalRound() : null };
                    var captured = Capture(sim);
                    Run(sim,tick);
                    sim.TryFireManual(.34,.43);
                    Run(sim,Rules.FlightTicks);
                    return captured[0];
                }
                var river = FireAt(150,false);
                var hit = FireAt(150,true);
                var late = FireAt(195,true);
                Check("LAKE", !river.PetalHit && hit.PetalHit && hit.Cheers == 2 * river.Cheers && river.Cheers > 0, "direct double");
                Check("LAKE", !late.PetalHit && late.Cheers == river.Cheers, "flight time matters");
            }
            Check("OPTIONS", GameOptions.Limit(Option.Brightness,-5) == 3 && GameOptions.Limit(Option.Master,9) == 3 &&
                GameOptions.Limit(Option.Effects,-1) == 0, "clamp");
            Check("OPTIONS", DisplayMode.Size(0,false,2560,1080) == new Vector2Int(2560,1080) &&
                DisplayMode.Size(1,false,2560,1080) == new Vector2Int(1707,720), "ultrawide aspect");
            Check("OPTIONS", DisplayMode.Size(3,false,1920,1080) == new Vector2Int(1920,1080) &&
                DisplayMode.Size(4,false,1920,1080) == new Vector2Int(1920,1080), "native bound");
            var smallWindow = DisplayMode.Size(4,true,1366,728);
            Check("OPTIONS", smallWindow.y <= 680 && smallWindow.x < 1366 &&
                DisplayMode.Size(2,true,1920,1040) == new Vector2Int(1600,900), "work area");
            CheckRecovery();
            Check("AUDIO", Resources.Load<AudioClip>("Audio/SoftBloom") != null, "soft bloom");
            var tuning = Resources.Load<TextAsset>("FestivalTuning");
            Check("TUNING", tuning && JsonUtility.FromJson<FestivalTuning>(tuning.text).Valid(), "v1");
            {
                var sim = new GameSim { Jackpots = false };
                var e = sim.Eco;
                bool valid = true;
                for (int i = 0; i < 6; i++)
                {
                    if (i > 0) Run(sim, 120 - Rules.FlightTicks);
                    sim.TryFireManual(0.5, 0.45);
                    Run(sim, Rules.FlightTicks);
                    if (i == 1) valid &= e.TryBuy(UpgradeId.Petals);
                    if (i == 3) valid &= e.TryBuy(UpgradeId.Trail);
                    if (i == 5) valid &= e.TryBuy(UpgradeId.Six);
                }
                Check("INTRO", valid && e.TotalCheers == 90 && e.Gold == 0 && e.Guests == 5 && e.Income == 1.25,
                    $"cheers={e.TotalCheers}, gold={e.Gold}, guests={e.Guests}");
            }

            // T01
            {
                var s = new GameSim { Jackpots = false };
                var b = Capture(s);
                s.TryFireManual(ShellType.Red, 0.5, 0.32);
                Run(s, Rules.FlightTicks);
                Check("T01", b.Count == 1 && b[0].Cheers == 10 && s.Eco.Gold == 2 && s.Eco.Remainder == 0,
                    $"cheers={Sum(b)} gold={s.Eco.Gold} rem={s.Eco.Remainder}");
            }

            // T02: 두 번째 수동 청록이 1.15초 뒤 거리 0.2에서 개화
            {
                var s = new GameSim { Jackpots = false, CyanUnlocked = true };
                var b = Capture(s);
                s.TryFireManual(ShellType.Red, 0.5, 0.32);
                Run(s, Rules.ManualCooldownTicks);
                var second = s.TryFireManual(ShellType.Cyan, 0.5, 0.52); // D = 0.2
                Run(s, Rules.FlightTicks);
                Check("T02", second != null && b.Count == 2 && b[1].Cheers == 18 && Sum(b) == 28 && s.Eco.Gold == 4 && s.Eco.Remainder == 3450,
                    $"second={b.ElementAtOrDefault(1)?.Cheers} total={Sum(b)} gold={s.Eco.Gold} rem={s.Eco.Remainder}");
            }

            // T03: 같은 색, 같은 자리 세 번
            {
                var s = new GameSim { Jackpots = false };
                var b = Capture(s);
                for (int i = 0; i < 3; i++)
                {
                    s.TryFireManual(ShellType.Red, 0.5, 0.5);
                    Run(s, Rules.ManualCooldownTicks);
                }
                Run(s, Rules.FlightTicks);
                bool ok = b.Count == 3;
                foreach (var r in b) ok &= r.Cheers == 10 && r.ChainN == 1 && r.ParentId < 0;
                Check("T03", ok, $"blooms={b.Count} cheers=[{string.Join(",", b.ConvertAll(r => r.Cheers))}]");
            }

            // T04: 연결 시간 경계와 그다음 논리 틱 (같은 색, 거리 0.2)
            {
                bool connectedAtEdge, connectedAfter;
                {
                    var c = new ChainJudge();
                    c.Resolve(1, 100, 0.5, 0.3, ShellType.Red, 0.4, Rules.BaseWindowTicks);
                    var r = c.Resolve(2, 100 + Rules.BaseWindowTicks, 0.5, 0.5, ShellType.Red, 0.4, Rules.BaseWindowTicks);
                    connectedAtEdge = r.Parent != null && r.N == 2;
                }
                {
                    var c = new ChainJudge();
                    c.Resolve(1, 100, 0.5, 0.3, ShellType.Red, 0.4, Rules.BaseWindowTicks);
                    var r = c.Resolve(2, 100 + Rules.BaseWindowTicks + 1, 0.5, 0.5, ShellType.Red, 0.4, Rules.BaseWindowTicks);
                    connectedAfter = r.Parent != null;
                }
                Check("T04", connectedAtEdge && !connectedAfter, $"edge={connectedAtEdge} after={connectedAfter}");
            }

            // T08 (M1 범위): 검산 C의 배율 — N=13, 다른 색 → C=4, D=1.5 → ×6 (피날레는 M2)
            {
                var c = new ChainJudge();
                ShellType[] cols = { ShellType.Red, ShellType.Cyan };
                ChainJudge.Resolution last = default;
                for (int i = 0; i < 13; i++)
                    last = c.Resolve(i + 1, 10 + i * 10, 0.5 + (i % 2) * 0.1, 0.5, cols[i % 2], 0.4, Rules.BaseWindowTicks);
                var lv = new int[UpgradeDefs.All.Length];
                lv[(int)UpgradeId.ChainCap] = 4; // 연쇄 상한 최대 → 12단계
                double C = 1 + 0.25 * Math.Min(last.N - 1, Skills.ChainCap(lv));
                Check("T08-chain", last.N == 13 && Math.Abs(C * 1.5 - 6.0) < 1e-9, $"N={last.N} C×D={C * 1.5}");
            }

            // T09: 5금화로 꽃잎 구매 더블클릭
            {
                var e = new Economy { Gold = 5 };
                bool a = e.TryBuy(UpgradeId.Petals);
                bool b2 = e.TryBuy(UpgradeId.Petals);
                int lv = e.Levels[(int)UpgradeId.Petals];
                Check("T09", a && !b2 && e.Gold == 0 && lv == 1, $"first={a} second={b2} gold={e.Gold} lvl={lv}");
            }

            // TREE-LOCK
            {
                var e = new Economy { Gold = 100000 };
                bool early = e.TryBuy(UpgradeId.Radius);
                e.TryBuy(UpgradeId.Petals);
                e.TryBuy(UpgradeId.Six);
                bool radius = e.TryBuy(UpgradeId.Radius);
                bool layerAt1 = e.TryBuy(UpgradeId.Layer2);
                e.TryBuy(UpgradeId.Halo);
                bool layerAt2 = e.TryBuy(UpgradeId.Layer2);
                bool crownEarly = e.TryBuy(UpgradeId.Crown);
                Check("TREE-LOCK", !early && radius && !layerAt1 && layerAt2 && !crownEarly, $"early={early} radius={radius} l1={layerAt1} l2={layerAt2} crown={crownEarly}");
            }

            // TREE-VALUE
            {
                var s = new GameSim { Jackpots = false };
                var b = Capture(s);
                s.Eco.Levels[(int)UpgradeId.Petals] = 1;
                s.Eco.Levels[(int)UpgradeId.Layer2] = 1;
                s.Eco.Levels[(int)UpgradeId.Split] = 1;
                s.TryFireManual(ShellType.Red, 0.5, 0.3);
                Run(s, Rules.FlightTicks);
                Check("TREE-VALUE", b.Count == 1 && b[0].Cheers == 69, $"cheers={b.ElementAtOrDefault(0)?.Cheers}");
            }

            // GOLDMULT
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Gold] = 5;
                s.TryFireManual(ShellType.Red, 0.5, 0.3);
                Run(s, Rules.FlightTicks);
                Check("GOLDMULT", s.Eco.TotalCheers == 10 && s.Eco.Gold == 2 && s.Eco.Income == 1, $"cheers={s.Eco.TotalCheers} gold={s.Eco.Gold}");
            }

            // IGNITE: 빠른 점화 5단계 → 장전 69×0.87^5 = 34틱
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Ignite] = 5;
                s.TryFireManual(ShellType.Red, 0.5, 0.3);
                Run(s, 33);
                bool notYet = s.TryFireManual(ShellType.Red, 0.2, 0.3) == null;
                Run(s, 1);
                bool ready = s.TryFireManual(ShellType.Red, 0.2, 0.3) != null;
                Check("IGNITE", notYet && ready, $"notYet={notYet} ready={ready}");
            }

            // 가격표 (§7.2): 올림 계산
            {
                var pe = UpgradeDefs.Get(UpgradeId.Petals);
                var r = UpgradeDefs.Get(UpgradeId.Radius);
                var v = UpgradeDefs.Get(UpgradeId.Value);
                long[] pc = { pe.Cost(0), pe.Cost(1), pe.Cost(2) };
                long[] rc = { r.Cost(0), r.Cost(1), r.Cost(2) };
                long[] vc = { v.Cost(0), v.Cost(1), v.Cost(2) };
                Check("COST", pc[0] == 5 && rc[0] == 18 && rc[1] == 36 && rc[2] == 72 && vc[0] == 80 && vc[1] == 124 && vc[2] == 193,
                    $"petals=[{string.Join(",", pc)}] radius=[{string.Join(",", rc)}] value=[{string.Join(",", vc)}]");
            }

            // T10: 목표 달성 후 5초 더 발사 → 추가 금화, 전환 없음
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Market] = s.Eco.Levels[(int)UpgradeId.Glitter] = 1;
                s.Eco.TotalCheers = s.Eco.NightCheers = s.NightTarget - 10;
                int goals = 0;
                s.GoalReachedEvent += () => goals++;
                s.TryFireManual(ShellType.Red, 0.5, 0.3);
                Run(s, Rules.FlightTicks);
                long goldAtGoal = s.Eco.Gold;
                for (int i = 0; i < 5 * Rules.TickRate; i++)
                {
                    s.TryFireManual(ShellType.Red, 0.2 + (i % 3) * 0.3, 0.5);
                    s.Step();
                }
                Run(s, Rules.FlightTicks);
                Check("T10", goals == 1 && s.GoalReached && s.Night == 1 && s.Eco.Gold > goldAtGoal, $"goals={goals} night={s.Night} gold {goldAtGoal}->{s.Eco.Gold}");
            }

            {
                var s = new GameSim();
                s.Eco.AddCheers(1139);
                s.CheckProgress();
                bool below = !s.GoalReached;
                s.Eco.AddCheers(1);
                s.CheckProgress();
                Check("GIFT", below && s.GoalReached && s.Eco.Levels[(int)UpgradeId.Petals]==1, "first milestone without purchases");
                var saved = new GameSim();
                foreach (var id in new[] { UpgradeId.Radius, UpgradeId.AutoLauncher, UpgradeId.Petals, UpgradeId.Six, UpgradeId.Halo })
                    saved.Eco.Levels[(int)id] = 1;
                saved.Eco.AddCheers(1327);
                saved.Eco.Gold = 36;
                var restored = FestivalSave.Capture(saved).Restore();
                var again = FestivalSave.Capture(restored).Restore();
                Check("FAME-RESUME", restored.GoalReached && again.GoalReached && again.Eco.Gold==66 && !again.Eco.Special && again.Eco.Guests<25, "reward once");
                again.Eco.AddCheers(NightDefs.Target[2]);
                again.AdvanceNight();
                again.CheckProgress();
                bool ready = again.GoalReached;
                var reward = again.AdvanceNight();
                Check("FAME-EXCESS", ready && reward.Cheers>=reward.Target && reward.Dust==0 && FestivalSave.Capture(again,reward).Restore().Night==3, "carried applause");
            }

            // 청록 해금: 나무의 청록 칸 (60금화)
            {
                var s = new GameSim { Jackpots = false };
                int unlocked = 0;
                s.ShellUnlocked += _ => unlocked++;
                bool before = s.IsUnlocked(ShellType.Cyan);
                s.Eco.Levels[(int)UpgradeId.Six] = 1;
                s.Eco.Gold = 60;
                bool bought = s.Eco.TryBuy(UpgradeId.Cyan);
                s.OnPurchased(UpgradeId.Cyan);
                Check("CYANNODE", !before && bought && s.IsUnlocked(ShellType.Cyan) && unlocked == 1 && s.Eco.Gold == 0, $"before={before} bought={bought} events={unlocked}");
            }

            // 청록 부모: 연결 거리 +0.10, 연결 시간 +0.8초
            {
                var c = new ChainJudge();
                c.Resolve(1, 100, 0.5, 0.5, ShellType.Cyan, 0.4, GameSim.WindowTicksFor(ShellType.Cyan));
                var far = c.Resolve(2, 100 + 130, 0.5, 0.95, ShellType.Red, 0.4, Rules.BaseWindowTicks); // D=0.45, 2.17초
                Check("CYANPARENT", far.Parent != null && far.Parent.Id == 1, $"parent={(far.Parent != null ? far.Parent.Id : -1)}");
            }

            // 발사 시점 강화 고정: 비행 중 구매해도 먼저 쏜 발은 변하지 않는다
            {
                var s = new GameSim { Jackpots = false };
                var b = Capture(s);
                s.Eco.Gold = 1000;
                s.TryFireManual(ShellType.Red, 0.5, 0.3);
                s.Eco.TryBuy(UpgradeId.Petals);
                Run(s, Rules.FlightTicks);
                Check("SNAPSHOT", b.Count == 1 && b[0].Cheers == 10, $"cheers={b.ElementAtOrDefault(0)?.Cheers}");
            }

            // T15 일부: 프레임 속도와 무관 — 논리는 틱 수에만 의존 (같은 입력 열 → 같은 결과)
            {
                long Play()
                {
                    var s = new GameSim { Jackpots = false, CyanUnlocked = true };
                    var rnd = new System.Random(5);
                    for (int i = 0; i < 3000; i++)
                    {
                        if (i % 70 == 0) s.TryFireManual(i % 140 == 0 ? ShellType.Red : ShellType.Cyan, rnd.NextDouble(), rnd.NextDouble());
                        s.Step();
                    }
                    return s.Eco.TotalCheers * 100000 + s.Eco.Gold;
                }
                long a = Play(), b2 = Play();
                Check("DETERMINISM", a == b2, $"{a} vs {b2}");
            }

            // AUTO-LANES: 대수는 레인 4개에 빠짐없이 나뉜다
            {
                bool ok = true;
                string bad = "";
                for (int n = 1; n <= 100; n++)
                {
                    int sum = 0;
                    for (int l = 0; l < AutoRules.Lanes; l++) sum += AutoRules.LaneWeight(n, l);
                    if (sum != n || AutoRules.ActiveLanes(n) > AutoRules.Lanes) { ok = false; bad += n + " "; }
                }
                Check("AUTO-LANES", ok && AutoRules.LaneWeight(10, 0) == 3 && AutoRules.LaneWeight(10, 3) == 2, bad);
            }

            Check("AUTO-MILESTONE", AutoRules.MilestoneMult(25) == 1 && AutoRules.NextMilestone(5) == 10, "no double pay");
            {
                var d = UpgradeDefs.Get(UpgradeId.AutoLauncher);
                Check("AUTO-COST", d.Cost(0) == 20 && d.Cost(1) == 29 && d.Cost(2) == 43, $"{d.Cost(0)}/{d.Cost(1)}/{d.Cost(2)}");
            }

            // AUTO-SCORE
            {
                var s = new GameSim { Jackpots = false };
                var b = Capture(s);
                s.Eco.Levels[(int)UpgradeId.AutoLauncher] = 1;
                Run(s, 200);
                long first1 = b.Count > 0 ? b[0].Cheers : -1;
                bool auto1 = b.Count > 0 && !b[0].Shot.Manual && b[0].ChainN == 1;

                var s2 = new GameSim { Jackpots = false };
                var b2 = Capture(s2);
                s2.Eco.Levels[(int)UpgradeId.AutoLauncher] = 10;
                Run(s2, 120);
                long first10 = b2.Count > 0 ? b2[0].Cheers : -1;
                int w = b2.Count > 0 ? b2[0].Shot.Weight : -1;
                Check("AUTO-SCORE", auto1 && first1 == 5 && first10 == 15 && w == 3, $"one={first1} ten={first10} weight={w}");
            }

            // AUTO-CHAIN: 자동 공연은 스스로 연쇄를 잇는다 (4대, 30초 동안 2연쇄 이상이 나온다)
            {
                var s = new GameSim { Jackpots = false, CyanUnlocked = true };
                var b = Capture(s);
                s.Eco.Levels[(int)UpgradeId.AutoLauncher] = 4;
                Run(s, 60 * 30);
                int maxN = 0, colorLinks = 0;
                foreach (var r in b) { maxN = Math.Max(maxN, r.ChainN); if (r.ParentId >= 0 && r.ParentShell != r.Shot.Shell) colorLinks++; }
                Check("AUTO-CHAIN", b.Count >= 25 && maxN >= 3 && colorLinks > 0, $"blooms={b.Count} maxN={maxN} colorLinks={colorLinks}");
            }

            // AUTO-DETERMINISM: 같은 입력 → 같은 결과 (수동 + 자동 혼합)
            {
                long RunOnce()
                {
                    var s = new GameSim { Jackpots = false, CyanUnlocked = true };
                    s.Eco.Levels[(int)UpgradeId.AutoLauncher] = 7;
                    for (int t = 0; t < 60 * 20; t++)
                    {
                        if (t % 80 == 0) s.TryFireManual(t % 160 == 0 ? ShellType.Red : ShellType.Cyan, 0.3 + (t % 7) * 0.05, 0.4);
                        s.Step();
                    }
                    return s.Eco.TotalCheers * 1000 + s.Eco.Gold;
                }
                long x = RunOnce(), y = RunOnce();
                Check("AUTO-DETERMINISM", x == y && x > 0, $"{x} vs {y}");
            }

            // JACKPOT: 황금 대박 칸이 없으면 대박도 없다. 사면 두 번째 발이 ×10, 이후 20발 안에 반드시 한 번 더
            {
                var s0 = new GameSim();
                var b0 = Capture(s0);
                for (int i = 0; i < 25; i++) { s0.TryFireManual(ShellType.Red, i % 2 == 0 ? 0.15 : 0.85, 0.5); Run(s0, 200); }
                bool none = s0.JackpotCount == 0;

                var s = new GameSim();
                var b = Capture(s);
                s.Eco.Levels[(int)UpgradeId.Jackpot] = 1;
                s.OnPurchased(UpgradeId.Jackpot);
                double[] us = { 0.15, 0.85, 0.15, 0.85, 0.15, 0.85 };
                for (int i = 0; i < 26; i++)
                {
                    s.TryFireManual(ShellType.Red, us[i % 6], i % 2 == 0 ? 0.2 : 0.8);
                    Run(s, 200); // 연결 시간이 지나도록 띄운다 → 연쇄 없음
                }
                bool second = b.Count >= 2 && b[1].Jackpot && b[1].Cheers == 100 && !b[0].Jackpot;
                int later = 0;
                for (int i = 2; i < b.Count; i++) if (b[i].Jackpot) later++;
                Check("JACKPOT", none && second && later >= 1 && s.JackpotCount == 1 + later, $"none={none} second={b.ElementAtOrDefault(1)?.Cheers} later={later}");
            }

            // FORM
            {
                var lv = new int[UpgradeDefs.All.Length];
                int f0 = Skills.Form(lv);
                foreach (var d in UpgradeDefs.All) lv[(int)d.Id] = d.Max;
                Check("FORM", f0 == 0 && Skills.Form(lv) == 6, $"max={Skills.BloomScore(lv)}");
            }

            // NIGHT: 다음 밤은 환호·연쇄만 0으로, 금화·강화는 유지. 완주 ×1.5, 목표의 100배면 별가루 6
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Gold = 77;
                s.Eco.Levels[(int)UpgradeId.Value] = 3;
                s.Eco.NightCheers = s.NightTarget * 100;
                s.GoalReached = true;
                var r = s.AdvanceNight();
                bool ok = s.Night == 2 && s.Eco.NightCheers == 0 && s.Eco.Gold == 77 && s.Eco.Levels[(int)UpgradeId.Value] == 3 && !s.GoalReached
                          && r.Dust == 6 && Math.Abs(r.NewMult - 1.5 * 1.6) < 1e-9 && Math.Abs(s.PermMult - 2.4) < 1e-9;
                // 영구 배율은 다음 발부터 점수에 들어간다
                s.TryFireManual(ShellType.Red, 0.5, 0.5);
                var b = new List<BloomResult>();
                s.Bloomed += x => b.Add(x);
                Run(s, Rules.FlightTicks);
                long expect = (long)Math.Floor(Skills.BaseValue(s.Eco.Levels) * 2.4 + 1e-9);
                Check("NIGHT", ok && b.Count == 1 && b[0].Cheers == expect, $"night={s.Night} dust={r.Dust} mult={r.NewMult} cheers={(b.Count > 0 ? b[0].Cheers : -1)} expect={expect}");
            }

            // SETTLE: 밤을 넘기면 비행 중인 발은 이전 밤에 정산된다
            {
                var s = new GameSim { Jackpots = false };
                s.GoalReached = true;
                s.TryFireManual(ShellType.Red, 0.5, 0.5);
                long before = s.Eco.TotalCheers;
                var r = s.AdvanceNight();
                Check("SETTLE", r.Cheers == 10 && s.Eco.NightCheers == 0 && s.Eco.TotalCheers == before + 10 && s.Pending.Count == 0, $"settled={r.Cheers} pending={s.Pending.Count}");
            }

            {
                var s = new GameSim();
                var e = s.Eco;
                e.Gold = 10000;
                foreach (var d in UpgradeDefs.All)
                    Check("INDEX-" + d.Id, UpgradeDefs.Get(d.Id) == d, d.Name);
                foreach (var id in new[] { UpgradeId.Petals, UpgradeId.Six, UpgradeId.Halo, UpgradeId.Trail, UpgradeId.Tip, UpgradeId.Glitter })
                    Check("UNLOCK-" + id, e.TryBuy(id), id.ToString());
                var snap = s.CurrentSnapshot();
                long gold = e.Gold;
                Check("ROUTE", snap.Style == PathStyle.Orbit && e.Equip(UpgradeId.Glitter) && e.Style == PathStyle.Gold &&
                    snap.Style == PathStyle.Orbit && !e.Equip(UpgradeId.Willow) && gold == e.Gold, "free selection");
                e.AddCheers(180);
                Check("QUEUE", e.Guests == 5 && e.Waiting == 3 && e.TryBuy(UpgradeId.Mat) && e.Guests == 8, "5+3");
                gold = e.Gold;
                Run(s, 60);
                Check("INCOME", e.Gold == gold + 2 && e.Income == 2, "8 guests");
                Check("CAPS", e.TryBuy(UpgradeId.Market) && !e.CanBuy(UpgradeId.Boat), "night 1");
                s.Night = 2;
                Check("BOAT", e.TryBuy(UpgradeId.Boat) && e.Capacity == 50, "night 2");
                s.FinalCleared = true;
                s.AddMotif(Motif.Star);
                var saved = JsonUtility.FromJson<FestivalSave>(JsonUtility.ToJson(FestivalSave.Capture(s))).Restore();
                Check("SAVE", saved.Eco.Gold == e.Gold && saved.FinalCleared && saved.Eco.Style == PathStyle.Gold, "roundtrip");
                var fresh = FestivalSave.Next(saved, Legacy.Engineer);
                Check("LEGACY", fresh.AutoCount == 1 && fresh.Eco.Guests == 2 && fresh.Eco.Gold == 0 &&
                    fresh.HasMotif(Motif.Star) && !fresh.FinalCleared && fresh.Night == 1, "new festival");
                var echo = FestivalSave.Next(saved, Legacy.Echo);
                var list = Capture(echo);
                for (int i = 0; i < 4; i++) { echo.TryFireManual(0.5, 0.5); Run(echo, 120); }
                Check("ECHO", list.Count == 4 && list[3].Shot.Snap.Echo && list[3].Shot.ManualPower == 1.5, "fourth");
                var patron = FestivalSave.Next(saved, Legacy.Patron);
                patron.Eco.AddCheers(1);
                Check("PATRON", patron.Eco.Income == 0.6, "income");
            }

            foreach (PathStyle style in Enum.GetValues(typeof(PathStyle)))
            {
                var festival = new GameSim { Night = NightDefs.Target.Length - 1 };
                festival.NightsCleared = festival.Night - 1;
                festival.Eco.Style = style;
                festival.Eco.AddCheers(festival.NightTarget * 3);
                festival.CheckProgress();
                var result = festival.AdvanceNight();
                festival.Eco.Style = PathStyle.None;
                var copy = JsonUtility.FromJson<FestivalSave>(JsonUtility.ToJson(FestivalSave.Capture(festival))).Restore();
                var repeated = copy.AdvanceNight();
                Check("FINALE-" + style, result.Final && copy.FinalCleared && copy.FinaleStyle == style &&
                    copy.NightsCleared == copy.Night && copy.Stardust == result.Dust && result.Dust > 0 &&
                    repeated.Cheers == result.Cheers, "save and repeat");
                var next = FestivalSave.Next(copy, Legacy.Patron);
                Check("NEW-" + style, !next.FinaleReward.Final && next.Night == 1 &&
                    next.Stardust == copy.Stardust && next.Eco.Gifts[(int)Legacy.Patron] == 1, "fresh run");
            }

            {
                var completed = new GameSim { FinalCleared = true };
                completed.AddMotif(Motif.Heart);
                completed.AddMotif(Motif.Star);
                var echo = FestivalSave.Next(completed, Legacy.Echo);
                echo.Eco.GrantFreeLevel(UpgradeId.Petals);
                for (int i = 0; i < 3; i++) { echo.TryFireManual(0.5, 0.5); Run(echo, 120); }
                var resumed = JsonUtility.FromJson<FestivalSave>(JsonUtility.ToJson(FestivalSave.Capture(echo))).Restore();
                var fourth = resumed.TryFireManual(0.5, 0.5);
                Check("ECHO-RESUME", fourth.Snap.Echo && fourth.Snap.M1 == Motif.Heart && fourth.ManualPower == 1.5,
                    "fourth shot after loading");
                Run(resumed, 120);
                for (int i = 0; i < 3; i++) { resumed.TryFireManual(0.5, 0.5); Run(resumed, 120); }
                var eighth = resumed.TryFireManual(0.5, 0.5);
                Check("ECHO-ROTATE", eighth.Snap.M1 == Motif.Star && eighth.Snap.Echo, "even album rotation");
                var income = new Economy();
                income.AddCheers(1);
                for (int i = 0; i < 8; i++) income.EchoIncome();
                Check("ECHO-INCOME", income.Gold == 1 && income.Remainder == 0, "quarter seconds accumulate");
                var engineer = FestivalSave.Next(completed, Legacy.Engineer);
                var auto = UpgradeId.AutoLauncher;
                var normal = new GameSim();
                Check("ENGINEER-FREE", engineer.AutoCount == 1 && engineer.Eco.NextCost(auto) == normal.Eco.NextCost(auto)
                    && engineer.AutoBasePerSecond(1) == normal.AutoBasePerSecond(1) * 2, "free launcher and double auto");
                engineer.Eco.Gold = 100;
                engineer.Eco.GrantFreeLevel(UpgradeId.Petals);
                Check("ENGINEER-BUY", engineer.Eco.TryBuy(auto) && engineer.AutoCount == 2 &&
                    engineer.Eco.NextCost(auto) == UpgradeDefs.Get(auto).Cost(1), "only paid units raise cost");
                engineer.FinalCleared = true;
                var twice = FestivalSave.Next(engineer, Legacy.Engineer);
                Check("ENGINEER-STACK", twice.AutoCount == 2 && twice.AutoBonus == 2 && twice.Eco.NextCost(auto) ==
                    normal.Eco.NextCost(auto), "launchers stack, multiplier does not");
                var sample = Capture(twice);
                Run(twice, 200);
                Check("ENGINEER-SHOT", sample.Count > 0 && !sample[0].Shot.Manual &&
                    sample[0].Shot.AutoMult == 2 * AutoRules.MilestoneMult(2), "real auto shot");
            }

            // MOTIF: 후보 셋은 가진 모양을 빼고 결정적으로 뽑히고, 손 발사는 도감을 차례로 돈다. 도감 한 칸 +8%
            {
                var s = new GameSim { Jackpots = false };
                var c0 = s.MotifChoices();
                var c0b = s.MotifChoices();
                s.AddMotif(c0[0]);
                s.AddMotif(c0[2]); // 하트 + 별: 조합이 아니다
                var c1 = s.MotifChoices();
                bool excl = !c1.Contains(c0[0]) && !c1.Contains(c0[2]) && c1.Count == 3;
                var b = new List<BloomResult>();
                s.Bloomed += x => b.Add(x);
                var m = new List<Motif>();
                for (int i = 0; i < 3; i++)
                {
                    var shot = s.TryFireManual(ShellType.Red, 0.2 + 0.3 * i, 0.5);
                    m.Add(shot.Snap.M1);
                    Run(s, Rules.FlightTicks + 30);
                }
                bool rot = m[0] == c0[0] && m[1] == c0[2] && m[2] == c0[0];
                Check("MOTIF", c0.Count == 3 && string.Join(",", c0) == string.Join(",", c0b) && excl && rot && b[0].Cheers == 11,
                    $"first={string.Join(",", c0)} next={string.Join(",", c1)} rot={string.Join(",", m)} cheers={b[0].Cheers}");
            }

            // MANUALPOWER: 자동이 없으면 1, 자동 공연이 크면 손 발사도 함께 커진다
            {
                var s = new GameSim { Jackpots = false };
                double p0 = s.ManualPowerNow();
                s.Eco.Levels[(int)UpgradeId.AutoLauncher] = 25;
                double p1 = s.ManualPowerNow();
                Check("MANUALPOWER", p0 == 1.0 && p1 > 1.4, $"none={p0} auto25={p1:0.0}");
            }

            // MAGAZINE: 탄창 2단계 → 3발을 연사 간격(16틱)으로 몰아 쏘고, 넷째 발은 장전을 기다린다
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Magazine] = 2;
                Run(s, 69 * 2 + 2);
                int full = s.Charges;
                int fired = 0;
                for (int t = 0; t < 50; t++) { if (s.TryFireManual(0.2 + 0.2 * fired, 0.5) != null) fired++; Run(s, 1); }
                bool fourthWaits = fired == 3 && !s.ManualReady;
                Run(s, 69);
                Check("MAGAZINE", full == 3 && fourthWaits && s.ManualReady, $"full={full} fired={fired} readyAfter={s.ManualReady}");
            }

            // VOLLEY: 연발 2단계 → 방아쇠 한 번에 3발, 5틱 간격으로 퍼져 서로 3연쇄
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Volley] = 2;
                var b = Capture(s);
                int launched = 0;
                s.Launched += _ => launched++;
                s.TryFireManual(0.5, 0.5);
                Run(s, Rules.FlightTicks + 12);
                Check("VOLLEY", launched == 3 && b.Count == 3 && b[2].ChainN == 3, $"launched={launched} blooms={b.Count} chain={b.ElementAtOrDefault(2)?.ChainN}");
            }

            // AUTOCOLOR: 청록을 열면 버튼 하나로 빨강·청록이 번갈아 나간다
            {
                var s = new GameSim { Jackpots = false, CyanUnlocked = true };
                var a1 = s.TryFireManual(0.3, 0.5).Shell;
                Run(s, 70);
                var a2 = s.TryFireManual(0.5, 0.5).Shell;
                Run(s, 70);
                var a3 = s.TryFireManual(0.7, 0.5).Shell;
                Check("AUTOCOLOR", a1 == ShellType.Red && a2 == ShellType.Cyan && a3 == ShellType.Red, $"{a1},{a2},{a3}");
            }

            // FRENZY: 게이지가 차면 3초 폭주 · 탄창 무한 · 6틱 연사 · 점수 ×1.5
            {
                var s = new GameSim { Jackpots = false };
                s.Eco.Levels[(int)UpgradeId.Frenzy] = 1;
                bool started = false;
                s.FrenzyStarted += () => started = true;
                s.Heat = Rules.HeatMax + 1;
                Run(s, 1);
                var b = Capture(s);
                int fired = 0;
                for (int t = 0; t < 60; t++) { if (s.TryFireManual(0.2 + 0.06 * (fired % 10), 0.5) != null) fired++; Run(s, 1); }
                Run(s, Rules.FlightTicks + 5);
                bool ended = !s.InFrenzy || s.Tick < s.FrenzyUntil;
                Check("FRENZY", started && fired == 10 && b.Count == 10 && b[0].Cheers == 15 && ended, $"started={started} fired={fired} cheers0={b.ElementAtOrDefault(0)?.Cheers}");
            }

            // COMBO: 하트 + 토성 → 행성 하트. 재료 둘은 합쳐진 모양으로 피고, 조합 하나 +20%
            {
                var s = new GameSim { Jackpots = false };
                var none = s.AddMotif(Motif.Heart);
                bool hint = s.ComboCompletedBy(Motif.Saturn) == Motif.RingHeart;
                var made = s.AddMotif(Motif.Saturn);
                var show = s.ShowList();
                var b = Capture(s);
                var shot = s.TryFireManual(0.5, 0.5);
                Run(s, Rules.FlightTicks);
                // 100 × (1 + 0.08×2 + 0.2×1) = 136
                Check("COMBO", none.Count == 0 && hint && made.Count == 1 && made[0] == Motif.RingHeart && show.Count == 1 && shot.Snap.M1 == Motif.RingHeart && b[0].Cheers == 13,
                    $"made={string.Join(",", made)} show={string.Join(",", show)} m1={shot.Snap.M1} cheers={b.ElementAtOrDefault(0)?.Cheers}");
            }

            CheckFirstNight();
            CheckSpecialties();
            CheckFame();
            CheckShows();
            {
                var e = new Economy();
                int State(UpgradeId id) => Hud.Disclosure(e,UpgradeDefs.Get(id));
                Check("BUD-FIRST",State(UpgradeId.Petals)==2 && State(UpgradeId.Six)==1 && State(UpgradeId.Halo)==0,"no hints beyond next");
                Check("BUD-ONE",State(UpgradeId.Prism)==1 && State(UpgradeId.Craftsmen)==0,"one workshop bud");
                e.GrantFreeLevel(UpgradeId.Petals);
                Check("BUD-OPEN", State(UpgradeId.Six)==2 && State(UpgradeId.Halo)==1 && State(UpgradeId.Saturn)==0,"open without gold");
                e.AddCheers(1140);
                Check("BUD-SPLIT",State(UpgradeId.Craftsmen)==2,"workshop");
            }
            foreach (var l in log) Debug.Log("[FwTests] " + l);
            Debug.Log($"[FwTests] {(fails == 0 ? "ALL PASSED" : fails + " FAILED")} ({log.Count} checks)");
            return fails == 0;
        }

        static void CheckShows()
        {
            var sim = new GameSim();
            var e = sim.Eco;
            e.Gold=10000000;
            var old=FestivalSave.Capture(sim);
            System.Array.Resize(ref old.levels,(int)UpgradeId.Saturn);
            Check("SHOW-OLD",old.Restore().Eco.PinnedShow==0 && !e.TryBuy(UpgradeId.Saturn),"old save, no parent");
            foreach(var id in Specialty.Roots) e.GrantFreeLevel(id);
            for (int k=0;k<12;k++)
            {
                var id = UpgradeId.Saturn+k;
                e.Night=UpgradeDefs.Get(id).UnlockNight;
                bool ok = e.TryBuy(id) && !e.TryBuy(id) && e.Equip(id);
                var snap=sim.CurrentSnapshot();
                var restored=FestivalSave.Capture(sim).Restore().Eco;
                ok &= restored.PinnedShow==k+1 && e.Equip(id) && e.PinnedShow==0 && snap.Show==k+1;
                ok &= e.ShowFor(k%4)==k+1 && e.ShowFor(k%4+1)==k/4*4+1;
                Check("SHOW-"+id,ok,"pin, resume, rotate");
            }
        }

        static void CheckFame()
        {
            var sim = new GameSim();
            var e = sim.Eco;
            e.Gold = 1000000000;
            var id = UpgradeId.Prism;
            bool locked = !e.TryBuy(id);
            e.AddCheers(NightDefs.Target[1]);
            Check("FAME-1", locked && e.Night==1 && e.Standing==2 && e.TryBuy(id) && !e.TryBuy(id), "reputation before reward");
            e.AddCheers(Economy.WorkshopGoal(1)-e.TotalCheers);
            Check("FAME-2", e.TryBuy(id) && !e.SelectPattern(1), "fractional unlock");
            e.AddCheers(NightDefs.Target[9]);
            for(int i=0;i<4;i++) while(e.Levels[(int)id+i]<6 && e.TryBuy(id+i)) {}
            var shot = sim.CurrentSnapshot();
            Check("FAME-3", shot.Pattern==2 && e.SelectPattern(1) && sim.CurrentSnapshot().Pattern==1 && shot.Pattern==2, "pattern snapshot");
            Check("FAME-4", FestivalSave.Capture(sim).Restore().Eco.ChosenPattern==1 && e.SelectPattern(0) && e.Pattern==2, "pin and release");
        }

        static void CheckSpecialties()
        {
            var sim = new GameSim();
            var e = sim.Eco;
            e.Gold = 100000000;
            foreach (var root in Specialty.Roots) e.GrantFreeLevel(root);
            foreach (var d in UpgradeDefs.All.Where(x => UpgradeDefs.IsSpecialty(x.Id)))
            {
                e.Night = d.UnlockNight-1;
                bool locked = !e.TryBuy(d.Id);
                e.Night++;
                var before = sim.CurrentSnapshot();
                bool bought = e.TryBuy(d.Id) && !e.TryBuy(d.Id) && e.Style == Specialty.Style(d.Id);
                var after = sim.CurrentSnapshot();
                bool snap = before.Get(d.Id)==0 && after.Get(d.Id)==1;
                Check("SPECIALTY-"+d.Id, locked && bought && snap && d.CapAt(10)==3, d.Name);
            }
            var restored = FestivalSave.Capture(sim).Restore();
            Check("SPECIALTY-SAVE", restored.Eco.Levels.SequenceEqual(e.Levels) && restored.Eco.Style==e.Style,"all 12");
            bool equip = e.Equip(UpgradeId.Halo);
            var orbit = sim.CurrentSnapshot();
            e.Equip(UpgradeId.Willow);
            var rain = sim.CurrentSnapshot();
            Check("SPECIALTY-STYLE", equip && Specialty.Bonus(orbit,false,6,true)>1.5 &&
                Specialty.Bonus(rain,false,6,true)==1 && Specialty.Bonus(rain,true,3,false)>1 &&
                BurstLook.From(orbit).Coda==2 && Specialty.Level(rain,UpgradeId.OrbitReach)==0, "equipped only");
            var old = FestivalSave.Capture(new GameSim { Night=3 });
            old.levels = new int[(int)UpgradeId.OrbitReach];
            old.levels[(int)UpgradeId.Radius] = 8;
            old.total = old.cheers = 690000;
            var legacy = FestivalSave.Capture(old.Restore()).Restore();
            bool kept = legacy.GoalReached && legacy.Eco.RadiusLevel==8 && legacy.NightTarget==690000;
            legacy.AdvanceNight();
            Check("OLD-GOAL", kept && legacy.Eco.GoalTotal==NightDefs.Target[4],"keep current, then migrate");
        }

        static void CheckFirstNight()
        {
            var sim = new GameSim();
            var e = sim.Eco;
            e.Gold = 10000;
            foreach (var id in new[] { UpgradeId.Petals, UpgradeId.Six, UpgradeId.Halo, UpgradeId.Radius, UpgradeId.Layer2 })
                Check("HINT-" + id, e.NextStep(UpgradeId.Layer2) == id && e.TryBuy(id), "layered route");
            Check("HINT-DONE", e.NextStep(UpgradeId.Layer2) == null && e.Special, "layered");
            var alt = new Economy { Gold = 1000 };
            alt.TryBuy(UpgradeId.Petals);
            Check("HINT-TRAIL", alt.NextStep(UpgradeId.Glitter) == UpgradeId.Trail &&
                alt.NextStep(UpgradeId.Willow) == UpgradeId.Trail && alt.TryBuy(UpgradeId.Trail) &&
                alt.NextStep(UpgradeId.Glitter) == UpgradeId.Tip &&
                alt.NextStep(UpgradeId.Willow) == UpgradeId.LongTrail, "alternate routes");
            e.AddCheers(120);
            Check("SEAT-5", e.NextSeat() == UpgradeId.Mat && e.TryBuy(UpgradeId.Mat) &&
                e.Guests == 6 && e.NextSeat() == null, "waiting guest enters");
            e.AddCheers(1163);
            Check("SEAT-10", e.NextSeat() == UpgradeId.Market && e.TryBuy(UpgradeId.Market) &&
                e.Guests == 25 && e.NextSeat() == UpgradeId.Boat, "boat unlocked by cumulative cheers");
            Check("DUST-EDGE", NightRules.NextDustAt(1283, 1140) == 2457 &&
                NightRules.Stardust(2456, 1140) == 0 && NightRules.Stardust(2457, 1140) == 1, "first dust");
            foreach (var target in NightDefs.Target)
            {
                if (target <= 0) continue;
                long next = NightRules.NextDustAt(target * 10, target);
                Check("DUST-" + target, NightRules.Stardust(next - 1, target) == 3 &&
                    NightRules.Stardust(next, target) == 4, "exact threshold");
            }
            sim.CheckProgress();
            long gold = e.Gold;
            var reward = sim.AdvanceNight();
            var snap = FestivalSave.Capture(sim, reward, new[] { 1, 2 });
            string path = Path.Combine(Application.temporaryCachePath, "fw-" + Guid.NewGuid() + ".json");
            try
            {
                snap.WriteTo(path);
                var read = JsonUtility.FromJson<FestivalSave>(File.ReadAllText(path));
                var restored = read.Restore();
                Check("PENDING", read.pendingNight.Night == 1 && read.pendingNight.Cheers == 1283 &&
                    read.pendingForms.Length == 2 && restored.Night == 2 && restored.NightsCleared == 1 &&
                    restored.Eco.Gold == gold && restored.Eco.NextSeat() == UpgradeId.Boat &&
                    string.Join(",", restored.MotifChoices()) == string.Join(",", sim.MotifChoices()), "same choices and reward");
                var m = restored.MotifChoices()[0];
                restored.AddMotif(m);
                FestivalSave.Capture(restored).WriteTo(path);
                var chosen = JsonUtility.FromJson<FestivalSave>(File.ReadAllText(path));
                var done = chosen.Restore();
                done.AddMotif(m);
                Check("PICK-ONCE", chosen.pendingNight.Night == 0 && done.Motifs.Count == 1 &&
                    done.NightsCleared == 1 && done.Eco.Gold == gold, "no duplicate");
                Check("BACKUP", JsonUtility.FromJson<FestivalSave>(File.ReadAllText(path + ".bak")).pendingNight.Night == 1, "previous snapshot");
                snap.ResetWithBackup(path);
                var fresh = JsonUtility.FromJson<FestivalSave>(File.ReadAllText(path));
                var backups = Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(path) + ".reset-*");
                Check("RESET", fresh.Restore().Night == 1 && fresh.total == 0 && fresh.gold == 0 &&
                    fresh.pendingNight.Night == 0 && fresh.dust == 0, "clean start");
                fresh.WriteTo(path);
                Check("RESET-BACKUP", backups.Length == 1 && File.ReadAllText(backups[0]) == JsonUtility.ToJson(snap),
                    "pending reward snapshot survives autosave");
                bool failed = false;
                string original = File.ReadAllText(path);
                Directory.CreateDirectory(path + ".tmp");
                try { snap.ResetWithBackup(path); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { failed = true; }
                Check("WRITE-FAIL", failed && File.ReadAllText(path) == original, "original preserved");
                read.levels[0] = -1;
                bool rejected = false;
                try { read.Restore(); } catch (InvalidDataException) { rejected = true; }
                Check("INVALID-SAVE", rejected, "negative upgrade");
                bool broken = false;
                try { JsonUtility.FromJson<FestivalSave>("{").Restore(); }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidDataException) { broken = true; }
                Check("TRUNCATED", broken, "truncated file rejected");
                var old = JsonUtility.FromJson<FestivalSave>("{\"version\":1,\"night\":1,\"levels\":[],\"motifs\":[],\"gifts\":[]}");
                Check("V1", old.pendingNight.Night == 0 && old.Restore().Night == 1, "legacy save");
            }
            finally
            {
                if (Directory.Exists(path + ".tmp")) Directory.Delete(path + ".tmp");
                File.Delete(path);
                File.Delete(path + ".bak");
                foreach (var file in Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(path) + ".reset-*"))
                    File.Delete(file);
            }
        }

        public static void RunBatch()
        {
            bool ok = RunAll();
            System.IO.File.WriteAllLines("Logs/fwtests.txt", log);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static long Sum(List<BloomResult> b)
        {
            long t = 0;
            foreach (var r in b) t += r.Cheers;
            return t;
        }
    }

    static class ListExt
    {
        public static T ElementAtOrDefault<T>(this List<T> l, int i) where T : class => i < l.Count ? l[i] : null;
    }
}
