// 옅은 화약 연기. 알파 혼합, 정점 색에 조명이 미리 곱해져 있다. uv.z = 불투명도, uv.w = 무늬 시드
Shader "FW/Smoke"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FWCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv;
                return o;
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
                float2 p = i.uv.xy;
                float r2 = dot(p, p);
                float f = saturate(1.0 - r2);
                float n = Noise(p * 2.3 + i.uv.w * 7.0) * 0.6 + Noise(p * 5.1 - i.uv.w * 3.0) * 0.4;
                float a = f * f * (0.45 + 0.55 * n) * i.uv.z;
                return float4(i.color.rgb, a);
            }
            ENDHLSL
        }
    }
}
