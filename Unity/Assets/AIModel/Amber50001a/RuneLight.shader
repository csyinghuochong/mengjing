Shader "Map50001a/RuneLight"{
SubShader{
Tags{"Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
Pass{
Blend One One ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct I{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 d:TEXCOORD1;};
I vert(float4 pos:POSITION,float2 uv:TEXCOORD0){
I o;float3 b=TransformObjectToWorld(float3(0,0,0));float t=_Time.y+dot(b.xz,float2(.59,.37));
float id=pos.x;float2 q=uv*2-1;float s=length(TransformObjectToWorldDir(float3(1,0,0),false));
float3 p=b;float k=.0;float r=.0;
if(id<.5){float a=length(_WorldSpaceCameraPos-b);p+=normalize(_WorldSpaceCameraPos-b)*1.14*s;r=1.72*s;k=.22+.058*sin(t*1.85);}
else{
float h=frac(id*.618+t*(.183+.044*sin(id*9)));float a=6.28*id*.382+t*.64+1.75*h;
p+=float3(cos(a)*(1.21+.23*sin(id)),(h-.52)*4.05,sin(a)*1.24)*s;
r=s*(.115+.05*cos(id*26));k=sin(h*3.14159)*(.72+.36*sin(t*4+id));}
float3 offset=mul((float3x3)UNITY_MATRIX_I_V,float3(q*r,0));
o.p=TransformWorldToHClip(p+offset);o.uv=q;o.d=float2(k,id);return o;}
half4 frag(I i):SV_Target{
float2 q=abs(i.uv);float a=saturate(1-dot(q,q));float f=a*a*a;
if(i.d.y>.5)f=.25*f+1.6*pow(a,17)+.55*saturate(1-q.x*13-q.y)*a;
return half4(float3(.09,.74,1)*f*i.d.x,1);}
ENDHLSL
}
}
}
