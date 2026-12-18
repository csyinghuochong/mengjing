Shader "Winter40001/HiddenCrystal" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
  Pass {
   ColorMask 0
   ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 vert(float4 vertex:POSITION):SV_POSITION{return TransformObjectToHClip(vertex.xyz);}
   half4 frag():SV_Target{return 0;}
   ENDHLSL
  }
 }
}
