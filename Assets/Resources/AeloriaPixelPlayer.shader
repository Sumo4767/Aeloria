Shader "Aeloria/AeloriaPixelPlayer"
{
    Properties { [PerRendererData] _MainTex("Hand drawn avatar atlas",2D)="white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+25" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off ZWrite On ZTest LEqual
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex);
        struct PixelAttributes { float3 p:POSITION; float2 uv:TEXCOORD0; };
        struct PixelVaryings { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
        PixelVaryings PixelVert(PixelAttributes a)
        {
            PixelVaryings o;
            o.p=TransformObjectToHClip(a.p);o.uv=a.uv;return o;
        }
        half4 PixelRead(PixelVaryings i)
        {
            half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_PointClamp,i.uv);clip(c.a-.5);return c;
        }
        ENDHLSL
        Pass
        {
            Name "Painted character cels"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex PixelVert
            #pragma fragment PixelInk
            half4 PixelInk(PixelVaryings i):SV_Target { return half4(PixelRead(i).rgb,1); }
            ENDHLSL
        }
        Pass
        {
            Name "Transparent cutout depth"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex PixelVert
            #pragma fragment PixelDepth
            half4 PixelDepth(PixelVaryings i):SV_Target { PixelRead(i);return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Billboard depth normals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex PixelVert
            #pragma fragment PixelNormal
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 PixelNormal(PixelVaryings i):SV_Target
            {
                PixelRead(i);
                return half4(PackNormalWSToTexture(normalize(TransformObjectToWorldNormal(float3(0,0,-1)))),0);
            }
            ENDHLSL
        }
    }
}
