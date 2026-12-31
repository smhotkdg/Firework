using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Fireworks
{
    /// <summary>
    /// 입력 → 논리 → 연출을 잇는다. 논리는 60Hz 틱으로만 진행하고 연출은 그 결과를 받아 그린다.
    /// </summary>
    public sealed partial class GameController : MonoBehaviour
    {
        public GameSim Sim { get; private set; }
        public PerfSpace Perf { get; private set; }

        Camera cam;
        FireworkRenderer fx;
        Launcher launcher;
        int lastGuests;
        CrowdView crowd;
        Kid[] kids;
        WorldBuilder world;
        Hud hud;
        AudioDirector sfx;
        AutoLauncherRack rack;
        bool previewPending;
        int previewId = 1 << 28;
        /// <summary>데모: 고르기 화면이 뜨면 잠시 뒤 첫 카드를 스스로 고른다.</summary>
        public bool AutoPick;
        float autoPickAt = -1f;
        // 고르기 대기열: 꽃 등급이 오를 때마다 하나 (나무를 닫으면 보여 준다)
        readonly Queue<int> tierPicks = new Queue<int>();
        float pickDelay = -1f;
        NightReward pendingNight;
        int drawerChangedFrame = -1;
        float lastHoverPreview = -9f;
        public int PicksShown;

        double aimU = 0.5, aimV = 0.3;
        Vector2 lastMouse;
        bool mouseMoved;
        bool usingPad;
        float lastRapidPopup = -9f;
        bool wasFrenzy;
        float acc;
        float fireBuffer;
        bool paused;
        bool firstBloomSeen;
        float cornerFade;
        int reactCount;
        public bool InputLocked;   // 데모 재생 등

        readonly Dictionary<int, Vector3> bloomWorld = new Dictionary<int, Vector3>();
        readonly Dictionary<int, ShellType> bloomShell = new Dictionary<int, ShellType>();
        readonly Queue<int> bloomOrder = new Queue<int>();

        public void Init(Camera c, FireworkRenderer f, Launcher l, Kid[] k, WorldBuilder river, Hud h, AudioDirector a, AutoLauncherRack r)
        {
            cam = c; fx = f; launcher = l; kids = k; world = river; hud = h; sfx = a; rack = r;
            crowd = gameObject.AddComponent<CrowdView>();
            Sim = new GameSim();
            saveEnabled = !DemoDirector.Requested();
            var review = saveEnabled ? SaveReview.Inspect(FestivalSave.FileName) : null;
            if (review != null && review.State != SaveReview.Status.Empty && review.State != SaveReview.Status.Ready)
            {
                saveEnabled = false;
                enabled = false;
                hud.SetCornersVisible(0,0);
                hud.ShowRecovery(review, () => UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
                return;
            }
            if (review?.State == SaveReview.Status.Ready)
            {
                var data = review.Data;
                Sim = review.Game;
                pendingNight = data.pendingNight;
                if (!Sim.FinalCleared && data.pendingForms != null)
                {
                    foreach (int form in data.pendingForms) tierPicks.Enqueue(form);
                    if (tierPicks.Count > 0) pickDelay = 1.5f;
                }
                long seconds = data.utc == 0 ? 0 : System.Math.Min(7200L, System.Math.Max(0L,
                    (System.DateTime.UtcNow.Ticks - data.utc) / System.TimeSpan.TicksPerSecond));
                offlineGold = (long)(seconds * Sim.Eco.Income * 0.5);
                Sim.Eco.Gold += offlineGold;
                saveAt = Time.unscaledTime + 15f;
                if (offlineGold > 0) SaveNow();
                rack.SetCount(Sim.AutoCount, false);
                firstBloomSeen = Sim.Eco.TotalCheers > 0;
            }
            if (FestivalSave.Lake) Sim.Petals = new PetalRound();
            Perf = new PerfSpace(cam);
            Sim.Launched += OnLaunched;
            Sim.Bloomed += OnBloomed;
            Sim.Crack+=sfx.Percussion;
            Sim.WhiteFlower += shot=>fx.SnowBloom(WorldOf(shot),
                Perf.VToWorld(.26f,PerfSpace.DepthFor(shot.Id)),BurstLook.From(shot.Snap),shot.Id);
            Sim.Bloomed += b=>{if(b.Shot.Snap.Get(UpgradeId.Wash)>0)world.Tint(b.Shot.Shell);};
            Sim.ShellUnlocked += OnShellUnlocked;
            Sim.GoalReachedEvent += OnGoal;
            Sim.Notice += msg => hud.Toast(msg);
            Sim.AutoMilestone += OnAutoMilestone;
            Sim.FrenzyStarted += OnFrenzy;
            Hud.CardHint = CardHint;
            Hud.AutoRateFn = n => Sim.AutoBasePerSecond(n);
            hud.BuyRequested += Buy;
            hud.PatternSelected += id =>
            {
                if (!Sim.Eco.SelectPattern(id)) return;
                previewPending = true;
                sfx.PlayBuy();
                SaveNow();
            };
            hud.TagClicked += ToggleDrawer;
            hud.ReplayFinale += BeginFinale;
            hud.SkipFinale += EndFinale;
            hud.ReopenLegacy += ShowCompletion;
            hud.ResetRequested += ResetProgress;
            hud.ResumeRequested += () => SetPaused(false);
            hud.NextNightRequested += NextNight;
            hud.SaveSky=SaveNow;
            hud.OpenSky=()=>hud.Stitch(Sim.Eco);
            hud.CoinArrived += () => sfx.PlayCoinTick();
            hud.KeepPlayingRequested += () => {
                hud.ShowNextNight(false, true);
                hud.Toast(Sim.IsFinalNight ? "Enter · 피날레  /  N · 정산 보기" : "Enter · 명성 보상  /  N · 보상 보기");
            };
            hud.MotifPicked += OnMotifPicked;
            hud.MotifHovered += PreviewMotif;
            hud.RewardLineShown += () => { sfx.PlayCoinTick(); sfx.PlayLink(0f, 3 + reactCount % 5); };
            hud.PickContinue += () => { if (pendingNight.Night != 0) BeginNight(); };
            if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();
            hud.SetCornersVisible(0, 0);
            if (review?.State == SaveReview.Status.Ready)
                hud.Toast($"이어하기  ·  {NightDefs.NameKo[Sim.Eco.Standing]}   /   {UiKit.Num(Sim.Eco.Gold)}냥" +
                    (offlineGold > 0 ? "   ·   자리 비운 동안 +" + UiKit.Num(offlineGold) + "금" : ""));
            else if (FestivalSave.Playtest) hud.Toast("축제 체험  ·  다시 실행하면 처음부터 시작합니다");
            else hud.Toast(NightDefs.NameKo[Sim.Night]);
            if (Sim.GoalReached && pendingNight.Night == 0) OnGoal();
            if (Sim.FinalCleared && saveEnabled) ShowCompletion();
            else if (pendingNight.Night != 0) ShowSettlement(pendingNight);
        }

        bool saveEnabled, writeFailed;
        float saveAt;
        long offlineGold;
        void SaveNow()
        {
            if (!saveEnabled) return;
            try
            {
                var snapshot = FestivalSave.Capture(Sim, pendingNight, tierPicks.ToArray());
                snapshot.Write();
                hud.SaveWarning(false, SaveNow);
                if (writeFailed) hud.Toast("저장을 다시 시작했습니다");
                writeFailed = false;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(ex);
                writeFailed = true;
                hud.SaveWarning(true, SaveNow);
            }
            saveAt = Time.unscaledTime + 15f;
        }

        int quitSaveFrame = -1;
        void OnApplicationQuit()
        {
            if (quitSaveFrame != Time.frameCount) SaveNow();
        }

        void ResetProgress()
        {
            if (!paused || !saveEnabled || !hud.ConfirmingReset) return;
            try
            {
                FestivalSave.Capture(Sim, pendingNight, tierPicks.ToArray()).ResetWithBackup(FestivalSave.FileName);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning(ex);
                hud.ResetFailed();
                return;
            }
            saveEnabled = false;
            SetPaused(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        void StartFestival(Legacy reward)
        {
            if (!saveEnabled || !Sim.FinalCleared || !hud.LegacyOpen) return;
            if (reward == Legacy.Engineer && Sim.Eco.Gifts[(int)reward] >= UpgradeDefs.Get(UpgradeId.AutoLauncher).Max) return;
            try
            {
                FestivalSave.Capture(Sim).Write();
                System.IO.File.Copy(FestivalSave.FileName, FestivalSave.FileName + "." + System.DateTime.UtcNow.Ticks);
                FestivalSave.Capture(FestivalSave.Next(Sim, reward)).Write();
            }
            catch (System.Exception ex) { Debug.LogWarning(ex); hud.Toast("저장 실패 · 현재 공연을 유지합니다"); return; }
            saveEnabled = false;
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        // ---------- 매 프레임 ----------
        void Update()
        {
            Perf.FitCamera();
            if (FinalePlaying) { UpdateFinale(); return; }
            if(hud.StitchOpen)
            {
                if((hud.Editing || hud.StarsOpen) && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)hud.CloseStitch();
                return;
            }
            if(!paused && !hud.DrawerOpen && !hud.LegacyOpen && !hud.PickOpen && Sim.Eco.Spring.tickets>0 && !InputLocked)
            {
                hud.Cards(Sim.Eco);
                if(hud.StitchOpen)return;
            }
            HandleInput();
            if (FinalePlaying) return;

            if (hud.LegacyOpen) return;
            if (Time.unscaledTime >= saveAt && saveEnabled && (!hud.PickOpen || writeFailed)) SaveNow();
            if (!paused && !hud.PickOpen)
            {
                acc += Time.deltaTime;
                int steps = 0;
                while (acc >= Rules.TickDt && steps < 30)
                {
                    Sim.Step();
                    acc -= Rules.TickDt;
                    steps++;
                }
                if (steps >= 30) acc = 0f;
            }

            UpdateVisuals();
        }

        void HandleInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null && kb.mKey.wasPressedThisFrame)
                hud.Toast("소리  ·  " + sfx.CycleVolume());
            if (hud.LegacyOpen)
            {
                if (kb == null) return;
                if (kb.escapeKey.wasPressedThisFrame) hud.CloseLegacy();
                else if (kb.rKey.wasPressedThisFrame) BeginFinale();
                else if (kb.digit1Key.wasPressedThisFrame) StartFestival(Legacy.Engineer);
                else if (kb.digit2Key.wasPressedThisFrame) StartFestival(Legacy.Echo);
                else if (kb.digit3Key.wasPressedThisFrame) StartFestival(Legacy.Patron);
                return;
            }
            if (kb != null && kb.nKey.wasPressedThisFrame && !paused && !hud.PickOpen)
            {
                if (Sim.FinalCleared && saveEnabled) ShowCompletion();
                else if (Sim.GoalReached) hud.ShowNextNight(true);
                return;
            }
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame || pad != null && pad.startButton.wasPressedThisFrame;
            if (esc)
            {
                if (hud.ConfirmingReset) { hud.CancelReset(); return; }
                if (hud.DrawerOpen) hud.OpenDrawer(false);
                else SetPaused(!paused);
            }
            if (paused)
            {
                if (kb != null && kb.qKey.wasPressedThisFrame)
                {
                    SaveNow();
                    if (!writeFailed)
                    {
                        quitSaveFrame = Time.frameCount;
                        Application.Quit();
                    }
                }
                if (pad != null && pad.buttonEast.wasPressedThisFrame) SetPaused(false);
                return;
            }
            if (hud.PickOpen)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) hud.PickKey(0);
                    if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) hud.PickKey(1);
                    if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) hud.PickKey(2);
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) hud.PickEnter();
                }
                return;
            }
            if (InputLocked) return;

            if (!hud.DrawerOpen && (kb != null && kb.hKey.wasPressedThisFrame || pad != null && pad.rightStickButton.wasPressedThisFrame))
                hud.SetHidden(!hud.Hidden);

            bool upgradeKey = kb != null && (kb.uKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) || pad != null && pad.buttonWest.wasPressedThisFrame;
            if (upgradeKey) ToggleDrawer();
            if (hud.DrawerOpen && pad != null && pad.buttonEast.wasPressedThisFrame) hud.OpenDrawer(false);

            if (!hud.DrawerOpen && Sim.GoalReached && (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)))
                NextNight();

            if (hud.DrawerOpen && mouse!=null)
                hud.MapInput(mouse.position.ReadValue(),mouse.scroll.ReadValue().y,
                    mouse.middleButton.isPressed ? mouse.delta.ReadValue() : Vector2.zero);

            // 조준
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                if ((mp - lastMouse).sqrMagnitude > 0.5f)
                {
                    lastMouse = mp;
                    mouseMoved = true;
                    usingPad = false;
                    if (Perf.ViewportToSky(cam.ScreenToViewportPoint(mp), out var uv))
                    {
                        aimU = uv.x;
                        aimV = uv.y;
                    }
                }
            }
            if (pad != null)
            {
                Vector2 st = pad.leftStick.ReadValue();
                if (st.sqrMagnitude > 0.02f)
                {
                    usingPad = true;
                    aimU = Mathf.Clamp01((float)aimU + st.x * Time.deltaTime * 0.55f);
                    aimV = Mathf.Clamp01((float)aimV + st.y * Time.deltaTime * 0.75f);
                }
            }

            // 발사: 화면 버튼 위의 클릭은 발사로 전달하지 않는다
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool blocked = hud.DrawerOpen || drawerChangedFrame == Time.frameCount;
            if(!blocked && kb!=null && kb.fKey.wasPressedThisFrame && Sim.Eco.Enabled(UpgradeId.Fan))
            {
                Sim.Fan();
                hud.Toast("날씨 부채  ·  "+UpgradeDefs.Get(UpgradeId.PetalRain+Sim.Weather).Name);
            }
            if (blocked) fireBuffer = 0f;
            if(!blocked)
            {
                var stick=pad!=null ? pad.rightStick.ReadValue():Vector2.zero;
                if(stick.sqrMagnitude>.04f)Sim.Aim(.5+stick.x*.22,.5+stick.y*.33);
                else Sim.Aim(aimU,aimV);
            }
            bool mouseDown = mouse != null && mouse.leftButton.isPressed && !overUi && !blocked && mouseMoved;
            bool mouseTap = mouse != null && mouse.leftButton.wasPressedThisFrame && !overUi && !blocked;
            if (mouseTap) mouseMoved = true;
            bool space = kb != null && kb.spaceKey.isPressed && !blocked;
            bool spaceTap = kb != null && kb.spaceKey.wasPressedThisFrame && !blocked;
            bool padFire = pad != null && !blocked && (pad.buttonSouth.isPressed || pad.rightTrigger.ReadValue() > 0.5f);
            bool padTap = pad != null && !blocked && (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame);
            if (padTap || padFire) usingPad = true;
            if(!blocked && ((mouse!=null && !overUi && mouse.rightButton.wasPressedThisFrame) ||
                (pad!=null && pad.leftTrigger.wasPressedThisFrame))) Sim.HoldBig(aimU,aimV);
            if(Sim.Armed && (mouse==null || !mouse.rightButton.isPressed) && (pad==null || !pad.leftTrigger.isPressed))Sim.LetGo();

            if (mouseTap || spaceTap || padTap) fireBuffer = 0.16f;
            else fireBuffer -= Time.deltaTime;

            // 버튼 하나: 누를 때마다 한 발, 꾹 누르고 있으면 장전되는 대로 계속 쏜다
            bool held = mouseDown || space || padFire;
            if (Sim.ManualReady && (held || fireBuffer > 0f))
            {
                if (FireNow(aimU, aimV)) fireBuffer = 0f;
            }
        }

        internal void SetPaused(bool p)
        {
            if (!p)
            {
                sfx.EndPreview();
                drawerChangedFrame = Time.frameCount;
            }
            paused = p;
            Time.timeScale = p ? 0f : 1f;
            if (p && hud.Hidden) hud.SetHidden(false);
            hud.ShowPause(p, saveEnabled);
            AudioListener.pause = p;
        }

        void ToggleDrawer()
        {
            fireBuffer = 0f;
            drawerChangedFrame = Time.frameCount;
            if (paused || hud.PickOpen || hud.LegacyOpen) return;
            if(hud.DrawerOpen)previewPending=false;
            hud.OpenDrawer(!hud.DrawerOpen);
            hud.RefreshDrawer(Sim.Eco, Sim.Night);
        }

        public bool FireNow(double u, double v) => Sim.TryFireManual(u, v) != null;

        /// <summary>데모·검증용: 색을 정해 쏜다.</summary>
        public bool FireNow(ShellType shell, double u, double v)
        {
            if (!Sim.IsUnlocked(shell)) shell = ShellType.Red;
            return Sim.TryFireManual(shell, u, v) != null;
        }

        void OnFrenzy()
        {
            hud.Banner("꽃불 폭주!", "꾹 누르고 있으세요  ·  " + (Skills.FrenzyTicks(Sim.Eco.Levels) / Rules.TickRate) + "초 동안 탄창 무한  ·  점수 ×" + M(Rules.FrenzyMult), new Color(1f, 0.55f, 0.8f), 1.4f);
            sfx.PlayJackpot(0f);
            sfx.PlayCheer(-0.5f, 0.45f);
            sfx.PlayCheer(0.5f, 0.45f);
            foreach (var k in kids) { k.StandUp(); k.React(2, false); }
            fx.SpawnConnectPop(launcher.Mouth);
            fx.SpawnConnectPop(launcher.Mouth + Vector3.up * 0.2f);
        }

        /// <summary>고르기 카드 아래 한 줄: 조합이 완성되면 금색으로, 아니면 재료 짝을 알려 준다.</summary>
        string CardHint(Motif m)
        {
            var done = Sim.ComboCompletedBy(m);
            if (done != Motif.None) return "<color=#FFD27A>조합 완성 → " + MotifDefs.Name[(int)done] + "</color>";
            foreach (int i in ComboDefs.RecipesWith(m))
            {
                if (Sim.Combos.Contains(ComboDefs.Result[i])) continue;
                return "조합 재료 · " + MotifDefs.Name[(int)ComboDefs.Partner(i, m)] + "와 합쳐짐";
            }
            return "도감 +" + Mathf.RoundToInt((float)(MotifDefs.ValuePerMotif * 100)) + "%";
        }

        public void ForceAim(double u, double v)
        {
            aimU = u;
            aimV = v;
        }

        int previewShow;
        public void Buy(UpgradeId id)
        {
            if (Sim.Eco.Equip(id))
            {
                previewShow = UpgradeDefs.IsShow(id) ? Sim.Eco.PinnedShow : 0;
                SaveNow();
                previewPending = true;
                hud.RefreshDrawer(Sim.Eco, Sim.Night);
                sfx.PlayBuy();
                return;
            }
            float oldPx = PredictPx();
            int oldPatternCount = Sim.Eco.Patterns;
            int oldForm = Skills.Form(Sim.Eco.Levels);
            if (!Sim.Eco.TryBuy(id)) return;
            if (UpgradeDefs.Get(id).Branch == Branch.Bloom)
            {
                previewPending = true;
                previewShow = UpgradeDefs.IsShow(id) ? UpgradeDefs.ShowNumber(id) : 0;
            }
            if (Sim.Eco.Patterns > oldPatternCount)
            {
                sfx.PlayUnlock();
                hud.Banner("공방 도안 완성", Economy.PatternNames[Sim.Eco.Patterns]+"  ·  벚나무 아래에서 선택할 수 있어요", UiKit.Mint, 2.5f);
            }
            int newForm = Skills.Form(Sim.Eco.Levels);
            if (newForm > oldForm)
            {
                hud.Banner("꽃불 진화 · " + Skills.FormName[newForm], Skills.FormName[oldForm] + " → " + Skills.FormName[newForm] + "  ·  다음 발부터 새 모양으로 핍니다", new Color(1f, 0.85f, 0.55f), 2.4f);
                sfx.PlayUnlock();
                sfx.PlayCheer(0f, 0.4f);
                previewPending = true;
                for (int f = oldForm + 1; f <= newForm; f++) tierPicks.Enqueue(f);
            }
            sfx.PlayBuy();
            if (id == UpgradeId.AutoLauncher)
            {
                int n = Sim.AutoCount;
                foreach (var al in rack.SetCount(n, true))
                {
                    fx.SpawnConnectPop(al.transform.position + Vector3.up * 0.4f);
                    fx.SpawnConnectPop(al.transform.position + Vector3.up * 0.6f);
                }
                Sim.OnPurchased(id);
                if (System.Array.IndexOf(AutoRules.Milestones, n) < 0)
                {
                    int next = AutoRules.NextMilestone(n);
                    string ms = next > 0 ? "  ·  " + next + "대에서 합동 공연" : "";
                    hud.Toast("자동 발사대 " + n + "대  ·  초당 약 " + UiKit.Num((long)Sim.AutoBasePerSecond(n)) + " 환호" + ms);
                }
            }
            else
            {
                fx.SpawnConnectPop(launcher.Mouth);
                fx.SpawnConnectPop(launcher.Mouth + Vector3.up * 0.1f);
                if (id == UpgradeId.Radius) hud.FlashPredict(oldPx);
                var d = UpgradeDefs.Get(id);
                Sim.OnPurchased(id);
                if (id != UpgradeId.Cyan)
                    hud.Toast(d.Name + (d.Max > 1 ? "  Lv " + Sim.Eco.Levels[(int)id] : "") + (d.Branch == Branch.Bloom ? "  ·  다음 발에서 확인하세요" : ""));
            }
            SaveNow();
            hud.RefreshDrawer(Sim.Eco, Sim.Night);
        }

        UpgradeId? CheapestAffordable()
        {
            UpgradeId? best = null;
            long bestCost = long.MaxValue;
            foreach (var d in UpgradeDefs.All)
            {
                if (!IsShopVisible(d) || Sim.Eco.IsMaxed(d.Id) || !Sim.Eco.IsOpen(d.Id)) continue;
                long c = Sim.Eco.NextCost(d.Id);
                if (c <= Sim.Eco.Gold && c < bestCost) { best = d.Id; bestCost = c; }
            }
            return best;
        }

        bool IsShopVisible(UpgradeDef d) => d.UnlockNight <= Sim.Eco.Standing && Sim.Eco.TotalCheers >= d.UnlockTotalCheers;

        void OnAutoMilestone(int n, double mult)
        {
            hud.Banner("자동 발사대 " + n + "대!", "합동 공연  ·  초당 " + Sim.AutoBasePerSecond(n).ToString("0.0") + " 환호" + (AutoRules.NextMilestone(n) > 0 ? "  ·  다음 " + AutoRules.NextMilestone(n) + "대" : ""), UiKit.Mint, 1.8f);
            sfx.PlayUnlock();
            sfx.PlayCheer(-0.4f, 0.45f);
            sfx.PlayCheer(0.4f, 0.45f);
            foreach (var k in kids) k.React(1, false);
        }

        static string M(double m) => m < 100 ? m.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : UiKit.Num((long)m);

        /// <summary>다음 밤: 정산 → 보상 화면(밤 배율 + 새 모양 고르기) → 새 밤.</summary>
        public void NextNight()
        {
            if (!Sim.GoalReached || Sim.FinalCleared || hud.PickOpen || paused || FinalePlaying) return;
            hud.ShowNextNight(false);
            hud.OpenDrawer(false);
            SaveNow();
            var r = Sim.AdvanceNight();
            if (r.Final && saveEnabled)
            {
                SaveNow();
                BeginFinale();
                return;
            }
            // 선택 전에 정산과 남은 진화 보상을 한 번에 기록한다.
            pendingNight = r;
            SaveNow();
            ShowSettlement(r);
        }

        void ShowSettlement(NightReward r)
        {
            double ratio = (double)r.Cheers / System.Math.Max(1, r.Target);
            var lines = new List<string>
            {
                "환호  " + UiKit.Num(r.Cheers) + "  /  " + UiKit.Num(r.Target) + (ratio >= 2 ? "   (목표의 " + (ratio < 100 ? ratio.ToString("0.#") : UiKit.Num((long)ratio)) + "배)" : ""),
                "명성 보너스  ×" + M(NightRules.ClearMult),
                r.Dust > 0 ? "별가루 +" + r.Dust + "   (하나당 +" + Mathf.RoundToInt((float)(NightRules.DustValue * 100)) + "%)" : $"별가루 +0   ·   첫 1개는 {NightRules.NextDustAt(0, r.Target):N0} 환호부터",
                "축제 배율  ×" + M(r.OldMult) + "  →  ×" + M(r.NewMult),
            };
            var choices = Sim.MotifChoices();
            string title = r.Final ? "만개한 봄밤" : NightDefs.NameKo[r.Night+1] + " 달성";
            string sub = r.Final ? "강 양쪽이 모두 꽃불을 올려다봅니다  ·  이제 자유 공연" : "누적 환호  " + UiKit.Short(Sim.Eco.TotalCheers) + "   ·   다음 목표  " + UiKit.Short(Sim.Eco.GoalTotal);
            OpenPick(title, sub, lines, choices, choices.Count > 0 ? "새 꽃불 모양을 하나 고르세요  ·  카드에 올리면 하늘에 미리 핍니다  ·  1 2 3" : "도감을 모두 모았습니다");
            sfx.PlayUnlock();
            sfx.PlayCheer(-0.5f, 0.5f);
            sfx.PlayCheer(0.5f, 0.5f);
        }

        void OpenPick(string title, string sub, List<string> lines, List<Motif> choices, string footer)
        {
            hud.SetHidden(false);
            hud.ShowPick(title, sub, lines, choices, footer);
            PicksShown++;
            if (AutoPick) autoPickAt = Time.unscaledTime + 2.6f;
        }

        void OnMotifPicked(Motif m)
        {
            var made = Sim.AddMotif(m);
            if (pendingNight.Night == 0)
            {
                if (tierPicks.Count > 0) tierPicks.Dequeue();
                SaveNow();
            }
            if (made.Count > 0) StartCoroutine(RevealCombos(made));
            sfx.PlayUnlock();
            sfx.PlayJackpot(0f);
            PreviewMotif(m, true);
            hud.Banner("도감 · " + MotifDefs.Name[(int)m], MotifDefs.Desc[(int)m] + "  ·  모은 모양이 한 발씩 돌아가며 핍니다", new Color(1f, 0.85f, 0.6f), 2.0f);
            if (pendingNight.Night != 0) BeginNight();
            else if (tierPicks.Count > 0) pickDelay = 1.6f;
        }

        /// <summary>조합 진화: 고른 모양이 피고 나면 두 재료가 합쳐진 새 모양이 하늘 가운데에 크게 핀다.</summary>
        System.Collections.IEnumerator RevealCombos(List<Motif> made)
        {
            foreach (var c in made)
            {
                yield return new WaitForSecondsRealtime(2.3f);
                while (hud.PickOpen || paused) yield return null;
                int i = ComboDefs.IndexOf(c);
                hud.Banner("조합 진화! · " + MotifDefs.Name[(int)c], MotifDefs.Name[(int)ComboDefs.A[i]] + " + " + MotifDefs.Name[(int)ComboDefs.B[i]] + "  ·  " + MotifDefs.Desc[(int)c] + "  ·  기본점 +" + Mathf.RoundToInt((float)(MotifDefs.ValuePerCombo * 100)) + "%", new Color(1f, 0.8f, 0.45f), 2.6f);
                sfx.PlayJackpot(0f);
                sfx.PlayCheer(-0.4f, 0.5f);
                sfx.PlayCheer(0.4f, 0.5f);
                PreviewMotif(c, true);
                foreach (var k in kids) { k.StandUp(); k.React(2, false); }
            }
        }

        void BeginNight()
        {
            pendingNight = default;
            if (tierPicks.Count > 0) pickDelay = 1.6f;
            SaveNow();
            if (Sim.FinalCleared)
            {
                hud.Toast("자유 공연  ·  마음껏 쏘세요");
                return;
            }
            // 새 밤: 관객은 다시 앉아 기다리고, 하늘에는 밤의 이름이 걸린다
            Sim.CheckProgress();
            if (Sim.GoalReached) hud.ShowNextNight(true);
            else StartCoroutine(NightTitle());
        }

        System.Collections.IEnumerator NightTitle()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            hud.Banner(NightDefs.NameKo[Sim.Eco.Standing], "누적 환호 목표 " + UiKit.Short(Sim.Eco.GoalTotal) + "  ·  축제 배율 ×" + M(Sim.PermMult), UiKit.Cream, 2.6f);
            sfx.PlayCheer(0f, 0.4f);
        }

        /// <summary>데모: 지금 고르기 화면에 나온 후보 (화면 대신 같은 규칙으로 다시 뽑는다).</summary>
        public Motif DemoChoice(int i) { var c = Sim.MotifChoices(); return i < c.Count ? c[i] : Motif.None; }
        public void DemoPreview(Motif m) { if (m != Motif.None) PreviewMotif(m, false); }
        public void DemoPickMotif(Motif m) => OnMotifPicked(m);

        /// <summary>하늘 가운데에 이 모양을 한 번 피워 보여 준다 (점수 없음).</summary>
        void PreviewMotif(Motif m) => PreviewMotif(m, false);

        void PreviewMotif(Motif m, bool force)
        {
            if (!force && Time.unscaledTime - lastHoverPreview < 0.7f) return;
            lastHoverPreview = Time.unscaledTime;
            var snap = Sim.CurrentSnapshot();
            snap.M1 = m;
            snap.M2 = Motif.None;
            var look = BurstLook.From(snap);
            float depth = PerfSpace.DepthZ[1];
            if (force)
            {
                // 고른 뒤: 하늘 가운데에 크게 한 발
                var pos = Perf.SkyToWorld(0.5, 0.6, depth);
                float R = Perf.VToWorld(Mathf.Max(PerfSpace.VisualRadiusV(snap.RadiusLevel), 0.17f), depth);
                if (MotifDefs.IsCombo(m)) R *= 1.1f;
                fx.SpawnBurst(ShellType.Red, pos, R, look, previewId++);
                sfx.PlayBoom(0f, (pos - cam.transform.position).magnitude, 1f, true);
                foreach (var k in kids) k.LookAt(pos);
                return;
            }
            // 고르는 중: 카드와 글을 가리지 않게 양옆 빈 하늘에 한 쌍 (빨강·청록)
            float r2 = Perf.VToWorld(0.13f, depth);
            var left = Perf.SkyToWorld(0.12, 0.5, depth);
            var right = Perf.SkyToWorld(0.88, 0.5, depth);
            fx.SpawnBurst(ShellType.Red, left, r2, look, previewId++);
            fx.SpawnBurst(Sim.IsUnlocked(ShellType.Cyan) ? ShellType.Cyan : ShellType.Red, right, r2, look, previewId++);
            sfx.PlayBoom(-0.7f, (left - cam.transform.position).magnitude, 0.8f, true);
            sfx.PlayBoom(0.7f, (right - cam.transform.position).magnitude, 0.8f, true);
        }

        // ---------- 논리 이벤트 → 연출 ----------
        Vector3 WorldOf(PendingShot s) => Perf.SkyToWorld(s.U, s.V, PerfSpace.DepthFor(s.Id));

        const int MaxSideBursts = 3;

        static int SideCount(PendingShot s) => s.Manual ? 0 : Mathf.Min(s.Weight - 1, MaxSideBursts);

        /// <summary>합동 발사의 곁 불꽃 위치: 주꽃 둘레에 부채꼴로 벌린다 (점수 없음, 연출만).</summary>
        Vector3 SideOffset(PendingShot s, int k, float R)
        {
            float baseAng = (s.Id * 2.399f) % 6.283f;
            float ang = baseAng + k * 2.094f;
            return (cam.transform.right * Mathf.Cos(ang) + cam.transform.up * Mathf.Sin(ang) * 0.8f) * R * 1.05f;
        }

        void OnLaunched(PendingShot s)
        {
            var target = WorldOf(s);
            float flight = Rules.FlightTicks * Rules.TickDt;
            var col = ShellDefs.MainColor(s.Shell);
            if (s.Manual)
            {
                launcher.Fire();
                if (Skills.Rays(s.Snap.L) > 1) fx.SpawnMuzzle(launcher.Mouth, launcher.MouthDir);
                fx.SpawnRocket(s.Id, launcher.Mouth, target, flight, col, s.Id * 31);
                // 몰아 쏘는 발은 짧고 높은 '퍽' 소리로 (파파파팍)
                bool rapid = s.Rapid;
                if (rapid) sfx.PlayLaunchRapid((float)(s.U * 2 - 1) * 0.3f, Sim.Heat01);
                else sfx.PlayLaunch((float)(s.U * 2 - 1) * 0.3f);
                return;
            }
            var al = rack.Get(s.LauncherId);
            if (al == null) return;
            al.Fire();
            fx.SpawnMuzzle(al.Mouth, al.MouthDir);
            fx.SpawnRocket(s.Id, al.Mouth, target, flight, col, s.Id * 31);
            int sides = SideCount(s);
            if (sides > 0)
            {
                float R = Perf.VToWorld(PerfSpace.VisualRadiusV(s.Snap.RadiusLevel), PerfSpace.DepthFor(s.Id));
                int lanes = AutoRules.ActiveLanes(Sim.AutoCount);
                for (int k = 0; k < sides; k++)
                {
                    var other = rack.Get(s.LauncherId + lanes * (k + 1)) ?? al;
                    other.Fire();
                    fx.SpawnRocket(-(s.Id * 8 + k + 1), other.Mouth, target + SideOffset(s, k, R), flight * (0.96f + 0.03f * k), col, s.Id * 31 + k);
                }
            }
            if (al.transform.position.z < 60f) sfx.PlayLaunch(Mathf.Clamp(al.transform.position.x / 12f, -1f, 1f) * 0.6f);
        }

        float focusUntil;
        void OnBloomed(BloomResult r)
        {
            var s = r.Shot;
            float depth = PerfSpace.DepthFor(s.Id);
            Vector3 w = WorldOf(s);
            if(s.Secondary && s.Shell!=ShellType.Pink && s.V<.32)w=Perf.SkyToWorld(s.U,-.09,depth);
            float R = Perf.VToWorld(PerfSpace.VisualRadiusV(s.Snap.RadiusLevel)*s.Size, depth);
            FireworkRenderer.Monochrome=s.Snap.Get(UpgradeId.MonoFilm)>0;
            fx.LongLife=s.Snap.Get(UpgradeId.SlowSky)>0;
            fx.RemoveRocket(s.Id);
            var look = BurstLook.From(s.Snap);
            // Only accent occasional automatic launches so the player's own shape remains readable.
            if (!s.Manual && s.Id%9!=0) look.Show = 0;
            // 대박은 지금 크기와 상관없이 크게 터진다 (작은 꽃 사이에서 더 눈에 띈다)
            if (r.Jackpot) fx.SpawnJackpot(w, Mathf.Max(R * 1.3f, Perf.VToWorld(0.2f, depth)), s.Snap.RadiusLevel, s.Id * 7919 + 17, s.Manual ? 1f : 0.65f);
            else if (s.Manual && s.Rapid)
            {
                // 연발·폭주 발: 조금 작고 가볍게 그려 하늘이 하얗게 타지 않게 한다
                float k = s.Frenzy ? 0.66f : 0.74f;
                fx.SpawnBurst(s.Shell, w, R * k, look, s.Id * 7919 + 17, s.Frenzy ? 0.4f : 0.45f, 0.3f);
            }
            else if (s.Manual) fx.SpawnBurst(s.Shell, w, R, look, s.Id * 7919 + 17);
            else fx.SpawnBurst(s.Shell, w, R * 0.9f, look, s.Id * 7919 + 17, 0.48f, 0.38f);
            if (!s.Manual)
            {
                for (int k = 0, n = SideCount(s); k < n; k++)
                {
                    fx.RemoveRocket(-(s.Id * 8 + k + 1));
                    var sideLook = look;
                    sideLook.Value = 0;
                    sideLook.Style = PathStyle.None;
                    fx.SpawnBurst(s.Shell, w + SideOffset(s, k, R), R * 0.5f, sideLook, s.Id * 7919 + 101 * (k + 1), 0.32f, 0.15f);
                }
            }
            if (!hud.Hidden && look.Rays > 1) fx.SpawnConnectMarker(w, ShellDefs.MainColor(s.Shell), r.WindowTicks * Rules.TickDt, R);

            bloomWorld[s.Id] = w;
            bloomShell[s.Id] = s.Shell;
            bloomOrder.Enqueue(s.Id);
            while (bloomOrder.Count > 64)
            {
                int old = bloomOrder.Dequeue();
                bloomWorld.Remove(old);
                bloomShell.Remove(old);
            }

            float pan = (float)(s.U * 2 - 1);
            if (r.ParentId >= 0 && bloomWorld.TryGetValue(r.ParentId, out var pw))
            {
                fx.SpawnChainArc(pw, w, ShellDefs.MainColor(r.ParentShell), ShellDefs.MainColor(s.Shell));
                sfx.PlayLink(pan, r.ChainN);
            }
            if (r.Jackpot) sfx.PlayJackpot(pan);
            else sfx.PlayBoom(pan, (w - cam.transform.position).magnitude, look.Growth, s.Manual);
            crowd.Watch(w, s.Manual, r.ChainN);
            RecordCheers(r.Cheers);

            // 하늘의 보상: 점수와 실제 득점 배율, 연쇄 수
            // 꽃 오른쪽 위 바깥에 두되 화면 밖으로 나가면 왼쪽으로 넘긴다
            Vector2 sp = Perf.WorldToScreen(w + cam.transform.right * R * 1.16f + Vector3.up * R * 0.45f);

            bool lead = s.Manual && s.VolleyIndex == 0;
            string sub = lead ? "직접" : "";
            if (r.ChainN >= 2) sub += (lead ? "  " : "") + "×" + FormatMult(r.Multiplier) + "   " + r.ChainN + "연쇄";
            if (!s.Manual && s.Weight > 1) sub = (sub.Length > 0 ? sub + "   " : "") + s.Weight + "대 합동";
            int chainStep = Mathf.Min(r.ChainN - 1, 8);
            float size = s.Manual ? 1f + 0.07f * chainStep : 0.72f + 0.04f * chainStep;
            var subCol = Color.Lerp(ShellDefs.MainColor(s.Shell), Color.white, 0.45f);
            if (s.Manual && s.Snap.Echo) sub = "메아리  " + sub;
            if (lead) subCol = UiKit.Mint;
            if (s.Manual && s.Rapid) size *= 0.8f;
            if (s.Frenzy && !r.Jackpot) { subCol = new Color(1f, 0.6f, 0.85f); sub = "폭주  " + sub; }
            if (r.Jackpot) { size *= 1.6f; subCol = JackpotGold; sub = "황금 대박  " + sub; }
            // 연발 뒤따르는 발은 숫자를 띄우지 않는다 (첫 발 숫자만, 하늘이 글자로 덮이지 않게)
            bool quiet = s.Manual && s.Rapid && !r.Jackpot && (s.VolleyIndex > 0 || Time.time - lastRapidPopup < 0.3f);
            // 직접 쏜 꽃의 보상은 일반 자동 발사보다 우선한다.
            if (!s.Manual && !r.Jackpot && r.ChainN < 3 && Time.time < focusUntil) quiet = true;
            if (r.PetalHit)
            {
                quiet = false;
                sub = "벚꽃 적중  " + (r.ChainN < 2 ? "환호 ×2  " : "") + sub;
                subCol = new Color(1f, .76f, .87f);
            }
            if (!quiet)
            {
                if (lead) focusUntil = Time.time + 0.55f;
                hud.ShowPopup(sp, Perf.WorldToScreen(w), "+" + UiKit.Num(r.Cheers), sub, subCol, size, lead || r.Jackpot);
                if (s.Manual && s.Rapid) lastRapidPopup = Time.time;
            }
            hud.PulseCheers();

            // 금화가 꽃에서 금화 칸으로 날아든다
            if (r.GoldGained > 0)
            {
                Vector2 cs = Perf.WorldToScreen(w);
                bool light = s.Rapid;
                int nCoins = r.Jackpot ? 26 : s.Manual && !light ? Mathf.Clamp(2 + (int)Mathf.Log(1 + r.GoldGained, 2f), 2, 10) : Mathf.Clamp((int)Mathf.Log(1 + r.GoldGained, 4f), 1, 3);
                hud.SpawnCoins(cs, nCoins);
            }

            if (r.Jackpot) OnJackpot(r, w);
            else if (s.Manual && r.ChainN >= 3 && (r.ChainN == 3 || r.ChainN == 5 || r.ChainN == 8 || r.ChainN == Skills.ChainCap(s.Snap.L) + 1))
            {
                bool top = r.ChainN == Skills.ChainCap(s.Snap.L) + 1;
                hud.Banner(r.ChainN + "연쇄!", "×" + FormatMult(r.Multiplier) + (top ? "  ·  최고 배율" : ""), Color.Lerp(ShellDefs.MainColor(s.Shell), Color.white, 0.3f), 0.9f);
                sfx.PlayCheer(0f, 0.35f);
            }

            // 관객 반응: 자동 공연은 큰 연쇄에만 반응한다 (손으로 쏜 발이 주인공)
            if (!s.Manual && r.ChainN < 4) return;
            foreach (var k in kids) k.LookAt(w);
            reactCount++;
            if (!firstBloomSeen)
            {
                firstBloomSeen = true;
                kids[0].React(0, true);
            }
            else if (r.ChainN >= 3)
            {
                kids[0].React(1, false);
                kids[1].React(1, false);
                sfx.PlayCheer(0f, 0.25f);
            }
            else if (r.ChainN == 2)
            {
                kids[reactCount % 2].React(0, reactCount % 2 == 0);
                kids[(reactCount + 1) % 2].React(2, false);
            }
            else if (reactCount % 3 == 0)
            {
                kids[reactCount % 2].React(0, reactCount % 4 == 0);
            }
        }

        static readonly Color JackpotGold = new Color(1f, 0.82f, 0.4f);

        void OnJackpot(BloomResult r, Vector3 w)
        {
            var s = r.Shot;
            string who = s.Manual ? "" : "  ·  자동 공연";
            hud.Banner("황금 대박!", "+" + UiKit.Num(r.Cheers) + "   ×" + FormatMult(r.Multiplier) + who, JackpotGold, s.Manual ? 1.7f : 1.1f);
            foreach (var k in kids) { k.LookAt(w); k.React(2, false); }
            if (s.Manual && !s.Rapid) StartCoroutine(HitStop());
        }

        /// <summary>대박 순간 아주 짧게 시간을 늦춰 "멈칫"하는 손맛을 준다.</summary>
        System.Collections.IEnumerator HitStop()
        {
            if (paused) yield break;
            Time.timeScale = 0.12f;
            float t = 0f;
            while (t < 0.16f) { t += Time.unscaledDeltaTime; if (paused) yield break; yield return null; }
            t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                if (paused) yield break;
                Time.timeScale = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.35f));
                yield return null;
            }
            if (!paused) Time.timeScale = 1f;
        }

        // 초당 환호: 최근 5초 이동 창
        readonly Queue<(float t, long c)> cheerLog = new Queue<(float, long)>();
        long cheerLogSum;

        void RecordCheers(long c)
        {
            cheerLog.Enqueue((Time.time, c));
            cheerLogSum += c;
        }

        double CheersPerSecond()
        {
            float now = Time.time;
            while (cheerLog.Count > 0 && now - cheerLog.Peek().t > 5f) cheerLogSum -= cheerLog.Dequeue().c;
            return cheerLogSum / 5.0;
        }

        static string FormatMult(double m)
        {
            double r = System.Math.Round(m, 2);
            if (System.Math.Abs(r - System.Math.Round(r)) < 1e-9) return ((long)System.Math.Round(r)).ToString();
            return r.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        void OnShellUnlocked(ShellType s)
        {
            sfx.PlayUnlock();
            hud.Banner("새 꽃불 · " + ShellDefs.ShortKo[(int)s], "이제 손 발이 빨강과 청록을 번갈아 핍니다  ·  다른 색이 이어지면 ×1.5", Color.Lerp(ShellDefs.MainColor(s), Color.white, 0.25f), 2.2f);
            hud.PulseShellRow();
        }

        void ShowTierPick(int form)
        {
            var choices = Sim.MotifChoices();
            if (choices.Count == 0) { tierPicks.Clear(); SaveNow(); return; }
            OpenPick("꽃불 진화 · " + Skills.FormName[form], Skills.FormDesc[form],
                new List<string> { Skills.FormName[form - 1] + "  →  " + Skills.FormName[form] },
                choices, "진화 보상  ·  새 꽃불 모양을 하나 고르세요  ·  1 2 3");
        }

        void OnGoal()
        {
            foreach (var k in kids) { k.StandUp(); k.Cheering = true; }
            hud.ShowNextNight(true);
            hud.Banner(Sim.IsFinalNight ? "피날레 준비 완료" : NightDefs.NameKo[Sim.Night+1]+" 달성!",
                Sim.IsFinalNight ? "벚나무에서 주력을 고르고 피날레를 시작하세요  ·  Enter" :
                "Enter로 명성 보상 받기  ·  누적 환호와 강화는 유지됩니다", UiKit.Cream, 2.4f);
            sfx.PlayCheer(-0.6f, 0.5f);
            sfx.PlayCheer(0.6f, 0.5f);
            sfx.PlayUnlock();
        }

        // ---------- 연출 갱신 ----------
        float PredictPx()
        {
            float depth = PerfSpace.DepthZ[1];
            var w = Perf.SkyToWorld(aimU, aimV, depth);
            float R = Perf.VToWorld(PerfSpace.VisualRadiusV(Sim.Eco.RadiusLevel), depth);
            return Perf.WorldToPixels(R, w);
        }

        void UpdateVisuals()
        {
            launcher.Readiness = Sim.ManualReadiness;
            launcher.IntroDone = firstBloomSeen;
            var aimWorld = Perf.SkyToWorld(aimU, aimV, PerfSpace.DepthZ[1]);
            launcher.SetAim(aimWorld);
            var vp = Perf.SkyToViewport(aimU, aimV);
            var screen = new Vector2(vp.x * cam.pixelWidth, vp.y * cam.pixelHeight);

            // 연결 후보 미리보기: 지금 쏘면 개화할 시각 기준
            Color? cand = null;
            var snap = Sim.CurrentSnapshot();
            long ready = Sim.ManualReady ? 0 : (long)Mathf.Ceil((1f - Sim.ManualReadiness) * Sim.ManualCooldown);
            long bloomTick = Sim.Tick + ready + Rules.FlightTicks;
            var parent = Sim.Chain.FindParent(bloomTick, aimU, aimV, Sim.ConnectDistanceFor(snap), out double d);
            if (parent != null && !(parent.Shell == Sim.NextManualShell() && d < Rules.SameSpotDistance) && bloomWorld.TryGetValue(parent.Id, out var pw))
            {
                var pc = ShellDefs.MainColor(parent.Shell);
                cand = pc;
                float depth = PerfSpace.DepthFor(parent.Id);
                float R = Perf.VToWorld(PerfSpace.VisualRadiusV(snap.RadiusLevel), depth);
                float ph = (Time.time * 1.4f) % 1f;
                fx.DrawRingNow(pw, Mathf.Lerp(R * 0.42f, R * 0.08f, ph), pc, 0.9f * (1f - ph * 0.6f), 1f);
            }
            if (Sim.Petals != null)
                hud.UpdateLake(Sim, Perf, aimU, aimV, !paused && !hud.Hidden && !hud.PickOpen && !hud.LegacyOpen && !hud.DrawerOpen);
            world.Film(Sim.Eco.Enabled(UpgradeId.MonoFilm));
            world.Tone(Sim.Eco.Spring.skyTone);
            if(world.Spring)world.Spring.LegacyView(Sim.Eco.Spring);
            if(Sim.Eco.Spring.Has(StarGift.Grown))
                foreach(var child in kids)child.transform.localScale=Vector3.one*1.18f;
            if(world.Spring)world.Spring.MoonVisible(!Sim.Moon.Open || hud.Hidden || paused || hud.DrawerOpen);
            hud.Guests(Sim,Perf,Sim.Petals==null && !paused && !hud.Hidden && !hud.PickOpen && !hud.LegacyOpen && !hud.DrawerOpen);
            hud.SetReticle(screen, PredictPx(), cand, !paused && !hud.Hidden && !hud.PickOpen && !hud.LegacyOpen);

            // HUD
            cornerFade = Mathf.MoveTowards(cornerFade, firstBloomSeen ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            hud.SetCornersVisible(cornerFade, Sim.Eco.Gold > 0 || Sim.Eco.TotalCheers > 0 ? cornerFade : 0f);
            if (lastGuests != Sim.Eco.Guests)
            {
                if (lastGuests > 0 && Sim.Eco.Guests <= 10 && !hud.DrawerOpen)
                    hud.Toast($"관객 +{Sim.Eco.Guests-lastGuests}명   ·   초당 {Sim.Eco.Income:0.00}냥");
                lastGuests = Sim.Eco.Guests;
                crowd.Sync(lastGuests);
                world.SyncGuests(lastGuests);
            }
            if(world.Spring)
            {
                world.Spring.SetAct(Sim.Eco.Standing);
                world.SyncGuests(Sim.Eco.Guests);
            }
            hud.SetAudience(Sim.Eco);
            hud.SetFame(Sim.Eco, Sim.IsFinalNight, Sim.FinalCleared);
            var cheapest = CheapestAffordable();
            hud.SetGold(Sim.Eco.Gold, cheapest.HasValue);
            hud.SetCheersPerSecond(CheersPerSecond());

            // 진화 시연: 나무를 닫으면 하늘 가운데에 새 모양을 한 번 보여 준다 (점수 없음)
            if (previewPending && (!hud.DrawerOpen || hud.PreviewReady))
            {
                previewPending = false;
                var pSnap = Sim.CurrentSnapshot();
                if (previewShow!=0) pSnap.Show = previewShow;
                previewShow = 0;
                float pDepth = PerfSpace.DepthZ[1];
                var pPos = Perf.SkyToWorld(0.5, 0.62, pDepth);
                float pR = Perf.VToWorld(PerfSpace.VisualRadiusV(pSnap.RadiusLevel), pDepth);
                if (hud.DrawerOpen)
                {
                    var ray=cam.ScreenPointToRay(hud.WindowPoint);
                    pPos=ray.GetPoint((pDepth-ray.origin.z)/ray.direction.z);
                    pR=Perf.VToWorld(.055f,pDepth);
                }
                fx.SpawnBurst(ShellType.Red, pPos, pR, BurstLook.From(pSnap), previewId++);

                foreach (var k in kids) { k.LookAt(pPos); k.React(1, false); }
                if (tierPicks.Count > 0) pickDelay = 1.4f;
            }
            if (pickDelay > 0f && !hud.DrawerOpen && !hud.PickOpen && !paused)
            {
                pickDelay -= Time.unscaledDeltaTime;
                if (pickDelay <= 0f && tierPicks.Count > 0) ShowTierPick(tierPicks.Peek());
            }
            if (autoPickAt > 0f && Time.unscaledTime >= autoPickAt)
            {
                autoPickAt = -1f;
                if (hud.PickOpen) { hud.PickKey(0); hud.PickEnter(); }
            }
            hud.SetEcho(Sim.Eco.Gifts[(int)Legacy.Echo] > 0 && !hud.DrawerOpen && !hud.PickOpen
                ? 4 - Sim.ManualShots % 4 : 0);
            hud.SetPerm(Sim.PermMult, Sim.Motifs.Count, Sim.Combos.Count);
            bool multi = Sim.MaxCharges > 1 || Sim.FrenzyUnlocked;
            string hint = Sim.InFrenzy ? "폭주!  꾹 누르세요" : usingPad ? (multi ? "A  꾹 눌러 연사" : "A  발사") : (firstBloomSeen && multi ? "꾹 눌러 연사" : "클릭 · Space  발사");
            if (cand.HasValue && Sim.ManualReady && !Sim.InFrenzy) hint = "연쇄 기회  ·  발사";
            hud.SetFire(Sim.ManualReadiness, hint, Sim.InFrenzy ? Sim.MaxCharges : Sim.Charges, Sim.MaxCharges, Sim.FrenzyUnlocked, Sim.Heat01, Sim.InFrenzy);
            if (wasFrenzy && !Sim.InFrenzy) hud.Toast("폭주 끝  ·  다시 " + Rules.HeatMax + "번 당기면 또 터집니다");
            wasFrenzy = Sim.InFrenzy;

            // 발사대 태그: 살 수 있는 가장 싼 강화 ("꽃을 더 크게 · 30")
            if (cheapest.HasValue && !hud.Hidden && !hud.PickOpen)
            {
                int n = 0;
                foreach (var ud in UpgradeDefs.All) if (Sim.Eco.CanBuy(ud.Id)) n++;
                hud.ShowTag(true, Sim.Eco.Levels[(int)UpgradeId.Petals] == 0 ? "세 갈래 구매  ·  U" : "벚나무  ·  " + n + "칸  ·  U", Perf.WorldToScreen(launcher.TagAnchor), true);
            }
            else hud.ShowTag(false, "", Vector2.zero, false);
            hud.RefreshDrawer(Sim.Eco, Sim.Night);
        }
    }
}
