using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        RectTransform specialtyPanel;
        bool specialtyOpen;
        Text specialtyToggle;
        readonly Button[] pathButtons = new Button[3];
        readonly Button[] perks = new Button[12];
        readonly Text[] pathNames = new Text[3], titles = new Text[12], prices = new Text[12];
        readonly Color[] inks = { Mats.Hex("#285B95"), Mats.Hex("#75458D"), Mats.Hex("#905506") };
        static readonly string[] Effects =
        {
            "연결 거리 +0.025", "3연쇄부터 환호 +10%", "다른 색 연결 +18%", "6연쇄부터 환호 +25%",
            "연결 시간 +0.2초", "직접 발사 환호 +9%", "직접 연쇄 환호 +13%", "직접 쏜 도감 꽃 +60%",
            "손님당 초당 +0.03금", "자동 발사 환호 +12%", "도감당 +1% (최대 12%)", "두 모양 동시 개화 +80%"
        };

        void BuildSpecialties()
        {
            BuildWorkshop();
            var toggle = UiKit.Btn("Specialties",treePanel,Vector2.one,Vector2.one,
                new Vector2(-268,-26),new Vector2(250,50),"",21,out specialtyToggle);
            UiKit.Pigment(toggle.image,Mats.Hex("#DAEAE2"));
            UiKit.Pigment(specialtyToggle,PurchaseInk);
            toggle.onClick.AddListener(() => { workshopOpen = false; specialtyOpen = !specialtyOpen; hovered = null; });
            specialtyPanel = UiKit.Rect("SpecialtyPage",treePanel,Center,Center,new Vector2(0,-40),new Vector2(1600,760));
            for (int i=0;i<3;i++)
            {
                int row = i;
                float y = 216 - i*216;
                pathButtons[i] = UiKit.Btn("Path"+i,specialtyPanel,Center,Center,new Vector2(-660,y),
                    new Vector2(238,122),"",24,out pathNames[i]);
                pathButtons[i].onClick.AddListener(() => BuyRequested?.Invoke(Specialty.Roots[row]));
                UiKit.Pigment(pathNames[i],inks[i]);
                UiKit.Pigment(pathButtons[i].image,Color.white);
                for (int col=0;col<4;col++)
                {
                    int k = 4*i+col;
                    var id = UpgradeId.OrbitReach + k;
                    var def = UpgradeDefs.Get(id);
                    var b = UiKit.Btn(id.ToString(),specialtyPanel,Center,Center,new Vector2(-363+327*col,y),
                        new Vector2(300,174),"",26,out titles[k]);
                    perks[k] = b;
                    b.onClick.AddListener(() => BuyRequested?.Invoke(id));
                    titles[k].rectTransform.anchoredPosition = Vector2.up*46;
                    titles[k].rectTransform.sizeDelta = new Vector2(292,42);
                    UiKit.Pigment(b.image,Color.white);
                    UiKit.Pigment(titles[k],inks[i]);
                    UiKit.Label("Effect",b.transform,Center,Center,Vector2.zero,new Vector2(295,40),
                        19,TextAnchor.MiddleCenter,Color.white).text = Effects[k];
                    prices[k] = UiKit.Label("Price",b.transform,Center,Center,Vector2.down*46,new Vector2(295,40),
                        18,TextAnchor.MiddleCenter,Color.white);
                    UiKit.Pigment(prices[k],QuietInk);
                    if (i == 0)
                        UiKit.Label("Opening",specialtyPanel,Center,Center,new Vector2(-363+327*col,345),
                            new Vector2(300,38),21,TextAnchor.MiddleCenter,Color.white).text = "누적 환호 "+UiKit.Short(NightDefs.UnlockAt(def.UnlockNight));
                }
            }
            UiKit.Label("Rules",specialtyPanel,Center,Center,new Vector2(0,-354),new Vector2(1560,48),
                21,TextAnchor.MiddleCenter,Color.white).text = "한 단계당 표시된 효과가 더해집니다. 구매하면 그 주력으로 전환됩니다. 왼쪽에서 무료로 바꿀 수 있어요.";
            specialtyPanel.gameObject.SetActive(false);
        }

        bool RefreshSpecialties(Economy eco)
        {
            int available = 0;
            for (int k=0;k<perks.Length;k++) if (eco.CanBuy(UpgradeId.OrbitReach+k)) available++;
            specialtyToggle.text = specialtyOpen ? "←  불꽃 나무" :
                available > 0 ? $"주력 심화   +{available}  ›" : "주력 심화   ›";
            treeArea.gameObject.SetActive(!specialtyOpen && !workshopOpen);
            workshop.gameObject.SetActive(workshopOpen);
            specialtyPanel.gameObject.SetActive(specialtyOpen);
            RefreshWorkshop(eco);
            if (workshopOpen) return true;
            if (!specialtyOpen) return false;
            tooltip.gameObject.SetActive(false);
            routeButton.gameObject.SetActive(false);
            specialtyPanel.localScale = Vector3.one*Mathf.Min(1,(root.rect.width-40)/1600);
            treeGuide.text = "한 번에 한 주력의 효과만 적용됩니다. 다른 가지를 골라도 투자한 단계는 남습니다.";
            for (int i=0;i<3;i++)
            {
                var rootId = Specialty.Roots[i];
                bool known = eco.Levels[(int)rootId]>0;
                var style = Economy.StyleFor(rootId);
                bool selected = style == eco.Style;
                pathButtons[i].interactable = known;
                pathButtons[i].image.color = selected ? inks[i] : Color.Lerp(Color.white,inks[i],.11f);
                pathNames[i].color = selected ? Color.white : inks[i];
                pathNames[i].text = Economy.StyleName(style)+"\n"+(selected ? "사용 중" : known ? "주력 전환" : UpgradeDefs.Get(rootId).Name+" 필요");
            }
            for(int k=0;k<perks.Length;k++)
            {
                var id = UpgradeId.OrbitReach+k;
                var d = UpgradeDefs.Get(id);
                int lv = eco.Levels[(int)id];
                bool can = eco.CanBuy(id);
                bool open = eco.IsOpen(id);
                perks[k].interactable = can;
                perks[k].image.color = open ? Color.Lerp(Color.white,inks[k/4],lv>0?.17f:.06f) : new Color(.87f,.87f,.87f);
                titles[k].text = $"{d.Name}   {lv}/{d.Max}";
                prices[k].color = can ? PurchaseInk : open && !eco.IsMaxed(id) ? ShortfallInk : QuietInk;
                prices[k].text = lv == d.Max ? "완성" : eco.Standing < d.UnlockNight ? UiKit.Short(NightDefs.UnlockAt(d.UnlockNight)-eco.TotalCheers)+" 환호 남음" :
                    !open ? UpgradeDefs.Get(d.Parents[0]).Name+" 필요" : eco.IsMaxed(id) ? "누적 "+UiKit.Short(NightDefs.UnlockAt(d.NightOfLevel(lv)))+" 환호" :
                    can ? UiKit.Num(eco.NextCost(id))+"금으로 강화" : UiKit.Num(eco.NextCost(id)-eco.Gold)+"금 부족";
            }
            return true;
        }
    }
}
