using UnityEngine;

namespace Fireworks
{
    // Hand launcher: lacquered barrel suspended between two timber cheeks.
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

        public void Build()
        {
            BuildCradle();
            // 포신
            tubePivot = new GameObject("Tube Pivot").transform;
            tubePivot.SetParent(transform, false);
            tubePivot.localPosition = new Vector3(0, 0.52f, 0);
            tubeBody = new GameObject("Tube").transform;
            tubeBody.SetParent(tubePivot, false);
            BuildBarrel();
            var seal=new MeshBuilder(); seal.Emit=.65f;
            for(int k=0;k<5;k++)
            {
                var petal=Quaternion.AngleAxis(k*72,Vector3.forward)*Vector3.up*.046f;
                seal.Sphere(new Vector3(0,.236f,-.166f)+petal,new Vector3(.034f,.034f,.012f),9,SpringUI.Pink);
            }
            seal.Build("Plum seal",tubeBody,Mats.Prop);

            // 심지
            var wk = new MeshBuilder();
            var cord = Mats.Hex("#8C6A3A");
            Vector3 prev = new Vector3(0.148f, 0.10f, -0.08f);
            for (int i = 1; i <= 6; i++)
            {
                float s = i / 6f;
                var p = new Vector3(0.148f + s * 0.17f, 0.1f - s * 0.06f + Mathf.Sin(s * 3f) * 0.03f, -0.08f - s * 0.19f);
                wk.Cylinder(prev, p, 0.013f, 0.013f, 7, cord, false);
                prev = p;
            }
            wk.Build("Wick Cord", tubeBody, Mats.Prop);
            wickTip = new GameObject("Wick Tip").transform;
            wickTip.SetParent(tubeBody, false);
            wickTip.localPosition = prev;
            var wt = new MeshBuilder { Emit = 1f };
            wt.Sphere(Vector3.zero, Vector3.one * 0.016f, 8, Mats.Hex("#FF8A3A"));
            wickMat = Mats.NewProp(0.2f, 0f, 0f);
            wt.Build("Wick Ember", wickTip, wickMat);
        }

        static readonly Color Gold = Mats.Hex("#F2B965");
        static readonly Color Bronze = Mats.Hex("#B27138");
        static readonly Color Oak = Mats.Hex("#AD6941");
        static readonly Color Edge = Mats.Hex("#643826");

        void BuildCradle()
        {
            var m = new MeshBuilder { Emit = .06f };
            m.Box(new Vector3(0,.066f,0), new Vector3(.94f,.13f,.53f), Edge);
            m.Box(new Vector3(0,.146f,0), new Vector3(.9f,.046f,.50f), Oak);
            m.Box(new Vector3(0,.205f,0), new Vector3(.65f,.07f,.36f), Edge);
            // Fine brass piping and the river inlay along the front apron.
            m.Box(new Vector3(0,.122f,-.266f),new Vector3(.79f,.009f,.007f),Bronze);
            for (int wave=-2;wave<=2;wave++)
            {
                Vector3 Arc(float t,float r) => new Vector3(wave*.145f+r*Mathf.Cos(t),.023f+r*Mathf.Sin(t),-.267f);
                for(int k=0;k<16;k++)
                {
                    float a = k*Mathf.PI/16, b = (k+1)*Mathf.PI/16;
                    m.Quad(Arc(a,.071f),Arc(a,.061f),Arc(b,.061f),Arc(b,.071f),Gold);
                }
            }
            foreach (int side in new[] {-1,1})
            {
                float x = side*.27f;
                // Carved shoulders taper towards the axle.
                m.Push(new Vector3(x,0,0));
                m.Box(new Vector3(0,.183f,0),new Vector3(.154f,.06f,.48f),Edge);
                Vector3 P(int k,int face) => new Vector3(face*.064f,
                    k<2 ? .205f : .52f, (k==0 || k==3 ? -1 : 1)*(k<2 ? .21f : .115f));
                for(int k=0;k<4;k++)
                {
                    int next=(k+1)%4;
                    m.Quad(P(k,1),P(next,1),P(next,-1),P(k,-1),Oak);
                }
                m.Quad(P(0,-1),P(1,-1),P(2,-1),P(3,-1),Oak);
                m.Quad(P(3,1),P(2,1),P(1,1),P(0,1),Oak);
                void Axle(float a,float b,float r,Color c) =>
                    m.Cylinder(new Vector3(a,.52f,0),new Vector3(b,.52f,0),r,r,24,c);
                Axle(-.065f,.065f,.115f,Oak);
                Axle(-.13f,.13f,.057f,Bronze);
                Axle(.069f*side,.096f*side,.085f,Gold);
                m.Cylinder(new Vector3(0,.267f,-.204f),new Vector3(0,.267f,-.222f),.027f,.022f,12,Gold);
                m.Pop();
                m.Box(new Vector3(.405f*side,.08f,0),new Vector3(.056f,.161f,.548f),Bronze);
                m.Sphere(new Vector3(.405f*side,.084f,-.277f),Vector3.one*.017f,8,Gold);
            }
            m.Build("Launcher Base", transform, TimberPier.Finish(1));
        }

