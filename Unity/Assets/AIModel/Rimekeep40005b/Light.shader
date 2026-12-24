Shader "Rimekeep40005b/Halo" {
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"}
 Pass{Blend One One ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 struct A{float4 p:POSITION;float3 c:COLOR;float2 uv:TEXCOORD0;};
 struct I{float4 p:SV_POSITION;float3 c:COLOR;float2 uv:TEXCOORD0;};
 I vert(A a){I i;float3 v=TransformWorldToView(TransformObjectToWorld(a.p.xyz));v.xy+=a.uv*a.c.z;v.z+=.38*a.c.z;i.p=mul(UNITY_MATRIX_P,float4(v,1));i.c=a.c;i.uv=a.uv;return i;}
 half4 frag(I i):SV_Target{float r=length(i.uv);return half4((i.c.x>.5?float3(1,.24,.018)*(.88+.12*sin(_Time.y*9+i.p.x*.012)):float3(.01,.36,.85))*pow(saturate(1-r),3)*1.7,1);}
 ENDHLSL
 }}}