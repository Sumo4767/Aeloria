Shader "Aeloria/CivicSky"
{
 Properties {
  _Daylight("Daylight", Range(0,1))=.92
  [HideInInspector] _AelBelowVista("Below the continent", Range(0,1))=1
  _Twilight("Twilight warmth", Range(0,1))=0
  _SunDirection("Sun direction", Vector)=(-.43,.40,.55,0)
  _MoonDirection("Moon direction", Vector)=(.34,.63,-.61,0)
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Pass {
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "AeloriaCloudSea.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Daylight,_Twilight,_AelBelowVista;
    float4 _SunDirection,_MoonDirection;
   CBUFFER_END
   struct In { float4 vertex:POSITION; };
   struct Out { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
   Out Vert(In i){Out o;o.position=TransformObjectToHClip(i.vertex.xyz);o.ray=i.vertex.xyz;return o;}
   float Stars(float2 id){return frac(sin(dot(id,float2(122.79,47.23)))*43758.54);}
   half4 Frag(Out i):SV_Target {
    float3 d=normalize(i.ray);
    float h=floor(max(0,d.y)*64)/64;
    float skirt=pow(h,.56);
    float2 stamp=floor(float2((d.x+d.z*.44)*72,d.y*92))/72;
    float ribbon=sin(stamp.x*8.3+stamp.y*13.2)*.58+sin(stamp.x*13.7+stamp.y*7.8)*.42;
    float cloud=smoothstep(.36,.72,ribbon)*(1-smoothstep(.52,.96,h));
    float3 day=lerp(float3(.300,.365,.440),float3(.114,.203,.315),skirt);
    day=lerp(day,float3(.490,.554,.628),cloud*.34);
    float towardsSun=dot(d,normalize(_SunDirection.xyz));
    float sunGlow=pow(saturate(towardsSun),23);
    day+=float3(.094,.087,.077)*sunGlow;
    float3 dusk=lerp(float3(.493,.284,.221),float3(.132,.168,.258),skirt);
    dusk+=float3(.19,.095,.046)*sunGlow*(1-cloud*.58);
    float3 night=lerp(float3(.075,.114,.186),float3(.022,.039,.087),skirt);
    night=lerp(night,float3(.092,.121,.180),cloud*.34);
    float moon=dot(d,normalize(_MoonDirection.xyz));
    float disc=smoothstep(.99938,.99966,moon);
    night+=float3(.063,.095,.163)*pow(saturate(moon),25);
    night+=float3(.55,.66,.83)*disc*(1-cloud*.81);
    float2 starCell=floor(float2(atan2(d.x,d.z)*65,asin(saturate(d.y))*111));
    float star=step(.9983,Stars(starCell))*smoothstep(.28,.69,h)*(1-cloud*.96)*(1-disc);
    night+=float3(.28,.34,.46)*star;
    float3 sky=lerp(night,day,_Daylight);
    sky=lerp(sky,dusk,_Twilight*.73);
    return half4(AeloriaBelowVista(d,sky,.20+.80*_Daylight,saturate(_Twilight*1.24),_AelBelowVista),1);
   }
   ENDHLSL
  }
 }
}
