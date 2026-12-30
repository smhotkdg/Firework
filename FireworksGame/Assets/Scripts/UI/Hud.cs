using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 작은 HUD (§2.3). 상시 UI는 네 모서리에만, 중앙에는 조준·환호·연쇄 정보만 잠깐 보인다.
    /// </summary>
    public sealed partial class Hud : MonoBehaviour
    {
        Canvas canvas;
        RectTransform root;
        CanvasGroup topLeftGroup, bottomLeftGroup, hudGroup;

        Text echoHint;
        Text nightText, cheersText, goldText, upgradeHint, fireHint, toastText;
        RectTransform progressFill;
        Image upgradeDot, cooldownFill, coinIcon;
        RectTransform shellRow;
        Text roundCount;
        /// <summary>탄창 칸 (장전된 발 수)과 폭주 게이지.</summary>
        readonly List<Image> ammoPips = new List<Image>();
        Image heatBg, heatFill;
        float frenzyGlow;
        /// <summary>고르기 카드 아래 한 줄 (조합 안내). 게임 쪽에서 채운다.</summary>
        public static System.Func<Motif, string> CardHint;

        // 조준
        RectTransform reticle;
        Image reticleRing, reticleDot, predictRing;

        // 하늘 보상 (최대 3개, 0.8초)
        sealed class Popup
        {
            public RectTransform rt;
            public Text main, sub;
            public float t = 99f;
            public Vector2 pos;
            public float size = 1f, width;
            public Rect travel;
            public bool priority;
        }

        readonly Popup[] popups = new Popup[5];

        // 발사대 태그
        Button tagButton;
        Text tagText;
        RectTransform tagRt;

        // 다음 밤 / 일시정지
        RectTransform nextPanel;
        Button resumeSettlement;
        RectTransform pausePanel;

        float toastTime = 99f;
        float goldPulse;
        float cheersPulse;
        Text audience, dustHint;
        long dustTarget, nextDust, lastDustCheers = -1;

        static string SeatHint(Economy e)
        {
            var seat = e.NextSeat();
            if (!seat.HasValue) return "";
            return $"  ·  {UpgradeDefs.Get(seat.Value).Name}\u00a0{UiKit.Num(e.NextCost(seat.Value))}냥";
        }
        CanvasGroup settlementGroup, resumeGroup;
        Text nextHint;
        public void SetAudience(Economy e)
        {
            audience.text = $"관객 {UiKit.Num(e.Guests)}/{UiKit.Num(e.Capacity)}   ·   초당 {e.Income:0.##}냥";
            nextHint.text = e.Guests == e.Capacity ? "만석 · 대기 " + UiKit.Short(e.Waiting) + SeatHint(e) :
                "다음 손님까지 " + e.UntilGuest + " 환호";
        }

        static Text Counter(string name, Transform parent, float x, float y, float width, int size)
        {
            var t = UiKit.Label(name,parent,Vector2.up,Vector2.up,new Vector2(x,-y),
                new Vector2(width,30),size,TextAnchor.MiddleLeft,Color.white);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = size;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }
        long shownGold = -1;

        public event Action<UpgradeId> BuyRequested;
        public event Action NextNightRequested;
        public event Action KeepPlayingRequested;
        public event Action TagClicked;

        public bool Hidden { get; private set; }

        public void Build()
        {
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            root = (RectTransform)go.transform;
            hudGroup = go.AddComponent<CanvasGroup>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            if (FestivalSave.Lake) BuildLake();
            BuildCorners();
            BuildPopups();
            BuildTag();
            BuildTree();
            BuildNextPanel();
            BuildPause();
            BuildJuice();
            BuildReticle();
            BuildPick();

            toastText = UiKit.Label("Toast", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(820, 40), 22, TextAnchor.MiddleCenter, UiKit.Cream);
            toastText.color = new Color(1, 1, 1, 0);
        }

        void BuildCorners()
        {
            // Each line owns a fixed height. A long income or combo count cannot push another line.
            var tl = UiKit.Rect("TopLeft",root,Vector2.up,Vector2.up,new Vector2(48,-38),new Vector2(462,178));
            if (FestivalSave.Lake)
                UiKit.Img("Night backdrop",tl,UiKit.Round,Vector2.up,Vector2.up,new Vector2(-14,12),
                    new Vector2(490,196),new Color(.06f,.03f,.13f,.91f),true);
            topLeftGroup = tl.gameObject.AddComponent<CanvasGroup>();
            SpringUI.Box("Readout",tl,new Vector2(0,-18),new Vector2(480,164),new Color(.075f,.078f,.19f,.78f));
            SpringUI.Box("Edge",tl,new Vector2(-116,74),new Vector2(246,51),Mats.Hex("#B98A45"));
            SpringUI.Box("Plaque",tl,new Vector2(-116,74),new Vector2(241,46),Mats.Hex("#1E1730"));
            nightText = Counter("Night",tl,0,0,222,26);
            nightText.font=SpringUI.Title;
            nightText.alignment=TextAnchor.MiddleCenter;
            UiKit.Pigment(nightText,Mats.Hex("#FBE6B8"));
            cheersText = Counter("Cheers",tl,0,32,440,23);
            UiKit.Img("BarBg",tl,UiKit.Round,Vector2.up,Vector2.up,new Vector2(0,-68),new Vector2(408,4),new Color(1,1,1,.2f),true);
            progressFill = UiKit.Img("BarFill",tl,UiKit.Stroke,Vector2.up,Vector2.up,new Vector2(0,-65),new Vector2(0,10),UiKit.Mint).rectTransform;
            audience = Counter("Audience",tl,0,78,462,21);
            nextHint = Counter("NextGuest",tl,0,110,462,20);

            // 왼쪽 아래: 금화와 강화 단축키 (220×48)
            var bl = UiKit.Rect("BottomLeft", root, new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 22), new Vector2(220, 48));
            bottomLeftGroup = bl.gameObject.AddComponent<CanvasGroup>();
            SpringUI.Box("Purse",bl,new Vector2(8,0),new Vector2(254,65),new Color(.075f,.078f,.19f,.78f));
            SpringUI.Box("TreePaper",bl,new Vector2(340,0),new Vector2(200,65),SpringUI.Paper);
            coinIcon = UiKit.Img("Coin", bl, UiKit.Ring, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, -14), new Vector2(16, 16), Mats.Hex("#FFC462"));
            UiKit.Img("CoinCore", coinIcon.transform, UiKit.Stroke, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7), Mats.Hex("#C98A2E"));
            goldText = UiKit.Label("Gold", bl, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(24, -14), new Vector2(180, 28), 24, TextAnchor.MiddleLeft, UiKit.Cream, true);
            upgradeHint = UiKit.Label("UpgradeHint", bl, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(160, 18), 15, TextAnchor.LowerLeft, new Color(1f, 0.9f, 0.7f, 0.75f));
            upgradeHint.text = "벚나무 열기  U";
            upgradeHint.rectTransform.anchoredPosition=new Vector2(350,-6);
            upgradeHint.rectTransform.sizeDelta=new Vector2(200,60);
            upgradeHint.alignment=TextAnchor.MiddleCenter;
            upgradeHint.fontSize=23;UiKit.Pigment(upgradeHint,SpringUI.Ink);
            coinIcon.rectTransform.sizeDelta=Vector2.one*34;coinIcon.sprite=UiKit.Circle;
            SpringUI.Box("Square",coinIcon.transform,Vector2.zero,Vector2.one*12,SpringUI.Ochre);
            upgradeHint.raycastTarget = true;
            var treeButton = upgradeHint.gameObject.AddComponent<Button>();
            treeButton.transition = Selectable.Transition.None;
            treeButton.onClick.AddListener(() => TagClicked?.Invoke());
            upgradeDot = UiKit.Img("Dot", bl, UiKit.Circle, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(365, 24), new Vector2(7, 7), UiKit.Mint);

            // 오른쪽 아래: 발사 힌트, 재사용 대기, 탄종 (188×50)
            var br = UiKit.Rect("BottomRight", root, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-26, 22), new Vector2(188, 50));
            SpringUI.Box("Load",br,new Vector2(-58,10),new Vector2(345,105),new Color(.075f,.078f,.19f,.78f));
            roundCount=SpringUI.Type("Count",br,new Vector2(-101,-9),new Vector2(110,32),"",20,SpringUI.Pink);
            echoHint = UiKit.Label("Echo", br, Vector2.one, Vector2.one, new Vector2(-122, 25),
                new Vector2(210, 24), 17, TextAnchor.MiddleRight, UiKit.Mint);
            fireHint = UiKit.Label("FireHint", br, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(188, 24), 19, TextAnchor.LowerRight, UiKit.Cream);
            UiKit.Img("CdBg", br, UiKit.Round, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(120, 4), new Color(1, 1, 1, 0.14f), true);
            cooldownFill = UiKit.Img("CdFill", br, UiKit.Stroke, Vector2.right, Vector2.right, new Vector2(0,-2), new Vector2(120,8), UiKit.Vermilion);
            // 탄창: 장전된 발을 작은 불씨 칸으로 보여 준다 (탄창을 사면 나타남)
            shellRow = UiKit.Rect("Ammo", br, new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 4), new Vector2(188, 18));
            for (int i = 0; i < 5; i++)
            {
                var pip = UiKit.Img("Pip" + i, shellRow, UiKit.Circle, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-i * 20, 0), new Vector2(13, 13), UiKit.Vermilion);
                ammoPips.Add(pip);
            }
            heatBg = UiKit.Img("HeatBg", br, UiKit.Round, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, -9), new Vector2(120, 4), new Color(1, 1, 1, 0.1f), true);
            heatFill = UiKit.Img("HeatFill", br, UiKit.Round, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, -9), new Vector2(0, 4), new Color(1f, 0.5f, 0.8f), true);
            shellRow.gameObject.SetActive(false);
        }

        void BuildReticle()
        {
            reticle = UiKit.Rect("Reticle", root, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            predictRing = UiKit.Img("Predict", reticle, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200), new Color(1f, 0.9f, 0.7f, 0.12f));
            reticleRing = UiKit.Img("Ring", reticle, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26), new Color(1f, 0.9f, 0.7f, 0.85f));
            // A dark edge and a light centre remain readable over both flash and sky.
            foreach (Vector2 dir in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                Vector2 mid = Vector2.one * 0.5f;
                var size = dir.x == 0 ? new Vector2(2.5f, 8) : new Vector2(8, 2.5f);
                UiKit.Img("TickEdge", reticle, null, mid, mid, dir * 18, size + Vector2.one * 3,
                    new Color(0.015f,0.025f,0.07f,0.96f));
                UiKit.Img("Tick", reticle, null, mid, mid, dir * 18, size, UiKit.Cream);
            }
            var outline = reticleRing.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            outline.effectColor = new Color(0.02f, 0.04f, 0.12f, 0.92f);
            reticleDot = UiKit.Img("Dot", reticle, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4), UiKit.Cream);
        }

        void BuildPopups()
        {
            for (int i = 0; i < popups.Length; i++)
            {
                var rt = UiKit.Rect("Popup" + i, root, Vector2.zero, new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 60));
                var p = new Popup { rt = rt };
                p.main = UiKit.Label("Main", rt, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(260, 30), 25, TextAnchor.LowerLeft, UiKit.Cream, true);
                p.sub = UiKit.Label("Sub", rt, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(2, -2), new Vector2(260, 24), 18, TextAnchor.UpperLeft, UiKit.Mint, true);
                rt.gameObject.SetActive(false);
                popups[i] = p;
            }
        }

        void BuildTag()
        {
            tagButton = UiKit.Btn("UpgradeTag", root, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(196, 34), "", 17, out tagText);
            tagRt = (RectTransform)tagButton.transform;
            tagButton.onClick.AddListener(() => TagClicked?.Invoke());
            var pip = UiKit.Img("Pip", tagRt, UiKit.Circle, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(8, 8), new Color(0.08f, 0.09f, 0.16f, 0.85f));
            tagButton.gameObject.SetActive(false);
        }

        public event Action ReplayFinale, SkipFinale, ReopenLegacy;
        readonly List<GameObject> beforeFinale = new List<GameObject>();
        RectTransform finalePanel;
        Text nextText, resumeText;
        bool completed;
        public void StartFinale(string style)
        {
            SetHidden(false);
            OpenDrawer(false);
            if (LegacyOpen) legacyPanel.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            bannerT = toastTime = 99f;
            foreach (var p in popups) p.t = 99f;
            foreach (Transform child in root)
            {
                if (!child.gameObject.activeSelf) continue;
                beforeFinale.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }
            Vector2 bottom = new Vector2(0.5f,0);
            finalePanel = UiKit.Rect("Finale", root, bottom, bottom, Vector2.zero, new Vector2(900,100));
            UiKit.Img("Band", finalePanel, UiKit.Round, bottom, bottom, new Vector2(0,22),
                new Vector2(448,56), new Color(0.02f,0.03f,0.08f,0.83f), true);
            UiKit.Label("Caption", finalePanel, bottom, bottom, new Vector2(0,28), new Vector2(880,44), 24,
                TextAnchor.MiddleCenter, UiKit.Cream).text = (FestivalSave.Lake ? "벚꽃 호수" : "강변") + " 피날레     ·     " + style;
            UiKit.Btn("SkipFinale", finalePanel, bottom, bottom, new Vector2(510,26), new Vector2(190,48),
                "건너뛰기    Esc", 17, out _).onClick.AddListener(() => SkipFinale?.Invoke());
        }

        public void EndFinale()
        {
            finalePanel.gameObject.SetActive(false);
            Destroy(finalePanel.gameObject);
            finalePanel = null;
            foreach (var child in beforeFinale) child.SetActive(true);
            beforeFinale.Clear();
            toastText.color = Color.clear;
            reticle.gameObject.SetActive(false);
            tagButton.gameObject.SetActive(false);
        }

        RectTransform legacyPanel;
        public bool LegacyOpen => legacyPanel != null && legacyPanel.gameObject.activeSelf;
        public void ShowLegacy(Economy eco, Action<Legacy> choose, NightReward result = default, PathStyle style = PathStyle.None)
        {
            SetHidden(false);
            OpenDrawer(false);
            completed = true;
            resumeText.text = "완주 보상    N";
            ShowNextNight(false, true);
            if (legacyPanel != null) { legacyPanel.gameObject.SetActive(true); legacyPanel.SetAsLastSibling(); return; }
            Vector2 mid = Vector2.one * 0.5f;
            var blocker = UiKit.Img("LegacyShade", root, null, mid, mid, Vector2.zero,
                Vector2.zero, new Color(0.01f,0.02f,0.06f,0.36f));
            blocker.raycastTarget = true;
            legacyPanel = blocker.rectTransform;
            legacyPanel.anchorMin = Vector2.zero;
            legacyPanel.anchorMax = Vector2.one;
            var content = UiKit.Sheet("Legacy", legacyPanel, mid, mid, Vector2.zero,
                new Vector2(1110, 530)).rectTransform;
            UiKit.Label("Title", content, mid, mid, new Vector2(0,201), new Vector2(960,60),
                34, TextAnchor.MiddleCenter, UiKit.Cream).text = (FestivalSave.Lake ? "벚꽃 호수" : "강변") + " 축제 완주   ·   " + Economy.StyleName(style);
            UiKit.Label("Result", content, mid, mid, new Vector2(0,150), new Vector2(1040,40),
                21, TextAnchor.MiddleCenter, UiKit.Mint).text = result.Final ?
                $"피날레   {UiKit.Num(result.Cheers)} 환호     ·     별가루 +{result.Dust}     ·     관객 {eco.Guests}명" :
                "다음 축제에 남길 능력을 선택하세요";
            UiKit.Label("Note", content, mid, mid, new Vector2(0,94), new Vector2(1060,56),
                18, TextAnchor.MiddleCenter, UiKit.Mint).text =
                "능력을 선택하면 완주 기록을 보관하고 첫 무대로 돌아갑니다. 도감과 모든 영구 능력은 유지됩니다.\n냥 · 장비 · 관객 · 별가루는 초기화됩니다.";
            string[] names = { "꽃불 기술자", "메아리", "단골손님" };
            int engineer = eco.Gifts[(int)Legacy.Engineer], echo = eco.Gifts[(int)Legacy.Echo];
            int patron = eco.Gifts[(int)Legacy.Patron];
            string[] effects = {
                $"시작 발사대 {engineer} → {engineer+1}대\n자동 환호 2배" + (engineer > 0 ? " 유지" : ""),
                $"수동 4발마다 위력 +{(echo+1)*50}%\n관객 수입 0.25초분 추가",
                $"관객 1인당 기본 소비\n{0.25+patron*0.05:0.00} → {0.30+patron*0.05:0.00}냥/초"
            };
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                var button = UiKit.Btn("Gift"+i, content, mid, mid, new Vector2((i-1)*350,-30),
                    new Vector2(330,132), $"{i+1}   {names[i]}   Lv.{eco.Gifts[i]} → {eco.Gifts[i]+1}\n\n{effects[i]}", 17, out _);
                if (k == (int)Legacy.Engineer && engineer >= UpgradeDefs.Get(UpgradeId.AutoLauncher).Max)
                {
                    button.interactable = false;
                    button.GetComponentInChildren<Text>().text = "꽃불 기술자   ·   최대 단계";
                }
                button.onClick.AddListener(() => choose((Legacy)k));
            }
            UiKit.Btn("Replay", content, mid, mid, new Vector2(-219,-171), new Vector2(388,54),
                "피날레 다시 보기    R", 18, out _).onClick.AddListener(() => ReplayFinale?.Invoke());
            UiKit.Btn("Stay", content, mid, mid, new Vector2(211,-171), new Vector2(430,54),
                "자유 공연 계속하기   ·   N으로 다시 열기", 18, out _).onClick.AddListener(CloseLegacy);
        }
        public void CloseLegacy() => legacyPanel.gameObject.SetActive(false);

        void BuildNextPanel()
        {
            nextPanel = UiKit.Rect("NextNight", root, Vector2.one, Vector2.one, new Vector2(-26, -4), new Vector2(460, 46));
            var b1 = UiKit.Btn("Next", nextPanel, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(220, 44), "명성 보상  ·  Enter", 18, out nextText);
            var lantern = UiKit.Img("Lantern", b1.transform, UiKit.SoftDot, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(26, 26), Mats.Hex("#FFAE56"));
            nextText.rectTransform.anchoredPosition = new Vector2(12, 0);
            b1.onClick.AddListener(() => NextNightRequested?.Invoke());
            var b2 = UiKit.Btn("More", nextPanel, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(220, 44), "조금 더 쏘기", 18, out _);
            b2.onClick.AddListener(() => KeepPlayingRequested?.Invoke());
            dustHint = UiKit.Label("Dust", nextPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -1), new Vector2(480, 22), 16, TextAnchor.MiddleCenter, UiKit.Mint);
            resumeSettlement = UiKit.Btn("Settlement", root, Vector2.one, Vector2.one,
                new Vector2(-26, -24), new Vector2(164, 44), "정산 보기    N", 18, out resumeText);
            settlementGroup = nextPanel.gameObject.AddComponent<CanvasGroup>();
            resumeGroup = resumeSettlement.gameObject.AddComponent<CanvasGroup>();
            resumeSettlement.onClick.AddListener(() => {
                if (completed) ReopenLegacy?.Invoke();
                else ShowNextNight(true);
            });
            ShowNextNight(false);
        }

        public event Action ResetRequested;
        RectTransform pauseShade, confirmPanel;
        Button resetButton;
        Text confirmText;
        public bool ConfirmingReset => confirmPanel.gameObject.activeInHierarchy;
        public void CancelReset()
        {
            confirmPanel.gameObject.SetActive(false);
            if (pauseShade.gameObject.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
        public void ResetFailed() => confirmText.text = "저장에 실패해 초기화를 중단했습니다.\n현재 진행은 유지됩니다. 디스크를 확인하세요.";
        void BuildPause()
        {
            var shade = UiKit.Img("PauseShade", root, null, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0,0,0,0.56f));
            shade.raycastTarget = true;
            pauseShade = shade.rectTransform;
            pauseShade.anchorMax = Vector2.one;
            BuildOptions();
            Vector2 mid = Vector2.one * 0.5f;
            var panel = UiKit.Sheet("ConfirmPanel", pausePanel, mid, mid, Vector2.zero,
                pausePanel.sizeDelta);
            panel.raycastTarget = true;
            confirmPanel = panel.rectTransform;
            UiKit.Label("Question", confirmPanel, mid, mid, new Vector2(0,115), new Vector2(510,50), 27,
                TextAnchor.MiddleCenter, UiKit.Cream).text = "처음부터 다시 시작할까요?";
            confirmText = UiKit.Label("Warning", confirmPanel, mid, mid, new Vector2(0,18),
                new Vector2(520,130), 19, TextAnchor.MiddleCenter, UiKit.Cream);
            resetButton.onClick.AddListener(() => {
                confirmText.text = (FestivalSave.Playtest ? "이번 체험의 진행만 초기화합니다." : "현재 진행을 별도 파일에 백업합니다.") +
                    "\n명성, 강화, 보상과 영구 특전이 모두 초기화됩니다.\n화면과 소리 설정은 유지됩니다.";
                confirmPanel.gameObject.SetActive(true);
                EventSystem.current.SetSelectedGameObject(confirmPanel.Find("CancelReset").gameObject);
            });
            UiKit.Btn("CancelReset", confirmPanel, mid, mid, new Vector2(-117,-112), new Vector2(214,54),
                "취소    Esc", 19, out _).onClick.AddListener(CancelReset);
            UiKit.Btn("ConfirmReset", confirmPanel, mid, mid, new Vector2(117,-112), new Vector2(214,54),
                "초기화하고 시작", 19, out var warning).onClick.AddListener(() => ResetRequested?.Invoke());
            warning.color = Mats.Hex("#FFAD88");
            ShowPause(false, false);
        }

        // ---------- 공개 API ----------
        public Vector2 ScreenToCanvas(Vector2 screen) => screen / canvas.scaleFactor;

        public void SetHidden(bool hidden)
        {
            Hidden = hidden;
            hudGroup.alpha = hidden ? 0f : 1f;
            hudGroup.blocksRaycasts = !hidden;
        }

        public void SetCornersVisible(float topLeft, float bottomLeft)
        {
            // 나무 화면이 열려 있으면 모서리 정보는 숨긴다 (나무에 금화가 따로 보인다)
            // Reserve the upper left corner while the player aims through the counters.
            var aim = reticle.anchoredPosition;
            bool near = reticle.gameObject.activeSelf && aim.x < 615 && aim.y > root.rect.height - 215;
            topLeftGroup.alpha = DrawerOpen || PickOpen || near ? 0f : topLeft;
            bottomLeftGroup.alpha = DrawerOpen || PickOpen ? 0f : bottomLeft;
            bottomLeftGroup.blocksRaycasts = bottomLeftGroup.alpha > 0f;
        }

        bool festivalComplete;
        public void SetFame(Economy eco, bool last, bool cleared)
        {
            festivalComplete = cleared;
            long cheers = eco.NightCheers, target = eco.Target;
            nightText.text = cleared ? "자유 공연" : NightDefs.NameKo[eco.Standing];
            nextText.text = last ? "피날레  ·  Enter" : "명성 보상  ·  Enter";
            targetCheers = eco.TotalCheers;
            targetNightGoal = cleared ? 0 : eco.GoalTotal;
            if (NextNightVisible && (lastDustCheers != cheers || dustTarget != target))
            {
                if (dustTarget != target || cheers < lastDustCheers || cheers >= nextDust)
                    nextDust = NightRules.NextDustAt(cheers, target);
                dustTarget = target;
                lastDustCheers = cheers;
                dustHint.text = $"현재 별가루 +{NightRules.Stardust(cheers, target)}" +
                    (nextDust > cheers ? $"    ·    다음 1개까지 {UiKit.Num(nextDust - cheers)} 환호" : "");
            }
            float f = Mathf.Clamp01((float)eco.TotalCheers / Mathf.Max(1, eco.GoalTotal));
            progressFill.sizeDelta = new Vector2(Mathf.Lerp(progressFill.sizeDelta.x, 408f * f, 0.25f), 10);
        }

        public void PulseCheers() => cheersPulse = 1f;

        public void SetGold(long gold, bool canBuy)
        {
            shownGold = gold;
            targetGold = gold;
            upgradeDot.enabled = canBuy;
        }

        static readonly Color FrenzyPink = new Color(1f, 0.5f, 0.8f);

        /// <summary>발사 칸: 장전 막대, 탄창 칸, 폭주 게이지.</summary>
        public void SetEcho(int remaining)
        {
            echoHint.text = remaining == 0 ? "" : remaining == 1 ? "다음 발 · 메아리" : $"메아리까지 {remaining}발";
        }

        public void SetFire(float readiness, string hint, int charges, int maxCharges, bool heatOn, float heat01, bool frenzy)
        {
            fireHint.text = hint;
            frenzyGlow = Mathf.MoveTowards(frenzyGlow, frenzy ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            fireHint.color = Color.Lerp(UiKit.Cream, FrenzyPink, frenzyGlow);
            bool full = readiness >= 1f || charges > 0;
            cooldownFill.rectTransform.sizeDelta = new Vector2(120f * Mathf.Clamp01(charges >= maxCharges ? 1f : readiness), 8);
            var cc = Color.Lerp(UiKit.Vermilion, FrenzyPink, frenzyGlow);
            cooldownFill.color = full ? cc : new Color(cc.r, cc.g, cc.b, 0.45f);

            shellRow.gameObject.SetActive(true);
            roundCount.text=$"{charges} / {maxCharges}";
            float t = Time.unscaledTime;
            for (int i = 0; i < ammoPips.Count; i++)
            {
                var pip = ammoPips[i];
                bool on = true;
                pip.enabled = on;
                if (!on) continue;
                // 오른쪽부터 채운다. 폭주 중에는 모두 분홍으로 깜빡인다
                bool loaded = i < Mathf.RoundToInt(5f*charges/Mathf.Max(1,maxCharges));
                pip.sprite=SpringUI.Bud;
                float a=i*72f;
                pip.rectTransform.localRotation=Quaternion.Euler(0,0,a);
                pip.rectTransform.anchoredPosition=new Vector2(-265,-25)+(Vector2)(pip.rectTransform.localRotation*Vector3.up*19);
                pip.GetComponent<SketchTone>().enabled=false;
                Color c = frenzy ? Color.Lerp(FrenzyPink, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 20f + i)) : loaded ? UiKit.Vermilion : new Color(1f, 1f, 1f, 0.16f);
                pip.color = loaded?SpringUI.Pink:c;
                pip.rectTransform.sizeDelta = new Vector2(28,37);
            }
            heatBg.enabled = heatOn;
            heatFill.enabled = heatOn;
            if (heatOn)
            {
                heatFill.rectTransform.sizeDelta = new Vector2(120f * Mathf.Clamp01(heat01), 4);
                float pulse = heat01 > 0.8f || frenzy ? 0.75f + 0.25f * Mathf.Sin(t * 14f) : 0.8f;
                heatFill.color = new Color(FrenzyPink.r, FrenzyPink.g, FrenzyPink.b, pulse);
            }
        }

        public void PulseShellRow()
        {
            shellRow.localScale = Vector3.one * 1.25f;
        }

        public void SetReticle(Vector2 screen, float predictRadiusPx, Color? candidate, bool visible)
        {
            reticle.gameObject.SetActive(visible && !DrawerOpen);
            reticle.anchoredPosition = ScreenToCanvas(screen);
            float rr = predictRadiusPx / canvas.scaleFactor * 2f;
            predictRing.rectTransform.sizeDelta = Vector2.Lerp(predictRing.rectTransform.sizeDelta, new Vector2(rr, rr), 0.3f);
            if (candidate.HasValue)
            {
                var c = candidate.Value;
                reticleRing.color = new Color(c.r, c.g, c.b, 0.95f);
                predictRing.color = new Color(c.r, c.g, c.b, 0.2f);
                reticleRing.rectTransform.sizeDelta = Vector2.one * (24f + Mathf.Sin(Time.unscaledTime * 10f) * 2f);
            }
            else
            {
                reticleRing.color = new Color(1f, 0.9f, 0.7f, 0.8f);
                predictRing.color = new Color(1f, 0.9f, 0.7f, 0.07f);
                reticleRing.rectTransform.sizeDelta = Vector2.one * 26f;
            }
        }

        /// <summary>예측 반경 고리를 잠깐 키워 성장을 미리 보여 준다.</summary>
        public void FlashPredict(float fromPx)
        {
            float rr = fromPx / canvas.scaleFactor * 2f;
            predictRing.rectTransform.sizeDelta = new Vector2(rr, rr);
            predictRing.color = new Color(UiKit.Mint.r, UiKit.Mint.g, UiKit.Mint.b, 0.6f);
        }

        public void ShowPopup(Vector2 screen, Vector2 origin, string main, string sub, Color subColor, float size, bool priority)
        {
            if (Hidden || DrawerOpen || PickOpen || LegacyOpen) return;
            Popup p = null;
            foreach (var slot in popups)
            {
                if (slot.t > 0.8f) { p = slot; break; }
                if (priority && (p == null || (p.priority && !slot.priority) ||
                    (p.priority == slot.priority && slot.t > p.t))) p = slot;
            }
            if (p == null) return;
            p.priority = priority;
            p.size = size;
            p.t = 0f;
            p.pos = ScreenToCanvas(screen);
            p.main.text = main;
            p.sub.text = sub;
            p.sub.color = subColor;
            p.width = Mathf.Max(p.main.preferredWidth, p.sub.preferredWidth);
            float width = 1.12f * size * p.width;
            if (p.pos.x + width > root.rect.width - 16f)
                p.pos.x = 2f * ScreenToCanvas(origin).x - p.pos.x - width;
            p.pos.x = Mathf.Clamp(p.pos.x, 16f, root.rect.width - width - 16f);
            p.pos.y = Mathf.Min(p.pos.y, root.rect.height - 180f - 36f * size);
            // Include the entire rise and scale animation. Only the label is suppressed.
            p.travel = new Rect(p.pos.x - 5f, p.pos.y - 32f * size, width + 10f, 70f * size + 22f);
            foreach (var other in popups)
            {
                if (p == other || other.t > 0.8f || !p.travel.Overlaps(other.travel)) continue;
                var drop = priority ? other : p;
                drop.t = 99f;
                drop.rt.gameObject.SetActive(false);
                if (drop == p) return;
            }
            p.rt.gameObject.SetActive(true);
        }

        public void Toast(string msg)
        {
            if (DrawerOpen)
            {
                if (Time.unscaledTime >= noticeUntil) TreeNotice(msg);
                return;
            }
            toastText.text = msg;
            toastTime = 0f;
        }

        public void ShowTag(bool show, string text, Vector2 screen, bool affordable)
        {
            if (DrawerOpen) show = false;
            tagButton.gameObject.SetActive(show);
            if (!show) return;
            tagText.text = text;
            tagText.color = affordable ? UiKit.Cream : new Color(1f, 0.9f, 0.7f, 0.55f);
            tagRt.anchoredPosition = ScreenToCanvas(screen) + new Vector2(0, 6f + Mathf.Sin(Time.unscaledTime * 3f) * 2f);
        }

        /// <summary>자동 공연의 대수별 기준 초당 환호. 컨트롤러가 연결한다.</summary>
        public static Func<int, double> AutoRateFn;

        static string Pct(double x) => UiKit.Num((long)Math.Round(x * 100)) + "%";

        public static string Describe(UpgradeId id, int lv)
        {
            switch (id)
            {
                case UpgradeId.AutoLauncher:
                {
                    double now = AutoRateFn != null ? AutoRateFn(lv) : 0, next = AutoRateFn != null ? AutoRateFn(lv + 1) : 0;
                    return $"초당 환호 {now:0.0} → {next:0.0}\n손을 떼도 관객을 모읍니다";
                }
                case UpgradeId.Petals: return "불씨 한 점이 세 갈래로 갈라집니다";
                case UpgradeId.Six: return "세 점이 여섯 갈래 꽃으로 피어납니다";
                case UpgradeId.Halo: return "별의 궤도 · 푸른 타원이 회전합니다";
                case UpgradeId.Tip: return "사라지기 직전 끝이 금빛으로 물듭니다";
                case UpgradeId.LongTrail: return "꼬리 0.12초 → 0.30초";
                case UpgradeId.Willow: return "비단 폭포 · 보랏빛 긴 선이 쏟아집니다";
                case UpgradeId.Mat: return (FestivalSave.Lake ? "호수" : "강변") + " 돗자리 · 5석 → 10석";
                case UpgradeId.Market: return "25석으로 확장 · 1인당 매출 증가";
                case UpgradeId.Boat: return "관람선 증설 · 관객 수용 인원 두 배";
                case UpgradeId.Radius: return lv == 0 ? "꽃 반경 +35% · 연결 거리 증가" : "반경 +17%p · 연결 거리 증가";
                case UpgradeId.Trail: return "점마다 0.12초 빛의 꼬리가 생깁니다";
                case UpgradeId.Layer2: return "0.18초 후 안쪽에 한 겹 더 핍니다";
                case UpgradeId.Split: return "꽃잎 끝에서 작은 잔불이 갈라집니다";
                case UpgradeId.Glitter: return "황금 화원 · 작은 꽃이 차례로 핍니다";
                case UpgradeId.Crown: return "꽃을 감싸는 흰 반짝이 왕관";
                case UpgradeId.Value:
                {
                    double now = Math.Pow(1.18, lv), next = Math.Pow(1.18, lv + 1);
                    string extra = (lv + 1) % 5 == 0 ? "\n이번 단계: 꽃 중심 장식 변화" : "";
                    return "모든 꽃의 기본점 ×1.18\n×" + now.ToString("0.00") + " → ×" + next.ToString("0.00") + extra;
                }
                case UpgradeId.Gold:
                    return "좌판을 늘려 관객 한 명당 소비를 높입니다";
                case UpgradeId.Jackpot:
                    return lv == 0 ? "가끔 ×10 황금 대박이 터집니다\n사고 나서 두 번째 발에 첫 대박" : "대박 확률 " + Pct(0.03 + 0.015 * (lv - 1)) + " → " + Pct(0.03 + 0.015 * lv) + "\n대박 배율 ×" + (10 + 2 * (lv - 1)) + " → ×" + (10 + 2 * lv);
                case UpgradeId.Ignite:
                    return "한 발 장전 " + (Math.Round(69 * Math.Pow(0.87, lv)) / 60.0).ToString("0.00") + "초 → " + (Math.Round(69 * Math.Pow(0.87, lv + 1)) / 60.0).ToString("0.00") + "초\n더 빨리 쏠수록 손 수입이 늘어납니다";
                case UpgradeId.Magazine:
                    return "장전된 발을 " + (1 + lv) + " → " + (2 + lv) + "발까지 모아 둡니다\n꾹 누르면 모아 둔 발이 한꺼번에 나갑니다";
                case UpgradeId.Rapid:
                {
                    int[] g = Skills.RapidGapTicks;
                    return "탄창에서 몰아 쏘는 간격\n" + (g[Math.Min(lv, g.Length - 1)] / 60.0).ToString("0.00") + "초 → " + (g[Math.Min(lv + 1, g.Length - 1)] / 60.0).ToString("0.00") + "초  ·  파파파팍";
                }
                case UpgradeId.Volley:
                    return "한 번 당기면 " + (1 + lv) + " → " + (2 + lv) + "발이 연달아 나갑니다\n조준점 둘레로 퍼져 서로 연쇄를 잇습니다";
                case UpgradeId.Frenzy:
                    return lv == 0 ? "쉬지 않고 " + Rules.HeatMax + "번 당기면 꽃불 폭주 3초\n탄창 무한 · 0.1초 연사 · 점수 ×1.5" : "폭주 시간 " + (2 + lv) + "초 → " + (3 + lv) + "초";
                case UpgradeId.Cyan:
                    return "가운데가 빈 이중 고리 꽃불\n손 발이 빨강·청록을 번갈아 쏩니다 · 다른 색이 이어지면 ×1.5";
                case UpgradeId.Linger:
                    return "모든 꽃의 연결 시간 +0.15초\n지금 +" + (0.15 * lv).ToString("0.00") + "초";
                case UpgradeId.Harmony:
                    return "다른 색 연결 보너스\n×" + (1.5 + 0.15 * lv).ToString("0.00") + " → ×" + (1.5 + 0.15 * (lv + 1)).ToString("0.00");
                case UpgradeId.ChainCap:
                    return "연쇄 배율 최대치\n×" + (1 + 0.25 * (4 + 2 * lv)).ToString("0.0") + " → ×" + (1 + 0.25 * (4 + 2 * (lv + 1))).ToString("0.0");
                case UpgradeId.Reload:
                    return "자동 발사 간격 " + (210 * Math.Pow(0.88, lv) / 60.0).ToString("0.00") + "초 → " + (210 * Math.Pow(0.88, lv + 1) / 60.0).ToString("0.00") + "초";
                case UpgradeId.Tuning:
                    return "자동 꽃의 점수 비율\n" + Pct(Rules.AutoFactor + 0.04 * lv) + " → " + Pct(Rules.AutoFactor + 0.04 * (lv + 1));
            }
            return "";
        }

        public void ShowNextNight(bool show, bool minimized = false)
        {
            nextPanel.gameObject.SetActive(show);
            resumeSettlement.gameObject.SetActive(!show && minimized);
        }
        public bool NextNightVisible => nextPanel.gameObject.activeSelf;

        public void ShowPause(bool show, bool allowReset)
        {
            CancelReset();
            resetButton.interactable = allowReset;
            pauseShade.gameObject.SetActive(show);
            if (show)
            {
                pauseShade.SetAsLastSibling();
                RefreshSettings();
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
            else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (finalePanel != null) return;
            bool covered = DrawerOpen || PickOpen || LegacyOpen;
            settlementGroup.alpha = resumeGroup.alpha = covered ? 0f : 1f;
            settlementGroup.blocksRaycasts = resumeGroup.blocksRaycasts = !covered;
            if (covered)
            {
                bannerT = 99f;
                banner.gameObject.SetActive(false);
            }
            UpdateJuice(dt);
            UpdatePick();
            // 하늘 보상: 0.8초 동안 살짝 떠오르며 사라짐
            foreach (var p in popups)
            {
                if (covered) p.t = 1f;
                if (p.t > 0.8f) { if (p.rt.gameObject.activeSelf) p.rt.gameObject.SetActive(false); continue; }
                p.t += dt;
                float u = p.t / 0.8f;
                float a = u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f;
                float scale = p.t < 0.08f ? Mathf.Lerp(0.7f, 1.12f, p.t / 0.08f) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((p.t - 0.08f) / 0.12f));
                p.rt.anchoredPosition = p.pos + new Vector2(0, 22f * (1f - (1f - u) * (1f - u)));
                p.rt.localScale = Vector3.one * scale * p.size;
                // Hide a passing score while it would cover the current manual aim.
                Vector2 offset = reticle.anchoredPosition - p.rt.anchoredPosition;
                float width = p.width * scale * p.size;
                if (reticle.gameObject.activeSelf && offset.x >= -24f && offset.x <= width + 24f &&
                    Mathf.Abs(offset.y) <= 32f * scale * p.size + 24f) a = 0f;
                p.main.color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, a);
                var sc = p.sub.color;
                p.sub.color = new Color(sc.r, sc.g, sc.b, a);
            }

            toastText.enabled = !pauseShade.gameObject.activeSelf && !banner.gameObject.activeSelf && !DrawerOpen && !PickOpen;
            if (toastText.enabled) toastTime += dt;
            float ta = toastTime < 0.25f ? toastTime / 0.25f : (toastTime > 2.6f ? Mathf.Max(0, 1f - (toastTime - 2.6f) / 0.6f) : 1f);
            toastText.color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, ta);

            goldPulse = Mathf.MoveTowards(goldPulse, 0f, dt * 4f);
            goldText.rectTransform.localScale = Vector3.one * (1f + 0.18f * goldPulse);
            coinIcon.rectTransform.localScale = Vector3.one * (1f + 0.35f * goldPulse);
            cheersPulse = Mathf.MoveTowards(cheersPulse, 0f, dt * 4f);
            cheersText.color = new Color(1,1,1,.86f+.14f*cheersPulse);
            shellRow.localScale = Vector3.Lerp(shellRow.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 8f));
            if (upgradeDot.enabled) upgradeDot.color = new Color(UiKit.Mint.r, UiKit.Mint.g, UiKit.Mint.b, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f));
        }
    }
}
