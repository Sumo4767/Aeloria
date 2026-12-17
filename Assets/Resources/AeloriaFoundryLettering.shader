Shader "Aeloria/Foundry painted lettering"
{
    Properties { _MainTex("Glyphs", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
        Pass
        {
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct At { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Glyph { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Glyph Vert(At a)
            {
                Glyph g; g.clip=TransformObjectToHClip(a.pos.xyz);g.uv=a.uv;g.color=a.color;return g;
            }
            half4 Frag(Glyph g):SV_Target
            {
                half alpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,g.uv).a;
                return half4(g.color.rgb,g.color.a*alpha);
            }
            ENDHLSL
        }
    }
}
