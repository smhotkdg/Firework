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
            patternStrip = UiKit.Rect("Patterns",treePanel,new Vector2(.5f,0),new Vector2(.5f,0),
                new Vector2(0,16),new Vector2(1824,114));
            patternGoal = UiKit.Label("Progress",patternStrip,Center,Center,new Vector2(0,39),
                new Vector2(1824,36),21,TextAnchor.MiddleCenter,Color.white);
            for (int i=0;i<designs.Length;i++)
            {
                int p = i+1;
                var b = UiKit.Btn("Pattern"+p,patternStrip,Center,Center,new Vector2((i-5.5f)*152,-19),
                    new Vector2(140,70),"",19,out designLabels[i]);
                designs[i] = b;
                UiKit.Pigment(b.image,Color.white);
                UiKit.Pigment(designLabels[i],QuietInk);
                b.onClick.AddListener(() => PatternSelected?.Invoke(pinned==p ? 0 : p));
            }
        }

        void RefreshPatterns(Economy eco)
        {
            patternStrip.gameObject.SetActive(hovered==null);
            if (hovered!=null) return;
            patternStrip.localScale = Vector3.one*Mathf.Min(1,(root.rect.width-40)/1824);
            pinned = eco.ChosenPattern;
            int count = eco.Patterns;
            patternGoal.text = $"직접 발사 도안  {count}/12     ·     공방 합계  {eco.Craft}단계" +
                (count<12 ? $"     ·     {12-eco.Craft%12}단계 더 올리면  {Economy.PatternNames[count+1]}" : "     ·     모든 도안 수집") +
                "     /     도안 클릭으로 고정 · 다시 클릭하면 최신 도안";
            for (int i=0;i<designs.Length;i++)
            {
                int p=i+1;
                bool selected = eco.Pattern==p;
                designs[i].interactable = p<=count;
                designs[i].image.color = selected ? inks[1] : Color.white;
                designLabels[i].color = selected ? Color.white : p<=count ? inks[1] : QuietInk;
                designLabels[i].text = Economy.PatternNames[p]+"\n"+(selected ? pinned==0 ? "최신 적용" : "고정 중" :
                    p<=count ? "선택" : $"합계 {12*p}단계");
            }
        }
    }
}
