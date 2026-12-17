Shader "Aeloria/HouseSurface"
{
 Properties {
  _BaseColor("House pigment",Color)=(.25,.21,.27,1)
  _Grain("Surface kind",Float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "HouseSurface"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "AeloriaCivicLight.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float _Grain;
   CBUFFER_END
   float4 _AelHouseHearth;
   struct Attr { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
   struct Var { float4 positionCS:SV_POSITION; float3 ws:TEXCOORD0; float3 normal:TEXCOORD1; };
   Var Vert(Attr i) {
    Var o;
    o.ws=TransformObjectToWorld(i.positionOS.xyz);
    o.positionCS=TransformWorldToHClip(o.ws);
    o.normal=TransformObjectToWorldNormal(i.normalOS);
    return o;
   }
   float HouseHash(float2 p) {
    float3 h=frac(p.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
   }
   float HouseRubble(float2 uv,float2 span,float wear) {
    float2 g=uv*span;
    g.x+=.5*fmod(abs(floor(g.y)),2);
    float2 t=frac(g),rim=min(t,1-t);
    float seam=1-smoothstep(.025,.062,min(rim.x,rim.y)+.023*wear);
    return .72+.20*HouseHash(floor(g))-.32*seam+.14*step(.74,t.y)*(1-seam);
   }
   half4 Frag(Var i):SV_Target {
    float3 n=normalize(i.normal), axes=abs(n);
    float2 uv=axes.y>.65?i.ws.xz:axes.x>.65?i.ws.zy:i.ws.xy;
    uv=(floor(uv*15)+.5)/15;
    float g=HouseHash(floor(uv*15)), patch=HouseHash(floor(uv*1.8));
    float chips=floor((.58*g+.42*patch)*5)/5;
    float tone=.72+.31*chips;
    float3 dye=_BaseColor.rgb;
    if(_Grain<.5){tone*=HouseRubble(uv,float2(1.38,2.95),g);
      dye*=lerp(float3(.77,.89,1.17),float3(1,1,1),patch);}
    else if(_Grain<1.5){tone+=.13*step(.32,patch)-.22*step(.88,g)*step(.7,patch);
      tone-=.19*step(g,.08)*step(patch,.18);}
    else if(_Grain<2.5){tone*=HouseRubble(uv,float2(2.9,4.42),g);
      dye*=lerp(float3(1,.79,.73),float3(1.07,.98,.95),g);}
    else if(_Grain<3.5){tone*=.86+.21*step(.44,patch);
      dye+=float3(.026,.046,.015)*step(.61,patch)*step(.42,g);}
    else if(_Grain<4.5){tone*=HouseRubble(uv,float2(.77,1.56),g);
      dye*=lerp(float3(.97,.81,.72),float3(1.15,1.09,.96),patch);}
    else if(_Grain<5.5){tone*=HouseRubble(uv,float2(1.28,2.35),g);
      dye*=lerp(float3(.59,.73,.81),float3(1.12,.98,1.18),chips);}
    else {
      float2 slat=uv*(_Grain<6.5?float2(4.16,.49):float2(2.7,.53));
      float lane=floor(slat.x), split=min(frac(slat.x),1-frac(slat.x));
      tone*=.61+.32*HouseHash(float2(lane,floor(slat.y+HouseHash(float2(lane,2)))))+.18*step(.2,split);
      tone-=.15*step(.67,HouseHash(float2(floor(uv.x*16),floor(uv.y*.81))));
    }
    float lit=.64+.31*saturate(dot(n,normalize(float3(-.45,.71,.38)))+.19);
    float3 pigment=dye*tone*lit;
    float dist=distance(GetCameraPositionWS(),i.ws);
    float3 delta=(i.ws-_AelHouseHearth.xyz)*float3(1,1.25,1);
    if(_AelHouseHearth.w>.5&&dot(delta,delta)<110){
      float amber=floor(saturate(1-dot(delta,delta)/45)*7)/7;
      pigment=pigment*(1+amber*.38)+float3(.093,.048,.013)*amber*(.73+.27*g);
    }
    else{
      pigment=AeloriaCivicLitPigment(pigment,i.ws,n);
      float3 haze=lerp(float3(.068,.100,.146),float3(.124,.168,.231),HouseHash(floor(i.ws.xz/22)));
      pigment=lerp(pigment,haze,smoothstep(32,229,dist)*.96);
    }
    return half4(max(0,pigment),1);
   }
   ENDHLSL
  }
 }
}
