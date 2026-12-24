using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fireworks
{
    [StructLayout(LayoutKind.Sequential)]
    public struct FwVertex
    {
        public Vector3 pos;
        public Color32 col;
        public Vector4 uv;
    }

    /// <summary>사전 할당된 사각형 묶음. 매 프레임 정점만 갱신한다. 입자마다 게임 오브젝트를 만들지 않는다 (§12).</summary>
    public sealed class QuadBatch
    {
        public readonly FwVertex[] V;
        public readonly int Capacity;
        public int Quads;
        readonly Mesh mesh;
        const MeshUpdateFlags Flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        public QuadBatch(int capacityQuads, Material mat, string name, Transform parent)
        {
            Capacity = capacityQuads;
            V = new FwVertex[capacityQuads * 4];
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(capacityQuads * 4,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
            mesh.SetIndexBufferParams(capacityQuads * 6, IndexFormat.UInt32);
            var idx = new int[capacityQuads * 6];
            for (int q = 0; q < capacityQuads; q++)
            {
                int i = q * 6, v = q * 4;
                idx[i] = v; idx[i + 1] = v + 1; idx[i + 2] = v + 2;
                idx[i + 3] = v; idx[i + 4] = v + 2; idx[i + 5] = v + 3;
            }
            mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Flags);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public bool Full => Quads >= Capacity;

        public void Begin() => Quads = 0;

        public void End()
        {
            if (Quads > 0) mesh.SetVertexBufferData(V, 0, 0, Quads * 4, 0, Flags);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, Quads * 6), Flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }
    }
}
