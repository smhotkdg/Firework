using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fireworks
{
    /// <summary>정점 색 기반 저폴리 소품 제작 도구. uv.x = 발광, uv.y = 바람 흔들림.</summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        Matrix4x4 m = Matrix4x4.identity;

        public float Emit;
        public float Sway;

        public int VertexCount => v.Count;

        public void Push(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            stack.Push(m);
            m = m * Matrix4x4.TRS(pos, rot, scale);
        }

        public void Push(Vector3 pos, Quaternion rot) => Push(pos, rot, Vector3.one);
        public void Push(Vector3 pos) => Push(pos, Quaternion.identity, Vector3.one);
        public void Pop() => m = stack.Pop();

        int AddV(Vector3 p, Vector3 nn, Color col)
        {
            v.Add(m.MultiplyPoint3x4(p));
            n.Add(m.MultiplyVector(nn).normalized);
            c.Add(col.linear);
            uv.Add(new Vector2(Emit, Sway));
            return v.Count - 1;
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Color col)
        {
            var nn = Vector3.Cross(b - a, d - a).normalized;
            int i0 = AddV(a, nn, col), i1 = AddV(b, nn, col), i2 = AddV(d, nn, col);
            t.Add(i0); t.Add(i1); t.Add(i2);
        }

        /// <summary>a-b-c-d 시계 방향(앞에서 볼 때)</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col)
        {
            var nn = Vector3.Cross(b - a, d - a).normalized;
            int i0 = AddV(a, nn, col), i1 = AddV(b, nn, col), i2 = AddV(cc, nn, col), i3 = AddV(d, nn, col);
            t.Add(i0); t.Add(i1); t.Add(i2);
            t.Add(i0); t.Add(i2); t.Add(i3);
        }

        public void Box(Vector3 center, Vector3 size, Color col) => Box(center, size, Quaternion.identity, col);

        public void Box(Vector3 center, Vector3 size, Quaternion rot, Color col, Color? top = null)
        {
            Push(center, rot);
            Vector3 h = size * 0.5f;
            Vector3 p000 = new Vector3(-h.x, -h.y, -h.z), p100 = new Vector3(h.x, -h.y, -h.z), p010 = new Vector3(-h.x, h.y, -h.z), p110 = new Vector3(h.x, h.y, -h.z);
            Vector3 p001 = new Vector3(-h.x, -h.y, h.z), p101 = new Vector3(h.x, -h.y, h.z), p011 = new Vector3(-h.x, h.y, h.z), p111 = new Vector3(h.x, h.y, h.z);
            Color tc = top ?? col;
            Quad(p000, p010, p110, p100, col); // -z
            Quad(p101, p111, p011, p001, col); // +z
            Quad(p001, p011, p010, p000, col); // -x
            Quad(p100, p110, p111, p101, col); // +x
            Quad(p010, p011, p111, p110, tc);  // +y
            Quad(p001, p000, p100, p101, col); // -y
            Pop();
        }

        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, int seg, Color col, bool caps = true)
        {
            Vector3 axis = b - a;
            float len = axis.magnitude;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, axis / Mathf.Max(len, 1e-5f));
            Push(a, q);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 l0 = d0 * ra, l1 = d1 * ra, u0 = d0 * rb + Vector3.up * len, u1 = d1 * rb + Vector3.up * len;
                int i0 = AddV(l0, d0, col), i1 = AddV(u0, d0, col), i2 = AddV(u1, d1, col), i3 = AddV(l1, d1, col);
                t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i0); t.Add(i2); t.Add(i3);
                if (caps)
                {
                    Tri(Vector3.up * len, u1, u0, col);
                    Tri(Vector3.zero, l0, l1, col);
                }
            }
            Pop();
        }

        public void Sphere(Vector3 center, Vector3 radii, int seg, Color col)
        {
            int rings = Mathf.Max(3, seg / 2);
            Push(center);
            for (int r = 0; r < rings; r++)
            {
                float t0 = Mathf.PI * r / rings, t1 = Mathf.PI * (r + 1) / rings;
                for (int s = 0; s < seg; s++)
                {
                    float p0 = Mathf.PI * 2f * s / seg, p1 = Mathf.PI * 2f * (s + 1) / seg;
                    Vector3 Dir(float th, float ph) => new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    Vector3 a = Dir(t0, p0), b = Dir(t0, p1), d = Dir(t1, p0), e = Dir(t1, p1);
                    int i0 = AddV(Vector3.Scale(a, radii), Vector3.Scale(a, new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z)), col);
                    int i1 = AddV(Vector3.Scale(b, radii), Vector3.Scale(b, new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z)), col);
                    int i2 = AddV(Vector3.Scale(e, radii), Vector3.Scale(e, new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z)), col);
                    int i3 = AddV(Vector3.Scale(d, radii), Vector3.Scale(d, new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z)), col);
                    t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i0); t.Add(i2); t.Add(i3);
                }
            }
            Pop();
        }

        /// <summary>갈대·풀잎. 뿌리는 고정, 끝만 바람에 흔들린다. 양면.</summary>
        public void Blade(Vector3 root, float height, float width, Vector3 bend, Color col, Color tip)
        {
            float old = Sway;
            Vector3 side = Vector3.right * width * 0.5f;
            Vector3 top = root + Vector3.up * height + bend;
            Vector3 nn = Vector3.back;
            Sway = 0f;
            int i0 = AddV(root - side, nn, col), i1 = AddV(root + side, nn, col);
            Sway = 1f;
            int i2 = AddV(top, nn, tip);
            Sway = old;
            t.Add(i0); t.Add(i2); t.Add(i1);
            t.Add(i1); t.Add(i2); t.Add(i0);
        }

        /// <summary>삼각 지붕 (박공). center는 처마 높이의 중심.</summary>
        public void Roof(Vector3 center, float width, float depth, float height, float overhang, Color col)
        {
            float hw = width * 0.5f + overhang, hd = depth * 0.5f + overhang;
            Vector3 a = center + new Vector3(-hw, 0, -hd), b = center + new Vector3(hw, 0, -hd);
            Vector3 d = center + new Vector3(-hw, 0, hd), e = center + new Vector3(hw, 0, hd);
            Vector3 r0 = center + new Vector3(-hw, height, 0), r1 = center + new Vector3(hw, height, 0);
            Quad(a, r0, r1, b, col);
            Quad(e, r1, r0, d, col);
            Tri(a, d, r0, col * 0.8f);
            Tri(b, r1, e, col * 0.8f);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject Build(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }
    }
}
