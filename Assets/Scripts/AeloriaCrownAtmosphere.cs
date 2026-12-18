using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly int MeridianCrownBlend=Shader.PropertyToID("_CrownBlend");
    static readonly Color CrownFogRed=new(.26f,.075f,.109f), CrownAmbientRed=new(.34f,.225f,.278f);
    bool crownWeatherApplied;
    Color crownSavedFog,crownSavedAmbient;
    float crownSavedFogNear,crownSavedFogFar;
    static float CrownApproachColor(float time) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.8f,15.4f,time));

    void SyncCrownAtmosphere(){
        int mode=meridianArena==2?1:meridianArena==1?2:meridianArena==3?3:0;
        float blend=mode==3?1f:mode==0&&arcOneFlight?CrownApproachColor(arcOneFlightTime):0f;
        meridianSky.SetFloat(MeridianSkyFlavor,mode);
        meridianSky.SetFloat(MeridianCrownBlend,blend);
        if(blend<=.001f){RestoreCrownAtmosphere();return;}
        if(!crownWeatherApplied){
            crownWeatherApplied=true;
            crownSavedFog=RenderSettings.fogColor;
            crownSavedAmbient=RenderSettings.ambientLight;
            crownSavedFogNear=RenderSettings.fogStartDistance;
            crownSavedFogFar=RenderSettings.fogEndDistance;
        }
        RenderSettings.fogColor=Color.Lerp(crownSavedFog,CrownFogRed,blend);
        RenderSettings.ambientLight=Color.Lerp(crownSavedAmbient,CrownAmbientRed,blend);
        RenderSettings.fogStartDistance=Mathf.Lerp(crownSavedFogNear,50f,blend);
        RenderSettings.fogEndDistance=Mathf.Lerp(crownSavedFogFar,233f,blend);
    }

    void RestoreCrownAtmosphere(){
        if(!crownWeatherApplied)return;
        crownWeatherApplied=false;
        RenderSettings.fogColor=crownSavedFog;
        RenderSettings.ambientLight=crownSavedAmbient;
        RenderSettings.fogStartDistance=crownSavedFogNear;
        RenderSettings.fogEndDistance=crownSavedFogFar;
    }
 }
}
