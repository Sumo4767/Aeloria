Shader "Aeloria/MeridianSky"
{
 Properties {
  [HideInInspector] _Flavor("Arc sky flavor",Float)=0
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
    float _Flavor;
   CBUFFER_END
   struct In { float4 vertex:POSITION; };
   struct Out { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
   Out Vert(In i){Out o;o.position=TransformObjectToHClip(i.vertex.xyz);o.ray=i.vertex.xyz;return o;}
   half4 Frag(Out i):SV_Target{
    float3 d=normalize(i.ray);
    float h=floor(saturate(d.y)*88)/88;
    float a=atan2(d.x,d.z);
    float2 tile=floor(float2(a*136,d.y*110))/100;
    float thread=sin(tile.x*5.5+tile.y*13)*.62+sin(tile.x*12-tile.y*6)*.38;
    if(_Flavor>.5&&_Flavor<1.5){
      float farFire=smoothstep(.50,.97,saturate(-d.z))*(1-smoothstep(.04,.32,abs(d.y)));
      float damp=.32+.68*smoothstep(.1,.79,thread);
      return half4(float3(.018,.011,.025)+farFire*damp*float3(.071,.024,.035),1);
    }
    bool iron=_Flavor<.5;
    float3 horizon=iron?float3(.313,.171,.104):float3(.204,.130,.165);
    float3 zenith=iron?float3(.025,.039,.064):float3(.022,.022,.058);
    float3 sky=lerp(horizon,zenith,pow(h,.44));
    float light=pow(saturate(dot(d,normalize(float3(-.58,.12,.64)))),13);
    sky+=light*float3(.22,.11,.058)*(1-h);
    float gas=smoothstep(.42,.89,thread)*(1-smoothstep(.28,.79,h));
    sky=lerp(sky,sky*float3(1.29,1.02,.88)+float3(.024,.018,.016),gas*.49);
    return half4(AeloriaBelowVista(d,sky,iron?.76:.43,iron?.83:.25,1),1);
   }
   ENDHLSL
  }
 }
}
