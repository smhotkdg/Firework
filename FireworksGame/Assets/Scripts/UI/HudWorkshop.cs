using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        public event System.Action<int> PatternSelected;
        RectTransform patternStrip;
        Text patternGoal;
        readonly Button[] designs = new Button[12];
        readonly Text[] designLabels = new Text[12];
        readonly string[] craftEffects = { "모든 환호 +3%", "직접 발사 환호 +5.5%", "자동 발사 환호 +5%", "관객당 초당 +0.02금" };
        int pinned;

        void BuildPatterns()
        {
            patternStrip=UiKit.Rect("Patterns",treePanel,new Vector2(0,0),new Vector2(0,0),new Vector2(12,8),new Vector2(1400,72));
            for(int i=0;i<12;i++)
            {
                int p=i+1;
                designs[i]=SpringUI.ActionButton("Pattern"+p,patternStrip,new Vector2((i-5.5f)*116,0),new Vector2(112,60),
                    Economy.PatternNames[p],SpringUI.Ivory,SpringUI.Ink,()=>PatternSelected?.Invoke(pinned==p?0:p));
                designLabels[i]=designs[i].GetComponentInChildren<Text>();
            }
        }

        void RefreshPatterns(Economy eco)
        {
            pinned=eco.ChosenPattern;
            patternStrip.gameObject.SetActive(eco.Patterns>0);
            patternStrip.localScale=Vector3.one*Mathf.Min(1,(root.rect.width-510)/1400);
            for(int i=0;i<12;i++)
            {
                designs[i].gameObject.SetActive(i<eco.Patterns);
                bool current=eco.Pattern==i+1;
                designs[i].image.color=current?SpringUI.Rose:SpringUI.Ivory;
                designLabels[i].color=current?SpringUI.Ivory:SpringUI.Ink;
            }
        }
    }
}
