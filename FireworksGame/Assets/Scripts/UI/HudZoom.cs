using UnityEngine;
using static Fireworks.SpringUI;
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
        Vector2 MapSize = new Vector2(2200,1130);
        Vector2 MapCenter,fitFrom,fitCenter,fitSize,fitTarget;
        bool follow=true;
        float fitStart;

        void FitBounds(Vector2 min,Vector2 max)
        {
            var desired=Vector2.Max(new Vector2(890,630),max-min+new Vector2(220,270));
            if(follow && (desired!=fitTarget || fitCenter!=(max+min)*.5f))
            {
                fitCenter=(max+min)*.5f;fitTarget=desired;fitFrom=MapCenter;fitSize=MapSize;
                fitStart=Time.unscaledTime+.25f;
            }
            if(follow)
            {
                float f=Mathf.SmoothStep(0,1,(Time.unscaledTime-fitStart)/.4f);
                MapSize=Vector2.Lerp(fitSize,fitTarget,f);
                MapCenter=Vector2.Lerp(fitFrom,fitCenter,f);
            }
        }

        void BuildMap()
        {
            treeWindow = UiKit.Rect("Viewport",treePanel,Center,Center,new Vector2(0,-30),Vector2.zero);
            treeWindow.sizeDelta = new Vector2(-48,-336);
            treeWindow.anchorMin = Vector2.zero;
            treeWindow.anchorMax = Vector2.one;
            treeWindow.offsetMin=new Vector2(12,90);treeWindow.offsetMax=new Vector2(-486,-115);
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
            ActionButton("ZoomOut",side,new Vector2(-172,-469),new Vector2(66,60),"-",Ink,Ivory,()=>ZoomMap(Vector2.zero,-1));
            zoomText=ActionButton("FitTree",side,new Vector2(0,-469),new Vector2(245,60),"",Ivory,Ink,ResetMap).GetComponentInChildren<Text>();
            ActionButton("ZoomIn",side,new Vector2(172,-469),new Vector2(66,60),"+",Ink,Ivory,()=>ZoomMap(Vector2.zero,1));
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
            follow=true;treeZoom=1;
            treePan=Vector2.zero;
            LayoutMap();
        }

        void ZoomMap(Vector2 point,float steps)
        {
            follow=false;float next = Mathf.Clamp(treeZoom*Mathf.Pow(1.25f,steps),1,3.5f);
            // Keep the same position in the skill tree under the pointer until an edge is reached.
            treePan = point+(treePan-point)*(next/treeZoom);
            treeZoom = next;
            LayoutMap();
        }

        void PanMap(Vector2 delta)
        {
            follow=false;treePan+=delta;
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
