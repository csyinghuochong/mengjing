Shader "Nacre40005b/Frost" {
Properties {
 _Stone("Quartz",2D)="white"{}
 _Paving("Paving",2D)="white"{}
 _Sky("Occlusion",2D)="white"{}
 _SunMap("Sun",2D)="black"{}
 _Mode("Floor",Float)=0
}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass{
HLSLPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
sampler2D _Stone,_Paving,_Sky,_SunMap;
float _Mode;
struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
struct I{float4 p:SV_POSITION;float4 c:COLOR;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
I vert(A a){I i;i.w=TransformObjectToWorld(a.p.xyz);i.n=TransformObjectToWorldNormal(a.n);i.c=a.c;if(i.w.y<.98 && _Mode<.5 && a.c.b>.96 && a.c.r>.82 && a.c.r<.93){
 i.w.y+=.017*sin(i.w.x*5+i.w.z*7)+.009*sin(i.w.z*13-i.w.x*4);
 if(i.w.y<1.0)i.w.y+=.007;}
 i.p=TransformWorldToHClip(i.w);return i;}
half4 frag(I i):SV_Target{
 float3 p=i.w,N=normalize(i.n),V=normalize(_WorldSpaceCameraPos-p),L=normalize(float3(-.49,1,-.34));
 float3 c=i.c.rgb;float2 q=p.xz;
 float2 uv=(q+float2(64,14))/128;
 float2 st=uv-float2(.49,.34)*p.y/128;
 float shade=0,ao=0;
 [unroll]for(int k=0;k<4;k++){
 float2 dir=k==0?float2(1,0):k==1?float2(-1,0):k==2?float2(0,1):float2(0,-1);
 float h=tex2D(_SunMap,st+dir*.00068).r*40-10-p.y;shade+=smoothstep(.21,.76,h)*.25;
 float dy=tex2D(_Sky,uv+(dir+1.14*N.xz)*.00194).r*24-2-p.y;
 ao+=smoothstep(.038,.68,dy)*(1-smoothstep(3.7,6,dy))*.25;}
 float3 w=pow(abs(N),5);w/=max(.001,dot(w,float3(1,1,1)));
 float4 a=tex2D(_Stone,p.zy*.34),b=tex2D(_Stone,q*.34),d=tex2D(_Stone,p.xy*.34);
 float4 noise=a*w.x+b*w.y+d*w.z;
 float metal=step(c.b*1.58,c.r)*step(.69,c.r)*step(.47,c.g);
 float frost=smoothstep(.81,.88,c.r)*smoothstep(.89,.97,c.b);
 float gloss=lerp(lerp(.25,.18,frost),.55,metal);
 float facet=abs(noise.r-.484+noise.a*.053);
 c*=1-.083*(1-smoothstep(.003,.014,facet))*smoothstep(.525,.66,noise.a);
 float3 bump=float3((d.g-.5)*w.z+(b.g-.5)*w.y,(a.b-.5)*w.x+(d.b-.5)*w.z,(a.g-.5)*w.x+(b.b-.5)*w.y);
 float patina=noise.r-.5;
 c*=1+patina*lerp(.41,.12,frost);
 c+=smoothstep(.67,.87,noise.a)*.055;
 if(_Mode>.5){
 float2 f=q/10;float4 tile=tex2D(_Paving,f);c=float3(.71,.692,.746)*(.585+tile.r*.81+patina*.109);
 bump=float3(tile.g-.5,0,tile.b-.5)*1.88+bump*.45;metal=0;frost=0;gloss=.28;
 c*=lerp(.65,1,tile.a);c*=.965+.078*tex2D(_Stone,q/23).r;}
 N=normalize(N+bump*(1-.45*frost));
 float3 H=normalize(L+V);
 float light=saturate(dot(N,L));float nh=saturate(dot(N,H));
 float3 env=float3(.689,.724,.795)+.038*N.y;
 float3 key=float3(.393,.357,.313)*light;
 if(_Mode>.5&&tex2D(_Sky,uv).a<.7)shade=tex2D(_Sky,uv).b;
 float3 color=c*(env+key)*(1-shade*float3(.32,.281,.188));
 color*=1-ao*lerp(.245,.71,saturate(N.y));
 float3 reflection=reflect(-V,N);
 float m=lerp(.035,.8,metal);
 float rough=pow(1-gloss,4);float den=nh*nh*(rough-1)+1;
 float spec=rough/max(.005,3.14159*den*den);
 color+=lerp(float3(1,1,1),float3(1,.79,.43),metal)*min(.47,spec*m*.43)*(1-shade*.78);
 color+=metal*(float3(.238,.138,.061)*smoothstep(-.41,.57,reflection.y)+float3(.155,.103,.034)*pow(1-saturate(dot(V,N)),3));
 color+=float3(.045,.042,.06)*pow(1-saturate(dot(N,V)),4);
 float heat=tex2D(_Sky,uv).g;
 color+=heat*float3(.168,.081,.028)*(.43+.57*saturate(N.y+.42));
 float3 iceColor=float3(.836,.874,.978)*(.753+.243*saturate(N.y)+patina*.18+.025*noise.a);
 iceColor*=1-.21*shade-.19*ao;
 iceColor+=heat*float3(.082,.034,.01);
 if(_Mode<.5)color=lerp(color,iceColor,frost);
 color=color/(1+max(0,color-.846)*.694);
 if(i.c.a<.72&&_Mode<.5)color=c*1.46;
 return half4(SRGBToLinear(max(0,color)),1);}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}}
