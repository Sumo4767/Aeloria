Shader "Aeloria/CivicSky"
{
 Properties { _Daylight("Daylight", Range(0,1))=.92 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Pass {
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Daylight;
   CBUFFER_END
   struct In { float4 vertex:POSITION; };
   struct Out { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
   Out Vert(In i){Out o;o.position=TransformObjectToHClip(i.vertex.xyz);o.ray=i.vertex.xyz;return o;}
   half4 Frag(Out i):SV_Target {
    float3 d=normalize(i.ray);
    float h=floor(max(0,d.y)*64)/64;
    float3 low=float3(.272,.334,.397),high=float3(.096,.179,.275);
    float3 sky=lerp(low,high,pow(h,.58));
    float2 stamp=floor(float2((d.x+d.z*.44)*72,d.y*92))/72;
    float ribbon=sin(stamp.x*8.3+stamp.y*13.2)*.58+sin(stamp.x*13.7+stamp.y*7.8)*.42;
    float cloud=smoothstep(.36,.72,ribbon)*(1-smoothstep(.52,.96,h));
    sky=lerp(sky,float3(.478,.527,.591),cloud*.31);
    float sun=pow(max(0,dot(d,normalize(float3(-.43,.40,.55)))),37);
    sky+=float3(.084,.076,.069)*sun;
    return half4(sky*lerp(.78,1,_Daylight),1);
   }
   ENDHLSL
  }
 }
}
