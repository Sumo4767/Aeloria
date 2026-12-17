Shader "Aeloria/DashInk" {
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white" {} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);
   struct A { float3 p:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; };
   struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; };
   V Vert(A a){ V o;o.p=TransformObjectToHClip(a.p);o.uv=a.uv;o.c=a.c;return o; }
   half4 Frag(V i):SV_Target {
    half4 art=SAMPLE_TEXTURE2D(_MainTex,sampler_PointClamp,i.uv);
    clip(art.a-.48);
    float pattern=fmod(floor(i.p.x)+2*floor(i.p.y),4);
    return half4(art.rgb*.31+i.c.rgb*.18, i.c.a*lerp(.52,1,step(1,pattern)));
   }
   ENDHLSL
  }
 }
}