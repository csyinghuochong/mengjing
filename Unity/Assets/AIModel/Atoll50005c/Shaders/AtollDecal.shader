Shader "Atoll50005c/Decal"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Emblem", 2D) = "white" {}
        [NoScaleOffset] _Site("Site", 2D) = "white" {}
        [NoScaleOffset] _Noise("Noise", 2D) = "gray" {}
        _UseSite("Use baked shadow", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry+50" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "AtollCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _UseSite;
            CBUFFER_END
            sampler2D _MainTex, _Site, _Noise;
            struct I { float4 p:SV_POSITION; float3 w:TEXCOORD0; float2 uv:TEXCOORD1; };
            I vert(float4 p:POSITION, float2 uv:TEXCOORD0) { I o; o.w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.w); o.uv = uv; return o; }
            half4 frag(I i) : SV_Target
            {
                half4 s = tex2D(_MainTex, i.uv); half3 col = LinearToSRGB(s.rgb);
                half3 site = lerp(half3(1, 1, 1), tex2D(_Site, SiteUV(i.w.xz)).rgb, _UseSite);
                half grain = tex2D(_Noise, i.w.xz / 5).a;
                half gold = smoothstep(.12, .35, col.r - col.b);
                float3 n = normalize(float3((grain - .5) * .3, 1, (grain - .5) * .2)), V = normalize(_WorldSpaceCameraPos - i.w);
                half3 c = AtollLight(col * (.86 + .28 * grain), n, V, site.r, site.g, .5, gold * .5);
                return half4(SRGBToLinear(saturate(c)), s.a * (.86 + .14 * smoothstep(.2, .5, grain)));
            }
            ENDHLSL
        }
    }
}
