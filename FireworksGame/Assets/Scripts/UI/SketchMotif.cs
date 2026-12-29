using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Fireworks
{
    // Unit-space strokes. Cache each small transparent drawing on first use.
    static class SketchMotif
    {
        static readonly Dictionary<Motif, Sprite> cache = new();
        const int Size = 160;

        public static Sprite Get(Motif motif)
        {
            if (cache.TryGetValue(motif, out var sprite) && sprite) return sprite;
            var pixels = new Color32[Size * Size];
            void Stroke(Func<float, Vector2> curve)
            {
                for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i <= 480; i++)
                {
                    float t = i / 480f;
                    Vector2 p = curve(t) * 67 + Vector2.one * 80;
                    p += new Vector2(Sin(t*43), Cos(t*31)) * .62f;
                    if (pass == 1) p += new Vector2(2 + Sin(t*16), 2*Cos(t*23));
                    for (int y = RoundToInt(p.y)-2; y <= p.y+2; y++)
                    for (int x = RoundToInt(p.x)-2; x <= p.x+2; x++)
                    {
                        if (x < 0 || x >= Size || y < 0 || y >= Size) continue;
                        float a = Clamp01(1.95f - Vector2.Distance(p, new Vector2(x,y)));
                        int k = y * Size + x;
                        byte ink = (byte)(a * (pass == 0 ? 248 : 98));
                        if (ink > pixels[k].a) pixels[k] = new Color32(255,255,255,ink);
                    }
                }
            }
            Vector2 Ray(float turns) => new(Cos(2*PI*turns), Sin(2*PI*turns));
            void Line(Vector2 a, Vector2 b) => Stroke(t => Vector2.Lerp(a,b,t));
            void Oval(float w, float h, float angle = 0)
            {
                var u = Ray(angle);
                Stroke(t => w * Ray(t).x * u + h * Ray(t).y * Vector2.Perpendicular(u));
            }
            switch (motif)
            {
                case Motif.Saturn:
                    Oval(.66f,.66f); Oval(1.08f,.17f,.06f); break;
                case Motif.Star:
                    Vector2 Corner(int k) => Ray(.25f + k*.1f) * (k%2 == 0 ? 1 : .44f);
                    for (int i=0;i<10;i++) Line(Corner(i),Corner(i+1));
                    break;
                case Motif.Heart:
                    Stroke(t => new Vector2(Pow(Abs(Sin(2*PI*t)),3) * Sign(Sin(2*PI*t)) * .94f,
                        (13*Cos(2*PI*t)-5*Cos(4*PI*t)-2*Cos(6*PI*t)-Cos(8*PI*t)+2)/17));
                    break;
                case Motif.Atom:
                    for (int i=0;i<3;i++) Oval(1,.36f,i/6f);
                    Oval(.1f,.1f); break;
                case Motif.Butterfly:
                    Stroke(t => Ray(t) * (.24f + .76f*Abs(Sin(4*PI*t))) * new Vector2(1.14f,.9f));
                    Line(Vector2.down*.45f,Vector2.up*.55f); break;
                case Motif.Smile:
                    Oval(.87f,.87f);
                    for (int i=-1;i<=1;i+=2) Line(new Vector2(i*.3f,.14f),new Vector2(i*.3f,.35f));
                    Stroke(t => Ray(.56f+t*.38f)*.5f); break;
                case Motif.Jellyfish:
                    Stroke(t => Ray(t*.5f)*.8f);
                    Line(Vector2.left*.8f,Vector2.right*.8f);
                    for (int i=-2;i<=2;i++) Stroke(t => new Vector2(.26f*i+.07f*Sin(t*7),-.87f*t));
                    break;
                case Motif.Palm:
                case Motif.Willow:
                    bool palm = motif == Motif.Palm;
                    if (palm) Line(Vector2.down,Vector2.up*.5f);
                    for (int i=-3;i<=3;i++)
                        Stroke(t => new Vector2(i*t*.31f, .45f + t*(1.45f - (palm ? 2 : 2.8f)*t) - Abs(i)*.15f*t));
                    break;
                case Motif.Pinwheel:
                case Motif.Galaxy:
                    int arms = motif == Motif.Galaxy ? 2 : 4;
                    for (int i=0;i<arms;i++) Stroke(t => Ray((float)i/arms + t*(arms==2?.72f:.24f))*t);
                    break;
                case Motif.Comet:
                    Stroke(t => Ray(t)*.42f - Vector2.one*.4f);
                    for (int i=0;i<3;i++) Line(new Vector2(-.6f+i*.28f,.04f-i*.28f),new Vector2(.54f+i*.25f,1-i*.25f));
                    break;
                default:
                    int rays = motif == Motif.Crystal ? 6 : motif == Motif.Crossette ? 4 : 12;
                    for (int i=0;i<rays;i++)
                    {
                        Vector2 dir = Ray((float)i/rays);
                        Line(dir*.08f,dir*(rays==12 && i%2==0?.55f:.95f));
                        if (rays==12) continue;
                        for (int j=-1;j<=1;j+=2) Line(dir*.48f, dir*.72f + Vector2.Perpendicular(dir)*(.22f*j));
                    }
                    break;
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return cache[motif] = Sprite.Create(tex, new Rect(0,0,Size,Size), Vector2.one*.5f, 100, 0, SpriteMeshType.FullRect);
        }
    }
}
