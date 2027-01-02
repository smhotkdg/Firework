using UnityEngine;
using UnityEngine.UI;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        readonly System.Collections.Generic.List<Image> marks=new System.Collections.Generic.List<Image>();
        int pen;
        void Mark(Vector2 pos,Vector2 size,Color color,Sprite sprite,float angle=0)
        {
            if(pen==marks.Count)marks.Add(Box("Silk",skyLayer,pos,size,color,sprite));
            var im=marks[pen++];
            im.enabled=true;im.sprite=sprite;im.color=color;
            im.rectTransform.anchoredPosition=pos;im.rectTransform.sizeDelta=size;
            im.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }
        void Thread(Vector2 from,Vector2 to,Color c,float thickness=3)
        {
            var d=to-from;
            Mark((from+to)*.5f,new Vector2(d.magnitude,thickness),c,UiKit.Stroke,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        void Sparks(GameSim sim,PerfSpace space)
        {
            pen=0;
            var e=sim.Eco;
            var state=e.Spring;
            Vector2 At(Ornament o)=>Place(space,o.x,o.y);
            var fade=new Color(1,.77f,.49f,.52f);
            Vector2 prev=default;
            foreach(var o in state.stars)
            {
                if(e.Enabled(UpgradeId.Link) && prev!=default)Thread(prev,At(o),fade);
                Mark(At(o),Vector2.one*14,fade,Flower);prev=At(o);
            }
            foreach(var o in state.decor)
            {
                var p=At(o);
                var tint=fade;
                if(ChainJudge.Dist(sim.CursorX,sim.CursorY,o.x,o.y)<.13)tint.a=.12f;
                switch(o.id)
                {
                    case UpgradeId.MoonPin:
                        Mark(p,Vector2.one*92,tint,UiKit.Circle);
                        if(state.moonStyle<2)Mark(p+Vector2.right*(18+state.moonStyle*20),Vector2.one*86,new Color(.1f,.1f,.22f,tint.a*1.5f),UiKit.Circle);
                        break;
                    case UpgradeId.Kite:
                        Mark(p,new Vector2(44,53),tint,null,40);Thread(p,p+new Vector2(-60,-120),tint);break;
                    case UpgradeId.Strand:
                        Thread(p+Vector2.left*162,p+Vector2.right*162,tint);
                        for(int j=-2;j<=2;j++)Mark(p+new Vector2(j*70,-15),new Vector2(19,30),tint,UiKit.Round);
                        break;
                    case UpgradeId.CurtainLight:
                        for(int j=-10;j<=10;j++)Mark(p+new Vector2(j*12,Mathf.Sin(sim.Tick*.02f+j*.34f)*18),
                            new Vector2(23,170),new Color(.46f,.83f,1,tint.a*.45f),UiKit.SoftDot);break;
                    case UpgradeId.WishBalloon:Mark(p+Vector2.up*(20*Mathf.Sin(sim.Tick*.012f)),new Vector2(36,55),tint,UiKit.Round);break;
                    case UpgradeId.Crane:
                        for(int j=-2;j<=2;j++)
                        {
                            var q=p+new Vector2(j*46,Mathf.Abs(j)*15);
                            Thread(q,q+new Vector2(-18,14),tint,7);Thread(q,q+new Vector2(18,14),tint,7);
                        }
                        break;
                }
            }
            prev=default;
            foreach(var o in sim.Trace)
            {
                if(prev!=default)Thread(prev,At(o),Ochre,5);
                Mark(At(o),Vector2.one*12,Ivory,Flower);prev=At(o);
            }
            if(sim.Tick<sim.LoopUntil)Mark(Place(space,.5,.5),Vector2.one*310,fade,UiKit.Ring);
            if(e.Enabled(UpgradeId.Rope))
                for(int i=0;i<3;i++)
                {
                    Vector2 mid=Place(space,sim.RopeX(i),.045);
                    bool lit=sim.Ropes[i]>sim.Tick;
                    Thread(mid+Vector2.left*183,mid+Vector2.right*183,lit?Ochre:fade,5);
                    if(lit)for(int k=0;k<56;k++)
                    {
                        float t=((sim.Tick+k*47)%90)/90f;
                        Mark(mid+new Vector2(169*Mathf.Sin(k*42)+t*18,-175*t*t),new Vector2(5,6+17*t),
                            Color.Lerp(Ivory,new Color(1,.36f,.04f,.2f),t),UiKit.SoftDot,-8);
                    }
                }
            if(e.Enabled(UpgradeId.Geyser))for(int i=0;i<48;i++)
            {
                float t=(sim.Tick+i*31)%60/60f;
                Mark(Place(space,i%2==0?.18:.82,0)+new Vector2(Mathf.Sin(i*17)*55*t,-135+640*t*(1-t)),
                    Vector2.one*10,Ochre,UiKit.SoftDot);
            }
            if(e.Enabled(UpgradeId.Spinner))Mark(new Vector2(520*Mathf.Sin(sim.Tick*.025f),-275),Vector2.one*40,Ochre,Flower,sim.Tick*9);
            if(sim.Smoke.Open)
            {
                var p=Place(space,sim.Smoke.X,sim.Smoke.Y);
                var c=ShellDefs.MainColor(sim.SmokeColor);c.a=.29f;
                Mark(p,new Vector2(460,270),c,UiKit.SoftDot);
                if(e.Enabled(UpgradeId.HaloMist))Mark(p,Vector2.one*180,c,UiKit.Ring);
            }
            if(sim.Season(0))Mark(Place(space,PetalRound.U(sim.Tick/PetalRound.Period),PetalRound.V(sim.Tick/PetalRound.Period)),Vector2.one*58,Pink,Flower);
            if(sim.Season(4))Mark(Place(space,.72,.73),Vector2.one*290,fade,UiKit.Ring);
            if(sim.Season(1)||sim.Season(3)||sim.Season(0))
                for(int j=0;j<48;j++)
                {
                    float t=(sim.Tick*(sim.Season(1)?4:1)+j*97)%360/360f;
                    var p=Place(space,(j*.413+.05*Mathf.Sin(t*7))%1,1-t);
                    Mark(p,sim.Season(1)?new Vector2(2,30):Vector2.one*10,
                        sim.Season(0)?Pink:new Color(.85f,.92f,1,.42f),sim.Season(0)?Flower:UiKit.SoftDot);
                }
            if(sim.InkCount>0)
            {
                var offset=Vector2.up*root.rect.height*.09f;
                for(int k=0;k<sim.InkCount;k++)
                    Mark(At(sim.Letters[k])+offset,Vector2.one*13,Indigo,UiKit.Circle);
                for(int k=0;k<sim.InkCount;k++)
                    Mark(At(sim.Letters[k])+offset,Vector2.one*9,Ivory,UiKit.Circle);
            }
            for(int j=1;j<sim.SketchPoints.Count;j++)Thread(At(sim.SketchPoints[j-1]),At(sim.SketchPoints[j]),Pink);
            if(sim.Challenge.Open)Mark(Place(space,.74,.52),Vector2.one*123,Pink,UiKit.Ring);
            for(int i=pen;i<marks.Count;i++)marks[i].enabled=false;
        }
    }
}
