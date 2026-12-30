using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 첫날의 두 손님. 등을 보이고 앉아 불꽃을 올려다보고, 손을 들고, 목표 달성 시 일어나 손을 흔든다.
    /// 반응 단계: 올려다봄 → 손 흔듦 → 박수 → 두 팔 들기 (§10.2)
    /// </summary>
    public sealed class Kid : MonoBehaviour
    {
        Transform body, head, armL, armR, thighL, thighR, shinL, shinR;
        float stand;          // 0 앉음, 1 섬
        float standTarget;
        float raiseL, raiseR, raiseLT, raiseRT;
        float raiseTimerL, raiseTimerR;
        float clap, clapTimer;
        float seed;
        Vector3 lookTarget;
        bool hasLook;
        public bool Cheering;

        public void Build(bool girl, Color top, Color hair, Color skin, Color bottom)
        {
            seed = Random.value * 10f;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0, 0.33f, 0);

            top=girl ? Mats.Hex("#FFE8AB") : Mats.Hex("#88C7C4");
            bottom=girl ? Mats.Hex("#F584A3") : Mats.Hex("#465DA6");
            var torso = new MeshBuilder();
            torso.Emit=.32f;
            torso.Cylinder(Vector3.up*-.22f,Vector3.up*.14f,girl?.32f:.22f,.15f,16,bottom);
            torso.Cylinder(Vector3.up*.345f,Vector3.up*.376f,.152f,.123f,16,Color.white);
            torso.Box(new Vector3(0,.16f,-.141f),new Vector3(.33f,.05f,.025f),Mats.Hex("#BD4155"));
            torso.Sphere(new Vector3(0, 0.2f, 0), new Vector3(0.17f, 0.23f, 0.13f), 12, top);
            if (girl) torso.Cylinder(new Vector3(0, 0.12f, 0), new Vector3(0, 0.19f, 0), 0.172f, 0.172f, 12, Mats.Hex("#F2D27A"), false);
            torso.Sphere(new Vector3(0, 0.0f, 0.02f), new Vector3(0.16f, 0.1f, 0.15f), 10, bottom);
            torso.Build("Torso", body, Mats.Prop);

            head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 0.45f, 0);
            var hb = new MeshBuilder();
            hb.Sphere(new Vector3(0, 0.1f, 0), new Vector3(0.135f, 0.14f, 0.13f), 14, skin);
            hb.Sphere(new Vector3(0, 0.13f, -0.025f), new Vector3(0.145f, 0.135f, 0.135f), 14, hair);
            if (girl)
            {
                hb.Sphere(new Vector3(0, 0.25f, -0.07f), new Vector3(0.07f, 0.065f, 0.07f), 10, hair);
                hb.Sphere(new Vector3(0.05f, 0.27f, -0.09f), new Vector3(0.02f, 0.02f, 0.02f), 6, Mats.Hex("#E24B5B"));
            }
            else
            {
                hb.Sphere(new Vector3(0.04f, 0.22f, -0.07f), new Vector3(0.05f, 0.03f, 0.05f), 6, hair);
            }
            hb.Sphere(new Vector3(0.13f, 0.1f, 0.01f), new Vector3(0.025f, 0.035f, 0.02f), 6, skin);
            hb.Sphere(new Vector3(-0.13f, 0.1f, 0.01f), new Vector3(0.025f, 0.035f, 0.02f), 6, skin);
            hb.Build("Head Mesh", head, Mats.Prop);

            armL = Limb(body, new Vector3(-0.17f, 0.36f, 0), 0.3f, 0.042f, top, skin);
            armR = Limb(body, new Vector3(0.17f, 0.36f, 0), 0.3f, 0.042f, top, skin);
            thighL = Limb(body, new Vector3(-0.08f, 0.0f, 0.03f), 0.26f, 0.055f, bottom, bottom);
            thighR = Limb(body, new Vector3(0.08f, 0.0f, 0.03f), 0.26f, 0.055f, bottom, bottom);
            shinL = Limb(thighL, new Vector3(0, -0.26f, 0), 0.28f, 0.045f, skin, Mats.Hex("#E8E2D8"));
            shinR = Limb(thighR, new Vector3(0, -0.26f, 0), 0.28f, 0.045f, skin, Mats.Hex("#E8E2D8"));
        }

        static Transform Limb(Transform parent, Vector3 pos, float len, float rad, Color col, Color end)
        {
            var t = new GameObject("Limb").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            var mb = new MeshBuilder();
            mb.Cylinder(Vector3.zero, new Vector3(0, -len, 0), rad, rad * 0.85f, 8, col);
            mb.Sphere(new Vector3(0, -len, 0), Vector3.one * rad * 1.05f, 8, end);
            mb.Build("Limb Mesh", t, Mats.Prop);
            return t;
        }

        public void LookAt(Vector3 p)
        {
            lookTarget = p;
            hasLook = true;
        }

        /// <summary>0: 한 손, 1: 두 손, 2: 박수</summary>
        public void React(int kind, bool preferRight)
        {
            switch (kind)
            {
                case 0:
                    if (preferRight) { raiseRT = 1f; raiseTimerR = 1.1f; }
                    else { raiseLT = 1f; raiseTimerL = 1.1f; }
                    break;
                case 1:
                    raiseRT = raiseLT = 1f;
                    raiseTimerL = raiseTimerR = 1.4f;
                    break;
                case 2:
                    clapTimer = 1.3f;
                    break;
            }
        }

        public void StandUp() => standTarget = 1f;

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time + seed;
            stand = Mathf.MoveTowards(stand, standTarget, dt * 1.6f);
            float st = Mathf.SmoothStep(0, 1, stand);

            raiseTimerL -= dt; raiseTimerR -= dt; clapTimer -= dt;
            if (raiseTimerL <= 0 && !Cheering) raiseLT = 0f;
            if (raiseTimerR <= 0 && !Cheering) raiseRT = 0f;
            if (Cheering) { raiseLT = 1f; raiseRT = 0.75f + 0.25f * Mathf.Sin(t * 0.7f); }
            raiseL = Mathf.Lerp(raiseL, raiseLT, 1f - Mathf.Exp(-dt * 9f));
            raiseR = Mathf.Lerp(raiseR, raiseRT, 1f - Mathf.Exp(-dt * 9f));
            clap = Mathf.Lerp(clap, clapTimer > 0 ? 1f : 0f, 1f - Mathf.Exp(-dt * 10f));

            // 몸: 앉아서 숨쉬기 → 일어서기
            float breath = Mathf.Sin(t * 2.1f) * 0.006f;
            float bounce = Cheering ? Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.04f : 0f;
            body.localPosition = new Vector3(0, Mathf.Lerp(0.33f, 0.57f, st) + breath + bounce, Mathf.Lerp(0, -0.05f, st));
            body.localRotation = Quaternion.Euler(Mathf.Lerp(-4f, 0f, st), 0, Mathf.Sin(t * 0.8f) * 1.5f);

            float thigh = Mathf.Lerp(-88f, 0f, st);
            float kick = (1 - st) * Mathf.Sin(t * 2.6f) * 10f;
            thighL.localRotation = Quaternion.Euler(thigh, 0, 0);
            thighR.localRotation = Quaternion.Euler(thigh, 0, 0);
            shinL.localRotation = Quaternion.Euler(Mathf.Lerp(88f, 0f, st) + kick, 0, 0);
            shinR.localRotation = Quaternion.Euler(Mathf.Lerp(88f, 0f, st) - kick, 0, 0);

            // 팔: 쉬는 자세 → 들기 + 흔들기, 박수
            float wave = Mathf.Sin(t * 9f) * 22f;
            float restX = -12f - clap * 55f;
            float clapZ = clap * (16f + Mathf.Abs(Mathf.Sin(t * 14f)) * 14f);
            armL.localRotation = Quaternion.Euler(Mathf.Lerp(restX, -165f, raiseL), 0, Mathf.Lerp(-6f + clapZ, -12f + wave, raiseL));
            armR.localRotation = Quaternion.Euler(Mathf.Lerp(restX, -165f, raiseR), 0, Mathf.Lerp(6f - clapZ, 12f - wave, raiseR));

            // 머리: 불꽃을 올려다본다
            Quaternion want = Quaternion.Euler(-24f, 0, 0);
            if (hasLook)
            {
                Vector3 d = body.InverseTransformDirection(lookTarget - head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -45f, 45f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -40f, 5f);
                want = Quaternion.Euler(pitch, yaw, 0);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, want, 1f - Mathf.Exp(-dt * 3f));
        }
    }
}
