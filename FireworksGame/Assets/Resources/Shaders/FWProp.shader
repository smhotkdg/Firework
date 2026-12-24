// 강변 소품: 정점 색 알베도, 달빛·하늘 환경광, 불꽃 점광원, 림, 안개, 바람 흔들림(uv.y)과 발광(uv.x)
Shader "FW/Prop"
{
    Properties
    {
        _Emit ("Emission Multiplier", Float) = 1
        _FogMul ("Fog Multiplier", Float) = 1
        _LightMul ("Firework Light Multiplier", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Emit;
            float _FogMul;
            float _LightMul;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float emit : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float sway = i.uv.y;
                float t = _Time.y;
                ws.x += sin(t * 1.7 + ws.x * 0.9 + ws.z * 0.6) * 0.06 * sway;
                ws.z += cos(t * 1.3 + ws.x * 0.5) * 0.03 * sway;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.emit = i.uv.x;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 albedo = i.color.rgb;
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 amb = FWAmbient(n);
                float3 fw = FWPointLights(i.positionWS, n) * _LightMul;
                float rim = pow(1.0 - saturate(dot(n, V)), 3.0);
                float3 col = albedo * (amb + fw) + fw * rim * 0.25 * (0.4 + albedo);
                col += albedo * i.emit * _Emit * 2.5;
                float3 fogged = FWFog(col, i.positionWS);
                col = lerp(col, fogged, _FogMul);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
