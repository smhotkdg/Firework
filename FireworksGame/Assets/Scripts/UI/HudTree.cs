using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 불꽃 나무: 가운데 불씨에서 다섯 갈래로 뻗는 강화 나무.
    /// 모든 칸과 선행 경로를 표시하고 누적 환호로 열리는 공방은 공통 명성 표시에서 뻗는다.
    /// </summary>
    public sealed partial class Hud
    {
        static readonly Color[] BranchCol =
        {
            Mats.Hex("#AC4334"), // 불꽃
            Mats.Hex("#905506"), // 가치
            Mats.Hex("#09695C"), // 연쇄
            Mats.Hex("#285B95"), // 자동
            Mats.Hex("#75458D"), // 발사
        };
        static readonly Color PurchaseInk = Mats.Hex("#096451");
        static readonly Color QuietInk = Mats.Hex("#56565C");
        static readonly Color ShortfallInk = Mats.Hex("#9B392D");
        static readonly string[] BranchName = { "불꽃", FestivalSave.Lake ? "호수" : "강변", "연쇄", "자동", "발사" };

        sealed class NodeView
        {
            public UpgradeDef def;
            public RectTransform rt;
            public Image icon, glow, fill, ring, burst;
            public Text label, badge, cost;
            public int lastLevel = -1;
            public float punch, burstT = 9f;
            public bool open;
        }

        sealed class LineView
        {
            public Image img;
            public NodeView b;
        }

        RectTransform treePanel, treeArea, tooltip;
        static readonly Vector2 ReputationAnchor = new Vector2(710,-55);
        Text reputationLabel;
        Text treeGuide, treeGold, tipTitle, tipBody, tipCost, treeForm, treeGoal, routeText, treeNotice;
        Button routeButton;
        static readonly UpgradeId[] Routes = { UpgradeId.Layer2, UpgradeId.Glitter, UpgradeId.Willow };
        int route;
        float noticeUntil;
        void TreeNotice(string msg)
        {
            treeNotice.text = msg;
            noticeUntil = Time.unscaledTime + 2.6f;
        }
        readonly List<NodeView> nodes = new List<NodeView>();
        readonly List<LineView> lines = new List<LineView>();
        NodeView hovered;
        Image rootGlow;
        public bool DrawerOpen { get; private set; }

        static Sprite TreeIcon(UpgradeDef d)
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            int rays = d.Id == UpgradeId.Petals ? 3 : d.Id == UpgradeId.Six ? 6 : 5 + (int)d.Id % 5;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = (new Vector2(x, y) - Vector2.one * 23.5f) / 24f;
                float r = p.magnitude;
                float angle = Mathf.Atan2(p.x, p.y);
                bool ink = d.Branch switch {
                    Branch.Value => (p - Vector2.up * 0.38f).magnitude < 0.31f ||
                        (p.y < 0 && (p + Vector2.up * 0.64f).magnitude < 0.61f),
                    Branch.Auto => Mathf.Abs(p.y + 0.65f) < 0.10f && Mathf.Abs(p.x) < 0.8f ||
                        Mathf.Abs(p.x - 0.35f * p.y) < 0.28f && Mathf.Abs(p.y) < 0.63f,
                    Branch.Chain => Mathf.Abs((p - Vector2.one * 0.23f).magnitude - 0.44f) < 0.1f ||
                        Mathf.Abs((p + Vector2.one * 0.23f).magnitude - 0.44f) < 0.1f,
                    Branch.Fire => Mathf.Abs(p.y) < 0.84f && Mathf.Abs(p.x - p.y * 0.6f + Mathf.Sign(p.y) * 0.21f) < 0.23f,
                    _ => d.Id == UpgradeId.Halo ? Mathf.Abs(r - 0.68f) < 0.1f :
                        r < 0.9f && Mathf.Abs(Mathf.Sin(angle * rays / 2)) * r < 0.17f
                };
                // Give the economic and signature branches distinct silhouettes.
                switch (d.Id)
                {
                    case UpgradeId.Market:
                        ink = p.y > 0.05f && p.y < 0.7f && Mathf.Abs(p.x) < 0.86f - p.y * 0.48f ||
                              p.y < 0 && p.y > -0.7f && (Mathf.Abs(Mathf.Abs(p.x)-0.53f)<0.10f ||
                              p.y < -0.36f && Mathf.Abs(p.x) < 0.65f);
                        break;
                    case UpgradeId.Boat:
                        ink = p.y < -0.1f && p.y > -0.58f && Mathf.Abs(p.x) < 0.94f + p.y * 0.65f ||
                              p.y > 0 && p.y < 0.9f && p.x >= -0.13f && p.x < 0.67f - p.y * 0.8f;
                        break;
                    case UpgradeId.Gold:
                    case UpgradeId.Value:
                        ink = Mathf.Abs(r - 0.66f) < 0.1f || (d.Id == UpgradeId.Gold ?
                            Mathf.Abs(p.x) < 0.12f && Mathf.Abs(p.y) < 0.35f : Mathf.Abs(p.x)+Mathf.Abs(p.y) < 0.4f);
                        break;
                    case UpgradeId.Willow:
                        ink = Mathf.Abs(p.y - 0.65f + 2 * p.x * p.x) < 0.19f || Mathf.Abs(p.x) < 0.085f && Mathf.Abs(p.y) < 0.72f;
                        break;
                    case UpgradeId.Glitter:
                        ink = Mathf.Abs(p.x*p.y) < 0.085f && r < 0.86f;
                        break;
                    case UpgradeId.Trail:
                    case UpgradeId.LongTrail:
                        ink = (p - Vector2.one * 0.4f).magnitude < 0.28f ||
                            Mathf.Abs(p.x-p.y) < 0.14f && p.x < 0.41f && p.x > (d.Id == UpgradeId.Trail ? -0.32f : -0.75f);
                        break;
                }
                if (UpgradeDefs.IsShow(d.Id))
                {
                    int index = d.Id-UpgradeId.Saturn;
                    float band = Mathf.Abs(p.x+.28f*p.y);
                    ink = index switch
                    {
                        0 => r<.35f || Mathf.Abs(new Vector2(p.x, 3*p.y-p.x).magnitude-.8f)<.15f,
                        1 => Mathf.Abs(new Vector2(Mathf.Abs(p.x)-.44f,p.y).magnitude-.34f)<.11f,
                        2 => r<.93f && Mathf.Abs(Mathf.Sin(angle+5*r))<.39f,
                        3 => Mathf.Abs(r-.6f)<.12f || r<.94f && Mathf.Abs(Mathf.Sin(angle*6))<.19f,
                        4 => Mathf.Abs(p.y-.56f+2*p.x*p.x)<.21f || band<.08f,
                        5 => band<.1f || Mathf.Abs(band-.57f)<.1f && Mathf.Abs(p.y)<.67f,
                        6 => Mathf.Abs(Mathf.Abs(p.x)-Mathf.Abs(p.y))<.16f && r<.95f,
                        7 => Mathf.Abs(p.y+.4f)<.12f || p.y>-.4f && Mathf.Abs(p.x)<.73f && Mathf.Abs(Mathf.Sin(7*p.x))<.53f,
                        9 => Mathf.Abs(p.x)<.1f || Mathf.Abs(p.y-.56f+p.x*p.x)<.15f,
                        10 => r<.24f || Mathf.Abs(r-.72f-.1f*Mathf.Sin(6*angle))<.11f,
                        _ => r<.18f || Mathf.Abs(r-.6f-.2f*Mathf.Cos(index==8 ? 7*angle : 5*angle))<.13f
                    };
                }
                texture.SetPixel(x, y, ink ? Color.white : Color.clear);
            }
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
        }

        void BuildTree()
        {
            var bg = UiKit.Sheet("Tree", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            treePanel = bg.rectTransform;
            treePanel.anchorMin = Vector2.zero;
            treePanel.anchorMax = Vector2.one;
            treePanel.offsetMin = treePanel.offsetMax = Vector2.zero;
            bg.raycastTarget = true;

            var title = UiKit.Label("Title", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 40), 30, TextAnchor.MiddleLeft, UiKit.Cream);
            title.text = "불꽃 나무";
            treeGuide = UiKit.Label("Sub", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -72), new Vector2(700, 24), 16, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.7f, 0.65f));

            treeForm = UiKit.Label("Form", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -104), new Vector2(900, 26), 19, TextAnchor.MiddleLeft, UiKit.Mint);
            var close = UiKit.Btn("Close", treePanel, Vector2.one, Vector2.one, new Vector2(-40, -26), new Vector2(208, 50), "닫기    U / Esc    ×", 20, out _);
            close.onClick.AddListener(() => { if (DrawerOpen) TagClicked?.Invoke(); });
            treeGoal = UiKit.Label("Goal", treePanel, Vector2.up, Vector2.up, new Vector2(42, -136),
                new Vector2(1140, 28), 19, TextAnchor.MiddleLeft, UiKit.Cream);
            routeButton = UiKit.Btn("Route", treePanel, Vector2.one, Vector2.one, new Vector2(-40, -108),
                new Vector2(300, 48), "", 18, out routeText);
            routeButton.onClick.AddListener(() => route = (route + 1) % Routes.Length);
            treeNotice = UiKit.Label("Notice", treePanel, new Vector2(0.5f,1), new Vector2(0.5f,1),
                new Vector2(0,-176), new Vector2(1180, 34), 22, TextAnchor.MiddleCenter, UiKit.Mint);
            var coin = UiKit.Img("Coin", treePanel, UiKit.Circle, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-380, -46), new Vector2(22, 22), Mats.Hex("#905506"));
            UiKit.Img("Core", coin.transform, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10), Mats.Hex("#C98A2E"));
            treeGold = UiKit.Label("Gold", treePanel, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(-352, -46), new Vector2(290, 36), 22, TextAnchor.MiddleLeft, UiKit.Cream, true);
            treeGold.resizeTextForBestFit = true;
            treeGold.resizeTextMinSize = 14;
            treeGold.resizeTextMaxSize = 23;
            treeGold.horizontalOverflow = HorizontalWrapMode.Wrap;

            BuildMap();

            void Heading(string name,float x,float y,Color ink)
            {
                var label = UiKit.Label(name,treeArea,Center,Center,new Vector2(x,y),new Vector2(230,34),23,TextAnchor.MiddleCenter,ink);
                label.text = name;
                UiKit.Pigment(label,ink);
            }
            Heading("별의 궤도",-497,478,inks[0]);
            Heading("황금 화원",-505,-147,inks[2]);
            Heading("비단 폭포",-480,-477,inks[1]);
            Heading("연쇄",210,199,BranchCol[2]);
            Heading("발사",540,42,BranchCol[4]);
            Heading(BranchName[1],620,-68,BranchCol[1]);
            Heading("자동",138,-315,BranchCol[3]);
            Heading("불꽃 공방",846,313,PurchaseInk);
            Heading("12단계마다 도안",846,275,QuietInk);

            // 가운데 불씨
            rootGlow = UiKit.Img("RootGlow", treeArea, UiKit.SoftDot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170), new Color(1f, 0.6f, 0.3f, 0.5f));
            var byId = new Dictionary<UpgradeId, NodeView>();
            var lineLayer = UiKit.Rect("Lines", treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            lineLayer.SetAsFirstSibling();
            var fame = UiKit.Img("Applause",treeArea,UiKit.Circle,Center,Center,ReputationAnchor,
                new Vector2(94,94),Color.white);
            UiKit.Pigment(fame,Mats.Hex("#DBE9E3"));
            fame.raycastTarget = false;
            reputationLabel = UiKit.Label("Reputation",fame.transform,Center,Center,Vector2.zero,
                new Vector2(118,68),19,TextAnchor.MiddleCenter,PurchaseInk);
            UiKit.Pigment(reputationLabel,PurchaseInk);
            foreach (var d in UpgradeDefs.All)
            {
                var nv = new NodeView { def = d };
                nv.rt = UiKit.Rect("Node " + d.Id, treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), TreePosition(d.Id), new Vector2(84, 84));
                var col = NodeInk(d);
                nv.glow = UiKit.Img("Glow", nv.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(97, 94), new Color(col.r, col.g, col.b, 0f));
                nv.burst = UiKit.Img("Burst", nv.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80), new Color(col.r, col.g, col.b, 0f));
                nv.fill = UiKit.Img("Fill", nv.rt, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68, 68), new Color(0.06f, 0.07f, 0.13f, 1f));
                nv.ring = UiKit.Img("Ring", nv.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76, 76), col);
                nv.ring.rectTransform.sizeDelta = Vector2.one * 82;
                nv.icon = UiKit.Img("Symbol", nv.rt, TreeIcon(d), Vector2.one * 0.5f, Vector2.one * 0.5f,
                    new Vector2(0, 10), new Vector2(36, 36), col);
                nv.icon.raycastTarget = false;
                nv.label = UiKit.Label("Label", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -17), new Vector2(84, 24), 19, TextAnchor.MiddleCenter, UiKit.Cream);
                nv.badge = UiKit.Label("Badge", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 52), new Vector2(110, 22), 18, TextAnchor.MiddleCenter, UiKit.Cream, true);
                nv.cost = UiKit.Label("Cost", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(130, 24), 19, TextAnchor.MiddleCenter, UiKit.Cream, true);
                nv.glow.raycastTarget = nv.burst.raycastTarget = nv.ring.raycastTarget = false;
                foreach (Graphic item in new Graphic[] { nv.fill, nv.ring, nv.glow, nv.icon, nv.badge, nv.cost })
                    UiKit.Pigment(item, item.color);
                nv.fill.raycastTarget = true;

                var btn = nv.fill.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                var id = d.Id;
                btn.onClick.AddListener(() => BuyRequested?.Invoke(id));
                var trig = nv.fill.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => hovered = nv);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => { if (hovered == nv) hovered = null; });
                trig.triggers.Add(enter);
                trig.triggers.Add(exit);

                nodes.Add(nv);
                byId[d.Id] = nv;
            }
            // 부모에서 자식으로 연결
            foreach (var nv in nodes)
            {
                if (UpgradeDefs.IsWorkshop(nv.def.Id)) AddLine(lineLayer,null,nv);
                foreach (var p in nv.def.Parents) AddLine(lineLayer, byId[p], nv);
            }

            // 설명 창
            var tipImg = UiKit.Img("Tooltip", treePanel, UiKit.Round, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(1160, 112), new Color(0.04f, 0.05f, 0.11f, 0.96f), true);
            tooltip = tipImg.rectTransform;
            tipImg.raycastTarget = false;
            tipTitle = UiKit.Label("Title", tooltip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -14), new Vector2(356, 32), 22, TextAnchor.MiddleLeft, UiKit.Cream);
            UiKit.Pigment(tipTitle, QuietInk);
            tipBody = UiKit.Label("Body", tooltip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(414, -4), new Vector2(718, 104), 18, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.78f, 0.9f));
            tipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tipCost = UiKit.Label("Cost", tooltip, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 18), new Vector2(374, 32), 18, TextAnchor.MiddleLeft, UiKit.Cream);
            foreach (var t in new[] { tipTitle, tipBody, tipCost }) t.raycastTarget = false;
            tooltip.gameObject.SetActive(false);

            BuildPatterns();
            treePanel.gameObject.SetActive(false);
        }

        void AddLine(RectTransform layer, NodeView a, NodeView b)
        {
            var img = UiKit.Img("Line", layer, UiKit.Stroke, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10, 4), Color.white);
            UiKit.Pigment(img, Color.white);
            img.raycastTarget = false;
            Vector2 pa = a != null ? a.rt.anchoredPosition : ReputationAnchor;
            Vector2 pb = b.rt.anchoredPosition;
            Vector2 d = pb - pa;
            img.rectTransform.anchoredPosition = pa;
            img.rectTransform.sizeDelta = new Vector2(d.magnitude, 5);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            lines.Add(new LineView { img = img, b = b });
        }

        public void OpenDrawer(bool open)
        {
            DrawerOpen = open;
            treePanel.gameObject.SetActive(open);
            if (open) treePanel.SetAsLastSibling(); // 다음 밤 버튼·보상 숫자보다 위
            if (open)
            {
                SetHidden(false);
                tagButton.gameObject.SetActive(false);
                toastTime = 99f;
            }
            if (!open) { hovered = null; noticeUntil = 0f; }
            else if (lastEco != null)
                route = lastEco.Levels[(int)UpgradeId.LongTrail] > 0 ? 2 :
                    lastEco.Levels[(int)UpgradeId.Tip] > 0 ? 1 : 0;
            // 첫 프레임부터 칸 상태가 맞게 그려지도록 바로 갱신한다
            if (open && lastEco != null) RefreshDrawer(lastEco, lastEco.Night);
        }

        Economy lastEco;
        int lastNight = 1;

        string Effect(UpgradeDef d,int lv)
        {
            if (UpgradeDefs.IsShow(d.Id))
            {
                string how = lv==0 ? "구매하면 해당 주력으로 전환됩니다." : "클릭해 고정 · 다시 클릭하면 이 주력의 연출을 순서대로 발사";
                return ShowHints[d.Id-UpgradeId.Saturn]+"\n"+how;
            }
            if (UpgradeDefs.IsWorkshop(d.Id)) return craftEffects[d.Id-UpgradeId.Prism] + " / 단계   ·   공방 합계 12단계마다 직접 발사 도안 추가";
            if (!UpgradeDefs.IsSpecialty(d.Id)) return Describe(d.Id,lv);
            return Effects[d.Id-UpgradeId.OrbitReach] + " / 단계   ·   " + Economy.StyleName(Specialty.Style(d.Id)) +
                "\n구매 시 해당 주력으로 전환됩니다. 선택한 주력의 심화 효과만 적용됩니다.";
        }

        static string LevelText(UpgradeDef d, int lv, int cap)
        {
            if (d.IsCount) return lv + "/" + cap + "대";
            if (d.Max == 1) return lv > 0 ? "보유" : "";
            return lv + "/" + cap;
        }

        // Highlight the selected branch, including prerequisites already purchased.
        static bool OnPath(UpgradeId id, UpgradeId goal)
        {
            if (id == goal) return true;
            foreach (var parent in UpgradeDefs.Get(goal).Parents)
                if (OnPath(id, parent)) return true;
            return false;
        }

        public void RefreshDrawer(Economy eco, int night)
        {
            lastEco = eco;
            lastNight = eco.Standing;
            if (!DrawerOpen) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            treeGuide.text = eco.HasLegacy ?
                $"영구 능력    기술자 Lv.{eco.Gifts[(int)Legacy.Engineer]}    메아리 Lv.{eco.Gifts[(int)Legacy.Echo]}    단골손님 Lv.{eco.Gifts[(int)Legacy.Patron]}" :
                "색이 있는 칸을 눌러 강화  ·  회색 칸에 마우스를 올려 조건 확인  ·  보유한 주력은 무료 전환";
            treeGold.text = $"{UiKit.Short(eco.Gold)}   +{eco.Income:0.##}/초";
            int form = Skills.Form(eco.Levels);
            treeForm.text = $"관객 {eco.Guests}/{eco.Capacity}  ·  대기 {UiKit.Short(eco.Waiting)}   /   주력  {Economy.StyleName(eco.Style)}   /   {Skills.FormName[form]}";
            bool first = night == 1;
            if (eco.ShowFor(0)>0)
                treeForm.text += eco.PinnedShow>0 ? "   /   "+UpgradeDefs.Get(UpgradeId.Saturn+(eco.PinnedShow-1)).Name+" 고정" : "   /   연출 순환";
            var goal = Routes[route];
            var step = first && !eco.Special ? eco.NextStep(goal) : null;
            var seat = eco.NextSeat();
            routeButton.gameObject.SetActive(first && !eco.Special);
            routeText.text = $"경로 변경    {UpgradeDefs.Get(goal).Name}    {route+1}/3  ›";
            string seats = seat.HasValue ? SeatHint(eco) : "";
            string action = step.HasValue ? $"{UpgradeDefs.Get(goal).Name} 경로   →   {UpgradeDefs.Get(step.Value).Name} {UiKit.Num(eco.NextCost(step.Value))}금" : "특별 연출 완료";
            treeGoal.text = first ? $"누적 환호 {UiKit.Short(eco.TotalCheers)}/{UiKit.Short(eco.GoalTotal)}{seats}    ·    추천  {action}" :
                $"{NightDefs.NameKo[eco.Standing]}    누적 환호 {UiKit.Short(eco.TotalCheers)}/{UiKit.Short(eco.GoalTotal)}{seats}";
            if (eco.TotalCheers >= eco.GoalTotal && !festivalComplete)
                treeGoal.text = "누적 환호 목표 달성    ·    창을 닫고 Enter로 " + (night == NightDefs.Target.Length-1 ? "피날레 시작" : "명성 보상 받기");
            if (t >= noticeUntil) treeNotice.text = "";
            RefreshPatterns(eco);
            reputationLabel.text = "누적 환호\n"+UiKit.Short(eco.TotalCheers);
            // 안내와 하단 설명 영역은 노드와 겹치지 않게 비운다.
            LayoutMap();
            rootGlow.color = new Color(1f, 0.6f, 0.3f, 0.35f + 0.12f * Mathf.Sin(t * 2f));

            foreach (var nv in nodes)
            {
                var d = nv.def;
                int lv = eco.Levels[(int)d.Id];
                nv.open = eco.IsOpen(d.Id);
                if (nv.lastLevel >= 0 && lv > nv.lastLevel) { nv.punch = 1f; nv.burstT = 0f; }
                nv.lastLevel = lv;

                var col = NodeInk(d);
                int cap = eco.CapOf(d.Id);
                bool full = lv >= d.Max;
                bool maxed = lv >= cap;
                long cost = maxed ? 0 : eco.NextCost(d.Id);
                bool afford = nv.open && !maxed && eco.Gold >= cost;

                bool showIcon = nv.open || UpgradeDefs.IsShow(d.Id);
                nv.icon.enabled = showIcon;
                nv.icon.color = !nv.open ? QuietInk : lv > 0 ? Color.white : col;
                nv.label.rectTransform.anchoredPosition = new Vector2(0, showIcon ? -17 : 0);
                if (!nv.open)
                {
                    nv.label.text = TreeName(d);
                    nv.label.color = Color.white;
                    nv.fill.color = new Color(.89f,.89f,.89f);
                    nv.ring.color = new Color(.35f,.35f,.35f,.52f);
                    nv.glow.color = new Color(col.r, col.g, col.b, 0f);
                    nv.badge.text = "";
                    nv.cost.text = "";
                }
                else
                {
                    nv.label.text = TreeName(d);
                    if (lv > 0)
                    {
                        nv.fill.color = col;
                        nv.label.color = new Color(0.1f, 0.05f, 0.03f);
                    }
                    else
                    {
                        nv.fill.color = Color.Lerp(Color.white, col, afford ? .13f : .045f);
                        nv.label.color = UiKit.Cream;
                    }
                    bool focus = nv == hovered || d.Id == step || d.Id == seat;
                    float pulse = afford && focus ? 0.5f + 0.5f * Mathf.Sin(t * 4f + nv.rt.anchoredPosition.x * 0.01f) : 0f;
                    nv.ring.color = new Color(col.r, col.g, col.b, afford ? 0.80f + 0.2f * pulse : (lv > 0 ? 0.9f : 0.4f));
                    if (afford && focus) nv.ring.color = col;
                    nv.glow.color = new Color(col.r, col.g, col.b, afford && focus ? 0.66f + 0.28f * pulse : 0f);
                    nv.badge.text = LevelText(d, lv, cap);
                    nv.badge.color = new Color(col.r, col.g, col.b, 0.95f);
                    if (full) { nv.cost.text = d.Max > 1 ? "최대" : ""; nv.cost.color = QuietInk; }
                    else if (maxed) { nv.cost.text = UiKit.Short(NextUnlock(d,lv)) + " 환호"; nv.cost.color = QuietInk; }
                    else { nv.cost.text = UiKit.Short(cost) + "금"; nv.cost.color = afford ? PurchaseInk : ShortfallInk; }
                }

                if (lv > 0 && Economy.StyleFor(d.Id) != PathStyle.None)
                {
                    bool selected = Economy.StyleFor(d.Id) == eco.Style;
                    nv.cost.text = selected ? "주력" : "전환";
                    nv.cost.color = selected ? PurchaseInk : QuietInk;
                    if (selected) nv.ring.color = PurchaseInk;
                }
                if (lv>0 && UpgradeDefs.IsShow(d.Id))
                {
                    bool pinned = eco.PinnedShow==UpgradeDefs.ShowNumber(d.Id);
                    bool active = eco.Style==UpgradeDefs.ShowStyle(d.Id) && eco.PinnedShow==0;
                    nv.cost.text = pinned ? "고정" : active ? "순환" : "선택";
                    nv.cost.color = pinned || active ? PurchaseInk : QuietInk;
                    nv.badge.text = "";
                }
                if (nv.open && (d.Id == seat || d.Id == step))
                {
                    nv.badge.text = d.Id == seat ? "좌석 확대" : "추천";
                    nv.badge.color = nv.ring.color = col;
                }
                nv.punch = Mathf.MoveTowards(nv.punch, 0f, dt * 3f);
                float hover = hovered == nv ? 1.04f : 1f;
                nv.rt.localScale = Vector3.one * (hover + 0.09f * nv.punch * nv.punch);
                if (nv.burstT < 1f)
                {
                    nv.burstT += dt * 1.6f;
                    float u = nv.burstT;
                    nv.burst.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(76f, 220f, 1f - (1f - u) * (1f - u));
                    nv.burst.color = new Color(col.r, col.g, col.b, 0.9f * (1f - u));
                }
                else nv.burst.color = new Color(col.r, col.g, col.b, 0f);
            }

            foreach (var l in lines)
            {
                var col = NodeInk(l.b.def);
                bool lit = eco.Levels[(int)l.b.def.Id] > 0;
                bool active = hovered != null ? OnPath(l.b.def.Id, hovered.def.Id) :
                    step.HasValue && OnPath(l.b.def.Id, goal);
                l.img.color = active ? col : lit ? new Color(col.r, col.g, col.b, 0.72f) : new Color(col.r, col.g, col.b, l.b.open ? 0.61f : 0.40f);
                l.img.rectTransform.sizeDelta = new Vector2(l.img.rectTransform.sizeDelta.x, active ? 10f : lit ? 7f : 5f);
            }

            // 설명 창
            if (hovered != null)
            {
                var d = hovered.def;
                int lv = eco.Levels[(int)d.Id];
                tooltip.gameObject.SetActive(true);
                tooltip.localScale = Vector3.one * Mathf.Min(1f, (root.rect.width - 40f) / 1160f);
                var col = NodeInk(d);
                if (!hovered.open)
                {
                    tipTitle.text = d.Name;
                    tipTitle.color = QuietInk;
                    string need = "";
                    foreach (var pid in d.Parents)
                    {
                        var pd = UpgradeDefs.Get(pid);
                        if (eco.Levels[(int)pid] < d.ParentMin) need += (need.Length > 0 ? ", " : "") + pd.Name + (d.ParentMin > 1 ? " Lv" + d.ParentMin : "");
                    }
                    if (d.UnlockNight > lastNight) need += (need.Length > 0 ? ", " : "") + "누적 환호 " + UiKit.Short(NightDefs.UnlockAt(d.UnlockNight));
                    tipBody.text = Effect(d,lv) + "\n필요  " + need;
                    tipCost.text = "";
                }
                else
                {
                    int cap = eco.CapOf(d.Id);
                    tipTitle.text = d.Name + (d.Max > 1 && !d.IsCount ? "   Lv " + lv + "/" + cap : d.IsCount ? "   " + lv + "/" + cap + "대" : "");
                    tipTitle.color = col;
                    tipBody.text = Effect(d,lv);
                    if (d.Applause > 0) tipBody.text += "\n기본 환호 +" + d.Applause;
                    if (lv > 0 && Economy.StyleFor(d.Id) != PathStyle.None) tipBody.text += "\n클릭해 주력 변경 · 무료";
                    if (lv < cap && d.Branch == Branch.Value)
                    {
                        var after = new Economy { TotalCheers = eco.TotalCheers, Gifts = eco.Gifts, Style = eco.Style };
                        eco.Levels.CopyTo(after.Levels, 0);
                        after.Levels[(int)d.Id]++;
                        if (after.Income != eco.Income || after.Capacity != eco.Capacity)
                            tipBody.text += $"\n입장 +{after.Guests-eco.Guests}명 · +{after.Income-eco.Income:0.00} 금/초";
                    }
                    if (lv >= d.Max) { tipCost.text = d.Max > 1 ? "최대 단계" : "보유"; tipCost.color = new Color(1f, 0.9f, 0.7f, 0.6f); }
                    else if (lv >= cap) { tipCost.text = "다음 단계  ·  누적 환호 " + UiKit.Short(NextUnlock(d,lv)); tipCost.color = new Color(0.7f, 0.85f, 1f, 0.8f); }
                    else
                    {
                        long cost = eco.NextCost(d.Id);
                        bool can = eco.Gold >= cost;
                        tipCost.text = can ? UiKit.Num(cost) + "금" + "   클릭해서 구매" : UiKit.Num(cost) + "금" + "   (" + UiKit.Num(cost - eco.Gold) + " 부족)";
                        tipCost.color = can ? UiKit.Cream : new Color(1f, 0.7f, 0.6f, 0.8f);
                    }
                }
            }
            else tooltip.gameObject.SetActive(false);
        }
    }
}
