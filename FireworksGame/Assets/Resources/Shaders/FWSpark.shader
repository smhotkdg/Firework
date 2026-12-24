// 불꽃 입자. 가산 혼합. uv.w 모양: 0 꼬리 리본, 1 둥근 빛, 2+ 고리(두께 = w-2)
// uv.z 는 HDR 밝기. 정점 색은 선형 색상.
Shader "FW/Spark"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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

            float4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy;
                float I = i.uv.z;
                float shape = i.uv.w;
                float3 c = i.color.rgb;
                float3 o;
                if (shape < 0.5)
                {
                    float f = saturate(1.0 - p.y * p.y);
                    float core = f * f * f * f;
                    core *= core;
                    o = c * I * f * f + I * 0.4 * core * float3(1.0, 0.96, 0.88);
                }
                else if (shape < 1.5)
                {
                    float r2 = dot(p, p);
                    float f = saturate(1.0 - r2);
                    o = c * I * (f * f * f * 0.55 + exp(-r2 * 16.0) * 0.9) + I * 0.25 * exp(-r2 * 60.0);
                }
                else
                {
                    float th = max(shape - 2.0, 0.01);
                    float r = length(p);
                    float d = abs(r - (1.0 - th));
                    float f = saturate(1.0 - d / th);
                    o = c * I * f * f;
                }
                return float4(o, 1);
            }
            ENDHLSL
        }
    }
}
