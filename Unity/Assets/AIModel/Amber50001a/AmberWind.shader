Shader "Amber50001a/Meadow" {
Properties{
_MainTex("Atlas",2D)="white"{}
_Tint("Tint",Color)=(1,1,1,1)
_Base("Base",Float)=0
_Inv("Scale",Float)=1
_Grass("Grass",Float)=0
_Cut("Clip",Float)=.4
}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
Pass{Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _MainTex;
CBUFFER_START(UnityPerMaterial)
float4 _Tint,_MainTex_ST;
float _Base,_Inv,_Grass,_Cut;
CBUFFER_END
struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct I{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 data:TEXCOORD1;};
I vert(A a){
UNITY_SETUP_INSTANCE_ID(a);I o;float3 p=TransformObjectToWorld(a.pos.xyz);
float t=_Time.y;
float h=saturate((a.pos.y-_Base)*_Inv);
float f=sin(dot(p.xz,float2(.31,.19))-t*1.73)+.42*sin(dot(p.xz,float2(.83,-.4))-t*2.24);
p.xz+=float2(1,.34)*h*h*f*lerp(.255,.068,saturate(_Grass));
o.pos=TransformWorldToHClip(p);o.uv=a.uv*_MainTex_ST.xy+_MainTex_ST.zw;
o.data=float3(h,.5+.28*sin(p.x*.78+p.z*.39)+.22*sin(p.z*1.42-p.x*.31),dot(TransformObjectToWorldNormal(a.n),normalize(float3(-.4,.8,-.3))));
return o;}
half4 frag(I i):SV_Target{
float4 tex=tex2D(_MainTex,i.uv);clip(tex.a-_Cut);
float h=i.data.x;float v=i.data.y;
float3 c=tex.rgb*_Tint.rgb*(.68+.38*saturate(i.data.z)+.17*h);

if(_Grass>.5){
float n=tex2D(_MainTex,i.uv*.25).r;
c=lerp(float3(.054,.031,.009),lerp(float3(.115,.157,.027),float3(.252,.197,.038),v),pow(h,.73))*(.87+.24*n+.14*i.data.z);
}else{
float lum=dot(tex.rgb,float3(.3,.55,.15));
if(_Grass<-.5){
float l=saturate((.199+lum*.51+.15*i.data.z)*(.5+.55*h)*(.74+.42*v));
c=lerp(float3(.038,.003,.013),float3(.73,.025,.046),l*l);
if(_Tint.g>.22 && _Tint.r<.4)c=lerp(c,tex.rgb*.27,.38);
}else c*=float3(.54,.59,.7);
}
return half4(c,1);}
ENDHLSL
}
}}
