using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        RectTransform treeWindow;
        Vector2 treePan;
        float treeZoom = 1;
        Text zoomText;
        static readonly Vector2 MapSize = new Vector2(2200,1130);
        static readonly Vector2 MapCenter = new Vector2(-150,0);

        void BuildMap()
        {
            treeWindow = UiKit.Rect("Viewport",treePanel,Center,Center,new Vector2(0,-30),Vector2.zero);
            treeWindow.sizeDelta = new Vector2(-48,-336);
            treeWindow.anchorMin = Vector2.zero;
            treeWindow.anchorMax = Vector2.one;
            treeWindow.gameObject.AddComponent<RectMask2D>();
            var surface = treeWindow.gameObject.AddComponent<Image>();
            surface.color = Color.clear;
            surface.raycastTarget = true;
            var drag = treeWindow.gameObject.AddComponent<EventTrigger>();
            var move = new EventTrigger.Entry { eventID=EventTriggerType.Drag };
            move.callback.AddListener(data =>
            {
                var pointer = (PointerEventData)data;
                if (pointer.button!=PointerEventData.InputButton.Left) return;
                var at = pointer.position;
                PanMap(LocalPoint(at)-LocalPoint(at-pointer.delta));
            });
            drag.triggers.Add(move);
            treeArea = UiKit.Rect("Area",treeWindow,Center,Center,Vector2.zero,MapSize);
            Button Control(string name,float x,float width,string value,out Text label) =>
                UiKit.Btn(name,treePanel,Vector2.one,Vector2.one,new Vector2(x,-26),
                    new Vector2(width,50),value,21,out label);
            Control("ZoomOut",-580,58,"-",out _).onClick.AddListener(()=>ZoomMap(Vector2.zero,-1));
            Control("FitTree",-352,216,"",out zoomText).onClick.AddListener(ResetMap);
            Control("ZoomIn",-282,58,"+",out _).onClick.AddListener(()=>ZoomMap(Vector2.zero,1));
            UiKit.Label("ZoomHelp",treePanel,Vector2.one,Vector2.one,new Vector2(-282,-80),
                new Vector2(336,25),17,TextAnchor.MiddleRight,Color.white).text="휠로 확대 · 빈 곳을 끌어 이동";
        }

        Vector2 LocalPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(treeWindow,screen,null,out var local);
            return local;
        }

        public void MapInput(Vector2 screen,float wheel,Vector2 middleDrag)
        {
            if (!DrawerOpen || !RectTransformUtility.RectangleContainsScreenPoint(treeWindow,screen)) return;
            var point = LocalPoint(screen);
            if (wheel!=0) ZoomMap(point,Mathf.Sign(wheel));
            if (middleDrag!=Vector2.zero) PanMap(point-LocalPoint(screen-middleDrag));
        }

        void ResetMap()
        {
            treeZoom=1;
            treePan=Vector2.zero;
            LayoutMap();
        }

        void ZoomMap(Vector2 point,float steps)
        {
            float next = Mathf.Clamp(treeZoom*Mathf.Pow(1.25f,steps),1,3.5f);
            // Keep the same position in the skill tree under the pointer until an edge is reached.
            treePan = point+(treePan-point)*(next/treeZoom);
            treeZoom = next;
            LayoutMap();
        }

        void PanMap(Vector2 delta)
        {
            treePan+=delta;
            LayoutMap();
        }

        void LayoutMap()
        {
            Vector2 size = treeWindow.rect.size;
            float scale = Mathf.Min(size.x/MapSize.x,size.y/MapSize.y)*treeZoom;
            Vector2 range = Vector2.Max(Vector2.zero,(MapSize*scale-size)*.5f);
            treePan = Vector2.Max(-range,Vector2.Min(treePan,range));
            treeArea.localScale = Vector3.one*scale;
            treeArea.anchoredPosition = treePan-MapCenter*scale;
            zoomText.text = $"{treeZoom*100:0}%  ·  전체 보기";
        }
    }
}
