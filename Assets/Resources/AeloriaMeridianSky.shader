Shader "Aeloria/MeridianSky"
{
 Properties {
  [HideInInspector] _Flavor("Arc sky flavor",Float)=0
  [HideInInspector] _IronEnding("Furnace outcome",Float)=0
  [HideInInspector] _CrownBlend("Crown weather blend",Float)=0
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
    float _CrownBlend;
    float _IronEnding;
   CBUFFER_END
   struct In { float4 vertex:POSITION; };
   struct Out { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
   Out Vert(In i){Out o;o.position=TransformObjectToHClip(i.vertex.xyz);o.ray=i.vertex.xyz;return o;}

   // Veridia's red weather is painted in angular cells. Large bands use
   // different frequencies so looking across the sea does not read as one flat card.
   float3 AeloriaCrownSky(float3 d)
   {
      float altitude=saturate(d.y);
      float dy=floor(d.y*170+.5)/170;
      float2 sectors=floor(d.xz*205+.5)/205;
      float3 p=float3(sectors.x,dy,sectors.y);
      float wisps=AelVeilMask(p.xz*float2(2.7,3.1)+dy*float2(-5.6,7.2)+float2(14,31));
      float tier=AelCloudTier(smoothstep(.05,.93,altitude),14);
      float3 sky=lerp(float3(.264,.031,.049),float3(.018,.008,.026),tier);
      float3 lightBearing=normalize(float3(.26,.117,.94));
      float lens=max(0,dot(d,lightBearing));
      float hot=smoothstep(.91,.9994,lens)*(1-smoothstep(.11,.42,abs(d.y-.108)));
      float fire=pow(lens,42);
      float bands=AelCloudNoise(p.xz*float2(1.2,2.2)+dy*float2(7.9,-16.4)+float2(-9,13));
      float wind=AelCloudNoise(p.xz*5.4+dy*float2(-12,25)+float2(22,7));
      float grains=.63*wisps+.25*bands+.12*wind;
      float roof=smoothstep(.50,.69,grains+(1-smoothstep(.02,.57,altitude))*.055);
      float slit=smoothstep(.40,.49,grains)*(1-smoothstep(.49,.59,grains));
      float highVeils=smoothstep(.59,.72,wind+(bands-.5)*.32)*(1-smoothstep(.57,.88,altitude));
      float3 shadow=lerp(float3(.076,.011,.026),float3(.027,.009,.030),tier);
      float3 fringe=float3(.168,.022,.037)*(.28+.66*hot);
      sky+=float3(.101,.022,.027)*hot+float3(.202,.064,.046)*fire;
      sky=lerp(sky,shadow,roof*.79);
      sky+=fringe*(.44*slit+.24*highVeils*(1-roof));
      float needle=smoothstep(.99947,.99966,lens)*(1-roof*.85);
      sky+=needle*float3(.33,.121,.080);
      // Light between the iron skyline and the sea; avoid a hard stripe at y=0.
      float horizon=1-smoothstep(.0,.215,abs(d.y+.024+(.5-bands)*.056));
      sky=lerp(sky,float3(.237,.028,.043)+hot*float3(.084,.025,.020),horizon*.33);
      return max(0,sky);
   }

   half4 Frag(Out i):SV_Target{
    float3 d=normalize(i.ray);
    float h=floor(saturate(d.y)*88)/88;
    float a=atan2(d.x,d.z);
    float2 tile=floor(float2(a*136,d.y*110))/100;
    float thread=sin(tile.x*5.5+tile.y*13)*.62+sin(tile.x*12-tile.y*6)*.38;
    if(_Flavor>3.5){
      float disk=distance(d,normalize(float3(-.22,.32,1)));
      float grain=frac(sin(dot(floor(d.xy*640),float2(37.1,11.49)))*3141.39);
      float3 ash=lerp(float3(.29,.064,.036),float3(.006,.009,.024),smoothstep(-.05,.39,d.y));
      ash+=float3(.24,.013,.007)*exp(-disk*4.8);
      ash+=step(.997,grain)*smoothstep(.12,.49,h)*.61;
      ash=lerp(ash,float3(.96,.041,.016),1-smoothstep(.179,.182,disk));
      return half4(ash*(.96+.08*grain-.21*smoothstep(.53,.93,thread)),1);
    }
    if(_Flavor>.5&&_Flavor<1.5){
      float farFire=smoothstep(.50,.97,saturate(-d.z))*(1-smoothstep(.04,.32,abs(d.y)));
      float damp=.32+.68*smoothstep(.1,.79,thread);
      return half4(float3(.018,.011,.025)+farFire*damp*float3(.071,.024,.035),1);
    }
    bool iron=_Flavor<.5||_Flavor>2.5;
    float3 horizon=iron?float3(.313,.171,.104):float3(.204,.130,.165);
    float3 zenith=iron?float3(.025,.039,.064):float3(.022,.022,.058);
    float3 sky=lerp(horizon,zenith,pow(h,.44));
    float light=pow(saturate(dot(d,normalize(float3(-.58,.12,.64)))),13);
    sky+=light*float3(.22,.11,.058)*(1-h);
    float gas=smoothstep(.42,.89,thread)*(1-smoothstep(.28,.79,h));
    sky=lerp(sky,sky*float3(1.29,1.02,.88)+float3(.024,.018,.016),gas*.49);
    float red=_Flavor>2.5?1:saturate(_CrownBlend);
    if(red>0.001){
       float3 crown=AeloriaCrownSky(d);
       if(_IronEnding>0.5 && _IronEnding<1.5){
          float sun=saturate(dot(d,normalize(float3(-.38,.29,-.85))));
          crown=lerp(float3(.93,.61,.34),float3(.13,.34,.59),sqrt(h)) + gas*.09;
          crown+=float3(1,.78,.4)*(pow(sun,34)*.36+step(.997,sun));
       }else if(_IronEnding>1.5 && _IronEnding<2.5){
          crown=crown.gbr*float3(.7,1.4,.46)+float3(.028,.16,.12)*(1-h);
       }else if(_IronEnding>2.5){
          crown=crown.bgr*float3(.52,.41,.65)+float3(.035,.012,.072);
       }
       sky=lerp(sky,crown,red);
    }
    float3 view=AeloriaBelowVista(d,sky,iron?.76:.43,iron?.83:.25,1);
    if(red>0.001){
       float depth=smoothstep(.16,.49,-d.y);
       float3 ashen=view*float3(1.04,.45,.56)+float3(.061,.009,.018);
       view=lerp(view,ashen,red*depth*.66);
    }
    return half4(view,1);
   }
   ENDHLSL
  }
 }
}
