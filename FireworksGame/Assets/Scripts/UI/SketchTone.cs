using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    // Convert animated and rich-text vertex colours before the optional HUD shadow.
    // Only UI graphics created by UiKit receive this effect. World materials stay in colour.
    public sealed class SketchTone : BaseMeshEffect
    {
        public bool paper;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            UIVertex v = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                Color32 c = v.color;
                float light = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) / 255f;
                if (paper && light > .72f) light = 1f;
                byte value = (byte)(paper ? Mathf.Lerp(250, 34, light) : light * 255);
                v.color = new Color32(value, value, value, c.a);
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
