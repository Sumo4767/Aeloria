Shader "Aeloria/TwilightBackdrop" {
 Properties {
    _PixelMatte ("Hand-painted distance", 2D) = "black" {}
    [HideInInspector] _AelBelowVista ("Below the continent", Range(0,1)) = 1
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "AeloriaCloudSea.hlsl"
   float _AelBelowVista;
   TEXTURE2D(_PixelMatte); SAMPLER(sampler_PixelMatte);
   struct A { float4 pos:POSITION; };
   struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
   V Vert(A v){ V o;o.pos=TransformObjectToHClip(v.pos.xyz);o.dir=v.pos.xyz;return o; }
   float hash(float2 p){p=frac(p*float2(.1031,.1030));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
   float value(float2 p){
      float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);
      return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),
                  lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
   }
   half4 Frag(V i):SV_Target {
      float3 d=normalize(i.dir);
      float2 world=float2(atan2(d.x,d.z),asin(d.y));
      float2 u=(floor(world*365)+.5)/365;
      float3 moonAxis=normalize(float3(.24,.221,.962));
      float center=dot(d,moonAxis);
      float grad=saturate((d.y+.12)*1.35);
      float tier=floor(grad*27+.5)/27;
      float bankNoise=value(u*float2(4,18))+value(u*float2(13,39))*.34+value(u*float2(36,73))*.13;
      float glow=pow(saturate(center),12)*saturate(1.22-d.y);
      float3 sky=lerp(float3(.095,.045,.095),float3(.011,.015,.045),pow(tier,.72));
      sky+=float3(.28,.032,.076)*glow;
      float clouds=smoothstep(.68,.705,bankNoise)*(.34+.43*glow);
      float edges=smoothstep(.638,.673,bankNoise)*(1-smoothstep(.675,.70,bankNoise));
      sky=lerp(sky,float3(.032,.025,.061),clouds);
      sky+=float3(.097,.030,.057)*edges*glow;
      float verdant=smoothstep(.51,.86,sin(world.x));
      float coast=smoothstep(.37,.79,-sin(world.x-.25));
      float wetSky=smoothstep(.03,.46,d.y)*coast;
      sky=lerp(sky,lerp(float3(.31,.34,.311),float3(.040,.136,.215),smoothstep(.00,.40,d.y)),verdant*.84);
      sky=lerp(sky,lerp(float3(.052,.10,.223),float3(.012,.035,.128),grad),coast*.86);
      float burst=(1-smoothstep(.68,.71,bankNoise))*verdant*.21*exp(-abs(d.y-.22)*3);
      sky+=burst*float3(.77,.60,.29);
      float drips=hash(float2(floor(u.x*651),floor(u.y*22+_Time.y*5)));
      sky+=step(.988,drips)*wetSky*float3(.038,.075,.124);
      float2 v=u-float2(atan2(moonAxis.x,moonAxis.z),asin(moonAxis.y));
      v.x*=.979;
      float radius=length(v);
      float disc=step(radius,.129);
      float marbling=value(u*37)*.50+value(u*81)*.31+value(u*171)*.19;
      float scars=floor(marbling*6)/6;
      float3 moon=lerp(float3(.57,.043,.11),float3(1,.267,.332),saturate(scars*.74+.33+v.y*2));
      moon*=1-.30*clouds*smoothstep(.008,.122,radius);
      sky=lerp(sky,moon,disc);
      float2 coord=float2(world.x/6.2831853+.040,(world.y+.094)/.53);
      half4 matte=SAMPLE_TEXTURE2D(_PixelMatte,sampler_PixelMatte,float2(frac(coord.x),saturate(coord.y)));
      float relevant=smoothstep(-.005,.06,coord.y)*(1-step(1,coord.y));
      float3 glaze=lerp(matte.rgb,sky,.23+verdant*.06);
      sky=lerp(sky,glaze,matte.a*relevant);
      disc=max(disc,matte.a*relevant);
      float2 fleck=floor(u*420);
      float stellar=step(.9975,hash(fleck))*smoothstep(.20,.61,d.y)*(1-disc)*(1-clouds);
      float upper=smoothstep(284,353,GetCameraPositionWS().z);
      float3 sunAxis=normalize(float3(.37,.18,.93));
      float solar=dot(d,sunAxis);
      float bloom=pow(saturate(solar),19);
      float blaze=pow(saturate(solar),96);
      float3 daylight=lerp(float3(.29,.24,.195),float3(.059,.130,.159),smoothstep(-.02,.56,d.y));
      daylight+=float3(.56,.278,.084)*bloom+float3(.39,.20,.078)*blaze;
      float cloud=smoothstep(.57,.77,bankNoise);
      float topRim=smoothstep(.54,.68,bankNoise)*(1-smoothstep(.69,.78,bankNoise));
      daylight=lerp(daylight,float3(.090,.132,.157),cloud*.66);
      daylight+=float3(.59,.271,.094)*topRim*bloom;
      daylight+=step(.99937,solar)*float3(.66,.46,.25)*(1-.68*cloud);
      float3 backdrop=lerp(sky+stellar*float3(.31,.23,.27),daylight,upper);
      return half4(AeloriaBelowVista(d,backdrop,lerp(.39,.92,upper),.24+upper*.58,_AelBelowVista),1);
   }
   ENDHLSL
  }
 }
}