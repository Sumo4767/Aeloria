using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    RenderTexture aelInkSource,aelInkDisplay;
    Material aelInkMaterial;
    Camera aelInkOutput;
    int aelInkProcessed=-1;
    void InitInkPresentation(){
        var shader=Resources.Load<Shader>("AeloriaInkGrade");
        if(!shader||!shader.isSupported||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        aelInkMaterial=new Material(shader){hideFlags=HideFlags.DontSave};
        storyCamera.allowMSAA=false;
        storyCamera.allowHDR=false;
        storyCamera.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.None;
        var output=new GameObject("Aeloria / native-resolution UI presentation");
        output.transform.SetParent(transform,false);
        aelInkOutput=output.AddComponent<Camera>();
        aelInkOutput.depth=storyCamera.depth+10;
        aelInkOutput.cullingMask=0;aelInkOutput.clearFlags=CameraClearFlags.SolidColor;
        aelInkOutput.backgroundColor=Color.black;
        aelInkOutput.allowHDR=false;aelInkOutput.allowMSAA=false;aelInkOutput.useOcclusionCulling=false;
        ApplyInkGraphicsPreset(ActiveGraphicsPreset);
    }
    void ApplyInkGraphicsPreset(GraphicsPreset preset){
        if(!aelInkMaterial||!storyCamera)return;
        var data=storyCamera.GetUniversalAdditionalCameraData();
        // Aeloria's art doesn't sample the opaque copy; leave High's pipeline defaults intact.
        data.requiresColorOption=preset==GraphicsPreset.Low||preset==GraphicsPreset.Medium?
            CameraOverrideOption.Off:CameraOverrideOption.UsePipelineSettings;
        aelInkMaterial.SetKeyword(new UnityEngine.Rendering.LocalKeyword(aelInkMaterial.shader,"AELORIA_INK_LOW"),preset==GraphicsPreset.Low);
        aelInkMaterial.SetKeyword(new UnityEngine.Rendering.LocalKeyword(aelInkMaterial.shader,"AELORIA_INK_MEDIUM"),preset==GraphicsPreset.Medium);
        aelInkMaterial.SetKeyword(new UnityEngine.Rendering.LocalKeyword(aelInkMaterial.shader,"AELORIA_INK_ULTRA"),preset==GraphicsPreset.Ultra);
        aelInkProcessed=-1;
        ResizeInkPresentation();
    }
    void ResizeInkPresentation(){
        if(!aelInkMaterial||!storyCamera)return;
        // Only replace our own target. A capture or spectator camera can supply a different one.
        if(storyCamera.targetTexture&&storyCamera.targetTexture!=aelInkSource)return;
        int sw=Mathf.Max(1,UnityEngine.Screen.width),sh=Mathf.Max(1,UnityEngine.Screen.height);
        int h=Mathf.Min(AeloriaInkLines(ActiveGraphicsPreset),sh),w=Mathf.Clamp(Mathf.RoundToInt((float)sw/sh*h),64,2048);
        if(aelInkSource&&aelInkSource.width==w&&aelInkSource.height==h)return;
        var nextSource=NewInkTarget(w,h,24,"Aeloria scene / art grid");
        var nextDisplay=NewInkTarget(w,h,0,"Aeloria master / ink grade");
        if(!nextSource.IsCreated()||!nextDisplay.IsCreated()){
            FreeInkTarget(ref nextSource);FreeInkTarget(ref nextDisplay);
            return;
        }
        var oldSource=aelInkSource;var oldDisplay=aelInkDisplay;
        aelInkSource=nextSource;aelInkDisplay=nextDisplay;
        storyCamera.targetTexture=aelInkSource;
        FreeInkTarget(ref oldSource);FreeInkTarget(ref oldDisplay);
        storyCamera.aspect=(float)sw/sh;
        aelInkProcessed=-1;
    }
    static RenderTexture NewInkTarget(int w,int h,int depth,string label){
        var target=new RenderTexture(w,h,depth,RenderTextureFormat.ARGB32){
            name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,antiAliasing=1,
            useMipMap=false,autoGenerateMips=false,hideFlags=HideFlags.DontSave
        };
        target.Create();return target;
    }
    static void FreeInkTarget(ref RenderTexture target){
        if(!target)return;target.Release();Destroy(target);target=null;
    }
    void DrawInkPresentation(){
        if(Event.current.type!=EventType.Repaint||!aelInkSource||!aelInkDisplay||storyCamera.targetTexture!=aelInkSource)return;
        if(aelInkProcessed!=Time.frameCount){
            var previous=RenderTexture.active;
            Graphics.Blit(aelInkSource,aelInkDisplay,aelInkMaterial,0);
            RenderTexture.active=previous;
            aelInkProcessed=Time.frameCount;
        }
        var tint=GUI.color;GUI.color=Color.white;
        GUI.DrawTexture(new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height),aelInkDisplay,ScaleMode.StretchToFill,false);
        GUI.color=tint;
    }
    void DisposeInkPresentation(){
        if(storyCamera&&storyCamera.targetTexture==aelInkSource)storyCamera.targetTexture=null;
        FreeInkTarget(ref aelInkSource);FreeInkTarget(ref aelInkDisplay);
        if(aelInkMaterial)Destroy(aelInkMaterial);
    }
 }
}
