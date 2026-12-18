Shader "Aeloria/VeridiaIron"
{
  Properties {
    _BaseColor("Pigment",Color) = (.24,.19,.17,1)
    _DockMode("Slag, etched iron, copper, glow",Float) = 0
    [HideInInspector] _DockSrc("Color blend source",Float) = 1
    [HideInInspector] _DockDst("Color blend destination",Float) = 0
    [HideInInspector] _DockWrite("Depth write",Float) = 1
  }
  SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
      Name "Etched Ash-Trenches"
      Tags { "LightMode"="SRPDefaultUnlit" }
      Cull Off ZWrite [_DockWrite]
      Blend [_DockSrc] [_DockDst]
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
      float Veil(float2 p){
        float2 k=floor(p),f=frac(p); f=f*f*(3.0-2.0*f);
        return lerp(lerp(Hash(float3(k,3)),Hash(float3(k+float2(1,0),3)),f.x),
                     lerp(Hash(float3(k+float2(0,1),3)),Hash(float3(k+1,3)),f.x),f.y);
      }
      float Snap(float value,float steps){return floor(saturate(value)*steps+.5)/steps;}
      half4 Frag(Pixel p):SV_Target {
        if(_DockMode>3.5){
          float2 uv=floor(p.dock.xy*4.0)*.25;
          float cover=(1-smoothstep(54,100,p.dock.y))*(1-smoothstep(104,143,abs(p.dock.x)));
          float y=saturate((uv.y+12)/105);
          float smoke=Veil(uv*float2(.023,.12))*.68+Veil(uv*float2(.074,.25)+2)*.32;
          float upper=Snap(saturate((uv.y-35)/57),12);
          float3 sky=lerp(float3(.173,.032,.052),float3(.054,.020,.039),upper);
          float veil=Snap(smoke,11);
          float flare=exp(-dot((uv-float2(-44,35))*float2(.010,.046),(uv-float2(-44,35))*float2(.010,.046)));
          float3 copper=float3(.28,.054,.069)*flare*(.42+.58*veil);
          sky+=copper*(1-y*.61);
          sky*=.82+veil*.56;
          return half4(sky,cover*.38);
        }
        float3 n=normalize(p.normal);
        float3 chip=floor(p.dock*12.0+.23);
        float coarse=Hash(floor(p.dock*.7));
        float grain=Hash(chip);
        float bands=Hash(floor(p.dock*float3(3.7,.76,3.7)));
        float welded=step(.82,bands)*step(.48,grain);
        float vent=step(.79,Hash(floor(p.dock*float3(1.2,3.1,1.2))));
        float key=Snap(saturate(.41+.55*dot(n,normalize(float3(-.56,-.62,.38))))*.70+.22,7);
        float3 color=_BaseColor.rgb*(.47+key*.57)*(.92+coarse*.12+grain*.071);
        color*=1-.24*step(.76,bands);
        if(_DockMode>.5 && _DockMode<1.5){
            color=color*(1-.24*vent)+welded*float3(.037,.023,.015);
            color+=step(.89,grain)*step(.58,key)*float3(.016,.020,.025);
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
        float haze=smoothstep(28,197,dist)*steam;
        float3 air=lerp(float3(.154,.038,.051),float3(.195,.060,.077),strata);
        color=lerp(color,air,haze*(_DockMode>2.5?.38:.79));
        return half4(color,1);
      }
      ENDHLSL
    }
  }
  Fallback Off
}
