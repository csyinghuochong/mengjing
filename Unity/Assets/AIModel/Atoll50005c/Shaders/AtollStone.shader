Shader "Atoll50005c/Stone"
{
    Properties
    {
        [Enum(Floor,0,Wall,1,Coping,2,Prop,3,Rock,4)] _Mode("Surface", Float) = 0
        _Tint("Tint (display space multiplier)", Vector) = (1,1,1,1)
        _Tile("World units per tile", Float) = 11
        _Bump("Normal strength", Float) = 1
        [NoScaleOffset] _Albedo("Color", 2D) = "white" {}
        [NoScaleOffset] _Normal("Normal RG", 2D) = "gray" {}
        [NoScaleOffset] _Mask("Metal AO Moss Smooth", 2D) = "white" {}
        [NoScaleOffset] _Site("Site: shadow, ao, inlay", 2D) = "white" {}
        [NoScaleOffset] _Paint("Paint: grass, lamp, dirt, sea", 2D) = "black" {}
        [NoScaleOffset] _Noise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "AtollCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint; float _Mode, _Tile, _Bump;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            sampler2D _Albedo, _Normal, _Mask, _Site, _Paint, _Noise;
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; };
            struct I { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:TEXCOORD3; };
            I vert(A a) { I o; o.w = TransformObjectToWorld(a.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(a.n); o.uv = a.uv; o.c = a.c; return o; }
            half4 frag(I i) : SV_Target
            {
                float3 p = i.w, n = normalize(i.n), V = normalize(_WorldSpaceCameraPos - p);
                half patches = tex2D(_Noise, p.xz / 31).a, grain = tex2D(_Noise, (p.xz + p.y * float2(.23, .63)) / 6.3).a;
                half3 col; half4 mask; half sun = 1, ao = 1, gloss, moss;
                if (_Mode < .5)
                {
                    float2 q = p.xz / _Tile;
                    half3 site = tex2D(_Site, SiteUV(p.xz)).rgb;
                    half4 paint = tex2D(_Paint, SiteUV(p.xz));
                    col = LinearToSRGB(tex2D(_Albedo, q).rgb); mask = tex2D(_Mask, q);
                    half top = smoothstep(.5, .8, n.y);
                    half2 b = (tex2D(_Normal, q).rg * 2 - 1) * _Bump * top;
                    n = normalize(n + float3(b.x, 0, b.y));
                    col *= _Tint.rgb * (.93 + .16 * patches);
                    sun = lerp(.8, site.r, top); ao = site.g * lerp(1, mask.g, .7);
                    // 深色石条镶边：B 通道是到镶边中心线的距离(0..1米)
                    float d = site.b, aa = max(fwidth(d), .012);
                    half band = 1 - smoothstep(.135 - aa, .135 + aa, d);
                    half groove = (1 - smoothstep(.17, .17 + aa * 2, d)) * (1 - band);
                    half3 slate = half3(.50, .475, .445) * (.82 + .32 * grain);
                    slate *= .8 + .2 * smoothstep(.02, .06, abs(frac((p.x + p.z) * .72) - .5));
                    col = lerp(col, slate, band * .86 * top); col *= 1 - .3 * groove * top;
                    // 泥土/苔藓/草地
                    half dirt = paint.b * smoothstep(.25, .85, grain + mask.b * .5);
                    col = lerp(col, half3(.47, .47, .29) * (.7 + .5 * grain), saturate(dirt) * .6 * top);
                    half g = smoothstep(.36, .56, paint.r + (grain - .5) * .55) * top;
                    half3 turf = lerp(half3(.16, .31, .09), half3(.45, .60, .19), saturate(grain * 1.25 - .08 + (patches - .5) * .5));
                    half rim = smoothstep(.22, .42, paint.r + (grain - .5) * .55) * top;
                    col = lerp(col, half3(.43, .37, .24) * (.7 + .5 * grain), rim * .7);
                    col = lerp(col, turf, g); ao = lerp(ao, site.g, g);
                    if (top < .5) col *= .90;
                    gloss = lerp(.2, mask.a * .5, .6) * (1 - g);
                    half3 c = AtollLight(col, n, V, sun, ao, gloss, 0);
                    c += col * half3(1, .62, .22) * paint.g * .55;
                    return AtollOut(c);
                }
                float3 t = 0;
                if (_Mode < 1.5)
                {
                    float2 q = i.uv / _Tile;
                    col = LinearToSRGB(tex2D(_Albedo, q).rgb); mask = tex2D(_Mask, q);
                    half2 b = (tex2D(_Normal, q).rg * 2 - 1) * _Bump;
                    t = normalize(cross(float3(0, 1, 0), n) + float3(1e-5, 0, 0));
                    n = normalize(n + t * b.x + float3(0, b.y, 0));
                    half l = dot(col, half3(.3, .55, .15));
                    col = lerp(l.xxx * half3(1.05, .99, .86), col, .35) * _Tint.rgb;
                    moss = saturate(mask.b * .6 + smoothstep(3.7, 1.2, p.y + (grain - .5) * 2.6) * .9);
                    moss *= smoothstep(.34, .72, grain * .6 + patches * .6);
                    col = lerp(col, half3(.34, .39, .20) * (.55 + .75 * grain), moss * .75);
                    // 檐口下方的接触暗部
                    ao = mask.g * i.c.a;
                    gloss = .2;
                }
                else
                {
                    float3 w = pow(abs(n), 4); w /= w.x + w.y + w.z;
                    float2 x = p.zy / _Tile, y = p.xz / _Tile, z = p.xy / _Tile;
                    col = LinearToSRGB(tex2D(_Albedo, x).rgb * w.x + tex2D(_Albedo, y).rgb * w.y + tex2D(_Albedo, z).rgb * w.z);
                    mask = tex2D(_Mask, x) * w.x + tex2D(_Mask, y) * w.y + tex2D(_Mask, z) * w.z;
                    half2 bx = tex2D(_Normal, x).rg * 2 - 1, by = tex2D(_Normal, y).rg * 2 - 1, bz = tex2D(_Normal, z).rg * 2 - 1;
                    n = normalize(n + (float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.xy, 0) * w.z) * _Bump);
                    half l = dot(col, half3(.3, .55, .15));
                    if (_Mode < 3.5)
                    {
                        col = lerp(col, half3(.90, .80, .65) * (.58 + .72 * l), .62) * _Tint.rgb * (.92 + .16 * patches);
                        // 石栏分块缝：uv.x 是沿线长度，仅 Coping
                        if (_Mode < 2.5 && i.uv.x > -900)
                        {
                            float k = i.uv.x / 1.45; float j = abs(frac(k) - .5) * 1.45; float aa = max(fwidth(i.uv.x), .01);
                            half joint = smoothstep(.70 - aa, .70 + aa * .5, j);
                            col *= 1 - .42 * joint; col *= .95 + .09 * frac(sin(floor(k + .5) * 12.9) * 437.5);
                        }
                        moss = saturate(mask.b * .5 + patches - .55) * smoothstep(.45, .8, grain);
                        col = lerp(col, half3(.42, .46, .25) * (.6 + .6 * grain), moss * .5);
                    }
                    else
                    {
                        col = lerp(half3(.30, .28, .26), half3(.68, .63, .56), l) * _Tint.rgb * (.8 + .4 * grain);
                        col = lerp(col, half3(.27, .31, .17), smoothstep(.55, .85, grain) * .35 * n.y);
                        ao = smoothstep(-.2, 3.2, p.y) * .4 + .6;
                    }
                    ao *= lerp(1, mask.g, .6) * i.c.a;
                    gloss = .22;
                }
                // 水线附近潮湿变暗、水下偏青
                half wet = 1 - smoothstep(1.35, 2.3, p.y + (grain - .5) * .5);
                col *= lerp(half3(1, 1, 1), half3(.62, .72, .70), wet);
                gloss = lerp(gloss, .65, wet);
                half3 c = AtollLight(col, n, V, sun, ao, gloss, 0);
                if (p.y < 1.32) c = lerp(c * half3(.55, 1.05, .98), half3(.02, .30, .29), saturate((1.3 - p.y) * .3));
                return AtollOut(c);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p:POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
