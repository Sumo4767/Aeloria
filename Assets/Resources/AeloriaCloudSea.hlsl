#ifndef AELORIA_CLOUD_SEA_INCLUDED
#define AELORIA_CLOUD_SEA_INCLUDED

// The lower landscape is a painted atmospheric backdrop, never a floor.
// Intersect downward skybox rays with fixed world elevations so the veils
// and river valley slide past each other when the player walks or rides.
float AelCloudHash(float2 p)
{
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

float AelCloudNoise(float2 p)
{
    float2 b=floor(p), u=frac(p);
    u=u*u*(3-2*u);
    return lerp(lerp(AelCloudHash(b),AelCloudHash(b+float2(1,0)),u.x),
                lerp(AelCloudHash(b+float2(0,1)),AelCloudHash(b+1),u.x),u.y);
}

float AelCloudTier(float value,float levels)
{
    return floor(saturate(value)*levels+.5)/levels;
}

float AelVeilMask(float2 q)
{
    float warp=AelCloudNoise(q*.48)*.86;
    float2 p=q+float2(warp*.84,-warp*.51);
    return AelCloudNoise(p)*.58+AelCloudNoise(p*2.35+72)*.27+AelCloudNoise(p*5.55+19)*.15;
}

float3 AelCloudDeck(float3 behind,float2 planeHit,float viewDepth,float seed,
                    float probability,float light,float shade)
{
    // Sample on the same square grid at every orientation. Grain is anchored to
    // the world and the ledges break into hand-pixel-like clusters, not smooth blur.
    float2 stone=floor(planeHit/3.5);
    float2 q=(stone+.5)*float2(.046,.082)+seed;
    float density=AelVeilMask(q);
    float skirt=smoothstep(probability-.072,probability-.012,density);
    float edge=smoothstep(probability-.011,probability+.032,density);
    float lift=AelVeilMask(q-float2(.33,.20))-density;
    float inner=AelCloudTier((density-probability)*5+.42-lift*2.2,7);
    float grain=AelCloudHash(stone+seed);
    float3 blue=lerp(float3(.118,.197,.281),float3(.225,.372,.435),light);
    float3 pearl=lerp(float3(.221,.308,.408),float3(.681,.755,.730),light);
    float3 rose=lerp(float3(.445,.578,.626),float3(.873,.705,.529),shade);
    float3 color=lerp(blue,pearl,inner*.79);
    color=lerp(color,rose,(1-inner)*smoothstep(.017,.15,-lift)*(.69+.19*light));
    color+=((grain>.63?.009:-.004)*(.2+.8*light));
    float haze=saturate(viewDepth*.00022);
    color=lerp(color,behind,haze*.59);
    return lerp(behind,color,saturate(skirt*.20+edge*.77));
}

float3 AeloriaBelowVista(float3 ray,float3 sky,float light,float sunset,float enabled)
{
    // No colour change above the skyline, and no feature pops when a player tips the camera.
    float visibility=smoothstep(.12,.31,-ray.y)*enabled;
    UNITY_BRANCH if(visibility<.0001) return sky;

    float3 eye=GetCameraPositionWS();
    float2 azimuth=ray.xz/max(.12,-ray.y);
    float distance=length(azimuth);
    float2 ground=eye.xz+azimuth*(eye.y+435);
    ground=(floor(ground/8)+.5)*8;
    float2 p=float2(dot(ground,float2(.81,-.586)),dot(ground,float2(.586,.81)));
    p+=float2(120,-270);
    // Each meander belongs to a broad downslope basin. World latitude sets the
    // wide bends; neighboring basins have offset bends and different tributaries.
    float basin=floor(p.x/740+.5);
    float local=p.x-basin*740;
    float phase=basin*2.17;
    float riverMid=sin(p.y*.0043+phase)*154+sin(p.y*.011+.67+phase)*52+sin(p.y*.021+phase)*13;
    float riverDistance=abs(local-riverMid);
    float tributary=riverMid+sin(p.y*.0063+phase)*136;
    float inletDistance=abs(local-tributary);
    float valley=smoothstep(32,250,riverDistance);
    float rock=AelCloudNoise(p*.0065)*.63+AelCloudNoise(p*.016)*.28+AelCloudNoise(p*.034+43)*.09;
    float ridge=1-abs(2*rock-1);
    float relief=AelCloudTier(ridge,7);
    float fold=AelCloudTier(AelCloudNoise((p+float2(2.8,-5.7))*float2(.012,.021)),7);
    float terraces=AelCloudTier(AelCloudNoise(p*.0130+12),9);
    float3 floorColor=lerp(float3(.075,.203,.194),float3(.263,.375,.248),terraces);
    float3 highColor=lerp(float3(.088,.158,.220),float3(.392,.471,.312),relief*.34+fold*.66);
    float3 stone=lerp(floorColor,highColor,valley);
    float width=17+18*AelCloudNoise(float2(p.y*.006,51)+phase);
    float water=1-smoothstep(width-5,width+7,riverDistance);
    float bars=1-smoothstep(0,22,abs(riverDistance-width*1.12));
    stone=lerp(stone,float3(.487,.511,.291),bars*.49);
    float ripple=AelCloudTier(AelCloudNoise(float2(p.x*.008,p.y*.084)),8);
    float3 current=lerp(float3(.102,.302,.454),float3(.397,.734,.726),ripple*.59+sunset*.16);
    water=max(water,(1-smoothstep(5,15,inletDistance))*smoothstep(-.42,.13,sin(p.y*.0063+phase)));
    stone=lerp(stone,current,water*.98);
    stone*=lerp(float3(.23,.29,.45),float3(1,1,1),light);

    float depth=distance*(eye.y+435);
    float3 mist=lerp(float3(.075,.121,.198),float3(.306,.426,.507),light);
    mist=lerp(mist,float3(.472,.487,.531),sunset*.42);
    stone=lerp(stone,mist,.08+saturate(depth*.00042)*.60);

    float2 mid=eye.xz+azimuth*(eye.y+156);
    float2 close=eye.xz+azimuth*(eye.y+55);
    stone=AelCloudDeck(stone,mid,distance*(eye.y+156),27.3,.552,light,sunset*.57);
    stone=AelCloudDeck(stone,close,distance*(eye.y+55),5.4,.601,light,sunset);
    return lerp(sky,stone,visibility);
}
#endif
