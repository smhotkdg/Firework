#ifndef FW_COMMON_INCLUDED
#define FW_COMMON_INCLUDED

// 0..3: 불꽃 동적 광원, 4..7: 등롱 같은 정적 광원. xyz 위치, w 범위
float4 _FWLightPos[8];
float4 _FWLightCol[8];

float4 _FWAmbTop;
float4 _FWAmbBottom;
float4 _FWMoonDir;
float4 _FWMoonCol;
float4 _FWFogCol;
float4 _FWFogParams;   // x 밀도, y 최대

float3 FWAmbient(float3 n)
{
    float h = n.y * 0.5 + 0.5;
    float3 amb = lerp(_FWAmbBottom.rgb, _FWAmbTop.rgb, h);
    amb += _FWMoonCol.rgb * saturate(dot(n, _FWMoonDir.xyz) * 0.7 + 0.3);
    return amb;
}

float3 FWPointLights(float3 p, float3 n)
{
    float3 s = 0;
    [unroll]
    for (int k = 0; k < 8; k++)
    {
        float3 L = _FWLightPos[k].xyz - p;
        float d2 = dot(L, L);
        float r = max(_FWLightPos[k].w, 0.001);
        float q = d2 / (r * r);
        float win = saturate(1.0 - q * 0.25);
        float att = win * win / (1.0 + q * 1.5);
        float3 l = L * rsqrt(max(d2, 1e-4));
        float ndl = saturate(dot(n, l) * 0.6 + 0.4);
        s += _FWLightCol[k].rgb * att * ndl;
    }
    return s;
}

float3 FWFog(float3 c, float3 p)
{
    float d = distance(p, _WorldSpaceCameraPos);
    float f = 1.0 - exp(-d * _FWFogParams.x);
    f = min(f, _FWFogParams.y);
    return lerp(c, _FWFogCol.rgb, f);
}

float FWHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

#endif
