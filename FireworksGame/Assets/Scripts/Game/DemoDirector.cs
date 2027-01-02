using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 검증용 자동 연출: 실행 인수 -fwdemo [-fwshots 폴더]. 정해진 발사를 재생하며 화면을 캡처하고 종료한다.
    /// 일반 실행에는 붙지 않는다.
    /// </summary>
    public sealed class DemoDirector : MonoBehaviour
    {
        GameController gc;
        string dir;
        StreamWriter log;
        float fpsAcc;
        int fpsFrames;
        float worstDt;

        public static bool Requested() => Array.IndexOf(Environment.GetCommandLineArgs(), "-fwdemo") >= 0;

        public static bool RecoveryCheck => Application.isBatchMode && FestivalSave.Playtest && !Requested() &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-fwrecoverycheck") >= 0;
        static int recoveryStep;

        public static void PrepareRecovery()
        {
            if (!RecoveryCheck || recoveryStep != 0) return;
            var sim = new GameSim();
            sim.Eco.AddCheers(sim.NightTarget);
            sim.CheckProgress();
            var reward = sim.AdvanceNight();
            sim.Eco.Gold = 375;
            FestivalSave.Capture(sim, reward, new[] { 1 }).WriteTo(FestivalSave.FileName + ".bak");
            File.WriteAllText(FestivalSave.FileName, "{");
        }

        IEnumerator CheckRecovery()
        {
            yield return null;
            string path = FestivalSave.FileName;
            if (recoveryStep == 0)
            {
                Shot("recovery");
                bool safe = !gc.enabled && gc.Sim.Tick == 0 && File.ReadAllText(path) == "{";
                recoveryStep++;
                log.Close();
                if (!safe || !ClickButton("ApplyRecovery")) Application.Quit(1);
                yield break;
            }
            bool ok = gc.enabled && gc.Sim.Night == 2 && gc.Sim.Eco.Gold >= 375 && gc.Sim.NightsCleared == 1;
            if (recoveryStep == 1)
            {
                yield return new WaitForSecondsRealtime(2.1f);
                Shot("reward");
                ok &= hud.PickOpen && SaveReview.Inspect(path).Data.pendingNight.Night == 1;
                Directory.CreateDirectory(path + ".tmp");
                hud.PickKey(0);
                yield return null;
                Shot("write_failed");
                ok &= !hud.PickOpen && gc.Sim.Motifs.Count == 1 && SaveReview.Inspect(path).Data.pendingNight.Night == 1;
                // Let the pending evolution open and verify it cannot cover RetrySave.
                yield return new WaitForSecondsRealtime(2f);
                ok &= hud.PickOpen;
                Directory.Delete(path + ".tmp");
                ok &= ClickButton("RetrySave") && SaveReview.Inspect(path).Data.pendingNight.Night == 0;
                recoveryStep++;
                log.Close();
                if (!ok) { Application.Quit(1); yield break; }
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                yield break;
            }
            if (recoveryStep == 2)
            {
                ok &= !hud.PickOpen && gc.Sim.Motifs.Count == 1;
                yield return new WaitForSecondsRealtime(3.2f);
                Shot("evolution");
                ok &= hud.PickOpen && SaveReview.Inspect(path).Data.pendingForms.Length == 1;
                hud.PickKey(0);
                ok &= !hud.PickOpen && SaveReview.Inspect(path).Data.pendingForms.Length == 0;
                recoveryStep++;
                log.Close();
                if (!ok) { Application.Quit(1); yield break; }
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                yield break;
            }
            yield return new WaitForSecondsRealtime(1.9f);
            ok &= !hud.PickOpen && gc.Sim.Motifs.Count == 2;
            Shot("resume");
            log.WriteLine(ok ? "RECOVERY PASS" : "RECOVERY FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        public static bool ResetCheck => Application.isBatchMode && FestivalSave.Playtest && !Requested() &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-fwresetcheck") >= 0;
        public static bool FinaleTrial => FestivalSave.Playtest && !Requested() &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-fwfinale") >= 0;
        static bool trialStarted;
        static Legacy trialGift;
        static bool restarting;
        Hud hud;

        IEnumerator PreviewFinale()
        {
            yield return null;
            var sim = gc.Sim;
            if (restarting)
            {
                bool fresh = sim.Night == 1 && !sim.FinalCleared && !hud.LegacyOpen &&
                    sim.AutoCount == (trialGift == Legacy.Engineer ? 1 : 0) &&
                    sim.Eco.Gifts[(int)trialGift] == 1 && sim.HasMotif(Motif.Heart) && sim.HasMotif(Motif.Saturn);
                yield return new WaitForSeconds(0.35f);
                if (trialGift == Legacy.Echo)
                {
                    for (int i = 0; i < 3; i++) yield return Fire(ShellType.Red, 0.5, 0.5);
                    yield return new WaitForSeconds(0.85f);
                    var echo = hud.GetComponentInChildren<Canvas>().transform.Find("BottomRight/Echo");
                    fresh &= echo.GetComponent<Text>().text.Contains("다음 발");
                }
                Shot("restart");
                hud.OpenDrawer(true);
                yield return null;
                Shot("legacy_tree");
                log.WriteLine("gift=" + trialGift);
                log.WriteLine(fresh ? "FINALE PASS" : "FINALE FAIL");
                log.Close();
                Application.Quit(fresh ? 0 : 1);
                yield break;
            }
            trialStarted = true;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-fwfinale") + 1;
            PathStyle style = index < args.Length && args[index] == "Rain" ? PathStyle.Rain :
                index < args.Length && args[index] == "Gold" ? PathStyle.Gold : PathStyle.Orbit;
            sim.Night = NightDefs.Target.Length - 1;
            sim.NightsCleared = sim.Night - 1;
            sim.FirstCompletionGranted = true;
            foreach (var id in new[] { UpgradeId.Petals, UpgradeId.Six, UpgradeId.Halo, UpgradeId.Glitter,
                UpgradeId.Willow, UpgradeId.Mat, UpgradeId.Market }) SetLv(id, 1);
            sim.Eco.Style = style;
            sim.AddMotif(Motif.Heart);
            sim.AddMotif(Motif.Saturn);
            sim.Eco.AddCheers(sim.NightTarget * 3);
            sim.CheckProgress();
            yield return new WaitForSeconds(2.4f);
            if (!Application.isBatchMode)
            {
                if (sim.GoalReached && !hud.DrawerOpen && !hud.PickOpen && !gc.FinalePlaying) gc.NextNight();
                yield break;
            }
            bool film = Array.IndexOf(args, "-fwreel") >= 0;
            if (film) Time.captureFramerate = 30;
            bool ok = ClickButton("Next") && gc.FinalePlaying;
            long gold = sim.Eco.Gold, total = sim.Eco.TotalCheers;
            int dust = sim.Stardust;
            int frame = 0;
            float start = Time.time;
            var snapshot = JsonUtility.FromJson<FestivalSave>(File.ReadAllText(FestivalSave.FileName)).Restore();
            ok &= snapshot.FinalCleared && snapshot.FinaleStyle == style && snapshot.Stardust == dust;
            bool middle = false, last = false;
            while (gc.FinalePlaying && Time.time - start < 13f)
            {
                if (film) Shot("frame_" + frame.ToString("0000"));
                if (!middle && Time.time - start >= 5.2f) { Shot("dance"); middle = true; }
                if (!last && Time.time - start >= 8.25f) { Shot("final"); last = true; }
                frame++;
                yield return null;
            }
            Time.captureFramerate = 0;
            yield return null;
            Shot("choice");
            ok &= middle && last && hud.LegacyOpen && ClickButton("Replay") && gc.FinalePlaying;
            yield return new WaitForSeconds(0.6f);
            ok &= ClickButton("SkipFinale") && hud.LegacyOpen && sim.Eco.Gold == gold &&
                sim.Eco.TotalCheers == total && sim.Stardust == dust && sim.NightsCleared == sim.Night;
            yield return null;
            ok &= ClickButton("Stay") && !hud.LegacyOpen;
            yield return new WaitForSeconds(0.4f);
            ok &= ClickButton("Settlement") && hud.LegacyOpen;
            yield return new WaitForSecondsRealtime(0.2f);
            Shot("reopened");
            yield return null;
            log.WriteLine($"style={style} frames={frame} replayAndSkip={ok} dust={dust}");
            log.Close();
            restarting = ok;
            trialGift = style == PathStyle.Orbit ? Legacy.Engineer : style == PathStyle.Rain ? Legacy.Echo : Legacy.Patron;
            if (!ok || !ClickButton("Gift" + (int)trialGift)) { Debug.LogWarning("Gift selection failed"); Application.Quit(1); }
            yield return new WaitForSecondsRealtime(4);
            Application.Quit(1);
        }

        IEnumerator CheckOptions()
        {
            yield return null;
            GameOptions.RestoreDefaults();
            gc.SetPaused(true);
            yield return new WaitForSecondsRealtime(.35f);
            Shot("defaults");
            long tick = gc.Sim.Tick;
            bool ok = ClickButton("MasterNext") && Mathf.Approximately(AudioListener.volume,.72f);
            ok &= ClickButton("MasterNext") && AudioListener.volume == 0;
            ok &= ClickButton("MasterPrev") && ClickButton("EffectsPrev") && ClickButton("AmbiencePrev");
            ok &= ClickButton("BrightnessPrev") && ClickButton("BrightnessPrev") && ClickButton("ReduceFlashesNext");
            ok &= ClickButton("WindowedNext");
            yield return new WaitForSecondsRealtime(.4f);
            ok &= ClickButton("ResolutionNext");
            yield return new WaitForSecondsRealtime(.4f);
            Shot("options");
            yield return null;
            GameOptions.Load();
            ok &= gc.Sim.Tick == tick && GameOptions.Get(Option.Master) == 3 &&
                GameOptions.Get(Option.Effects) == 9 && GameOptions.Get(Option.Ambience) == 9 &&
                DisplayMode.Windowed && GameOptions.Get(Option.Resolution) == 1 &&
                FireworkRenderer.I.Reduced && Mathf.Approximately(FireworkRenderer.I.Brightness,.8f);
            log.WriteLine($"Settings read back ok={ok}, master={AudioListener.volume}, brightness={FireworkRenderer.I.Brightness}");
            ok &= ClickButton("Resume") && !AudioListener.pause && Time.timeScale == 1;
            yield return Fire(ShellType.Red,.5,.4);
            yield return new WaitForSeconds(1);
            Shot("reduced");
            ok &= gc.Sim.Eco.TotalCheers == 10;
            gc.SetPaused(true);
            yield return null;
            log.WriteLine($"Before defaults ok={ok} size={Screen.width}x{Screen.height} mode={Screen.fullScreenMode}");
            ok &= ClickButton("DefaultOptions");
            yield return new WaitForSecondsRealtime(.35f);
            GameOptions.Load();
            ok &= !DisplayMode.Windowed && GameOptions.Get(Option.Resolution) == 0 &&
                !FireworkRenderer.I.Reduced && Mathf.Approximately(AudioListener.volume,.42f) &&
                GameOptions.Get(Option.Effects) == 10 && GameOptions.Get(Option.Ambience) == 10;
            if (!ok) GameOptions.RestoreDefaults();
            gc.SetPaused(false);
            log.WriteLine(ok ? "OPTIONS PASS" : "OPTIONS FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator CheckReset()
        {
            yield return null;
            if (restarting)
            {
                bool clean = gc.Sim.Night == 1 && gc.Sim.Eco.Gold == 0 && gc.Sim.Eco.TotalCheers == 0 &&
                    !AudioListener.pause && Time.timeScale == 1f && !hud.ConfirmingReset;
                log.WriteLine(clean ? "RESET PASS" : "RESET FAIL");
                log.Close();
                Application.Quit(clean ? 0 : 1);
                yield break;
            }
            gc.Sim.Eco.Gold = 456;
            gc.Sim.Eco.AddCheers(120);
            gc.SetPaused(true);
            yield return null;
            Shot("pause");
            bool ok = ClickButton("Reset") && hud.ConfirmingReset;
            yield return null;
            Shot("confirm");
            ok &= ClickButton("CancelReset") && !hud.ConfirmingReset && gc.Sim.Eco.TotalCheers == 120;
            ok &= ClickButton("Reset") && hud.ConfirmingReset;
            restarting = ok;
            log.Close();
            if (!ok || !ClickButton("ConfirmReset")) Application.Quit(1);
            yield return new WaitForSecondsRealtime(4);
            Application.Quit(1);
        }

        void SetLv(UpgradeId id, int lv) => gc.Sim.Eco.Levels[(int)id] = lv;

        public void Init(GameController g, Hud h)
        {
            gc = g;
            hud = h;
            var args = Environment.GetCommandLineArgs();
            if (FinaleTrial && !Application.isBatchMode)
            {
                if (!trialStarted) StartCoroutine(PreviewFinale());
                return;
            }
            int i = Array.IndexOf(args, "-fwshots");
            dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "shots");
            Directory.CreateDirectory(dir);
            log = new StreamWriter(Path.Combine(dir, "demo_log.txt"), FinaleTrial && restarting);
            gc.InputLocked = true;
            gc.AutoPick = !RecoveryCheck;
            Application.runInBackground = true;
            StartCoroutine(GameOptions.Checking ? CheckOptions() : RecoveryCheck ? CheckRecovery() : FinaleTrial ? PreviewFinale() : ResetCheck ? CheckReset() : Run());
        }

        void Update()
        {
            fpsAcc += Time.unscaledDeltaTime;
            fpsFrames++;
            if (Time.frameCount > 30) worstDt = Mathf.Max(worstDt, Time.unscaledDeltaTime);
        }

        void Shot(string name)
        {
            string path = Path.Combine(dir, name + ".png");
            // A hidden Windows swap chain can return black frames. Capture the same
            // viewport through the camera after measuring the normal overlay.
            bool layout = Array.IndexOf(Environment.GetCommandLineArgs(), "-fwlayout") >= 0;
            if (Application.isBatchMode || layout)
            {
                var camera = Camera.main;
                var canvas = hud.GetComponentInChildren<Canvas>();
                var oldMode = canvas.renderMode;
                bool small = Array.IndexOf(Environment.GetCommandLineArgs(), "-fw720") >= 0;
                var target = RenderTexture.GetTemporary(layout ? Screen.width : small ? 1280 : 1600,
                    layout ? Screen.height : small ? 720 : 900, 24);
                var oldTarget = RenderTexture.active;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.1f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, frame.EncodeToPNG());
                Destroy(frame);
                canvas.renderMode = oldMode;
                camera.targetTexture = null;
                RenderTexture.active = oldTarget;
                RenderTexture.ReleaseTemporary(target);
            }
            else ScreenCapture.CaptureScreenshot(path);
            var fx = FireworkRenderer.I;
            log.WriteLine($"{name}: t={Time.time:0.00} cheers={gc.Sim.Eco.NightCheers} gold={gc.Sim.Eco.Gold} rem={gc.Sim.Eco.Remainder} stars={fx.ActiveStars} quads={fx.QuadsDrawn}");
            log.Flush();
        }

        IEnumerator Fire(ShellType s, double u, double v)
        {
            gc.ForceAim(u, v);
            while (!gc.Sim.ManualReady) yield return null;
            gc.FireNow(s, u, v);
        }

        /// <summary>불꽃 갈래 단계 합계를 n으로 맞춘다 (꽃잎 → 크기 → 꼬리 → 한 번 사는 칸 순).</summary>
        void SetBloomScore(int n)
        {
            foreach (var id in new[] { UpgradeId.Six, UpgradeId.Halo, UpgradeId.Tip, UpgradeId.LongTrail, UpgradeId.Willow })
                SetLv(id, 0);
            int p = Math.Min(n, 10); n -= p;
            int r = Math.Min(n, 8); n -= r;
            int t = Math.Min(n, 6); n -= t;
            SetLv(UpgradeId.Petals, p); SetLv(UpgradeId.Radius, r); SetLv(UpgradeId.Trail, t);
            UpgradeId[] once = { UpgradeId.Layer2, UpgradeId.Glitter, UpgradeId.Split, UpgradeId.Crown };
            foreach (var id in once) { SetLv(id, n > 0 ? 1 : 0); n--; }
        }

        IEnumerator Forms()
        {
            yield return new WaitForSeconds(2f);
            gc.Sim.CyanUnlocked = true;
            gc.Sim.Night = 10;
            // 1) 꽃 등급: 모양 없이 기본 꽃만
            gc.Sim.Motifs.Clear();
            for (int f = 0; f < Skills.FormAt.Length; f++)
            {
                SetBloomScore(Skills.FormAt[f]);
                SetLv(UpgradeId.Value, f * 5);
                yield return Fire(ShellType.Red, 0.5, 0.55);
                yield return new WaitForSeconds(0.75f + 0.55f);
                Shot("tier" + f + "_" + Skills.Form(gc.Sim.Eco.Levels));
                yield return new WaitForSeconds(1.9f);
            }
            // 2) 도감 모양: 등급 3(금빛 모란) 위에 하나씩
            SetBloomScore(Skills.FormAt[3]);
            for (int m = 1; m <= MotifDefs.Count; m++)
            {
                gc.Sim.Motifs.Clear();
                gc.Sim.Motifs.Add((Motif)m);
                var shell = m % 2 == 0 ? ShellType.Cyan : ShellType.Red;
                yield return Fire(shell, 0.5, 0.55);
                float wait = (Motif)m == Motif.Willow || (Motif)m == Motif.Palm || (Motif)m == Motif.Jellyfish ? 1.15f : (Motif)m == Motif.Crossette ? 0.8f : 0.6f;
                yield return new WaitForSeconds(0.75f + wait);
                Shot("motif" + m.ToString("00") + "_" + (Motif)m);
                yield return new WaitForSeconds(1.9f);
            }
            // 2b) 조합 진화: 열 가지
            for (int i = 0; i < ComboDefs.Count; i++)
            {
                var cm = ComboDefs.Result[i];
                gc.Sim.Motifs.Clear();
                gc.Sim.Combos.Clear();
                gc.Sim.Combos.Add(cm);
                yield return Fire(i % 2 == 0 ? ShellType.Red : ShellType.Cyan, 0.5, 0.55);
                float wait = cm == Motif.GoldFall || cm == Motif.DeepJelly || cm == Motif.MeteorShower ? 1.2f : cm == Motif.CrossStar ? 0.95f : 0.65f;
                yield return new WaitForSeconds(0.75f + wait);
                Shot("combo" + (i + 1).ToString("00") + "_" + cm);
                yield return new WaitForSeconds(2.2f);
            }
            gc.Sim.Combos.Clear();
            // 3) 만개: 두 모양이 한 번에
            SetBloomScore(Skills.FormAt[6]);
            gc.Sim.Motifs.Clear();
            gc.Sim.Motifs.Add(Motif.Heart); gc.Sim.Motifs.Add(Motif.Galaxy);
            yield return Fire(ShellType.Red, 0.5, 0.55);
            yield return new WaitForSeconds(0.75f + 0.65f);
            Shot("full_bloom_two");
            log.WriteLine($"avg_fps={fpsFrames / Mathf.Max(0.001f, fpsAcc):0.0} worst_frame_ms={worstDt * 1000f:0.0}");
            log.Close();
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }

        // UI를 직접 레이캐스트해 투명 패널 등에 가려진 버튼도 검출한다.
        bool ClickButton(string name)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var b in hud.GetComponentsInChildren<Button>())
            {
                if (b.name != name && !(b.name=="Fill" && b.transform.parent.name=="Node "+name)) continue;
                var rt = (RectTransform)b.transform;
                var pointer = new PointerEventData(EventSystem.current) {
                    position = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center))
                };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                if (hits.Count == 0 || hits[0].gameObject != b.gameObject)
                {
                    Debug.LogWarning("Click blocked: " + name + " by " + (hits.Count == 0 ? "nothing" : hits[0].gameObject.name));
                    return false;
                }
                return ExecuteEvents.Execute(b.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            }
            return false;
        }

        IEnumerator FirstNight()
        {
            var e = gc.Sim.Eco;
            yield return new WaitForSeconds(0.5f);
            yield return Fire(ShellType.Red, 0.45, 0.5);
            yield return new WaitForSeconds(1.05f);
            Shot("00_manual");
            yield return new WaitForSeconds(0.25f);
            e.Gold = 500;
            gc.Buy(UpgradeId.Petals);
            e.AddCheers(110);
            yield return null;
            yield return null;
            bool ok = ClickButton("UpgradeTag") && hud.DrawerOpen;
            yield return null;
            var node = hud.GetComponentInChildren<Canvas>().transform.Find("Tree/Viewport/Area/Node Mat/Fill");
            if (node != null) ExecuteEvents.Execute(node.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSeconds(0.4f);
            Shot("01_seats");
            long before=e.Gold;
            ok &= node!=null && ClickButton("Mat") && e.Gold==before && e.Levels[(int)UpgradeId.Mat]==0;
            yield return null;
            yield return new WaitForSeconds(.24f);
            ok &= ClickButton("Purchase") && e.Levels[(int)UpgradeId.Mat]==1;
            yield return new WaitForSeconds(1.3f);
            Shot("02_route");
            ok &= ClickButton("Close") && !hud.DrawerOpen;
            yield return null;
            ok &= gc.Sim.Pending.Count == 0;
            e.AddCheers(1327 - e.NightCheers);
            gc.Sim.CheckProgress();
            yield return new WaitForSeconds(0.6f);
            var dust = hud.GetComponentInChildren<Canvas>().transform.Find("NextNight/Dust");
            ok &= dust != null && dust.GetComponent<Text>().text.Contains(UiKit.Num(NightRules.NextDustAt(e.NightCheers, gc.Sim.NightTarget) - e.NightCheers));
            Shot("03_goal");
            ok &= hud.NextNightVisible && e.Guests < 25 && !e.Special;
            ok &= ClickButton("More") && !hud.NextNightVisible;
            yield return null;
            ok &= ClickButton("Settlement") && hud.NextNightVisible;
            yield return null;
            ok &= ClickButton("Next");
            yield return new WaitForSeconds(3.6f);
            ok &= gc.Sim.Night == 2 && !hud.PickOpen;
            Shot("04_night2");
            log.WriteLine(ok ? "FIRST NIGHT PASS" : "FIRST NIGHT FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        static Rect ScreenBounds(Transform item)
        {
            var corners = new Vector3[4];
            ((RectTransform)item).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        IEnumerator LayoutReview()
        {
            gc.AutoPick = false;
            yield return new WaitForSeconds(0.6f);
            var root = hud.GetComponentInChildren<Canvas>().transform;
            log.WriteLine($"window {Screen.width}x{Screen.height} {Screen.fullScreenMode}");
            var e = gc.Sim.Eco;
            gc.Sim.Night = 9;
            SetBloomScore(13);
            SetLv(UpgradeId.Glitter, 1);
            SetLv(UpgradeId.Market, 1);
            SetLv(UpgradeId.Mat, 1);
            SetLv(UpgradeId.Ignite, 5);
            e.Gold = 1000000000000000L;
            e.AddCheers(2_500_000_000_000L);
            gc.Sim.CyanUnlocked = true;
            bool ok = true;
            bool Fits(string path)
            {
                var item = root.Find(path);
                if (!item || !item.gameObject.activeInHierarchy) return false;
                Rect b = ScreenBounds(item);
                bool fits = b.width > 1 && b.height > 1 && b.xMin >= -1 && b.yMin >= -1 &&
                    b.xMax <= Screen.width + 1 && b.yMax <= Screen.height + 1;
                if (!fits) log.WriteLine($"Offscreen {path} {b}");
                return fits;
            }
            float maxError = 0;
            foreach (int count in new[] { 30, 60 })
            {
                for (int i = gc.Sim.AutoCount; i < count; i++) gc.Buy(UpgradeId.AutoLauncher);
                yield return new WaitForSeconds(3.4f);
                ok &= gc.Sim.AutoCount == count;
                foreach (var aim in new[] { new Vector2(0.5f,0.5f), Vector2.up, Vector2.one, new Vector2(0.5f,1) })
                {
                    yield return Fire(ShellType.Red, aim.x, aim.y);
                    yield return new WaitForSeconds(0.98f);
                    hud.Toast("연쇄 기회  ·  발사");
                    hud.Banner("5연쇄!", "×2.5  ·  최고 배율", UiKit.Mint, 1f);
                    yield return new WaitForSeconds(0.18f);
                    Canvas.ForceUpdateCanvases();
                    var counters = root.Find("TopLeft").GetComponentsInChildren<Text>();
                    ok &= counters.Length >= 4;
                    foreach (var a in counters)
                        foreach (var b in counters)
                            if (a != b && a.text.Length>0 && b.text.Length>0 && ScreenBounds(a.transform).Overlaps(ScreenBounds(b.transform)))
                            {
                                log.WriteLine($"Overlap {a.name} {b.name}");
                                ok = false;
                            }
                    var ring = root.Find("Reticle");
                    Vector2 point = ring.position;
                    ok &= ring.gameObject.activeInHierarchy && !root.Find("Toast").GetComponent<Text>().enabled;
                    ok &= Fits("Banner") && !ScreenBounds(ring).Overlaps(ScreenBounds(root.Find("Banner")));
                    foreach (float z in PerfSpace.DepthZ)
                        maxError = Mathf.Max(maxError, Vector2.Distance(point,
                            gc.Perf.WorldToScreen(gc.Perf.SkyToWorld(aim.x, aim.y, z))));
                    if (!gc.Perf.ViewportToSky(Camera.main.ScreenToViewportPoint(point), out var back) ||
                        Vector2.Distance(back, aim) > 0.001f) ok = false;
                    Shot($"auto{count}_{aim.x*2:0}_{aim.y*2:0}");
                    yield return null;
                }
            }
            log.WriteLine($"auto={gc.Sim.AutoCount} maxErrorPx={maxError:F3} aimChecks={ok}");
            ok &= maxError < 1f;
            hud.SetHidden(true);
            yield return null;
            ok &= !root.GetComponent<CanvasGroup>().blocksRaycasts;
            hud.SetHidden(false);
            gc.ForceAim(0.5, 0.5);
            e.AddCheers(gc.Sim.NightTarget);
            gc.Sim.CheckProgress();
            yield return new WaitForSeconds(0.45f);
            Canvas.ForceUpdateCanvases();
            ok &= Fits("NextNight/Dust") && Fits("NextNight/Next") && Fits("NextNight/More") &&
                !ScreenBounds(root.Find("NextNight")).Overlaps(ScreenBounds(root.Find("Banner")));
            Shot("goal");
            yield return null;
            ok &= hud.NextNightVisible && ClickButton("UpgradeTag");
            yield return new WaitForSeconds(0.45f);
            Canvas.ForceUpdateCanvases();
            ok &= Fits("Tree/Side/Close") && Fits("Tree/Viewport/Area/Node AutoLauncher/Fill");
            ok &= !root.Find("Banner").gameObject.activeSelf &&
                root.Find("NextNight").GetComponent<CanvasGroup>().alpha == 0;
            Shot("tree");
            // Reach each style through its real ancestors before testing the unified view.
            foreach (var id in new[] { UpgradeId.Six,UpgradeId.Halo,UpgradeId.Trail,UpgradeId.Tip,
                UpgradeId.LongTrail,UpgradeId.Willow }) SetLv(id,1);
            yield return null;
            yield return null;
            ok &= ClickButton("Willow") && e.Style==Economy.StyleFor(UpgradeId.Willow);
            yield return new WaitForSeconds(1.3f);
            var nodeBounds = new System.Collections.Generic.List<Rect>();
            foreach (var def in UpgradeDefs.All)
            {
                string path = "Tree/Viewport/Area/Node "+def.Id+"/Fill";
                if (Hud.Disclosure(e,def)==0) {ok &= !root.Find(path).gameObject.activeInHierarchy;continue;}
                ok &= Fits(path);
                var box = ScreenBounds(root.Find(path));
                foreach (var other in nodeBounds) if(box.Overlaps(other)){log.WriteLine("Overlap "+path);ok=false;}
                nodeBounds.Add(box);
            }
            log.WriteLine($"Unified tree nodes={nodeBounds.Count} fits={ok}");
            ok &= ClickButton("GoldStalls") && ClickButton("GoldStalls");
            yield return null;
            ok &= e.Levels[(int)UpgradeId.GoldStalls] == 1 && e.Style == PathStyle.Gold;
            Shot("specialtyPurchase");
            for (int i=0;i<4;i++) SetLv(UpgradeId.Prism+i, i==0 ? 23 : 24);
            yield return null;
            yield return null;
            ok &= ClickButton("Prism") && ClickButton("Prism");
            yield return null;
            ok &= e.Patterns == 8 && ClickButton("Pattern1");
            yield return null;
            ok &= e.ChosenPattern==1;
            ok &= !ScreenBounds(root.Find("Tree/Side/Gold")).Overlaps(ScreenBounds(root.Find("Tree/Side/Coin")));
            yield return new WaitForSeconds(1.4f);
            Shot("unified");
            log.WriteLine("Purchases="+ok);
            var saturn = root.Find("Tree/Viewport/Area/Node Saturn/Fill");
            var original = ScreenBounds(saturn);
            for(int i=0;i<4;i++) hud.MapInput(original.center,120,Vector2.zero);
            yield return null;
            var zoomed = ScreenBounds(saturn);
            ok &= zoomed.width>original.width*2 && ClickButton("Saturn") && ClickButton("Saturn");
            yield return null;
            ok &= e.Levels[(int)UpgradeId.Saturn]==1 && ClickButton("Saturn") && e.PinnedShow==1;
            yield return new WaitForSeconds(.5f);
            Shot("zoomed");
            var middle = new Vector2(Screen.width*.5f,Screen.height*.5f);
            log.WriteLine("Zoomed="+ok);
            var beforePan = ScreenBounds(saturn);
            hud.MapInput(middle,0,new Vector2(-44,0));
            Canvas.ForceUpdateCanvases();
            ok &= ScreenBounds(saturn).x < beforePan.x-15;
            hud.MapInput(middle,-120,Vector2.zero);
            log.WriteLine("Pan="+ok);
            ok &= ScreenBounds(saturn).width < zoomed.width && ClickButton("FitTree");
            yield return null;
            ok &= Vector2.Distance(ScreenBounds(saturn).center,original.center)<1;
            log.WriteLine($"Wheel, drag, show and reset={ok}");
            yield return null;
            ok &= hud.DrawerOpen && ClickButton("Close");
            yield return null;
            ok &= ClickButton("Next");
            yield return new WaitForSecondsRealtime(3f);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 3; i++)
            {
                ok &= Fits("Pick/Card" + i);
                var card = root.Find("Pick/Card" + i);
                var previous = ScreenBounds(card.Find("Drawing"));
                foreach (string row in new[] { "Name", "Desc", "Bonus" })
                {
                    var bounds = ScreenBounds(card.Find(row));
                    if (bounds.yMax > previous.yMin || bounds.yMin < ScreenBounds(card).yMin)
                    {
                        log.WriteLine($"Card {i} row overlaps or spills: {row}");
                        ok = false;
                    }
                    previous = bounds;
                }
                if (i > 0) ok &= !ScreenBounds(root.Find("Pick/Card" + i)).Overlaps(
                    ScreenBounds(root.Find("Pick/Card" + (i-1))));
            }
            Shot("cards");
            yield return null;
            ok &= hud.PickOpen && ClickButton("Card1");
            yield return new WaitForSeconds(0.5f);
            ok &= !hud.PickOpen && gc.Sim.Night == 10;
            log.WriteLine(ok ? "LAYOUT PASS" : "LAYOUT FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator LakeReview()
        {
            Time.captureFramerate = 30;
            // Shot renders a 16:9 texture, even on an ultrawide desktop.
            Camera.main.aspect = PerfSpace.RefAspect;
            int shots = 0;
            bool ok = FestivalSave.Playtest;
            for (int frame = 0; frame < 296; frame++)
            {
                long tick = gc.Sim.Tick;
                long cycle = tick / PetalRound.Period;
                double u = PetalRound.U(cycle), v = PetalRound.V(cycle);
                gc.ForceAim(u,v);
                if (shots < 2 && tick >= 150 + shots * PetalRound.Period)
                {
                    ok &= gc.FireNow(ShellType.Red,u,v);
                    shots++;
                }
                yield return null;
                Shot("frame_" + frame.ToString("0000"));
            }
            ok &= gc.Sim.Petals.Hits == 2;
            log.WriteLine("LAKE " + (ok ? "PASS" : "FAIL") + " hits=" + gc.Sim.Petals.Hits);
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator PierReview()
        {
            yield return new WaitForSeconds(1f);
            var cam = Camera.main;
            var launcher = FindFirstObjectByType<Launcher>();
            bool ok = launcher && Mathf.Abs(Vector3.Distance(launcher.Mouth,
                launcher.transform.TransformPoint(Vector3.up*.52f))-.56f)<.001f;
            gc.ForceAim(.7,.55);
            yield return new WaitForSeconds(.6f);
            Shot("play");
            yield return Fire(ShellType.Red, .7,.55);
            yield return new WaitForSeconds(.08f);
            Shot("launch");
            yield return new WaitForSeconds(1.25f);
            Shot("bloom");
            ok &= gc.Sim.Eco.NightCheers > 0;
            hud.SetHidden(true);
            yield return new WaitForSeconds(.5f);
            void View(Vector3 at, Vector3 target, string name)
            {
                cam.transform.position = at;
                cam.transform.LookAt(target);
                Shot(name);
            }
            View(new Vector3(.96f,2.24f,-1.36f),new Vector3(0,.89f,.3f),"cradle");
            View(new Vector3(-2.5f,2.6f,-3.1f),new Vector3(0,.65f,1.6f),"pier");
            log.WriteLine(ok ? "PIER PASS" : "PIER FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator ShowReview()
        {
            yield return new WaitForSeconds(.6f);
            var e = gc.Sim.Eco;
            gc.Sim.Night=10;
            e.Gold=10000000;
            bool ok=true;
            SetLv(UpgradeId.Radius,4);
            foreach(var rootId in Specialty.Roots) SetLv(rootId,1);
            for(int k=0;k<12;k++)
            {
                var id=UpgradeId.Saturn+k;
                ok &= e.TryBuy(id) && e.Equip(id) && gc.Sim.CurrentSnapshot().Show==k+1;
                yield return Fire(ShellType.Red,.5f,.56f);
                yield return new WaitForSeconds(k==7 ? 2.23f : k==6 ? 1.68f : 1.96f);
                Shot(id.ToString());
                yield return new WaitForSeconds(1.22f);
            }
            log.WriteLine(ok ? "SHOW PASS" : "SHOW FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator WorkshopReview()
        {
            yield return new WaitForSeconds(.6f);
            var e = gc.Sim.Eco;
            gc.Sim.Night = 10;
            e.AddCheers(18_000_000_000_000L);
            for (int i=0;i<4;i++) SetLv(UpgradeId.Prism+i,36);
            bool ok = e.Patterns == 12;
            foreach (int p in new[] { 1, 4, 6, 11, 12 })
            {
                ok &= e.SelectPattern(p);
                yield return Fire(ShellType.Red,.5f,.55f);
                yield return new WaitForSeconds(1.95f);
                Shot("pattern"+p);
                yield return new WaitForSeconds(1.6f);
            }
            log.WriteLine(ok ? "WORKSHOP PASS" : "WORKSHOP FAIL");
            log.Close();
            Application.Quit(ok ? 0 : 1);
        }

        IEnumerator SpringTrial()
        {
            var sim=gc.Sim;
            sim.Night=10;
            var e=sim.Eco;
            e.TotalCheers=NightDefs.UnlockAt(10)+53;
            bool stress=Array.IndexOf(Environment.GetCommandLineArgs(),"-fwstress")>=0;
            e.NightCheers=53;
            e.Gold=1000000000;
            foreach(var d in UpgradeDefs.All)
                if(d.Id!=UpgradeId.AutoLauncher && (stress || d.Id<UpgradeId.Sparkler))SetLv(d.Id,1);
            e.Equip(UpgradeId.Cycle);
            e.Equip(UpgradeId.RoundSong);
            e.Equip(UpgradeId.Rich);e.Equip(UpgradeId.SlowSky);
            for(int m=1;m<=MotifDefs.Count;m++)sim.AddMotif((Motif)m);
            for(int k=0;k<6;k++)sim.Lamps.Add(.18+.11*k);
            gc.Buy(UpgradeId.AutoLauncher);
            yield return new WaitForSeconds(.3f);
            e.Spring.tickets=1;
            hud.Cards(e);
            yield return null;
            Shot("cards");
            hud.CloseStitch();
            if(!e.Spring.Pick(e,UpgradeId.Sparkler)){Application.Quit(1);yield break;}
            e.Spring.limbs.Add(UpgradeId.Rope);
            e.Spring.limbs.Add(UpgradeId.Sketch);
            foreach(var d in UpgradeDefs.All)
                if(d.Id>=UpgradeId.Sparkler && e.Spring.Visible(d.Id))SetLv(d.Id,1);
            for(int k=0;k<5;k++)e.Spring.Put(UpgradeId.MoonPin+k,.15+.16*k,k%2==0?.8:.34);
            for(int k=0;k<23;k++)sim.Trace.Add(new Ornament(UpgradeId.Seed,.2+k*.02,.6+.1*Math.Sin(k*.31)));
            sim.TryFireManual(ShellType.Pink,.45,.14);
            yield return new WaitForSeconds(.22f);
            Shot("sparkler");
            yield return new WaitForSeconds(1.19f);
            Shot("stage");
            yield return new WaitForSeconds(1.55f);
            Shot("ropes");
            sim.Charges=sim.MaxCharges;
            sim.HoldBig(.54,.53);sim.LetGo();
            yield return new WaitForSeconds(.64f);
            Shot("powder");
            sim.Fan();
            yield return new WaitForSeconds(.24f);
            Shot("weather");
            if(!stress)
            {
                SetLv(UpgradeId.AutoLauncher,0);
                yield return new WaitForSeconds(3.65f);
            }
            sim.InkCount=sim.Letters.Count;
            yield return null;
            Shot("letters");
            hud.OpenDrawer(true);
            yield return new WaitForSeconds(.6f);
            Shot("tree");
            e.Spring.stars.Clear();
            for(int i=0;i<6;i++)e.Spring.Star(.14+.055*i,.41+.13*Math.Sin(i*2.1));
            hud.Stitch(e);
            yield return null;
            Shot("sky");
            hud.CloseStitch();
            e.Spring.festivals=1;
            e.Spring.Earn(10);
            e.Spring.Unlock(2);
            hud.Constellation(e);
            yield return null;
            Shot("stars");
            hud.CloseStitch();
            hud.OpenDrawer(false);
            gc.SetPaused(true);
            yield return new WaitForSecondsRealtime(.35f);
            Shot("settings");
            gc.SetPaused(false);
            yield return null;
            log.WriteLine("SPRING PASS");
            log.Close();
            Application.Quit(0);
        }

        IEnumerator Run()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-fwspring")>=0)
            {
                yield return SpringTrial();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwshows") >= 0) { yield return ShowReview(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwcraft") >= 0) { yield return WorkshopReview(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwpier") >= 0) { yield return PierReview(); yield break; }
            if (FestivalSave.Lake) { yield return LakeReview(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwlayout") >= 0) { yield return LayoutReview(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwfirstnight") >= 0) { yield return FirstNight(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwforms") >= 0) { yield return Forms(); yield break; }
            yield return new WaitForSeconds(2.5f);
            Shot("00_idle");

            gc.ForceAim(0.5, 0.32);
            yield return new WaitForSeconds(0.5f);
            yield return Fire(ShellType.Red, 0.5, 0.32);
            yield return new WaitForSeconds(0.38f);
            Shot("01_rise");
            yield return new WaitForSeconds(0.47f);
            Shot("02_bloom");
            yield return new WaitForSeconds(0.45f);
            Shot("03_open");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwfestival") >= 0)
            {
                var eco = gc.Sim.Eco;
                eco.Gold = 800;
                hud.SetHidden(true);
                foreach (int guests in new[] { 5, 10, 25 })
                {
                    if (guests == 10) SetLv(UpgradeId.Mat, 1);
                    if (guests == 25) SetLv(UpgradeId.Market, 1);
                    eco.TotalCheers = guests == 5 ? 90 : guests == 10 ? 240 : 1140;
                    yield return new WaitForSeconds(2.3f);
                    Shot("river_" + eco.Guests);
                }
                hud.SetHidden(false);
                foreach (var id in new[] { UpgradeId.Petals, UpgradeId.Six, UpgradeId.Trail, UpgradeId.Halo,
                    UpgradeId.Tip, UpgradeId.LongTrail, UpgradeId.Willow, UpgradeId.Glitter,
                    UpgradeId.Radius, UpgradeId.Mat, UpgradeId.Market, UpgradeId.Ignite, UpgradeId.Cyan })
                    eco.TryBuy(id);
                hud.OpenDrawer(true);
                yield return new WaitForSeconds(1.5f);
                Shot("festival_tree");
                yield return new WaitForSeconds(0.3f);
                hud.OpenDrawer(false);
                bool reel = Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-fwreel") >= 0;
                if (reel) Time.captureFramerate = 30;
                int frame = 0;
                hud.SetHidden(true);
                SetLv(UpgradeId.Radius, 4);
                foreach (var id in new[] { UpgradeId.Halo, UpgradeId.Willow, UpgradeId.Glitter })
                {
                    eco.Equip(id);
                    yield return Fire(ShellType.Red, 0.5, 0.58);
                    int moment = eco.Style == PathStyle.Rain ? 57 : 45;
                    if (reel)
                    {
                        for (int i = 0; i < 90; i++)
                        {
                            yield return null;
                            Shot("frame_" + (frame++).ToString("0000"));
                            if (i + 1 == moment) Shot("festival_" + eco.Style);
                        }
                    }
                    else
                    {
                        yield return new WaitForSeconds(moment / 30f);
                        Shot("festival_" + eco.Style);
                        yield return new WaitForSeconds((90 - moment) / 30f);
                    }
                }
                if (reel) Time.captureFramerate = 0;
                hud.SetHidden(false);
                hud.ShowLegacy(eco, _ => { });
                yield return new WaitForSeconds(0.5f);
                Shot("festival_legacy");
                yield return new WaitForSeconds(0.6f);
                log.Close();
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fwshort") >= 0)
            {
                // 화면비 확인용: 큰 꽃 한 발과 나무 화면만 찍고 끝낸다
                SetLv(UpgradeId.Petals, 10); SetLv(UpgradeId.Radius, 8); SetLv(UpgradeId.Trail, 6); SetLv(UpgradeId.Crown, 1);
                yield return Fire(ShellType.Red, 0.9, 0.95);
                yield return new WaitForSeconds(1.2f);
                Shot("s1_corner_big");
                hud.OpenDrawer(true);
                yield return new WaitForSeconds(0.5f);
                Shot("s2_tree");
                log.WriteLine($"res={Screen.width}x{Screen.height}");
                log.Close();
                Application.Quit();
                yield break;
            }
            yield return Fire(ShellType.Red, 0.64, 0.46);
            yield return new WaitForSeconds(0.75f + 0.22f);
            Shot("04_chain_red");
            yield return new WaitForSeconds(0.9f);
            Shot("05_fall");
            yield return new WaitForSeconds(1.6f);
            Shot("06_afterglow");
            yield return new WaitForSeconds(2.5f);

            // 첫 구매 전후 비교: 같은 자리에서
            gc.Sim.Eco.Gold = Math.Max(gc.Sim.Eco.Gold, 15);
            gc.Buy(UpgradeId.Petals);
            yield return new WaitForSeconds(0.3f);
            Shot("07_after_buy_ui");
            yield return Fire(ShellType.Red, 0.5, 0.32);
            yield return new WaitForSeconds(0.75f + 0.45f);
            Shot("08_bigger_flower");
            yield return new WaitForSeconds(2.5f);

            // 중간 성장: 꽃잎 4 · 크기 3 · 꼬리 2 · 두 겹
            SetLv(UpgradeId.Petals, 4); SetLv(UpgradeId.Radius, 3); SetLv(UpgradeId.Trail, 2); SetLv(UpgradeId.Layer2, 1);
            yield return Fire(ShellType.Red, 0.5, 0.32);
            yield return new WaitForSeconds(0.75f + 0.45f);
            Shot("08b_mid_growth");
            yield return new WaitForSeconds(2.5f);

            // 나무 화면
            gc.Sim.Eco.Gold += 400;
            SetLv(UpgradeId.Value, 3); SetLv(UpgradeId.Gold, 1); SetLv(UpgradeId.AutoLauncher, 0);
            hud.OpenDrawer(true);
            yield return new WaitForSeconds(0.6f);
            Shot("08c_tree");
            yield return null;
            yield return null;
            hud.OpenDrawer(false);
            yield return new WaitForSeconds(0.4f);
            gc.Buy(UpgradeId.Jackpot);

            // 청록 해금 후 색 교차 연결
            gc.Buy(UpgradeId.Cyan);
            if (!gc.Sim.IsUnlocked(ShellType.Cyan)) gc.Sim.CyanUnlocked = true;
            yield return Fire(ShellType.Red, 0.5, 0.32);
            yield return Fire(ShellType.Cyan, 0.30, 0.49);
            yield return new WaitForSeconds(0.75f + 0.25f);
            Shot("09_red_cyan_link");
            yield return Fire(ShellType.Red, 0.45, 0.63);
            yield return new WaitForSeconds(0.75f + 0.35f);
            Shot("10_three_chain");
            yield return new WaitForSeconds(1.4f);
            Shot("10b_jackpot_fall");
            log.WriteLine($"jackpots={gc.Sim.JackpotCount}");
            yield return new WaitForSeconds(1.6f);

            // 목표 달성: 관객이 일어나고 좌판 등 네 개가 켜진다
            gc.Sim.Eco.NightCheers = Math.Max(gc.Sim.Eco.NightCheers, gc.Sim.NightTarget - 50);
            yield return Fire(ShellType.Cyan, 0.42, 0.6);
            yield return new WaitForSeconds(0.75f + 2.2f);
            Shot("11_goal");
            yield return new WaitForSeconds(1.0f);

            // 다음 밤: 보상 줄이 하나씩 → 모양 카드 셋 → 고르면 새 밤
            gc.Sim.Eco.NightCheers = gc.Sim.NightTarget * 40;
            gc.NextNight();
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("11b_reward_lines");
            yield return new WaitForSecondsRealtime(1.3f);
            gc.DemoPreview(gc.DemoChoice(1));
            yield return new WaitForSecondsRealtime(0.35f);
            Shot("11c_pick_cards");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return new WaitForSecondsRealtime(1.2f);
            Shot("11d_night2_banner");
            log.WriteLine($"night={gc.Sim.Night} perm={gc.Sim.PermMult:0.##} motifs={string.Join(",", gc.Sim.Motifs)}");
            yield return Fire(ShellType.Red, 0.5, 0.5);
            yield return new WaitForSeconds(0.75f + 0.55f);
            Shot("11e_first_motif_shot");
            yield return new WaitForSeconds(1.5f);

            // 큰 반경 성장 확인
            SetLv(UpgradeId.Petals, 10); SetLv(UpgradeId.Radius, 8); SetLv(UpgradeId.Trail, 6); SetLv(UpgradeId.Value, 10);
            SetLv(UpgradeId.Split, 1); SetLv(UpgradeId.Glitter, 1); SetLv(UpgradeId.Crown, 1);
            yield return Fire(ShellType.Red, 0.5, 0.42);
            yield return Fire(ShellType.Cyan, 0.25, 0.6);
            yield return new WaitForSeconds(0.75f + 0.5f);
            Shot("12_max_growth");
            yield return new WaitForSeconds(3f);

            // 연사: 점화 8 · 탄창 4 · 연사 4 · 연발 3 → 꾹 누르고 하늘을 훑는다 (파파파팍)
            SetLv(UpgradeId.Ignite, 8); SetLv(UpgradeId.Magazine, 4); SetLv(UpgradeId.Rapid, 4); SetLv(UpgradeId.Volley, 3); SetLv(UpgradeId.Frenzy, 2);
            SetLv(UpgradeId.Petals, 6); SetLv(UpgradeId.Radius, 4); SetLv(UpgradeId.Trail, 3);
            gc.Sim.Charges = gc.Sim.MaxCharges;
            int rapidShots = 0;
            float t0 = Time.time;
            bool shot1 = false;
            while (Time.time - t0 < 3.2f)
            {
                float ph = (Time.time - t0) / 3.2f;
                double au = 0.25 + 0.5 * ph, av = 0.5 + 0.12 * Math.Sin(ph * 9f);
                gc.ForceAim(au, av);
                if (gc.Sim.ManualReady && gc.FireNow(au, av)) rapidShots++;
                if (!shot1 && Time.time - t0 > 1.3f) { shot1 = true; Shot("12b_rapid_hold"); }
                yield return null;
            }
            log.WriteLine($"rapid_triggers={rapidShots} heat={gc.Sim.Heat:0}");
            yield return new WaitForSeconds(0.5f);
            Shot("12c_rapid_after");
            // 폭주: 게이지를 채워 바로 터뜨린다
            gc.Sim.Heat = Rules.HeatMax + 1;
            yield return new WaitForSeconds(0.1f);
            Shot("12d_frenzy_banner");
            t0 = Time.time;
            bool shot2 = false;
            while (Time.time - t0 < 3.5f)
            {
                float ph = (Time.time - t0) / 3.5f;
                double au = 0.5 + 0.3 * Math.Cos(ph * 6.28f), av = 0.55 + 0.2 * Math.Sin(ph * 6.28f);
                gc.ForceAim(au, av);
                if (gc.Sim.ManualReady) gc.FireNow(au, av);
                if (!shot2 && Time.time - t0 > 1.6f) { shot2 = true; Shot("12e_frenzy"); }
                yield return null;
            }
            log.WriteLine($"frenzy_over={!gc.Sim.InFrenzy} stars={FireworkRenderer.I.ActiveStars}");
            yield return new WaitForSeconds(2.5f);
            // 조합 진화: 하트를 가진 채로 토성을 고르면 행성 하트가 열린다
            if (!gc.Sim.HasMotif(Motif.Heart)) gc.Sim.AddMotif(Motif.Heart);
            gc.DemoPickMotif(Motif.Saturn);
            yield return new WaitForSecondsRealtime(2.3f + 0.15f);
            Shot("12f_combo_banner");
            yield return new WaitForSecondsRealtime(0.9f);
            Shot("12g_combo_reveal");
            log.WriteLine($"combos={string.Join(",", gc.Sim.Combos)} show={string.Join(",", gc.Sim.ShowList())}");
            yield return new WaitForSeconds(2.5f);
            SetLv(UpgradeId.Volley, 0); SetLv(UpgradeId.Frenzy, 0); SetLv(UpgradeId.Magazine, 0);

            // 자동 발사대: 1대 → 5대(이정표) → 30대. 손을 떼고 하늘이 얼마나 차는지 본다
            SetLv(UpgradeId.Petals, 3); SetLv(UpgradeId.Radius, 2); SetLv(UpgradeId.Trail, 1); SetLv(UpgradeId.Value, 3);
            SetLv(UpgradeId.Layer2, 0); SetLv(UpgradeId.Split, 0); SetLv(UpgradeId.Glitter, 0); SetLv(UpgradeId.Crown, 0);
            gc.Sim.Eco.Gold += 1000000000000000L;
            gc.Sim.Night = 5; // 자동 발사대 상한을 넉넉히 (데모 전용)
            gc.Buy(UpgradeId.AutoLauncher);
            yield return new WaitForSeconds(0.35f);
            Shot("13_auto_appear");
            yield return new WaitForSeconds(4.5f);
            Shot("14_auto_1");
            for (int k = 0; k < 4; k++) gc.Buy(UpgradeId.AutoLauncher);
            yield return new WaitForSeconds(0.4f);
            Shot("15_auto_5_milestone");
            long c0 = gc.Sim.Eco.TotalCheers;
            yield return new WaitForSeconds(7f);
            log.WriteLine($"auto5_cheers_per_sec={(gc.Sim.Eco.TotalCheers - c0) / 7.0:0}");
            Shot("16_auto_5");
            for (int guard = 0; guard < 40 && gc.Sim.AutoCount < 30; guard++) gc.Buy(UpgradeId.AutoLauncher);
            gc.Sim.CyanUnlocked = true;
            yield return new WaitForSeconds(3f);
            c0 = gc.Sim.Eco.TotalCheers;
            yield return new WaitForSeconds(7f);
            log.WriteLine($"auto30_cheers_per_sec={(gc.Sim.Eco.TotalCheers - c0) / 7.0:0}");
            Shot("17_auto_30");
            yield return Fire(ShellType.Red, 0.5, 0.5);
            yield return new WaitForSeconds(1.05f);
            Shot("18_auto_30_manual");
            yield return new WaitForSeconds(1.5f);
            hud.OpenDrawer(true);
            yield return new WaitForSeconds(0.6f);
            Shot("19_tree_late");
            yield return null;
            yield return null;
            hud.OpenDrawer(false);

            log.WriteLine($"avg_fps={fpsFrames / Mathf.Max(0.001f, fpsAcc):0.0} worst_frame_ms={worstDt * 1000f:0.0} res={Screen.width}x{Screen.height}");
            log.Close();
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
