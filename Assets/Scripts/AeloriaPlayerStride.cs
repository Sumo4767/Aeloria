using System;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    // Physical legs are solved in the sagittal (travel, down) plane before any
    // view foreshortening. Standing boots slide back exactly as the actor advances.
    const float PixelStridePpu=37f,PixelStrideReach=19f,PixelStrideStance=.585f;
    const float PixelStrideFemur=15.85f,PixelStrideTibia=15.10f,PixelStrideSlack=.31f;
    const float PixelStrideCyclesPerMetre=PixelStridePpu*PixelStrideStance/(2*PixelStrideReach);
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
        float p=Mathf.Repeat(phase,1f);
        if(p<PixelStrideStance)
            return new StrideFoot(Mathf.Lerp(PixelStrideReach,-PixelStrideReach,p/PixelStrideStance),0f,0f,true);
        float t=(p-PixelStrideStance)/(1-PixelStrideStance),t2=t*t,t3=t2*t;
        // Hermite with matching stance velocity on both ends. The lifted heel
        // initially continues back instead of teleporting from rear to front.
        float tangent=(-2*PixelStrideReach)*(1-PixelStrideStance)/PixelStrideStance;
        float z=(2*t3-3*t2+1)*(-PixelStrideReach)+(t3-2*t2+t)*tangent+
            (-2*t3+3*t2)*PixelStrideReach+(t3-t2)*tangent;
        float crest=Mathf.Sin(Mathf.PI*t),swell=crest*crest;
        float height=Mathf.Lerp(6.3f,12.5f,run)*swell;
        float pitch=Mathf.Sin(2*Mathf.PI*t)*crest*Mathf.Lerp(2.0f,4.3f,run);
        return new StrideFoot(z,height,pitch,false);
    }

    static float PixelStrideHipAt(float phase,float run)
    {
        float bob=Mathf.Cos(phase*Mathf.PI*4f);
        return Mathf.Lerp(54.95f,55.63f,run)+bob*Mathf.Lerp(.85f,1.21f,run);
    }

    static float PixelSupportedHip(float hipY,float hipZ,StrideFoot draw)
    {
        const float reach=PixelStrideFemur+PixelStrideTibia-PixelStrideSlack;
        float stride=Mathf.Min(Mathf.Abs(draw.advance-hipZ),reach-.05f);
        float maxDrop=Mathf.Sqrt(Mathf.Max(.10f,reach*reach-stride*stride));
        return Mathf.Max(hipY,pixelBaseline-5f-draw.lift-maxDrop);
    }

    static StrideLeg SolvePixelStrideLeg(float hipY,float hipZ,StrideFoot draw)
    {
        const float reach=PixelStrideFemur+PixelStrideTibia-PixelStrideSlack;
        float sole=pixelBaseline-draw.lift;
        // At ordinary contact the shared pelvis has already been lowered when
        // necessary. This final clamp protects hard overreach without raising the sole.
        float dy=Mathf.Clamp(sole-5f-hipY,1f,reach-.01f);
        float maxForward=Mathf.Sqrt(Mathf.Max(.001f,reach*reach-dy*dy));
        float dz=Mathf.Clamp(draw.advance-hipZ,-maxForward,maxForward);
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
        float y=PixelStrideHipAt(phase,run),z=Mathf.Lerp(.15f,1.12f,run);
        y=PixelSupportedHip(PixelSupportedHip(y,z,a),z,b);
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
        int reach=Mathf.RoundToInt(Mathf.Lerp(2f,6f,xView));
        int sole=Mathf.RoundToInt(leg.sole+leg.ankle.x*yView);
        int toe=sole+(leg.planted?0:Mathf.RoundToInt(leg.toe*(.41f+.59f*xView)));
        x=ankle.x;
        p.P(pxInk,x-3,ankle.y-2,x+2,ankle.y-2,x+2+reach,toe-3,x+2+reach,toe,
            x-2,sole,x-4,sole-2);
        p.P(near?pxSteel:pxSteelDark,x-2,ankle.y-1,x+1,ankle.y-1,x+1+reach,toe-3,
            x+1+reach,toe-1,x-2,sole-1,x-3,sole-2);
        p.Set(x+reach,toe-3,near?pxSilver:pxCool);
    }

    static void DrawPlayableStride(WalkerPixels p,int direction,float angle,float phase,float run)
    {
        SolvePixelStride(phase,run,out var far,out var near);
        float radians=angle*Mathf.Deg2Rad;
        float xView=Mathf.Max(.045f,Mathf.Sin(radians)),yView=.30f*Mathf.Cos(radians);
        int lane=Mathf.RoundToInt(Mathf.Lerp(6,3,xView));
        bool profile=direction==2,rear=direction>=3;
        int origin=pixelW/2-3;
        float lean=Mathf.Lerp(.75f,7.1f,run);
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
