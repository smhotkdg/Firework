using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        public event System.Action<int> PatternSelected;
        bool workshopOpen;
        RectTransform workshop;
        Text workshopToggle, patternGoal;
        readonly Button[] craftButtons = new Button[4], designs = new Button[12];
        readonly Text[] craftLabels = new Text[4], designLabels = new Text[12];
        readonly string[] craftEffects = { "모든 환호 +3%", "직접 발사 환호 +5.5%", "자동 발사 환호 +5%", "관객당 초당 +0.02금" };
        int pinned;

        void BuildWorkshop()
        {
            var toggle = UiKit.Btn("Workshop",treePanel,Vector2.one,Vector2.one,
                new Vector2(-536,-26),new Vector2(190,50),"",21,out workshopToggle);
            UiKit.Pigment(toggle.image,Mats.Hex("#E8E1F3"));
            UiKit.Pigment(workshopToggle,inks[1]);
            toggle.onClick.AddListener(() => { specialtyOpen = false; workshopOpen = !workshopOpen; hovered = null; });
            workshop = UiKit.Rect("WorkshopPage",treePanel,Center,Center,new Vector2(0,-40),new Vector2(1600,760));
            for (int i=0;i<4;i++)
            {
                var id = UpgradeId.Prism+i;
                var button = UiKit.Btn(id.ToString(),workshop,Center,Center,new Vector2((i-1.5f)*390,217),
                    new Vector2(360,196),"",24,out craftLabels[i]);
                craftButtons[i] = button;
                button.onClick.AddListener(() => BuyRequested?.Invoke(id));
                UiKit.Pigment(button.image,Color.white);
                UiKit.Pigment(craftLabels[i],inks[i%3]);
            }
            patternGoal = UiKit.Label("Progress",workshop,Center,Center,new Vector2(0,40),
                new Vector2(1560,64),28,TextAnchor.MiddleCenter,Color.white);
            for (int i=0;i<designs.Length;i++)
            {
                int p = i+1;
                var b = UiKit.Btn("Pattern"+p,workshop,Center,Center,new Vector2((i%6-2.5f)*260,-78-140*(i/6)),
                    new Vector2(236,112),"",22,out designLabels[i]);
                designs[i] = b;
                UiKit.Pigment(b.image,Color.white);
                UiKit.Pigment(designLabels[i],QuietInk);
                b.onClick.AddListener(() => PatternSelected?.Invoke(pinned==p ? 0 : p));
            }
            UiKit.Label("Hint",workshop,Center,Center,new Vector2(0,-345),new Vector2(1560,50),
                21,TextAnchor.MiddleCenter,Color.white).text = "직접 쏜 불꽃에 도안이 더해집니다. 도안을 누르면 고정하고, 다시 누르면 최신 도안을 따라갑니다.";
            workshop.gameObject.SetActive(false);
        }

        void RefreshWorkshop(Economy eco)
        {
            int available = 0;
            for (int i=0;i<4;i++) if (eco.CanBuy(UpgradeId.Prism+i)) available++;
            workshopToggle.text = workshopOpen ? "기본 트리로" : available>0 ? $"불꽃 공방  +{available}" : "불꽃 공방";
            if (!workshopOpen) return;
            tooltip.gameObject.SetActive(false);
            routeButton.gameObject.SetActive(false);
            workshop.localScale = Vector3.one*Mathf.Min(1,(root.rect.width-40)/1600);
            treeGuide.text = "누적 환호가 늘수록 공방의 강화 한도가 올라갑니다. 효과는 한 단계마다 더해집니다.";
            for (int i=0;i<4;i++)
            {
                var id = UpgradeId.Prism+i;
                var d = UpgradeDefs.Get(id);
                int lv = eco.Levels[(int)id];
                bool buy = eco.CanBuy(id);
                craftButtons[i].interactable = buy;
                craftButtons[i].image.color = buy ? Mats.Hex("#DAEAE2") : Color.white;
                string cost = lv>=d.Max ? "완성" : lv>=eco.WorkshopCap ? "누적 환호 "+UiKit.Short(Economy.WorkshopGoal(lv)) :
                    buy ? UiKit.Short(eco.NextCost(id))+"금으로 강화" : UiKit.Short(eco.NextCost(id)-eco.Gold)+"금 부족";
                craftLabels[i].text = $"{d.Name}   {lv}/{d.Max}\n{craftEffects[i]}\n\n{cost}";
            }
            pinned = eco.ChosenPattern;
            int count = eco.Patterns;
            patternGoal.text = $"도안  {count}/12     ·     공방 합계  {eco.Craft}단계" +
                (count<12 ? $"     ·     {12-eco.Craft%12}단계 더 올리면  {Economy.PatternNames[count+1]}" : "     ·     모든 도안 수집");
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
