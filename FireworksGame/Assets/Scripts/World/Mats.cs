using UnityEngine;

namespace Fireworks
{
    public static class Mats
    {
        static Material prop;

        public static Material Prop
        {
            get
            {
                if (prop == null) prop = NewProp(1f, 1f, 0.75f);
                return prop;
            }
        }

        public static Material NewProp(float emit, float fogMul, float lightMul)
        {
            var m = new Material(Shader.Find("FW/Prop"));
            m.SetFloat("_Emit", emit);
            m.SetFloat("_FogMul", fogMul);
            m.SetFloat("_LightMul", lightMul);
            return m;
        }

        public static Color Hex(string h) => ShellDefs.Hex(h);

        public static Color Vary(Color c, float amount, System.Random r)
        {
            float k = 1f + ((float)r.NextDouble() * 2f - 1f) * amount;
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }
    }
}
