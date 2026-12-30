Shader "FW/Cedar"
{
    Properties { _SurfaceType ("Deck / Carriage / Enamel", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _SurfaceType;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 tint : TEXCOORD2;
                float emit : TEXCOORD3;
            };
            Varyings vert(float3 pos : POSITION, float3 n : NORMAL, float4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                o.tint = color.rgb;
                o.emit = uv.x;
                return o;
            }

            float hash(float2 v)
            {
                float3 p = frac(v.xyx*float3(.1031,.1030,.0973));
                p += dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float noise2(float2 p)
            {
                float2 cell = floor(p), t = smoothstep(0,1,frac(p));
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),t.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),t.x),t.y);
            }
            float4 frag(Varyings i) : SV_Target
            {
                if (_SurfaceType > .5)
                {
                    float3 n = normalize(i.normal);
                    float3 v = normalize(_WorldSpaceCameraPos-i.world);
                    float3 light = FWAmbient(n)+.7*FWPointLights(i.world,n)+2.5*i.emit;
                    float3 q = TransformWorldToObject(i.world);
                    float3 albedo = i.tint;
                    float3 h = normalize(v+normalize(float3(-1,.52,-.35)));
                    float gloss = pow(saturate(dot(n,h)),28);
                    float rim = pow(1-saturate(dot(v,n)),3);
                    float metal = smoothstep(.37,.54,albedo.r);
                    if (_SurfaceType < 1.5)
                    {
                        float2 grainUV = float2(q.x+q.z, q.y);
                        grainUV.y += .012*noise2(grainUV*9);
                        albedo *= lerp(.75+.36*noise2(grainUV*float2(6,183)),1,metal);
                        light *= .55+.45*smoothstep(0,.19,q.y);
                    }
                    else
                    {
                        light *= .68+.32*smoothstep(-.18,.05,q.y);
                        gloss += .25*pow(saturate(dot(n,normalize(float3(.86,.16,-.52)))),16);
                    }
                    float3 shine = lerp(float3(.19,.25,.36),float3(.94,.61,.25),metal);
                    float3 outCol = albedo*light + (gloss+.24*rim)*shine*step(.02,i.emit);
                    return float4(FWFog(outCol,i.world),1);
                }
                float2 p = i.world.xz;
                float lane = floor(p.x/.425);
                float seed = hash(float2(lane,12));
                float2 knot = float2((lane+.28+.44*seed)*.425, .45+seed*5.8);
                float2 d = (p-knot)*float2(12,4);
                float r = dot(d,d);
                float bend = d.x*.05*exp(-r) + .018*noise2(p*float2(6,1.9));
                float2 uv = float2(p.x-bend,p.y);
                float grain = .76+.37*noise2(uv*float2(73,2.1))+.14*noise2(uv*float2(210,8));
                grain *= 1-.36*exp(-r*5)-.12*exp(-r)*sin(23*sqrt(r));
                float2 side = float2(abs(p.x),p.y);
                float2 delta = side-float2(3.08,1.03);
                float lamp = rcp(1+dot(delta,delta)*1.7);
                float2 baseEdge = max(abs(p-float2(0,.3))-float2(.465,.26),0);
                float shade = .16+.84*smoothstep(0,.29,length(baseEdge));
                shade *= .32+.68*smoothstep(.24,.43,max(abs(delta.x),abs(delta.y)));
                shade *= .46+.54*smoothstep(.12,.6,length((p-float2(.12,.46))*float2(1,.66)));
                shade *= .42+.58*smoothstep(.14,.43,min(distance(side,float2(2.78,2.36)),distance(side,float2(3.52,5.07))));
                float3 light = FWAmbient(i.normal) + .6*FWPointLights(i.world,i.normal)
                             + float3(2.2,1.13,.42)*lamp + float3(.078,.048,.032);
                return float4(FWFog(i.tint*grain*light*shade,i.world),1);
            }
            ENDHLSL
        }
    }
}
