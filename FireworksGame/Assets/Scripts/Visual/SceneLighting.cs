using System.Collections.Generic;
using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 장면 조명 상태를 셰이더 전역값으로 보낸다.
    /// 불꽃 동적 광원 4개 + 정적 광원 4개, 물 반사 원천 12개 (§10.2: 밝은 주꽃 최대 6개 + 등불).
    /// </summary>
    public sealed class SceneLighting : MonoBehaviour
    {
        public sealed class StaticLight
        {
            public Vector3 pos;
            public Color col;
            public float range;
            public float intensity = 1f;
            public float flicker = 0.08f;
            public float seed;
            public bool reflect = true;
            public float reflRadius = 0.12f;
            public float reflStretch = 6f;
        }

        public readonly List<StaticLight> Statics = new List<StaticLight>();
        /// <summary>반사만 하고 조명은 하지 않는 먼 불빛 (창문, 등대).</summary>
        public readonly List<StaticLight> ReflectOnly = new List<StaticLight>();

        readonly Vector4[] lp = new Vector4[8];
        readonly Vector4[] lc = new Vector4[8];
        readonly Vector4[] rp = new Vector4[12];
        readonly Vector4[] rc = new Vector4[12];
        readonly List<FireworkRenderer.LightSrc> sorted = new List<FireworkRenderer.LightSrc>(32);

        static readonly int IdLP = Shader.PropertyToID("_FWLightPos");
        static readonly int IdLC = Shader.PropertyToID("_FWLightCol");
        static readonly int IdRP = Shader.PropertyToID("_FWReflPos");
        static readonly int IdRC = Shader.PropertyToID("_FWReflCol");

        public float Exposure = 1f;

        void Awake()
        {
            // 선형 값. 달빛 도는 여름밤: 어둡지만 형태가 읽히는 정도
            Shader.SetGlobalVector("_FWAmbTop", new Vector4(0.2f, 0.21f, 0.36f, 1));
            Shader.SetGlobalVector("_FWAmbBottom", new Vector4(0.06f, 0.05f, 0.09f, 1));
            Shader.SetGlobalVector("_FWMoonDir", new Vector4(-0.35f, 0.55f, 0.75f, 0).normalized);
            Shader.SetGlobalVector("_FWMoonCol", new Vector4(0.08f, 0.1f, 0.18f, 1));
            Shader.SetGlobalVector("_FWFogCol", Lin(new Color(0.15f, 0.13f, 0.29f)));
            Shader.SetGlobalVector("_FWFogParams", new Vector4(0.0085f, 0.82f, 0, 0));
            Shader.SetGlobalVectorArray(IdLP, lp);
            Shader.SetGlobalVectorArray(IdLC, lc);
            Shader.SetGlobalVectorArray(IdRP, rp);
            Shader.SetGlobalVectorArray(IdRC, rc);
        }

        static Vector4 Lin(Color c)
        {
            var l = c.linear;
            return new Vector4(l.r, l.g, l.b, 1);
        }

        void LateUpdate()
        {
            var fr = FireworkRenderer.I;
            sorted.Clear();
            if (fr != null) sorted.AddRange(fr.FrameLights);
            sorted.Sort((a, b) => Lum(b.col).CompareTo(Lum(a.col)));

            float t = Time.time;
            for (int i = 0; i < 4; i++)
            {
                if (i < sorted.Count)
                {
                    var s = sorted[i];
                    var l = s.col.linear;
                    lp[i] = new Vector4(s.pos.x, s.pos.y, s.pos.z, s.range);
                    lc[i] = new Vector4(l.r, l.g, l.b, 0) * Exposure;
                }
                else
                {
                    lp[i] = new Vector4(0, -100, 0, 0.01f);
                    lc[i] = Vector4.zero;
                }
            }
            for (int i = 0; i < 4; i++)
            {
                int slot = 4 + i;
                if (i < Statics.Count && Statics[i].intensity > 0.001f)
                {
                    var s = Statics[i];
                    float fl = 1f + s.flicker * (Mathf.Sin(t * 7.1f + s.seed) * 0.6f + Mathf.Sin(t * 13.7f + s.seed * 2f) * 0.4f);
                    var l = s.col.linear * (s.intensity * fl);
                    lp[slot] = new Vector4(s.pos.x, s.pos.y, s.pos.z, s.range);
                    lc[slot] = new Vector4(l.r, l.g, l.b, 0);
                }
                else
                {
                    lp[slot] = new Vector4(0, -100, 0, 0.01f);
                    lc[slot] = Vector4.zero;
                }
            }

            // 물 반사: 밝은 불꽃 최대 6개 → 남는 칸에 등불
            int r = 0;
            for (int i = 0; i < sorted.Count && r < 6; i++)
            {
                var s = sorted[i];
                if (!s.reflect) continue;
                var l = s.col.linear;
                rp[r] = new Vector4(s.pos.x, s.pos.y, s.pos.z, s.reflRadius);
                rc[r] = new Vector4(l.r, l.g, l.b, 1.6f) * 1.1f;
                rc[r].w = 1.8f;
                r++;
            }
            void AddStatic(StaticLight s)
            {
                if (r >= 12 || !s.reflect || s.intensity <= 0.001f) return;
                float fl = 1f + s.flicker * Mathf.Sin(t * 5.3f + s.seed);
                var l = s.col.linear * (s.intensity * fl);
                rp[r] = new Vector4(s.pos.x, s.pos.y, s.pos.z, s.reflRadius);
                rc[r] = new Vector4(l.r, l.g, l.b, s.reflStretch);
                r++;
            }
            foreach (var s in Statics) AddStatic(s);
            foreach (var s in ReflectOnly) AddStatic(s);
            for (; r < 12; r++) { rp[r] = Vector4.zero; rc[r] = Vector4.zero; }

            Shader.SetGlobalVectorArray(IdLP, lp);
            Shader.SetGlobalVectorArray(IdLC, lc);
            Shader.SetGlobalVectorArray(IdRP, rp);
            Shader.SetGlobalVectorArray(IdRC, rc);
        }

        static float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
    }
}
