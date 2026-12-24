using UnityEngine;

namespace Fireworks
{
    /// <summary>
    /// 공연 좌표 (u,v) ↔ 화면 ↔ 월드 (§4.2, §10.1).
    /// 16:9 기준 하늘 영역: 가로 10~90%, 세로(위에서) 9~62% → 뷰포트 y 0.38~0.91.
    /// 다른 화면비에서도 16:9 기준 영역을 보존하고 여분은 배경으로 채운다.
    /// </summary>
    public sealed class PerfSpace
    {
        public const float SkyX0 = 0.10f, SkyX1 = 0.90f, SkyY0 = 0.38f, SkyY1 = 0.91f;
        public const float RefAspect = 16f / 9f;
        public const float BaseVFov = 52f;
        public static readonly float[] DepthZ = { 52f, 62f, 74f };

        readonly Camera cam;

        public PerfSpace(Camera cam) { this.cam = cam; }

        float SafeW => Mathf.Min(1f, RefAspect / Mathf.Max(0.1f, cam.aspect));
        float SafeH => Mathf.Min(1f, cam.aspect / RefAspect);

        /// <summary>화면비에 맞춰 시야각을 조정한다. 좁은 화면(16:10)은 가로 시야를 보존한다.</summary>
        public void FitCamera()
        {
            float a = cam.aspect;
            float v = BaseVFov;
            if (a < RefAspect)
                v = 2f * Mathf.Atan(Mathf.Tan(BaseVFov * 0.5f * Mathf.Deg2Rad) * RefAspect / a) * Mathf.Rad2Deg;
            if (Mathf.Abs(cam.fieldOfView - v) > 0.01f) cam.fieldOfView = v;
        }

        public Vector2 SkyToViewport(double u, double v)
        {
            float x = Mathf.Lerp(SkyX0, SkyX1, (float)u);
            float y = Mathf.Lerp(SkyY0, SkyY1, (float)v);
            return new Vector2(0.5f + (x - 0.5f) * SafeW, 0.5f + (y - 0.5f) * SafeH);
        }

        /// <summary>뷰포트 → (u,v). 하늘 영역 밖이면 false (조금 벗어난 정도는 가장자리로 붙인다).</summary>
        public bool ViewportToSky(Vector2 vp, out Vector2 uv)
        {
            float x = 0.5f + (vp.x - 0.5f) / SafeW;
            float y = 0.5f + (vp.y - 0.5f) / SafeH;
            float u = (x - SkyX0) / (SkyX1 - SkyX0);
            float v = (y - SkyY0) / (SkyY1 - SkyY0);
            uv = new Vector2(u, v);
            const float margin = 0.06f;
            if (u < -margin || u > 1f + margin || v < -0.12f || v > 1f + margin) return false;
            uv = new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
            return true;
        }

        public Vector3 SkyToWorld(double u, double v, float depthZ)
        {
            var vp = SkyToViewport(u, v);
            var ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0));
            float t = (depthZ - ray.origin.z) / Mathf.Max(0.0001f, ray.direction.z);
            return ray.origin + ray.direction * t;
        }

        /// <summary>v 단위 반경을 해당 깊이의 월드 길이로.</summary>
        public float VToWorld(float rv, float depthZ)
        {
            var a = SkyToWorld(0.5, 0.0, depthZ);
            var b = SkyToWorld(0.5, 1.0, depthZ);
            return (b - a).magnitude * rv;
        }

        public Vector2 WorldToScreen(Vector3 w)
        {
            var s = cam.WorldToScreenPoint(w);
            return new Vector2(s.x, s.y);
        }

        public float WorldToPixels(float r, Vector3 at)
        {
            float d = Vector3.Dot(at - cam.transform.position, cam.transform.forward);
            return r / (2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * cam.pixelHeight;
        }

        public static float DepthFor(int shotId) => DepthZ[(shotId * 7 + 1) % 3];

        /// <summary>시각 반경(v 단위). 반경 강화 레벨당 +25%. 안전 영역 절반 이내.</summary>
        /// <summary>첫 불씨는 작게(하늘 높이의 11%), 꽃 크기 8단계에서 약 2.4배.</summary>
        public static float VisualRadiusV(int radiusLevel) => Mathf.Min(0.11f * (1f + (radiusLevel > 0 ? 0.18f : 0f) + 0.17f * radiusLevel), 0.5f);
    }
}
