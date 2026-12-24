Shader "Nacre40005b/Hearth" {
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent"}
Pass{Cull Off ZWrite Off Blend One OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;float4 seed:TEXCOORD1;};
struct I{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;};
I vert(A a){
 I i;float t=_Time.y;float id=a.seed.x,phase=id*19.34;
 float age=frac(t*(.81+.41*frac(id*.37))+phase);
 float spark=step(6,id),w=a.seed.y,h=a.seed.z;
 float3 p=TransformObjectToWorld(a.p.xyz);
 float3 right=normalize(cross(float3(0,1,0),_WorldSpaceCameraPos-p));
 float x=(a.uv.x-.5)*w+.252*sin(phase)+.08*sin(phase+t*4);
 float y=h*a.uv.y*(1+.09*sin(phase+t*6));
 if(spark>.5){x=(a.uv.x-.5)*.04+.52*sin(phase+age*1.3)+.12*sin(t+phase);y=age*2+.12*a.uv.y;}
 p+=right*x+float3(0,y,0);i.p=TransformWorldToHClip(p);i.uv=a.uv;i.data=float4(phase,spark,age,id);return i;}
half4 frag(I i):SV_Target{
 float y=i.uv.y,x=i.uv.x*2-1,ph=i.data.x,t=_Time.y;
 if(i.data.y>.5){float a=sin(i.data.z*3.14159)*saturate(1-x*x-4*(y-.5)*(y-.5));return half4(2.1,.62,.04,.52)*a;}
 float u=abs(x+.43*y*sin(t*4+ph-y*6)+.37*y*sin(t*5-y*9+ph));
 float r=(.93-.94*y)*(.8+.23*sin(y*5-.5));
 float a=(1-smoothstep(r*.74,r+.047,u))*smoothstep(0,.125,y)*(1-smoothstep(.76,1,y));
 float3 col=lerp(float3(1.53,1.01,.149),float3(1.24,.105,.004),saturate(y*1.34+u*.7));
 return half4(col,.94)*a*.89;}
ENDHLSL
}}}
