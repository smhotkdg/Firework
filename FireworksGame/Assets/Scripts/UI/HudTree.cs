using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 불꽃 나무: 가운데 불씨에서 네 갈래로 뻗는 강화 나무.
    /// 산 칸은 갈래 색으로 차오르고, 살 수 있는 칸은 숨 쉬듯 빛나며, 그다음 칸은 '?'로 미리 보인다.
    /// </summary>
    public sealed partial class Hud
    {
        static readonly Color[] BranchCol =
        {
            Mats.Hex("#FF6A55"), // 불꽃
            Mats.Hex("#FFC462"), // 가치
            Mats.Hex("#55F4D1"), // 연쇄
            Mats.Hex("#8FB8FF"), // 자동
            Mats.Hex("#FF8FC8"), // 발사
        };
        static readonly string[] BranchName = { "불꽃", "가치", "연쇄", "자동", "발사" };

        sealed class NodeView
        {
            public UpgradeDef def;
            public RectTransform rt;
            public Image glow, fill, ring, burst;
            public Text label, badge, cost;
            public int lastLevel = -1;
            public float punch, burstT = 9f;
            public bool visible, open;
        }

        sealed class LineView
        {
            public Image img;
            public NodeView a, b;
        }

        RectTransform treePanel, treeArea, tooltip;
        Text treeGold, tipTitle, tipBody, tipCost, treeForm;
        readonly List<NodeView> nodes = new List<NodeView>();
        readonly List<LineView> lines = new List<LineView>();
        NodeView hovered;
        Image rootGlow;
        public bool DrawerOpen { get; private set; }

        void BuildTree()
        {
            var bg = UiKit.Img("Tree", root, UiKit.Round, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.01f, 0.015f, 0.05f, 0.72f), true);
            treePanel = bg.rectTransform;
            treePanel.anchorMin = Vector2.zero;
            treePanel.anchorMax = Vector2.one;
            treePanel.offsetMin = treePanel.offsetMax = Vector2.zero;
            bg.raycastTarget = true;

            var title = UiKit.Label("Title", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 40), 30, TextAnchor.MiddleLeft, UiKit.Cream);
            title.text = "불꽃 나무";
            var sub = UiKit.Label("Sub", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -72), new Vector2(700, 24), 16, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.7f, 0.65f));
            sub.text = "칸을 눌러 사세요  ·  산 칸 옆으로 새 가지가 열립니다";
            treeForm = UiKit.Label("Form", treePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -104), new Vector2(900, 26), 19, TextAnchor.MiddleLeft, BranchCol[0]);
            var close = UiKit.Label("Close", treePanel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -34), new Vector2(240, 28), 17, TextAnchor.MiddleRight, new Color(1f, 0.9f, 0.7f, 0.7f));
            close.text = "U / Esc  닫기";
            var coin = UiKit.Img("Coin", treePanel, UiKit.Circle, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-70, -46), new Vector2(22, 22), Mats.Hex("#FFC462"));
            UiKit.Img("Core", coin.transform, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10), Mats.Hex("#C98A2E"));
            treeGold = UiKit.Label("Gold", treePanel, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(-50, -46), new Vector2(300, 36), 30, TextAnchor.MiddleLeft, UiKit.Cream, true);

            treeArea = UiKit.Rect("Area", treePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(10, 10));

            // 갈래 이름 (네 방향)
            Vector2[] bpos = { new Vector2(-470, 380), new Vector2(420, 380), new Vector2(-470, -360), new Vector2(420, -360), new Vector2(150, -385) };
            for (int i = 0; i < bpos.Length; i++)
            {
                var bl = UiKit.Label("Branch" + i, treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), bpos[i], new Vector2(200, 28), 20, TextAnchor.MiddleCenter, new Color(BranchCol[i].r, BranchCol[i].g, BranchCol[i].b, 0.75f));
                bl.text = BranchName[i];
            }

            // 가운데 불씨
            rootGlow = UiKit.Img("RootGlow", treeArea, UiKit.SoftDot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170), new Color(1f, 0.6f, 0.3f, 0.5f));
            UiKit.Img("Root", treeArea, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 62), new Color(1f, 0.55f, 0.25f, 1f));
            var rl = UiKit.Label("RootLabel", treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 26), 17, TextAnchor.MiddleCenter, new Color(0.15f, 0.05f, 0.02f));
            rl.text = "불씨";

            var byId = new Dictionary<UpgradeId, NodeView>();
            var lineLayer = UiKit.Rect("Lines", treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            lineLayer.SetAsFirstSibling();
            foreach (var d in UpgradeDefs.All)
            {
                var nv = new NodeView { def = d };
                nv.rt = UiKit.Rect("Node " + d.Id, treeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(d.X, d.Y), new Vector2(84, 84));
                var col = BranchCol[(int)d.Branch];
                nv.glow = UiKit.Img("Glow", nv.rt, UiKit.SoftDot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150), new Color(col.r, col.g, col.b, 0f));
                nv.burst = UiKit.Img("Burst", nv.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80), new Color(col.r, col.g, col.b, 0f));
                nv.fill = UiKit.Img("Fill", nv.rt, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68, 68), new Color(0.06f, 0.07f, 0.13f, 1f));
                nv.ring = UiKit.Img("Ring", nv.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76, 76), col);
                nv.label = UiKit.Label("Label", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(84, 26), 18, TextAnchor.MiddleCenter, UiKit.Cream);
                nv.badge = UiKit.Label("Badge", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 48), new Vector2(110, 20), 14, TextAnchor.MiddleCenter, UiKit.Cream, true);
                nv.cost = UiKit.Label("Cost", nv.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(130, 22), 16, TextAnchor.MiddleCenter, UiKit.Cream, true);
                nv.glow.raycastTarget = nv.burst.raycastTarget = nv.ring.raycastTarget = false;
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
            // 줄기: 부모 → 자식. 부모가 없는 첫 칸은 불씨에서 뻗는다
            foreach (var nv in nodes)
            {
                if (nv.def.Parents.Length == 0) AddLine(lineLayer, null, nv);
                foreach (var p in nv.def.Parents) AddLine(lineLayer, byId[p], nv);
            }

            // 설명 창
            var tipImg = UiKit.Img("Tooltip", treePanel, UiKit.Round, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Vector2.zero, new Vector2(340, 150), new Color(0.04f, 0.05f, 0.11f, 0.96f), true);
            tooltip = tipImg.rectTransform;
            tipImg.raycastTarget = false;
            tipTitle = UiKit.Label("Title", tooltip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(310, 28), 20, TextAnchor.MiddleLeft, UiKit.Cream);
            tipBody = UiKit.Label("Body", tooltip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -44), new Vector2(310, 66), 16, TextAnchor.UpperLeft, new Color(1f, 0.92f, 0.78f, 0.9f));
            tipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tipCost = UiKit.Label("Cost", tooltip, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 12), new Vector2(310, 24), 17, TextAnchor.MiddleLeft, UiKit.Cream);
            foreach (var t in new[] { tipTitle, tipBody, tipCost }) t.raycastTarget = false;
            tooltip.gameObject.SetActive(false);

            treePanel.gameObject.SetActive(false);
        }

        void AddLine(RectTransform layer, NodeView a, NodeView b)
        {
            var img = UiKit.Img("Line", layer, UiKit.Round, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10, 4), Color.white, true);
            img.raycastTarget = false;
            Vector2 pa = a != null ? new Vector2(a.def.X, a.def.Y) : Vector2.zero;
            Vector2 pb = new Vector2(b.def.X, b.def.Y);
            Vector2 d = pb - pa;
            img.rectTransform.anchoredPosition = pa;
            img.rectTransform.sizeDelta = new Vector2(d.magnitude, 5);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            lines.Add(new LineView { img = img, a = a, b = b });
        }

        public void OpenDrawer(bool open)
        {
            DrawerOpen = open;
            treePanel.gameObject.SetActive(open);
            if (open) treePanel.SetAsLastSibling(); // 다음 밤 버튼·보상 숫자보다 위
            if (open) tagButton.gameObject.SetActive(false);
            if (!open) hovered = null;
            // 첫 프레임부터 칸 상태가 맞게 그려지도록 바로 갱신한다
            if (open && lastEco != null) RefreshDrawer(lastEco, lastNight);
        }

        Economy lastEco;
        int lastNight = 1;

        static string LevelText(UpgradeDef d, int lv, int cap)
        {
            if (d.IsCount) return lv + "/" + cap + "대";
            if (d.Max == 1) return lv > 0 ? "보유" : "";
            return lv + "/" + cap;
        }

        public void RefreshDrawer(Economy eco, int night)
        {
            lastEco = eco;
            lastNight = night;
            if (!DrawerOpen) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            treeGold.text = UiKit.Num(eco.Gold);
            int form = Skills.Form(eco.Levels);
            int score = Skills.BloomScore(eco.Levels);
            treeForm.text = form + 1 < Skills.FormAt.Length
                ? "불꽃 모양  " + Skills.FormName[form] + "   ·   다음 진화 '" + Skills.FormName[form + 1] + "'까지 불꽃 갈래 " + (Skills.FormAt[form + 1] - score) + "단계"
                : "불꽃 모양  " + Skills.FormName[form] + "   ·   마지막 진화 완료";

            // 화면이 좁으면 나무 전체를 줄여서 보여 준다 (4:3, 16:10)
            float halfW = root.rect.width * 0.5f;
            float scale = Mathf.Min(1f, (halfW - 40f) / 800f, (root.rect.height * 0.5f - 60f) / 410f);
            treeArea.localScale = Vector3.one * scale;
            rootGlow.color = new Color(1f, 0.6f, 0.3f, 0.35f + 0.12f * Mathf.Sin(t * 2f));

            foreach (var nv in nodes)
            {
                var d = nv.def;
                int lv = eco.Levels[(int)d.Id];
                nv.open = d.UnlockNight <= night && UpgradeDefs.ParentsMet(d, eco.Levels);
                bool peek = false;
                if (!nv.open)
                    foreach (var p in d.Parents)
                        if (UpgradeDefs.ParentsMet(UpgradeDefs.Get(p), eco.Levels) && eco.Levels[(int)p] > 0) peek = true;
                nv.visible = nv.open || peek;
                nv.rt.gameObject.SetActive(nv.visible);
                if (!nv.visible) continue;

                if (nv.lastLevel >= 0 && lv > nv.lastLevel) { nv.punch = 1f; nv.burstT = 0f; }
                if (nv.lastLevel >= 0 && nv.lastLevel == 0 && lv == 0 && nv.open && nv.label.text == "?") { nv.punch = 0.6f; }
                nv.lastLevel = lv;

                var col = BranchCol[(int)d.Branch];
                int cap = d.CapAt(night);
                bool full = lv >= d.Max;
                bool maxed = lv >= cap;
                long cost = maxed ? 0 : eco.NextCost(d.Id);
                bool afford = nv.open && !maxed && eco.Gold >= cost;

                if (!nv.open)
                {
                    nv.label.text = "?";
                    nv.label.color = new Color(1f, 1f, 1f, 0.35f);
                    nv.fill.color = new Color(0.05f, 0.06f, 0.1f, 0.7f);
                    nv.ring.color = new Color(col.r, col.g, col.b, 0.18f);
                    nv.glow.color = new Color(col.r, col.g, col.b, 0f);
                    nv.badge.text = "";
                    nv.cost.text = "";
                }
                else
                {
                    nv.label.text = d.Short;
                    if (lv > 0)
                    {
                        nv.fill.color = Color.Lerp(new Color(0.08f, 0.08f, 0.14f), col, 0.55f + 0.35f * (float)lv / d.Max);
                        nv.label.color = new Color(0.1f, 0.05f, 0.03f);
                    }
                    else
                    {
                        nv.fill.color = new Color(0.07f, 0.08f, 0.15f, 1f);
                        nv.label.color = UiKit.Cream;
                    }
                    float pulse = afford ? 0.5f + 0.5f * Mathf.Sin(t * 4f + d.X * 0.01f) : 0f;
                    nv.ring.color = new Color(col.r, col.g, col.b, afford ? 0.75f + 0.25f * pulse : (lv > 0 ? 0.9f : 0.4f));
                    nv.glow.color = new Color(col.r, col.g, col.b, afford ? 0.18f + 0.22f * pulse : (lv > 0 ? 0.12f : 0f));
                    nv.badge.text = LevelText(d, lv, cap);
                    nv.badge.color = new Color(col.r, col.g, col.b, 0.95f);
                    if (full) { nv.cost.text = d.Max > 1 ? "최대" : ""; nv.cost.color = new Color(1f, 0.9f, 0.7f, 0.5f); }
                    else if (maxed) { nv.cost.text = "다음 밤"; nv.cost.color = new Color(0.7f, 0.85f, 1f, 0.55f); }
                    else { nv.cost.text = "● " + UiKit.Num(cost); nv.cost.color = afford ? UiKit.Cream : new Color(1f, 0.9f, 0.7f, 0.4f); }
                }

                nv.punch = Mathf.MoveTowards(nv.punch, 0f, dt * 3f);
                float hover = hovered == nv ? 1.08f : 1f;
                nv.rt.localScale = Vector3.one * (hover + 0.35f * nv.punch * nv.punch);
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
                bool vis = l.b.visible && (l.a == null || l.a.visible);
                l.img.gameObject.SetActive(vis);
                if (!vis) continue;
                var col = BranchCol[(int)l.b.def.Branch];
                bool lit = eco.Levels[(int)l.b.def.Id] > 0;
                l.img.color = lit ? new Color(col.r, col.g, col.b, 0.85f) : new Color(col.r, col.g, col.b, l.b.open ? 0.35f : 0.12f);
                l.img.rectTransform.sizeDelta = new Vector2(l.img.rectTransform.sizeDelta.x, lit ? 6f : 3f);
            }

            // 설명 창
            if (hovered != null && hovered.visible)
            {
                var d = hovered.def;
                int lv = eco.Levels[(int)d.Id];
                tooltip.gameObject.SetActive(true);
                Vector2 p = new Vector2(d.X, d.Y) * scale + treeArea.anchoredPosition;
                float side = d.X > 0 ? -1f : 1f;
                tooltip.pivot = new Vector2(side > 0 ? 0f : 1f, 0.5f);
                tooltip.anchoredPosition = p + new Vector2(side * 60f * scale, 0);
                var col = BranchCol[(int)d.Branch];
                if (!hovered.open)
                {
                    tipTitle.text = "?";
                    string need = "";
                    foreach (var pid in d.Parents)
                    {
                        var pd = UpgradeDefs.Get(pid);
                        if (eco.Levels[(int)pid] < d.ParentMin) need += (need.Length > 0 ? ", " : "") + pd.Name + (d.ParentMin > 1 ? " Lv" + d.ParentMin : "");
                    }
                    if (d.UnlockNight > lastNight) need += (need.Length > 0 ? ", " : "") + d.UnlockNight + "번째 밤";
                    tipBody.text = "아직 잠긴 칸\n필요: " + need;
                    tipCost.text = "";
                }
                else
                {
                    int cap = d.CapAt(lastNight);
                    tipTitle.text = d.Name + (d.Max > 1 && !d.IsCount ? "   Lv " + lv + "/" + cap : d.IsCount ? "   " + lv + "/" + cap + "대" : "");
                    tipTitle.color = Color.Lerp(col, Color.white, 0.35f);
                    tipBody.text = Describe(d.Id, lv);
                    if (lv >= d.Max) { tipCost.text = d.Max > 1 ? "최대 단계" : "보유"; tipCost.color = new Color(1f, 0.9f, 0.7f, 0.6f); }
                    else if (lv >= cap) { tipCost.text = "이번 밤 상한  ·  다음 밤에 " + d.CapAt(lastNight + 1) + "까지 열림"; tipCost.color = new Color(0.7f, 0.85f, 1f, 0.8f); }
                    else
                    {
                        long cost = eco.NextCost(d.Id);
                        bool can = eco.Gold >= cost;
                        tipCost.text = can ? "● " + UiKit.Num(cost) + "   클릭해서 구매" : "● " + UiKit.Num(cost) + "   (" + UiKit.Num(cost - eco.Gold) + " 부족)";
                        tipCost.color = can ? UiKit.Cream : new Color(1f, 0.7f, 0.6f, 0.8f);
                    }
                }
            }
            else tooltip.gameObject.SetActive(false);
        }
    }
}
