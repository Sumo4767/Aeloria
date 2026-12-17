Shader "Aeloria/WeatheredWorld"
{
 Properties {
  _BaseColor("Pigment",Color)=(0.25,0.21,0.27,1)
  _Surface("Earth, wood, water, light, stone",Float)=4
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "AeloriaWeatheredOpaque"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor;
   float _Surface;
   CBUFFER_END
   struct SurfaceIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
   struct SurfaceOut { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
   SurfaceOut Vert(SurfaceIn input) {
      SurfaceOut output;
      output.world=TransformObjectToWorld(input.positionOS.xyz);
      output.positionCS=TransformWorldToHClip(output.world);
      output.normal=TransformObjectToWorldNormal(input.normalOS);
      return output;
   }
   float Hash(float2 p) {
      float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
      h+=dot(h,h.yzx+33.33);
      return frac((h.x+h.y)*h.z);
   }
   float Noise(float2 p) {
      float2 q=floor(p), f=frac(p); f=f*f*(3.0-2.0*f);
      return lerp(lerp(Hash(q),Hash(q+float2(1,0)),f.x),lerp(Hash(q+float2(0,1)),Hash(q+1),f.x),f.y);
   }
   float PlaceLamp(float3 p,float3 origin,float width) {
      float3 q=(p-origin)*float3(1,1.62,1);
      float light=saturate(1-dot(q,q)/(width*width));
      return light*light*(.32+.68*light);
   }
   half4 Frag(SurfaceOut i):SV_Target {
      float3 w=i.world, v=GetCameraPositionWS()-w;
      float dist=length(v);
      float3 n=abs(normalize(i.normal));
      float3 base=_BaseColor.rgb;
      float2 wall=lerp(w.xy,w.zy,smoothstep(.21,.79,n.x));
      float2 coord=lerp(wall,w.xz,smoothstep(.27,.75,n.y));
      // Paint clusters are in world space, so patterns do not swim with the low-resolution camera.
      float2 stamp=(floor(coord*14.0)+.52)/14.0;
      float large=Noise(stamp*.43);
      float chip=Noise(stamp*2.86+float2(8.2,0));
      float seed=Hash(floor(stamp*14));
      float wear=Noise(stamp*6.2)*.55+chip*.3+seed*.15;
      float tooth=floor(wear*5.7+.12)/5.0;
      float2 bricks=wall*float2(1.09,1.75);
      bricks.x+=fmod(abs(floor(bricks.y)),2.0)*.50;
      float2 brick=frac(bricks);
      float mortar=min(min(brick.x,1-brick.x),min(brick.y,1-brick.y));
      float seam=1.0-smoothstep(.022,.049,mortar+wear*.063);
      seam*=smoothstep(.26,.56,large)*(1-smoothstep(.19,.85,n.y));
      float stain=smoothstep(.48,.73,Noise(float2(stamp.x*1.3,stamp.y*.19)+large*.76));
      float wet=step(.66,wear)*step(.24,chip)*smoothstep(.5,1,n.y);
      float groundShadow=smoothstep(0,2.65,w.y+.22);
      float3 ink=float3(.007,.007,.017);
      float3 cool=float3(.017,.019,.042);
      float3 pigment=base*(.45+.44*tooth+.24*large);
      if (_Surface < .5) {
        pigment=lerp(ink,pigment,.71+.29*chip);
        pigment+=wet*float3(.014,.015,.03);
      } else if (_Surface < 1.5) {
        float bark=Noise(stamp*float2(3.5,.68));
        float groove=smoothstep(.53,.85,bark*.78+large*.22);
        pigment*=1-.45*groove;
        pigment=lerp(ink,pigment,.53+.47*groundShadow);
      } else if (_Surface < 2.5) {
        pigment=base*(.43+.32*tooth+.25*large);
        pigment+=float3(.038,.047,.055)*step(.78,Noise(float2(stamp.x*.67,stamp.y*4.4)));
      } else if (_Surface < 3.5) {
        pigment=base*(.89+.08*tooth+.11*large);
      } else {
        float mottled=smoothstep(.48,.78,large*.54+chip*.46);
        pigment=lerp(pigment,pigment*float3(.78,.88,1.17),mottled*.62);
        pigment=lerp(pigment,base*.46,stain*.47+seam*.28);
        pigment+=base*.30*step(.72,tooth)*smoothstep(.21,.78,n.y);
        pigment=lerp(ink,pigment,.56+.44*groundShadow);
      }
      float lamp=PlaceLamp(w,float3(-8.2,.7,-5.1),7.2);
      lamp+=PlaceLamp(w,float3(0,1.45,0),5.1);
      lamp+=PlaceLamp(w,float3(-4.9,1.7,-20.3),5.4)+PlaceLamp(w,float3(4.9,1.7,-17.5),5.3);
      lamp+=PlaceLamp(w,float3(-5.3,1.5,33),6.3)+PlaceLamp(w,float3(5.3,1.5,33),6.3);
      lamp+=PlaceLamp(w,float3(-8.0,1.65,74.6),6.4)+PlaceLamp(w,float3(9.3,1.4,85.1),4.2);
      lamp+=PlaceLamp(w,float3(0,2.7,106.6),8.3)+PlaceLamp(w,float3(20,1.2,108),6.2);
      float level=floor(saturate(lamp+.056*seed)*13.0+.5)/13.0;
      if (_Surface < 2.5 || _Surface > 3.5) {
        pigment+=float3(.33,.118,.019)*level*(.47+.42*tooth+.11*wear);
        pigment+=float3(.084,.028,.005)*level*step(.63,chip);
      }
      float bleed=PlaceLamp(w,float3(27,2.3,68),14.8);
      if(_Surface<2.5||_Surface>3.5) pigment+=float3(.098,.007,.025)*bleed*(.54+.46*chip);
      float mural=(1-saturate(abs(w.y-5)/19))*(.15+.85*Noise(float2(w.x,w.z)*.034));
      float veneer=step(.6,wear)*step(.25,n.z)*mural;
      pigment+=cool*veneer*.33;
      // Deep ink drawings still get a visible far layer of rose/lavender haze.
      float fog=smoothstep(29,150,dist);
      float fogBand=.55+.45*Noise(w.xz*.016+3);
      float3 haze=lerp(float3(.036,.020,.038),float3(.073,.033,.055),fogBand);
      pigment=lerp(pigment,haze,fog*(_Surface>2.5 && _Surface<3.5 ? .61 : .97));
      return half4(max(0,pigment),1);
   }
   ENDHLSL
  }
 }
}
