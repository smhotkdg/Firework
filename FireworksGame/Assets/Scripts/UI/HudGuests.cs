using UnityEngine;
using UnityEngine.UI;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        RectTransform skyLayer;
        Image meteor, full, cloud, tail;
        Text orders;
        RectTransform galaxy;
        Vector2 Place(PerfSpace space,double u,double v) =>
            Vector2.Scale(space.SkyToViewport(u,v)-Vector2.one*.5f,root.rect.size);

        public void Guests(GameSim sim,PerfSpace space,bool show)
        {
            if(!skyLayer)
            {
                skyLayer=UiKit.Rect("Sky guests",root,Center,Center,Vector2.zero,Vector2.zero);
                skyLayer.SetAsFirstSibling();
                meteor=Box("Meteor",skyLayer,Vector2.zero,Vector2.one*28,Ivory,Flower);
                tail=Box("Tail",meteor.transform,new Vector2(-74,22),new Vector2(160,9),Ivory,UiKit.Stroke);
                tail.rectTransform.localRotation=Quaternion.Euler(0,0,-16);
                full=Box("Moon halo",skyLayer,Vector2.zero,Vector2.one*100,Ivory,UiKit.Ring);
                Box("Moon",full.transform,Vector2.zero,Vector2.one*78,Ivory,UiKit.Circle);
                cloud=Box("Cloud",skyLayer,Vector2.zero,new Vector2(250,116),Ivory,UiKit.SoftDot);
                for(int i=-1;i<=1;i++)
                    Box("Mist",cloud.transform,new Vector2(66*i,23-32*i*i),new Vector2(170,105),
                        new Color(1,.91f,.9f,.17f),UiKit.SoftDot);
                galaxy=UiKit.Rect("Milky Way",skyLayer,Center,Center,Vector2.zero,Vector2.zero);
                for(int k=0;k<90;k++)
                {
                    float x=(k-45)*18;
                    Box("Dust",galaxy,new Vector2(x,170+90*Mathf.Sin(x*.005f)+42*Mathf.Sin(k*3.47f)),
                        Vector2.one*(3+k%6),new Color(.8f,.85f,1,.45f),UiKit.SoftDot);
                }
                orders=Type("Market",skyLayer,Vector2.zero,new Vector2(520,55),"",24,Ivory);
                orders.gameObject.AddComponent<Shadow>();
            }
            skyLayer.gameObject.SetActive(show);
            if(!show)return;
            void Move(Image im,SkyGuest g)
            {
                im.gameObject.SetActive(g.Open);
                if(g.Open)im.rectTransform.anchoredPosition=Place(space,g.X,g.Y);
            }
            galaxy.gameObject.SetActive(sim.Eco.Enabled(UpgradeId.Milky));
            River(sim,space);
            Sparks(sim,space);
            Move(meteor,sim.Meteor);Move(full,sim.Moon);Move(cloud,sim.Cloud);
            cloud.color=(sim.CloudTint.HasValue ? ShellDefs.MainColor(sim.CloudTint.Value):Ivory)*new Color(1,1,1,.48f);
            orders.rectTransform.anchoredPosition=new Vector2(0,root.rect.height*.39f);
            orders.text=sim.Request>0 ? "신청곡   "+UpgradeDefs.Get(UpgradeId.Saturn+sim.Request-1).Name+
                "    "+((sim.RequestUntil-sim.Tick+59)/60)+"초" : sim.Concert ? "대합주" : "";
        }
    }
}
