using UnityEngine;

namespace Fireworks
{
    public static class LakeGrove
    {
        public static void Build(Camera camera, Transform root, SceneLighting lighting)
        {
            var rng = new System.Random(337);
            float Rand(float low, float high) => Mathf.Lerp(low,high,(float)rng.NextDouble());
            var tree = new MeshBuilder();
            var bark = Mats.Hex("#522841");
            var rose = Mats.Hex("#E36798");
            var cream = Mats.Hex("#FFDCCF");
            var wine = Mats.Hex("#972D61");
            foreach (int side in new[] {-1,1})
            {
                Vector3 Point(float x, float y, float z = 0) =>
                    camera.transform.TransformPoint(new Vector3(side*x,y,z+9));
                var foot = Point(8.8f,-4);
                var elbow = Point(7.3f,1.4f);
                tree.Emit = .14f;
                tree.Cylinder(foot,elbow,.54f,.28f,8,bark);
                tree.Cylinder(elbow,Point(6,5),.3f,.11f,8,bark);
                for (int i=0; i<14; i++)
                {
                    float x = Rand(3.3f,8.5f);
                    float y = 4.2f - .46f*(x-3.3f) + Rand(-.64f,.98f);
                    var tip = Point(x,y,Rand(-.3f,.6f));
                    var joint = Vector3.Lerp(elbow,tip,.62f) - Vector3.up*Rand(.1f,.6f);
                    tree.Emit = .18f;
                    tree.Cylinder(elbow,joint,.15f,.07f,6,bark);
                    tree.Cylinder(joint,tip,.075f,.025f,6,bark);
                    for (int j=0; j<12; j++)
                    {
                        var p = tip + new Vector3(Rand(-.84f,.84f),Rand(-.38f,.53f),Rand(-.47f,.47f));
                        float r = Rand(.19f,.52f);
                        tree.Emit = Rand(.48f,1);
                        tree.Sphere(p,new Vector3(r,r*.76f,r),6,Color.Lerp(wine,rose,Rand(0,1)));
                        for (int k=0; k<8; k++)
                        {
                            var bud = p + new Vector3(Rand(-r,r),Rand(-r,r),-r);
                            tree.Sphere(bud,Vector3.one*Rand(.025f,.095f),5,Color.Lerp(rose,cream,Rand(0,1)));
                        }
                    }
                }
            }
            tree.Build("Cherry boughs",root,Mats.NewProp(.84f,.1f,.48f));
            var lights = new MeshBuilder();
            for (int i=0; i<12; i++)
            {
                float z = Rand(13,32);
                var p = new Vector3((i < 6 ? -1 : 1) * Rand(.18f,.64f) * (z+4.8f), .16f, z);
                var tint = i % 3 == 0 ? Mats.Hex("#FFD18D") : Mats.Hex("#FF7295");
                lights.Emit = .08f;
                lights.Box(p-Vector3.up*.13f,new Vector3(.55f,.08f,.55f),bark);
                lights.Emit = 1;
                lights.Box(p,new Vector3(.29f,.38f,.29f),tint);
                lighting.ReflectOnly.Insert(0, new SceneLighting.StaticLight { pos=p, col=tint,
                    intensity=.85f, reflRadius=.55f, reflStretch=5, flicker=.06f, seed=i });
            }
            lights.Build("Floating lanterns",root,Mats.NewProp(2.2f,.3f,.4f));
            var flakes = new MeshBuilder { Emit = 1 };
            for (int i=0; i<85; i++)
            {
                var pos = new Vector3(Rand(-9,9),Rand(-4,5),Rand(-1,1));
                flakes.Box(pos,new Vector3(.028f,.069f,.015f),Quaternion.Euler(0,0,Rand(-80,80)),Color.Lerp(rose,cream,Rand(0,1)));
            }
            var mat = Mats.NewProp(1.15f,.15f,.3f);
            for (int i=0; i<2; i++)
            {
                var drift = flakes.Build("Petal drift",root,mat).AddComponent<LakeDrift>();
                drift.Offset = i;
                drift.transform.rotation = camera.transform.rotation;
                drift.Origin = camera.transform.TransformPoint(Vector3.forward * 9);
            }
        }
    }
}
