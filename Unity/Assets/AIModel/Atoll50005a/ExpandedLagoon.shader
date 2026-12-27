Shader "Atoll50005a/ExpandedLagoon"{
Properties{_Coast("Shore",2D)="white"{} _Wave("Sea",2D)="white"{}}
SubShader{Tags{"RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
Pass{Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Coast,_Wave;
struct I{float4 p:SV_POSITION;float3 w:TEXCOORD0;};
I vert(float4 v:POSITION){I o;o.w=TransformObjectToWorld(v.xyz);o.p=TransformWorldToHClip(o.w);return o;}
half4 frag(I i):SV_Target{
float2 p=i.w.xz;
float3 a=tex2D(_Wave,p*.083+_Time.y*float2(.015,.009)).rgb;
float3 b=tex2D(_Wave,p.yx*.129-_Time.y*float2(.01,.012)).rgb;
float2 d=a.xy+b.xy-1;
float h=tex2D(_Coast,.5+(p-float2(0,21.5)+d*.22)/192).r;
float f=1-smoothstep(.008,.068,h); if(abs(p.x)>9.6 && abs(p.x)<18.4 && (abs(p.y)<4.0||abs(p.y-43)<4.0)){f=0;h=max(h,.32);}
float3 c=lerp(float3(.015,.355,.343),float3(.002,.094,.12),smoothstep(-.24,1.15,h+d.y*.13));
c*=.82+.3*(a.z+b.z)+d.x*.66;
c+=float3(.32,.65,.65)*pow(saturate(a.z*b.z*1.65),3)*.32;
c+=float3(.68,.94,.91)*f*saturate(.39+d.y*2+a.z+b.z);
return half4(c,saturate(.77+.21*h+f*.14));}
ENDHLSL
}}}