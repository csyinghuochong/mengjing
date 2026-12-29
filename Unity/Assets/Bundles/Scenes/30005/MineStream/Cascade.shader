Shader "DragonMine/Cascade" {
Properties {
_Noise("Flow noise",2D)="gray"{}
_Data("Center",Vector)=(0,0,0,0)
_Ext("Extents",Vector)=(1,1,1,0)
}
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass {
Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
CBUFFER_START(UnityPerMaterial)
float4 _Data,_Ext;
CBUFFER_END
struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 lpos:TEXCOORD1;};
V vert(float4 p:POSITION){V o;o.p=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.p);o.lpos=(p.xyz-_Data.xyz)/max(_Ext.xyz,.001);return o;}
float ns(float2 uv){return SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv).r;}
half4 frag(V i):SV_Target{
float t=_Time.y;float3 p=i.p;float a=1;float3 col;
if(_Data.w<.5){
float u=(_Ext.w>.5?p.z:p.x)*.077;
float y=p.y;
float s=ns(float2(u*.58,(y+t*4)*.007));
float m=ns(float2(u*1.38+s*.036,(y+t*6)*.015));
float f=ns(float2(u*3.2+s*.065,(y+t*8)*.031));
float stripes=smoothstep(.56,.82,m*.64+f*.36);
float v=saturate(.27*s+.44*m+.29*f);
col=lerp(float3(.075,.285,.36),float3(.27,.59,.64),smoothstep(.26,.76,v));
col+=float3(.20,.22,.21)*stripes;
float foam=1-smoothstep(-.2,1.7,y+(f-.5)*3.8);
col=lerp(col,float3(.82,.96,.92),foam*.88);
a=(.91+.08*stripes)*smoothstep(-1.1,.2,y);
}else{
float2 uv=p.xz*.075;float r=length(i.lpos.xz);
float m=ns(uv+float2(.024,-.019)*t);
float f=ns(uv*2.3+float2(-.039,.023)*t);
float foam=smoothstep(.51,.75,m*.55+f*.45);
if(_Data.w<1.5){
float dist=r+.21*(m-.5);
col=lerp(float3(.055,.255,.29),float3(.19,.57,.56),m);
col+=float3(.14,.22,.21)*foam;
a=.93*(1-smoothstep(.78,1.04,dist));
}else{
col=lerp(float3(.31,.69,.72),float3(.86,.97,.94),foam);
a=(1-smoothstep(.36,1,r+(m-.5)*.38))*(.10+.48*foam);
}}
#ifndef UNITY_COLORSPACE_GAMMA
col=saturate(col)*saturate(col);
#endif
return half4(col,a);
}
ENDHLSL
}
}
}
