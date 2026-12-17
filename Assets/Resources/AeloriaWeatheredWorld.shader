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
   #include "AeloriaCivicLight.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor;
   float _Surface;
   CBUFFER_END
   float4 _AelSchoolLantern, _AelHouseHearth;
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
      lamp+=PlaceLamp(w,float3(-8.0,1.65,386.6),6.4)+PlaceLamp(w,float3(9.3,1.4,397.1),4.2);
      lamp+=PlaceLamp(w,float3(0,2.7,418.6),8.3)+PlaceLamp(w,float3(20,1.2,420),6.2);
      lamp+=PlaceLamp(w,float3(-28,1.05,315),8.6)+PlaceLamp(w,float3(24,1.8,248),7.8);
      lamp+=PlaceLamp(w,float3(-35,1.2,118),6.4)+PlaceLamp(w,float3(22,1.3,197),6.1);
      float level=floor(saturate(lamp+.056*seed)*13.0+.5)/13.0;
      if (_Surface < 2.5 || _Surface > 3.5) {
        pigment+=float3(.33,.118,.019)*level*(.47+.42*tooth+.11*wear);
        pigment+=float3(.084,.028,.005)*level*step(.63,chip);
      }
      float mural=(1-saturate(abs(w.y-5)/19))*(.15+.85*Noise(float2(w.x,w.z)*.034));
      float veneer=step(.6,wear)*step(.25,n.z)*mural;
      pigment+=cool*veneer*.33;
      // Deep ink drawings still get a visible far layer of rose/lavender haze.
      // The far-away Civic map has its own cold overcast instead of Pilgrim Road's sun break.
      float civic=step(304,w.x)*step(w.x,612)*step(634,w.z)*step(w.z,950);
      float upper=smoothstep(284,353,w.z);
      float pilgrimSun=upper*(1-civic);
      if(pilgrimSun>.002 && (_Surface<2.5 || _Surface>3.5)){
         // The Pilgrim Road comes out of violet twilight into an amber break in the clouds.
         float2 ground=(floor(w.xz*12)+.5)/12;
         float canopy=Noise(ground*.21+float2(3.4,11.2))*.62+Noise(ground*.77)*.26+Noise(ground*3.72)*.12;
         float light=smoothstep(.31,.68,canopy);
         float3 norm=normalize(i.normal);
         float rake=max(0,dot(norm,normalize(float3(-.57,.49,.65))));
         float ledge=smoothstep(.36,.84,n.y);
         float glint=(.20+.80*light)*(.30+.70*max(rake,ledge*.61));
         float close=1-smoothstep(112,182,dist);
         float calcite=step(.54,tooth)*step(.60,chip);
         float floorColor=smoothstep(.39,.61,large*.61+chip*.39);
         float leafPatch=smoothstep(.50,.73,Noise(ground*.49+float2(15.3,79.1))*.72+wear*.28);
         float leaf=step(.74,seed)*leafPatch*ledge;
         float3 daylight=pigment*float3(1.19,1.03,.73)+float3(.014,.023,.022);
         if(_Surface<.5||_Surface>3.5){
            daylight+=float3(.21,.118,.053)*glint*(.50+.50*floorColor+calcite*.23)*close;
            daylight=lerp(daylight,daylight*.56+float3(.020,.039,.030),leafPatch*.51*(1-light*.48)*ledge);
            daylight+=float3(.101,.045,.014)*leaf*(.41+.59*light);
            daylight+=float3(.020,.028,.027)*wet*.57;
         }else if(_Surface<1.5){
            daylight+=float3(.143,.083,.036)*glint*(.67+chip*.33);
         }else{
            daylight=lerp(daylight,float3(.050,.115,.136),.41);
            float spec=step(.63,Noise(ground*float2(.78,2.86)))*floorColor;
            daylight+=float3(.31,.21,.088)*spec*light;
         }
         pigment=lerp(pigment,daylight,pilgrimSun);
      }
      float valley=smoothstep(456,485,w.z);
      if(_Surface>4.5 && _Surface<6.5) {
         float2 steps=floor(w.xz*11+.5)/11;
         if(_Surface<5.5) {
            float wave=Noise(float2(steps.x*.24+_Time.y*.21,steps.y*4.3));
            float edge=step(.66,wave)*step(.26,Noise(steps*float2(.4,1.41)));
            float light=Noise(steps*float2(.145,.73))*smoothstep(.34,.58,n.y);
            pigment=base*(.49+.48*light)+float3(.048,.057,.064)*(edge*.38+wave*.50);
            pigment+=float3(.141,.099,.037)*step(.69,Noise(steps*float2(.053,.44)))*edge;
         }else {
            float tick=floor(_Time.y*8)*.12;
            float down=Noise(float2(floor(w.x*9)*.36,floor((w.y+tick*2.7)*8)*.09));
            pigment=base*(.46+.51*floor(down*5)/5)+step(.67,down)*float3(.050,.095,.11);
         }
      }
      if(civic>.5 && (_Surface<2.5 || _Surface>3.5)){
         if(_AelCivicCycle.w>.5)pigment=AeloriaCivicLitPigment(pigment,w,i.normal);
         else{
            float northSky=saturate(dot(normalize(i.normal),normalize(float3(-.43,.56,.54)))*.58+.23);
            pigment=pigment*lerp(float3(.60,.70,.82),float3(.91,.94,.99),northSky)+float3(.009,.014,.023);
         }
      }
      float fog=lerp(lerp(smoothstep(29,150,dist),smoothstep(36,286,dist),valley),smoothstep(32,229,dist),civic);
      float fogBand=.55+.45*Noise(w.xz*.016+3);
      float3 haze=lerp(float3(.036,.020,.038),float3(.073,.033,.055),fogBand);
      float3 air=lerp(float3(.047,.104,.128),float3(.122,.167,.171),fogBand);
      air=lerp(air,float3(.237,.172,.108),.36*smoothstep(.38,.98,dot(normalize(-v),normalize(float3(.45,.1,.89)))));
      air=lerp(air,lerp(float3(.067,.136,.157),float3(.18,.208,.19),smoothstep(.24,.91,w.y/50)),valley*.78);
      haze=lerp(haze,air,upper);
      float3 civicHaze=lerp(float3(.071,.112,.156),float3(.153,.205,.245),fogBand);
      if(_AelCivicCycle.w>.5){
         float3 moonAir=lerp(float3(.041,.067,.112),float3(.094,.132,.198),fogBand);
         civicHaze=lerp(moonAir,civicHaze,_AelCivicCycle.x);
         civicHaze=lerp(civicHaze,float3(.188,.125,.112),_AelCivicCycle.y*.30);
      }
      haze=lerp(haze,civicHaze,civic);
      pigment=lerp(pigment,haze,fog*(_Surface>2.5 && _Surface<3.5 ? .61 : .97));
      if(_AelSchoolLantern.w>.001){
          float candle=PlaceLamp(w,_AelSchoolLantern.xyz,6.1)*_AelSchoolLantern.w;
          pigment+=floor(candle*8+.5)/8*float3(.22,.132,.054)*(.65+.35*chip);
      }
      if(_AelHouseHearth.w>.5){
         float fire=PlaceLamp(w,_AelHouseHearth.xyz,6.7);
         pigment=pigment*(1+fire*.29)+floor(fire*9)/9*float3(.115,.058,.016);
      }
      return half4(max(0,pigment),1);
   }
   ENDHLSL
  }
 }
}
