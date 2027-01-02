using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Fireworks.SpringUI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        public bool StitchOpen=>sheet!=null;
        RectTransform sheet,board;
        public System.Action SaveSky;
        public System.Action OpenSky;
        UpgradeId tool;
        Text hint;
        static readonly string[] BranchNames={"손불꽃놀이","낙화놀이","화약 장인","소리 불꽃","봄 안개","봄날씨","하늘 글씨","건넛마을 겨루기"};
        void PaperPanel(string title)
        {
            var bg=Box(title,root,Vector2.zero,Vector2.zero,new Color(.08f,.07f,.18f,.991f));
            sheet=bg.rectTransform;
            sheet.anchorMin=Vector2.zero;sheet.anchorMax=Vector2.one;
            bg.raycastTarget=true;
            Type("Title",sheet,new Vector2(0,420),new Vector2(950,94),title,57,Ivory,TextAnchor.MiddleCenter,true);
        }
        public void CloseStitch()
        {
            if(sheet)Destroy(sheet.gameObject);
            sheet=null;board=null;StarsOpen=false;SaveSky?.Invoke();
        }
        public void Cards(Economy e)
        {
            if(sheet)return;
            var choices=e.Spring.Cards(e);
            if(choices.Count==0)return;
            PaperPanel("어느 가지에 꽃을 피울까요");
            foreach(int side in new[]{-1,1})
            {
                LanternIcon(sheet,new Vector2(817*side,183));
                for(int j=0;j<7;j++)
                    Box("Spring",sheet,new Vector2(side*(760+31*j),438+60*Mathf.Sin(j*12.9f)),
                        Vector2.one*(44+9*(j%4)),j%2==0?Pink:Ivory,Flower);
            }
            int i=0;
            foreach(var id in choices)
            {
                float x=(i++-(choices.Count-1)*.5f)*476;
                var d=UpgradeDefs.Get(id);
                var button=ActionButton("Card",sheet,new Vector2(x,0),new Vector2(430,580),"",Paper,Ink,()=>{
                    if(e.Spring.Pick(e,id))CloseStitch();
                });
                var panel=button.transform;
                var ink=i==1?Rose:i==2?Teal:Ochre;
                Illustration(panel,id,ink);
                Box("Scroll top",panel,new Vector2(0,291),new Vector2(462,17),Mats.Hex("#865342"),UiKit.Round);
                Box("Scroll base",panel,new Vector2(0,-292),new Vector2(462,17),Mats.Hex("#865342"),UiKit.Round);
                Box("Tie",panel,new Vector2(-80,321),new Vector2(172,4),Ochre,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,-18);
                Box("Tie",panel,new Vector2(80,321),new Vector2(172,4),Ochre,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,18);
                Box("Choose",panel,Vector2.down*233,new Vector2(376,58),ink,UiKit.Round);
                Type("Name",panel,Vector2.down*25,new Vector2(375,80),BranchNames[System.Array.IndexOf(SpringState.Roots,id)],40,ink,TextAnchor.MiddleCenter,true);
                Type("Body",panel,Vector2.down*126,new Vector2(340,127),d.Effect,24,Ink);
                Type("Pick",panel,Vector2.down*233,new Vector2(270,53),"이 가지 고르기",25,Ivory);
            }
            Type("Count",sheet,Vector2.down*394,new Vector2(760,54),"이번 축제에서 고른 가지   "+e.Spring.limbs.Count+" / 3",26,Ivory);
        }
        static readonly string[] tokens={"별","선","달","연","등불","빛","풍등","학"};
        public void Stitch(Economy e)
        {
            if(sheet)return;
            PaperPanel("하늘 수놓기");
            var state=e.Spring;
            var canvas=Box("Sky canvas",sheet,new Vector2(0,56),new Vector2(1440,552),new Color(.18f,.17f,.33f,1),UiKit.Round);
            canvas.raycastTarget=true;
            board=canvas.rectTransform;
            tool=UpgradeId.Seed;
            hint=Type("Hint",sheet,new Vector2(0,-421),new Vector2(1080,56),"별과 장식을 골라 하늘에 놓으세요   ·   장식 다섯 개까지",24,Ivory);
            void Paint()
            {
                foreach(Transform child in board)Destroy(child.gameObject);
                for(int j=0;j<52;j++)
                    Box("Night dust",board,new Vector2(693*Mathf.Cos(j*7),241*Mathf.Sin(j*21)),Vector2.one*3,new Color(1,1,1,.52f),UiKit.Circle);
                Vector2 previous=default;
                foreach(var o in state.stars)
                {
                    var pos=new Vector2((float)o.x-.5f,(float)o.y-.5f)*board.sizeDelta;
                    if(previous!=default && e.Enabled(UpgradeId.Link))
                    {
                        var d=pos-previous;
                        Box("Line",board,(pos+previous)*.5f,new Vector2(d.magnitude,3),Ivory,UiKit.Stroke).rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                    }
                    Box("Star",board,pos,Vector2.one*19,Ivory,Flower);
                    previous=pos;
                }
                foreach(var o in state.decor)
                {
                    var image=Box("Ornament",board,new Vector2((float)o.x-.5f,(float)o.y-.5f)*board.sizeDelta,Vector2.one*108,Color.clear);
                    Icon(image.transform,o.id,state.moonStyle);
                    image.raycastTarget=true;
                    Type("Mark",image.transform,Vector2.down*68,new Vector2(138,46),tokens[o.id-UpgradeId.Seed],20,Ivory);
                    Listen(image.gameObject,EventTriggerType.BeginDrag,p=>tool=o.id);
                    Listen(image.gameObject,EventTriggerType.Drag,p=>image.rectTransform.anchoredPosition+=p.delta/root.lossyScale.x);
                    Listen(image.gameObject,EventTriggerType.EndDrag,p=>Drop(o.id,p));
                    Listen(image.gameObject,EventTriggerType.PointerClick,p=>{
                        if(p.button==PointerEventData.InputButton.Right){state.decor.RemoveAll(a=>a.id==o.id);Paint();}
                        else if(o.id==UpgradeId.MoonPin){state.moonStyle=(state.moonStyle+1)%3;hint.text=new[]{"초승달","반달","보름달"}[state.moonStyle];Paint();}
                    });
                }
            }
            void Drop(UpgradeId id,PointerEventData p)
            {
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(board,p.position,p.pressEventCamera,out var pt) && board.rect.Contains(pt))
                {
                    if(id==UpgradeId.Link)hint.text="심은 별은 순서대로 이어져요";
                    else if(!e.Enabled(id))hint.text="벚나무에서 먼저 피워 주세요";
                    else if(!state.Put(id,.5+pt.x/1440,.5+pt.y/552))hint.text="장식을 오른쪽 클릭으로 걷어 주세요";
                    else hint.text="별 "+state.stars.Count+" / 30     장식 "+state.decor.Count+" / 5     ·     우클릭으로 걷기";
                }
                Paint();
            }
            Listen(board.gameObject,EventTriggerType.PointerClick,p=>Drop(tool,p));
            for(int i=0;i<8;i++)
            {
                var id=UpgradeId.Seed+i;
                var b=ActionButton("Tool",sheet,new Vector2(-620+160*i,-309),new Vector2(146,74),
                    e.Enabled(id)?tokens[i]:"?",e.Enabled(id)?Paper:Grey,Ink,()=>{
                        if(id!=UpgradeId.Link && e.Enabled(id)){tool=id;hint.text=UpgradeDefs.Get(id).Name+"   ·   놓을 자리를 눌러 주세요";}
                    });
                Listen(b.gameObject,EventTriggerType.Drag,p=>{});
                Listen(b.gameObject,EventTriggerType.EndDrag,p=>Drop(id,p));
            }
            if(e.Enabled(UpgradeId.Dusk))ActionButton("Sky tone",sheet,new Vector2(676,-420),new Vector2(220,60),"하늘빛 변경",Teal,Ivory,()=>{
                state.skyTone=(state.skyTone+1)%3;hint.text=new[]{"깊은 밤","노을","새벽"}[state.skyTone];
            });
            ActionButton("Done",sheet,new Vector2(672,424),new Vector2(224,64),"완성",Rose,Ivory,CloseStitch);
            if(e.Enabled(UpgradeId.NameArt))
            {
                var paper=Box("Festival name",sheet,new Vector2(-640,425),new Vector2(324,66),Paper,UiKit.Round);
                paper.raycastTarget=true;
                var input=paper.gameObject.AddComponent<InputField>();
                input.textComponent=Type("Text",paper.transform,Vector2.zero,new Vector2(291,58),"",26,Ink);
                input.characterLimit=6;input.text=state.title;
                input.onEndEdit.AddListener(value=>{state.Rename(value);input.text=state.title;});
                Type("Hint",sheet,new Vector2(-640,365),new Vector2(440,50),"축제 이름  ·  한글 여섯 글자까지",22,Ivory);
            }
            Paint();
        }
        public bool Editing=>board!=null;
    }
}
