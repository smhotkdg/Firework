using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Fireworks
{
    public static class SpringUI
    {
        public static readonly Color Paper=Mats.Hex("#F6F0F3"), Ivory=Mats.Hex("#FFFCFB"),
            Ink=Mats.Hex("#2C2430"), Grey=Mats.Hex("#5C4E5A"), Rose=Mats.Hex("#B0385A"),
            Pink=Mats.Hex("#F6AFC2"), Teal=Mats.Hex("#307568"), Blue=Mats.Hex("#4766A8"),
            Ochre=Mats.Hex("#B87316"), Red=Mats.Hex("#D4564C");
        public static readonly Font Body=Resources.Load<Font>("GowunDodum-Regular"),Title=Resources.Load<Font>("SongMyung-Regular");
        static Sprite flower,bud,fiber;
        public static Sprite Flower => flower ? flower : flower=UiKit.MakeSprite(128,(x,y)=>{
            float a=Mathf.Atan2(x,y), r=Mathf.Sqrt(x*x+y*y);
            float b=.55f+.44f*Mathf.Pow(.5f+.5f*Mathf.Cos(a*5),.33f)-.115f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(a*5)),22);
            return (b-r)*54;},0);
        public static Sprite Bud => bud ? bud : bud=UiKit.MakeSprite(96,(x,y)=>
            (.66f-.4f*y*y-.3f*Mathf.Abs(y)-Mathf.Abs(x+.09f*y))*42,0);
        public static Sprite Fiber
        {
            get
            {
                if(fiber) return fiber;
                var tex=new Texture2D(1024,512,TextureFormat.RGBA32,false);
                var pixels=new Color32[1024*512];
                var rng=new System.Random(1918);
                for(int i=0;i<pixels.Length;i++) pixels[i]=new Color32(70,38,54,(byte)rng.Next(6));
                for(int i=0;i<330;i++)
                {
                    int x=rng.Next(1004), y=rng.Next(12,500);
                    float phase=(float)rng.NextDouble()*6;
                    for(int j=0;j<rng.Next(6,18);j++) pixels[(y+(int)(Mathf.Sin(phase+j*.2f)*3))*1024+x+j]=new Color32(65,29,50,18);
                }
                tex.SetPixels32(pixels); tex.Apply();
                return fiber=Sprite.Create(tex,new Rect(0,0,1024,512),Vector2.one*.5f);
            }
        }
        public static Image Box(string name,Transform parent,Vector2 pos,Vector2 size,Color col,Sprite sprite=null)
        {
            var im=UiKit.Img(name,parent,sprite,Vector2.one*.5f,Vector2.one*.5f,pos,size,col);
            UiKit.Pigment(im,col); return im;
        }
        public static Text Type(string name,Transform parent,Vector2 pos,Vector2 size,string value,int font,Color col,
            TextAnchor align=TextAnchor.MiddleCenter,bool title=false)
        {
            var t=UiKit.Label(name,parent,Vector2.one*.5f,Vector2.one*.5f,pos,size,font,align,col);
            UiKit.Pigment(t,col);
            var shadow=t.GetComponent<Shadow>(); if(shadow) shadow.enabled=false;
            t.font=title ? Title : Body; t.fontSize=font; t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate; t.resizeTextForBestFit=true;
            t.resizeTextMinSize=Math.Min(17,font); t.resizeTextMaxSize=font; t.text=value;
            return t;
        }
        public static Button ActionButton(string name,Transform parent,Vector2 pos,Vector2 size,string value,Color bg,Color fg,Action action)
        {
            var image=Box(name,parent,pos,size,bg,UiKit.Round);
            image.type=Image.Type.Sliced; image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>(); b.targetGraphic=image;
            Type("Caption",b.transform,Vector2.zero,size-new Vector2(12,4),value,23,fg);
            b.onClick.AddListener(()=>action()); return b;
        }
        public static void Listen(GameObject obj,EventTriggerType type,Action<PointerEventData> handler)
        {
            var trigger=obj.GetComponent<EventTrigger>() ?? obj.AddComponent<EventTrigger>();
            var entry=new EventTrigger.Entry {eventID=type};
            entry.callback.AddListener(data=>handler((PointerEventData)data));trigger.triggers.Add(entry);
        }
    }

    public sealed class Brush : MaskableGraphic
    {
        public Vector2 from,to;
        public float width=12, progress=1;
        public void Draw(Vector2 a,Vector2 b,float size,Color ink,float t=1)
        {
            if(a==from && b==to && size==width && t==progress && color==ink)return;
            from=a;to=b;width=size;color=ink;progress=t;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var dir=to-from;
            Vector2 side=new Vector2(-dir.y,dir.x).normalized;
            for(int i=0;i<=18;i++)
            {
                float t=progress*i/18;
                var p=from+t*dir+side*(Mathf.Sin(t*Mathf.PI)*dir.magnitude*.096f+Mathf.Sin(t*17)*1.1f);
                var edge=side*width*(1-.78f*t)*.5f;
                mesh.AddVert(p-edge,color,Vector2.zero);mesh.AddVert(p+edge,color,Vector2.zero);
                int k=i*2;
                if(i>0) { mesh.AddTriangle(k-2,k-1,k);mesh.AddTriangle(k,k-1,k+1); }
            }
        }
    }
}