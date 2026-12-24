using System.Collections.Generic;
using UnityEngine;

namespace Fireworks
{
    /// <summary>바람에 흔들리는 매달린 등롱. 정적 광원 하나를 가진다.</summary>
    public sealed class HangingLantern : MonoBehaviour
    {
        Transform pivot;
        Material mat;
        SceneLighting.StaticLight light;
        float seed;
        public float On = 1f;
        float baseIntensity;

        public void Build(SceneLighting lighting, float intensity, float range, float size)
        {
            seed = Random.value * 10f;
            baseIntensity = intensity;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            var mb = new MeshBuilder();
            mb.Cylinder(new Vector3(0, -size * 0.35f, 0), Vector3.zero, 0.006f, 0.006f, 4, Mats.Hex("#222222"), false);
            mb.Emit = 1f;
            mb.Sphere(new Vector3(0, -size * 0.35f - size * 0.5f, 0), new Vector3(size * 0.42f, size * 0.55f, size * 0.42f), 10, Mats.Hex("#FFAE56"));
            mb.Emit = 0f;
            mb.Cylinder(new Vector3(0, -size * 0.38f, 0), new Vector3(0, -size * 0.3f, 0), size * 0.22f, size * 0.22f, 8, Mats.Hex("#3A2A20"));
            mb.Cylinder(new Vector3(0, -size * 1.42f, 0), new Vector3(0, -size * 1.34f, 0), size * 0.2f, size * 0.2f, 8, Mats.Hex("#3A2A20"));
            mat = Mats.NewProp(1.2f, 1f, 0.6f);
            var go = mb.Build("Lantern", pivot, mat);
            light = new SceneLighting.StaticLight { pos = transform.position + Vector3.down * size, col = Mats.Hex("#FFAE56"), range = range, intensity = intensity, seed = seed, reflRadius = 0.12f, reflStretch = 7f };
            lighting.Statics.Add(light);
        }

