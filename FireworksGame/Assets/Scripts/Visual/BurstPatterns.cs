using UnityEngine;

namespace Fireworks
{
    /// <summary>탄종별 개화 형태 (§10.2). 성장 단계가 모양과 층수로 보이게 한다.</summary>
    public sealed partial class FireworkRenderer
    {
        System.Random brng;
        float bDensity = 1f;

        /// <summary>입자 수 배율 적용 (자동·합동 발사는 적게 그려 예산을 지킨다).</summary>
        int Dn(int x) => Mathf.Max(10, Mathf.RoundToInt(x * bDensity));

        float BR() => (float)brng.NextDouble();
        float BR(float a, float b) => a + (b - a) * (float)brng.NextDouble();

        Vector3 BOnSphere()
        {
            float z = BR(-1f, 1f);
            float t = BR(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(1f - z * z);
            return new Vector3(r * Mathf.Cos(t), r * Mathf.Sin(t), z);
        }

        static Vector3 Fib(int i, int n, float jitter, System.Random rng)
        {
            float k = (i + 0.5f) / n;
            float phi = Mathf.Acos(1f - 2f * k);
            float th = Mathf.PI * (1f + Mathf.Sqrt(5f)) * i;
            var d = new Vector3(Mathf.Cos(th) * Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(th) * Mathf.Sin(phi));
            d += new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * jitter;
            return d.normalized;
        }

        // Secondary, hand-fired silhouettes. Sample the curves without consuming the shell RNG.
        void WorkshopPattern(Vector3 center, float radius, int pattern, float flash)
        {
            int n = 48 + 4*pattern;
            const float tau = 2*Mathf.PI;
            for (int i=0;i<n;i++)
            {
                float t = (float)i/n, a = t*tau;
                float x = Mathf.Cos(a), y = Mathf.Sin(a), side = i%2==0 ? 1 : -1;
                var ray = new Vector2(x,y);
                Vector2 v;
                switch (pattern)
                {
                    case 1: v = new Vector2(.72f*x + .28f*Mathf.Abs(x),y); break;
                    case 2: v = new Vector2(1.25f*Mathf.Cos(2*a),.32f*Mathf.Sin(2*a)+side*.33f); break;
                    case 3: v = ray*(.22f+.85f*Mathf.Abs(Mathf.Sin(2*a))); break;
                    case 4: v = new Vector2(Mathf.Cos(2*a),Mathf.Sin(2*a))*side*(.2f+t); break;
                    case 5: v = new Vector2(2.6f*t-1.3f,.45f*Mathf.Sin(3*a)+.22f*side); break;
                    case 6: v = ray*(.24f+.95f*Mathf.Pow(Mathf.Abs(Mathf.Cos(3*a)),4)); break;
                    case 7: v = ray*(.85f+.33f*Mathf.Cos(8*a)); break;
                    case 8: v = ray*(.45f+.14f*Mathf.Cos(5*a))+new Vector2(.68f,.28f)*side; break;
                    case 9: v = new Vector2((i%9-4)*.29f,1.2f-2*t+.22f*Mathf.Sin(i%9)); break;
                    case 10: v = new Vector2(2.3f*t-1.15f,.36f+.5f*Mathf.Cos(4*a)+.35f*side); break;
                    case 11: v = new Vector2(x,1.2f*y)*(.65f+.53f*Mathf.Sin(5*a)); break;
                    default: v = new Vector2(2.7f*t-1.35f,.62f*Mathf.Sin(2*a)+.24f*side+.18f*Mathf.Cos(5*a)); break;
                }
                var hue = Color.HSVToRGB(Mathf.Repeat(.08f*pattern+t*(pattern==12 ? 1f : .17f),1),.68f,1);
                AddStar(new Star { p0=center, v0=(Vector3)v*radius*3.25f, k=2.1f,
                    vt = pattern==9 ? Vector3.down*radius*1.6f : Vector3.zero,
                    birth=Now+.49f+.21f*t, life=1.32f, trail=.12f, w=2.75f, inten=3.2f*flash,
                    c0=Lin(hue), c1=Lin(Color.white), flags=FHot });
            }
        }

        void Signature(Vector3 center, float radius, BurstLook look, float flash)
        {
            if (look.Echo)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = Mathf.PI * i / 8;
                    AddStar(new Star { p0 = center, v0 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius * 2,
                        k = 2, birth = Now + 0.4f, life = 1, trail = 0.18f, w = 3, inten = 3 * flash,
                        c0 = Lin(Color.white), c1 = Lin(Color.cyan), flags = FHot });
                }
            }
            if (look.Style == PathStyle.None) return;
            bool orbit = look.Style == PathStyle.Orbit, rain = look.Style == PathStyle.Rain;
            Color32 tint = Lin(orbit ? new Color(0.22f, 0.84f, 1f) :
                rain ? new Color(0.72f, 0.48f, 1f) : new Color(1f, 0.68f, 0.12f));
            // Keep the silhouette readable even when the main shell is still small.
            int n = orbit ? 36+6*look.Accent : rain ? 18+2*look.Accent : 5*(6+look.Accent);
            int perPetal = n/5;
            for (int i = 0; i < n; i++)
            {
                float a = 2 * Mathf.PI * i / n;
                Vector3 origin = center, velocity;
                float delay = 0;
                if (orbit)
                {
                    float t = 0.42f;
                    velocity = Quaternion.AngleAxis(t * Mathf.Rad2Deg, Vector3.forward) *
                        new Vector3(Mathf.Cos(a), 0.32f * Mathf.Sin(a), 0) * radius * 4.7f;
                    delay = 0.055f * (1f + Mathf.Sin(a));
                }
                else if (rain)
                {
                    float x = 2f * i / (n - 1) - 1f;
                    velocity = new Vector3(3.2f * x, 2.9f - x*x + BR(-0.3f, 0.3f), 0) * radius;
                    delay = 0.16f * Mathf.Abs(x) + BR(0, 0.07f);
                }
                else
                {
                    float petal = i / perPetal * Mathf.PI * 0.4f + 0.31f;
                    origin += new Vector3(Mathf.Cos(petal), Mathf.Sin(petal), 0) * radius * 1.18f;
                    velocity = new Vector3(Mathf.Cos(5*a), Mathf.Sin(5*a), 0) * radius * 1.05f;
                    delay = 0.14f + (i / perPetal) * 0.075f;
                }
                AddStar(new Star { p0 = origin, v0 = velocity, vt = rain ? Vector3.down * radius * (1.45f + 0.4f * Mathf.Sin(5*a)) : Vector3.zero,
                    k = 2.5f, birth = Now + delay, life = rain ? 2f : 1.05f, trail = rain ? 0.65f : orbit ? 0.045f : 0.22f,
                    w = 2.4f, inten = 3.6f * flash, c0 = tint, c1 = tint, seed = BR() * 100,
                    flags = (byte)(orbit || rain ? FHot : FGlitterEnd) });
            }
            // A delayed second silhouette is reserved for late specializations.
            if (look.Coda == 0 || flash < .5f || starCount >= 12000) return;
            int second = 18 + 5*look.Coda;
            for (int i=0; i<second; i++)
            {
                float a = i*2*Mathf.PI/second;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                Vector3 v = orbit ? new Vector3(x, .34f*y-.8f*x, 0)*3.1f
                    : rain ? new Vector3(Mathf.Sin(3*a)*1.25f, 2.35f+.44f*y,0)
                    : new Vector3(x,y,0)*(2.25f+.72f*Mathf.Cos(5*a));
                AddStar(new Star { p0 = center, v0 = v*radius, k = 2.2f,
                    vt = rain ? Vector3.down*radius*2.1f : Vector3.zero,
                    birth = Now + .32f + .09f*y, life = rain ? 1.6f : 1.1f, trail = rain ? .45f : .1f,
                    w = 2, inten = 2.6f*flash, c0 = Lin(Color.white), c1 = tint, flags = FHot });
            }
        }

