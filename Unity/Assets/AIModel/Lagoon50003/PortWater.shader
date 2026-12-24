Shader "Lagoon50003/Lagoon" {
Properties {
_MainTex("Original detail",2D)="white"{}
_Stone("Stone Height",2D)="white"{}
_Bump("Normal RGB",2D)="white"{}
_Map("Metal AO Moss Smooth",2D)="white"{}
_Floor("Paving",2D)="white"{}
_FN("Paving Normal",2D)="white"{}
_FM("Paving Mask",2D)="white"{}
_Wave("Current",2D)="white"{}
_Field("Coast",2D)="white"{}
_Kind("Surface",Float)=0
_NormalPower("Normal power",Float)=1
}
SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-45"}
Pass { Cull Off ZWrite On ZTest Less Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
sampler2D _MainTex,_Stone,_Bump,_Map,_Floor,_FN,_FM,_Wave,_Field;
float _Kind,_NormalPower;
struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;};
struct I{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;float4 c:TEXCOORD3;};
I vert(A a){I i;i.w=TransformObjectToWorld(a.p.xyz);float2 ex=max(0,abs(i.w.xz)-float2(58,71));i.w.xz+=sign(i.w.xz)*ex*float2(4,12);
 i.p=TransformWorldToHClip(i.w);i.n=TransformObjectToWorldNormal(a.n);i.c=a.c;i.uv=a.uv;return i;}
float2 grid(float2 p){return (p+float2(96,96))/192;}
float shadow(float3 p){
 float2 uv=grid(p.xz-(p.y-9.4)*float2(.55,-.31));
 float oc=0;
 [unroll]for(int j=-1;j<=1;j+=2)[unroll]for(int k=-1;k<=1;k+=2){
 float2 h=tex2D(_Field,uv+float2(j,k)*.000369).rg;
 float delta=dot(h,float2(40,40./255))-6-p.y;
 oc+=smoothstep(.17,.68,delta);}
 return oc*.25;}
float4 tide(float2 q){float t=_Time.y;
 float4 a=tex2D(_Wave,q/13+float2(.019,.011)*t);
 float4 b=tex2D(_Wave,q.yx/8.9+float2(-.014,.016)*t+.039*a.rg);
 return float4((a.rg+b.gr-1)*2.5,a.b*b.b+.32*(a.b+b.b),a.a*.55+b.a*.45);}
half4 frag(I i):SV_Target{
 float3 p=i.w;float2 q=p.xz;
 float4 t=tide(q);
 float3 n=normalize(float3(t.x*.35,1,t.y*.35)),V=normalize(_WorldSpaceCameraPos-p);
 float f=pow(1-saturate(dot(n,V)),3);
 float4 field=tex2D(_Field,grid(q));
 float d=lerp(field.b*8,8,smoothstep(81,95,max(abs(p.x),abs(p.z))));
 float shallow=exp(-.43*d)*.69+.32*t.a;
 float3 c=lerp(float3(.012,.187,.208),float3(.028,.437,.403),shallow);
 float oc=shadow(p);
 c+=float3(.04,.143,.156)*(t.a-.32)+float3(.082,.27,.27)*t.z;
 c*=1-.31*oc;
 float3 H=normalize(V+normalize(float3(-.55,1,.31)));
 float glint=pow(saturate(dot(n,H)),90);
 c+=float3(.46,.68,.77)*(f*.54+glint*.38+.16*max(0,t.x));
 float edge=d+.095*t.y+.06*sin(_Time.y*1.8+q.y*4+6*t.a);
 float foam=saturate((1-smoothstep(.02,.19,edge))*(.41+1.4*t.z)+exp(-d*2.4)*t.z*3.1);
 c=lerp(c,float3(.76,.97,.96),foam);
 return half4(SRGBToLinear(saturate(c)),lerp(saturate(.8-.44*shallow+.44*foam+.18*f),1,max(smoothstep(52,63,max(abs(p.x),abs(p.z)*.91)),.88*smoothstep(42,51,p.z)*smoothstep(13,20,-p.x))));}
ENDHLSL
}}}


