using System;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    // Physical legs are solved in the sagittal (travel, down) plane before any
    // view foreshortening. Standing boots slide back exactly as the actor advances.
    const float PixelStridePpu=37f;
    const float PixelStrideFemur=15.85f,PixelStrideTibia=15.10f,PixelStrideSlack=.31f;
    static float PixelStrideReach(float run)=>Mathf.Lerp(19.5f,23.6f,run);
    static float PixelStrideStance(float run)=>Mathf.Lerp(.605f,.414f,run);
    static float PixelStrideCyclesPerMetre(float run)=>PixelStridePpu*PixelStrideStance(run)/(2*PixelStrideReach(run));
    const float StrideHeel=-4.2f,StrideToe=7.1f,StrideSole=4.9f;
    static Vector2 StrideRotate(Vector2 point,float radians){
        float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
        return new Vector2(c*point.x-s*point.y,s*point.x+c*point.y);
    }
    Texture2D walkerStrideTexture;
    Sprite walkerStrideSprite;
    Color32[] walkerStridePixels;
    WalkerPixels walkerStrideCanvas;
    int walkerStridePhase=-1,walkerStrideBlend=-1,walkerStrideView=-1,walkerStrideDirection=-1;
    bool walkerStrideLive;
    float walkerStrideLastPaint=-1f;
    int walkerStridePaintCount;

    readonly struct StrideFoot
    {
        public readonly float advance,lift,toe;
        public readonly bool planted;
        public StrideFoot(float advance,float lift,float toe,bool planted)
        {this.advance=advance;this.lift=lift;this.toe=toe;this.planted=planted;}
    }

    readonly struct StrideLeg
    {
        public readonly Vector2 hip,knee,ankle;
        public readonly float sole,toe;
        public readonly bool planted;
        public StrideLeg(Vector2 hip,Vector2 knee,Vector2 ankle,float sole,float toe,bool planted)
        {this.hip=hip;this.knee=knee;this.ankle=ankle;this.sole=sole;this.toe=toe;this.planted=planted;}
    }

    static StrideFoot PixelStrideFootAt(float phase,float run)
    {
        float p=Mathf.Repeat(phase,1f),stance=PixelStrideStance(run),reach=PixelStrideReach(run);
        float touchdown=Mathf.Lerp(-.31f,-.16f,run),pushOff=Mathf.Lerp(.50f,.78f,run);
        if(p<stance){
            float t=p/stance;
            float tilt=Mathf.Lerp(touchdown,0,Mathf.SmoothStep(0,1,t/.22f))+
                Mathf.Lerp(0,pushOff,Mathf.SmoothStep(0,1,(t-.50f)/.50f));
            return new StrideFoot(Mathf.Lerp(reach,-reach,t),0,tilt,true);
        }
        float u=(p-stance)/(1-stance),u2=u*u,u3=u2*u;
        // Match stance velocity at the join, then recover heel first.
        float tangent=(-2*reach)*(1-stance)/stance;
        float z=(2*u3-3*u2+1)*(-reach)+(u3-2*u2+u)*tangent+
            (-2*u3+3*u2)*reach+(u3-u2)*tangent;
        float liftPhase=u+Mathf.Lerp(-.08f,.21f,run)*Mathf.Sin(Mathf.PI*u);
        float crest=Mathf.Sin(Mathf.PI*liftPhase);
        float height=Mathf.Lerp(6.1f,16.0f,run)*crest*crest;
        float tiltSwing=Mathf.Lerp(pushOff,touchdown,Mathf.SmoothStep(0,1,u))+
            Mathf.Sin(Mathf.PI*2*u)*Mathf.Sin(Mathf.PI*u)*Mathf.Lerp(.12f,.36f,run);
        return new StrideFoot(z,height,tiltSwing,false);
    }

    static Vector2 StrideAnchor(StrideFoot foot){
        // Heel lands first, the boot rolls to the sole, then leaves from the toe.
        // Place the lower edge on the contact plane without changing limb length.
        float basePivot=foot.toe<0?StrideHeel:StrideToe;
        Vector2 pivot=StrideRotate(new Vector2(basePivot,StrideSole),foot.toe);
        return new Vector2(foot.advance+basePivot-pivot.x,pixelBaseline-foot.lift-pivot.y);
    }
    static float PixelStrideHipAt(float phase,float run)
    {
        float step=Mathf.Repeat(phase*2f,1f);
        float walkBob=-Mathf.Cos((step-.55f)*Mathf.PI*2)*.8f;
        float runBob=Mathf.Cos((step-.32f)*Mathf.PI*2)*1.7f;
        return Mathf.Lerp(55.6f+walkBob,53.9f+runBob,run);
    }

    static float PixelSupportedHip(float hipY,float hipZ,StrideFoot draw)
    {
        const float reach=PixelStrideFemur+PixelStrideTibia-PixelStrideSlack;
        var target=StrideAnchor(draw);
        float stride=Mathf.Min(Mathf.Abs(target.x-hipZ),reach-.05f);
        float maxDrop=Mathf.Sqrt(Mathf.Max(.10f,reach*reach-stride*stride));
        return Mathf.Max(hipY,target.y-maxDrop);
    }

    static StrideLeg SolvePixelStrideLeg(float hipY,float hipZ,StrideFoot draw)
    {
        const float reach=PixelStrideFemur+PixelStrideTibia-PixelStrideSlack;
        float sole=pixelBaseline-draw.lift;
        // At ordinary contact the shared pelvis has already been lowered when
        // necessary. This final clamp protects hard overreach without raising the sole.
        var target=StrideAnchor(draw);
        float dy=Mathf.Clamp(target.y-hipY,1f,reach-.01f);
        float maxForward=Mathf.Sqrt(Mathf.Max(.001f,reach*reach-dy*dy));
        float dz=Mathf.Clamp(target.x-hipZ,-maxForward,maxForward);
        float dist=Mathf.Sqrt(dz*dz+dy*dy);
        var axis=new Vector2(dz,dy)/dist;
        // Always forward in anatomical space. Mirroring is done once by the sprite,
        // and never by swapping the knee branch or by sorting projected endpoints.
        var bend=new Vector2(axis.y,-axis.x);
        float along=(PixelStrideFemur*PixelStrideFemur-PixelStrideTibia*PixelStrideTibia+dist*dist)/(2*dist);
        float bow=Mathf.Sqrt(Mathf.Max(0,PixelStrideFemur*PixelStrideFemur-along*along));
        var hip=new Vector2(hipZ,hipY);
        var knee=hip+axis*along+bend*bow;
        var ankle=hip+new Vector2(dz,dy);
        return new StrideLeg(hip,knee,ankle,sole,draw.toe,draw.planted);
    }

    static void SolvePixelStride(float phase,float run,out StrideLeg far,out StrideLeg near)
    {
        var a=PixelStrideFootAt(phase,run);
        var b=PixelStrideFootAt(phase+.5f,run);
        float y=PixelStrideHipAt(phase,run),z=Mathf.Lerp(.15f,.9f,run);
        if(a.planted)y=PixelSupportedHip(y,z,a);
        if(b.planted)y=PixelSupportedHip(y,z,b);
        far=SolvePixelStrideLeg(y,z,b);
        near=SolvePixelStrideLeg(y,z,a);
    }

    static void InkPixelStrideLeg(WalkerPixels p,int origin,int lane,StrideLeg leg,float xView,float yView,bool near)
    {
        PxJoint hip=PixelProjectJoint(origin,leg.hip.y,leg.hip.x,xView,yView,lane);
        PxJoint knee=PixelProjectJoint(origin,leg.knee.y,leg.knee.x,xView,yView,lane);
        PxJoint ankle=PixelProjectJoint(origin,leg.ankle.y,leg.ankle.x,xView,yView,lane);
        PixelJointBar(p,hip,knee,near?4:3,3,near,true);
        PixelJointBar(p,knee,ankle,3,2,near);
        // Paint one cap across the shared joint so tapered strokes cannot expose
        // a one-pixel crack or suggest an extra bend.
        int x=knee.x,y=knee.y;
        p.P(pxInk,x-3,y-2,x+1,y-3,x+3,y-1,x+3,y+1,x+1,y+3,x-2,y+2);
        p.P(near?pxSteel:pxSteelDark,x-2,y-1,x+1,y-2,x+2,y,x+1,y+2,x-2,y+1);
        p.Line(near?pxCool:pxSteel,x-1,y-1,x+1,y-1);
        // Heel, bridge and toes rotate as one boot around the ankle.
        Vector2 Boot(float u,float v){
            var q=StrideRotate(new Vector2(u,v),leg.toe);
            return new Vector2(ankle.x+q.x*Mathf.Lerp(.49f,1,xView),ankle.y+q.y+q.x*yView);
        }
        var collarBack=Boot(-2.9f,-2.3f);var collarFront=Boot(2f,-2.4f);
        var toeTop=Boot(StrideToe,StrideSole-2.9f);var toe=Boot(StrideToe,StrideSole);
        var heel=Boot(StrideHeel,StrideSole);var heelTop=Boot(StrideHeel,StrideSole-1.65f);
        int R(float v)=>Mathf.RoundToInt(v);
        p.P(pxInk,R(collarBack.x),R(collarBack.y),R(collarFront.x),R(collarFront.y),R(toeTop.x),R(toeTop.y),R(toe.x),R(toe.y),R(heel.x),R(heel.y),R(heelTop.x),R(heelTop.y));
        var glint=Boot(StrideToe-1.5f,StrideSole-2);
        var metal=Boot(1.25f,.65f);
        p.Line(near?pxSteel:pxSteelDark,R(metal.x),R(metal.y),R(glint.x),R(glint.y));
        p.Set(R(glint.x),R(glint.y),near?pxSilver:pxCool);
    }

    static void DrawPlayableStride(WalkerPixels p,int direction,float angle,float phase,float run)
    {
        SolvePixelStride(phase,run,out var far,out var near);
        float radians=angle*Mathf.Deg2Rad;
        float xView=Mathf.Max(.045f,Mathf.Sin(radians)),yView=.30f*Mathf.Cos(radians);
        int lane=Mathf.RoundToInt(Mathf.Lerp(6,1.65f,xView));
        bool profile=direction==2,rear=direction>=3;
        int origin=pixelW/2-3;
        float lean=Mathf.Lerp(.75f,8.6f,run);
        int center=origin+Mathf.RoundToInt((near.hip.x+lean)*xView);
        int shoulders=Mathf.RoundToInt(near.hip.y-23.8f);
        float wave=Mathf.Cos((phase-.048f)*Mathf.PI*2);
        int drift=Mathf.RoundToInt(Mathf.Sin(phase*Mathf.PI*2-.72f)*Mathf.Lerp(2,4,run));
        int pump=Mathf.RoundToInt(wave*xView*Mathf.Lerp(-5.8f,-9.1f,run));
        int arms=Mathf.RoundToInt(Mathf.Lerp(7,4,xView));
        var nearShoulder=new PxJoint(center+arms,shoulders+2);
        var farShoulder=new PxJoint(center-arms,shoulders+1);
        var nearElbow=new PxJoint(nearShoulder.x-3+pump/2,shoulders+12);
        var farElbow=new PxJoint(farShoulder.x-2-pump/2,shoulders+12);
        var nearGrip=new PxJoint(nearShoulder.x-1+pump,shoulders+Mathf.RoundToInt(Mathf.Lerp(21,17,run))-Mathf.Abs(pump)/4);
        var farGrip=new PxJoint(farShoulder.x+2-pump,shoulders+Mathf.RoundToInt(Mathf.Lerp(20,15,run))-Mathf.Abs(pump)/4);
        int capeX=center-Mathf.RoundToInt(run*3f),capeY=shoulders+1;
        if(!rear)PixelKnightCloth(p,capeX-2,capeY,Mathf.RoundToInt(5+run*16*xView),-3-drift,drift,true);
        int gaitBlade=Mathf.RoundToInt(phase*12)%12;
        if(rear)PixelKnightBlade(p,nearGrip.x,nearGrip.y,1,gaitBlade,direction,0,run);
        InkPixelStrideLeg(p,origin,-lane,far,xView,yView,false);
        InkPixelStrideLeg(p,origin,lane,near,xView,yView,true);
        PixelSetArm(p,farShoulder,farElbow,farGrip,false);
        PixelKnightTorso(p,center,shoulders,direction,rear,Mathf.RoundToInt(lean*xView));
        if(rear)PixelKnightCloth(p,capeX+2,capeY,Mathf.RoundToInt(5+run*16*xView),-3-drift,drift,true);
        PixelKnightHead(p,center+(profile?2:1)+Mathf.RoundToInt(run*2*xView),shoulders-12,direction);
        if(!rear)PixelKnightBlade(p,nearGrip.x,nearGrip.y,1,gaitBlade,direction,0,run);
        PixelSetArm(p,nearShoulder,nearElbow,nearGrip,true);
    }

    void PresentPlayableStride(int direction,float angle)
    {
        if(!walkerStrideSprite){
            walkerStridePixels=new Color32[pixelW*pixelH];
            walkerStrideCanvas=new WalkerPixels(walkerStridePixels,GearWeaponStyle,GearArmorStyle,GearBookStyle);
            walkerStrideTexture=new Texture2D(pixelW,pixelH,TextureFormat.RGBA32,false){
                name="Tether-Walker / planted stride",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                anisoLevel=0};
            walkerStrideSprite=Sprite.Create(walkerStrideTexture,new Rect(0,0,pixelW,pixelH),
                new Vector2(.5f,1-pixelBaseline/(float)pixelH),PixelStridePpu,0,SpriteMeshType.FullRect);
            walkerStrideSprite.name="Tether-Walker / continuous walk and sprint";
        }
        if(walkerStrideCanvas.WeaponStyle!=GearWeaponStyle||walkerStrideCanvas.ArmorStyle!=GearArmorStyle||walkerStrideCanvas.BookStyle!=GearBookStyle){
            walkerStrideCanvas=new WalkerPixels(walkerStridePixels,GearWeaponStyle,GearArmorStyle,GearBookStyle);
            walkerStridePhase=-1;
        }
        int phase=Mathf.RoundToInt(walkerPixelStep*56);
        int blend=Mathf.RoundToInt(walkerPixelRunBlend*40);
        int view=Mathf.RoundToInt(angle*1.5f);
        bool changed=walkerStridePhase!=phase||walkerStrideBlend!=blend||walkerStrideView!=view||walkerStrideDirection!=direction;
        float now=Time.unscaledTime;
        // Hold a single paint budget under high refresh rates; repeated render
        // callbacks and unchanged angles never acquire another texture or sprite.
        if(changed&&(walkerStridePhase<0||now-walkerStrideLastPaint>=1f/45f)){
            walkerStrideLastPaint=now;walkerStridePaintCount++;
            float run=Mathf.SmoothStep(0,1,walkerPixelRunBlend);
            Array.Clear(walkerStridePixels,0,walkerStridePixels.Length);
            DrawPlayableStride(walkerStrideCanvas,direction,angle,walkerPixelStep,run);
            walkerStrideTexture.SetPixels32(walkerStridePixels);walkerStrideTexture.Apply(false,false);
            walkerStridePhase=phase;walkerStrideBlend=blend;walkerStrideView=view;walkerStrideDirection=direction;
        }
        if(walkerPixelRenderer.sprite!=walkerStrideSprite)walkerPixelRenderer.sprite=walkerStrideSprite;
        walkerPixelLast=-1;
    }

    void DisposePlayableStride()
    {
        if(walkerStrideSprite)Destroy(walkerStrideSprite);
        if(walkerStrideTexture)Destroy(walkerStrideTexture);
        walkerStridePixels=null;walkerStrideCanvas=null;
    }
 }
}