        // 작은 꽃은 카메라를 향한 평면에 고정한다. 입자 밀도 보정으로 갈래 수가 변하지 않는다.
        void SeedFlower(ShellType shell, Vector3 center, float radius, BurstLook look, float flash)
        {
            Color32 main = Lin(ShellDefs.MainColor(shell));
            Color32 gold = Lin(new Color(1f, 0.76f, 0.25f));
            int count = look.Rays;
            float length = look.Trail == 0 ? 0f : look.Trail == 1 ? 0.12f : 0.30f;
            for (int layer = 0; layer <= (look.Layer2 ? 1 : 0); layer++)
            {
                int n = layer == 0 ? count : 6;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.PI * 2 * (i + 0.25f * layer) / n;
                    Vector3 dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    float reach = n == 1 ? 0 : radius * (layer == 1 ? 0.48f : n == 3 ? 0.62f : 1f);
                    AddStar(new Star {
                        p0 = center, v0 = dir * (reach * 2.7f), k = 2.5f,
                        vt = Vector3.down * (look.Willow ? radius * 1.15f : 0.25f),
                        birth = Now + layer * 0.18f, life = look.Willow ? 1.85f : 1.05f,
                        trail = length, w = n == 1 ? 6f : 4f, inten = 4.6f * flash,
                        c0 = layer == 0 ? main : gold, c1 = look.GoldTip ? gold : main,
                        seed = BR() * 100, flags = (byte)(FHot | (look.Glitter ? FGlitterEnd : 0))
                    });
                }
            }
        }

        /// <summary>주꽃 개화. R은 월드 단위의 시각 반경. 모양은 발사 순간의 나무 레벨로 정한다.</summary>
        public void SpawnBurst(ShellType shell, Vector3 c, float R, BurstLook look, int seed, float density = 1f, float flash = 1f)
        {
            brng = new System.Random(seed);
            // A choreographed bloom replaces the style overlay, leaving motifs and the workshop intact.
            if (look.Show>0 && flash>=.3f && starCount<12000)
                Choreography(c,R,look.Show,flash,seed);
            else Signature(c, R, look, flash);
            if (look.Pattern > 0 && flash >= .5f && starCount < 12000)
                WorkshopPattern(c,R,look.Pattern,flash);
            if (look.Rays > 0 && look.M1 == Motif.None && look.M2 == Motif.None &&
                !look.Split && !look.Crown && look.Form < 4)
            {
                SeedFlower(shell, c, R, look, flash);
                return;
            }
            lightBurst = flash < 0.5f;
            // 연사로 하늘이 꽉 차면 새 꽃은 가볍게 그린다 (입자 예산)
            density *= Mathf.Clamp(1.45f - starCount / 18000f, 0.3f, 1f);
            flash *= Mathf.Clamp(1.3f - starCount / 12000f, 0.35f, 1f);
            // 연사·혼잡한 하늘: 별 하나하나도 조금 어둡게 (겹쳐도 하얗게 타지 않게)
            modInten = lightBurst ? 0.6f : Mathf.Clamp(0.45f + flash, 0.6f, 1f);
            bDensity = density;
            float FlashScale = this.FlashScale * flash * Mathf.Lerp(0.55f, 1f, look.Growth);
            Color main = ShellDefs.MainColor(shell);

            // 개화 섬광과 중심광 (작은 꽃은 섬광도 작고 짧다)
            glows.Add(new Glow { kind = 0, pos = c, birth = Now, life = 0.22f + 0.1f * look.Growth, size0 = R * 0.5f, size1 = R * 1.05f, inten = 2.6f * FlashScale, c = Lin(Color.Lerp(Color.white, main, 0.45f)) });
            glows.Add(new Glow { kind = 0, pos = c, birth = Now, life = 0.12f, size0 = R * 0.18f, size1 = R * 0.3f, inten = 6f * FlashScale, c = Lin(new Color(1f, 0.95f, 0.85f)) });
            // 연사 발은 빛 번짐을 줄인다: 수십 개가 겹치면 하늘이 하얗게 탄다
            glows.Add(new Glow { kind = 1, pos = c, birth = Now, life = 0.8f, size0 = R * 0.25f, size1 = R * 0.4f, inten = 1.3f * Mathf.Min(1f, flash * 2f), c = Lin(main) });
            if (flash >= 0.5f)
                glows.Add(new Glow { kind = 1, pos = c, birth = Now, life = 1.0f + 0.8f * look.Growth, size0 = R * 1.2f, size1 = R * 1.6f, inten = (0.1f + 0.14f * look.Growth) * FlashScale, c = Lin(main) });

            // 윤곽이 중요한 모양이 피는 발은 기본 꽃을 옅게 깐다
            bool figure = IsFigure(look.M1) || IsFigure(look.M2);
            if (IsReplacer(look.M1) && look.M2 == Motif.None) bDensity = density * 0.18f;
            else if (figure) bDensity = density * 0.45f;
            else if (IsMover(look.M1) || IsMover(look.M2)) bDensity = density * 0.6f;
            switch (shell)
            {
                case ShellType.Cyan: Ring(c, R, look); break;
                default: Peony(c, R, look, main, shell==ShellType.Rainbow); break;
            }
            bDensity = density;
            ApplyForm(shell, c, R, look);
            modInten = 1f;
            CenterDecoration(c, R, look.Value, main);
            if (look.Growth > 0.15f) Smoke(c, R, main);

            flashLights.Add(new FlashLight
            {
                pos = c, col = main, birth = Now, peak = (1.6f + 0.5f * look.Radius + 0.1f * look.Petals) * FlashScale, range = 80f, decay = 4.5f, slow = 0.22f,
            });
        }

        public void SnowBloom(Vector3 c,float radius,BurstLook look,int seed)
        {
            brng=new System.Random(seed);
            modInten=.6f;
            bDensity=.7f;
            Peony(c,radius,look,Color.white,false);
            modInten=bDensity=1;
        }

        void Peony(Vector3 c, float R, BurstLook L,Color red,bool rainbow)
        {
            const float k = 2.4f;
            int n = Dn(36 + 22 * L.Petals);
            float trail = (0.2f + 0.075f * L.Trail) * (L.Form >= 1 ? 1.25f : 1f);
            float life0 = 1.15f + 0.11f * L.Trail;
            float w = 2.4f + 0.11f * L.Petals;
            float inten = 4.0f + 0.14f * L.Petals;
            var vt = new Vector3(Wind.x, L.Willow ? -R * 0.95f : -1.9f, Wind.z);
            var c0 = Lin(red);
            // 겹모란부터: 꽃잎이 타오르며 금빛으로 바뀐다
            var c1 = L.GoldTip || L.Form >= 3 ? Lin(new Color(1f, 0.72f, 0.28f)) : Lin(new Color(0.85f, 0.16f, 0.1f));
            float emberChance = 0.08f + 0.05f * L.Trail;
            for (int i = 0; i < n; i++)
            {
                if(rainbow)c0=Lin(Color.HSVToRGB((i*.618f)%1,.75f,1));
                var d = Fib(i, n, 0.12f, brng);
                float sp = R * k * BR(0.95f, 1.05f);
                var s = new Star
                {
                    p0 = c, v0 = d * sp, vt = vt, k = k, birth = Now, life = BR(life0, life0 + 0.5f), trail = trail,
                    w = w, inten = inten, c0 = c0, c1 = c1, seed = BR() * 100f, flags = FHot,
                };
                if (L.Glitter && BR() < 0.45f) s.flags |= FGlitterEnd;
                AddStar(s);
                if (BR() < emberChance) Ember(s, 0.78f, red);
            }

            // 두 겹 꽃: 호박색 안쪽 층
            if (L.Layer2)
            {
                int n2 = Dn(40 + 8 * L.Petals);
                var a0 = Lin(new Color(1f, 0.71f, 0.35f));
                var a1 = Lin(new Color(1f, 0.42f, 0.15f));
                for (int i = 0; i < n2; i++)
                {
                    var d = Fib(i, n2, 0.15f, brng);
                    AddStar(new Star
                    {
                        p0 = c, v0 = d * R * k * BR(0.5f, 0.56f), vt = vt * 0.8f, k = k, birth = Now + 0.06f, life = BR(1.3f, 1.65f), trail = trail * 0.7f,
                        w = w * 0.88f, inten = inten * 0.92f, c0 = a0, c1 = a1, seed = BR() * 100f, flags = FHot,
                    });
                }
            }
            // 갈래 잔불: 바깥 끝에서 다시 갈라진다
            if (L.Split)
            {
                for (int i = 0, nn = Dn(30 + 4 * L.Petals); i < nn; i++)
                {
                    var d = BOnSphere();
                    var pStart = c + d * R * 0.9f;
                    AddStar(new Star
                    {
                        p0 = pStart, v0 = d * R * 0.5f + Random.insideUnitSphere * 0.6f, vt = vt, k = 2f, birth = Now + BR(0.55f, 0.8f), life = BR(0.6f, 1f), trail = 0.14f,
                        w = 1.6f, inten = 3f, c0 = Lin(new Color(1f, 0.6f, 0.45f)), c1 = c1, seed = BR() * 100f, flags = FTwinkle,
                    });
                }
            }
            // 흰 왕관
            if (L.Crown)
            {
                int n3 = Dn(56);
                var w0 = Lin(new Color(1f, 0.95f, 0.85f));
                for (int i = 0; i < n3; i++)
                {
                    var d = Fib(i, n3, 0.2f, brng);
                    AddStar(new Star
                    {
                        p0 = c, v0 = d * R * k * BR(1.1f, 1.16f), vt = vt, k = k, birth = Now + 0.02f, life = BR(1.1f, 1.4f), trail = 0.2f,
                        w = 1.8f, inten = 3.4f, c0 = w0, c1 = w0, seed = BR() * 100f, flags = FGlitterEnd,
                    });
                }
            }
        }

        void Ring(Vector3 c, float R, BurstLook L)
        {
            var cyan = ShellDefs.MainColor(ShellType.Cyan);
            const float k = 2.5f;
            var vt = new Vector3(Wind.x, -1.6f, Wind.z);
            float trail = (0.22f + 0.07f * L.Trail) * (L.Form >= 1 ? 1.25f : 1f);

            // 카메라를 향한 법선을 화면 평면 안의 임의 축으로 40~62도 기울인다 → 비스듬한 타원 고리
            Vector3 toCam = (camPos - c).normalized;
            float axisAng = BR(0f, Mathf.PI * 2f);
            Vector3 axis = camRight * Mathf.Cos(axisAng) + camUp * Mathf.Sin(axisAng);
            Vector3 n = Quaternion.AngleAxis(BR(40f, 62f), axis) * toCam;
            Vector3 a = Vector3.Cross(n, Vector3.up).normalized;
            if (a.sqrMagnitude < 0.01f) a = camRight;
            Vector3 b = Vector3.Cross(n, a).normalized;
            float phase = BR(0f, 6.28f);
            float wBase = 2.6f + 0.1f * L.Petals;

            void RingLayer(int m, float radius, Vector3 ra, Vector3 rb, Color col0, Color col1, float life0, float life1, float delay, float width, byte flags)
            {
                var k0 = Lin(col0);
                var k1 = Lin(col1);
                for (int i = 0; i < m; i++)
                {
                    float th = (i + BR(-0.15f, 0.15f)) / m * Mathf.PI * 2f;
                    Vector3 d = ra * Mathf.Cos(th) + rb * Mathf.Sin(th);
                    float wave = 1f + 0.05f * Mathf.Sin(th * 3f + phase);
                    var s = new Star
                    {
                        p0 = c, v0 = d * R * k * radius * wave * BR(0.985f, 1.015f), vt = vt, k = k, birth = Now + delay, life = BR(life0, life1), trail = trail,
                        w = width, inten = 4.4f + 0.1f * L.Petals, c0 = k0, c1 = k1, seed = BR() * 100f, flags = (byte)(flags | FHot),
                    };
                    AddStar(s);
                    if (BR() < 0.06f + 0.04f * L.Trail) Ember(s, 0.8f, col0);
                }
            }

            byte gl = L.Glitter ? FGlitterEnd : (byte)0;
            RingLayer(Dn(34 + 10 * L.Petals), 1f, a, b, cyan, new Color(0.1f, 0.55f, 0.62f), 1.3f + 0.1f * L.Trail, 1.5f + 0.1f * L.Trail, 0f, wBase + 0.4f, gl);

            // 꽃잎 3단계부터 두 번째 고리
            if (L.Petals >= 3)
            {
                Quaternion tilt = Quaternion.AngleAxis(16f, a);
                RingLayer(Dn(20 + 7 * L.Petals), 0.68f, tilt * a, tilt * b, ShellDefs.Hex("#3FD8E8"), new Color(0.1f, 0.4f, 0.6f), 1.4f, 1.7f, 0.04f, wBase, 0);
            }
            // 두 겹 꽃: 안쪽 흰 고리
            if (L.Layer2)
            {
                Quaternion t2 = Quaternion.AngleAxis(-10f, b);
                RingLayer(Dn(40 + 5 * L.Petals), 0.42f, t2 * a, t2 * b, ShellDefs.Hex("#C8FFF2"), cyan, 1.3f, 1.5f, 0.08f, wBase * 0.9f, 0);
            }
            // 갈래 잔불: 고리 바깥의 물방울
            if (L.Split)
            {
                for (int i = 0, nn = Dn(30 + 5 * L.Petals); i < nn; i++)
                {
                    float th = BR(0f, Mathf.PI * 2f);
                    Vector3 d = a * Mathf.Cos(th) + b * Mathf.Sin(th);
                    AddStar(new Star
                    {
                        p0 = c + d * R * 0.95f, v0 = d * R * 0.4f, vt = vt, k = 2f, birth = Now + BR(0.6f, 0.9f), life = BR(0.6f, 1f), trail = 0.12f,
                        w = 1.5f, inten = 2.8f, c0 = Lin(new Color(0.7f, 1f, 0.95f)), c1 = Lin(cyan), seed = BR() * 100f, flags = FTwinkle,
                    });
                }
            }
            // 흰 왕관: 고리를 감싸는 반짝이 띠
            if (L.Crown)
            {
                Quaternion t3 = Quaternion.AngleAxis(24f, b);
                RingLayer(Dn(60), 1.14f, t3 * a, t3 * b, new Color(1f, 0.96f, 0.88f), new Color(0.8f, 1f, 0.95f), 1.0f, 1.3f, 0.03f, 1.8f, FGlitterEnd);
            }
        }

        /// <summary>꽃의 가치 5레벨마다 중심 장식이 바뀐다 (§7.2).</summary>
        void CenterDecoration(Vector3 c, float R, int valueLevel, Color main)
        {
            int tier = valueLevel / 5;
            if (tier <= 0) return;
            Color[] tierCols = { Color.white, new Color(1f, 0.95f, 0.8f), new Color(0.75f, 1f, 0.95f), new Color(1f, 0.85f, 0.4f), new Color(1f, 0.7f, 0.9f), new Color(0.85f, 0.8f, 1f), Color.white };
            var col = Lin(tierCols[Mathf.Min(tier, tierCols.Length - 1)]);
            int n = 24 + 10 * tier;
            for (int i = 0; i < n; i++)
            {
                var d = Fib(i, n, 0.3f, brng);
                AddStar(new Star
                {
                    p0 = c, v0 = d * R * 2.4f * BR(0.2f, 0.26f + 0.02f * tier), vt = new Vector3(Wind.x, -0.9f, 0), k = 2.4f,
                    birth = Now + 0.1f, life = BR(1.1f, 1.5f), trail = 0.12f, w = 1.8f, inten = 3.6f, c0 = col, c1 = Lin(main), seed = BR() * 100f,
                    flags = (byte)(tier >= 2 ? FGlitterEnd : FTwinkle),
                });
            }
        }

        /// <summary>별이 꺼질 무렵 남는 낙하 불씨.</summary>
        void Ember(in Star s, float at, Color col)
        {
            float a = s.life * at;
            var p = StarPos(s, a);
            var v = StarVel(s, a);
            AddStar(new Star
            {
                p0 = p, v0 = v * 0.35f + Random.insideUnitSphere * 0.4f, vt = new Vector3(Wind.x, -1.3f, 0), k = 1.4f,
                birth = s.birth + a, life = BR(0.9f, 1.7f), trail = 0.16f, w = 1.3f, inten = 1.7f,
                c0 = Lin(Color.Lerp(col, new Color(1f, 0.6f, 0.3f), 0.55f)), c1 = Lin(new Color(0.8f, 0.25f, 0.1f)), seed = BR() * 100f, flags = FTwinkle | FNoHead,
            });
        }

        void Smoke(Vector3 c, float R, Color main)
        {
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                var off = Random.insideUnitSphere * R * 0.55f;
                puffs.Add(new Puff
                {
                    pos = c + off, vel = new Vector3(Wind.x * 0.8f, 0.12f, 0) + off * 0.08f,
                    birth = Now + BR(0.25f, 0.55f), life = BR(5f, 7f), size0 = R * 0.35f, size1 = R * 0.95f, alpha = 0.1f, seed = BR() * 10f,
                    tint = Color.Lerp(new Color(0.2f, 0.2f, 0.3f), main, 0.35f),
                });
            }
        }
    }
}
