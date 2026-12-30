using UnityEngine;
using UnityEngine.UI;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        readonly Image[] lamps=new Image[10], fish=new Image[5];
        Image wish1,wish2,ferry,mist,wake;
        void River(GameSim sim,PerfSpace space)
        {
            if(!wish1)
            {
                Image Mark(string title)
                {
                    var mark=Box(title,skyLayer,Vector2.zero,Vector2.one*92,Pink,UiKit.Ring);
                    Type(title,mark.transform,Vector2.zero,new Vector2(120,48),title,24,Ivory).gameObject.AddComponent<Shadow>();
                    return mark;
                }
                wish1=Mark("소원");wish2=Mark("소원");
                for(int i=0;i<lamps.Length;i++)
                {
                    var lamp=lamps[i]=Box("Lantern",skyLayer,Vector2.zero,new Vector2(16,23),Mats.Hex("#FFBE62"),UiKit.Round);
                    Box("Flame",lamp.transform,Vector2.up*4,Vector2.one*9,Ivory,UiKit.Circle);
                    Box("Light",lamp.transform,Vector2.down*17,new Vector2(54,72),new Color(1,.48f,.19f,.55f),UiKit.SoftDot);
                }
                ferry=Box("Ferry",skyLayer,Vector2.zero,new Vector2(90,14),Ink,UiKit.Round);
                Box("Awning",ferry.transform,Vector2.up*15,new Vector2(56,20),Ochre,UiKit.Round);
                Box("Roof",ferry.transform,Vector2.up*26,new Vector2(72,7),Ink,UiKit.Stroke);
                mist=Box("Fog",skyLayer,Vector2.zero,new Vector2(1600,92),new Color(.78f,.75f,1,.23f),UiKit.SoftDot);
                wake=Box("Waves",skyLayer,Vector2.zero,Vector2.one,Ivory,UiKit.Ring);
                for(int i=0;i<5;i++)fish[i]=Box("Fish",skyLayer,Vector2.zero,new Vector2(15,7),Ivory,UiKit.Circle);
            }
            void At(Image im,bool active,Vector2 pos)
            {
                im.gameObject.SetActive(active);
                if(active)im.rectTransform.anchoredPosition=pos;
            }
            Vector2 Water(double u)=>new Vector2(Place(space,u,0).x,root.rect.height*-.235f);
            At(wish1,sim.Wish1.Open,Place(space,sim.Wish1.X,sim.Wish1.Y));
            At(wish2,sim.Wish2.Open,Place(space,sim.Wish2.X,sim.Wish2.Y));
            At(ferry,sim.Eco.Enabled(UpgradeId.Ferry),Water(sim.FerryX));
            At(mist,sim.Eco.Enabled(UpgradeId.Fog),Water(.5));
            At(wake,sim.Tick<sim.WaveUntil,Water(sim.PondX));
            wake.rectTransform.sizeDelta=new Vector2(320,42)*Mathf.Clamp01(1-(sim.WaveUntil-sim.Tick)/90f);
            for(int i=0;i<5;i++)
            {
                float t=(sim.FishUntil-sim.Tick)/72f-i*.08f;
                At(fish[i],t>0,Water(sim.PondX+.03*i)+Vector2.up*(44*Mathf.Sin(t*3.14f)));
            }
            for(int i=0;i<10;i++)
            {
                bool rising=sim.Tick<sim.RiseUntil;
                bool lit=i<sim.Lamps.Count;
                var pos=Water(lit ? sim.Lamps[i] : .14+i*.08);
                if(sim.Eco.Enabled(UpgradeId.Parade))pos.x+=48*Mathf.Sin(sim.Tick*.012f);
                if(rising)pos.y+=280*(1-(sim.RiseUntil-sim.Tick)/180f);
                At(lamps[i],lit || rising,pos);
            }
        }
    }
}