        void BuildBarrel()
        {
            var m = new MeshBuilder();
            Color enamel = Mats.Hex("#283E77"), lip = Mats.Hex("#FFDB91");
            // Revolve a continuous outer wall, lip and recessed inner wall.
            Vector3 At(float r,float y,float a) => new Vector3(r*Mathf.Sin(a),y,-r*Mathf.Cos(a));
            void Band(float y,float r,float top,float end,Color c,float sheen)
            {
                const int count = 48;
                for (int i=0;i<count;i++)
                {
                    float a = i * Mathf.PI*2/count, b = (i+1)*Mathf.PI*2/count;
                    float glint = Mathf.Pow(Mathf.Max(0,Mathf.Cos(a+.85f)),12);
                    m.Emit = sheen * (.55f + .85f*glint);
                    m.Quad(At(r,y,a),At(end,top,a),At(end,top,b),At(r,y,b),c);
                }
            }
            Band(-.215f,.125f,-.17f,.165f,Bronze,.1f);
            Band(-.17f,.165f,.49f,.17f,enamel,.08f);
            Band(.49f,.17f,.5f,.19f,Bronze,.18f);
            Band(.5f,.19f,.55f,.19f,Gold,.18f);
            Band(.55f,.19f,.56f,.179f,lip,.28f);
            Band(.56f,.179f,.56f,.135f,Gold,.21f);
            Band(.56f,.135f,.54f,.128f,Bronze,.08f);
            Band(.54f,.128f,.25f,.128f,Mats.Hex("#10121C"),0);
            m.Emit = 0;
            m.Cylinder(Vector3.up * -.215f,Vector3.up*.25f,.125f,.132f,32,Mats.Hex("#0C0D18"));
            foreach (float y in new[] {-.135f,.053f,.446f})
            {
                Band(y,.166f,y+.007f,.177f,Bronze,.14f);
                Band(y+.007f,.177f,y+.022f,.177f,Gold,.2f);
                Band(y+.022f,.177f,y+.028f,.166f,lip,.2f);
            }
            // A firework inlay follows the curvature of the enamel.
            m.Emit = .24f;
            for(int k=0;k<16;k++)
            {
                float a = k*Mathf.PI/8;
                Vector3 Ray(float d,float w) => At(.172f,.267f+d*Mathf.Cos(a)-w*Mathf.Sin(a),
                    (d*Mathf.Sin(a)+w*Mathf.Cos(a))/.17f);
                float length = k%2==0 ? .139f : .095f;
                for (int j = 0; j < 6; j++)
                {
                    float u = Mathf.Lerp(.028f, length, j/6f);
                    float v = Mathf.Lerp(.028f, length, (j+1)/6f);
                    m.Quad(Ray(u,-.007f),Ray(v,-.007f),Ray(v,.007f),Ray(u,.007f),Gold);
                }
                if(k%2==0) m.Sphere(Ray(.16f,0),Vector3.one*.012f,8,lip);
            }
            m.Sphere(At(.173f,.267f,0),Vector3.one*.019f,10,lip);
            m.Build("Tube Mesh",tubeBody,TimberPier.Finish(2));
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
