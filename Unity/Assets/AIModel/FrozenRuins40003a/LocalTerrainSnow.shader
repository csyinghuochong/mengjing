Shader "FrozenRuins/LocalTerrainSnow"
{
 Properties
 {
  _BaseMap("Terrain snow",2D)="white"{}
  _WorldUV("World tile and offset",Vector)=(11,11,0,0)
 }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass
  {
   Tags{"LightMode"="UniversalForward"}
   Cull Back ZWrite Off Offset -1,-2
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _WorldUV;
   CBUFFER_END
   struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Varyings{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   Varyings Vert(Attributes i){
    UNITY_SETUP_INSTANCE_ID(i);
    Varyings o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(i.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;
   }
   half4 Frag(Varyings i):SV_Target{
    half3 normal=normalize(i.normal);
    half alpha=smoothstep(.42,.77,normal.y);clip(alpha-.01);
    float2 uv=(i.world.xz+_WorldUV.zw)/_WorldUV.xy;
    SurfaceData surface=(SurfaceData)0;
    surface.albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    surface.alpha=1;surface.occlusion=1;surface.smoothness=0;surface.normalTS=half3(0,0,1);
    InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=normal;
    input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);input.shadowCoord=TransformWorldToShadowCoord(i.world);
    input.bakedGI=SampleSH(normal);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
    input.shadowMask=half4(1,1,1,1);
    half4 color=UniversalFragmentPBR(input,surface);
    color.rgb=MixFog(color.rgb,i.fog);color.a=alpha;return color;
   }
   ENDHLSL
  }
 }
}
