using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    readonly List<(Light Light,float Power)> aelAmbientGraphicsLights=new();
    Light aelGraphicsKey;
    LightShadows aelOriginalKeyShadows;

    // Only the low-resolution world image changes. Native-resolution UI, terrain and gameplay remain unchanged.
    static int AeloriaInkLines(GraphicsPreset preset)=>preset switch {
        GraphicsPreset.Low=>225,
        GraphicsPreset.Medium=>288,
        GraphicsPreset.Ultra=>450,
        _=>360
    };

    partial void ApplyGraphicsPreset(){
        GraphicsPreset preset=ActiveGraphicsPreset;
        ApplyInkGraphicsPreset(preset);
        if(!aelGraphicsKey){
            var lamp=transform.Find("Violet twilight key");
            if(lamp){
                aelGraphicsKey=lamp.GetComponent<Light>();
                if(aelGraphicsKey)aelOriginalKeyShadows=aelGraphicsKey.shadows;
            }
        }
        if(aelGraphicsKey){
            bool soft=preset==GraphicsPreset.Ultra &&
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline && pipeline.supportsSoftShadows;
            aelGraphicsKey.shadows=preset==GraphicsPreset.Low?LightShadows.None:soft?LightShadows.Soft:aelOriginalKeyShadows;
        }
        for(int i=0;i<solvathSwarms.Count;i++){
            var swarm=solvathSwarms[i];
            if(swarm)swarm.gameObject.SetActive(ShowsAeloriaAmbientFx(preset,i));
        }
        for(int i=0;i<aelAmbientGraphicsLights.Count;i++)ApplyAeloriaAmbientFill(preset,i);
    }

    static bool ShowsAeloriaAmbientFx(GraphicsPreset preset,int index)=>
        preset!=GraphicsPreset.Low&&(preset!=GraphicsPreset.Medium||(index&1)==0);

    void TrackAeloriaAmbientFill(Light light){
        int index=aelAmbientGraphicsLights.Count;
        aelAmbientGraphicsLights.Add((light,light.intensity));
        ApplyAeloriaAmbientFill(ActiveGraphicsPreset,index);
    }
    void ApplyAeloriaAmbientFill(GraphicsPreset preset,int index){
        var entry=aelAmbientGraphicsLights[index];
        if(!entry.Light)return;
        entry.Light.enabled=ShowsAeloriaAmbientFx(preset,index);
        entry.Light.intensity=entry.Power*(preset==GraphicsPreset.Ultra?1.12f:1f);
    }
 }
}
