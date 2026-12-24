Shader "Lagoon50003/Solstice" {
Properties {
_Sides("Cull",Float)=2
_A("A",Vector)=(0,0,0,0)
_B("B",Vector)=(0,0,0,0)
_C("C",Vector)=(0,0,0,0)
_Cap("Cap",Float)=1000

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
SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass { Cull [_Sides]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
sampler2D _MainTex,_Stone,_Bump,_Map,_Floor,_FN,_FM,_Wave,_Field;
float _Kind,_NormalPower,_Cap;
float4 _A,_B,_C;
float segmentDist(float2 p,float2 a,float2 b){float2 e=b-a;return length(p-a-e*saturate(dot(p-a,e)/dot(e,e)));}
struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;};
struct I{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;float4 c:TEXCOORD3;};
I vert(A a){I i;i.w=TransformObjectToWorld(a.p.xyz);i.p=TransformWorldToHClip(i.w);if(_Kind==3&&_A.y>13){float4 eye=float4(TransformWorldToView(i.w),1);eye.z+=.19;float4 biased=mul(UNITY_MATRIX_P,eye);i.p.z=biased.z*i.p.w/biased.w;}i.n=TransformObjectToWorldNormal(a.n);i.c=a.c;i.uv=a.uv;return i;}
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
 float4 a=tex2D(_Wave,q/10+float2(.019,.011)*t);
 float4 b=tex2D(_Wave,q.yx/7+float2(-.014,.016)*t+.039*a.rg);
 return float4((a.rg+b.gr-1)*2.5,a.b*b.b+.32*(a.b+b.b),a.a*.55+b.a*.45);}
float rect3(float2 p,float4 box){float2 d=abs(p-box.xy)-box.zw;return max(d.x,d.y);}
float bank3(float2 p){
float d=min(rect3(p,float4(57.5,-1.2,24.045,78.185)),rect3(p,float4(-51.9,-1.2,24.045,78.185)));
d=min(d,min(rect3(p,float4(-45.1,104.3,24.045,78.185)),rect3(p,float4(-45.1,-76.6,23.985,46.645))));
d=min(d,min(rect3(p,float4(-.4,-66.9,44.445,24.275)),rect3(p,float4(-.4,70.5,44.445,24.275))));
return 1-smoothstep(0,.55,min(d,rect3(p,float4(34.8,48.9,11.48,27.76))));}
half4 frag(I i):SV_Target{
 float3 p=i.w, n=normalize(i.n), V=normalize(_WorldSpaceCameraPos-p);
 float3 L=normalize(float3(-.55,1,.31)),H=normalize(V+L);
 float oc=shadow(p), bank=bank3(p.xz);
 float4 src=tex2D(_MainTex,i.uv);
 float3 orig=LinearToSRGB(max(0,src.rgb));
 float val=dot(orig,float3(.3,.55,.15));
 float3 col=orig;float metal=0,sm=.16,emit=0,ao=1;
 float2 q=float2(.929*p.x-.369*p.z,.929*p.z+.369*p.x);
 float patches=tex2D(_Wave,q/31).a;float salt=tex2D(_Wave,(q+float2(.23,.63)*p.y)/6).a;
 if(_Kind<4.5){
 float3 normal=normalize(cross(ddy(p),ddx(p))+float3(0,.000000001,0));if(dot(normal,n)<0)normal=-normal;
 float3 w;
 float2 x=float2(q.y,p.y)/10,y=q/11,z=float2(q.x,p.y)/10;
 float3 rotated=float3(dot(normal.xz,float2(.929,-.369)),normal.y,dot(normal.xz,float2(.369,.929)));
 w=pow(abs(rotated),5);w/=max(.001,w.x+w.y+w.z);
 float4 alb,mask;float3 bump;
 if(_Kind<.5 && normal.y>.77){
 alb=tex2D(_Floor,y);mask=tex2D(_FM,y);float2 b=tex2D(_FN,y).rg*2-1;bump=float3(b.x,0,b.y)*.8;
 }else{
 #define TRI(T) (tex2D(T,x)*w.x+tex2D(T,y)*w.y+tex2D(T,z)*w.z)
 alb=TRI(_Stone);mask=TRI(_Map);
 float2 bx=tex2D(_Bump,x).rg*2-1,by=tex2D(_Bump,y).rg*2-1,bz=tex2D(_Bump,z).rg*2-1;
 bump=(float3(0,bx.y,bx.x)*w.x+float3(by.x,0,by.y)*w.y+float3(bz.x,bz.y,0)*w.z)*_NormalPower;
 }
 n=normalize(n+float3(bump.x*.929+bump.z*.369,bump.y,-bump.x*.369+bump.z*.929));
 col=LinearToSRGB(alb.rgb)*(.936+.14*patches);metal=mask.r;sm=mask.a;ao=mask.g;
 if(p.y>_Cap)col=lerp(col,float3(.86,.737,.569)*(.66+.61*val),.9);float wet=1-smoothstep(9.42,10.57,p.y+(salt-.5)*.32+(patches-.5)*.48);
 wet*=bank;float moss=mask.b*saturate(patches*1.8+salt-.91);
 if(_Kind>2.5&&_Kind<3.5){
 float2 pos=p.xz;float2 a=_A.xz,b=_B.xz,k=_C.xz;
 if(_A.y>13){a.y+=.70;b.y+=.70;k.y+=.70;}float size=max(.1,length(a-b)*.57735);
 float2 center=(a+b+k)/3;
 float r=length(pos-center)/size;
 float dt=min(segmentDist(pos,a,b),min(segmentDist(pos,b,k),segmentDist(pos,k,a)))/size;
 float orb=min(length(pos-a),min(length(pos-b),length(pos-k)))/size;
 float ring=abs(r-1.046);
 float rim=orb<.23?abs(orb-.196):min(abs(dt-.068),ring);
 float pat=mask.b*.19;
 float3 copper=lerp(float3(.53,.328,.156),float3(.17,.34,.255),pat);
 col=lerp(float3(.751,.674,.551),copper,1-smoothstep(.65,.72,r));
 if(dt<.115||orb<.23||ring<.066)col=copper;
 col*=.69+.53*val+.108*salt;
 col*=.63+.37*smoothstep(.005,.04,abs(rim-.029));
 col+=float3(.405,.286,.134)*(1-smoothstep(.006,.021,rim));
 float pulse=.84+.16*sin(2.2*_Time.y);
 emit=max(smoothstep(.13,.33,orig.r-orig.b)*smoothstep(.61,.92,orig.r),max((1-smoothstep(.008,.023,dt))*.42*smoothstep(.16,.21,orb),1-smoothstep(.065,.175,orb)))*pulse;
 float angle=atan2(pos.y-center.y,pos.x-center.x+.00001)*3.81972;
 float joint=abs(frac(angle)-.5);
 float3 tile=LinearToSRGB(tex2D(_Floor,y).rgb);
 float3 trim=float3(.839,.752,.62)*(.94+.115*salt+.053*sin(floor(angle+.5)*11.7));
 trim*=.76+.24*smoothstep(.007,.041,joint);
 trim+=.071*(1-smoothstep(.008,.026,abs(joint-.049)));
 trim*=.78+.22*smoothstep(.0,.027,abs(r-1.227));
 float band=smoothstep(1.087,1.123,r)*smoothstep(.214,.234,orb);
 float blend=smoothstep(1.225,1.294,r);
 col=lerp(col,lerp(trim,tile,blend),band);
 col=lerp(col,tile*.97,smoothstep(1.3,1.41,r));
 emit*=1-band;
 metal=.78*(1-band);sm=lerp(.45,.22,band);
 ao=lerp(1,tex2D(_FM,y).g,band*blend);
 n=normalize(lerp(n,float3(0,1,0),band*.94));
 }else{
 if(_Kind<-.5&&(bank>.5||abs(p.x)>57||abs(p.z)>71)){col=lerp(float3(.081,.31,.30),float3(.36,.41,.30),salt);ao=1;}
 else if(_Kind>3.5){col=lerp(float3(.25,.24,.22),float3(.69,.62,.50),val)*(.79+.42*salt);ao=1;moss*=.35;}
 else if(_Kind>.5)col*=.86+.32*val;
 if(_Kind==2){col=lerp(col,float3(.865,.758,.612)*(.66+.61*val+.13*(salt-.5)),.52);ao=lerp(ao,1,.49);}
 else if(normal.y<.77)col*=.88+.27*val;
 if(normal.y>.7&&p.y>9.55)wet*=.19;moss=saturate(moss*.54+wet*smoothstep(.49,.80,salt+.22*patches-.12)*.21);
 col*=lerp(float3(1,1,1),float3(.79,.89,.91),wet);
 col=lerp(col,float3(.303,.38,.221)*(.47+salt+patches*.65),moss);
 sm=lerp(lerp(sm,.58,wet),.12,moss);
 if(_Kind==1&&_Cap>900)col=lerp(col,float3(.315,.46,.44)*(.81+salt*.39)*mask.g,.63*bank*(1-smoothstep(9.31,9.72,p.y)));
 if(p.y<10.7)col=lerp(col,float3(.48,.443,.372)*(.82+salt*.36),.24*wet);
 }
 }else if(_Kind<5.5){
 clip(src.a-.052);
 col=lerp(float3(.034,.16,.079),float3(.69,.85,.24),saturate(val*1.98+patches*.42-.33+(p.y-12)*.027));
 n=normalize(n*.46+float3(0,1,0));oc*=.79;
 }else if(_Kind<6.5){
 col=orig*(1.07+salt*.13);
 if(orig.r>.74)emit=smoothstep(.71,.98,orig.r)*saturate((orig.r-orig.b)*2);
 }else if(_Kind<7.5){
 col=i.c.rgb;if(n.y<0)n=-n;if(col.g>col.r)col*=float3(.83,.91,.88)*(.86+patches*.22);emit=1-step(.6,i.c.a);
 }else{
 col=float3(.045,.29,.27)*(.6+salt*.7);oc*=.6;}
 if(_Kind==2&&abs(p.y-2.)<.52){float r=length(p.xz-float2(6,-11.1));float seam3=min(abs(r-4.56),abs(r-3.89));float k=1-smoothstep(.075,.11,seam3);col=lerp(col,float3(.65,.385,.14),k);metal=.78*k;emit=k*(1-smoothstep(.008,.028,seam3))*(.48+.09*sin(_Time.y*2));}
 float diffuse=saturate(dot(n,L));
 float3 c=col*(float3(.601,.58,.568)+.13*n.y+float3(.355,.33,.302)*diffuse);
 c*=lerp(float3(1,1,1),float3(.71,.765,.86),oc);
 c*=ao;
 float spec=pow(saturate(dot(n,H)),exp2(3.6+6*sm));
 c+=spec*(.055+.22*sm+.46*metal)*(1-.86*oc)*lerp(float3(1,1,1),float3(1,.74,.31),metal);
 if(_Kind==1&&p.y>1.37&&p.y<_Cap)c*=1.15;
 if(_Kind==5)c+=float3(.041,.072,.012);
 if(_Kind==2)c*=float3(1.015,1.025,1.035);
 if(_Kind==4)c*=1.13;
 if(_Kind<2.5&&p.y>1.30&&n.y<.53)c+=float3(.045,.035,.022)*saturate((salt-.36)*5);
 if((_Kind<.5||_Kind==2)&&n.y>.68){float2 st=grid(p.xz);float delta=0;
 [unroll]for(int k=0;k<4;k++){float2 offset=k==0?float2(1,0):k==1?float2(0,1):k==2?float2(-1,0):float2(0,-1);
 float dy=tex2D(_Field,st+offset*.00245).a*40-6-p.y;
 delta+=smoothstep(.16,.91,dy)*(1-smoothstep(2.6,5.9,dy));}
 c*=1-.13*min(delta,2);if(_Kind<.5)c=lerp(c,float3(.32,.376,.124),saturate((salt+patches*.47-.81)*3)*saturate(delta)*.75);}
 if(_Kind==0&&n.y<.45)c*=1.16;
 if(_Kind==0&&n.y>.78)c*=float3(.986,1.005,1.035);
 if(p.y<9.42&&bank>.5){float4 t=tide(p.xz+p.y*.33);c=lerp(c*float3(.69,1.31,1.19),float3(.018,.32,.29),saturate((9.4-p.y)*.14));c+=float3(.085,.31,.27)*t.z;}
 return half4(SRGBToLinear(saturate(c))+float3(1.8,.52,.034)*emit,1);}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}}


