Shader "Winter40001/Snow" {
Properties {
 _BaseMap("Albedo",2D)="white" {}
 _Mode("Surface",Float)=0
 _Cut("Cut",Float)=0 _RockTint("Original stone tint",Color)=(1,1,1,1) _RockTextured("Has stone texture",Float)=0
}
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float _Mode,_Cut,_RockTextured; float4 _RockTint;
 CBUFFER_END
 struct Attributes { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Varyings { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
 Varyings vert(Attributes a) {
  UNITY_SETUP_INSTANCE_ID(a);
  Varyings o; o.w=TransformObjectToWorld(a.p.xyz); o.p=TransformWorldToHClip(o.w);
  o.n=TransformObjectToWorldNormal(a.n); o.uv=a.uv; return o;
 }
 half4 frag(Varyings i):SV_Target {
  half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
  clip(tex.a-_Cut);
  half3 n=normalize(i.n);
  half grain=sin(i.w.x*2.1+i.w.z*.7)*cos(i.w.z*2.7)+.15*sin(i.w.x*17+i.w.z*13);
  half lum=dot(tex.rgb,half3(.24,.64,.12));
  half3 base=lerp(tex.rgb,lum.xxx,.28)*half3(.84,.91,.99);
  half snow=smoothstep(.66,.91,n.y+grain*.15)*.66;
  half3 powder=half3(.52,.60,.67);
  if(_Mode>.5 && _Mode<1.5) {
   base=lerp(half3(.043,.09,.078),half3(.18,.30,.24),saturate(lum*1.35));
   snow=smoothstep(.62,1.04,n.y+grain*.14+lum*.21)*.58;
  }
  if(_Mode>=1.5 && _Mode<2.5) {
   base=lerp(half3(.11,.14,.115),half3(.26,.31,.275),saturate(lum*1.20));
   snow=smoothstep(.48,.9,lum+grain*.09)*.19;
  }
  if(_Mode>=2.5) {
   half stone=lerp(.13,.34,lum*.75+grain*.13+.09);
   base=lerp(stone*half3(.89,.97,1.07),tex.rgb*_RockTint.rgb,saturate(_RockTextured));
   snow=smoothstep(.82,1.01,n.y+grain*.14)*.66;
  }
  half light=.72+.28*saturate(dot(n,half3(.4,.83,-.39)));
  return half4(lerp(base,powder,snow)*light,tex.a);
 }
 ENDHLSL
 }
}
}


