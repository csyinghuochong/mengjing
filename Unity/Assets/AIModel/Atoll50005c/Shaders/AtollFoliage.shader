Shader "Atoll50005c/Foliage"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Texture", 2D) = "white" {}
        _Cutoff("Cutoff", Range(0,1)) = .3
        _Dark("Shade color", Color) = (.05,.2,.07,1)
        _Light("Sunlit color", Color) = (.6,.78,.2,1)
        _Crown("Crown centre xyz, radius (object space)", Vector) = (0,4,0,4)
        _Keep("Keep texture color", Range(0,1)) = 0
        _Sway("Sway", Float) = .06
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "AtollCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Dark, _Light, _Crown; float _Cutoff, _Keep, _Sway;
        CBUFFER_END
        sampler2D _MainTex;
        float3 Wind(float3 w, float h) { float t = _Time.y; w.xz += _Sway * h * float2(sin(t * 1.3 + w.x * .6 + w.y * .3), cos(t * 1.1 + w.z * .7)); return w; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct I { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 r:TEXCOORD1; float2 uv:TEXCOORD2; float3 n:TEXCOORD3; };
            I vert(A a)
            {
                I o; float3 rel = (a.p.xyz - _Crown.xyz) / _Crown.w;
                o.w = Wind(TransformObjectToWorld(a.p.xyz), saturate(rel.y * .5 + .5));
                o.p = TransformWorldToHClip(o.w); o.r = TransformObjectToWorldDir(rel, false); o.uv = a.uv; o.n = TransformObjectToWorldNormal(a.n + float3(0, 1e-4, 0)); return o;
            }
            half4 frag(I i) : SV_Target
            {
                half4 s = tex2D(_MainTex, i.uv); clip(s.a - _Cutoff);
                half3 src = LinearToSRGB(s.rgb); half l = dot(src, half3(.3, .55, .15));
                // 以树冠球面法线做体积明暗，叶片贴图只提供细节
                float3 n = normalize(i.r + float3(0, .15, 0));
                half lit = saturate(dot(n, normalize(float3(.12, 1, -.42))) * .5 + .5);
                lit *= smoothstep(.15, .95, length(i.r)) * .55 + .45;
                half3 c = lerp(Disp(_Dark), Disp(_Light), saturate(lit * lit * 1.05 + (l - .38) * .95));
                c = lerp(c, src * (.62 + .55 * lit), _Keep);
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
            struct I { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            I vert(float4 p:POSITION, float2 uv:TEXCOORD0) { I o; float3 rel = (p.xyz - _Crown.xyz) / _Crown.w; o.p = TransformWorldToHClip(Wind(TransformObjectToWorld(p.xyz), saturate(rel.y * .5 + .5))); o.uv = uv; return o; }
            half4 frag(I i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
    }
}
