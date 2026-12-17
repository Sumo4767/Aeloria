Shader "Aeloria/PixelDressing"
{
 Properties { _BaseMap("Original sprite atlas",2D)="white" {} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Pass {
   Name "AeloriaSpriteCutout"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap);
   SAMPLER(sampler_BaseMap);
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float4 anchor:TEXCOORD1; };
   struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; };
   Varyings Vert(Attributes i) {
      Varyings o;
      float3 world = TransformObjectToWorld(i.positionOS.xyz);
      float3 eye=GetCameraPositionWS(), at=TransformObjectToWorld(i.anchor.xyz);
      float3 forward=eye-at; forward.y=0;
      float inv=rsqrt(max(dot(forward,forward),.001));
      float3 right=float3(-forward.z,0,forward.x)*inv;
      float2 delta=i.positionOS.xy-i.anchor.xy;
      if(i.anchor.w>.5) world=at+right*delta.x+float3(0,delta.y,0);
      o.world=world;
      o.positionCS=TransformWorldToHClip(world);
      o.uv=i.uv;
      return o;
   }
   half4 Frag(Varyings i):SV_Target {
      half4 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
      clip(paint.a-.55);
      float dist=length(GetCameraPositionWS()-i.world);
      float mist=smoothstep(28,152,dist);
      float glow=smoothstep(.35,.66,max(paint.r,max(paint.g,paint.b)));
      float grade = .90 + (1-smoothstep(.1,3.5,i.world.y))*.10;
      float3 color = lerp(paint.rgb*grade,float3(.046,.024,.052),mist*(.91-.38*glow));
      return half4(color,1);
   }
   ENDHLSL
  }
 }
}
