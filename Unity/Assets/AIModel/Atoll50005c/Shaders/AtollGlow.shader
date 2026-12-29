Shader "Atoll50005c/Glow"
{
    // 灯光晕：顶点都在灯心，uv 展开成朝向相机的面片，uv 绝对值即半径(米)
    Properties { _Color("Color", Color) = (1,.55,.16,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Blend SrcAlpha One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "AtollCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END
            struct I { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half k:TEXCOORD1; };
            I vert(float4 p:POSITION, float2 uv:TEXCOORD0)
            {
                I o; float3 w = TransformObjectToWorld(p.xyz); float3 v = TransformWorldToView(w); v.xy += uv; v.z += .5;
                o.p = mul(UNITY_MATRIX_P, float4(v, 1)); o.uv = sign(uv); o.k = .88 + .12 * sin(_Time.y * 4.3 + w.x * 2 + w.z); return o;
            }
            half4 frag(I i) : SV_Target { half r = saturate(1 - length(i.uv)); return half4(_Color.rgb, _Color.a * r * r * i.k); }
            ENDHLSL
        }
    }
}
