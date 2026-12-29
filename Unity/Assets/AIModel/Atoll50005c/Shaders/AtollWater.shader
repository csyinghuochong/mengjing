Shader "Atoll50005c/Water"
{
    Properties
    {
        [NoScaleOffset] _Paint("Paint (A = distance to shore)", 2D) = "white" {}
        [NoScaleOffset] _Site("Site (R = shadow)", 2D) = "white" {}
        [NoScaleOffset] _Wave("Wave", 2D) = "gray" {}
        [NoScaleOffset] _Caustic("Caustic web", 2D) = "black" {}
        _Shallow("Shallow", Color) = (.05,.55,.49,1)
        _Deep("Deep", Color) = (.0,.235,.285,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "AtollCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Shallow, _Deep;
            CBUFFER_END
            sampler2D _Paint, _Site, _Wave, _Caustic;
            struct I { float4 p:SV_POSITION; float3 w:TEXCOORD0; };
            I vert(float4 v:POSITION) { I o; o.w = TransformObjectToWorld(v.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(I i) : SV_Target
            {
                float2 p = i.w.xz; float t = _Time.y;
                half4 a = tex2D(_Wave, p * .058 + t * float2(.011, .007));
                half4 b = tex2D(_Wave, p.yx * .097 - t * float2(.008, .010));
                half2 d = a.rg + b.gr - 1;
                float2 uv = SiteUV(p + d * .35);
                float2 inside = saturate(min(uv, 1 - uv) * 40);
                half s = lerp(1, tex2D(_Paint, uv).a, inside.x * inside.y);    // sqrt(dist/20)
                half dist = s * s * 20;
                half swell = tex2D(_Wave, p * .013 + t * .003).a;
                half3 c = lerp(Disp(_Shallow), Disp(_Deep), smoothstep(.12, 1.05, s + (swell - .5) * .26));
                c *= .84 + .32 * (a.a * .5 + b.a * .5) + d.x * .35;
                // 焦散光网，只在浅水明显
                half web = min(tex2D(_Caustic, p * .105 + d * .11 + t * .012).r, tex2D(_Caustic, p.yx * .083 - d * .11 - t * .010).r);
                web = web * web * 2.4;
                c += half3(.26, .52, .42) * web * (.05 + .95 * smoothstep(.95, .22, s)) * smoothstep(.25, .75, swell + (1 - s) * .35);
                half sun = lerp(1, tex2D(_Site, SiteUV(p + d * .5)).r, inside.x * inside.y);
                c *= lerp(half3(.62, .70, .76), half3(1, 1, 1), sun);
                // 贴岸泡沫 + 一圈缓慢外扩的细浪
                half n = a.a * .6 + b.b * .6;
                half foam = 1 - smoothstep(.10, .62, dist + (n - .5) * .55);
                half ripple = (1 - smoothstep(.0, .09, abs(dist - .95 - .22 * sin(t * .8 + swell * 9) + (n - .5) * .5))) * .38;
                c = lerp(c, half3(.86, .97, .94), saturate(foam * .85 + ripple));
                return half4(SRGBToLinear(saturate(c)), saturate(.93 + .07 * s + foam));
            }
            ENDHLSL
        }
    }
}
