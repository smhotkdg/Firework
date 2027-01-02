using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        static readonly Color[] BranchCol={ Red,Ochre,Teal,Blue,Rose };
        static readonly Color QuietInk=Grey;
        sealed class NodeView
        {
            public UpgradeDef def;
            public RectTransform rt;
            public Image fill, petals, selection, dot, bloom;
            public Text label, question;
            public int state, prior=-1;
            public float opening=-10, reveal=-10;
            public Image[] fall=new Image[5];
            public List<Brush> lines=new List<Brush>();
        }
        readonly List<NodeView> nodes=new List<NodeView>();
        RectTransform treeArea,treePanel,previewWindow,side;
        Text treeGold,treeNotice,treeGuide,tipTitle,tipBody,tipCost;
        NodeView hovered,selected,held;
        float noticeUntil,holdTime,previewAt=-1;
        bool sustained,dragged;
        Economy lastEco;
        Button buyFlower;
        public bool DrawerOpen { get; private set; }
        public Vector2 WindowPoint => RectTransformUtility.WorldToScreenPoint(null,previewWindow.position);
        public bool PreviewReady => DrawerOpen && Time.unscaledTime>=previewAt;
        void TreeNotice(string msg)
        {
            treeNotice.text=msg; noticeUntil=Time.unscaledTime+2.4f;
        }

        static Brush Stroke(Transform parent)
        {
            var rt=UiKit.Rect("Ink",parent,Center,Center,Vector2.zero,new Vector2(9000,9000));
            var stroke=rt.gameObject.AddComponent<Brush>();stroke.raycastTarget=false;return stroke;
        }

        void BuildTree()
        {
            treePanel=UiKit.Rect("Tree",root,Center,Center,Vector2.zero,Vector2.zero);
            treePanel.anchorMin=Vector2.zero;treePanel.anchorMax=Vector2.one;
            var left=Box("Paper",treePanel,Vector2.zero,Vector2.zero,Paper).rectTransform;
            left.anchorMin=Vector2.zero;left.anchorMax=Vector2.one;left.offsetMin=Vector2.zero;left.offsetMax=new Vector2(-480,0);
            left.GetComponent<Image>().raycastTarget=true;
            var fiber=Box("Fiber",left,Vector2.zero,Vector2.zero,Color.white,Fiber).rectTransform;
            fiber.anchorMin=Vector2.zero;fiber.anchorMax=Vector2.one;
            side=UiKit.Rect("Side",treePanel,new Vector2(1,.5f),new Vector2(.5f,.5f),new Vector2(-240,0),new Vector2(480,1080));
            void Panel(float x,float y,float w,float h,Color c)
            {
                Box("Paper",side,new Vector2(x,y),new Vector2(w,h),c).raycastTarget=true;
            }
            Panel(0,484,480,112,Paper);Panel(0,-205,480,670,Paper);
            Panel(-225,279,30,298,Paper);Panel(225,279,30,298,Paper);
            previewWindow=UiKit.Rect("Window",side,Center,Center,new Vector2(0,279),new Vector2(420,298));
            Color wood=Mats.Hex("#5A3830");
            foreach(int sign in new[]{-1,1})
            {
                Panel(0,279+sign*143,430,16,wood);
                Panel(sign*207,279,14,290,wood);
                Panel(sign*143,279,5,290,wood);
                Panel(0,279+sign*76,414,5,wood);
            }
            Box("Coin",side,new Vector2(-202,480),new Vector2(38,38),Ochre,UiKit.Circle);
            Box("Hole",side,new Vector2(-202,480),new Vector2(13,13),Ivory);
            treeGold=Type("Gold",side,new Vector2(-91,480),new Vector2(170,54),"",24,Ink,TextAnchor.MiddleLeft);
            ActionButton("Close",side,new Vector2(115,480),new Vector2(208,60),"강가로 돌아가기",Ink,Ivory,()=>TagClicked?.Invoke());
            Panel(0,-102,416,414,Ivory);
            tipTitle=Type("Name",side,new Vector2(0,52),new Vector2(350,60),"",36,Rose,TextAnchor.MiddleLeft,true);
            tipBody=Type("Effect",side,new Vector2(0,-68),new Vector2(350,170),"",23,Ink,TextAnchor.UpperLeft);
            tipBody.horizontalOverflow=HorizontalWrapMode.Wrap;
            tipCost=Type("Price",side,new Vector2(0,-183),new Vector2(360,58),"",21,Grey,TextAnchor.MiddleLeft);
            buyFlower=ActionButton("Purchase",side,new Vector2(0,-256),new Vector2(358,66),"꽃 피우기",Rose,Ivory,()=>Purchase(selected));
            treeGuide=Type("Sub",left,new Vector2(0,480),new Vector2(610,56),"",22,Grey,TextAnchor.MiddleLeft);
            var title=Type("Title",left,Vector2.zero,new Vector2(182,74),"벚나무",46,Ink,TextAnchor.MiddleLeft,true);
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=Vector2.up;
            title.rectTransform.anchoredPosition=new Vector2(140,-60);
            treeNotice=Type("Notice",left,new Vector2(0,-497),new Vector2(1120,65),"",22,Rose);
            ActionButton("Decorate",side,new Vector2(0,161),new Vector2(214,48),"하늘 수놓기",wood,Ivory,()=>OpenSky?.Invoke());
            var pane=Box("Open sky",previewWindow,Vector2.up*20,new Vector2(389,209),Color.clear);
            pane.raycastTarget=true;
            Listen(pane.gameObject,EventTriggerType.PointerClick,p=>OpenSky?.Invoke());
            starGate=ActionButton("Stars",side,new Vector2(0,-416),new Vector2(352,60),"칠석 하늘",Blue,Ivory,()=>Constellation(lastEco));
            BuildMap();
            BuildPatterns();
            var layer=UiKit.Rect("Branches",treeArea,Center,Center,Vector2.zero,Vector2.zero);
            Stroke(layer).Draw(new Vector2(-58,-1860),Vector2.zero,221,Ink);
            Stroke(layer).Draw(new Vector2(19,-234),Vector2.zero,108,Ink);
            foreach(var d in UpgradeDefs.All)
            {
                var v=new NodeView {def=d};
                nodes.Add(v);
                var pos=TreePosition(d.Id);
                v.rt=UiKit.Rect("Node "+d.Id,treeArea,Center,Center,pos,new Vector2(76,76));
                for(int i=0;i<Mathf.Max(1,d.Parents.Length);i++) v.lines.Add(Stroke(layer));
                v.selection=Box("Selected",v.rt,Vector2.zero,Vector2.one*92,Blue,UiKit.Ring);
                v.fill=Box("Fill",v.rt,Vector2.zero,Vector2.one*76,Rose,Flower);
                v.fill.raycastTarget=true;
                v.petals=Box("Bloom",v.rt,Vector2.zero,Vector2.one*67,Ivory,Flower);
                v.dot=Box("Heart",v.rt,Vector2.zero,Vector2.one*12,Ink,UiKit.Circle);
                v.bloom=Box("Twig",v.rt,Vector2.zero,Vector2.one*26,Pink,Flower);
                v.question=Type("Bud",v.rt,Vector2.zero,Vector2.one*46,"?",25,Grey);
                for(int j=0;j<v.fall.Length;j++)v.fall[j]=Box("Petal",v.rt,Vector2.zero,new Vector2(11,20),Pink,Bud);
                v.label=Type("Label",v.rt,new Vector2(0,-60),new Vector2(143,47),"",20,Ink);
                var b=v.fill.gameObject.AddComponent<Button>(); b.transition=Selectable.Transition.None;
                b.onClick.AddListener(()=>{ if(!dragged&&!sustained) SelectNode(v); dragged=sustained=false; });
                Listen(b.gameObject,EventTriggerType.PointerEnter,p=>hovered=v);
                Listen(b.gameObject,EventTriggerType.PointerExit,p=>{if(hovered==v) hovered=null;held=null;});
                Listen(b.gameObject,EventTriggerType.PointerDown,p=>{held=v;dragged=sustained=false;holdTime=Time.unscaledTime+.55f;});
                Listen(b.gameObject,EventTriggerType.PointerUp,p=>held=null);
                Listen(b.gameObject,EventTriggerType.Drag,p=>{dragged=true;held=null;PanMap(LocalPoint(p.position)-LocalPoint(p.position-p.delta));});
            }
            treePanel.gameObject.SetActive(false);
        }

        public void OpenDrawer(bool open)
        {
            DrawerOpen=open;treePanel.gameObject.SetActive(open);
            hovered=held=selected=null;noticeUntil=0;dragged=sustained=false;
            if(!open)return;
            treePanel.SetAsLastSibling();SetHidden(false);tagButton.gameObject.SetActive(false);
            toastTime=99;follow=true;treeZoom=1;treePan=Vector2.zero;
            fitTarget=Vector2.zero;
            foreach(var n in nodes){n.prior=-1;n.opening=n.reveal=-10;}
            if(lastEco!=null){RefreshDrawer(lastEco,lastEco.Night);fitStart=-1;RefreshDrawer(lastEco,lastEco.Night);}
        }

        void SelectNode(NodeView v)
        {
            if(v.state==0)return;
            bool repeat=selected==v;
            selected=v;
            Details(lastEco,v);
            var id=v.def.Id;
            if(repeat || (v.prior>0 && Switchable(id)))Purchase(v);
        }
        bool Switchable(UpgradeId id)=>UpgradeDefs.Get(id).Selectable || Economy.StyleFor(id)!=PathStyle.None || UpgradeDefs.IsShow(id);
        void Purchase(NodeView v)
        {
            if(v==null || v.state<2 || !lastEco.IsOpen(v.def.Id))return;
            previewAt=Time.unscaledTime+(v.prior>0 ? .12f : .8f);
            BuyRequested?.Invoke(v.def.Id);
        }

        // 0 hidden, 1 anonymous bud, 2 open, 3 owned.
        public static int Disclosure(Economy e,UpgradeDef d)
        {
            if(!e.Spring.Visible(d.Id)|| !e.Known(d.Id))return 0;
            if(e.Levels[(int)d.Id]>0)return 3;
            if(e.IsOpen(d.Id))return 2;
            if(e.Spring.Has(StarGift.Sketch) && e.Spring.known.Contains(d.Id))return 1;
            if(d.Kind==BudKind.융합)return System.Array.Exists(d.Parents,id=>e.Level(id)>0)?1:0;
            if(UpgradeDefs.IsWorkshop(d.Id))return d.Id==UpgradeId.Prism ? 1 : 0;
            foreach(var p in d.Parents) if(e.IsOpen(p)||e.Levels[(int)p]>0)return 1;
            return 0;
        }

        string Requirements(Economy e,UpgradeDef d)
        {
            string need="";
            foreach(var id in d.Parents)
                if(e.Levels[(int)id]<d.ParentMin)
                    need+=(nodes[(int)id].state>=2 ? UpgradeDefs.Get(id).Name : "?")+" "+d.ParentMin+"단계  ";
            if(e.Standing<d.UnlockNight || d.Percent>0 && e.TotalCheers<d.Milestone)need+="누적 환호 "+UiKit.Short(d.Milestone);
            return need;
        }
        string Effect(UpgradeDef d,int lv)
        {
            if(d.Kind==BudKind.병풍)return "병풍  ·  "+lastEco.Spring.Slots+"자리까지\n"+d.Effect.Replace(" / ","\n");
            if(d.Spring)return d.Region+"  ·  "+d.Kind+"\n"+d.Effect;
            if (UpgradeDefs.IsShow(d.Id))
            {
                string how = lv==0 ? "구매하면 해당 주력으로 전환됩니다." : "클릭해 고정 · 다시 클릭하면 이 주력의 연출을 순서대로 발사";
                return ShowHints[d.Id-UpgradeId.Saturn]+"\n"+how;
            }
            if (UpgradeDefs.IsWorkshop(d.Id)) return craftEffects[d.Id-UpgradeId.Prism] + " / 단계   ·   공방 합계 12단계마다 직접 발사 도안 추가";
            if (!UpgradeDefs.IsSpecialty(d.Id)) return Describe(d.Id,lv);
            return Effects[d.Id-UpgradeId.OrbitReach] + " / 단계   ·   " + Economy.StyleName(Specialty.Style(d.Id)) +
                "\n구매 시 해당 주력으로 전환됩니다. 선택한 주력의 심화 효과만 적용됩니다.";
        }

        void Details(Economy e,NodeView v)
        {
            buyFlower.gameObject.SetActive(v!=null && v.state>=2);
            if(v==null)
            {
                tipTitle.text="첫 꽃을 피워요";tipTitle.color=Rose;
                tipBody.text="꽃을 눌러 살펴보고, 한 번 더 눌러 피우세요.\n\n봉오리에 마우스를 올리면 여는 조건을 알 수 있어요.";
                tipCost.text="휠로 확대 · 드래그로 이동";return;
            }
            var d=v.def;
            int lv=e.Levels[(int)d.Id];
            if(v.state<2)
            {
                tipTitle.color=Grey;tipTitle.text="?";tipBody.text=Requirements(e,d);tipCost.text="";return;
            }
            tipTitle.color=NodeInk(d);
            tipTitle.text=d.Name+(d.Max>1 ? "  "+lv+" / "+d.Max : "");
            tipBody.text=Effect(d,lv)+(d.Applause>0 ? "\n기본 환호 +"+d.Applause : "");
            bool switchable=lv>0 && Switchable(d.Id);
            bool can=e.CanBuy(d.Id);
            long cost=e.IsMaxed(d.Id) ? 0 : e.NextCost(d.Id);
            tipCost.text=d.Kind==BudKind.병풍 && lv>0 ? "장착  "+e.Spring.choices.FindAll(i=>UpgradeDefs.Get(i).Kind==BudKind.병풍).Count+" / "+e.Spring.Slots+"   ·   가득 차면 첫 병풍 교체" :
                d.Kind==BudKind.과제 && lv==0 ? (can && e.Spring.progress[(int)d.Id]<e.Required(d.Id) ? "만능열쇠 사용  ·  축제마다 한 번" : "달성하면 무료로 피워요") : switchable ? "무료로 변경할 수 있어요" : lv>=d.Max ? "활짝 피었어요" :
                lv>=e.CapOf(d.Id) ? "다음 단계  ·  환호 "+UiKit.Short(NextUnlock(d,lv)) :
                can ? "피우면 "+UiKit.Short(e.Gold-cost)+"냥이 남아요" : UiKit.Short(cost-e.Gold)+"냥 부족";
            buyFlower.interactable=can||switchable;
            buyFlower.GetComponentInChildren<Text>().text=switchable ?
                d.Selectable ? (e.Enabled(d.Id) ? (d.Kind==BudKind.병풍 ? "접기" : "선택 중") : "선택하기") :
                (UpgradeDefs.IsShow(d.Id) ? (e.PinnedShow==UpgradeDefs.ShowNumber(d.Id) ? "순환하기":"연출 고정"):"주력으로 쓰기") :
                d.Kind==BudKind.과제 && lv==0 ? (can ? "과제 완료" : "진행  "+e.Spring.progress[(int)d.Id]+" / "+e.Required(d.Id)) :
                cost>0 ? UiKit.Short(cost)+"냥으로 꽃 피우기" : lv>=d.Max ? "보유 중" : "다음 단계 기다리기";
        }

        public void RefreshDrawer(Economy eco,int night)
        {
            lastEco=eco;if(!DrawerOpen)return;
            float t=Time.unscaledTime;
            if(held!=null && held.prior>0 && held.def.Max>1 && !dragged && t>=holdTime)
            {
                holdTime=t+.18f;sustained=true;selected=held;Purchase(held);
            }
            int owned=0;
            Vector2 min=Vector2.zero,max=Vector2.zero;
            foreach(var n in nodes)
            {
                var d=n.def;
                int lv=eco.Levels[(int)d.Id];
                int state=Disclosure(eco,d);
                if(lv>0) owned++;
                if(n.prior>=0 && lv>n.prior) {n.opening=t;n.reveal=lv==1?t:-10;}
                n.prior=lv;
                float start=-10;
                foreach(var p in d.Parents)start=Mathf.Max(start,nodes[(int)p].reveal);
                if(state!=n.state && t-start<.55f && lv==0)state=n.state;
                if(d.Id==UpgradeId.Prism)n.rt.anchoredPosition=state==1?new Vector2(-85,170):TreePosition(d.Id);
                n.state=state;
                n.rt.gameObject.SetActive(state>0);
                if(state>0){min=Vector2.Min(min,n.rt.anchoredPosition);max=Vector2.Max(max,n.rt.anchoredPosition);}
            }
            FitBounds(min,max);
            LayoutMap();
            foreach(var n in nodes)
            {
                var d=n.def;var pos=n.rt.anchoredPosition;
                var ink=NodeInk(d);
                bool bud=n.state==1, paid=n.state==3;
                for(int i=0;i<n.lines.Count;i++)
                {
                    var parent=d.Parents.Length==0 ? nodes[(int)UpgradeId.Petals] : nodes[(int)d.Parents[i]];
                    var line=n.lines[i];
                    bool visible=n.state>0 && d.Id!=UpgradeId.Petals && parent.state>=2;
                    bool focus=selected==n || hovered==n || selected==parent || hovered==parent;
                    bool across=d.Spring && parent.def.Region!=d.Region;
                    if(d.Kind==BudKind.융합)visible &= focus;
                    line.gameObject.SetActive(visible);
                    if(!visible) continue;
                    float w=d.Parents.Length==0 ? 10 : parent.def.Id==UpgradeId.Petals ? 26 : 14;
                    line.Draw(parent.rt.anchoredPosition,pos,bud ? 5:focus?18:across?7:w,bud ? Mats.Hex("#A599A5"):focus?ink:across?new Color(.24f,.18f,.25f,.46f):Ink,
                        Mathf.Clamp01((t-parent.reveal-.15f)/.4f));
                    if(i==0)n.bloom.rectTransform.anchoredPosition=(parent.rt.anchoredPosition-pos)*.45f;
                }
                if(n.state==0)continue;
                n.fill.sprite=bud?Bud:Flower;
                n.fill.color=bud ? Mats.Hex("#C6BAC4"):ink;
                n.petals.sprite=n.fill.sprite;
                n.petals.color=bud ? Paper : paid ? ink : Ivory;
                n.question.enabled=bud;n.dot.enabled=!bud;
                n.dot.color=paid ? Ivory:ink;
                n.selection.enabled=selected==n || hovered==n;
                n.bloom.enabled=paid&&d.Id!=UpgradeId.Petals;
                n.label.rectTransform.anchoredPosition=new Vector2(0,-61);
                bool far=treeArea.localScale.x<.74f;
                bool title=d.Spring && UpgradeDefs.All[(int)d.Id-1].Region!=d.Region;
                n.label.enabled=!bud && (!far || title);
                n.label.resizeTextForBestFit=!far;
                n.label.fontSize=far ? 43 : 20;
                n.label.resizeTextMaxSize=far?43:20;
                n.label.rectTransform.sizeDelta=new Vector2(far ? 340:154,70);
                n.label.fontStyle=far ? FontStyle.Bold : FontStyle.Normal;
                string value=paid ? (d.Max>1?n.prior+"/"+d.Max:"") : UiKit.Short(eco.NextCost(d.Id))+"냥";
                n.label.text=bud?"":far ? d.Region : TreeName(d)+(d.Spring ? "\n" : "  ")+
                    (d.Selectable && paid ? (eco.Enabled(d.Id) ? "선택 중" : "대기") : value);
                if(n.bloom.enabled)
                {
                    n.bloom.rectTransform.localScale=Vector2.one*(1+.24f*Mathf.Sin((int)d.Id));
                    n.bloom.color=(int)d.Id%2==0?Pink:Red;
                }
                float pulse=Mathf.Clamp01(1-(t-n.opening)/(n.reveal==n.opening?.55f:.15f));
                n.rt.localScale=Vector3.one*((bud?.77f:1)+.18f*pulse);
                for(int j=0;j<n.fall.Length;j++)
                {
                    var petal=n.fall[j];
                    float u=(t-n.reveal)/.9f;
                    petal.enabled=u<1 && !FireworkRenderer.I.Reduced;
                    if(petal.enabled)petal.rectTransform.anchoredPosition=Vector2.up*(-u*u*58)+new Vector2(Mathf.Cos(j*1.25f),Mathf.Sin(j*1.25f))*u*96;
                }
                if(pulse>0)n.petals.color=Color.Lerp(ink,Ivory,pulse);
            }
            treeGuide.text="지금 "+owned+"송이가 피었어요     ·     "+UiKit.Short(eco.TotalCheers)+" 환호";
            starGate.gameObject.SetActive(eco.Spring.festivals>0);
            treeGold.text=UiKit.Short(eco.Gold)+"냥";
            if(t>noticeUntil)treeNotice.text="";
            treeNotice.rectTransform.anchoredPosition=new Vector2(0,eco.Patterns>0?440:-497);
            RefreshPatterns(eco);
            Details(eco,hovered!=null&&hovered.state==1?hovered:selected);
        }
    }
}