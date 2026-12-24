using System.Collections.Generic;
using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 자동 발사대 한 대: 작은 나무 상자와 포신. 뗏목 위에 올라간 것은 물 위 등불을 함께 켠다.
    /// 구매하면 튀어 오르듯 나타나고, 쏠 때마다 포신이 눌렸다 돌아온다.
    /// </summary>
    public sealed class AutoLauncher : MonoBehaviour
    {
        Transform tube;
        float recoil;
        float appear;
        float scale;
        bool raft;
        Vector3 lanternLocal;
        Color lanternCol;
        float seed;

        public Vector3 Mouth => tube.TransformPoint(new Vector3(0, 0.5f, 0));
        public Vector3 MouthDir => tube.up;

        public void Build(float s, bool onRaft, int idx, Vector3 aimAt)
        {
            scale = s;
            raft = onRaft;
            seed = idx * 1.37f;
            var r = new System.Random(1000 + idx);
            var wood = Mats.Vary(Mats.Hex("#6E3C2A"), 0.1f, r);
            var dark = Mats.Hex("#3E2219");
            var brass = Mats.Hex("#C9A050");
            string[] bands = { "#2F62B0", "#B0413A", "#2F9A86", "#C98A2F" };
            var band = Mats.Hex(bands[idx % bands.Length]);

            var mb = new MeshBuilder();
            if (onRaft)
            {
                // 물 위의 작은 뗏목: 통나무 다섯 개
                for (int i = 0; i < 5; i++)
                    mb.Cylinder(new Vector3(-0.6f, 0.02f, -0.48f + i * 0.24f), new Vector3(0.6f, 0.02f, -0.48f + i * 0.24f), 0.11f, 0.11f, 7, Mats.Vary(Mats.Hex("#4A2C20"), 0.12f, r));
                mb.Box(new Vector3(0.48f, 0.42f, 0.38f), new Vector3(0.04f, 0.8f, 0.04f), dark);
                lanternLocal = new Vector3(0.48f, 0.84f, 0.38f);
            }
            float y0 = onRaft ? 0.12f : 0f;
            mb.Box(new Vector3(0, y0 + 0.17f, 0), new Vector3(0.52f, 0.34f, 0.44f), wood);
            mb.Box(new Vector3(0, y0 + 0.35f, 0), new Vector3(0.56f, 0.03f, 0.48f), dark);
            mb.Box(new Vector3(0, y0 + 0.17f, -0.222f), new Vector3(0.44f, 0.06f, 0.01f), band);
            mb.Build("Auto Base", transform, Mats.Prop);

            var pivot = new GameObject("Tube").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0, y0 + 0.36f, 0);
            tube = pivot;
            var tb = new MeshBuilder();
            tb.Cylinder(Vector3.zero, new Vector3(0, 0.5f, 0), 0.1f, 0.092f, 12, Mats.Hex("#2A2C38"));
            tb.Cylinder(new Vector3(0, 0.06f, 0), new Vector3(0, 0.1f, 0), 0.11f, 0.11f, 12, brass);
            tb.Cylinder(new Vector3(0, 0.46f, 0), new Vector3(0, 0.5f, 0), 0.104f, 0.104f, 12, band);
            tb.Build("Tube Mesh", pivot, Mats.Prop);

            // 하늘 중앙을 향해 살짝 기울인다
            Vector3 d = transform.InverseTransformDirection((aimAt - transform.position).normalized);
            pivot.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, d, 0.22f).normalized);

            lanternCol = idx % 2 == 0 ? new Color(1f, 0.62f, 0.3f) : new Color(1f, 0.78f, 0.45f);
            transform.localScale = Vector3.zero;
            appear = 0f;
        }

        /// <summary>즉시 다 자란 상태로 둔다 (저장 복원 등).</summary>
        public void Snap() { appear = 1f; transform.localScale = Vector3.one * scale; }

        public void Fire() { recoil = 1f; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (appear < 1f)
            {
                appear = Mathf.Min(1f, appear + dt / 0.55f);
                // 튀어 오르는 등장: 0 → 1.25 → 1
                float t = appear;
                float k = t < 0.6f ? Mathf.SmoothStep(0f, 1.25f, t / 0.6f) : Mathf.Lerp(1.25f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
                transform.localScale = Vector3.one * scale * k;
            }
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 5f);
            float kick = recoil * recoil;
            tube.localScale = new Vector3(1f + 0.1f * kick, 1f - 0.12f * kick, 1f + 0.1f * kick);

            if (FireworkRenderer.I != null)
            {
                if (raft)
                {
                    float fl = 0.85f + 0.15f * Mathf.Sin(Time.time * 5.3f + seed) * Mathf.Sin(Time.time * 2.1f + seed * 2f);
                    FireworkRenderer.I.DrawGlowNow(transform.TransformPoint(lanternLocal), 10f, 0.12f * scale, lanternCol, 1.3f * fl * appear);
                }
                // 발사 직후 포구의 잔불
                if (kick > 0.05f)
                    FireworkRenderer.I.DrawGlowNow(Mouth, 8f, 0.08f * scale, new Color(1f, 0.6f, 0.25f), kick * 2.2f);
            }
        }
    }

    /// <summary>
    /// 자동 발사대 배치. 부두 끝 → 강 위 뗏목 → 왼쪽 강변 → 건너편 언덕 순으로 채운다.
    /// 카메라 앞 하늘을 가리지 않도록 화면 아래쪽 띠 안에만 둔다.
    /// </summary>
    public sealed class AutoLauncherRack : MonoBehaviour
    {
        struct Slot { public Vector3 pos; public float scale; public bool raft; }

        readonly List<Slot> slots = new List<Slot>();
        readonly List<AutoLauncher> built = new List<AutoLauncher>();
        Vector3 skyCenter;

        public int Built => built.Count;
        public int Capacity => slots.Count;

        public void Init(WorldBuilder world, Vector3 skyCenterWorld)
        {
            skyCenter = skyCenterWorld;
            // 부두 끝 (가까운 쪽부터, 가운데 시야는 비운다)
            foreach (float x in new[] { -2.6f, 2.6f, -4.1f, 4.1f, -7.7f, 7.7f, -5.3f, 5.3f })
                slots.Add(new Slot { pos = new Vector3(x, 0.36f, 6.05f), scale = 0.62f });
            // 강 위 뗏목
            var rafts = new[] { new Vector3(-6.5f, 0f, 15f), new Vector3(7.5f, 0f, 17f), new Vector3(-2.8f, 0f, 22f), new Vector3(11.5f, 0f, 24f),
                                new Vector3(-9.5f, 0f, 29f), new Vector3(3.5f, 0f, 31f), new Vector3(17f, 0f, 35f), new Vector3(-3.5f, 0f, 40f),
                                new Vector3(9f, 0f, 44f), new Vector3(-14f, 0f, 46f), new Vector3(24f, 0f, 50f), new Vector3(1f, 0f, 55f) };
            for (int i = 0; i < rafts.Length; i++)
                slots.Add(new Slot { pos = rafts[i], scale = 0.95f + rafts[i].z * 0.012f, raft = true });
            // 왼쪽 강변
            foreach (var z in new[] { 20f, 27f, 35f, 43f })
            {
                float x = z < 34f ? Mathf.Lerp(-10.2f, -15f, (z - 18f) / 16f) : Mathf.Lerp(-15f, -32f, (z - 34f) / 26f);
                slots.Add(new Slot { pos = new Vector3(x - 1.4f, 0.32f, z), scale = 1.1f + z * 0.015f });
            }
            // 건너편 언덕 (멀리서 쏘아 올리는 불빛)
            for (int i = 0; i < 12; i++)
            {
                float x = -44f + i * 8f + (i % 2) * 2.5f;
                float z = 87f + (i % 3) * 2f;
                slots.Add(new Slot { pos = new Vector3(x, world.FarBankHeight(x, z) - 0.1f, z), scale = 2.4f });
            }
        }

        /// <summary>대수에 맞춰 발사대를 세운다. 새로 생긴 발사대 목록을 돌려준다.</summary>
        public List<AutoLauncher> SetCount(int count, bool animate)
        {
            var added = new List<AutoLauncher>();
            int want = Mathf.Min(count, slots.Count);
            while (built.Count < want)
            {
                int i = built.Count;
                var sl = slots[i];
                var go = new GameObject("Auto Launcher " + i);
                go.transform.SetParent(transform, false);
                go.transform.position = sl.pos;
                Vector3 toCam = new Vector3(-sl.pos.x, 0, -4.8f - sl.pos.z);
                go.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
                var al = go.AddComponent<AutoLauncher>();
                al.Build(sl.scale, sl.raft, i, skyCenter);
                if (!animate) al.Snap();
                built.Add(al);
                added.Add(al);
            }
            return added;
        }

        /// <summary>연출용 발사대 ID(1부터) → 실제 발사대. 자리보다 대수가 많으면 돌려 쓴다.</summary>
        public AutoLauncher Get(int launcherId)
        {
            if (built.Count == 0) return null;
            int i = (launcherId - 1) % built.Count;
            if (i < 0) i += built.Count;
            return built[i];
        }
    }
}
