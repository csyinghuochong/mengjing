Shader "Atoll50005c/Painted"
{
    // 顶点色：rgb 固有色，a = 自发光。金属灯具、花瓶、日晷针、旗杆等
    Properties
    {
        [NoScaleOffset] _MainTex("Texture", 2D) = "white" {}
        _Metal("Metal", Range(0,1)) = .5
        _Gloss("Gloss", Range(0,1)) = .55
        _Flutter("Cloth flutter", Float) = 0
        _Emit("Vertex alpha emission", Range(0,1)) = 1
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "AtollCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Metal, _Gloss, _Flutter, _Emit, _Cull;
        CBUFFER_END
        sampler2D _MainTex;
        float3 Flutter(float3 w, float2 uv) { w.z += _Flutter * (1 - uv.y) * sin(_Time.y * 1.7 + uv.y * 4 + w.x); return w; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; };
            struct I { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:TEXCOORD3; };
            I vert(A a) { I o; o.w = Flutter(TransformObjectToWorld(a.p.xyz), a.uv); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(a.n); o.uv = a.uv; o.c = a.c; return o; }
            half4 frag(I i) : SV_Target
            {
                half4 s = tex2D(_MainTex, i.uv); clip(s.a - .4);
                float3 V = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); if (dot(n, V) < 0) n = -n;
                half3 col = LinearToSRGB(s.rgb) * i.c.rgb;
                half metal = _Metal * step(i.c.b, i.c.r);
                half3 c = AtollLight(col, n, V, 1, 1, _Gloss, metal);
                half pulse = .93 + .07 * sin(_Time.y * 5 + i.w.x * 3 + i.w.z);
                c = lerp(c, i.c.rgb * pulse * 1.08, i.c.a * _Emit);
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
            I vert(float4 p:POSITION, float2 uv:TEXCOORD0) { I o; o.p = TransformWorldToHClip(Flutter(TransformObjectToWorld(p.xyz), uv)); o.uv = uv; return o; }
            half4 frag(I i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - .4); return 0; }
            ENDHLSL
        }
    }
}
