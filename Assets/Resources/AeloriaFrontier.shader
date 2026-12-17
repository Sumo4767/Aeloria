Shader "Aeloria/Frontier Earth"
{
  Properties { _BaseColor("Pigment", Color)=(1,1,1,1) }
  SubShader
  {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
    Pass
    {
      Name "Frontier illustration"
      Cull Off
      ZWrite On
      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #pragma multi_compile_fog
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      CBUFFER_START(UnityPerMaterial)
      float4 _BaseColor;
      CBUFFER_END
      struct Input { float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR; };
      struct FragIn { float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 tint:TEXCOORD2;half fog:TEXCOORD3; };
      FragIn Vert(Input i)
      {
        FragIn p;p.world=TransformObjectToWorld(i.vertex.xyz);p.pos=TransformWorldToHClip(p.world);
        p.normal=TransformObjectToWorldNormal(i.normal);p.tint=half4(i.color.rgb*_BaseColor.rgb, i.color.a);
        p.fog=ComputeFogFactor(p.pos.z);return p;
      }
      half4 Frag(FragIn p):SV_Target
      {
        half3 n=normalize(p.normal);
        float2 plane=p.world.xz;
        if(p.tint.a<.5 && abs(n.y)<.82)
          plane=float2(abs(n.x)>abs(n.z)?p.world.z:p.world.x,p.world.y);
        float2 stamp=floor(plane*6.0)/6.0;
        float2 patch=floor((stamp+float2(stamp.y*.17,-stamp.x*.09))*1.3);
        float grain=frac(sin(dot(floor(stamp*4),float2(12.9898,78.233)))*43758.5453);
        float fleck=frac(sin(dot(patch,float2(61.7,11.1)))*17339.463);
        float strata=sin(stamp.x*.57+stamp.y*.29+sin(stamp.y*.18))*sin(stamp.y*.48-stamp.x*.25);
        half directional=saturate(dot(n,normalize(half3(-.4,.74,.47))));
        half light=.52+.28*directional+.085*(grain-.5)+.09*floor((strata+1)*2)/4;
        half frost=saturate((p.tint.b-p.tint.r)*3.75);
        half moss=step(.69,fleck)*step(.10,strata)*(1-frost);
        if(p.tint.a<.5)
        {
          float floorLine=stamp.y*.32+floor(stamp.x*.58)*.055+(fleck-.5)*.23;
          light-=.14*step(.86,frac(floorLine))*smoothstep(.17,.63,grain);
          light+=.07*step(.76,fleck)*step(.25,grain);
        }
        half3 color=p.tint.rgb*light;
        color=lerp(color,color*half3(.82,.95,.81)+half3(.007,.011,.004),moss*.64);
        color+=step(.955,grain)*step(.53,fleck)*half3(.041,.033,.021);
        return half4(MixFog(color,p.fog),1);
      }
      ENDHLSL
    }
  }
}
