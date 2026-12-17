using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // This phase reads the same saved clock as the city schedules and Academy, never another timer.
    const float CivicDawnForLight=6.35f,CivicDuskForLight=20.35f;
    const int CivicMaximumPracticalLights=8;
    static readonly int CivicCycleId=Shader.PropertyToID("_AelCivicCycle");
    static readonly int CivicSunDirectionId=Shader.PropertyToID("_AelCivicSunDirection");
    static readonly int CivicMoonDirectionId=Shader.PropertyToID("_AelCivicMoonDirection");
    static readonly int CivicLampCentersId=Shader.PropertyToID("_AelCivicLampCenters");
    static readonly int CivicLampColorsId=Shader.PropertyToID("_AelCivicLampColors");
    static readonly int CivicLampFacingId=Shader.PropertyToID("_AelCivicLampFacing");
    static readonly int CivicLampCountId=Shader.PropertyToID("_AelCivicLampCount");

    readonly List<CivicPractical> civicPracticals=new();
    readonly Vector4[] civicLampCenters=new Vector4[CivicMaximumPracticalLights];
    readonly Vector4[] civicLampColors=new Vector4[CivicMaximumPracticalLights];
    readonly Vector4[] civicLampFacing=new Vector4[CivicMaximumPracticalLights];
    readonly float[] civicLampScores=new float[CivicMaximumPracticalLights];
    readonly int[] civicLampOrder=new int[CivicMaximumPracticalLights];
    int civicLastLightBudget=-1,civicVisiblePracticalCount;
    Vector3 civicLastLightEye,civicSunDirection,civicMoonDirection;
    float civicVisualDay,civicVisualTwilight,civicPracticalLevel;

    readonly struct CivicPractical {
        public readonly Vector3 Position,Outward;
        public readonly Color Tint;
        public readonly float Radius,Power;
        public CivicPractical(Vector3 at,Vector3 outward,Color tint,float radius,float power){
            Position=at;Outward=outward.sqrMagnitude>.001f?outward.normalized:Vector3.zero;
            Tint=tint;Radius=radius;Power=power;
        }
    }
    // Shared by exterior and furnished house builders. Position, outward and radius are all world space.
    void RegisterCivicPractical(Vector3 position,Vector3 outward,Color tint,float radius,float power){
        foreach(var existing in civicPracticals)
            if((existing.Position-position).sqrMagnitude<.17f*.17f)return;
        civicPracticals.Add(new CivicPractical(position,outward,tint,Mathf.Clamp(radius,1,8),Mathf.Clamp(power,.05f,2f)));
        civicLastLightBudget=-1;
    }

    static float CivicEase(float lo,float hi,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));
    static Vector3 CivicCelestialDirection(float heading,float elevation){
        float span=Mathf.Sqrt(Mathf.Max(0,1-elevation*elevation));
        return new Vector3(Mathf.Sin(heading)*span,elevation,Mathf.Cos(heading)*span);
    }

    void ApplyCivicLightingFromClock(){
        float hour=Mathf.Repeat(CivicHour,24);
        float solar=Mathf.Sin((hour-CivicDawnForLight)/(CivicDuskForLight-CivicDawnForLight)*Mathf.PI);
        civicVisualDay=CivicEase(-.13f,.36f,solar);
        civicVisualTwilight=CivicEase(-.21f,.07f,solar)*(1-CivicEase(.15f,.56f,solar));
        civicPracticalLevel=1-CivicEase(-.035f,.41f,solar);
        float heading=((hour-14.15f)*13.5f-38)*Mathf.Deg2Rad;
        civicSunDirection=CivicCelestialDirection(heading,Mathf.Clamp(solar*.61f,-.12f,.61f));
        civicMoonDirection=CivicCelestialDirection(heading+2.49f,.31f+Mathf.Clamp01(-solar)*.26f);

        var moonFog=new Color(.126f,.169f,.239f);
        var clearFog=new Color(.354f,.432f,.500f);
        var duskFog=new Color(.4f,.311f,.296f);
        RenderSettings.fogColor=Color.Lerp(Color.Lerp(moonFog,clearFog,civicVisualDay),duskFog,civicVisualTwilight*.49f);
        RenderSettings.fogStartDistance=48;
        RenderSettings.fogEndDistance=260;
        RenderSettings.ambientLight=Color.Lerp(new Color(.172f,.223f,.337f),new Color(.470f,.495f,.535f),civicVisualDay);
        if(civicSun){
            Vector3 primary=Vector3.Slerp(civicMoonDirection,civicSunDirection,civicVisualDay);
            civicSun.transform.rotation=Quaternion.LookRotation(-primary,Vector3.up);
            var tint=Color.Lerp(new Color(.55f,.70f,1),new Color(.89f,.93f,1),civicVisualDay);
            civicSun.color=Color.Lerp(tint,new Color(1,.76f,.53f),civicVisualTwilight*.79f);
            civicSun.intensity=Mathf.Lerp(.30f,1.23f,civicVisualDay)+civicVisualTwilight*.10f;
        }
        if(civicSky){
            civicSky.SetFloat("_Daylight",civicVisualDay);
            civicSky.SetFloat("_Twilight",civicVisualTwilight);
            civicSky.SetVector("_SunDirection",civicSunDirection);
            civicSky.SetVector("_MoonDirection",civicMoonDirection);
        }
        Shader.SetGlobalVector(CivicCycleId,new Vector4(civicVisualDay,civicVisualTwilight,civicPracticalLevel,1));
        Shader.SetGlobalVector(CivicSunDirectionId,civicSunDirection);
        Shader.SetGlobalVector(CivicMoonDirectionId,civicMoonDirection);
        UploadCivicPracticalLights();
    }

    void UploadCivicPracticalLights(){
        int budget=ActiveGraphicsPreset switch {
            GraphicsPreset.Low=>2, GraphicsPreset.Medium=>4, GraphicsPreset.Ultra=>CivicMaximumPracticalLights, _=>6
        };
        if(civicPracticalLevel<.018f){
            if(civicLastLightBudget!=0)Shader.SetGlobalFloat(CivicLampCountId,0);
            civicLastLightBudget=0;civicVisiblePracticalCount=0;
            return;
        }
        var eye=storyCamera?storyCamera.transform.position:walker.position;
        if(civicLastLightBudget==budget&&(eye-civicLastLightEye).sqrMagnitude<.80f*.80f)return;
        civicLastLightBudget=budget;civicLastLightEye=eye;
        for(int i=0;i<budget;i++){civicLampScores[i]=float.PositiveInfinity;civicLampOrder[i]=-1;}
        for(int i=0;i<civicPracticals.Count;i++){
            var lamp=civicPracticals[i];
            float d=(eye-lamp.Position).sqrMagnitude;
            if(d>(24+lamp.Radius)*(24+lamp.Radius))continue;
            float score=d/(1+lamp.Radius*.23f);
            for(int slot=0;slot<budget;slot++){
                if(score>=civicLampScores[slot])continue;
                for(int k=budget-1;k>slot;k--){civicLampScores[k]=civicLampScores[k-1];civicLampOrder[k]=civicLampOrder[k-1];}
                civicLampScores[slot]=score;civicLampOrder[slot]=i;break;
            }
        }
        civicVisiblePracticalCount=0;
        for(int slot=0;slot<budget&&civicLampOrder[slot]>=0;slot++){
            var lamp=civicPracticals[civicLampOrder[slot]];
            civicLampCenters[slot]=new Vector4(lamp.Position.x,lamp.Position.y,lamp.Position.z,lamp.Radius);
            civicLampColors[slot]=new Vector4(lamp.Tint.r,lamp.Tint.g,lamp.Tint.b,lamp.Power);
            civicLampFacing[slot]=lamp.Outward;
            civicVisiblePracticalCount++;
        }
        Shader.SetGlobalVectorArray(CivicLampCentersId,civicLampCenters);
        Shader.SetGlobalVectorArray(CivicLampColorsId,civicLampColors);
        Shader.SetGlobalVectorArray(CivicLampFacingId,civicLampFacing);
        Shader.SetGlobalFloat(CivicLampCountId,civicVisiblePracticalCount);
    }

    float CivicShaftDayFactor(Vector3 incomingDirection){
        if(!civicLightActive)return 0;
        float agreement=Vector3.Dot(-incomingDirection,civicSunDirection);
        return civicVisualDay*CivicEase(.895f,.975f,agreement)*CivicEase(.12f,.28f,civicSunDirection.y);
    }

    void ClearCivicLightingGlobals(){
        Shader.SetGlobalVector(CivicCycleId,Vector4.zero);
        Shader.SetGlobalFloat(CivicLampCountId,0);
        civicLastLightBudget=-1;civicVisiblePracticalCount=0;
        civicVisualDay=0;civicVisualTwilight=0;civicPracticalLevel=0;
    }
 }
}
