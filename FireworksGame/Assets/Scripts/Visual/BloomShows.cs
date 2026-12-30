using UnityEngine;

namespace Fireworks
{
    public sealed partial class FireworkRenderer
    {
        // All positions below use the current shell radius. Secondary blooms begin at the
        // actual end of a carrier trajectory, with the same drag as FireworkRenderer.
        void Choreography(Vector3 center,float radius,int number,float flash,int seed)
        {
            const float tau = 2*Mathf.PI, drag = 2.3f;
            bool small = flash<.5f;
            int n = small ? 32 : 84;
            float tilt = Mathf.Sin(seed%157)*.32f;
            float hue = number<=4 ? .52f : number<=8 ? .69f : .085f;
            Color32 ColorAt(float h) => Lin(Color.HSVToRGB(Mathf.Repeat(h,1),.75f,1));
            Vector3 Ray(float a) => new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            var zero = Vector3.zero;
            var up = Vector3.up;
            Vector3 Spark(Vector3 from,Vector3 velocity,float start,float life,float tail,float h,
                float fall=0,byte flags=FHot)
            {
                var terminal = -up*fall;
                AddStar(new Star { p0=center+from*radius, v0=velocity*radius, vt=terminal*radius,
                    k=drag,birth=Now+start,life=life,trail=tail,w=small ? 1.85f : 2.65f,
                    inten=flash*3.7f,c0=ColorAt(h),c1=ColorAt(h+.09f),flags=flags,seed=start*200+velocity.x });
                return from+terminal*life+(velocity-terminal)*((1-Mathf.Exp(-drag*life))/drag);
            }

            void Blossom(Vector3 at,float start,int count,float size,float color,float gravity)
            {
                for (int j=0;j<count;j++)
                    Spark(at,Ray(tau*j/count+tilt)*size,start+.04f*(j%2),1.06f,.17f,color+.08f*j/count,gravity);
            }

            switch (UpgradeId.Saturn+(number-1))
            {
                case UpgradeId.Saturn:
                    for (int i=0;i<n;i++)
                    {
                        float a=tau*i/n;
                        var ring=new Vector3(Mathf.Cos(a),.42f*Mathf.Sin(a),.13f*Mathf.Sin(a));
                        Spark(zero,Quaternion.AngleAxis(22+tilt*40,Vector3.forward)*ring*4.7f,.2f+.22f*i/n,1.45f,.07f,hue+.1f*i/n);
                    }
                    for(int i=0;i<n/2;i++)
                    {
                        float z=4f*i/n-1;
                        var sphere=Ray(i*2.39996f)*Mathf.Sqrt(1-z*z)+Vector3.forward*z;
                        Spark(zero,sphere*1.56f,.18f,1.63f,.1f,.1f+.04f*z,.08f);
                    }
                    break;
                case UpgradeId.Binary:
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var end=Spark(zero,Ray(tilt)*sign*3.1f,0,.41f,.25f,hue);
                        Blossom(end,.41f,n/2,2.15f,sign>0 ? .56f : .91f,.12f);
                    }
                    break;
                case UpgradeId.Helix:
                    for (int i=0;i<n;i++)
                    {
                        float t=(float)i/n;
                        Spark(zero,Ray(t*8.4f+tilt)*(i%2==0 ? 1 : -1)*(.6f+t*4.6f),.68f*t,1.36f,.1f,hue+.32f*t);
                    }
                    break;
                case UpgradeId.Eclipse:
                    for(int i=0;i<n;i++)
                    {
                        float a=tau*i/n;
                        var edge=Ray(a)*1.12f;
                        Spark(edge*1.55f,-edge*1.92f,.08f,.55f,.16f,.57f);
                        Spark(edge,Ray(a+tilt)*(.42f+2.25f*Mathf.Pow(Mathf.Cos(6*a),8)),.63f,1.12f,.26f,.095f);
                    }
                    break;
                case UpgradeId.Fountain:
                    for(int i=0;i<n;i++)
                    {
                        float x=2f*i/n-1;
                        Spark(-up*.65f,new Vector3(3.8f*x,6-3*x*x,0),.46f*(i%4)/4,.95f+.75f*(1-Mathf.Abs(x)),.54f,hue+.18f*x,2.45f);
                    }
                    break;
                case UpgradeId.Curtain:
                    for(int i=0;i<n;i++)
                    {
                        float x=(i%14)/13f;
                        Spark(new Vector3(x*3-1.5f,1.2f+.26f*Mathf.Sin(8*x),0),new Vector3(-1,-.5f,0),
                            .55f*x+.055f*(i/14),1.5f,.47f,.53f+.27f*x,2+(i%5)*.24f);
                    }
                    break;
                case UpgradeId.Crossing:
                    for (int sign=-1;sign<=1;sign+=2)
                    for(int j=0;j<5;j++)
                    {
                        var start=new Vector3(sign*1.38f,1.25f-j*.21f,0);
                        var end=Spark(start,new Vector3(-sign*6.8f,1-j*.4f,0),j*.09f,.73f,.48f,sign>0 ? .52f : .87f,2.4f);
                        Blossom(end,.73f+j*.09f,small ? 3 : 8,.82f,hue,.58f);
                    }
                    break;
                case UpgradeId.Waterfall:
                    for(int i=0;i<13;i++)
                    {
                        float x=i/6f-1;
                        var end=Spark(zero,new Vector3(x*4,2.9f-x*x,0),.16f*Mathf.Abs(x),1.08f,.74f,.56f,3.5f);
                        Blossom(end,1.08f+.16f*Mathf.Abs(x),small ? 3 : 8,.98f,.72f,.83f);
                    }
                    break;
                case UpgradeId.Daisy:
                    for(int i=0;i<n;i++)
                    {
                        float a=tau*i/n;
                        Spark(zero,Ray(a+tilt)*(.95f+3*Mathf.Abs(Mathf.Cos(7*a))),.13f,1.5f,.28f,.09f+.04f*Mathf.Cos(a));
                    }
                    Blossom(zero,.33f,16,1.2f,.015f,.05f);
                    break;
                case UpgradeId.Palm:
                    var top=Spark(-up*1.34f,up*6.6f,0,.51f,.5f,.1f);
                    for(int i=0;i<n;i++)
                    {
                        float x=2f*(i%9)/8-1;
                        Spark(top,new Vector3(x*4.6f,2.5f-2*x*x,0),.51f+.025f*(i/9),1.6f,.52f,
                            .085f+.12f*(i%3),2.4f,FGlitterEnd);
                    }
                    break;
                case UpgradeId.Peony:
                    for(int layer=0;layer<3;layer++)
                    for(int i=0;i<n/2;i++)
                    {
                        float a=tau*i/(n/2)+layer*.33f+tilt;
                        Spark(zero,Ray(a)*(4.3f-1.22f*layer)*(.87f+.13f*Mathf.Sin(a*8)),.27f*layer,1.65f,.19f,
                            .92f+.095f*layer,.38f);
                    }
                    break;
                case UpgradeId.Bouquet:
                    for(int i=0;i<5;i++)
                    {
                        float start=i*.095f;
                        var end=Spark(zero,Ray(i*tau/5+tilt+.3f)*4,start,.44f,.33f,.11f);
                        int petals = small ? 10 : 30;
                        for(int j=0;j<petals;j++)
                        {
                            float angle = tau*j/petals;
                            var petal = Ray(angle+i)*(.98f+.55f*Mathf.Cos(5*angle));
                            Spark(end,petal,start+.44f,1.26f,.24f,.92f+.043f*i,.42f);
                        }
                        Spark(end,zero,start+.44f,1.26f,.06f,.12f,.42f);
                    }
                    break;
            }
        }
    }
}
