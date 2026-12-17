Shader "Aeloria/PixelRunningWater"
{
    Properties
    {
        _CurrentInk("Original pixel current masks",2D)="black" {}
        _DeepInk("Deep pigment (linear)",Vector)=(.04,.09,.10,1)
        _RillInk("Body pigment (linear)",Vector)=(.08,.17,.18,1)
        _CrestInk("Crest pigment (linear)",Vector)=(.25,.49,.42,1)
        _PearlInk("Foam pigment (linear)",Vector)=(.55,.70,.60,1)
        _WaterMotion("Texture scale and draw speed",Vector)=(.067,.095,1,0)
        _WaterAir("Start, end, dusk blend, seed",Vector)=(36,286,1,0)
        _WaterMode("Running, falls, spray, gorge, mere",Float)=0
        _WaterClock("Water cel clock",Float)=0
        _WaterQuality("Water layers",Float)=2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }

        Pass
        {
            Name "Painted current and bank lace"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex WaterVert
            #pragma fragment WaterFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_CurrentInk);
            SAMPLER(sampler_CurrentInk);
            CBUFFER_START(UnityPerMaterial)
            float4 _DeepInk, _RillInk, _CrestInk, _PearlInk, _WaterMotion, _WaterAir;
            float _WaterMode, _WaterClock, _WaterQuality;
            CBUFFER_END

            struct WaterInput { float3 position:POSITION; float4 drawing:TEXCOORD0; };
            struct WaterPixel { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float4 drawing:TEXCOORD1; };
            WaterPixel WaterVert(WaterInput a)
            {
                WaterPixel o;
                o.world=TransformObjectToWorld(a.position);
                o.clip=TransformWorldToHClip(o.world);
                o.drawing=a.drawing;
                return o;
            }
            float4 ReadWaterInk(float2 tile)
            {
                return SAMPLE_TEXTURE2D(_CurrentInk,sampler_CurrentInk,(floor(tile*128)+.5)/128);
            }

            half4 WaterFrag(WaterPixel i):SV_Target
            {
                float3 eye=GetCameraPositionWS()-i.world;
                float distanceToEye=length(eye);
                float t=_WaterClock;
                float mode=_WaterMode;
                bool falls=mode>.5&&mode<1.5;
                bool splash=mode>1.5&&mode<2.5;
                bool hollow=mode>2.5&&mode<3.5;
                bool mere=mode>3.5;
                float2 flow=i.drawing.xy;
                float paintSeed=_WaterAir.w;
                float alongSpeed=_WaterMotion.z;
                float crossSpeed=_WaterMotion.w;
                float2 scroll=float2(fmod(t*alongSpeed*_WaterMotion.x,1),fmod(t*crossSpeed*_WaterMotion.y,1));
                float2 baseTile=flow*_WaterMotion.xy;
                // Stretched marks advect in local along/across coordinates. The
                // river UV bends with its bank; the falls' positive axis points down.
                float4 ink=ReadWaterInk(baseTile-scroll+float2(paintSeed,.23));
                float fadeDistance=1-smoothstep(38,115,distanceToEye);
                float footprint=max(length(ddx(baseTile*128)),length(ddy(baseTile*128)));
                float legible=1-smoothstep(1.30,4.50,footprint);
                float detail=fadeDistance*(.18+.82*legible);
                float broad=ink.a;
                float silver=ink.r;
                float foamPixels=ink.b;
                if(_WaterQuality>=.5)
                {
                    float2 small=baseTile*float2(.64,1.90)+float2(.33,.43+paintSeed)-scroll*float2(.36,.72);
                    float4 thin=ReadWaterInk(small);
                    broad=lerp(broad,thin.g,.27);
                    if(_WaterQuality>=1.5)
                    {
                        silver=max(silver,thin.r*.43*legible);
                        foamPixels=max(foamPixels,thin.b*.53);
                    }
                }
                if(_WaterQuality>=2.5&&fadeDistance>.16)
                {
                    float2 skitter=baseTile*float2(1.61,2.34)+float2(.11,.72)-scroll*float2(1.37,1.05);
                    float4 thread=ReadWaterInk(skitter);
                    silver=max(silver,thread.b*.35*legible);
                    foamPixels=max(foamPixels,thread.r*.54);
                }

                float depth=i.drawing.z;
                float shore=hollow?saturate((11.6-abs(flow.y))*.83):
                    (mere?saturate(depth*.55):saturate(depth*4.6));
                float shallow=(1-shore)*((mere?.32:1.0));
                float glaze=mere?.63:hollow?.83:1;
                float band=floor(saturate(.43+ink.g*.20+broad*.24-shallow*.21)*8+.01)/8;
                float3 pigment=lerp(_DeepInk.rgb,_RillInk.rgb,band);
                pigment=lerp(pigment,_CrestInk.rgb,silver*(.15+.46*detail)*glaze);
                pigment=lerp(pigment,_RillInk.rgb,saturate(ink.g*.10*detail));
                // Broken little lace patches, not one luminous outline.
                float lip=shallow*shallow*(.26+.74*foamPixels);
                float nearBank=lip*step(.35,foamPixels+.33*ink.g)*(.50+.50*detail);
                pigment=lerp(pigment,_PearlInk.rgb,nearBank*(mere?.22:.61));
                if(falls)
                {
                    float face=1-smoothstep(4.8,9.9,flow.x);
                    float mouth=1-smoothstep(.24,1.32,flow.x);
                    float curtain=min(flow.y,5.21-flow.y);
                    clip(curtain-(.017+.051*ink.g+.042*foamPixels));
                    float veil=floor(saturate(.24+ink.g*.29+broad*.23+face*.14)*7+.01)/7;
                    pigment=lerp(_DeepInk.rgb,_RillInk.rgb,veil);
                    float cascade=silver*(.17+.35*detail)+foamPixels*.13+face*.06+mouth*.21;
                    pigment=lerp(pigment,_PearlInk.rgb,saturate(cascade));
                }
                else if(splash)
                {
                    float edge=1-smoothstep(.34,1.01,i.drawing.w);
                    float grains=max(silver,foamPixels*.88);
                    float broken=max(grains,ink.g*.51)*edge;
                    clip(broken-.095);
                    pigment=lerp(_RillInk.rgb,_PearlInk.rgb,saturate(grains*.58+edge*.23));
                }
                else if(!mere&&!hollow)
                {
                    float eddy=saturate(i.drawing.w)*foamPixels*detail;
                    pigment=lerp(pigment,_CrestInk.rgb,eddy*.36);
                }
                float horizon=saturate(1-abs(eye.y)/max(distanceToEye,.001));
                float skyWash=horizon*horizon*.12;
                pigment=lerp(pigment,_RillInk.rgb,skyWash);
                float fog=smoothstep(_WaterAir.x,_WaterAir.y,distanceToEye);
                float blue=smoothstep(.23,.92,saturate(dot(normalize(-eye),normalize(float3(.45,.10,.89)))));
                float3 early=lerp(float3(.048,.027,.048),float3(.067,.033,.057),blue);
                float3 late=lerp(float3(.065,.130,.151),float3(.118,.167,.169),blue*.57);
                float3 air=lerp(early,late,_WaterAir.z);
                pigment=lerp(pigment,air,fog*.92);
                return half4(pigment,1);
            }
            ENDHLSL
        }
    }
}
