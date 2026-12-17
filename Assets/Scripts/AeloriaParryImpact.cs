using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float ParryImpactSpan=.32f;
    const int ParrySampleRate=48000,ParrySparkCount=8;
    static readonly Color ParryIvory=new Color(1f,.98f,.80f),ParryGold=new Color(1f,.74f,.28f),
        ParryCopper=new Color(.68f,.24f,.09f);
    static readonly float[] ParrySparkAngle={.08f,.53f,.92f,1.36f,1.90f,2.44f,3.19f,4.48f};
    static readonly float[] ParrySparkPace={5.0f,2.7f,4.4f,2.5f,3.5f,2.4f,4.7f,2.8f};
    readonly LineRenderer[] parrySparks=new LineRenderer[ParrySparkCount];
    LineRenderer parryCrest,parryShadow,parryGlintLong,parryGlintShort;
    AudioSource parryVoice;
    AudioClip[] parryClips;
    int parryTake,parryImpactFrame;
    float parryImpactAge;
    bool parryImpactActive;
    Vector3 parryImpactCenter,parryImpactAxis;

    void InitParryImpact(Transform group){
        var voiceNode=new GameObject("Steel impact voice");voiceNode.transform.SetParent(group,false);
        parryVoice=voiceNode.AddComponent<AudioSource>();parryVoice.playOnAwake=false;
        parryVoice.spatialBlend=.15f;parryVoice.minDistance=4.5f;parryVoice.dopplerLevel=0;
        parryVoice.priority=72;
        parryClips=new AudioClip[2];
        for(int i=0;i<parryClips.Length;i++){
            float[] samples=BuildParrySamples(i);
            AudioClip clip=AudioClip.Create("Aeloria / Steel parry "+(i+1),samples.Length,1,ParrySampleRate,false);
            clip.SetData(samples,0);parryClips[i]=clip;
        }
        if(!guardInk)return;
        parryShadow=BuildParryStroke(group,"Parry copper echo",15,1);
        parryCrest=BuildParryStroke(group,"Parry gold crest",19,2);
        parryGlintLong=BuildParryStroke(group,"Parry ivory contact",3,4);
        parryGlintShort=BuildParryStroke(group,"Parry cross glint",3,3);
        for(int i=0;i<parrySparks.Length;i++)parrySparks[i]=BuildParryStroke(group,"Parry spark "+i,2,3);
    }

    LineRenderer BuildParryStroke(Transform group,string label,int points,int order){
        var node=new GameObject(label);node.transform.SetParent(group,false);
        var line=node.AddComponent<LineRenderer>();line.sharedMaterial=guardInk;
        line.useWorldSpace=true;line.positionCount=points;line.alignment=LineAlignment.View;
        line.sortingOrder=order;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows=false;line.numCapVertices=0;line.enabled=false;
        if(points==3)line.widthCurve=new AnimationCurve(new Keyframe(0,.08f),new Keyframe(.52f,1f),new Keyframe(1,.065f));
        else if(points>3)line.widthCurve=new AnimationCurve(new Keyframe(0,.07f),new Keyframe(.38f,1f),new Keyframe(1,.05f));
        else line.widthCurve=new AnimationCurve(new Keyframe(0,.18f),new Keyframe(1,1f));
        return line;
    }

    // Original modal synthesis: hard steel contact, warmer body, then inharmonic blade ring.
    // Starts/ends at zero, with a bounded peak and two subtle tuning variations.
    static float[] BuildParrySamples(int take){
        const double duration=.56,tau=2*Math.PI;
        double tune=take==0?1:1.023, fast=0,slow=0,peak=0;
        float[] data=new float[(int)(ParrySampleRate*duration+.5)];
        var random=new System.Random(49637+take*1009);
        for(int i=0;i<data.Length;i++){
            double t=(double)i/ParrySampleRate, noise=random.NextDouble()*2-1;
            fast+=(noise-fast)*.69;slow+=(noise-slow)*.15;
            double snap=(fast-slow)*.80*Math.Exp(-t*218)
                +(noise-fast)*.23*Math.Exp(-t*360);
            double body=.29*Math.Sin(tau*(192*t+2.6*(1-Math.Exp(-t*52))))*Math.Exp(-t*82)
                +.24*Math.Sin(tau*(426*t+.70*(1-Math.Exp(-t*66))))*Math.Exp(-t*49);
            double ring=
                 .285*Math.Sin(tau*941*t*tune+.21)*Math.Exp(-t*(8.0+take*.34))
                +.140*Math.Sin(tau*954*t*tune+1.71)*Math.Exp(-t*13.9)
                +.198*Math.Sin(tau*1519*t*tune+.86)*Math.Exp(-t*11.6)
                +.106*Math.Sin(tau*2128*t*tune+2.22)*Math.Exp(-t*18.8)
                +.098*Math.Sin(tau*3087*t*tune+.46)*Math.Exp(-t*24.4)
                +.071*Math.Sin(tau*4316*t*tune+1.12)*Math.Exp(-t*35.4)
                +.037*Math.Sin(tau*5586*t*tune+2.44)*Math.Exp(-t*46);
            double entrance=Math.Min(1,i/14.0);
            double fade=Math.Max(0,Math.Min(1,(data.Length-1-i)/3360.0));
            double sample=(snap+body+ring)*entrance*fade*fade*(3-2*fade);
            sample/=1+.14*Math.Abs(sample);
            data[i]=(float)sample;peak=Math.Max(peak,Math.Abs(sample));
        }
        float gain=(float)(.82/Math.Max(.1,peak));
        for(int i=0;i<data.Length;i++)data[i]*=gain;
        return data;
    }

    void StartParryImpact(Vector3 incoming){
        parryImpactCenter=walker.position+Vector3.up*1.23f+incoming*.78f;
        parryImpactAxis=incoming;
        if(parryVoice&&parryClips!=null&&aelEffectsGain>0){
            parryVoice.Stop();
            parryVoice.transform.position=parryImpactCenter;
            parryVoice.clip=parryClips[parryTake++&1];
            parryVoice.volume=.88f*aelEffectsGain;
            parryVoice.Play();
        }
        if(!parryCrest)return;
        parryImpactActive=true;parryImpactAge=0;parryImpactFrame=Time.frameCount;
        DrawParryImpact();
    }
    void TickParryImpact(float dt){
        if(!parryImpactActive||parryImpactFrame==Time.frameCount)return;
        parryImpactAge=Mathf.Min(ParryImpactSpan,parryImpactAge+dt);
        if(parryImpactAge>=ParryImpactSpan)ClearParryImpact(false);
        else DrawParryImpact();
    }

    void DrawParryImpact(){
        if(!storyCamera)return;
        var view=storyCamera.transform;
        Vector3 right=view.right,up=view.up,towardCamera=-view.forward*.035f;
        Vector3 center=parryImpactCenter+towardCamera;
        float age=parryImpactAge,t=age/ParryImpactSpan;
        float spread=1-Mathf.Exp(-age*18f);
        float face=Vector3.Dot(right,parryImpactAxis),sign=face<-.1f?-1f:1f;
        Vector3 horizontal=right*sign;
        float crestAlpha=(1-t)*(1-t)*.92f;
        DrawParryCrest(parryCrest,center,horizontal,up,-1.62f,1.49f,
            .31f+.83f*spread,.66f+.59f*spread,.089f-.045f*t,ParryGold,crestAlpha);
        DrawParryCrest(parryShadow,center+up*.045f,horizontal,up,-1.28f,1.30f,
            .39f+1.10f*spread,.69f+.62f*spread,.052f,ParryCopper,Mathf.Min(1,.18f+t*3f)*crestAlpha);

        Vector3 slash=(horizontal*.71f+up*.69f).normalized;
        Vector3 cut=(horizontal*.74f-up*.67f).normalized;
        float glintAlpha=Mathf.Clamp01(1-age/.116f);
        float pulse=.52f+.39f*(1-Mathf.Exp(-age*53f));
        DrawParryGlint(parryGlintLong,center+towardCamera,slash,pulse*1.08f,.102f,glintAlpha);
        DrawParryGlint(parryGlintShort,center+towardCamera,cut,pulse*.64f,.081f,glintAlpha*.83f);

        for(int i=0;i<parrySparks.Length;i++){
            var spark=parrySparks[i];
            float angle=ParrySparkAngle[i],p=ParrySparkPace[i];
            Vector3 vector=horizontal*Mathf.Cos(angle)+up*Mathf.Sin(angle);
            Vector3 head=center+vector*(.14f+p*age)+Vector3.down*(.96f*age*age);
            float fade=Mathf.Clamp01(1-age/(.20f+i%3*.042f));
            spark.enabled=fade>.01f;
            if(!spark.enabled)continue;
            spark.SetPosition(0,head-vector*(.075f+.19f*spread)*(i%2==0?1f:.64f));
            spark.SetPosition(1,head);
            spark.widthMultiplier=.024f+fade*.036f;
            spark.startColor=ParryTint(ParryCopper,fade*.31f);
            spark.endColor=ParryTint(i%3==0?ParryIvory:ParryGold,fade);
        }
    }
    static Color ParryTint(Color pigment,float alpha)=>new Color(pigment.r,pigment.g,pigment.b,alpha);
    static void DrawParryCrest(LineRenderer line,Vector3 center,Vector3 right,Vector3 up,float from,float to,
        float radius,float height,float width,Color color,float alpha){
        for(int i=0;i<line.positionCount;i++){
            float a=Mathf.Lerp(from,to,i/(float)(line.positionCount-1));
            line.SetPosition(i,center+right*Mathf.Sin(a)*radius+up*(Mathf.Cos(a)*height-.34f));
        }
        line.widthMultiplier=width;line.startColor=ParryTint(color,alpha*.53f);
        line.endColor=ParryTint(color,alpha);line.enabled=alpha>.01f;
    }
    static void DrawParryGlint(LineRenderer line,Vector3 center,Vector3 axis,float reach,float width,float alpha){
        line.enabled=alpha>.015f;
        if(!line.enabled)return;
        line.SetPosition(0,center-axis*reach*.49f);line.SetPosition(1,center);
        line.SetPosition(2,center+axis*reach);line.widthMultiplier=width;
        line.startColor=ParryTint(ParryIvory,alpha);line.endColor=ParryTint(ParryGold,alpha*.70f);
    }

    void ClearParryImpact(bool cutSound){
        parryImpactActive=false;
        if(parryCrest)parryCrest.enabled=false;
        if(parryShadow)parryShadow.enabled=false;
        if(parryGlintLong)parryGlintLong.enabled=false;
        if(parryGlintShort)parryGlintShort.enabled=false;
        for(int i=0;i<parrySparks.Length;i++)if(parrySparks[i])parrySparks[i].enabled=false;
        if(cutSound&&parryVoice)parryVoice.Stop();
    }
    void DisposeParryImpact(){
        ClearParryImpact(true);
        if(parryClips!=null)foreach(var clip in parryClips)if(clip)Destroy(clip);
    }
 }
}
