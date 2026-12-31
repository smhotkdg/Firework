using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 여름밤 강변을 실제 입체로 만든다 (§2, §10.1).
    /// Y 위, +Z 강 건너, 1단위 ≈ 1m, 부두 중앙이 원점.
    /// </summary>
    public sealed class WorldBuilder
    {
        public Transform Root;
        public SpringBank Spring;
        public Stall FirstStall;
        readonly Stall[] market = new Stall[3];
        SceneLighting.StaticLight bargeLight;
        GameObject barge;

        public void SyncGuests(int guests)
        {
            if(Spring && !Spring.MarketOpen)return;
            if (guests >= 5 && !FirstStall.IsLit) FirstStall.LightUp();
            for (int i = 0; i < market.Length; i++)
                if (guests >= (i == 0 ? 10 : 25) && !market[i].IsLit) market[i].LightUp();
            barge.SetActive(guests >= 25);
            bargeLight.intensity = guests >= 25 ? 1.3f : 0f;
        }

        void BuildBarge()
        {
            var mesh = new MeshBuilder();
            var wood = Mats.Hex("#87442B");
            mesh.Box(Vector3.up * 0.23f, new Vector3(5.6f,0.44f,1.55f), wood);
            mesh.Box(Vector3.up * 0.5f, new Vector3(6.2f,0.14f,1.72f), Mats.Hex("#D78742"));
            foreach (float x in new[] {-2.25f, 2.25f})
                mesh.Box(new Vector3(x,1.38f,0), new Vector3(0.11f,1.72f,0.11f), wood);
            mesh.Box(new Vector3(0,2.2f,0), new Vector3(5.3f,0.12f,0.12f), wood);
            mesh.Emit = 1f;
            for (int i = -3; i <= 3; i++)
                mesh.Sphere(new Vector3(i * 0.62f,1.86f,0), new Vector3(0.2f,0.29f,0.2f), 10,
                    Mats.Hex(i % 2 == 0 ? "#FFA94C" : "#FF5941"));
            barge = mesh.Build("Lantern boat", Root, Mats.NewProp(2.1f, 0.8f, 0.7f));
            barge.transform.position = new Vector3(12f,0,29f);
            barge.transform.rotation = Quaternion.Euler(0,-14,0);
            barge.SetActive(false);
            bargeLight = new SceneLighting.StaticLight { pos = barge.transform.position + Vector3.up * 1.86f,
                col = Mats.Hex("#FF973E"), intensity = 0, reflRadius = 2.1f, reflStretch = 12f, flicker = 0.08f };
            Lighting.ReflectOnly.Insert(0, bargeLight);
        }
        public SceneLighting Lighting;

        readonly System.Random rng = new System.Random(20260724);

        static readonly Color Wood = Mats.Hex("#733F2C");
        static readonly Color WoodDark = Mats.Hex("#4A281D");
        static readonly Color Land = Mats.Hex("#18222A");
        static readonly Color FarLand = Mats.Hex("#121A2E");
        static readonly Color Lantern = Mats.Hex("#FFAE56");

        public float FarBankHeight(float x, float z)
        {
            float hill = 11.5f * Mathf.Exp(-Mathf.Pow((x - 60f) / 32f, 2f)) * Mathf.Clamp01((z - 84f) / 10f);
            float rise = Mathf.Clamp01((z - 86f) / 50f) * 6f;
            float noise = (Mathf.PerlinNoise(x * 0.04f + 3.1f, z * 0.05f) - 0.5f) * 3f * Mathf.Clamp01((z - 86f) / 8f);
            return 0.5f + hill + rise + noise;
        }

        public void Build(Transform parent, SceneLighting lighting)
        {
            Lighting = lighting;
            Root = new GameObject("World").transform;
            Root.SetParent(parent, false);
            BuildSky();
            BuildWater();
            BuildMountains();
            BuildFarBank();
            BuildBridge();
            BuildLeftBank();
            BuildDock();
            BuildReeds();
            if(!FestivalSave.Lake){Spring=Root.gameObject.AddComponent<SpringBank>();Spring.Plant(Camera.main);}
        }

        Material springSky;
        int tone;
        public void Tone(int value)
        {
            if(film||tone==value||!springSky)return;
            tone=value;
            springSky.SetColor("_SkyZenith",Mats.Hex(value==0?"#101735":value==1?"#663963":"#365678"));
            springSky.SetColor("_SkyHorizon",Mats.Hex(value==0?"#7A5684":value==1?"#DB8468":"#CCACC2"));
        }
        bool film;
        public void Film(bool on)
        {
            if(film==on || !springSky)return;
            film=on;
            springSky.SetColor("_SkyZenith",Mats.Hex(on?"#161616":"#101735"));
            springSky.SetColor("_SkyLow",Mats.Hex(on?"#323232":"#2B2F62"));
            springSky.SetColor("_SkyHorizon",Mats.Hex(on?"#666666":"#7A5684"));
        }
        public void Tint(ShellType shell)
        {
            if(springSky && !film)springSky.SetColor("_SkyHorizon",Color.Lerp(Mats.Hex("#7A5684"),ShellDefs.MainColor(shell),.14f));
        }
        void BuildSky()
        {
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, Vector3.one * 1000f, 48, Color.white);
            var mat = springSky = new Material(Shader.Find("FW/Sky"));
            // SetColor 는 선형 색공간에서 자동으로 변환하므로 sRGB 값을 그대로 넘긴다
            mat.SetColor("_SkyZenith", Mats.Hex("#101735"));
            mat.SetColor("_SkyHorizon", Mats.Hex("#7A5684"));
            mat.SetColor("_SkyLow", Mats.Hex("#2B2F62"));
            var go = mb.Build("Sky", Root, mat);
            go.transform.position = new Vector3(0, 1.55f, -4.8f);
        }

        void BuildWater()
        {
            var mb = new MeshBuilder();
            mb.Quad(new Vector3(-700, 0, -6), new Vector3(-700, 0, 320), new Vector3(700, 0, 320), new Vector3(700, 0, -6), Color.white);
            var mat = new Material(Shader.Find("FW/Water"));
            mat.SetColor("_WaterDeep", Mats.Hex("#141B3C"));
            mat.SetColor("_WaterFar", Mats.Hex("#59497E"));
            mat.SetColor("_WaterSky", Mats.Hex("#59497E"));
            mb.Build("River", Root, mat);
        }

        void Ridge(MeshBuilder mb, float z, float minH, float maxH, float freq, float seed, Color top, Color bottom)
        {
            float step = 4f;
            for (float x = -520f; x < 520f; x += step)
            {
                float h0 = RidgeH(x, minH, maxH, freq, seed), h1 = RidgeH(x + step, minH, maxH, freq, seed);
                float z0 = z + Mathf.Sin(x * 0.01f + seed) * 12f, z1 = z + Mathf.Sin((x + step) * 0.01f + seed) * 12f;
                Vector3 a = new Vector3(x, -4, z0), b = new Vector3(x, h0, z0 - 6f), c = new Vector3(x + step, h1, z1 - 6f), d = new Vector3(x + step, -4, z1);
                var nn = Vector3.Cross(b - a, d - a).normalized;
                // 꼭대기는 달빛에 조금 밝고 아래는 안개에 묻힌다
                mb.Quad(a, b, c, d, Color.Lerp(bottom, top, 0.5f));
                // 꼭대기 테두리 한 줄
                mb.Quad(b, b + new Vector3(0, 0.4f, 1.5f), c + new Vector3(0, 0.4f, 1.5f), c, top);
            }
        }

        static float RidgeH(float x, float minH, float maxH, float freq, float seed)
        {
            float n = Mathf.PerlinNoise(x * freq + seed, seed * 0.37f) * 0.65f
                    + Mathf.PerlinNoise(x * freq * 2.7f + seed * 3f, 1.3f) * 0.25f
                    + Mathf.PerlinNoise(x * freq * 7f, seed) * 0.1f;
            return Mathf.Lerp(minH, maxH, n);
        }

        void BuildMountains()
        {
            var far = new MeshBuilder();
            Ridge(far, 250f, 14f, 44f, 0.006f, 11.3f, Mats.Hex("#40406F"), Mats.Hex("#40406F"));
            far.Build("Mountains Far", Root, Mats.NewProp(0, 0.35f, 0.3f));

            var near = new MeshBuilder();
            Ridge(near, 175f, 6f, 24f, 0.009f, 4.7f, Mats.Hex("#2B2D57"), Mats.Hex("#2B2D57"));
            near.Build("Mountains Near", Root, Mats.NewProp(0, 0.3f, 0.5f));
        }

        void BuildFarBank()
        {
            var mb = new MeshBuilder();
            float x0 = -320f, x1 = 320f, z0 = 85f, z1 = 170f, step = 5f;
            for (float x = x0; x < x1; x += step)
            {
                for (float z = z0; z < z1; z += step)
                {
                    Vector3 a = new Vector3(x, FarBankHeight(x, z), z), b = new Vector3(x, FarBankHeight(x, z + step), z + step);
                    Vector3 c = new Vector3(x + step, FarBankHeight(x + step, z + step), z + step), d = new Vector3(x + step, FarBankHeight(x + step, z), z);
                    mb.Quad(a, b, c, d, Mats.Vary(FarLand, 0.08f, rng));
                }
                // 물가 둑
                mb.Quad(new Vector3(x, -0.5f, z0 - 0.5f), new Vector3(x, FarBankHeight(x, z0), z0), new Vector3(x + step, FarBankHeight(x + step, z0), z0), new Vector3(x + step, -0.5f, z0 - 0.5f), Mats.Hex("#1A2036"));
            }
            mb.Build("Far Bank", Root, Mats.NewProp(0, 0.6f, 0.8f));

            // 강 건너 마을
            var houses = new MeshBuilder();
            var windows = new MeshBuilder();
            windows.Emit = 1f;
            Color[] walls = { Mats.Hex("#2B2E4A"), Mats.Hex("#33304A"), Mats.Hex("#283246") };
            Color[] roofs = { Mats.Hex("#3A2430"), Mats.Hex("#1F2A40"), Mats.Hex("#402A28") };
            var winCol = Mats.Hex("#FFB565");
            for (int i = 0; i < 26; i++)
            {
                float x = 8f + i * 2.6f + (float)rng.NextDouble() * 2f;
                if (x > 56f && x < 66f) continue; // 등대 자리
                float z = 88f + (float)rng.NextDouble() * 10f;
                float y = FarBankHeight(x, z) - 0.2f;
                float w = 2.6f + (float)rng.NextDouble() * 2f, h = 2.2f + (float)rng.NextDouble() * 1.8f, d = 2.6f + (float)rng.NextDouble() * 1.5f;
                var wall = walls[i % walls.Length];
                houses.Box(new Vector3(x, y + h * 0.5f, z), new Vector3(w, h, d), wall);
                houses.Roof(new Vector3(x, y + h, z), w, d, 1.1f + (float)rng.NextDouble() * 0.6f, 0.25f, roofs[i % roofs.Length]);
                int nw = 1 + rng.Next(3);
                for (int k = 0; k < nw; k++)
                {
                    if (rng.NextDouble() < 0.35) continue;
                    float wx = x - w * 0.3f + k * (w * 0.6f / Mathf.Max(1, nw - 1));
                    windows.Box(new Vector3(wx, y + h * 0.45f, z - d * 0.5f - 0.02f), new Vector3(0.45f, 0.55f, 0.05f), winCol);
                    if (k == 0 && i % 4 == 0)
                        Lighting.ReflectOnly.Add(new SceneLighting.StaticLight { pos = new Vector3(wx, y + h * 0.45f, z - d * 0.5f), col = winCol, intensity = 0.35f, reflRadius = 0.5f, reflStretch = 14f, seed = i });
                }
            }
            // 왼쪽 먼 마을의 작은 불빛
            for (int i = 0; i < 14; i++)
            {
                float x = -150f + i * 9f + (float)rng.NextDouble() * 5f;
                float z = 95f + (float)rng.NextDouble() * 20f;
                float y = FarBankHeight(x, z);
                houses.Box(new Vector3(x, y + 1.2f, z), new Vector3(3f, 2.4f, 3f), walls[i % 3]);
                houses.Roof(new Vector3(x, y + 2.4f, z), 3f, 3f, 1.2f, 0.2f, roofs[i % 3]);
                if (rng.NextDouble() < 0.6) windows.Box(new Vector3(x, y + 1.2f, z - 1.53f), new Vector3(0.5f, 0.6f, 0.05f), winCol);
            }
            houses.Build("Village", Root, Mats.NewProp(0, 0.75f, 0.8f));
            windows.Build("Village Windows", Root, Mats.NewProp(1.1f, 0.25f, 0f));

            // 등대 (화면 가로 88%, 세로 57% 부근)
            var lh = new MeshBuilder();
            float lx = 61f, lz = 92f;
            float ly = FarBankHeight(lx, lz) - 0.3f;
            lh.Cylinder(new Vector3(lx, ly, lz), new Vector3(lx, ly + 4.2f, lz), 1.05f, 0.75f, 14, Mats.Hex("#D8D2C8"));
            lh.Cylinder(new Vector3(lx, ly + 1.4f, lz), new Vector3(lx, ly + 2.4f, lz), 0.97f, 0.88f, 14, Mats.Hex("#A8383A"), false);
            lh.Cylinder(new Vector3(lx, ly + 4.2f, lz), new Vector3(lx, ly + 4.45f, lz), 1.0f, 1.0f, 14, Mats.Hex("#2B2B38"));
            lh.Cylinder(new Vector3(lx, ly + 5.3f, lz), new Vector3(lx, ly + 6.2f, lz), 0.85f, 0.05f, 14, Mats.Hex("#5A2A2E"));
            lh.Box(new Vector3(lx + 3f, ly + 0.9f, lz + 1f), new Vector3(3f, 1.8f, 2.4f), Mats.Hex("#2E3048"));
            lh.Roof(new Vector3(lx + 3f, ly + 1.8f, lz + 1f), 3f, 2.4f, 1f, 0.2f, Mats.Hex("#3A2430"));
            lh.Build("Lighthouse", Root, Mats.NewProp(0, 0.6f, 0.8f));
            var lamp = new MeshBuilder { Emit = 1f };
            lamp.Cylinder(new Vector3(lx, ly + 4.45f, lz), new Vector3(lx, ly + 5.3f, lz), 0.6f, 0.6f, 12, Mats.Hex("#FFE2A0"));
            lamp.Build("Lighthouse Lamp", Root, Mats.NewProp(1.6f, 0.15f, 0f));
            var lampPos = new Vector3(lx, ly + 4.9f, lz - 0.7f);
            Lighting.ReflectOnly.Add(new SceneLighting.StaticLight { pos = lampPos, col = Mats.Hex("#FFE2A0"), intensity = 0.9f, reflRadius = 0.9f, reflStretch = 10f, flicker = 0.02f });
            var beacon = Root.gameObject.AddComponent<Beacon>();
            beacon.Pos = lampPos;
        }

        void BuildBridge()
        {
            var mb = new MeshBuilder();
            var col = Mats.Hex("#1C1E36");
            float z = 78f, y = 3.4f;
            mb.Box(new Vector3(-46f, y, z), new Vector3(52f, 0.6f, 3f), col);
            mb.Box(new Vector3(-46f, y + 0.75f, z - 1.4f), new Vector3(52f, 0.12f, 0.12f), col);
            for (int i = 0; i <= 13; i++)
                mb.Box(new Vector3(-72f + i * 4f, y + 0.45f, z - 1.4f), new Vector3(0.12f, 0.6f, 0.12f), col);
            for (int i = 0; i < 6; i++)
            {
                float px = -70f + i * 9.5f;
                mb.Box(new Vector3(px, y * 0.5f - 0.6f, z), new Vector3(1.1f, y + 1.2f, 2.6f), col);
                // 아치 느낌의 받침
                mb.Box(new Vector3(px + 2.2f, y - 0.6f, z), new Vector3(3.4f, 0.5f, 2.6f), Quaternion.Euler(0, 0, 18f), col);
                mb.Box(new Vector3(px - 2.2f, y - 0.6f, z), new Vector3(3.4f, 0.5f, 2.6f), Quaternion.Euler(0, 0, -18f), col);
            }
            mb.Build("Bridge", Root, Mats.NewProp(0, 0.65f, 0.6f));
        }

        static float LeftShoreX(float z)
        {
            // 강이 왼쪽으로 휘며 넓어진다
            if (z < 8f) return -8.9f;
            if (z < 18f) return Mathf.Lerp(-8.9f, -10.2f, (z - 8f) / 10f);
            if (z < 34f) return Mathf.Lerp(-10.2f, -15f, (z - 18f) / 16f);
            if (z < 60f) return Mathf.Lerp(-15f, -32f, (z - 34f) / 26f);
            return Mathf.Lerp(-32f, -70f, Mathf.Clamp01((z - 60f) / 20f));
        }

        void BuildLeftBank()
        {
            var mb = new MeshBuilder();
            var stone = Mats.Hex("#2A2A3A");
            for (float z = -6f; z < 80f; z += 2f)
            {
                float xa = LeftShoreX(z), xb = LeftShoreX(z + 2f);
                mb.Quad(new Vector3(-220f, 0.32f, z), new Vector3(-220f, 0.32f, z + 2f), new Vector3(xb, 0.32f, z + 2f), new Vector3(xa, 0.32f, z), Mats.Vary(Land, 0.06f, rng));
                // 돌 둑
                mb.Quad(new Vector3(xa, 0.32f, z), new Vector3(xb, 0.32f, z + 2f), new Vector3(xb + 0.3f, -0.4f, z + 2f), new Vector3(xa + 0.3f, -0.4f, z), Mats.Vary(stone, 0.12f, rng));
            }
            // 둑 위 풀과 덤불
            for (int i = 0; i < 160; i++)
            {
                float z = (float)rng.NextDouble() * 40f;
                float x = LeftShoreX(z) - 0.2f - (float)rng.NextDouble() * 5f;
                mb.Blade(new Vector3(x, 0.32f, z), 0.25f + (float)rng.NextDouble() * 0.45f, 0.07f, new Vector3(0.05f, 0, 0), Mats.Hex("#14211F"), Mats.Hex("#26392E"));
            }
            for (int i = 0; i < 6; i++)
            {
                float z = 4f + i * 7f;
                float x = LeftShoreX(z) - 3f - (float)rng.NextDouble() * 3f;
                mb.Sphere(new Vector3(x, 0.8f, z), new Vector3(1.4f, 1.1f, 1.2f), 10, Mats.Hex("#132022"));
            }
            mb.Build("Left Bank", Root, Mats.Prop);

            // 첫 좌판 (어둡게 시작, 환호 1,200에서 등 네 개가 켜진다)
            var stallGo = new GameObject("Stall 01");
            stallGo.transform.SetParent(Root, false);
            stallGo.transform.position = new Vector3(-11.4f, 0.32f, 13.2f);
            stallGo.transform.rotation = Quaternion.Euler(0, -55f, 0);
            FirstStall = stallGo.AddComponent<Stall>();
            FirstStall.Build(Lighting, true);

            // 더 먼 야시장 자리 (아직 불이 꺼져 있다)
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Stall Dark " + i);
                g.transform.SetParent(Root, false);
                float z = 22f + i * 7.5f;
                g.transform.position = new Vector3(LeftShoreX(z) - 2.6f, 0.32f, z);
                g.transform.rotation = Quaternion.Euler(0, -68f, 0);
                market[i] = g.AddComponent<Stall>();
                market[i].Build(Lighting, true);
            }
            BuildBarge();
        }

        void BuildDock()
        {
            var deck = new MeshBuilder();
            float zFront = 6.6f;
            // 부두 판자: 손때 묻은 나무, 판마다 색과 높이가 조금씩 다르다
            deck.Box(new Vector3(0, 0.16f, 2.3f), new Vector3(17.2f, 0.3f, 8.8f), WoodDark);
            TimberPier.Build(Root);
            // 앞 가장자리 보와 말뚝
            deck.Box(new Vector3(0, 0.28f, zFront + 0.06f), new Vector3(17.4f, 0.2f, 0.16f), Mats.Vary(WoodDark, 0.05f, rng));
            for (int i = 0; i < 9; i++)
            {
                float x = -8.4f + i * 2.1f;
                deck.Cylinder(new Vector3(x, -1.2f, zFront + 0.12f), new Vector3(x, 0.5f, zFront + 0.12f), 0.12f, 0.11f, 8, Mats.Vary(WoodDark, 0.1f, rng));
            }
            // 측면 난간
            foreach (float sx in new[] { -8.5f, 8.5f })
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -1.5f + i * 2f;
                    deck.Box(new Vector3(sx, 0.75f, z), new Vector3(0.12f, 0.8f, 0.12f), Mats.Vary(Wood, 0.1f, rng));
                }
                deck.Box(new Vector3(sx, 1.1f, 2.5f), new Vector3(0.1f, 0.08f, 8.4f), Mats.Vary(Wood, 0.1f, rng));
            }
            // 상자와 밧줄 더미
            deck.Box(new Vector3(-7.2f, 0.62f, 0.4f), new Vector3(0.9f, 0.6f, 0.7f), Quaternion.Euler(0, 12f, 0), Mats.Vary(Wood, 0.1f, rng));
            deck.Box(new Vector3(-7.4f, 1.05f, 0.5f), new Vector3(0.6f, 0.3f, 0.5f), Quaternion.Euler(0, -8f, 0), Mats.Vary(Wood, 0.1f, rng));
            deck.Cylinder(new Vector3(7.0f, 0.36f, 1.0f), new Vector3(7.0f, 0.55f, 1.0f), 0.42f, 0.38f, 12, Mats.Hex("#6B5A44"));
            deck.Build("Dock", Root, Mats.Prop);

            // 부두 양끝 등롱 기둥
            foreach (float sx in new[] { -6.4f, 6.4f })
            {
                var post = new MeshBuilder();
                post.Cylinder(new Vector3(sx, 0.35f, zFront - 0.15f), new Vector3(sx, 1.7f, zFront - 0.15f), 0.07f, 0.06f, 8, WoodDark);
                post.Box(new Vector3(sx + 0.18f * Mathf.Sign(-sx), 1.66f, zFront - 0.15f), new Vector3(0.42f, 0.05f, 0.05f), WoodDark);
                post.Build("Lantern Post", Root, Mats.Prop);
                var lgo = new GameObject("Post Lantern");
                lgo.transform.SetParent(Root, false);
                lgo.transform.position = new Vector3(sx + 0.36f * Mathf.Sign(-sx), 1.64f, zFront - 0.15f);
                var hl = lgo.AddComponent<HangingLantern>();
                hl.Build(Lighting, 1.25f, 3.6f, 0.2f);
            }
        }

        void BuildReeds()
        {
            var mb = new MeshBuilder();
            void Clump(Vector3 c, int n, float h)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = c + new Vector3(((float)rng.NextDouble() - 0.5f) * 1.6f, 0, ((float)rng.NextDouble() - 0.5f) * 1.2f);
                    float hh = h * (0.6f + (float)rng.NextDouble() * 0.6f);
                    mb.Blade(p, hh, 0.05f, new Vector3(((float)rng.NextDouble() - 0.3f) * 0.25f, 0, 0), Mats.Hex("#101C1C"), Mats.Hex("#2A3A30"));
                }
            }
            Clump(new Vector3(9.6f, -0.1f, 5.0f), 40, 1.3f);
            Clump(new Vector3(10.8f, -0.1f, 7.5f), 30, 1.1f);
            Clump(new Vector3(-9.8f, 0.1f, 6.5f), 34, 1.2f);
            Clump(new Vector3(-10.6f, 0.1f, 9.5f), 26, 1.0f);
            mb.Sphere(new Vector3(10.2f, -0.2f, 6.0f), new Vector3(0.8f, 0.4f, 0.6f), 8, Mats.Hex("#22252F"));
            mb.Build("Reeds", Root, Mats.Prop);
        }
    }

    /// <summary>등대 불빛. 불꽃이 없는 순간에도 천천히 숨 쉰다.</summary>
    public sealed class Beacon : MonoBehaviour
    {
        public Vector3 Pos;

        void Update()
        {
            var fr = FireworkRenderer.I;
            if (fr == null) return;
            float t = Time.time;
            float sweep = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.9f)), 6f);
            fr.DrawGlowNow(Pos, 26f, 0f, new Color(1f, 0.88f, 0.6f), 0.55f + sweep * 1.4f);
            fr.DrawGlowNow(Pos, 6f, 0f, new Color(1f, 0.95f, 0.8f), 1.6f);
        }
    }
}
