#ifndef ATOLL50005C_COMMON
#define ATOLL50005C_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// 场景内石材/植被统一使用的日照方向（与离线烘焙的 SiteMap 阴影一致）
#define ATOLL_SUN normalize(float3(.46, 1, .36))

// SiteMap/PaintMap 覆盖的世界范围：x -80..80, z -56..104
float2 SiteUV(float2 xz) { return (xz + float2(80, 56)) / 160; }

// 颜色全部按显示空间(sRGB)计算，输出前再转线性，和 50005 的做法一致
half3 AtollLight(half3 albedo, float3 n, float3 V, half sun, half ao, half gloss, half metal)
{
    float3 L = ATOLL_SUN;
    half3 ambient = lerp(half3(.50, .47, .45), half3(.67, .69, .72), n.y * .5 + .5) * ao;
    half diffuse = saturate(dot(n, L)) * sun;
    half3 c = albedo * (ambient + half3(.53, .47, .37) * diffuse);
    float3 H = normalize(L + V);
    half spec = pow(saturate(dot(n, H)), exp2(3 + 6 * gloss)) * sun;
    c += spec * (.05 + .22 * gloss + .55 * metal) * lerp(half3(1, .97, .9), half3(1, .80, .42), metal);
    c += metal * albedo * pow(1 - saturate(dot(n, V)), 3) * .8;
    return c;
}
half3 Disp(float4 c) { return LinearToSRGB(c.rgb); } // Color 属性在线性工程里会被转线性，这里转回显示空间
half4 AtollOut(half3 c) { return half4(SRGBToLinear(saturate(c)), 1); }
#endif
