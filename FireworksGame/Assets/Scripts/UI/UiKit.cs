using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    /// <summary>런타임 UI 제작 도구와 절차적 스프라이트.</summary>
    public static class UiKit
    {
        public static readonly Color Cream = Mats.Hex("#FFE6B0");
        public static readonly Color Mint = Mats.Hex("#65E3BD");
        public static readonly Color Vermilion = Mats.Hex("#CF503D");
        public static readonly Color Shade = new Color(0.02f, 0.03f, 0.08f, 0.55f);

        static Font text;
        static Sprite circle, ring, round, softDot, stroke;
        public static Font TextFont => text != null ? text :
            (text = SpringUI.Body ?? Resources.Load<Font>("Gaegu-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        // Only selected marks on the upgrade and settings sheets retain their own ink.
        public static void Pigment(Graphic item, Color ink)
        {
            item.GetComponent<SketchTone>().enabled = false;
            item.color = ink;
        }

        static bool OnPaper(Transform parent)
        {
            var tone = parent.GetComponentInParent<SketchTone>(true);
            return tone && tone.paper;
        }

        // A sheet establishes ink colours for descendants, even inside inactive panels.
        public static Image Sheet(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var sheet = Img(name, parent, Round, anchor, pivot, pos, size, new Color(.026f,.026f,.026f,.985f), true);
            sheet.GetComponent<SketchTone>().paper = true;
            Pigment(sheet,SpringUI.Paper);
            return sheet;
        }

        static float Wobble(float t) => .55f * Mathf.Sin(t * 7 + .4f)
            + .28f * Mathf.Sin(t * 15) + .17f * Mathf.Sin(t * 31);
        public static Sprite Stroke => stroke != null ? stroke : (stroke = MakeSprite(128, (x,y) =>
            Mathf.Clamp01((.48f + .11f * Mathf.Sin(16*x) - Mathf.Abs(y - .31f * Wobble(x))) * 6), 0));

        public static Sprite Circle => circle != null ? circle : (circle = MakeSprite(64, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 32f), 0));
        public static Sprite SoftDot => softDot != null ? softDot : (softDot = MakeSprite(64, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 2f), 0));
        public static Sprite Ring => ring != null ? ring : (ring = MakeSprite(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y,x);
            float line = Mathf.Abs(r - .93f - .021f * Wobble(a));
            float echo = Mathf.Abs(r - .868f - .031f * Wobble(a + .6f));
            return Mathf.Max(Mathf.Clamp01(1.65f - line * 64), .42f * Mathf.Clamp01(1.1f - echo * 64));
        }, 0));
        public static Sprite Round => round != null ? round : (round = MakeRound());

        public delegate float Shape(float x, float y);

        public static Sprite MakeSprite(int size, Shape f, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(u, v)) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite MakeRound()
        {
            return MakeSprite(128, (x,y) =>
            {
                float dx = Mathf.Abs(x) + .02f * Wobble(y * 2);
                float dy = Mathf.Abs(y) + .02f * Wobble(x * 2);
                return Mathf.Clamp01((.974f - Mathf.Max(dx,dy)) * 64f);
            }, 5);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color col, bool mono = false)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = fontSize>=30 ? SpringUI.Title : TextFont;
            t.fontSize = Mathf.Max(18,fontSize);
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var tone = rt.gameObject.AddComponent<SketchTone>();
            tone.paper = OnPaper(parent);
            if (tone.paper) return t;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color col, bool sliced = false)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.gameObject.AddComponent<SketchTone>().paper = OnPaper(parent);
            img.sprite = sprite;
            img.color = col;
            img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        public static SketchButton Btn(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string label, int fontSize, out Text text)
        {
            var img = Img(name, parent, Round, anchor, pivot, pos, size, new Color(0.08f, 0.09f, 0.16f, 0.85f), true);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<SketchButton>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.fadeDuration = .09f;
            cb.disabledColor = Color.white;
            b.colors = cb;
            text = Label("Text", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, Cream);
            b.SetLabel(text);
            text.text = label;
            return b;
        }

        public static string Short(long v)
        {
            if (v < 10000) return Num(v);
            long unit = v >= 10000000000000000L ? 10000000000000000L : v >= 1000000000000L ? 1000000000000L :
                v >= 100000000 ? 100000000 : 10000;
            string suffix = unit == 10000 ? "만" : unit == 100000000 ? "억" : unit == 1000000000000L ? "조" : "경";
            return (decimal.Floor((decimal)v*100/unit)/100).ToString("0.##") + suffix;
        }

        public static string Num(long v) => v.ToString("#,0");
    }
}
