using UnityEngine;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        static readonly Color Indigo=Mats.Hex("#232547"),Flame=Mats.Hex("#FFD078");
        static void LanternIcon(Transform p,Vector2 pos)
        {
            Box("Glow",p,pos,Vector2.one*150,new Color(1,.56f,.21f,.4f),UiKit.SoftDot);
            Box("Silk",p,pos,new Vector2(54,84),Red,UiKit.Round);
            Box("Blue",p,pos+Vector2.down*18,new Vector2(54,45),Blue,UiKit.Round);
            for(int i=-1;i<=1;i++)Box("Rib",p,pos+Vector2.right*13*i,new Vector2(2,80),Flame);
            foreach(int sign in new[]{-1,1})Box("Cap",p,pos+Vector2.up*42*sign,new Vector2(36,8),Ink);
        }
        static void Icon(Transform p,UpgradeId id,int phase)
        {
            if(id==UpgradeId.Strand || id==UpgradeId.WishBalloon){LanternIcon(p,Vector2.zero);return;}
            if(id==UpgradeId.MoonPin)
            {
                Box("Halo",p,Vector2.zero,Vector2.one*190,new Color(1,.77f,.3f,.27f),UiKit.SoftDot);
                Box("Full",p,Vector2.zero,Vector2.one*102,Ivory,UiKit.Circle);
                if(phase<2)Box("Crescent",p,new Vector2(21+24*phase,8),Vector2.one*96,new Color(.18f,.17f,.33f,1),UiKit.Circle);
                return;
            }
            if(id==UpgradeId.Kite)
            {
                var kite=Box("Kite",p,Vector2.zero,new Vector2(76,96),Ivory);
                kite.rectTransform.localRotation=Quaternion.Euler(0,0,11);
                for(int i=-1;i<=1;i+=2)Box("Panel",kite.transform,Vector2.up*32*i,new Vector2(76,31),i>0?Blue:Red);
                Box("Eye",kite.transform,Vector2.zero,Vector2.one*32,Indigo,UiKit.Circle);
                return;
            }
            if(id==UpgradeId.CurtainLight)
            {
                for(int j=-5;j<=5;j++)Box("Curtain",p,new Vector2(j*8,12*Mathf.Sin(j*.7f)),new Vector2(12,94),Pink,UiKit.SoftDot);
                return;
            }
            for(int j=-1;j<=1;j++)
                Box("Wing",p,new Vector2(34*j,11*Mathf.Abs(j)),new Vector2(48,14),Ivory,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,j*32);
        }
        static void Illustration(Transform parent,UpgradeId id,Color ink)
        {
            var p=Box("Diorama",parent,Vector2.up*142,new Vector2(389,245),Indigo).transform;
            for(int i=0;i<26;i++)
                Box("Dust",p,new Vector2(174*Mathf.Cos(8*i),105*Mathf.Sin(49*i)),Vector2.one*3,Ivory,UiKit.Circle);
            if(id==UpgradeId.Sketch)
            {
                foreach(var d in HangulDots.Write("봄"))
                    Box("Star",p,new Vector2((float)(d.x-.486)*1190,(float)(d.y-.586)*585),Vector2.one*8,Ivory,UiKit.Circle);
                return;
            }
            bool rope=id==UpgradeId.Rope;
            for(int i=0;i<96;i++)
            {
                float t=i*2*Mathf.PI/96;
                var pos=rope?new Vector2(-153+13.2f*(i%24),80-21*Mathf.Sin((i%24)*.136f)-i/24*(21+i%11*3)):
                    new Vector2(48,12)+new Vector2(Mathf.Sin(t),Mathf.Cos(t))*(80+4*Mathf.Sin(43*t));
                if(id!=UpgradeId.Sparkler && !rope)pos=new Vector2(140*Mathf.Sin(3*t),97*Mathf.Sin(t*2));
                Box("Ember",p,pos,new Vector2(5,rope?9:5),i%3==0?Pink:Flame,UiKit.Circle);
            }
            if(!rope)
            {
                Box("Child",p,new Vector2(-114,-89),new Vector2(56,59),ink,UiKit.Circle);
                Box("Face",p,new Vector2(-110,-55),Vector2.one*48,Flame,UiKit.Circle);
                Box("Hair",p,new Vector2(-115,-42),new Vector2(54,30),Ink,UiKit.Circle);
                Box("Stick",p,new Vector2(-61,-57),new Vector2(98,6),Flame,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,23);
            }
        }
    }
}