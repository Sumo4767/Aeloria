Shader "Aeloria/LocalSunbeam"
{
 Properties {
  _BeamTint("Warm haze", Color) = (1,.76,.46,1)
  _Aperture("Near XY and far XY radii", Vector) = (.48,.34,1,.68)
  _Length("Shaft length", Float) = 9
  _Density("Air density", Float) = .055
  _Steps("Integration planes", Float) = 7
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Name "LocalSunlitAir"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Blend One OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_local _ AELORIA_SHAFT_DUST
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

   CBUFFER_START(UnityPerMaterial)
    float4 _BeamTint;
    float4 _Aperture;
    float _Length, _Density, _Steps;
   CBUFFER_END

   struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 seed : TEXCOORD1; };
   struct Varyings {
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float2 uv : TEXCOORD1;
    float2 seed : TEXCOORD2;
    float3 sampleOS : TEXCOORD3;
    float slabWidth : TEXCOORD4;
   };
   Varyings Vert(Attributes i){
    Varyings o;
    #if defined(AELORIA_SHAFT_DUST)
     float3 localPoint=i.positionOS.xyz;
     float clock=_Time.y*.36+i.seed.x*31.7;
     localPoint.xy+=float2(sin(clock),cos(clock*.82))*.062;
     localPoint.z+=sin(clock*.78)*.125;
     o.positionWS=TransformObjectToWorld(localPoint);
     o.positionCS=TransformWorldToHClip(o.positionWS);
     float2 viewport=max(_ScaledScreenParams.xy,1);
     o.positionCS.xy+=(i.uv-.5)*(4.6*i.seed.y/viewport)*o.positionCS.w;
     o.sampleOS=0;o.slabWidth=0;
    #else
     // Bounded view slices write no depth, but each sample is tested by the live hardware depth
     // buffer. This also respects unlit pixel geometry omitted from URP's copied depth texture.
     float2 rad=max(_Aperture.xy,_Aperture.zw);
     float3 halfX=mul((float3x3)UNITY_MATRIX_MV,float3(rad.x,0,0));
     float3 halfY=mul((float3x3)UNITY_MATRIX_MV,float3(0,rad.y,0));
     float3 halfZ=mul((float3x3)UNITY_MATRIX_MV,float3(0,0,_Length*.5));
     float3 extent=abs(halfX)+abs(halfY)+abs(halfZ);
     float3 center=mul(UNITY_MATRIX_MV,float4(0,0,_Length*.5,1)).xyz;
     float3 sampleVS=center+i.positionOS.xyz*extent;
     o.positionCS=mul(UNITY_MATRIX_P,float4(sampleVS,1));
     o.positionWS=mul(UNITY_MATRIX_I_V,float4(sampleVS,1)).xyz;
     o.sampleOS=TransformWorldToObject(o.positionWS);
     o.slabWidth=2*extent.z/max(1,_Steps);
    #endif
    o.uv=i.uv;o.seed=i.seed;
    return o;
   }

   half4 Frag(Varyings i):SV_Target {
    float distanceToEye=length(i.positionWS-GetCameraPositionWS());
    #if defined(AELORIA_SHAFT_DUST)
     float blink=.52+.48*sin(_Time.y*.71+i.seed.x*104.3);
     float a=(.048+.215*blink)*smoothstep(1.8,3.2,distanceToEye)*(1-smoothstep(17,31,distanceToEye));
     a*=1-step(.46,max(abs(i.uv.x-.5),abs(i.uv.y-.5)));
     return half4(_BeamTint.rgb*a,a);
    #else
     float3 p=i.sampleOS;
     float along=p.z/_Length;
     clip(along);clip(1-along);
     float2 section=lerp(_Aperture.xy,_Aperture.zw,along);
     float radius=length(p.xy/section);
     clip(1-radius);
     float core=1-smoothstep(.23,1,radius);
     float edge=1-.16*smoothstep(-.17,.57,sin(p.x*5.8+p.y*2.3+along*2.8));
     float cap=smoothstep(0,.095,along)*(1-smoothstep(.65,1,along));
     float viewSpan=i.slabWidth*_Steps;
     float density=core*cap*edge*_Density/max(1,viewSpan*.25);
     float fade=smoothstep(.65,2.3,distanceToEye)*(1-smoothstep(33,50,distanceToEye));
     float a=min(.075,(1-exp(-density*i.slabWidth))*fade);
     return half4(_BeamTint.rgb*a,a);
    #endif
   }
   ENDHLSL
  }
 }
}
