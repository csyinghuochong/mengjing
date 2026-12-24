Shader "Rimekeep40005b/Enamel" {
 Properties{_SunMap("Winter light",2D)="black"{} _MainTex("Stone",2D)="white"{} _Mode("Mode",Float)=0}
 SubShader{Tags{"RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;};
 struct I{float4 p:SV_POSITION;float4 c:COLOR;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;};
 sampler2D _MainTex;sampler2D _SunMap;float _Mode;
 I vert(A a){I o;float3 p=TransformObjectToWorld(a.p.xyz);float3 n=TransformObjectToWorldNormal(a.n);
 if(a.c.a<.35 && _Mode<.5){p.x+=.057*sin(p.y*4+_Time.y*8+p.z);p.y+=.068*cos(_Time.y*11+p.x*3);}
 o.w=p;o.p=TransformWorldToHClip(p);o.uv=a.uv;
 float k=saturate(dot(n,normalize(float3(-.42,.81,-.46))));
 float3 col=a.c.rgb*(float3(.57,.62,.76)+float3(.48,.43,.30)*k);
 col+=pow(saturate(dot(n,normalize(float3(-.33,.93,-.28)))),12)*.056;
 o.c=float4(a.c.a<.7?a.c.rgb*1.25:col,a.c.a);return o;}
 half4 frag(I i):SV_Target{
  float2 st=(i.w.xz-float2(.49,.34)*i.w.y+float2(64,14))/128;
 float occ=0;
 [unroll] for(int a=-1;a<=1;a++) [unroll] for(int b=-1;b<=1;b++){
 float dy=tex2D(_SunMap,st+float2(a,b)/2048).r*40-10-i.w.y;
 occ+=smoothstep(.19,.56,dy)/9;}
 float3 shade=1-occ*float3(.32,.26,.18);
 if(_Mode>.5)return half4(tex2D(_MainTex,i.uv).rgb*shade*shade,1);
 float3 c=i.c.rgb;
 if(i.c.a>.7)c*=shade*(.87+.085*saturate(i.w.y*.6));
 float2 u=i.w.xz+float2(.31,1.38)*i.w.y;
 float grain=frac(52.982*frac(dot(floor(u*22),float2(.06711,.005837))));
 c*=.965+.07*grain;
 float d=length(i.w.xz-float2(0,87));
 if(abs(i.w.y-2.5)<.12)c+=float3(.01,.17,.29)*exp(-3*abs(d-11.37));
 if(i.c.a<.35)c*=1.15+.12*sin(8*_Time.y+i.w.x*2);
 return half4(SRGBToLinear(saturate(c)),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }}