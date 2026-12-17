Shader "Aeloria/InkAndEmber"
{
 Properties { _MainTex ("Source", 2D) = "white" {} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma multi_compile_local_fragment _ AELORIA_INK_LOW AELORIA_INK_MEDIUM AELORIA_INK_ULTRA
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float luma(float3 c){return dot(c,float3(.255,.655,.09));}
 float3 artColor(float3 c){
    #if !defined(UNITY_COLORSPACE_GAMMA)
    return LinearToGammaSpace(c);
    #else
    return c;
    #endif
 }
 float3 outColor(float3 c){
    #if !defined(UNITY_COLORSPACE_GAMMA)
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
 }
 float4 frag(v2f_img i):SV_Target {
    float2 px=abs(_MainTex_TexelSize.xy);
    float2 cell=floor(i.uv/px);
    float2 uv=(cell+.5)*px;
    float3 original=artColor(tex2D(_MainTex,uv).rgb);
    float y=luma(original);
    float heat=saturate((original.r-original.b)*2.2-.02);
    float moss=saturate((original.g-max(original.r,original.b))*1.7);
    float red=saturate((original.r-original.g)*1.8-.13);
    float3 floorInk=lerp(float3(.027,.032,.065),float3(.068,.032,.052),heat);
    float3 stone=lerp(float3(.265,.315,.445),float3(.55,.267,.278),heat);
    stone=lerp(stone,float3(.25,.43,.365),moss);
    float3 high=lerp(float3(.76,.83,.93),float3(1,.79,.52),heat);
    high=lerp(high,float3(1,.47,.53),red*.60);
    float value=saturate((y-.065)*1.15);
    // Keep the same fixed dither phase at every resolution; no animated screen grain.
    float2 a=fmod(cell,2);
    float2 b=fmod(floor(cell*.5),2);
    float d=((a.x*2+a.y*3)*1.0+(b.x*2+b.y*3)*.25)/6.25-.5;
    value=clamp(floor(value*39+.5+d*.82)/39,0,1);
    float3 ramp=lerp(floorInk,stone,smoothstep(0,.56,value));
    ramp=lerp(ramp,high,smoothstep(.40,1,value));
    float preserve=saturate(.43+max(heat,moss)*.18);
    float3 result=lerp(ramp,original,preserve);
    // Seal broken silhouettes with ink, leaving highlights on the lit side of the cuts.
    #if !defined(AELORIA_INK_LOW)
    float n1=luma(artColor(tex2D(_MainTex,uv+float2(px.x,0)).rgb));
    #if defined(AELORIA_INK_MEDIUM)
    float edge=smoothstep(.08,.32,n1-y);
    #else
    float n2=luma(artColor(tex2D(_MainTex,uv-float2(0,px.y)).rgb));
    float edge=smoothstep(.08,.32,max(n1,n2)-y);
    #endif
    #if defined(AELORIA_INK_ULTRA)
    float n3=luma(artColor(tex2D(_MainTex,uv-float2(px.x,0)).rgb));
    float n4=luma(artColor(tex2D(_MainTex,uv+float2(0,px.y)).rgb));
    // Shallow strokes on the other sides retain the asymmetry of the hand-inked highlight.
    edge=max(edge,.57*smoothstep(.10,.39,max(n3,n4)-y));
    #endif
    result*=1-edge*.30;
    #endif
    float2 offset=(i.uv-.5)*float2(.97,.9);
    result*=1-.29*smoothstep(.22,.60,length(offset));
    return float4(outColor(saturate(result)),1);
 }
 ENDCG
 }
 }
}