        void Update()
        {
            float t = Time.time + seed;
            pivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, 0, Mathf.Sin(t * 0.9f) * 6f + Mathf.Sin(t * 2.3f) * 1.5f);
            float fl = 0.92f + 0.08f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 5.3f);
            mat.SetFloat("_Emit", 1.2f * On * fl + 0.05f);
            light.intensity = baseIntensity * On;
            light.pos = pivot.position + pivot.rotation * Vector3.down * 0.15f;
            if (On > 0.01f && FireworkRenderer.I != null)
                FireworkRenderer.I.DrawGlowNow(light.pos, 18f, 0f, new Color(1f, 0.62f, 0.3f), 0.32f * On * fl);
        }
    }

    /// <summary>야시장 좌판. 첫 좌판은 환호 1,200에서 등 네 개가 차례로 켜진다.</summary>
    public sealed class Stall : MonoBehaviour
    {
        readonly List<Material> lanternMats = new List<Material>();
        readonly List<Transform> lanternPivots = new List<Transform>();
        readonly float[] lit = new float[4];
        readonly float[] litTarget = new float[4];
        SceneLighting.StaticLight light;
        bool hasLanterns;
        float lightTimer = -1f;

        public void Build(SceneLighting lighting, bool withLanterns)
        {
            hasLanterns = withLanterns;
            var r = new System.Random(gameObject.name.GetHashCode());
            var mb = new MeshBuilder();
            var wood = Mats.Hex("#5A3324");
            var dark = Mats.Hex("#3A2219");
            // 기둥
            foreach (var p in new[] { new Vector3(-1.2f, 0, -0.7f), new Vector3(1.2f, 0, -0.7f), new Vector3(-1.2f, 0, 0.7f), new Vector3(1.2f, 0, 0.7f) })
                mb.Box(p + Vector3.up * 1.1f, new Vector3(0.09f, 2.2f, 0.09f), dark);
            // 판매대와 물건
            mb.Box(new Vector3(0, 0.45f, -0.55f), new Vector3(2.5f, 0.9f, 0.5f), wood);
            mb.Box(new Vector3(0, 0.92f, -0.6f), new Vector3(2.6f, 0.05f, 0.62f), Mats.Hex("#6E4430"));
            for (int i = 0; i < 6; i++)
                mb.Box(new Vector3(-1f + i * 0.4f, 1.02f, -0.6f), new Vector3(0.22f, 0.16f + (float)r.NextDouble() * 0.1f, 0.22f), Mats.Hex(i % 2 == 0 ? "#3B4A6A" : "#6A3B45"));
            // 뒷벽
            mb.Box(new Vector3(0, 1.1f, 0.72f), new Vector3(2.4f, 2.0f, 0.05f), Mats.Hex("#2E2433"));
            mb.Build("Stall Body", transform, Mats.Prop);

            // 줄무늬 차양 (바람에 끝이 흔들린다)
            var aw = new MeshBuilder();
            int stripes = 8;
            for (int i = 0; i < stripes; i++)
            {
                float x0 = -1.35f + 2.7f * i / stripes, x1 = -1.35f + 2.7f * (i + 1) / stripes;
                var col = i % 2 == 0 ? Mats.Hex("#B3423A") : Mats.Hex("#E8D9B8");
                aw.Sway = 0f;
                aw.Quad(new Vector3(x0, 2.05f, -0.95f), new Vector3(x0, 2.3f, 0.8f), new Vector3(x1, 2.3f, 0.8f), new Vector3(x1, 2.05f, -0.95f), col);
                aw.Sway = 0.35f;
                aw.Quad(new Vector3(x0, 1.82f, -1.0f), new Vector3(x0, 2.05f, -0.95f), new Vector3(x1, 2.05f, -0.95f), new Vector3(x1, 1.82f, -1.0f), col * 0.85f);
            }
            aw.Build("Awning", transform, Mats.Prop);

            if (!withLanterns) return;
            for (int i = 0; i < 4; i++)
            {
                var pv = new GameObject("Lantern " + i).transform;
                pv.SetParent(transform, false);
                pv.localPosition = new Vector3(-1.05f + i * 0.7f, 1.8f, -1.02f);
                var lm = new MeshBuilder { Emit = 1f };
                lm.Sphere(new Vector3(0, -0.16f, 0), new Vector3(0.11f, 0.14f, 0.11f), 10, Mats.Hex(i % 2 == 0 ? "#FF9A4A" : "#FFC070"));
                lm.Emit = 0f;
                lm.Cylinder(new Vector3(0, -0.02f, 0), Vector3.zero, 0.005f, 0.005f, 4, Mats.Hex("#222222"), false);
                var mat = Mats.NewProp(0f, 1f, 0.6f);
                lm.Build("Lantern", pv, mat);
                lanternMats.Add(mat);
                lanternPivots.Add(pv);
            }
            light = new SceneLighting.StaticLight { pos = transform.TransformPoint(new Vector3(0, 1.7f, -1.2f)), col = Mats.Hex("#FFAE56"), range = 5.5f, intensity = 0f, reflRadius = 0.8f, reflStretch = 6f };
            lighting.Statics.Add(light);
        }

        /// <summary>등 네 개를 0.35초 간격으로 켠다.</summary>
        public void LightUp()
        {
            if (!hasLanterns) return;
            lightTimer = 0f;
        }

        public bool IsLit => lightTimer >= 0f;

        void Update()
        {
            if (!hasLanterns) return;
            float t = Time.time;
            if (lightTimer >= 0f)
            {
                lightTimer += Time.deltaTime;
                for (int i = 0; i < 4; i++)
                {
                    bool on = lightTimer > 0.35f * i;
                    if (on && litTarget[i] < 1f)
                    {
                        litTarget[i] = 1f;
                        if (FireworkRenderer.I != null) FireworkRenderer.I.SpawnConnectPop(lanternPivots[i].position + Vector3.down * 0.16f);
                    }
                }
            }
            float sum = 0f;
            for (int i = 0; i < lanternMats.Count; i++)
            {
                lit[i] = Mathf.MoveTowards(lit[i], litTarget[i], Time.deltaTime * 3f);
                float fl = 0.9f + 0.1f * Mathf.Sin(t * 8f + i * 1.7f);
                lanternMats[i].SetFloat("_Emit", lit[i] * 1.3f * fl);
                lanternPivots[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f + i) * 5f, 0, Mathf.Sin(t * 1.1f + i * 0.7f) * 7f);
                sum += lit[i];
                if (lit[i] > 0.01f && FireworkRenderer.I != null)
                    FireworkRenderer.I.DrawGlowNow(lanternPivots[i].position + Vector3.down * 0.16f, 16f, 0f, new Color(1f, 0.6f, 0.28f), 0.4f * lit[i] * fl);
            }
            if (light != null) light.intensity = sum / 4f * 1.7f;
        }
    }
}
