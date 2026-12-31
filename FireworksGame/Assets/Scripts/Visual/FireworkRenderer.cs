using System.Collections.Generic;
using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 불꽃 연출 전담. 별 하나하나는 감속·중력·바람이 들어간 해석식 궤적을 따르고,
    /// 꼬리는 과거 시점의 위치를 다시 계산해 휘어지는 리본으로 그린다. 채점과 완전히 분리되어 있다.
    /// </summary>
    public sealed partial class FireworkRenderer : MonoBehaviour
    {
        public static FireworkRenderer I { get; private set; }

        public float Now { get; private set; }
        public Vector3 Wind = new Vector3(0.55f, 0f, 0.1f);
        /// <summary>잔잔한 불꽃(§11) 대비용 섬광 배율.</summary>
        public bool Reduced => GameOptions.Get(Option.ReduceFlashes) != 0;
        public float FlashScale => Reduced ? .2f : 1f;
        public float Brightness => GameOptions.Gain(Option.Brightness);

        Camera cam;
        Vector3 camPos, camRight, camUp;
        float pxScale;

        QuadBatch add;
        QuadBatch smoke;

        // ---------- 데이터 ----------
        public struct Star
        {
            public Vector3 p0, v0, vt;
            public float k, birth, life, trail, w, inten, seed;
            public Color32 c0, c1;
            public byte flags;
        }

        public const byte FTwinkle = 1, FGlitterEnd = 2, FNoHead = 4, FHot = 8;

        Star[] stars = new Star[32000];
        int starCount;

        struct Glow
        {
            public Vector3 pos, vel;
            public float birth, life, size0, size1, inten, thick, seed;
            public Color32 c;
            public byte kind; // 0 섬광, 1 부드러운 빛, 2 연결 불씨, 3 줄어드는 고리, 4 반딧불
        }

        readonly List<Glow> glows = new List<Glow>(512);

        struct Puff
        {
            public Vector3 pos, vel;
            public float birth, life, size0, size1, alpha, seed;
            public Color tint;
        }

        readonly List<Puff> puffs = new List<Puff>(256);

        sealed class Rocket
        {
            public int id;
            public Vector3 from, to;
            public float launch, flight, emitAcc, seed;
            public Color32 col;
            public Color tint;
        }

        readonly List<Rocket> rockets = new List<Rocket>();

        sealed class Arc
        {
            public Vector3 a, b, ctrl;
            public float birth, dur;
            public Color32 ca, cb;
            public bool arrived;
        }

        readonly List<Arc> arcs = new List<Arc>();

        sealed class FlashLight
        {
            public Vector3 pos;
            public Color col;
            public float birth, peak, range, decay, slow;
        }

        readonly List<FlashLight> flashLights = new List<FlashLight>();

        struct ImmRing
        {
            public Vector3 pos;
            public float radius, inten, thick;
            public Color32 c;
        }

        readonly List<ImmRing> immRings = new List<ImmRing>();

        public struct LightSrc
        {
            public Vector3 pos;
            public Color col;   // 밝기 포함
            public float range;
            public float reflRadius;
            public bool reflect;
        }

        public readonly List<LightSrc> FrameLights = new List<LightSrc>(32);

        System.Random fxRng = new System.Random(1234);

        public void Init(Camera c)
        {
            I = this;
            cam = c;
            var addMat = new Material(Shader.Find("FW/Spark")) { name = "FW Spark" };
            var smokeMat = new Material(Shader.Find("FW/Smoke")) { name = "FW Smoke" };
            add = new QuadBatch(70000, addMat, "Sparks", transform);
            smoke = new QuadBatch(2000, smokeMat, "Smoke", transform);
        }

        // ---------- 공통 계산 ----------
        public static Vector3 StarPos(in Star s, float a)
        {
            float e = Mathf.Exp(-s.k * a);
            return s.p0 + s.vt * a + (s.v0 - s.vt) * ((1f - e) / s.k);
        }

        public static Vector3 StarVel(in Star s, float a)
        {
            return s.vt + (s.v0 - s.vt) * Mathf.Exp(-s.k * a);
        }

        static float Hash(float x)
        {
            float h = Mathf.Sin(x * 127.1f + 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        public static bool Monochrome;
        public bool LongLife;
        public static Color32 Lin(Color c)
        {
            if(Monochrome)c=new Color(c.grayscale,c.grayscale,c.grayscale,c.a);
            var l = c.linear;
            return new Color32((byte)(Mathf.Clamp01(l.r) * 255f), (byte)(Mathf.Clamp01(l.g) * 255f), (byte)(Mathf.Clamp01(l.b) * 255f), 255);
        }

        float Rand() => (float)fxRng.NextDouble();

        public float PixelsToWorld(float px, Vector3 at) => px * (at - camPos).magnitude * pxScale;

        /// <summary>조합 모양이 기존 모양을 다르게 쓰도록 덧씌우는 깃발과 수명 배율.</summary>
        byte modFlags;
        float modLife = 1f;
        float modInten = 1f;

        public void AddStar(in Star s)
        {
            if (starCount >= 12000 || starCount >= stars.Length) return;
            if (LongLife || modFlags != 0 || modLife != 1f || modInten != 1f)
            {
                var t = s;
                t.flags |= modFlags;
                t.life *= modLife*(LongLife?1.6f:1);
                t.inten *= modInten;
                stars[starCount++] = t;
                return;
            }
            stars[starCount++] = s;
        }

        // ---------- 외부 API ----------
        public void SpawnRocket(int id, Vector3 from, Vector3 to, float flight, Color shellColor, int seed)
        {
            rockets.Add(new Rocket
            {
                id = id, from = from, to = to, launch = Now, flight = flight, seed = seed % 1000,
                col = Lin(Color.Lerp(new Color(1f, 0.78f, 0.5f), shellColor, 0.25f)),
                tint = shellColor,
            });
        }

        public void RemoveRocket(int id)
        {
            rockets.RemoveAll(r => r.id == id);
        }

        public void SpawnMuzzle(Vector3 mouth, Vector3 dir)
        {
            var warm = new Color(1f, 0.62f, 0.3f);
            glows.Add(new Glow { kind = 0, pos = mouth, birth = Now, life = 0.14f, size0 = 0.35f, size1 = 0.6f, inten = 2.6f * FlashScale, c = Lin(warm) });
            glows.Add(new Glow { kind = 1, pos = mouth + dir * 0.15f, birth = Now, life = 0.3f, size0 = 0.16f, size1 = 0.24f, inten = 2.2f, c = Lin(new Color(1f, 0.85f, 0.6f)) });
            int n = 26;
            for (int i = 0; i < n; i++)
            {
                Vector3 r = Random.insideUnitSphere;
                var v = (dir * (2.2f + Rand() * 3.5f) + r * 1.6f);
                AddStar(new Star
                {
                    p0 = mouth, v0 = v, vt = new Vector3(Wind.x * 0.5f, -3.2f, 0), k = 2.8f,
                    birth = Now, life = 0.25f + Rand() * 0.45f, trail = 0.05f, w = 1.5f, inten = 3.2f,
                    c0 = Lin(new Color(1f, 0.8f, 0.45f)), c1 = Lin(new Color(1f, 0.35f, 0.1f)), flags = FTwinkle, seed = Rand() * 100f,
                });
            }
            for (int i = 0; i < 3; i++)
            {
                puffs.Add(new Puff
                {
                    pos = mouth + Random.insideUnitSphere * 0.1f, vel = dir * 0.35f + new Vector3(Wind.x * 0.3f, 0.2f, 0) + Random.insideUnitSphere * 0.1f,
                    birth = Now, life = 2.2f + Rand(), size0 = 0.18f, size1 = 0.9f, alpha = 0.22f, seed = Rand() * 10f,
                    tint = new Color(0.55f, 0.42f, 0.36f),
                });
            }
            flashLights.Add(new FlashLight { pos = mouth + Vector3.up * 0.2f, col = warm, birth = Now, peak = 2.8f * FlashScale, range = 2.6f, decay = 16f, slow = 0f });
        }

        public void SpawnConnectMarker(Vector3 c, Color col, float window, float R)
        {
            var lc = Lin(Color.Lerp(col, Color.white, 0.35f));
            glows.Add(new Glow { kind = 2, pos = c, birth = Now, life = window, size0 = Mathf.Max(R * 0.05f, 0.18f), inten = 2.2f, c = lc, seed = Rand() * 10f });
            glows.Add(new Glow { kind = 3, pos = c, birth = Now, life = window, size0 = R * 0.62f, size1 = R * 0.12f, inten = 0.55f, thick = 0.05f, c = Lin(col) });
        }

        public void SpawnChainArc(Vector3 from, Vector3 to, Color fromCol, Color toCol)
        {
            float d = (to - from).magnitude;
            arcs.Add(new Arc
            {
                a = from, b = to, ctrl = (from + to) * 0.5f + Vector3.up * (d * 0.28f + 1f),
                birth = Now, dur = 0.32f, ca = Lin(fromCol), cb = Lin(toCol),
            });
        }

        /// <summary>이번 프레임에만 그리는 고리 (조준 후보 표시 등).</summary>
        public void DrawRingNow(Vector3 pos, float radius, Color col, float inten, float thick)
        {
            immRings.Add(new ImmRing { pos = pos, radius = radius, c = Lin(col), inten = inten, thick = thick });
        }

        struct ImmGlow
        {
            public Vector3 pos;
            public float sizePx, minWorld, inten;
            public Color32 c;
        }

        readonly List<ImmGlow> immGlows = new List<ImmGlow>();

        /// <summary>이번 프레임에만 그리는 둥근 빛 (등롱, 창문, 등대). Update에서 호출한다.</summary>
        public void DrawGlowNow(Vector3 pos, float sizePx, float minWorld, Color col, float inten)
        {
            immGlows.Add(new ImmGlow { pos = pos, sizePx = sizePx, minWorld = minWorld, c = Lin(col), inten = inten });
        }

        public void SpawnFireflies(Vector3 center, Vector3 extent, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = center + Vector3.Scale(new Vector3(Rand() * 2 - 1, Rand() * 2 - 1, Rand() * 2 - 1), extent);
                glows.Add(new Glow { kind = 4, pos = p, birth = Now - Rand() * 10f, life = 1e9f, size0 = 0.06f, inten = 1.6f, seed = Rand() * 100f, c = Lin(new Color(0.85f, 1f, 0.45f)) });
            }
        }

        // ---------- 갱신 ----------
        void Update()
        {
            Now += Time.deltaTime;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            camPos = cam.transform.position;
            camRight = cam.transform.right;
            camUp = cam.transform.up;
            pxScale = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);

            FrameLights.Clear();
            add.Begin();
            smoke.Begin();

            UpdateRockets();
            DrawArcs();
            DrawStars();
            DrawGlows();
            DrawPuffs();
            GatherLights();

            add.End();
            smoke.End();
            immRings.Clear();
            immGlows.Clear();
        }

        void UpdateRockets()
        {
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i];
                float s = (Now - r.launch) / r.flight;
                if (s > 1.25f) { rockets.RemoveAt(i); continue; }
                s = Mathf.Clamp01(s);
                Vector3 head = RocketPos(r, s);
                float dt = Mathf.Max(Time.deltaTime, 1e-4f);

                // 상승 꼬리 불씨
                r.emitAcc += dt * 150f;
                Vector3 vel = (RocketPos(r, Mathf.Clamp01(s + 0.01f)) - RocketPos(r, Mathf.Max(0, s - 0.01f))) / (0.02f * r.flight);
                while (r.emitAcc >= 1f)
                {
                    r.emitAcc -= 1f;
                    float back = Rand() * dt;
                    var p = head - vel * back;
                    AddStar(new Star
                    {
                        p0 = p, v0 = -vel * 0.06f + Random.insideUnitSphere * 0.7f, vt = new Vector3(Wind.x, -2.4f, 0), k = 2.2f,
                        birth = Now, life = 0.3f + Rand() * 0.5f, trail = 0.07f, w = 1.3f, inten = 2.2f * (1f - s * 0.4f),
                        c0 = Lin(new Color(1f, 0.82f, 0.5f)), c1 = Lin(new Color(1f, 0.4f, 0.15f)), flags = FTwinkle | FNoHead, seed = Rand() * 100f,
                    });
                }

                // 머리와 짧은 궤적
                float flick = 0.85f + 0.3f * Hash(r.seed + Mathf.Floor(Now * 40f));
                Vector3 prev = head;
                const int segs = 7;
                float wHead = PixelsToWorld(2.4f, head);
                for (int j = 1; j <= segs; j++)
                {
                    float sj = Mathf.Max(0, s - 0.16f * j / segs);
                    Vector3 pj = RocketPos(r, sj);
                    float f = 1f - (float)j / segs;
                    if ((pj - prev).sqrMagnitude > 1e-8f)
                        Ribbon(prev, pj, wHead * (0.4f + 0.6f * (f + 1f / segs)), wHead * (0.4f + 0.6f * f), 2.6f * (f + 1f / segs) * flick, 2.6f * f * flick, r.col);
                    prev = pj;
                }
                Sprite(add, head, PixelsToWorld(5.5f, head), 2.8f * flick, 1f, r.col);
                FrameLights.Add(new LightSrc { pos = head, col = new Color(1f, 0.7f, 0.4f) * 0.35f, range = 6f, reflRadius = 0.5f, reflect = true });
            }
        }

        static Vector3 RocketPos(Rocket r, float s)
        {
            float e = 1f - Mathf.Pow(1f - s, 2.1f);
            Vector3 p = Vector3.LerpUnclamped(r.from, r.to, e);
            float wob = Mathf.Sin(s * 17f + r.seed) * 0.06f * s + Mathf.Sin(s * 5f + r.seed * 2f) * 0.25f * s * (1 - s);
            p.x += wob;
            return p;
        }

        void DrawStars()
        {
            float now = Now;
            int i = 0;
            while (i < starCount)
            {
                ref Star s = ref stars[i];
                float a = now - s.birth;
                if (a > s.life)
                {
                    stars[i] = stars[--starCount];
                    continue;
                }
                i++;
                if (a < 0f) continue;
                if (add.Quads + 8 > add.Capacity) continue;

                float u = a / s.life;
                float I = s.inten * (0.32f + 0.68f * Mathf.Exp(-a * 2.1f));
                if (!Reduced && a < 0.07f) I *= Mathf.Lerp(2.4f, 1f, a / 0.07f);
                if (u > 0.62f)
                {
                    float f = 1f - (u - 0.62f) / 0.38f;
                    I *= f * f;
                }
                if (!Reduced && (s.flags & FTwinkle) != 0)
                {
                    float h = Hash(s.seed * 13.1f + Mathf.Floor(now * 24f));
                    I *= h > 0.4f ? 1.35f : 0.25f;
                }
                if (!Reduced && (s.flags & FGlitterEnd) != 0 && u > 0.5f)
                {
                    float h = Hash(s.seed * 7.3f + Mathf.Floor(now * 30f));
                    I *= h > 0.55f ? 2.2f : 0.08f;
                }

                Color32 c;
                if (u < 0.09f && (s.flags & FHot) != 0) c = Color32.Lerp(new Color32(255, 240, 220, 255), s.c0, u / 0.09f);
                else c = Color32.Lerp(s.c0, s.c1, Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.55f));

                Vector3 head = StarPos(s, a);
                float wW = s.w * (head - camPos).magnitude * pxScale;
                float tTrail = Mathf.Min(s.trail, a);
                const int segs = 5;
                Vector3 prev = head;
                float prevI = I, prevW = wW;
                for (int j = 1; j <= segs; j++)
                {
                    float aj = a - tTrail * j / segs;
                    Vector3 pj = StarPos(s, aj);
                    float fj = 1f - (float)j / segs;
                    float Ij = I * fj * fj * 0.85f;
                    float wj = wW * (0.45f + 0.55f * fj);
                    if ((pj - prev).sqrMagnitude > 1e-9f) Ribbon(prev, pj, prevW, wj, prevI, Ij, c);
                    prev = pj; prevI = Ij; prevW = wj;
                }
                if ((s.flags & FNoHead) == 0) Sprite(add, head, wW * 3.0f, I * 0.8f, 1f, c);
            }
        }

        void DrawArcs()
        {
            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                var r = arcs[i];
                float t = Now - r.birth;
                float s = Mathf.Clamp01(t / r.dur);
                float fade = t > r.dur ? 1f - (t - r.dur) / 0.5f : 1f;
                if (fade <= 0f) { arcs.RemoveAt(i); continue; }
                if (!r.arrived && s >= 1f)
                {
                    r.arrived = true;
                    SpawnSparkle(r.b, r.cb, 16);
                }
                float s0 = Mathf.Max(0f, s - 0.55f);
                const int segs = 14;
                Vector3 prev = Bez(r, s);
                float wHead = PixelsToWorld(3.2f, prev);
                for (int j = 1; j <= segs; j++)
                {
                    float sj = Mathf.Lerp(s, s0, (float)j / segs);
                    Vector3 pj = Bez(r, sj);
                    float f0 = 1f - (float)(j - 1) / segs, f1 = 1f - (float)j / segs;
                    var c = Color32.Lerp(r.ca, r.cb, sj);
                    Ribbon(prev, pj, wHead * (0.35f + 0.65f * f0), wHead * (0.35f + 0.65f * f1), 3.2f * f0 * f0 * fade, 3.2f * f1 * f1 * fade, c);
                    prev = pj;
                }
                if (s < 1f) Sprite(add, Bez(r, s), wHead * 3.2f, 3.5f * fade, 1f, r.cb);
            }
        }

        static Vector3 Bez(Arc r, float s)
        {
            float o = 1f - s;
            return o * o * r.a + 2f * o * s * r.ctrl + s * s * r.b;
        }

        public void SpawnWickSpark(Vector3 at)
        {
            AddStar(new Star
            {
                p0 = at, v0 = new Vector3(Rand() - 0.5f, 0.6f + Rand() * 0.6f, Rand() - 0.5f) * 0.7f, vt = new Vector3(0, -1.5f, 0), k = 2.5f,
                birth = Now, life = 0.2f + Rand() * 0.25f, trail = 0.04f, w = 1.1f, inten = 2.2f,
                c0 = Lin(new Color(1f, 0.75f, 0.35f)), c1 = Lin(new Color(1f, 0.35f, 0.1f)), flags = FNoHead, seed = Rand() * 100f,
            });
        }

        /// <summary>등에 불이 붙는 작은 톡.</summary>
        public void SpawnConnectPop(Vector3 at)
        {
            var c = Lin(new Color(1f, 0.75f, 0.4f));
            for (int i = 0; i < 10; i++)
            {
                AddStar(new Star
                {
                    p0 = at, v0 = Random.onUnitSphere * (0.5f + Rand() * 0.6f), vt = new Vector3(0, -1.2f, 0), k = 3f,
                    birth = Now, life = 0.3f + Rand() * 0.3f, trail = 0.05f, w = 1.3f, inten = 2.5f, c0 = c, c1 = c, flags = FTwinkle | FNoHead, seed = Rand() * 100f,
                });
            }
            glows.Add(new Glow { kind = 0, pos = at, birth = Now, life = 0.25f, size0 = 0.15f, size1 = 0.4f, inten = 2f, c = c });
        }

        void SpawnSparkle(Vector3 at, Color32 c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                AddStar(new Star
                {
                    p0 = at, v0 = Random.onUnitSphere * (2.5f + Rand() * 3f), vt = new Vector3(Wind.x, -1.5f, 0), k = 2.6f,
                    birth = Now, life = 0.5f + Rand() * 0.4f, trail = 0.1f, w = 1.6f, inten = 3f, c0 = c, c1 = c, flags = FTwinkle, seed = Rand() * 100f,
                });
            }
            glows.Add(new Glow { kind = 0, pos = at, birth = Now, life = 0.22f, size0 = 0.8f, size1 = 1.6f, inten = 2.5f * FlashScale, c = c });
        }

        void DrawGlows()
        {
            float now = Now;
            for (int i = glows.Count - 1; i >= 0; i--)
            {
                var g = glows[i];
                float a = now - g.birth;
                if (a > g.life) { glows.RemoveAt(i); continue; }
                if (a < 0) continue;
                float u = a / g.life;
                switch (g.kind)
                {
                    case 0:
                    {
                        float f = 1f - u;
                        Sprite(add, g.pos, Mathf.Lerp(g.size0, g.size1, u), g.inten * f * f, 1f, g.c);
                        break;
                    }
                    case 1:
                    {
                        float f = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.6f + 0.15f));
                        Sprite(add, g.pos, Mathf.Lerp(g.size0, g.size1, u), g.inten * Mathf.Max(0, f), 1f, g.c);
                        break;
                    }
                    case 2:
                    {
                        float pulse = 0.7f + 0.3f * Mathf.Sin(a * 10f + g.seed);
                        float endFade = u > 0.85f ? (1f - u) / 0.15f : 1f;
                        float inFade = Mathf.Clamp01(a / 0.12f);
                        float sz = Mathf.Max(g.size0, PixelsToWorld(7f, g.pos));
                        Sprite(add, g.pos, sz, g.inten * pulse * endFade * inFade, 1f, g.c);
                        break;
                    }
                    case 3:
                    {
                        float endFade = u > 0.9f ? (1f - u) / 0.1f : 1f;
                        float inFade = Mathf.Clamp01(a / 0.2f);
                        float r = Mathf.Lerp(g.size0, g.size1, u);
                        float th = Mathf.Clamp(PixelsToWorld(1.6f, g.pos) / Mathf.Max(r, 0.01f), 0.01f, 0.4f);
                        Sprite(add, g.pos, r, g.inten * endFade * inFade, 2f + th, g.c);
                        break;
                    }
                    case 4:
                    {
                        float t = now + g.seed;
                        var p = g.pos + new Vector3(Mathf.Sin(t * 0.31f) * 1.2f + Mathf.Sin(t * 0.73f) * 0.4f, Mathf.Sin(t * 0.47f) * 0.35f, Mathf.Cos(t * 0.27f) * 0.8f);
                        float b = Mathf.Max(0f, Mathf.Sin(t * 1.1f + g.seed));
                        b = b * b * b;
                        if (b > 0.01f)
                        {
                            Sprite(add, p, Mathf.Max(g.size0, PixelsToWorld(4f, p)), g.inten * b, 1f, g.c);
                            if (b > 0.3f) FrameLights.Add(new LightSrc { pos = p, col = new Color(0.6f, 0.9f, 0.3f) * (0.05f * b), range = 1.2f, reflRadius = 0.2f, reflect = false });
                        }
                        break;
                    }
                }
            }
            foreach (var r in immRings)
            {
                float th = Mathf.Clamp(PixelsToWorld(1.4f, r.pos) / Mathf.Max(r.radius, 0.01f) * r.thick, 0.01f, 0.4f);
                Sprite(add, r.pos, r.radius, r.inten, 2f + th, r.c);
            }
            foreach (var g in immGlows)
            {
                Sprite(add, g.pos, Mathf.Max(g.minWorld, PixelsToWorld(g.sizePx, g.pos)), g.inten, 1f, g.c);
            }
        }

        void DrawPuffs()
        {
            float now = Now;
            var baseCol = new Color(0.13f, 0.14f, 0.22f);
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                float a = now - p.birth;
                if (a > p.life) { puffs.RemoveAt(i); continue; }
                if (a < 0) continue;
                if (smoke.Full) break;
                float u = a / p.life;
                float alpha = p.alpha * Mathf.Clamp01(a / 0.6f) * (1f - u) * (1f - u);
                var col = Color.Lerp(p.tint, baseCol, Mathf.Clamp01(a / 1.4f));
                Vector3 pos = p.pos + p.vel * a + Wind * (a * 0.6f);
                float size = Mathf.Lerp(p.size0, p.size1, 1f - (1f - u) * (1f - u));
                Sprite(smoke, pos, size, alpha, p.seed, Lin(col));
            }
        }

        void GatherLights()
        {
            float now = Now;
            for (int i = flashLights.Count - 1; i >= 0; i--)
            {
                var f = flashLights[i];
                float a = now - f.birth;
                float k = f.peak * ((1f - f.slow) * Mathf.Exp(-a * f.decay) + f.slow * Mathf.Exp(-a * 0.9f));
                if (a > 0.05f && k < 0.01f) { flashLights.RemoveAt(i); continue; }
                FrameLights.Add(new LightSrc { pos = f.pos, col = f.col * (k * Brightness), range = f.range, reflRadius = f.range * 0.09f, reflect = f.range > 20f });
            }
        }

        // ---------- 정점 기록 ----------
        void Ribbon(Vector3 a, Vector3 b, float wa, float wb, float ia, float ib, Color32 c)
        {
            if (add.Quads >= add.Capacity) return;
            ia *= Brightness;
            ib *= Brightness;
            Vector3 d = b - a;
            Vector3 view = a - camPos;
            Vector3 side = Vector3.Cross(d, view);
            float m = side.magnitude;
            side = m < 1e-7f ? camUp : side * (1f / m);
            int q = add.Quads++ * 4;
            var v = add.V;
            v[q].pos = a - side * wa; v[q].col = c; v[q].uv = new Vector4(0, -1, ia, 0);
            v[q + 1].pos = a + side * wa; v[q + 1].col = c; v[q + 1].uv = new Vector4(0, 1, ia, 0);
            v[q + 2].pos = b + side * wb; v[q + 2].col = c; v[q + 2].uv = new Vector4(1, 1, ib, 0);
            v[q + 3].pos = b - side * wb; v[q + 3].col = c; v[q + 3].uv = new Vector4(1, -1, ib, 0);
        }

        void Sprite(QuadBatch qb, Vector3 c, float size, float inten, float shape, Color32 col)
        {
            if (shape < 2f) inten *= Brightness;
            if (qb.Quads >= qb.Capacity || inten <= 0.0001f) return;
            Vector3 r = camRight * size, u = camUp * size;
            int q = qb.Quads++ * 4;
            var v = qb.V;
            v[q].pos = c - r - u; v[q].col = col; v[q].uv = new Vector4(-1, -1, inten, shape);
            v[q + 1].pos = c - r + u; v[q + 1].col = col; v[q + 1].uv = new Vector4(-1, 1, inten, shape);
            v[q + 2].pos = c + r + u; v[q + 2].col = col; v[q + 2].uv = new Vector4(1, 1, inten, shape);
            v[q + 3].pos = c + r - u; v[q + 3].col = col; v[q + 3].uv = new Vector4(1, -1, inten, shape);
        }

        public int ActiveStars => starCount;
        public int QuadsDrawn => add.Quads;
    }
}
