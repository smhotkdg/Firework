// 강물: 하늘 반사(프레넬), 잔물결, 그리고 밝은 광원 최대 12개를 세로로 긴 흔들리는 색 띠로 합성 (§10.2)
// 모든 입자를 반사 카메라로 다시 그리지 않는다.
Shader "FW/Water"
{
    Properties
    {
        _WaterDeep ("Deep", Color) = (0.02, 0.05, 0.1, 1)
        _WaterFar ("Far", Color) = (0.06, 0.12, 0.22, 1)
        _WaterSky ("Sky Reflection", Color) = (0.12, 0.12, 0.26, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _WaterDeep;
            float4 _WaterFar;
            float4 _WaterSky;
            CBUFFER_END

            float4 _FWReflPos[12];  // xyz 광원 위치, w 반경(월드)
            float4 _FWReflCol[12];  // rgb 밝기, w 세로 늘림

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 clip : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.clip = o.positionCS;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float3 V = _WorldSpaceCameraPos - ws;
                float dist = length(V);
                V /= dist;
                float t = _Time.y;

                float w1 = sin(ws.x * 0.35 + ws.z * 1.1 + t * 1.3)
                         + sin(ws.x * -0.6 + ws.z * 2.3 + t * 1.9) * 0.5
                         + sin(ws.x * 1.7 + ws.z * 4.1 - t * 2.7) * 0.25;

                float fres = pow(1.0 - saturate(V.y), 5.0);
                float3 col = lerp(_WaterDeep.rgb, _WaterFar.rgb, saturate(dist / 90.0));
                col += _WaterSky.rgb * fres * (0.85 + 0.15 * w1);
                // 잔물결의 미세한 하이라이트
                col += _WaterSky.rgb * 0.25 * saturate(w1 - 1.1) * saturate(1.0 - dist / 60.0);

                // 중간 텍스처로 그릴 때 투영 행렬의 y가 뒤집히므로 위쪽을 +y로 맞춘다
                float fy = _ProjectionParams.x;
                float2 ndc = i.clip.xy / i.clip.w;
                ndc.y *= fy;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float ripple = sin(ws.z * 3.1 + t * 2.2 + ws.x * 0.3)
                             + 0.6 * sin(ws.z * 7.3 - t * 3.1 + ws.x * 0.8)
                             + 0.35 * sin(ws.z * 13.0 + t * 4.0);
                float band = saturate(0.5 + 0.5 * sin(ws.z * 4.6 + t * 1.7 + sin(ws.x * 0.4 + t) * 1.5));
                band = 0.3 + 0.7 * band * band;

                float3 refl = 0;
                [loop]
                for (int k = 0; k < 12; k++)
                {
                    float4 sc = _FWReflCol[k];
                    if (sc.r + sc.g + sc.b < 0.002) continue;
                    float4 sp = _FWReflPos[k];
                    float4 mc = mul(UNITY_MATRIX_VP, float4(sp.x, -sp.y, sp.z, 1));
                    float4 bc = mul(UNITY_MATRIX_VP, float4(sp.x, 0, sp.z, 1));
                    float2 mn = mc.xy / mc.w;
                    float2 bn = bc.xy / bc.w;
                    mn.y *= fy;
                    bn.y *= fy;
                    float rad = sp.w / mc.w * UNITY_MATRIX_P[1][1];
                    float wx = rad * 0.62 + 0.007;
                    float dx = (ndc.x - mn.x) * aspect + ripple * (wx * 0.22 + 0.004);
                    float gx = exp(-dx * dx / (wx * wx));

                    // 광원 바로 아래 수면(bn)에서 거울상(mn)까지 이어지는 기둥
                    float top = bn.y;
                    float bottom = mn.y;
                    float span = max(top - bottom, 1e-4);
                    float s = (top - ndc.y) / span;
                    float gy;
                    if (s < 0) gy = exp(-pow((ndc.y - top) / 0.012, 2.0));
                    else if (s <= 1) gy = lerp(0.35, 1.0, s);
                    else gy = exp(-pow((bottom - ndc.y) / max(rad * sc.w, 0.02), 2.0));
                    refl += sc.rgb * gx * gy;
                }
                col += refl * band * (0.6 + 0.6 * fres);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
