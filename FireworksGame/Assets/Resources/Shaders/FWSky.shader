// 여름밤 하늘: 남색 그라데이션, 반짝이는 별, 은하수 안개, 불꽃 주변 대기 산란
Shader "FW/Sky"
{
    Properties
    {
        _SkyZenith ("Zenith", Color) = (0.035, 0.075, 0.2, 1)
        _SkyHorizon ("Horizon", Color) = (0.16, 0.13, 0.3, 1)
        _SkyLow ("Below", Color) = (0.03, 0.04, 0.1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Front
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _SkyZenith;
            float4 _SkyHorizon;
            float4 _SkyLow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float3 Stars(float2 p, float thresh, float bright, float seed)
            {
                float2 c = floor(p);
                float2 f = frac(p);
                float h = FWHash21(c + seed);
                if (h < thresh) return 0;
                float2 pos = float2(FWHash21(c + 1.7 + seed), FWHash21(c + 3.1 + seed)) * 0.7 + 0.15;
                float2 dd = f - pos;
                float d2 = dot(dd, dd);
                float tw = 0.6 + 0.4 * sin(_Time.y * (1.2 + h * 3.5) + h * 61.0);
                float k = (h - thresh) / (1.0 - thresh);
                float s = exp(-d2 * 45.0) * tw * bright * (0.25 + 0.75 * k * k);
                float3 tint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.9, 0.75), FWHash21(c + 9.2));
                return tint * s;
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = FWHash21(i), b = FWHash21(i + float2(1, 0)), c = FWHash21(i + float2(0, 1)), d = FWHash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.positionWS - _WorldSpaceCameraPos);
                float h = d.y;
                float3 col = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, smoothstep(0.0, 0.42, h));
                col = lerp(_SkyLow.rgb, col, smoothstep(-0.06, 0.0, h));

                float2 sp = float2(atan2(d.x, d.z), asin(clamp(d.y, -1, 1)));
                float starMask = smoothstep(0.03, 0.16, h);
                col += (Stars(sp * 170.0, 0.991, 0.75, 0.0) + Stars(sp * 95.0, 0.9955, 1.3, 13.7)) * starMask;

                // 은하수 같은 아주 옅은 띠
                float band = exp(-pow((sp.y - 0.75 - sp.x * 0.3) * 6.0, 2.0));
                float neb = Noise(sp * 7.0) * 0.7 + Noise(sp * 19.0) * 0.3;
                col += float3(0.022, 0.02, 0.05) * band * neb * starMask;

                // 지평선 근처의 따뜻한 마을빛 번짐
                col += float3(0.09, 0.05, 0.05) * exp(-max(h, 0) * 28.0) * smoothstep(-0.02, 0.01, h);

                // 불꽃 주변 대기 산란
                [unroll]
                for (int k = 0; k < 4; k++)
                {
                    float3 ld = normalize(_FWLightPos[k].xyz - _WorldSpaceCameraPos);
                    float a = saturate(dot(d, ld));
                    col += _FWLightCol[k].rgb * (pow(a, 700.0) * 0.30 + pow(a, 70.0) * 0.06 + pow(a, 12.0) * 0.012);
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
