Shader "Aeloria/RelicEnamel" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Input { float4 pos:POSITION; float3 normal:NORMAL; float4 pigment:COLOR; };
   struct Vary { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float3 local:TEXCOORD2; half4 pigment:COLOR; };
   Vary Vert(Input i) {
     Vary o;
     o.world=TransformObjectToWorld(i.pos.xyz);
     o.pos=TransformWorldToHClip(o.world);
     o.normal=TransformObjectToWorldNormal(i.normal);
     o.local=i.pos.xyz;o.pigment=i.pigment;return o;
   }
   half4 Frag(Vary i):SV_Target {
     float3 n=normalize(i.normal),v=normalize(GetCameraPositionWS()-i.world);
     if(dot(n,v)<0)n=-n;
     float3 light=normalize(float3(-.63,.72,-.49));
     float lit=saturate(.35+.61*dot(n,light));
     float rim=pow(1-saturate(dot(n,v)),3.6);
     float spec=pow(saturate(dot(n,normalize(v+light))),27);
     float3 c=pow(max(.001,i.pigment.rgb),2.14);
     float metal=i.pigment.a;
     float3 base=c*(.21+lit*1.03);
     base+=float3(.32,.41,.51)*(rim*.49+spec*.36)*metal;
     base+=float3(.18,.045,.022)*saturate(dot(n,float3(.72,.21,.68)))*rim;
     return half4(lerp(base,c*1.09,step(metal,.015)),1);
   }
   ENDHLSL
  }
 }
}