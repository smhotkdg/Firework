using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 주 발사대: 손때 묻은 나무 상자, 파란 물결 상감, 황동 고리, 작은 등롱 (§10.1).
    /// 포신이 조준점을 살짝 따라가고, 심지 밝기가 재사용 대기 상태를 알려 준다.
    /// </summary>
    public sealed class Launcher : MonoBehaviour
    {
        Transform tubePivot;
        Transform tubeBody;
        Material wickMat;
        Transform wickTip;
        float recoil;
        float introGlow;
        Vector3 aimDir = Vector3.up;

        public float Readiness = 1f;
        public bool IntroDone;

        public Vector3 Mouth => tubePivot.TransformPoint(new Vector3(0, 0.56f, 0));
        public Vector3 MouthDir => tubePivot.up;
        public Vector3 TagAnchor => transform.TransformPoint(new Vector3(0, 1.25f, 0));

        public void Build(SceneLighting lighting)
        {
            var r = new System.Random(7);
            var wood = Mats.Hex("#733F2C");
            var woodDark = Mats.Hex("#4E2A1E");
            var brass = Mats.Hex("#C9A050");
            var blue = Mats.Hex("#2F62B0");
            var blueLight = Mats.Hex("#5C8FDA");

            var mb = new MeshBuilder();
            // 받침 상자: 판자 세 장을 쌓은 모양
            for (int i = 0; i < 3; i++)
            {
                var c = Mats.Vary(wood, 0.08f, r);
                mb.Box(new Vector3(0, 0.08f + i * 0.15f, 0), new Vector3(0.74f, 0.14f, 0.62f), c);
            }
            mb.Box(new Vector3(0, 0.47f, 0), new Vector3(0.78f, 0.04f, 0.66f), woodDark);
            // 모서리 황동 덧쇠
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                mb.Box(new Vector3(sx * 0.365f, 0.24f, sz * 0.305f), new Vector3(0.035f, 0.46f, 0.035f), brass);
            // 앞면 파란 물결 상감
            for (int i = 0; i < 44; i++)
            {
                float x = -0.3f + 0.6f * i / 43f;
                float y = 0.25f + 0.045f * Mathf.Sin(x * 26f);
                mb.Box(new Vector3(x, y, -0.315f), new Vector3(0.018f, 0.022f, 0.012f), blue);
                float y2 = 0.16f + 0.035f * Mathf.Sin(x * 26f + 1.6f);
                mb.Box(new Vector3(x, y2, -0.315f), new Vector3(0.016f, 0.014f, 0.01f), blueLight);
            }
            mb.Box(new Vector3(0, 0.36f, -0.316f), new Vector3(0.62f, 0.012f, 0.01f), brass);
            mb.Box(new Vector3(0, 0.06f, -0.316f), new Vector3(0.62f, 0.012f, 0.01f), brass);
            // 포신 받침 고리
            mb.Cylinder(new Vector3(0, 0.49f, 0), new Vector3(0, 0.54f, 0), 0.2f, 0.18f, 16, brass);
            // 등롱 기둥
            mb.Box(new Vector3(0.33f, 0.72f, 0.2f), new Vector3(0.035f, 0.5f, 0.035f), woodDark);
            mb.Box(new Vector3(0.4f, 0.96f, 0.2f), new Vector3(0.18f, 0.025f, 0.025f), woodDark);
            mb.Build("Launcher Base", transform, Mats.Prop);

            // 포신
            tubePivot = new GameObject("Tube Pivot").transform;
            tubePivot.SetParent(transform, false);
            tubePivot.localPosition = new Vector3(0, 0.52f, 0);
            tubeBody = new GameObject("Tube").transform;
            tubeBody.SetParent(tubePivot, false);
            var tb = new MeshBuilder();
            tb.Cylinder(Vector3.zero, new Vector3(0, 0.56f, 0), 0.125f, 0.115f, 18, Mats.Hex("#2A2C38"));
            tb.Cylinder(new Vector3(0, 0.08f, 0), new Vector3(0, 0.12f, 0), 0.137f, 0.137f, 18, brass);
            tb.Cylinder(new Vector3(0, 0.44f, 0), new Vector3(0, 0.48f, 0), 0.128f, 0.128f, 18, brass);
            tb.Cylinder(new Vector3(0, 0.53f, 0), new Vector3(0, 0.565f, 0), 0.13f, 0.13f, 18, brass);
            tb.Cylinder(new Vector3(0, 0.55f, 0), new Vector3(0, 0.556f, 0), 0.095f, 0.095f, 18, Mats.Hex("#0A0A0E"));
            tb.Build("Tube Mesh", tubeBody, Mats.Prop);

            // 심지
            var wk = new MeshBuilder();
            var cord = Mats.Hex("#8C6A3A");
            Vector3 prev = new Vector3(0.12f, 0.1f, -0.06f);
            for (int i = 1; i <= 6; i++)
            {
                float s = i / 6f;
                var p = new Vector3(0.12f + s * 0.14f, 0.1f - s * 0.06f + Mathf.Sin(s * 3f) * 0.03f, -0.06f - s * 0.08f);
                wk.Cylinder(prev, p, 0.008f, 0.008f, 5, cord, false);
                prev = p;
            }
            wk.Build("Wick Cord", tubePivot, Mats.Prop);
            wickTip = new GameObject("Wick Tip").transform;
            wickTip.SetParent(tubePivot, false);
            wickTip.localPosition = prev;
            var wt = new MeshBuilder { Emit = 1f };
            wt.Sphere(Vector3.zero, Vector3.one * 0.016f, 8, Mats.Hex("#FF8A3A"));
            wickMat = Mats.NewProp(0.2f, 0f, 0f);
            wt.Build("Wick Ember", wickTip, wickMat);

            // 작은 등롱
            var lg = new GameObject("Launcher Lantern");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0.47f, 0.95f, 0.2f);
            lg.AddComponent<HangingLantern>().Build(lighting, 0.9f, 1.6f, 0.13f);
        }

        public void SetAim(Vector3 worldTarget)
        {
            Vector3 d = (worldTarget - tubePivot.parent.TransformPoint(tubePivot.localPosition)).normalized;
            // 수직에 가깝게 두되 조준 방향으로 최대 약 14도 기울인다
            Vector3 local = transform.InverseTransformDirection(d);
            Vector3 tilt = Vector3.Slerp(Vector3.up, local, 0.18f).normalized;
            aimDir = Vector3.Slerp(aimDir, tilt, 1f - Mathf.Exp(-Time.deltaTime * 10f));
        }

        public void Fire()
        {
            recoil = 1f;
        }

        void Update()
        {
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 5f);
            tubePivot.localRotation = Quaternion.FromToRotation(Vector3.up, aimDir);
            float kick = recoil * recoil;
            tubeBody.localPosition = new Vector3(0, -0.045f * kick, 0);
            tubeBody.localScale = new Vector3(1f + 0.06f * kick, 1f - 0.04f * kick, 1f + 0.06f * kick);

            // 첫 진입: 심지가 천천히 밝아진다 (§3 0~5초)
            introGlow = Mathf.MoveTowards(introGlow, 1f, Time.deltaTime / 3.5f);
            float t = Time.time;
            float ready = Readiness >= 1f ? 1f : Readiness * 0.25f;
            float pulse = ready >= 1f ? 0.75f + 0.25f * Mathf.Sin(t * (IntroDone ? 3f : 4.5f)) : 0.4f;
            float glow = Mathf.SmoothStep(0f, 1f, introGlow) * ready * pulse;
            wickMat.SetFloat("_Emit", 0.1f + glow * 2.5f);
            if (FireworkRenderer.I != null)
            {
                FireworkRenderer.I.DrawGlowNow(wickTip.position, 9f + (IntroDone ? 0f : 5f * glow), 0f, new Color(1f, 0.55f, 0.2f), glow * (IntroDone ? 0.9f : 1.6f));
                if (glow > 0.6f && Random.value < Time.deltaTime * 6f)
                    FireworkRenderer.I.SpawnWickSpark(wickTip.position);
            }
        }
    }
}
