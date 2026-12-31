using UnityEngine;
namespace Fireworks
{
    public sealed class SpringBank:MonoBehaviour
    {
        readonly Transform[] drifts=new Transform[55];
        readonly GameObject[] branches=new GameObject[3];
        Camera view;
        Transform sprig, moon;
        int act;
        GameObject pier, lights;
        public void LegacyView(SpringState state)
        {
            if(state.Has(StarGift.Lights) && !lights)
            {
                var g=new MeshBuilder();g.Emit=1.6f;
                for(int i=-25;i<=25;i++)g.Box(new Vector3(i*3,1.5f+.3f*Mathf.Sin(i),68),new Vector3(.56f,.91f,.6f),Mats.Hex("#F9BD69"));
                lights=g.Build("Far lights",transform,Mats.Prop);
            }
            if(state.Has(StarGift.Pier) && !pier)
            {
                var g=new MeshBuilder();
                for(int i=0;i<20;i++)g.Box(new Vector3(-19,.55f,14+i*.58f),new Vector3(5,.32f,.54f),Mats.Hex("#724038"));
                for(int i=0;i<5;i++)g.Box(new Vector3(-17,0,14+i*2.7f),new Vector3(.4f,3,.4f),Mats.Hex("#503032"));
                pier=g.Build("Legacy pier",transform,Mats.Prop);
            }
        }
        public bool MarketOpen=>act>0;
        public void MoonVisible(bool visible){if(moon)moon.gameObject.SetActive(visible);}
        public void SetAct(int rank)
        {
            act=rank>=8?2:rank>=5?1:0;
            for(int i=0;i<3;i++)branches[i].SetActive(i<=act);
        }
        public void Plant(Camera cam)
        {
            view=cam;
            var roof=Mats.Hex("#24213B");
            var red=Mats.Hex("#CB4940");
            var jade=Mats.Hex("#429381");
            var gold=Mats.Hex("#F2BF5A");
            var mb=new MeshBuilder();
            mb.Emit=.34f;
            mb.Box(Vector3.up*.58f,new Vector3(16,1.16f,7),Mats.Hex("#42344F"));
            for(int x=-6;x<=6;x+=3)
            {
                mb.Cylinder(new Vector3(x,1,-2.6f),new Vector3(x,6,-2.6f),.28f,.22f,12,red);
                mb.Box(new Vector3(x,5.5f,-2.6f),new Vector3(1,.48f,1),jade);
                if(x==6)continue;
                mb.Emit=1.2f;
                mb.Box(new Vector3(x+1.5f,3.36f,.12f),new Vector3(2.75f,3.88f,.14f),Mats.Hex("#F9AF6E"));
                mb.Emit=.35f;
                for(int j=0;j<6;j++) mb.Box(new Vector3(x+.5f*j,3.35f,-.12f),new Vector3(.086f,4,.09f),roof);
            }
            mb.Box(new Vector3(0,5.88f,0),new Vector3(15,.7f,7),jade);
            for(int j=-9;j<=9;j++)mb.Box(new Vector3(j*.76f,5.91f,-3.54f),new Vector3(.4f,.17f,.12f),gold);
            for(int i=-16;i<=16;i++)
            {
                float x=i*.53f,upturn=Mathf.Pow(Mathf.Abs(i)/16f,4)*1.38f;
                var eave=new Vector3(x,6.38f+upturn,-4.6f);
                var ridge=new Vector3(x*.55f,9.85f+upturn*.28f,0);
                mb.Cylinder(eave,ridge,.36f,.31f,8,roof);
                mb.Cylinder(eave,eave+Vector3.back*.16f,.25f,.25f,8,Mats.Hex("#594665"));
            }
            mb.Cylinder(new Vector3(-5,10.2f,0),new Vector3(5,10.2f,0),.39f,.39f,8,roof);
            mb.Build("Moon pavilion",transform,Mats.Prop).transform.position=new Vector3(28,0,50);
            sprig=new GameObject("Spring canopy").transform;sprig.SetParent(transform,false);
            var wood=Mats.Hex("#5E3750");
            var b=new MeshBuilder();b.Emit=.57f;
            for(int i=0;i<6;i++)
            {
                var a=new Vector3(-i*.39f,Mathf.Sin(i*.84f)*.12f,0);
                var end=new Vector3(-(i+1)*.39f,Mathf.Sin((i+1)*.84f)*.12f,0);
                b.Cylinder(a,end,.085f-i*.011f,.075f-i*.011f,7,wood);
                b.Cylinder(a,a+new Vector3(-.35f,i%2==0?-.35f:.28f,.02f),.033f,.009f,7,wood);
            }
            var lamp=new Vector3(-.74f,-.71f,0);
            b.Cylinder(lamp, lamp+Vector3.up*.8f,.012f,.012f,6,gold);
            for(int i=-1;i<=1;i+=2)
            {
                b.Emit=1.6f;
                b.Cylinder(lamp,lamp+Vector3.up*.21f*i,.144f,.132f,16,i==1?red:Mats.Hex("#4669B7"));
                b.Cylinder(lamp+Vector3.up*.21f*i,lamp+Vector3.up*.24f*i,.13f,.104f,12,gold);
            }
            for(int i=-2;i<=2;i++) b.Cylinder(lamp+new Vector3(i*.018f,-.22f,0),lamp+new Vector3(i*.028f,-.43f,0),.009f,.008f,5,gold);
            b.Build("Cheongsachorong",sprig,Mats.Prop);
            var rng=new System.Random(153);
            float Next()=>(float)rng.NextDouble();
            for(int i=0;i<3;i++)
            {
                var flowers=new MeshBuilder();flowers.Emit=.94f;
                for(int j=0;j<12+9*i;j++)
                {
                    float x=.1f+Next()*2.23f;
                    var center=new Vector3(-x,.13f*Mathf.Sin(2*x)+Next()*.42f-.3f,-Next()*.18f);
                    float size=.038f+Next()*.061f;
                    var color=Color.Lerp(SpringUI.Pink,Color.white,Next());
                    for(int k=0;k<5;k++)
                    {
                        var delta=Quaternion.AngleAxis(k*72+j*5,Vector3.forward)*Vector3.up;
                        flowers.Sphere(center+delta*size,Vector3.one*size*.8f,6,color);
                    }
                    flowers.Sphere(center+Vector3.back*.04f,Vector3.one*size*.47f,6,SpringUI.Rose);
                }
                branches[i]=flowers.Build("Blossoms "+i,sprig,Mats.Prop);
            }
            var petal=new MeshBuilder();petal.Emit=.86f;
            petal.Sphere(Vector3.zero,new Vector3(.025f,.046f,.009f),6,SpringUI.Pink);
            drifts[0]=petal.Build("Drift",transform,Mats.Prop).transform;
            for(int i=1;i<drifts.Length;i++)drifts[i]=Instantiate(drifts[0],transform);
            var m=new MeshBuilder();m.Emit=1.35f;
            m.Sphere(Vector3.zero,Vector3.one*5,24,Mats.Hex("#FFE6AC"));
            moon=m.Build("Moon",transform,Mats.Prop).transform;
            SetAct(1);
        }
        void LateUpdate()
        {
            if(!view)return;
            sprig.position=view.ViewportToWorldPoint(new Vector3(1.015f,.954f,7));
            sprig.rotation=view.transform.rotation;
            moon.position=view.ViewportToWorldPoint(new Vector3(.74f,.784f,95));
            int n=FireworkRenderer.I.Reduced?2:act==0?8:act==1?21:55;
            for(int i=0;i<drifts.Length;i++)
            {
                var p=drifts[i];p.gameObject.SetActive(i<n);
                if(i>=n)continue;
                float t=Time.time+i*8.17f;
                float x=Mathf.Repeat(.71f*i-t*.022f+.033f*Mathf.Sin(t),1);
                p.position=view.ViewportToWorldPoint(new Vector3(x,1-Mathf.Repeat(t*(.039f+i%5*.004f),1),9+i%6));
                p.rotation=Quaternion.Euler(t*48,20,t*67);
            }
        }
    }
}