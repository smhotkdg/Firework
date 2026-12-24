using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 불꽃 진화의 두 축.
    /// 1) 꽃 등급(불씨 → 만개): 불꽃 갈래가 자랄수록 기본 꽃 자체가 바뀐다.
    /// 2) 불꽃 도감: 밤을 넘기거나 등급이 오를 때 고른 모양들이 한 발씩 돌아가며 핀다.
    /// </summary>
    public sealed partial class FireworkRenderer
    {
        /// <summary>윤곽이 또렷해야 하는 모양: 기본 꽃을 옅게 깔아 모양이 묻히지 않게 한다.</summary>
        public static bool IsFigure(Motif m) => MotifDefs.IsCombo(m) ||
            m == Motif.Heart || m == Motif.Star || m == Motif.Smile || m == Motif.Butterfly || m == Motif.Crystal || m == Motif.Galaxy || m == Motif.Atom || m == Motif.Jellyfish;

        /// <summary>기본 꽃을 거의 지우고 그 자리를 대신하는 모양 (야자수·혜성·크로셋).</summary>
        public static bool IsReplacer(Motif m) => m == Motif.Palm || m == Motif.Comet || m == Motif.Crossette;

        /// <summary>움직임이 핵심인 모양 (갈라짐·늘어짐·꼬리): 기본 꽃을 조금 옅게.</summary>
        public static bool IsMover(Motif m) =>
            m == Motif.Palm || m == Motif.Crossette || m == Motif.Comet || m == Motif.Willow || m == Motif.Pinwheel || m == Motif.Strobe;

        /// <summary>카메라를 향한 평면의 두 축 (살짝 기울여 입체감을 준다).</summary>
        void FacingAxes(Vector3 c, float tiltDeg, out Vector3 a, out Vector3 b, float spinRange = 360f)
        {
            Vector3 toCam = (camPos - c).normalized;
            float spin = spinRange >= 360f ? BR(0f, 360f) : BR(-spinRange, spinRange);
            Quaternion q = Quaternion.AngleAxis(spin, toCam);
            a = q * camRight;
            b = q * camUp;
            Quaternion t = Quaternion.AngleAxis(tiltDeg, a);
            b = t * b;
        }

        // 조합 모양용 팔레트: 기존 모양의 색을 이 색 쪽으로 끌어당긴다
        bool palOn;
        Color palCol;
        float palMix;
        void Pal(Color c, float mix = 0.8f) { palOn = true; palCol = c; palMix = mix; }
        void PalOff() => palOn = false;

        Color Tint(ShellType shell, Color red, Color cyan)
        {
            var c = shell == ShellType.Cyan ? cyan : red;
            return palOn ? Color.Lerp(c, palCol, palMix) : c;
        }

        bool lightBurst;

        void ApplyForm(ShellType shell, Vector3 c, float R, BurstLook L)
        {
            if (L.Form >= 2 && !lightBurst) Pistil(c, R, shell);
            // 연사 발은 가볍게: 두 번째 개화와 왕관 불티는 한 발씩 쏠 때만
            if (L.Form >= 4 && !lightBurst) SecondBreak(c, R, shell);
            if (L.Form >= 5 && !lightBurst) CrackleCrown(c, R, shell);
            if (L.M1 != Motif.None) SpawnMotif(L.M1, shell, c, R, L);
            if (L.M2 != Motif.None) SpawnMotif(L.M2, shell, c, R * 0.92f, L);
        }

        public void SpawnMotif(Motif m, ShellType shell, Vector3 c, float R, BurstLook L)
        {
            switch (m)
            {
                case Motif.Saturn: SaturnRing(c, R, shell, L); break;
                case Motif.Star: StarOutline(c, R, shell, L); break;
                case Motif.Heart: Heart(c, R, shell); break;
                case Motif.Willow: Willow(c, R, shell); break;
                case Motif.Palm: Palm(c, R, shell); break;
                case Motif.Crossette: Crossette(c, R, shell); break;
                case Motif.Butterfly: Butterfly(c, R, shell); break;
                case Motif.Atom: Atom(c, R, shell); break;
                case Motif.Pinwheel: Pinwheel(c, R, shell); break;
                case Motif.Smile: Smile(c, R, shell); break;
                case Motif.Crystal: Crystal(c, R, shell); break;
                case Motif.Strobe: Strobe(c, R, shell); break;
                case Motif.Jellyfish: Jellyfish(c, R, shell); break;
                case Motif.Galaxy: Galaxy(c, R, shell); break;
                case Motif.Comet: Comet(c, R, shell); break;
                default: SpawnCombo(m, shell, c, R, L); break;
            }
        }

        /// <summary>평면 도형 한 점: 단위 좌표 p를 화면 평면 위 속도로 바꿔 별 하나를 쏜다.</summary>
        void FigureStar(Vector3 c, Vector3 a, Vector3 b, Vector2 p, float R, float k, Vector3 vt, Color32 c0, Color32 c1, float delay, float life, float w, float inten, byte flags, float trail = 0.16f)
        {
            Vector3 d = a * p.x + b * p.y;
            AddStar(new Star
            {
                p0 = c, v0 = d * R * k, vt = vt, k = k, birth = Now + delay, life = life * BR(0.94f, 1.06f), trail = trail,
                w = w, inten = inten, c0 = c0, c1 = c1, seed = BR() * 100f, flags = flags,
            });
        }

        // ================= 꽃 등급 =================

        // 모란: 가운데 흰 꽃술. 오래 남아 꽃의 중심을 잡는다
        void Pistil(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.6f;
            var w0 = Lin(new Color(1f, 0.97f, 0.9f));
            var w1 = Lin(Tint(shell, new Color(1f, 0.75f, 0.35f), new Color(0.5f, 0.9f, 1f)));
            var vt = new Vector3(Wind.x, -1.2f, Wind.z);
            int n = Dn(46);
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.2f, brng);
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * k * BR(0.24f, 0.3f), vt = vt, k = k, birth = Now + 0.08f, life = BR(1.7f, 2.1f), trail = 0.12f,
                    w = 2.0f, inten = 4.2f, c0 = w0, c1 = w1, seed = BR() * 100f, flags = FTwinkle,
                });
            }
        }

        // 겹꽃: 첫 꽃이 질 무렵 같은 자리에서 작은 꽃이 한 번 더 핀다
        void SecondBreak(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.6f;
            float delay = 0.85f;
            Vector3 at = c + new Vector3(Wind.x * 0.5f, -0.9f, 0f) * delay * 0.6f;
            glows.Add(new Glow { kind = 0, pos = at, birth = Now + delay, life = 0.16f, size0 = R * 0.2f, size1 = R * 0.45f, inten = 2.2f, c = Lin(new Color(1f, 0.95f, 0.85f)) });
            Color col = Tint(shell, new Color(1f, 0.62f, 0.75f), new Color(0.7f, 0.85f, 1f));
            var k0 = Lin(Color.Lerp(col, Color.white, 0.35f));
            var k1 = Lin(col);
            var vt = new Vector3(Wind.x, -1.6f, Wind.z);
            int n = Dn(70);
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.1f, brng);
                AddStar(new Star
                {
                    p0 = at, v0 = d * R * k * BR(0.52f, 0.58f), vt = vt, k = k, birth = Now + delay, life = BR(1.0f, 1.3f), trail = 0.2f,
                    w = 2.1f, inten = 4.2f, c0 = k0, c1 = k1, seed = BR() * 100f, flags = FHot,
                });
            }
        }

        // 왕관: 꽃 바깥 끝에서 탁탁 터지는 금빛 불티
        void CrackleCrown(Vector3 c, float R, ShellType shell)
        {
            var g0 = Lin(new Color(1f, 0.93f, 0.7f));
            var g1 = Lin(new Color(1f, 0.6f, 0.2f));
            var vt = new Vector3(Wind.x, -1.5f, Wind.z);
            int n = Dn(90);
            for (int i = 0; i < n; i++)
            {
                var d = BOnSphere();
                float t = BR(0.95f, 1.45f);
                AddStar(new Star
                {
                    p0 = c + d * R * BR(0.85f, 1.15f) + Vector3.down * t * 0.6f, v0 = d * R * 0.7f + BOnSphere() * R * 0.25f, vt = vt, k = 3.5f,
                    birth = Now + t, life = BR(0.18f, 0.32f), trail = 0.05f, w = 1.9f, inten = 6f, c0 = g0, c1 = g1, seed = BR() * 100f, flags = FTwinkle,
                });
            }
        }

        // ================= 불꽃 도감 =================

        // 토성: 꽃을 비스듬히 두르는 얇은 고리
        void SaturnRing(Vector3 c, float R, ShellType shell, BurstLook L)
        {
            const float k = 2.4f;
            Vector3 toCam = (camPos - c).normalized;
            Vector3 n = Quaternion.AngleAxis(BR(62f, 74f), camRight) * toCam;
            n = Quaternion.AngleAxis(BR(-25f, 25f), toCam) * n;
            Vector3 a = Vector3.Cross(n, Vector3.up).normalized;
            if (a.sqrMagnitude < 0.01f) a = camRight;
            Vector3 b = Vector3.Cross(n, a).normalized;
            var k0 = Lin(Tint(shell, new Color(1f, 0.85f, 0.5f), new Color(1f, 0.95f, 0.8f)));
            var k1 = Lin(Tint(shell, new Color(1f, 0.5f, 0.2f), ShellDefs.MainColor(ShellType.Cyan)));
            var vt = new Vector3(Wind.x, -1.4f, Wind.z);
            int m = Dn(80);
            for (int i = 0; i < m; i++)
            {
                float th = (i + BR(-0.2f, 0.2f)) / m * Mathf.PI * 2f;
                Vector3 d = a * Mathf.Cos(th) + b * Mathf.Sin(th);
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * k * 1.32f * BR(0.99f, 1.01f), vt = vt, k = k, birth = Now + 0.05f, life = BR(1.4f, 1.7f), trail = 0.3f,
                    w = 2.2f, inten = 4.4f, c0 = k0, c1 = k1, seed = BR() * 100f, flags = (byte)(FHot | (L.Glitter ? FGlitterEnd : 0)),
                });
            }
        }

        // 별: 다섯 꼭짓점 별 윤곽이 화면을 향해 펼쳐진다
        void StarOutline(Vector3 c, float R, ShellType shell, BurstLook L)
        {
            const float k = 2.4f;
            FacingAxes(c, BR(-18f, 18f), out var a, out var b, 14f);
            Color col = Tint(shell, new Color(1f, 0.9f, 0.55f), new Color(0.85f, 1f, 0.97f));
            var k0 = Lin(col);
            var k1 = Lin(Color.Lerp(col, ShellDefs.MainColor(shell), 0.6f));
            var vt = new Vector3(Wind.x, -1.3f, Wind.z);
            const int points = 5;
            int perEdge = Mathf.Max(4, Dn(14));
            float rOut = 1.28f, rIn = 0.52f;
            for (int v = 0; v < points * 2; v++)
            {
                float a0 = v * Mathf.PI / points + Mathf.PI * 0.5f;
                float a1 = (v + 1) * Mathf.PI / points + Mathf.PI * 0.5f;
                float r0 = v % 2 == 0 ? rOut : rIn, r1 = v % 2 == 0 ? rIn : rOut;
                Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r0;
                Vector2 p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r1;
                for (int j = 0; j < perEdge; j++)
                    FigureStar(c, a, b, Vector2.Lerp(p0, p1, (j + 0.5f) / perEdge), R, k, vt, k0, k1, 0.1f, 1.65f, 2.6f, 5f, (byte)(FHot | (L.Glitter ? FGlitterEnd : 0)), 0.22f);
            }
        }

        // 하트: 똑바로 선 하트 윤곽 + 가운데 반짝이
        void Heart(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            FacingAxes(c, BR(-10f, 10f), out var a, out var b, 10f);
            Color col = Tint(shell, new Color(1f, 0.42f, 0.55f), new Color(0.6f, 0.95f, 1f));
            var k0 = Lin(Color.Lerp(col, Color.white, 0.25f));
            var k1 = Lin(col);
            var vt = new Vector3(Wind.x, -1.1f, Wind.z);
            int n = Dn(110);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n * Mathf.PI * 2f;
                float s = Mathf.Sin(t);
                float x = 16f * s * s * s / 17f;
                float y = (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2 * t) - 2f * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 17f + 0.12f;
                FigureStar(c, a, b, new Vector2(x, y) * 1.3f, R, k, vt, k0, k1, 0.08f, 1.75f, 2.7f, 5.2f, FHot, 0.14f);
            }
            var w = Lin(new Color(1f, 0.95f, 0.92f));
            for (int i = 0, m = Dn(24); i < m; i++)
                FigureStar(c, a, b, Random.insideUnitCircle * 0.35f + new Vector2(0, 0.08f), R, k, vt * 0.5f, w, k1, 0.2f, 1.3f, 1.6f, 3.6f, FTwinkle, 0.04f);
        }

        // 버드나무: 금빛 가지가 오래 남아 천천히 늘어진다
        void Willow(Vector3 c, float R, ShellType shell)
        {
            const float k = 3.2f;
            var g0 = Lin(new Color(1f, 0.82f, 0.48f));
            var g1 = Lin(new Color(0.75f, 0.38f, 0.1f));
            var vt = new Vector3(Wind.x * 0.6f, -2.6f, Wind.z);
            int n = Dn(90);
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.15f, brng);
                if (d.y < -0.6f) d.y = -d.y * 0.5f;
                AddStar(new Star
                {
                    p0 = c, v0 = d.normalized * R * k * BR(1.05f, 1.2f), vt = vt, k = k, birth = Now + 0.03f, life = BR(2.6f, 3.2f), trail = 0.95f,
                    w = 1.7f, inten = 2.8f, c0 = g0, c1 = g1, seed = BR() * 100f, flags = (byte)(FGlitterEnd | FNoHead),
                });
            }
        }

        // 야자수: 굵은 잎줄기가 위로 뻗었다가 늘어지고, 끝에서 네 갈래로 다시 갈라진다
        void Palm(Vector3 c, float R, ShellType shell)
        {
            const float k = 1.5f;
            var vt = new Vector3(Wind.x, -3.2f, Wind.z);
            var h0 = Lin(Tint(shell, new Color(1f, 0.82f, 0.45f), new Color(0.75f, 1f, 0.95f)));
            var h1 = Lin(Tint(shell, new Color(0.85f, 0.35f, 0.08f), new Color(0.1f, 0.55f, 0.7f)));
            var sw = Lin(new Color(1f, 0.95f, 0.85f));
            int fronds = 8;
            float baseAng = BR(0f, 6.28f);
            Vector3 toCam = (camPos - c).normalized;
            for (int i = 0; i < fronds; i++)
            {
                float ang = baseAng + i * Mathf.PI * 2f / fronds;
                Vector3 d = (camRight * Mathf.Cos(ang) + Vector3.up * (0.55f + 0.45f * Mathf.Sin(ang)) + toCam * BR(-0.3f, 0.3f)).normalized;
                var s = new Star
                {
                    p0 = c, v0 = d * R * k * 1.6f, vt = vt, k = k, birth = Now + 0.04f, life = 1.35f, trail = 0.9f,
                    w = 5.4f, inten = 6f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                };
                AddStar(s);
                float ta = s.life * 0.92f;
                Vector3 p = StarPos(s, ta);
                Vector3 vel = StarVel(s, ta);
                Vector3 side = Vector3.Cross(vel.normalized, (camPos - p).normalized).normalized;
                Vector3 up2 = Vector3.Cross(side, vel.normalized).normalized;
                for (int q = 0; q < 4; q++)
                {
                    float qa = q * Mathf.PI * 0.5f + 0.785f;
                    Vector3 sd = side * Mathf.Cos(qa) + up2 * Mathf.Sin(qa);
                    AddStar(new Star
                    {
                        p0 = p, v0 = sd * R * 0.9f + vel * 0.2f, vt = vt * 0.8f, k = 2.2f, birth = Now + 0.04f + ta, life = BR(0.6f, 0.85f), trail = 0.22f,
                        w = 2.0f, inten = 4f, c0 = sw, c1 = h1, seed = BR() * 100f, flags = (byte)(FHot | FGlitterEnd),
                    });
                }
            }
        }

        // 크로셋: 굵은 별이 날아가다 열십자로 갈라진다
        void Crossette(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.0f;
            R *= 1.35f;
            var vt = new Vector3(Wind.x, -2.0f, Wind.z);
            Color col = Tint(shell, new Color(1f, 0.55f, 0.35f), new Color(0.45f, 1f, 0.8f));
            var h0 = Lin(Color.Lerp(col, Color.white, 0.4f));
            var h1 = Lin(col);
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.2f, brng);
                var s = new Star
                {
                    p0 = c, v0 = d * R * k * 0.75f, vt = vt, k = k, birth = Now + 0.03f, life = 0.62f, trail = 0.35f,
                    w = 4.2f, inten = 6f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                };
                AddStar(s);
                float ta = s.life * 0.97f;
                Vector3 p = StarPos(s, ta);
                Vector3 v = StarVel(s, ta).normalized;
                Vector3 sa = Vector3.Cross(v, (camPos - p).normalized).normalized;
                Vector3 sb = Vector3.Cross(sa, v).normalized;
                glows.Add(new Glow { kind = 0, pos = p, birth = Now + 0.03f + ta, life = 0.1f, size0 = R * 0.08f, size1 = R * 0.16f, inten = 2.4f, c = h0 });
                for (int q = 0; q < 4; q++)
                {
                    float qa = q * Mathf.PI * 0.5f + BR(-0.1f, 0.1f);
                    Vector3 sd = sa * Mathf.Cos(qa) + sb * Mathf.Sin(qa);
                    AddStar(new Star
                    {
                        p0 = p, v0 = sd * R * 1.5f, vt = vt, k = 2.6f, birth = Now + 0.03f + ta, life = BR(0.7f, 0.9f), trail = 0.25f,
                        w = 2.2f, inten = 4.4f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                    });
                }
            }
        }

        // 나비: 좌우 대칭 두 쌍의 날개 (위 날개가 크고 아래 날개가 작다) + 몸통
        void Butterfly(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            FacingAxes(c, BR(-15f, 15f), out var a, out var b, 12f);
            Color wing0 = Tint(shell, new Color(1f, 0.6f, 0.3f), new Color(0.45f, 0.9f, 1f));
            Color wing1 = Tint(shell, new Color(0.95f, 0.35f, 0.75f), new Color(0.75f, 0.55f, 1f));
            var vt = new Vector3(Wind.x, -1.0f, Wind.z);
            int n = Dn(150);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n * Mathf.PI * 2f;
                float cx = Mathf.Cos(t), sy = Mathf.Sin(t);
                float r = 0.12f + 1.15f * Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * t)), 0.7f);
                Vector2 p = new Vector2(cx, sy) * r;
                p.y *= p.y > 0 ? 1.0f : 0.72f;
                p.y += 0.08f;
                Color col = Color.Lerp(wing0, wing1, p.y > 0 ? 0.25f : 0.85f);
                FigureStar(c, a, b, p, R, k, vt, Lin(Color.Lerp(col, Color.white, 0.2f)), Lin(col), 0.08f, 1.7f, 2.3f, 4.8f, FHot, 0.12f);
            }
            var body = Lin(new Color(1f, 0.95f, 0.85f));
            for (int i = 0, m = Dn(14); i < m; i++)
                FigureStar(c, a, b, new Vector2(0f, Mathf.Lerp(-0.45f, 0.5f, (i + 0.5f) / m)), R, k, vt, body, body, 0.08f, 1.6f, 2.4f, 5f, FHot, 0.06f);
        }

        // 원자: 세 궤도와 빛나는 핵
        void Atom(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            Vector3 toCam = (camPos - c).normalized;
            Color orbit = Tint(shell, new Color(1f, 0.8f, 0.5f), new Color(0.55f, 0.95f, 1f));
            var vt = new Vector3(Wind.x, -1.1f, Wind.z);
            float spin = BR(0f, 60f);
            var k0 = Lin(Color.Lerp(orbit, Color.white, 0.3f));
            var k1 = Lin(orbit);
            for (int o = 0; o < 3; o++)
            {
                Quaternion q = Quaternion.AngleAxis(spin + o * 60f, toCam);
                Vector3 a = q * camRight;
                Vector3 b = q * camUp;
                int m = Dn(58);
                for (int i = 0; i < m; i++)
                {
                    float th = (i + 0.5f) / m * Mathf.PI * 2f;
                    Vector3 d = a * Mathf.Cos(th) * 1.3f + b * Mathf.Sin(th) * 0.42f;
                    AddStar(new Star
                    {
                        p0 = c, v0 = d * R * k, vt = vt, k = k, birth = Now + 0.06f + o * 0.04f, life = BR(1.5f, 1.7f), trail = 0.14f,
                        w = 2.0f, inten = 4.6f, c0 = k0, c1 = k1, seed = BR() * 100f, flags = FHot,
                    });
                }
            }
            var nuc = Lin(new Color(1f, 0.97f, 0.9f));
            for (int i = 0, m = Dn(30); i < m; i++)
                AddStar(new Star
                {
                    p0 = c, v0 = BOnSphere() * R * k * BR(0.08f, 0.16f), vt = vt * 0.3f, k = k, birth = Now + 0.05f, life = BR(1.6f, 2.0f), trail = 0.05f,
                    w = 2.6f, inten = 5.5f, c0 = nuc, c1 = k1, seed = BR() * 100f, flags = FTwinkle,
                });
        }

        float pinDir;

        // 바람개비: 시간차로 뿜어 나와 회전하는 네 날개
        void Pinwheel(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.2f;
            FacingAxes(c, BR(-20f, 20f), out var a, out var b);
            Color col0 = Tint(shell, new Color(1f, 0.85f, 0.4f), new Color(0.6f, 1f, 0.9f));
            Color col1 = Tint(shell, new Color(1f, 0.35f, 0.25f), new Color(0.3f, 0.55f, 1f));
            var vt = new Vector3(Wind.x, -1.2f, Wind.z);
            int perArm = Dn(36);
            float dir = pinDir != 0f ? pinDir : (BR() < 0.5f ? 1f : -1f);
            for (int arm = 0; arm < 4; arm++)
            {
                for (int i = 0; i < perArm; i++)
                {
                    float t = (float)i / perArm;
                    float th = arm * Mathf.PI * 0.5f + dir * t * Mathf.PI * 1.1f;
                    Vector2 p = new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * 1.15f;
                    var cc = Color.Lerp(col0, col1, (arm & 1) == 0 ? t : 1f - t);
                    FigureStar(c, a, b, p, R, k, vt, Lin(cc), Lin(col1), 0.04f + t * 0.55f, 1.25f, 2.3f, 4.6f, FHot, 0.3f);
                }
            }
        }

        // 웃는 얼굴: 둥근 얼굴, 두 눈, 웃는 입
        void Smile(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            FacingAxes(c, BR(-8f, 8f), out var a, out var b, 12f);
            Color face = Tint(shell, new Color(1f, 0.82f, 0.35f), new Color(0.55f, 1f, 0.9f));
            var k0 = Lin(Color.Lerp(face, Color.white, 0.2f));
            var k1 = Lin(face);
            var vt = new Vector3(Wind.x, -1.0f, Wind.z);
            int n = Dn(70);
            for (int i = 0; i < n; i++)
            {
                float th = (i + 0.5f) / n * Mathf.PI * 2f;
                FigureStar(c, a, b, new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * 1.25f, R, k, vt, k0, k1, 0.06f, 1.7f, 2.4f, 4.8f, FHot, 0.12f);
            }
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0, m = Dn(10); i < m; i++)
                    FigureStar(c, a, b, new Vector2(0.42f * e, 0.38f) + Random.insideUnitCircle * 0.07f, R, k, vt, k0, k1, 0.1f, 1.6f, 2.6f, 5.2f, FHot, 0.05f);
            for (int i = 0, m = Dn(26); i < m; i++)
            {
                float th = Mathf.Lerp(200f, 340f, (i + 0.5f) / m) * Mathf.Deg2Rad;
                FigureStar(c, a, b, new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * 0.72f, R, k, vt, k0, k1, 0.1f, 1.6f, 2.4f, 4.8f, FHot, 0.1f);
            }
        }

        static readonly Vector3[] IcoV = BuildIco();
        static Vector3[] BuildIco()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
            return v;
        }

        // 결정: 정이십면체의 모서리와 빛나는 꼭짓점
        void Crystal(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            var rot = Quaternion.Euler(BR(0f, 360f), BR(0f, 360f), BR(0f, 360f));
            Color edge = Tint(shell, new Color(1f, 0.7f, 0.85f), new Color(0.6f, 0.9f, 1f));
            var e0 = Lin(Color.Lerp(edge, Color.white, 0.2f));
            var e1 = Lin(edge);
            var vtx = Lin(Color.white);
            var vt = new Vector3(Wind.x, -1.0f, Wind.z);
            int per = Mathf.Max(3, Dn(7));
            for (int i = 0; i < IcoV.Length; i++)
            {
                Vector3 vi = rot * IcoV[i];
                AddStar(new Star
                {
                    p0 = c, v0 = vi * R * k * 1.2f, vt = vt, k = k, birth = Now + 0.05f, life = 1.9f, trail = 0.1f,
                    w = 4.2f, inten = 6f, c0 = vtx, c1 = e1, seed = BR() * 100f, flags = FTwinkle,
                });
                for (int j = i + 1; j < IcoV.Length; j++)
                {
                    if (Vector3.Dot(IcoV[i], IcoV[j]) < 0.4f) continue; // 이웃 꼭짓점만 잇는다 (모서리 30개)
                    Vector3 vj = rot * IcoV[j];
                    for (int q = 1; q < per; q++)
                    {
                        Vector3 d = Vector3.Lerp(vi, vj, (float)q / per);
                        AddStar(new Star
                        {
                            p0 = c, v0 = d * R * k * 1.2f, vt = vt, k = k, birth = Now + 0.05f, life = BR(1.5f, 1.7f), trail = 0.06f,
                            w = 1.7f, inten = 3.8f, c0 = e0, c1 = e1, seed = BR() * 100f, flags = 0,
                        });
                    }
                }
            }
        }

        // 점멸: 하얀 별 무리가 오래 남아 깜빡인다
        void Strobe(Vector3 c, float R, ShellType shell)
        {
            var w = Lin(new Color(1f, 0.98f, 0.95f));
            var w1 = Lin(Tint(shell, new Color(1f, 0.8f, 0.6f), new Color(0.75f, 0.95f, 1f)));
            var vt = new Vector3(Wind.x * 0.5f, -0.5f, Wind.z);
            int n = Dn(120);
            for (int i = 0; i < n; i++)
            {
                var d = BOnSphere();
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * 2.6f * BR(0.55f, 1.05f), vt = vt, k = 3f, birth = Now + BR(0.05f, 0.25f), life = BR(2.2f, 3.0f), trail = 0f,
                    w = 2.4f, inten = 5.6f, c0 = w, c1 = w1, seed = BR() * 100f, flags = (byte)(FTwinkle | FGlitterEnd),
                });
            }
        }

        // 해파리: 둥근 갓 아래로 촉수가 흘러내린다
        void Jellyfish(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            Color bell = Tint(shell, new Color(1f, 0.55f, 0.8f), new Color(0.5f, 0.85f, 1f));
            var b0 = Lin(Color.Lerp(bell, Color.white, 0.3f));
            var b1 = Lin(bell);
            var vt = new Vector3(Wind.x * 0.4f, -0.6f, Wind.z);
            int n = Dn(90);
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n * 2, 0.05f, brng);
                if (d.y < 0.05f) d.y = -d.y;
                d.y *= 0.75f;
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * k * 1.15f, vt = vt, k = k, birth = Now + 0.05f, life = BR(1.9f, 2.2f), trail = 0.1f,
                    w = 2.3f, inten = 4.6f, c0 = b0, c1 = b1, seed = BR() * 100f, flags = FHot,
                });
            }
            int tentacles = 9;
            var t0 = Lin(Color.Lerp(bell, new Color(1f, 0.9f, 0.7f), 0.5f));
            for (int t = 0; t < tentacles; t++)
            {
                float ang = (t + 0.5f) / tentacles * Mathf.PI * 2f;
                Vector3 rim = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                int seg = Mathf.Max(5, Dn(12));
                for (int j = 0; j < seg; j++)
                {
                    float f = (float)j / seg;
                    Vector3 d = rim * (1.05f - 0.25f * f) + Vector3.down * (0.15f + 1.1f * f);
                    d.x += Mathf.Sin(f * 7f + t) * 0.08f;
                    AddStar(new Star
                    {
                        p0 = c, v0 = d * R * k * 0.95f, vt = new Vector3(Wind.x * 0.6f, -1.4f, Wind.z), k = k, birth = Now + 0.1f + f * 0.35f, life = BR(1.6f, 2.0f), trail = 0.18f,
                        w = 1.5f, inten = 3.4f, c0 = t0, c1 = b1, seed = BR() * 100f, flags = FTwinkle,
                    });
                }
            }
        }

        // 은하: 두 갈래 나선 팔과 반짝이 후광
        void Galaxy(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.3f;
            FacingAxes(c, BR(35f, 50f), out var a, out var b);
            var vt = new Vector3(Wind.x, -1.0f, Wind.z);
            Color inner = new Color(1f, 0.97f, 0.9f);
            Color outer = Tint(shell, new Color(0.85f, 0.45f, 1f), new Color(0.45f, 0.75f, 1f));
            int perArm = Dn(70);
            float twist = BR(0f, 6.28f);
            for (int arm = 0; arm < 2; arm++)
            {
                for (int i = 0; i < perArm; i++)
                {
                    float t = (i + 0.5f) / perArm;
                    float th = twist + arm * Mathf.PI + t * Mathf.PI * 2.6f;
                    float r = 0.18f + t * 1.25f;
                    Vector3 d = (a * Mathf.Cos(th) + b * Mathf.Sin(th)) * r;
                    Color col = Color.Lerp(inner, outer, t);
                    AddStar(new Star
                    {
                        p0 = c, v0 = d * R * k * BR(0.97f, 1.03f), vt = vt, k = k, birth = Now + 0.12f + t * 0.18f, life = BR(1.6f, 2.0f), trail = 0.2f,
                        w = 2.1f - t * 0.6f, inten = 4.4f - t, c0 = Lin(col), c1 = Lin(outer), seed = BR() * 100f, flags = (byte)(FHot | FGlitterEnd),
                    });
                }
            }
            int halo = Dn(60);
            for (int i = 0; i < halo; i++)
            {
                var d = BOnSphere();
                AddStar(new Star
                {
                    p0 = c + d * R * BR(1.1f, 1.6f), v0 = d * R * 0.15f, vt = vt * 0.3f, k = 2f, birth = Now + BR(0.5f, 1.4f), life = BR(0.6f, 1.1f), trail = 0.04f,
                    w = 1.3f, inten = 3.2f, c0 = Lin(Color.white), c1 = Lin(outer), seed = BR() * 100f, flags = FTwinkle,
                });
            }
        }

        // 혜성: 굵은 머리와 긴 반짝이 꼬리를 단 다발
        void Comet(Vector3 c, float R, ShellType shell)
        {
            const float k = 1.6f;
            R *= 1.45f;
            Color col = Tint(shell, new Color(1f, 0.75f, 0.4f), new Color(0.5f, 1f, 0.95f));
            var h0 = Lin(Color.Lerp(col, Color.white, 0.5f));
            var h1 = Lin(col);
            var vt = new Vector3(Wind.x, -2.4f, Wind.z);
            int n = 11;
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.3f, brng);
                if (d.y < -0.3f) d.y = -d.y;
                var s = new Star
                {
                    p0 = c, v0 = d.normalized * R * k * 1.2f, vt = vt, k = k, birth = Now + 0.02f, life = BR(1.4f, 1.7f), trail = 1.0f,
                    w = 5.6f, inten = 6.2f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                };
                AddStar(s);
                for (int j = 0; j < 8; j++)
                {
                    float ta = s.life * (0.1f + 0.1f * j);
                    AddStar(new Star
                    {
                        p0 = StarPos(s, ta), v0 = StarVel(s, ta) * 0.1f, vt = new Vector3(Wind.x, -1.2f, 0), k = 2f, birth = s.birth + ta, life = BR(0.4f, 0.7f), trail = 0.03f,
                        w = 1.3f, inten = 3.4f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = (byte)(FTwinkle | FNoHead),
                    });
                }
            }
        }

        // ================= 조합 진화 =================

        static readonly Color ComboGold = new Color(1f, 0.8f, 0.4f);

        void SpawnCombo(Motif m, ShellType shell, Vector3 c, float R, BurstLook L)
        {
            // 조합은 재료보다 한 치수 크고 섬광이 진하다
            R *= 1.08f;
            glows.Add(new Glow { kind = 0, pos = c, birth = Now + 0.04f, life = 0.3f, size0 = R * 0.4f, size1 = R * 1.3f, inten = 1.6f * FlashScale, c = Lin(new Color(1f, 0.92f, 0.8f)) });
            var gl = L; gl.Glitter = true;
            switch (m)
            {
                case Motif.RingHeart:
                    Pal(new Color(1f, 0.3f, 0.58f), 0.85f); Heart(c, R, shell);
                    Pal(ComboGold, 0.9f); SaturnRing(c, R * 1.12f, shell, gl);
                    PalOff(); SparkHalo(c, R * 1.15f, new Color(1f, 0.86f, 0.92f), 50);
                    break;
                case Motif.MeteorShower: MeteorShower(c, R, shell, gl); break;
                case Motif.GoldFall:
                    Pal(ComboGold, 0.9f); Palm(c, R, shell);
                    PalOff(); GoldCurtain(c, R);
                    break;
                case Motif.StarButterfly:
                    Pal(new Color(0.62f, 0.5f, 1f), 0.65f); Butterfly(c, R * 1.1f, shell);
                    Pal(new Color(1f, 0.9f, 0.7f), 0.6f); Galaxy(c, R * 0.4f, shell);
                    PalOff(); SparkHalo(c, R * 1.05f, new Color(0.85f, 0.8f, 1f), 70);
                    break;
                case Motif.CrystalAtom:
                    Pal(new Color(0.7f, 0.95f, 1f), 0.85f); Crystal(c, R * 0.8f, shell);
                    Pal(ComboGold, 0.9f); Atom(c, R * 1.25f, shell);
                    break;
                case Motif.StrobeWheel:
                    modFlags = FTwinkle; modLife = 1.35f;
                    Pal(ComboGold, 0.9f); pinDir = 1f; Pinwheel(c, R * 1.15f, shell);
                    Pal(new Color(1f, 0.4f, 0.65f), 0.85f); pinDir = -1f; Pinwheel(c, R * 0.68f, shell);
                    pinDir = 0f; modFlags = 0; modLife = 1f; PalOff();
                    SparkHalo(c, R * 0.9f, new Color(1f, 0.9f, 0.6f), 40);
                    break;
                case Motif.LoveSmile: LoveSmile(c, R, shell); break;
                case Motif.DeepJelly:
                    Pal(new Color(0.45f, 0.5f, 1f), 0.75f); Jellyfish(c, R, shell);
                    PalOff(); GoldTentacles(c, R);
                    break;
                case Motif.CrossStar: CrossStar(c, R, shell, gl); break;
                case Motif.RingComet: RingComets(c, R, shell); break;
            }
            PalOff();
            modFlags = 0;
            modLife = 1f;
            pinDir = 0f;
        }

        // 둘레에서 늦게 깜빡이며 나타나는 반짝이
        void SparkHalo(Vector3 c, float R, Color col, int count)
        {
            var w = Lin(Color.white);
            var k1 = Lin(col);
            var vt = new Vector3(Wind.x, -0.6f, Wind.z);
            for (int i = 0, n = Dn(count); i < n; i++)
            {
                var d = BOnSphere();
                AddStar(new Star
                {
                    p0 = c + d * R * BR(1.05f, 1.45f), v0 = d * R * 0.12f, vt = vt, k = 2f, birth = Now + BR(0.45f, 1.3f), life = BR(0.5f, 0.9f), trail = 0.03f,
                    w = 1.4f, inten = 3.6f, c0 = w, c1 = k1, seed = BR() * 100f, flags = FTwinkle,
                });
            }
        }

        // 굵은 머리 + 반짝이 꼬리 한 줄기 (유성·혜성 조합 공용)
        void CometStreak(Vector3 p0, Vector3 v0, float k, Vector3 vt, float delay, float life, Color32 h0, Color32 h1, float w = 4.6f)
        {
            var s = new Star
            {
                p0 = p0, v0 = v0, vt = vt, k = k, birth = Now + delay, life = life, trail = 1.0f,
                w = w, inten = 6f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
            };
            AddStar(s);
            for (int j = 0; j < 7; j++)
            {
                float ta = s.life * (0.12f + 0.12f * j);
                AddStar(new Star
                {
                    p0 = StarPos(s, ta), v0 = StarVel(s, ta) * 0.1f, vt = new Vector3(Wind.x, -1.2f, 0), k = 2f, birth = s.birth + ta, life = BR(0.4f, 0.7f), trail = 0.03f,
                    w = 1.3f, inten = 3.4f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = (byte)(FTwinkle | FNoHead),
                });
            }
        }

        // 유성우: 금빛 별 윤곽, 다섯 끝에서 유성이 뻗어 나가고 반짝이 비가 내린다
        void MeteorShower(Vector3 c, float R, ShellType shell, BurstLook L)
        {
            Pal(ComboGold, 0.75f);
            StarOutline(c, R, shell, L);
            PalOff();
            FacingAxes(c, 0f, out var a, out var b, 14f);
            var h0 = Lin(new Color(1f, 0.97f, 0.85f));
            var h1 = Lin(Tint(shell, new Color(1f, 0.6f, 0.25f), new Color(0.45f, 1f, 0.9f)));
            var vt = new Vector3(Wind.x, -2.2f, Wind.z);
            for (int v = 0; v < 5; v++)
            {
                float ang = v * Mathf.PI * 2f / 5f + Mathf.PI * 0.5f;
                Vector3 d = a * Mathf.Cos(ang) + b * Mathf.Sin(ang);
                CometStreak(c, d * R * 1.6f * 1.9f, 1.6f, vt, 0.35f, 1.5f, h0, h1);
            }
            var g0 = Lin(new Color(1f, 0.9f, 0.6f));
            for (int i = 0, n = Dn(60); i < n; i++)
            {
                Vector3 off = camRight * BR(-1.3f, 1.3f) * R + Vector3.up * BR(-0.2f, 0.6f) * R;
                AddStar(new Star
                {
                    p0 = c + off, v0 = Vector3.down * R * 0.2f, vt = new Vector3(Wind.x, -1.8f, Wind.z), k = 1.5f, birth = Now + BR(0.9f, 1.7f), life = BR(0.8f, 1.2f), trail = 0.5f,
                    w = 1.3f, inten = 3.4f, c0 = g0, c1 = h1, seed = BR() * 100f, flags = (byte)(FTwinkle | FGlitterEnd),
                });
            }
        }

        // 황금 폭포: 꽃 아래로 가로로 길게 늘어선 금빛 줄기가 천천히 쏟아진다
        void GoldCurtain(Vector3 c, float R)
        {
            var g0 = Lin(new Color(1f, 0.88f, 0.55f));
            var g1 = Lin(new Color(0.85f, 0.42f, 0.1f));
            int n = Dn(110);
            for (int i = 0; i < n; i++)
            {
                // 꽃 아랫부분 가로 띠에서 출발해 아래로 길게 쏟아진다 (두세 줄로 겹쳐 커튼처럼)
                float x = Mathf.Lerp(-1.3f, 1.3f, (i + BR(0f, 1f)) / n);
                float row = (i % 3) * 0.18f;
                Vector3 at = c + camRight * x * R + Vector3.up * R * (0.1f - row - 0.1f * x * x);
                AddStar(new Star
                {
                    p0 = at, v0 = camRight * x * R * 0.12f + Vector3.up * R * BR(0.1f, 0.25f), vt = new Vector3(Wind.x * 0.4f, -R * 1.7f, Wind.z), k = 1.5f,
                    birth = Now + 0.25f + row + Mathf.Abs(x) * 0.1f, life = BR(2.8f, 3.4f), trail = 1.0f,
                    w = 2.0f, inten = 3.6f, c0 = g0, c1 = g1, seed = BR() * 100f, flags = (byte)(FGlitterEnd | FNoHead),
                });
            }
        }

        // 사랑 웃음: 금빛 얼굴, 하트 눈 두 개, 분홍 볼
        void LoveSmile(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.4f;
            FacingAxes(c, BR(-8f, 8f), out var a, out var b, 10f);
            var f0 = Lin(new Color(1f, 0.9f, 0.55f));
            var f1 = Lin(new Color(1f, 0.7f, 0.25f));
            var p0 = Lin(new Color(1f, 0.55f, 0.72f));
            var p1 = Lin(new Color(1f, 0.25f, 0.5f));
            var vt = new Vector3(Wind.x, -1.0f, Wind.z);
            int n = Dn(72);
            for (int i = 0; i < n; i++)
            {
                float th = (i + 0.5f) / n * Mathf.PI * 2f;
                FigureStar(c, a, b, new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * 1.25f, R, k, vt, f0, f1, 0.06f, 1.75f, 2.4f, 4.8f, FHot, 0.12f);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                for (int i = 0, m = Mathf.Max(14, Dn(26)); i < m; i++)
                {
                    float t = (i + 0.5f) / m * Mathf.PI * 2f;
                    float sn = Mathf.Sin(t);
                    var hp = new Vector2(16f * sn * sn * sn / 17f, (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2 * t) - 2f * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 17f);
                    FigureStar(c, a, b, new Vector2(0.42f * e, 0.4f) + hp * 0.2f, R, k, vt, p0, p1, 0.1f, 1.65f, 2.4f, 5.4f, FHot, 0.05f);
                }
                for (int i = 0, m = Dn(10); i < m; i++)
                    FigureStar(c, a, b, new Vector2(0.68f * e, -0.05f) + Random.insideUnitCircle * 0.1f, R, k, vt * 0.6f, p0, p1, 0.2f, 1.3f, 1.6f, 3.2f, FTwinkle, 0.03f);
            }
            for (int i = 0, m = Dn(28); i < m; i++)
            {
                float th = Mathf.Lerp(200f, 340f, (i + 0.5f) / m) * Mathf.Deg2Rad;
                FigureStar(c, a, b, new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * 0.72f, R, k, vt, f0, f1, 0.1f, 1.6f, 2.4f, 4.8f, FHot, 0.1f);
            }
            SparkHalo(c, R * 1.3f, new Color(1f, 0.6f, 0.75f), 30);
        }

        // 심해 해파리의 금빛 촉수: 갓 가장자리에서 길게 늘어지는 버드나무 줄기
        void GoldTentacles(Vector3 c, float R)
        {
            var g0 = Lin(new Color(1f, 0.85f, 0.5f));
            var g1 = Lin(new Color(0.75f, 0.38f, 0.1f));
            int tentacles = 9;
            for (int t = 0; t < tentacles; t++)
            {
                float ang = (t + 0.5f) / tentacles * Mathf.PI * 2f;
                Vector3 rim = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                for (int j = 0, m = Mathf.Max(3, Dn(5)); j < m; j++)
                {
                    AddStar(new Star
                    {
                        p0 = c, v0 = (rim * 1.0f + Vector3.down * 0.25f) * R * 2.2f * BR(0.92f, 1.05f), vt = new Vector3(Wind.x * 0.5f, -2.6f, Wind.z), k = 2.4f,
                        birth = Now + 0.15f + j * 0.05f, life = BR(2.8f, 3.4f), trail = 0.95f,
                        w = 1.6f, inten = 3f, c0 = g0, c1 = g1, seed = BR() * 100f, flags = (byte)(FGlitterEnd | FNoHead),
                    });
                }
            }
        }

        // 크로셋 갈라짐: 별 s가 ta초에 이르면 열십자로 갈라진다
        void CrossSplit(in Star s, float ta, float R, Color32 h0, Color32 h1, Vector3 vt)
        {
            Vector3 p = StarPos(s, ta);
            Vector3 v = StarVel(s, ta).normalized;
            Vector3 sa = Vector3.Cross(v, (camPos - p).normalized).normalized;
            Vector3 sb = Vector3.Cross(sa, v).normalized;
            glows.Add(new Glow { kind = 0, pos = p, birth = s.birth + ta, life = 0.1f, size0 = R * 0.07f, size1 = R * 0.14f, inten = 2.4f, c = h0 });
            for (int q = 0; q < 4; q++)
            {
                float qa = q * Mathf.PI * 0.5f + 0.785f;
                Vector3 sd = sa * Mathf.Cos(qa) + sb * Mathf.Sin(qa);
                AddStar(new Star
                {
                    p0 = p, v0 = sd * R * 1.3f, vt = vt, k = 2.6f, birth = s.birth + ta, life = BR(0.65f, 0.85f), trail = 0.25f,
                    w = 2.1f, inten = 4.4f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                });
            }
        }

        // 별꽃 폭죽: 별 윤곽의 꼭짓점 열 곳으로 굵은 별이 날아가 열십자로 터진다
        void CrossStar(Vector3 c, float R, ShellType shell, BurstLook L)
        {
            Pal(new Color(1f, 0.95f, 0.85f), 0.5f);
            StarOutline(c, R, shell, L);
            PalOff();
            FacingAxes(c, 0f, out var a, out var b, 14f);
            var h0 = Lin(new Color(1f, 0.95f, 0.8f));
            var h1 = Lin(Tint(shell, new Color(1f, 0.4f, 0.55f), new Color(0.4f, 1f, 0.85f)));
            var vt = new Vector3(Wind.x, -1.8f, Wind.z);
            const float k = 2.4f;
            for (int v = 0; v < 10; v++)
            {
                float ang = v * Mathf.PI / 5f + Mathf.PI * 0.5f;
                float r = v % 2 == 0 ? 1.28f : 0.52f;
                Vector3 d = (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * r;
                var s = new Star
                {
                    p0 = c, v0 = d * R * k, vt = vt, k = k, birth = Now + 0.1f, life = 0.95f, trail = 0.3f,
                    w = 3.6f, inten = 6f, c0 = h0, c1 = h1, seed = BR() * 100f, flags = FHot,
                };
                AddStar(s);
                CrossSplit(s, s.life * 0.97f, R * (v % 2 == 0 ? 1f : 0.7f), h0, h1, vt);
            }
        }

        // 궤도 혜성: 금빛 고리와, 고리를 따라 소용돌이치며 도는 혜성 무리
        void RingComets(Vector3 c, float R, ShellType shell)
        {
            const float k = 2.2f;
            Vector3 toCam = (camPos - c).normalized;
            Vector3 n = Quaternion.AngleAxis(BR(60f, 70f), camRight) * toCam;
            n = Quaternion.AngleAxis(BR(-20f, 20f), toCam) * n;
            Vector3 a = Vector3.Cross(n, Vector3.up).normalized;
            if (a.sqrMagnitude < 0.01f) a = camRight;
            Vector3 b = Vector3.Cross(n, a).normalized;
            var r0 = Lin(new Color(1f, 0.9f, 0.6f));
            var r1 = Lin(new Color(1f, 0.55f, 0.2f));
            var vt = new Vector3(Wind.x, -1.3f, Wind.z);
            int m = Dn(80);
            for (int i = 0; i < m; i++)
            {
                float th = (i + BR(-0.2f, 0.2f)) / m * Mathf.PI * 2f;
                Vector3 d = a * Mathf.Cos(th) + b * Mathf.Sin(th);
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * k * 1.3f, vt = vt, k = k, birth = Now + 0.05f, life = BR(1.5f, 1.8f), trail = 0.3f,
                    w = 2.2f, inten = 4.4f, c0 = r0, c1 = r1, seed = BR() * 100f, flags = (byte)(FHot | FGlitterEnd),
                });
            }
            var h0 = Lin(new Color(1f, 0.97f, 0.9f));
            var h1 = Lin(Tint(shell, new Color(1f, 0.5f, 0.3f), new Color(0.45f, 1f, 0.95f)));
            float spin = BR() < 0.5f ? 1f : -1f;
            for (int i = 0; i < 10; i++)
            {
                float th = i * Mathf.PI * 2f / 10f;
                Vector3 radial = a * Mathf.Cos(th) + b * Mathf.Sin(th);
                Vector3 tangent = (-a * Mathf.Sin(th) + b * Mathf.Cos(th)) * spin;
                CometStreak(c, (radial * 0.9f + tangent * 0.75f).normalized * R * 1.6f * 1.6f, 1.6f, new Vector3(Wind.x, -1.8f, Wind.z), 0.12f, 1.4f, h0, h1, 4.2f);
            }
        }
    }
}
