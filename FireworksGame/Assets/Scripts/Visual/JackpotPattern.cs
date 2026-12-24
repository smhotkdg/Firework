using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 황금 대박: 큰 금빛 국화 → 천천히 늘어지는 금빛 버드나무 → 늦게 터지는 흰 잔불.
    /// 평소 꽃보다 크고 길게 남아 "방금 무언가 터졌다"는 것이 한눈에 보이게 한다.
    /// </summary>
    public sealed partial class FireworkRenderer
    {
        public void SpawnJackpot(Vector3 c, float R, int radiusLevel, int seed, float scale = 1f)
        {
            brng = new System.Random(seed);
            bDensity = scale;
            var gold = new Color(1f, 0.8f, 0.4f);
            var deep = new Color(0.85f, 0.38f, 0.1f);
            float FS = FlashScale * Mathf.Lerp(0.5f, 1f, scale);

            glows.Add(new Glow { kind = 0, pos = c, birth = Now, life = 0.4f, size0 = R * 0.7f, size1 = R * 1.5f, inten = 3.2f * FS, c = Lin(new Color(1f, 0.9f, 0.6f)) });
            glows.Add(new Glow { kind = 0, pos = c, birth = Now, life = 0.16f, size0 = R * 0.25f, size1 = R * 0.45f, inten = 7f * FS, c = Lin(Color.white) });
            glows.Add(new Glow { kind = 1, pos = c, birth = Now, life = 3.2f, size0 = R * 1.5f, size1 = R * 2.1f, inten = 0.35f * FS, c = Lin(gold) });
            glows.Add(new Glow { kind = 3, pos = c, birth = Now, life = 0.7f, size0 = R * 0.3f, size1 = R * 1.9f, inten = 1.6f * FS, thick = 0.05f, c = Lin(new Color(1f, 0.85f, 0.5f)) });

            float k = 2.2f;
            var vt = new Vector3(Wind.x, -1.9f, Wind.z);
            int n = Dn(240 + 20 * radiusLevel);
            var g0 = Lin(new Color(1f, 0.88f, 0.55f));
            var g1 = Lin(deep);
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.1f, brng);
                var s = new Star
                {
                    p0 = c, v0 = d * R * k * 1.18f * BR(0.96f, 1.04f), vt = vt, k = k, birth = Now, life = BR(1.8f, 2.4f), trail = 0.6f,
                    w = 3.8f, inten = 6f, c0 = g0, c1 = g1, seed = BR() * 100f, flags = (byte)(FHot | FGlitterEnd),
                };
                AddStar(s);
            }

            // 금빛 버드나무: 강한 공기 저항으로 금방 멈춘 뒤 길게 늘어지며 떨어진다
            float kw = 1.15f;
            var vw = new Vector3(Wind.x * 1.5f, -3.0f, Wind.z);
            int nw = Dn(170);
            var w0 = Lin(new Color(1f, 0.78f, 0.38f));
            var w1 = Lin(new Color(0.7f, 0.3f, 0.08f));
            for (int i = 0; i < nw; i++)
            {
                var d = Fib(i, nw, 0.18f, brng);
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * kw * BR(0.78f, 0.95f), vt = vw, k = kw, birth = Now + 0.05f, life = BR(3.4f, 4.4f), trail = 1.15f,
                    w = 2.4f, inten = 4.2f, c0 = w0, c1 = w1, seed = BR() * 100f, flags = FGlitterEnd,
                });
            }

            // 늦게 터지는 흰 잔불
            int nc = Dn(110);
            var wc = Lin(new Color(1f, 0.97f, 0.9f));
            for (int i = 0; i < nc; i++)
            {
                var d = BOnSphere();
                AddStar(new Star
                {
                    p0 = c + d * R * BR(0.5f, 1.05f), v0 = d * R * 0.25f, vt = vt * 0.5f, k = 2f, birth = Now + BR(0.9f, 1.5f), life = BR(0.35f, 0.6f), trail = 0.05f,
                    w = 1.7f, inten = 4.5f, c0 = wc, c1 = Lin(gold), seed = BR() * 100f, flags = FTwinkle,
                });
            }

            Smoke(c, R * 1.2f, gold);
            flashLights.Add(new FlashLight
            {
                pos = c, col = gold, birth = Now, peak = 5.5f * FS, range = 120f, decay = 2.6f, slow = 0.35f,
            });
        }
    }
}
