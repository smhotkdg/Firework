using UnityEngine;
using static UnityEngine.Mathf;

namespace Fireworks
{
    static class TimberPier
    {
        static readonly Color Walnut = Mats.Hex("#82462B");
        static readonly Color Cut = Mats.Hex("#BB8153");
        static readonly Color Rope = Mats.Hex("#E5AE72");
        static readonly Color Iron = Mats.Hex("#483637");
        const float Top = .355f;

        // Share a single finish per surface across scene reloads.
        static readonly Material[] finishes = new Material[3];
        public static Material Finish(int surface)
        {
            if (!finishes[surface])
            {
                var mat = new Material(Shader.Find("FW/Cedar"));
                mat.SetFloat("_SurfaceType", surface);
                finishes[surface] = mat;
            }
            return finishes[surface];
        }

        public static void Build(Transform root)
        {
            var wood = new MeshBuilder();
            var fittings = new MeshBuilder();
            var rng = new System.Random(817);
            const float pitch = .425f;
            for (int i=-20; i<20; i++)
            {
                float x = (i+.5f)*pitch;
                float start = -2.08f;
                while (start < 6.6f)
                {
                    float end = start + 2.6f + (float)rng.NextDouble()*1.75f;
                    if (end > 5.48f) end = 6.6f;
                    float h = Top + (float)rng.NextDouble()*.006f;
                    var tint = Mats.Vary(Mats.Hex(i%3==0 ? "#A66C49" : "#995C3B"),.095f,rng);
                    float z = (start+end)*.5f, length = end-start-.012f;
                    wood.Box(new Vector3(x,h-.021f,z),new Vector3(pitch-.012f,.042f,length),tint);
                    foreach(int sign in new[] {-1,1})
                    {
                        float edge = x+sign*(pitch*.5f-.006f);
                        Vector3 a = new Vector3(edge,h,z-length*.5f);
                        Vector3 b = a + new Vector3(.005f*sign,-.009f,0);
                        Vector3 run = Vector3.forward*length;
                        if(sign>0) wood.Quad(a,a+run,b+run,b,Cut);
                        else wood.Quad(b,b+run,a+run,a,Cut);
                        float nailZ = z+sign*(length*.5f-.068f);
                        foreach(int side in new[] {-1,1})
                        {
                            var pin = new Vector3(x+.136f*side,h,nailZ);
                            fittings.Cylinder(pin,pin+Vector3.up*.004f,.015f,.012f,8,Iron);
                        }
                    }
                    start = end;
                }
            }
            wood.Build("Cedar planks",root,Finish(0));
            foreach(int side in new[] {-1,1})
            {
                var near = new Vector3(side*2.78f,Top,2.36f);
                var far = new Vector3(side*3.52f,Top,5.07f);
                Bollard(fittings,near);
                Bollard(fittings,far);
                Vector3 Sling(float t) => Vector3.Lerp(near,far,t)+Vector3.up*(.35f-.86f*t*(1-t));
                for(int k=0;k<24;k++)
                    fittings.Cylinder(Sling(k/24f),Sling((k+1)/24f),.032f,.032f,8,Rope,false);
                Lamp(fittings,new Vector3(side*3.08f,Top,1.03f));
            }
            fittings.Build("Moorings and pier lamps",root,Mats.Prop);
        }

        static void Bollard(MeshBuilder m,Vector3 pos)
        {
            m.Push(pos);
            void Ring(float y, float h,float r,Color c) =>
                m.Cylinder(Vector3.up*y,Vector3.up*(y+h),r,r,18,c);
            m.Emit=.04f;
            Ring(0,.67f,.152f,Walnut);
            Ring(.05f,.071f,.17f,Iron);
            Ring(.55f,.11f,.182f,Walnut);
            Ring(.66f,.014f,.168f,Cut);
            // A single three-turn coil rises around the post.
            Vector3 Coil(float t) => new Vector3(.166f*Cos(t*6*PI),.239f+t*.185f,.166f*Sin(t*6*PI));
            m.Emit=.085f;
            for(int i=0;i<72;i++)
                m.Cylinder(Coil(i/72f),Coil((i+1)/72f),.034f,.034f,8,i%2==0 ? Rope : Rope*.93f);
            m.Emit=0;
            m.Pop();
        }

        static void Lamp(MeshBuilder m,Vector3 pos)
        {
            m.Push(pos,Quaternion.Euler(0,12*Sign(pos.x),0));
            void Slab(float y,float width,float height,Color color) =>
                m.Box(Vector3.up*y,new Vector3(width,height,width),color);
            m.Emit=.07f;
            Slab(.053f,.55f,.11f,Iron);
            Slab(.129f,.5f,.055f,Walnut);
            m.Emit=1.75f;
            Slab(.38f,.374f,.45f,Mats.Hex("#FF9639"));
            m.Emit=.095f;
            for(int k=0;k<4;k++)
            {
                m.Push(Vector3.zero,Quaternion.Euler(0,90*k,0));
                m.Box(new Vector3(.198f,.38f,-.198f),new Vector3(.051f,.48f,.051f),Walnut);
                foreach(float x in new[] {-.112f,.112f})
                    m.Box(new Vector3(x,.38f,-.196f),new Vector3(.014f,.46f,.017f),Iron);
                foreach(float y in new[] {.219f,.54f})
                    m.Box(new Vector3(0,y,-.2f),new Vector3(.4f,.016f,.022f),Iron);
                m.Pop();
            }
            Slab(.617f,.54f,.06f,Walnut);
            Slab(.664f,.59f,.042f,Iron);
            m.Push(Vector3.zero,Quaternion.Euler(0,45,0));
            m.Cylinder(Vector3.up*.68f,Vector3.up*.79f,.398f,.077f,4,Iron);
            m.Pop();
            m.Sphere(Vector3.up*.797f,Vector3.one*.055f,10,Cut);
            m.Emit=0;
            m.Pop();
        }
    }
}
