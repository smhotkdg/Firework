using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 밤 보상 · 모양 고르기 화면. 위에는 보상 줄이 하나씩 튀어나오고, 아래에는 새 모양 카드 셋이 놓인다.
    /// 카드 위에 올리면 하늘에 그 모양이 미리 피고, 누르면 도감에 들어간다.
    /// </summary>
    public sealed partial class Hud
    {
        RectTransform pickPanel;
        CanvasGroup pickGroup;
        Text pickTitle, pickSub, pickFooter;
        readonly List<Text> pickLines = new List<Text>();
        readonly List<string> pickLineText = new List<string>();
        sealed class Card
        {
            public RectTransform rt;
            public Image bg, glow, drawing;
            public Text name, desc, key, bonus;
            public Button btn;
            public Motif motif;
            public float hover, punch;
        }
        readonly Card[] cards = new Card[3];
        Button pickContinue;
        float pickT;
        int linesShown;
        int hoveredCard = -1;

        public bool PickOpen => pickPanel != null && pickPanel.gameObject.activeSelf;
        public event Action<Motif> MotifPicked;
        public event Action<Motif> MotifHovered;
        public event Action RewardLineShown;
        public event Action PickContinue;

        void BuildPick()
        {
            var dim = UiKit.Img("Pick", root, UiKit.Round, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 3000), new Color(0.01f, 0.015f, 0.05f, 0.62f));
            dim.raycastTarget = true;
            pickPanel = dim.rectTransform;
            pickGroup = dim.gameObject.AddComponent<CanvasGroup>();

            pickTitle = UiKit.Label("Title", pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1200, 70), 54, TextAnchor.MiddleCenter, UiKit.Cream);
            pickTitle.fontStyle = FontStyle.Bold;
            pickSub = UiKit.Label("Sub", pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 278), new Vector2(1200, 30), 22, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.75f, 0.85f));
            for (int i = 0; i < 4; i++)
            {
                var l = UiKit.Label("Line" + i, pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 218 - i * 40), new Vector2(1200, 36), 26, TextAnchor.MiddleCenter, UiKit.Cream, true);
                pickLines.Add(l);
            }
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var card = new Card();
                var img = UiKit.Sheet("Card" + i, pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 340, -120), new Vector2(300, 230));
                img.raycastTarget = true;
                card.rt = img.rectTransform;
                card.bg = img;
                card.glow = UiKit.Img("Glow", card.rt, UiKit.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0,61), new Vector2(138, 110), new Color(1f, 0.8f, 0.4f, 0f));
                card.drawing = UiKit.Img("Drawing", card.rt, null, Center, Center,
                    new Vector2(0,61), Vector2.one * 94, Color.white);
                card.key = UiKit.Label("Key", card.rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(12, -14), new Vector2(280, 24), 20, TextAnchor.MiddleLeft, Color.white, true);
                card.key.text = (i + 1).ToString();
                card.name = UiKit.Label("Name", card.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -8), new Vector2(280, 40), 30, TextAnchor.MiddleCenter, UiKit.Cream);
                card.name.fontStyle = FontStyle.Bold;
                card.desc = UiKit.Label("Desc", card.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -56), new Vector2(272, 52), 18, TextAnchor.MiddleCenter, Color.white);
                card.desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                var bonus = UiKit.Label("Bonus", card.rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(290, 24), 16, TextAnchor.MiddleCenter, UiKit.Mint, true);
                bonus.supportRichText = true;
                card.bonus = bonus;
                card.btn = img.gameObject.AddComponent<Button>();
                card.btn.transition = Selectable.Transition.None;
                card.btn.onClick.AddListener(() => ChooseCard(idx));
                cards[i] = card;
            }
            pickContinue = UiKit.Btn("Continue", pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(320, 54), "계속  ·  Enter", 22, out _);
            pickContinue.onClick.AddListener(() => { if (PickOpen && linesShown >= pickLineText.Count) { ClosePick(); PickContinue?.Invoke(); } });
            UiKit.Img("FooterShade", pickPanel, UiKit.Round, Vector2.one * 0.5f, Vector2.one * 0.5f,
                new Vector2(0,-270), new Vector2(824,44), new Color(0.025f,0.04f,0.1f,0.9f), true);
            pickFooter = UiKit.Label("Footer", pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -270), new Vector2(814, 28), 18, TextAnchor.MiddleCenter, UiKit.Cream);
            pickPanel.gameObject.SetActive(false);
        }

        /// <summary>보상 화면을 연다. choices가 비어 있으면 '계속' 버튼만 보인다.</summary>
        public void ShowPick(string title, string sub, IList<string> lines, IList<Motif> choices, string footer)
        {
            pickPanel.gameObject.SetActive(true);
            pickPanel.SetAsLastSibling();
            // A queued evolution can open immediately after a failed reward save.
            if (retrySave && retrySave.gameObject.activeSelf) retrySave.transform.SetAsLastSibling();
            pickTitle.text = title;
            pickSub.text = sub;
            pickFooter.text = footer;
            pickLineText.Clear();
            if (lines != null) pickLineText.AddRange(lines);
            for (int i = 0; i < pickLines.Count; i++) { pickLines[i].text = i < pickLineText.Count ? pickLineText[i] : ""; pickLines[i].color = new Color(1, 1, 1, 0); }
            linesShown = 0;
            pickT = 0f;
            hoveredCard = -1;
            int n = choices?.Count ?? 0;
            // 보상 줄 수만큼 카드를 아래로 내린다
            float cardY = pickLineText.Count > 0 ? 218 - pickLineText.Count * 40 - 150 : 60;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool on = i < n;
                c.rt.gameObject.SetActive(on);
                if (!on) continue;
                c.motif = choices[i];
                c.drawing.sprite = SketchMotif.Get(c.motif);
                c.name.text = MotifDefs.Name[(int)c.motif];
                c.desc.text = MotifDefs.Desc[(int)c.motif];
                c.bonus.text = CardHint != null ? CardHint(c.motif) : "";
                float x = (i - (n - 1) * 0.5f) * 340f;
                c.rt.anchoredPosition = new Vector2(x, cardY);
                c.hover = 0f;
                c.punch = 0f;
                c.rt.localScale = Vector3.zero;
            }
            pickContinue.gameObject.SetActive(n == 0);
            ((RectTransform)pickContinue.transform).anchoredPosition = new Vector2(0, cardY);
            pickGroup.alpha = 0f;
        }

        void ClosePick()
        {
            pickPanel.gameObject.SetActive(false);
        }

        void ChooseCard(int i)
        {
            if (!PickOpen || linesShown < pickLineText.Count || i < 0 || i >= cards.Length || !cards[i].rt.gameObject.activeSelf) return;
            var m = cards[i].motif;
            ClosePick();
            MotifPicked?.Invoke(m);
        }

        /// <summary>키보드: 1~3 고르기, Enter 계속 (카드가 없을 때).</summary>
        public void PickKey(int idx) => ChooseCard(idx);
        public void PickEnter()
        {
            if (!PickOpen || linesShown < pickLineText.Count) return;
            if (pickContinue.gameObject.activeSelf) { ClosePick(); PickContinue?.Invoke(); }
        }

        void UpdatePick()
        {
            if (!PickOpen) return;
            float dt = Time.unscaledDeltaTime;
            pickT += dt;
            pickGroup.alpha = Mathf.Clamp01(pickT / 0.25f);

            // 보상 줄이 0.45초 간격으로 하나씩 튀어나온다
            int want = Mathf.Min(pickLineText.Count, Mathf.FloorToInt((pickT - 0.35f) / 0.45f) + 1);
            while (linesShown < want)
            {
                linesShown++;
                RewardLineShown?.Invoke();
            }
            for (int i = 0; i < pickLines.Count; i++)
            {
                if (i >= linesShown) continue;
                float age = pickT - 0.35f - i * 0.45f;
                float a = Mathf.Clamp01(age / 0.15f);
                float s = 1f + 0.35f * Mathf.Exp(-age * 9f);
                pickLines[i].color = new Color(1f, i == pickLineText.Count - 1 ? 0.86f : 0.95f, i == pickLineText.Count - 1 ? 0.5f : 0.85f, a);
                pickLines[i].rectTransform.localScale = Vector3.one * s;
            }

            bool ready = linesShown >= pickLineText.Count;
            float cardStart = 0.35f + pickLineText.Count * 0.45f;
            var mouse = Mouse.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : new Vector2(-1, -1);
            int hov = -1;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                if (!c.rt.gameObject.activeSelf) continue;
                float age = pickT - cardStart - i * 0.09f;
                float appear = Mathf.Clamp01(age / 0.22f);
                float pop = appear < 1f ? Mathf.SmoothStep(0f, 1.08f, appear) : 1f;
                bool over = ready && RectTransformUtility.RectangleContainsScreenPoint(c.rt, mp, null);
                var events = UnityEngine.EventSystems.EventSystem.current;
                bool focused = events && events.currentSelectedGameObject == c.btn.gameObject;
                if (over) hov = i;
                c.hover = Mathf.MoveTowards(c.hover, over || focused ? 1f : 0f, dt * 6f);
                c.rt.localScale = Vector3.one * (pop * (1f + 0.06f * c.hover));
                c.bg.color = Color.Lerp(new Color(0.02f, 0.02f, 0.02f, 0.99f), new Color(0f, 0f, 0f, 1f), c.hover);
                c.glow.color = new Color(1f, 0.78f, 0.4f, 0.62f * c.hover);
            }
            if (hov != hoveredCard)
            {
                hoveredCard = hov;
                if (hov >= 0) MotifHovered?.Invoke(cards[hov].motif);
            }
        }
    }
}
