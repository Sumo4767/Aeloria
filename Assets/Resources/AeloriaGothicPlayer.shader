Shader "Aeloria/AeloriaGothicPlayer"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct CoatAttributes
        {
            float4 positionOS:POSITION;
            float3 normalOS:NORMAL;
            half4 pigment:COLOR;
        };
        ENDHLSL
        Pass
        {
            Name "Pigment on steel"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CoatVertex
            #pragma fragment CoatFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct CoatVaryings
            {
                float4 pos:SV_POSITION;
                float3 ws:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float3 local:TEXCOORD2;
                half3 normalOS:TEXCOORD3;
                half3 tint:TEXCOORD4;
            };

            CoatVaryings CoatVertex(CoatAttributes a)
            {
                CoatVaryings o;
                o.ws=TransformObjectToWorld(a.positionOS.xyz);
                o.pos=TransformWorldToHClip(o.ws);
                o.normal=TransformObjectToWorldNormal(a.normalOS);
                o.normalOS=a.normalOS;
                o.local=a.positionOS.xyz;
                o.tint=a.pigment.rgb;
                return o;
            }

            float CoatHash(float3 p)
            {
                p=frac(p*float3(.1013,.1223,.1187));
                p+=dot(p,p.yzx+27.19);
                return frac((p.x+p.z)*p.y);
            }

            half4 CoatFragment(CoatVaryings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                float3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1,-1);
                float3 view=SafeNormalize(_WorldSpaceCameraPos-i.ws);
                Light key=GetMainLight();
                float3 light=normalize(key.direction+float3(-.0001,.0002,.0001));
                float lightRamp=saturate(dot(n,light)*.75+.30);
                float bright=floor(lightRamp*5+.51)*.2;
                float lightVisibility=1;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                lightVisibility=lerp(.61,1,MainLightRealtimeShadow(TransformWorldToShadowCoord(i.ws)));
                #endif

                // Quantized polished edges and stable hand-painted metal chips on the model.
                float steel=saturate((i.tint.b-i.tint.r)*4.6);
                float rim=smoothstep(.59,.85,1-abs(dot(n,view)));
                float gleam=step(.76,dot(n,SafeNormalize(light+view)))*lightVisibility;
                float patina=CoatHash(floor(i.local*float3(47,92,53)));
                float cluster=CoatHash(floor(i.local*14.5));
                float texelFade=1-saturate((length(ddx(i.local))+length(ddy(i.local)))*24);
                float3 pigment=i.tint*(.74+bright*.455*lightVisibility+cluster*.106)
                    +rim*float3(.064,.081,.128)*(.24+.76*steel);
                pigment+=gleam*steel*float3(.084,.114,.148)*lerp(.33,.95,step(.28,cluster));
                pigment+=(step(.91,patina)*(.044+.040*steel)-step(patina,.13)*.07)*texelFade;
                pigment+=float3(.033,.017,.008)*step(.74,bright)*saturate(n.y)*lightVisibility;
                // The rear silhouette is deliberately kept readable against the blue shadows.
                pigment=max(pigment,float3(.055,.053,.080));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                pigment=SRGBToLinear(pigment);
                #endif
                return half4(pigment,1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Character depth"
            Tags { "LightMode"="DepthOnly" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex CoatDepthVertex
            #pragma fragment CoatDepthFragment
            float4 CoatDepthVertex(CoatAttributes a):SV_POSITION { return TransformObjectToHClip(a.positionOS.xyz); }
            half4 CoatDepthFragment():SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Character normals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CoatNormVertex
            #pragma fragment CoatNormFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct CoatNormVaryings { float4 pos:SV_POSITION; half3 n:TEXCOORD0; };
            CoatNormVaryings CoatNormVertex(CoatAttributes a)
            {
                CoatNormVaryings o;o.pos=TransformObjectToHClip(a.positionOS.xyz);
                o.n=TransformObjectToWorldNormal(a.normalOS);return o;
            }
            half4 CoatNormFragment(CoatNormVaryings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                return half4(PackNormalWSToTexture(normalize(i.n)*IS_FRONT_VFACE(face,1,-1)),0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Character shadow"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex CoatCastVertex
            #pragma fragment CoatCastFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 CoatCastVertex(CoatAttributes a):SV_POSITION
            {
                float3 p=TransformObjectToWorld(a.positionOS.xyz);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 l=normalize(_LightPosition-p);
                #else
                float3 l=_LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,TransformObjectToWorldNormal(a.normalOS),l)));
            }
            half4 CoatCastFragment():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
