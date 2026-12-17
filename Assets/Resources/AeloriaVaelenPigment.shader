Shader "Aeloria/VaelenPigment"
{
    Properties { _VaelenPigment("Linear hand-painted pigment",Vector)=(.16,.17,.19,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Painted armor and mantle"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex PilgrimVertex
            #pragma fragment PilgrimFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _VaelenPigment;
            CBUFFER_END
            float4 _AeloriaVaelenPilgrimFire;

            struct PilgrimInput { float3 p:POSITION; float3 n:NORMAL; };
            struct PilgrimFragmentInput
            {
                float4 p:SV_POSITION; float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1; float3 grain:TEXCOORD2;
            };
            PilgrimFragmentInput PilgrimVertex(PilgrimInput a)
            {
                PilgrimFragmentInput o;
                o.world=TransformObjectToWorld(a.p);
                o.p=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(a.n);
                o.grain=a.p;
                return o;
            }
            float PilgrimRandom(float3 p)
            {
                p=frac(p*float3(.1279,.1179,.1539));
                p+=dot(p,p.yzx+21.77);
                return frac((p.x+p.y)*p.z);
            }
            half4 PilgrimFragment(PilgrimFragmentInput i):SV_Target
            {
                float3 n=normalize(i.normal);
                float field=saturate(dot(n,normalize(float3(-.53,.60,.58)))*.59+.48);
                float bevel=floor(field*5.6)/5.0;
                float worn=PilgrimRandom(floor(i.grain*14.0+.37));
                float brushing=1.0-.125*step(worn,.16)+.09*step(.88,worn);
                // Deliberately stepped tones keep metal, ivory and cloth readable
                // in the twilight grade without turning the whole actor emissive.
                float3 tone=_VaelenPigment.rgb*(.64+bevel*.42)*brushing;
                tone+=float3(.003,.004,.009)*(.30+.70*bevel);
                float3 l=_AeloriaVaelenPilgrimFire.xyz-i.world;
                float dd=dot(l,l);
                float reach=saturate(1-dd*.54);
                float face=.28+.72*saturate(dot(n,l*rsqrt(max(dd,.0025))));
                float bounce=reach*reach*face*_AeloriaVaelenPilgrimFire.w;
                float cloth=saturate(dot(sqrt(max(tone,0)),float3(.3,.57,.13))*1.6);
                tone+=float3(.071,.025,.004)*bounce*(.25+.75*cloth);
                return half4(tone,1);
            }
            ENDHLSL
        }
    }
}
