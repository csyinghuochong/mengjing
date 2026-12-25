Shader "Skye40004a/Aurora"{
Properties{
 _Mode("Kind",Float)=0
 _Field("Contact",2D)="white"{}
 _Stone("Granite",2D)="gray"{}
 [Enum(UnityEngine.Rendering.BlendMode)]_Src("Source",Float)=1
 [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Target",Float)=0
 _Write("Depth",Float)=1
}
SubShader{
Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass{
 Cull Off ZWrite [_Write] Blend [_Src] [_Dst]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
sampler2D _Field,_Stone;
CBUFFER_START(UnityPerMaterial)
float _Mode;
CBUFFER_END
struct A {float4 p:POSITION;float4 c:COLOR;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct I {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float3 local:TEXCOORD2;};
I vert(A a){UNITY_SETUP_INSTANCE_ID(a); I o;o.local=a.p.xyz;o.w=TransformObjectToWorld(a.p.xyz);o.c=a.c;o.n=TransformObjectToWorldNormal(a.n);
if(_Mode==4){float f=saturate(a.p.y);o.w.xz+=f*f*float2(.103*sin(7*_Time.y+o.w.z+f*3),.094*cos(_Time.y*5+f*2));o.w.y+=.115*f*f*sin(8*_Time.y+o.w.x);}
o.p=TransformWorldToHClip(o.w);return o;}
half4 frag(I i):SV_Target{
float3 p=i.w;float t=_Time.y;
if(_Mode==3){
float2 q=p.xz*.008+float2(t*.0012,.11);float2 d=tex2D(_Stone,q).rg-.5;
float a=tex2D(_Stone,q*1.45+d*.013).r,b=tex2D(_Stone,q*2.65+d*.019).r;
float f=smoothstep(.32,.81,.46*a+.54*b);float3 c=lerp(float3(.112,.258,.452),float3(.52,.704,.927),f);
return half4(SRGBToLinear(c),1);}
if(_Mode==2){float2 q=i.local.xy;float r=length(q);float a=atan2(q.y,q.x)+t*1.63+r*7.4;float w=.5+.5*sin(3*a+sin(a*5-r*4+t)*.65+tex2D(_Stone,q*.3+t*.04).g*2);
float glow=pow(w,3)*.45+.34*exp(-7*r)+.26*pow(saturate(r),5)+.76*exp(-22*abs(r-.49));
return half4(.009+.22*pow(glow,4),.044+glow,.52+.69*glow,1);}
if(_Mode==5){float a=pow(saturate(1-length(i.local.xy)),3);return half4(float3(1,.205,.025)*a*.84,0);}
if(_Mode==4)return half4(2.6,lerp(1.13,.09,saturate(i.local.y)),.018,.89);
float3 n=normalize(i.n);float3 v=normalize(_WorldSpaceCameraPos-p);float3 L=normalize(float3(-.46,.81,-.37));
float fres=pow(1-abs(dot(n,v)),3);float dl=saturate(dot(n,L));
if(_Mode==1){float k=.21+.56*dl+fres*.98+.15*sin(1.15*p.y-t*1.6+p.x)+.23*n.y;
return half4(.014+fres*.28,.038+.65*k,.48+.68*k,.78+.21*fres);}
float3 c=i.c.rgb*.935;float3 uv=p*.148;float3 a=tex2D(_Stone,uv.xz+uv.y*float2(.48,.91)).rgb;
float metal=step(.65,c.r)*step(c.b*1.48,c.r)*step(.39,c.g);
float3 h=normalize(L+v);float spec=pow(saturate(dot(n,h)),32);
float3 col=c*(float3(.61,.676,.802)+float3(.538,.485,.406)*dl+.07*n.y);
col*=1+(a.r-.5)*.21+(a.g-.5)*.095;
col+=metal*(float3(.18,.103,.026)*(.5+.5*n.y)+spec*.5+fres*.16);
col+=.033*spec+.037*fres;
float4 field=tex2D(_Field,(p.xz+80)/160);
col*=lerp(float3(.59,.635,.777),1,field.r);
col+=float3(.2,.085,.022)*(1-field.g);
if(i.c.a<.6)col=c*1.08;
float mist=smoothstep(2,15,-p.y);
col=lerp(col,float3(.31,.515,.735),mist*.92);
return half4(SRGBToLinear(max(0,col)),1);}
ENDHLSL
}
}}
