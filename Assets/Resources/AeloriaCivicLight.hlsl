#ifndef AELORIA_CIVIC_LIGHT_INCLUDED
#define AELORIA_CIVIC_LIGHT_INCLUDED

// Set only while the Civic Ward controls lighting. RGB input and output are scene-linear.
float4 _AelCivicCycle; // daylight, twilight, practicals, active
float4 _AelCivicSunDirection, _AelCivicMoonDirection;
float _AelCivicLampCount;
float4 _AelCivicLampCenters[8]; // world position and influence radius
float4 _AelCivicLampColors[8]; // warm RGB and strength
float4 _AelCivicLampFacing[8]; // zero for a freestanding lamp, outward for a wall lamp

float3 AeloriaCivicLitPigment(float3 rgb,float3 worldPosition,float3 normalWS){
    if(_AelCivicCycle.w<.5||worldPosition.x<304||worldPosition.x>612||worldPosition.z<634||worldPosition.z>950)return rgb;
    float3 n=normalize(normalWS);
    float sky=saturate(dot(n,_AelCivicSunDirection.xyz)*.72+.25);
    float moon=saturate(dot(n,_AelCivicMoonDirection.xyz)*.58+.22);
    float3 dayGain=lerp(float3(.69,.77,.86),float3(1.02,1.02,1.04),sky);
    dayGain=lerp(dayGain,dayGain*float3(1.31,1.05,.84),_AelCivicCycle.y*sky*.80);
    float3 nightGain=lerp(float3(.40,.51,.65),float3(.56,.68,.84),moon);
    float3 light=0;
    [loop] for(int lamp=0;lamp<(int)_AelCivicLampCount;lamp++){
        float3 offset=_AelCivicLampCenters[lamp].xyz-worldPosition;
        float d=length(offset);
        float edge=saturate(1-d/max(_AelCivicLampCenters[lamp].w,.01));
        if(edge<=0)continue;
        float3 toLamp=offset/max(d,.03);
        float3 forward=_AelCivicLampFacing[lamp].xyz;
        float face=dot(forward,forward)>.2?smoothstep(-.36,.31,dot(forward,-toLamp)):1;
        float receive=.18+.82*saturate(dot(n,toLamp));
        float attenuation=edge*edge*(1.18+.32*edge);
        light+=_AelCivicLampColors[lamp].rgb*_AelCivicLampColors[lamp].w*(face*receive*attenuation);
    }
    float3 floorInk=lerp(float3(.009,.016,.030),float3(.014,.020,.027),_AelCivicCycle.x);
    return rgb*lerp(nightGain,dayGain,_AelCivicCycle.x)+floorInk+
        min(light,1.20)*(rgb*.68+.065)*_AelCivicCycle.z;
}

#endif
