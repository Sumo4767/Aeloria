using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    // Art only. These beats are sampled by the existing dodge clock, not by a
    // second timer; collision, motion, invulnerability, and echoes are unchanged.
    readonly struct DashPose
    {
        public readonly float hips, drop, lean, lead, leadLift, leadPitch, trail, trailLift, trailPitch;
        public readonly int reach, handBack, cape, wave;
        public DashPose(float hips,float drop,float lean,float lead,float leadLift,float leadPitch,
            float trail,float trailLift,float trailPitch,int reach,int handBack,int cape,int wave)
        {
            this.hips=hips;this.drop=drop;this.lean=lean;this.lead=lead;this.leadLift=leadLift;this.leadPitch=leadPitch;
            this.trail=trail;this.trailLift=trailLift;this.trailPitch=trailPitch;
            this.reach=reach;this.handBack=handBack;this.cape=cape;this.wave=wave;
        }
        public static DashPose Blend(DashPose a,DashPose b,float t)
        {
            float L(float x,float y)=>Mathf.Lerp(x,y,t);
            int R(int x,int y)=>Mathf.RoundToInt(L(x,y));
            return new DashPose(L(a.hips,b.hips),L(a.drop,b.drop),L(a.lean,b.lean),L(a.lead,b.lead),
                L(a.leadLift,b.leadLift),L(a.leadPitch,b.leadPitch),L(a.trail,b.trail),L(a.trailLift,b.trailLift),
                L(a.trailPitch,b.trailPitch),R(a.reach,b.reach),R(a.handBack,b.handBack),R(a.cape,b.cape),R(a.wave,b.wave));
        }
    }

    static readonly DashPose[] dashPoses={
        new(-3, 8, 1,  7, 0,  0,-10,0, 0, 2, 3, 7, 1), // coil over the grounded feet
        new(-1, 7, 8,  9, 7, -5,-14,3, 3,11, 7,14,-2), // rear toe punches the ground
        new( 3, 5,15, 14,12, -2,-18,6, 5,15,15,24,-5), // low launch, blade trails
        new( 5, 4,16, 18,10,  1,-16,9, 3,12,18,29,-4), // airborne extension
        new( 5, 7,13, 20, 6, -4,-11,9, 3, 9,15,25,-1), // prepare the forward heel catch
        new( 3,10, 8, 17, 0, -3, -6,6, 2, 8, 9,20, 2), // impact, chest checks forward
        new( 1, 6, 4, 12, 0,  0, -3,1, 1, 4, 6,14, 3), // trailing foot gathers under the hips
        new( 0, 2, 1,  6, 0,  0, -4,0, 0, 2, 2, 8, 1)  // rise directly into stance
    };
    static readonly float[] dashPoseCenters={0f,.12f,.22f,.36f,.53f,.69f,.84f,1f};

    static DashPose SmoothDashPose(float progress)
    {
        int i=0;
        while(i+2<dashPoseCenters.Length&&progress>=dashPoseCenters[i+1])i++;
        return DashPose.Blend(dashPoses[i],dashPoses[i+1],
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(dashPoseCenters[i],dashPoseCenters[i+1],progress)));
    }

    const float DashFemur=15.85f,DashShin=15.10f;
    static Vector2 DashKnee(Vector2 hip,ref Vector2 ankle)
    {
        var axis=ankle-hip;
        float len=Mathf.Clamp(axis.magnitude,1f,DashFemur+DashShin-.30f);
        axis.Normalize();
        ankle=hip+axis*len;
        float along=(DashFemur*DashFemur-DashShin*DashShin+len*len)/(2f*len);
        return hip+axis*along+new Vector2(axis.y,-axis.x)*Mathf.Sqrt(Mathf.Max(0,DashFemur*DashFemur-along*along));
    }

    static void DrawDashLeg(WalkerPixels p,int origin,int lane,float hx,float hy,float z,float lift,float pitch,
        float xView,float yView,bool near)
    {
        var hip=new Vector2(hx,hy);
        var ankle=new Vector2(z,pixelBaseline-5f-lift);
        var knee=DashKnee(hip,ref ankle);
        var h=PixelProjectJoint(origin,hip.y,hip.x,xView,yView,lane);
        var k=PixelProjectJoint(origin,knee.y,knee.x,xView,yView,lane);
        var a=PixelProjectJoint(origin,ankle.y,ankle.x,xView,yView,lane);
        PixelJointBar(p,h,k,near?4:3,3,near,true);
        PixelJointBar(p,k,a,3,2,near);
        p.P(pxInk,k.x-3,k.y,k.x-1,k.y-3,k.x+2,k.y-3,k.x+4,k.y,k.x+2,k.y+3,k.x-2,k.y+2);
        p.P(near?pxSteel:pxSteelDark,k.x-2,k.y,k.x,k.y-2,k.x+2,k.y-1,k.x+3,k.y,k.x+1,k.y+2);
        p.Set(k.x+1,k.y-1,near?pxCool:pxSteel);
        int toeX=a.x+Mathf.RoundToInt(Mathf.Lerp(3,9,xView));
        int heelY=Mathf.RoundToInt(a.y+5f);
        int toeY=heelY+Mathf.RoundToInt(pitch*Mathf.Lerp(.28f,1f,xView));
        p.P(pxInk,a.x-3,a.y-2,a.x+2,a.y-1,toeX,toeY-3,toeX+1,toeY,a.x-3,heelY);
        p.P(near?pxSteel:pxSteelDark,a.x-2,a.y-1,a.x+1,a.y,toeX-1,toeY-3,toeX,toeY-1,a.x-2,heelY-1);
        p.Set(toeX-2,toeY-3,near?pxSilver:pxCool);
    }

    static void DrawDashMotion(WalkerPixels p,int direction,int frame)
    {
        var t=dashPoses[frame];
        bool rear=direction>=3,side=direction==2;
        float xView=side?1f:direction==1||direction==3?.76f:.25f;
        float yView=direction==0?.28f:direction==1?.19f:direction==3?-.19f:direction==4?-.28f:0f;
        int lane=side?3:6,origin=pixelW/2-5;
        int hipY=56+Mathf.RoundToInt(t.drop);
        int shoulderY=hipY-24+Mathf.RoundToInt(t.lean*.25f);
        int torso=origin+Mathf.RoundToInt((t.hips+t.lean)*xView);
        int spread=side?4:7;
        var s0=new PxJoint(torso-spread,shoulderY+2);
        var s1=new PxJoint(torso+spread,shoulderY+2);
        int X(float n)=>Mathf.RoundToInt(n*xView);
        var e0=new PxJoint(s0.x+X(t.reach*.56f-3),s0.y+10);
        var g0=new PxJoint(s0.x+X(t.reach),s0.y+(frame==5?10:13));
        var e1=new PxJoint(s1.x-X(t.handBack*.49f),s1.y+10);
        var g1=new PxJoint(s1.x-X(t.handBack),s1.y+15);
        if(!rear)PixelMotionMantle(p,torso-3,shoulderY+1,t.cape,t.wave,direction,true);
        if(rear)PixelKnightBlade(p,g1.x,g1.y,4,frame,direction);
        DrawDashLeg(p,origin,-lane,t.hips,hipY,t.trail,t.trailLift,t.trailPitch,xView,yView,false);
        DrawDashLeg(p,origin,lane,t.hips,hipY,t.lead,t.leadLift,t.leadPitch,xView,yView,true);
        PixelSetArm(p,s0,e0,g0,false);
        PixelKnightTorso(p,torso,shoulderY,direction,rear,X(t.lean));
        if(rear)PixelMotionMantle(p,torso+1,shoulderY+1,t.cape,t.wave,direction,true);
        PixelKnightHead(p,torso+(side?2:1)+X(t.lean*.29f),shoulderY-11,direction);
        if(!rear)PixelKnightBlade(p,g1.x,g1.y,4,frame,direction);
        PixelSetArm(p,s1,e1,g1,true);
    }

    void PoseDashMotion3D(WalkerVisual v)
    {
        if(dodge<=0f)return;
        float progress=1f-dodge/DashDuration;
        var p=SmoothDashPose(progress);
        v.pelvis.localPosition=new Vector3(0f,.975f-p.drop*.023f,p.hips*.017f);
        v.pelvis.localRotation=Quaternion.Euler(p.lean*.92f,-6f,0f);
        v.chest.localRotation=Quaternion.Euler(p.lean*1.35f,-9f,0f);
        v.head.localRotation=Quaternion.Euler(-p.lean*1.26f,5f,0f);
        for(int i=0;i<2;i++){
            int s=i*2-1;bool front=i==1;
            var hip=v.pelvis.localPosition+v.pelvis.localRotation*new Vector3(s*.132f,0,0);
            PoseWalkerLeg(v,i,hip,new Vector3(s*.174f,.121f+(front?p.leadLift:p.trailLift)*.022f,
                (front?p.lead:p.trail)*.024f),(front?p.leadPitch:p.trailPitch)*5f);
            v.shoulder[i].localRotation=Quaternion.Euler(front?26f+p.handBack*2.0f:-31f-p.reach*4.0f,
                front?10f:-7f,s*10f);
            v.elbow[i].localRotation=Quaternion.Euler(front?-37f:-58f,0f,0f);
        }
        v.focus.localRotation=Quaternion.Euler(9f,5f,Mathf.Lerp(8f,-48f,Mathf.Clamp01(p.handBack/18f)));
        PoseWalkerCloth(v,combatClock,p.cape/19f,p.wave*.085f);
    }
 }
}
