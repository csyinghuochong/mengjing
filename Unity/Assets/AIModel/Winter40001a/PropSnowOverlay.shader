Shader "Winter40001/PropSnowOverlay" {
 Properties {
  _SnowColor("Snow color",Color)=(.77,.81,.85,.91)
  _Threshold("Coverage threshold",Float)=.63
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
  Pass {
   Cull Back
   ZWrite Off
   Offset -1,-2
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _SnowColor;
   float _Threshold;
   CBUFFER_END
   struct Input { float4 position:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Interpolators { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half fog:TEXCOORD2; };
   Interpolators Vert(Input input) {
    UNITY_SETUP_INSTANCE_ID(input);
    Interpolators output;
    output.world=TransformObjectToWorld(input.position.xyz);
    output.clip=TransformWorldToHClip(output.world);
    output.normal=TransformObjectToWorldNormal(input.normal);
    output.fog=ComputeFogFactor(output.clip.z);
    return output;
   }
   float Hash(float3 p) {
    p=frac(p*.3183099+.1);
    p*=17;
    return frac(p.x*p.y*p.z*(p.x+p.y+p.z));
   }
   float Noise(float3 p) {
    float3 i=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),
     lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+1),f.x),f.y),f.z);
   }
   half4 Frag(Interpolators input):SV_Target {
    half3 n=normalize(input.normal);
    half grain=Noise(input.world*65);
    half patch=Noise(input.world*3.4)*.65+Noise(input.world*12.1)*.35;
    half alpha=smoothstep(_Threshold,_Threshold+.24,n.y+(patch-.61)*.51);
    clip(alpha-.015);
    Light sun=GetMainLight();
    half3 lighting=.62+sun.color*.29*saturate(dot(n,sun.direction));
    half3 color=_SnowColor.rgb*lighting*(.91+.09*grain+.05*patch);
    return half4(MixFog(color,input.fog),alpha*_SnowColor.a);
   }
   ENDHLSL
  }
 }
}
