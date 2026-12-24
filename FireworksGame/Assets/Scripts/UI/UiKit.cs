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

        static Font text, mono;
        static Sprite circle, ring, round, softDot;

        public static Font TextFont
        {
            get
            {
                if (text == null)
                {
                    text = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Segoe UI", "Arial" }, 32);
                    if (text == null) text = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return text;
            }
        }

        public static Font MonoFont
        {
            get
            {
                if (mono == null)
                {
                    mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Cascadia Mono", "Lucida Console", "Courier New" }, 32);
                    if (mono == null) mono = TextFont;
                }
                return mono;
            }
        }

        public static Sprite Circle => circle != null ? circle : (circle = MakeSprite(64, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 32f), 0));
        public static Sprite SoftDot => softDot != null ? softDot : (softDot = MakeSprite(64, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 2f), 0));
        public static Sprite Ring => ring != null ? ring : (ring = MakeSprite(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1f - Mathf.Abs(r - 0.94f) * 64f / 1.6f);
        }, 0));
        public static Sprite Round => round != null ? round : (round = MakeRound());

        delegate float Shape(float x, float y);

        static Sprite MakeSprite(int size, Shape f, int border)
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
            int s = 32, r = 7;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - (s - r)));
                float dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - (s - r)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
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
            t.font = mono ? MonoFont : TextFont;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color col, bool sliced = false)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = col;
            img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        public static Button Btn(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string label, int fontSize, out Text text)
        {
            var img = Img(name, parent, Round, anchor, pivot, pos, size, new Color(0.08f, 0.09f, 0.16f, 0.85f), true);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            text = Label("Text", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, Cream);
            text.text = label;
            return b;
        }

        public static string Num(long v) => v.ToString("#,0");
    }
}
