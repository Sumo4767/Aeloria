Shader "Aeloria/VeridiaIron"
{
  Properties {
    _BaseColor("Pigment",Color) = (.24,.19,.17,1)
    _DockMode("Slag, etched iron, copper, glow",Float) = 0
  }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
      Name "Etched Ash-Trenches"
      Tags { "LightMode"="SRPDefaultUnlit" }
      Cull Off ZWrite On
      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor;
        float _DockMode;
      CBUFFER_END
      struct Weld { float4 vertex:POSITION; float3 normal:NORMAL; };
      struct Pixel { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 dock:TEXCOORD1; float3 normal:TEXCOORD2; };
      Pixel Vert(Weld i){
        Pixel p;
        p.world=TransformObjectToWorld(i.vertex.xyz);
        p.clip=TransformWorldToHClip(p.world);
        p.dock=i.vertex.xyz;
        p.normal=TransformObjectToWorldNormal(i.normal);
        return p;
      }
      float Hash(float3 p){
        p=frac(p*float3(.1031,.1030,.0973));
        p+=dot(p,p.yzx+33.33);
        return frac((p.x+p.y)*p.z);
      }
      float Snap(float value,float steps){return floor(saturate(value)*steps+.5)/steps;}
      half4 Frag(Pixel p):SV_Target {
        float3 n=normalize(p.normal);
        float3 chip=floor(p.dock*12.0+.23);
        float coarse=Hash(floor(p.dock*.7));
        float grain=Hash(chip);
        float bands=Hash(floor(p.dock*float3(3.7,.76,3.7)));
        float welded=step(.82,bands)*step(.48,grain);
        float vent=step(.79,Hash(floor(p.dock*float3(1.2,3.1,1.2))));
        float key=Snap(saturate(.41+.55*dot(n,normalize(float3(-.56,-.62,.38))))*.70+.22,7);
        float3 color=_BaseColor.rgb*(.47+key*.57)*(.89+coarse*.15+grain*.11);
        color*=1-.24*step(.76,bands);
        if(_DockMode>.5 && _DockMode<1.5){
            color=color*(1-.24*vent)+welded*float3(.080,.049,.027);
            color+=step(.89,grain)*step(.58,key)*float3(.045,.047,.053);
        }
        if(_DockMode>1.5 && _DockMode<2.5){
            float patina=step(.64,.61*coarse+.39*bands);
            color=lerp(color,float3(.052,.132,.105)*(.58+key*.6),patina*.65);
            color+=welded*float3(.106,.049,.019);
        }
        if(_DockMode>2.5)color=_BaseColor.rgb*(.73+Snap(grain*.23+coarse*.13,6));
        float dist=distance(GetCameraPositionWS(),p.world);
        float strata=smoothstep(-6,52,p.dock.y);
        float steam=.65+.35*Hash(floor(p.dock*.057));
        float haze=smoothstep(24,155,dist)*steam;
        float3 air=lerp(float3(.206,.085,.043),float3(.236,.126,.085),strata);
        color=lerp(color,air,haze*(_DockMode>2.5?.38:.79));
        return half4(color,1);
      }
      ENDHLSL
    }
  }
  Fallback Off
}
