using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>
    /// 보상의 손맛: 굴러 올라가는 숫자, 꽃에서 금화 칸으로 날아드는 금화, 화면 가운데 큰 알림, 초당 환호.
    /// </summary>
    public sealed partial class Hud
    {
        // 굴러 올라가는 숫자
        double rollGold = -1, rollCheers = -1;
        long targetGold, targetCheers, targetNightGoal;
        Text cpsText;

        // 날아드는 금화
        sealed class Coin
        {
            public RectTransform rt;
            public Image img;
            public Vector2 from, ctrl, to;
            public float t = 99f, dur, delay;
        }
        readonly Coin[] coins = new Coin[48];
        int coinNext;
        float coinTickCooldown;
        public event Action CoinArrived;

        // 큰 알림
        RectTransform banner;
        Text bannerTitle, bannerSub;
        Image bannerGlow;
        float bannerT = 99f;
        float bannerHold = 1.8f;

        void BuildJuice()
        {
            var tl = topLeftGroup.transform;
            cpsText = UiKit.Label("Cps", tl, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -106), new Vector2(300, 20), 16, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.7f, 0.7f), true);
            cpsText.text = "";
            permText = UiKit.Label("Perm", tl, new Vector2(0, 1), new Vector2(0, 1), new Vector2(175, -106), new Vector2(450, 20), 16, TextAnchor.MiddleLeft, new Color(1f, 0.82f, 0.5f, 0.8f), true);
            permText.text = "";

            for (int i = 0; i < coins.Length; i++)
            {
                var img = UiKit.Img("FlyCoin" + i, root, UiKit.Circle, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15, 15), Mats.Hex("#FFC462"));
                UiKit.Img("Core", img.transform, UiKit.Circle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7), Mats.Hex("#C98A2E"));
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                coins[i] = new Coin { rt = img.rectTransform, img = img };
            }

            banner = UiKit.Rect("Banner", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(820, 70));
            UiKit.Img("Shade", banner, UiKit.Round, Vector2.one * 0.5f, Vector2.one * 0.5f,
                Vector2.zero, new Vector2(795, 70), new Color(0.018f, 0.03f, 0.08f, 0.72f), true);
            bannerGlow = UiKit.Img("Glow", banner, UiKit.SoftDot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 170), new Color(1f, 0.75f, 0.3f, 0.25f));
            bannerGlow.raycastTarget = false;
            bannerTitle = UiKit.Label("Title", banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(820, 36), 30, TextAnchor.MiddleCenter, UiKit.Cream);
            bannerTitle.fontStyle = FontStyle.Bold;
            bannerSub = UiKit.Label("Sub", banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(820, 24), 18, TextAnchor.MiddleCenter, UiKit.Cream);
            bannerSub.horizontalOverflow = HorizontalWrapMode.Wrap;
            bannerSub.resizeTextForBestFit = true;
            bannerSub.resizeTextMinSize = 14;
            bannerSub.resizeTextMaxSize = 18;
            var shadow = bannerTitle.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.02f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2, -3);
            banner.gameObject.SetActive(false);
        }

        /// <summary>화면 가운데 큰 알림 (대박, 이정표, 해금, 목표 달성).</summary>
        public void Banner(string title, string sub, Color col, float hold = 1.8f)
        {
            if (DrawerOpen) { TreeNotice(title + "   ·   " + sub); return; }
            bannerTitle.text = title;
            bannerSub.text = sub;
            bannerTitle.color = col;
            bannerGlow.color = new Color(col.r, col.g, col.b, 0.22f);
            bannerHold = hold;
            bannerT = 0f;
            toastText.enabled = false;
            banner.gameObject.SetActive(true);
        }

        /// <summary>꽃이 핀 자리에서 금화 칸으로 금화를 날린다.</summary>
        public void SpawnCoins(Vector2 screen, int count)
        {
            if (Hidden || count <= 0) return;
            Vector2 from = ScreenToCanvas(screen);
            Vector2 to = (Vector2)coinIcon.rectTransform.position / canvas.scaleFactor;
            for (int i = 0; i < count; i++)
            {
                var c = coins[coinNext];
                coinNext = (coinNext + 1) % coins.Length;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                c.from = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(6f, 46f);
                c.ctrl = Vector2.Lerp(c.from, to, 0.35f) + new Vector2(UnityEngine.Random.Range(-260f, 120f), UnityEngine.Random.Range(60f, 240f));
                c.to = to;
                c.delay = i * 0.035f + UnityEngine.Random.Range(0f, 0.05f);
                c.dur = UnityEngine.Random.Range(0.55f, 0.8f);
                c.t = 0f;
                c.rt.anchoredPosition = c.from;
                c.rt.localScale = Vector3.zero;
                c.rt.gameObject.SetActive(true);
            }
        }

        Text permText;

        /// <summary>영구 배율과 도감 칸 수 ("밤 배율 ×2.25 · 도감 3").</summary>
        public void SetPerm(double mult, int motifs, int combos = 0)
        {
            string s = "";
            if (mult > 1.0001) s = "밤 배율 ×" + (mult < 100 ? mult.ToString("0.##") : UiKit.Num((long)mult));
            if (motifs > 0) s += (s.Length > 0 ? "  ·  " : "") + "도감 " + motifs;
            if (combos > 0) s += "  ·  조합 " + combos;
            permText.text = s;
        }

        public void SetCheersPerSecond(double cps)
        {
            cpsText.text = cps >= 1 ? "환호/초 " + UiKit.Num((long)cps) : "";
        }

        static double Roll(double shown, long target, float dt)
        {
            if (shown < 0 || target < shown) return target;
            double diff = target - shown;
            double next = shown + diff * (1.0 - Math.Exp(-dt * 9.0)) + 1.0;
            return next > target ? target : next;
        }

        void UpdateJuice(float dt)
        {
            rollGold = Roll(rollGold, targetGold, dt);
            rollCheers = Roll(rollCheers, targetCheers, dt);
            goldText.text = UiKit.Num((long)rollGold);
            cheersText.text = UiKit.Num((long)rollCheers) + " / " + UiKit.Num(targetNightGoal);

            coinTickCooldown -= dt;
            foreach (var c in coins)
            {
                if (c.t > 50f) continue;
                c.t += dt;
                float u = (c.t - c.delay) / c.dur;
                if (u < 0f) continue;
                if (u >= 1f)
                {
                    c.t = 99f;
                    c.rt.gameObject.SetActive(false);
                    goldPulse = 1f;
                    if (coinTickCooldown <= 0f) { coinTickCooldown = 0.05f; CoinArrived?.Invoke(); }
                    continue;
                }
                float e = u * u * (3f - 2f * u);
                float k = e * e;
                Vector2 p = (1 - k) * (1 - k) * c.from + 2 * (1 - k) * k * c.ctrl + k * k * c.to;
                c.rt.anchoredPosition = p;
                float s = u < 0.15f ? u / 0.15f * 1.3f : Mathf.Lerp(1.3f, 0.8f, (u - 0.15f) / 0.85f);
                c.rt.localScale = Vector3.one * s;
            }

            if (bannerT < 50f)
            {
                bannerT += dt;
                float t = bannerT;
                float a = t < 0.12f ? t / 0.12f : (t > bannerHold ? Mathf.Max(0f, 1f - (t - bannerHold) / 0.45f) : 1f);
                float s = Mathf.SmoothStep(0.88f, 1f, t / 0.16f);
                banner.localScale = Vector3.one * s;
                var tc = bannerTitle.color;
                bannerTitle.color = new Color(tc.r, tc.g, tc.b, a);
                bannerSub.color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, a * 0.9f);
                var gc = bannerGlow.color;
                bannerGlow.color = new Color(gc.r, gc.g, gc.b, a * 0.22f);
                if (t > bannerHold + 0.5f) { bannerT = 99f; banner.gameObject.SetActive(false); }
            }
        }
    }
}
