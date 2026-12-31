using UnityEngine;
using UnityEngine.UI;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        Button starGate;
        public bool StarsOpen{get;private set;}
        public void Constellation(Economy eco)
        {
            if(sheet || eco.Spring.festivals<1)return;
            StarsOpen=true;
            PaperPanel("칠석 하늘");
            var s=eco.Spring;
            Type("Dust",sheet,new Vector2(0,337),new Vector2(1240,56),
                "별가루   "+s.Balance+" 개     ·     누적 "+s.earned+" 개     ·     환호 +"+(s.earned*10L)+"%     ·     새 축제에도 남아요",26,Ivory);
            for(int i=0;i<14;i++)
            {
                int k=i;
                bool lit=s.Has((StarGift)k);
                int row=i/5;
                float x=((i%5)-(row==2?1.5f:2))*309;
                float y=185-row*204+25*Mathf.Sin(i*1.5f);
                var p=new Vector2(x,y);
                if(i%5!=0)
                {
                    var d=new Vector2(309,25*(Mathf.Sin(i*1.5f)-Mathf.Sin((i-1)*1.5f)));
                    Box("Line",sheet,p-d*.5f,new Vector2(310,4),Ochre,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                }
                var b=ActionButton("Star "+i,sheet,p,new Vector2(287,164),"",lit?Ochre:Paper,Ink,()=>{
                    if(s.Unlock(k)){CloseStitch();Constellation(eco);}
                });
                b.interactable=!lit && s.Balance>=SpringState.Prices[i];
                Type("Name",b.transform,Vector2.up*44,new Vector2(265,50),SpringState.Names[i],30,Ink,TextAnchor.MiddleCenter,true);
                Type("Detail",b.transform,Vector2.zero,new Vector2(265,47),SpringState.Detail[i],20,Ink);
                Type("Cost",b.transform,Vector2.down*48,new Vector2(260,40),lit?"별이 빛나요":"별가루 "+SpringState.Prices[k]+"개",22,Blue);
            }
            ActionButton("Back",sheet,new Vector2(0,-440),new Vector2(280,68),"벚나무로",Rose,Ivory,CloseStitch);
        }
    }
}