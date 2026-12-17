Shader "Aeloria/BladeInk" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex InkVert
   #pragma fragment InkFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 p:POSITION; half4 pigment:COLOR; };
   struct I { float4 p:SV_POSITION; half4 pigment:COLOR; };
   I InkVert(V v){ I o;o.p=TransformObjectToHClip(v.p.xyz);o.pigment=v.pigment;return o; }
   half4 InkFrag(I i):SV_Target {
     #if !defined(UNITY_COLORSPACE_GAMMA)
     float3 rgb=i.pigment.rgb;
     float3 corrected=lerp(rgb/12.92,pow((rgb+.055)/1.055,2.4),step(.04045,rgb));
     return half4(corrected,i.pigment.a);
     #else
     return i.pigment;
     #endif
   }
   ENDHLSL
  }
 }
}