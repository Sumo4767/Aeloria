using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float TargetLockAcquire=21f,TargetLockRetain=26f,TargetLockCoverGrace=.65f;
    Adversary hostileTargetLock;
    float targetLockCoverTime;
    bool targetLockClear;
    Vector3 targetLockFraming;

    static int TargetLockArea(Vector3 p){
        if(InArcOneRootwarden(p))return 1;
        if(InArcOneUnderkeep(p))return 2;
        if(InAnvil(p))return 7;
        if(InVeridiaApproach(p))return 3;
        if(InAeloriaHouseInterior(p))return 4;
        if(InCharterlightCampusXZ(p.x,p.z))return 5;
        if(InSolvathCivic(p))return 6;
        return 0;
    }
    static Vector3 TargetLockCenter(Adversary e){
        // Use the existing hurt anchors, not renderer bounds: enormous limbs,
        // VFX and tall scenery must not tilt the lens away from the arena.
        return TetherCenter(e)+Vector3.up*(e.type==Thread?.45f:e.type==ArcOneRootwardenType?.21f:.34f);
    }
    bool TargetLockCandidate(Adversary e,float range){
        if(!walker||!TetherTargetable(e)||e.health<=0)return false;
        int area=TargetLockArea(walker.position);
        if(area==4||area!=TargetLockArea(e.root.position))return false;
        var delta=e.root.position-walker.position;
        if(area==7)range=64;
        return Mathf.Abs(delta.y)<=7.5f&&delta.sqrMagnitude<=range*range;
    }
    bool TargetLockSight(Adversary e,Vector3 from)=>
        TetherWorldClear(from,TetherCenter(e))&&TetherWorldClear(from,TargetLockCenter(e));

    Adversary FindHostileTargetLock(){
        if(!storyCamera||!walker)return null;
        var eye=storyCamera.transform.position;
        var origin=walker.position+Vector3.up*1.25f;
        float weight=Mathf.Clamp(storyCamera.aspect/1.78f,.71f,1.7f);
        float best=float.PositiveInfinity;
        Adversary selected=null;
        for(int i=0;i<MeridianCombatTargetCount;i++){
            var e=MeridianCombatEnemy(i);
            if(!TargetLockCandidate(e,TargetLockAcquire))continue;
            var point=storyCamera.WorldToViewportPoint(TargetLockCenter(e));
            if(point.z<=.10f)continue;
            float x=(point.x-.5f)*weight,y=(point.y-.5f)*.85f;
            float center=x*x+y*y;
            if(center>.30f*.30f||point.x<=.04f||point.x>=.96f||point.y<=.04f||point.y>=.96f)continue;
            float merit=center+(e.root.position-walker.position).sqrMagnitude*.00013f;
            if(merit>=best||!TargetLockSight(e,origin)||!TetherWorldClear(eye,TargetLockCenter(e)))continue;
            selected=e;best=merit;
        }
        return selected;
    }
    void ClearHostileTargetLock(){
        hostileTargetLock=null;targetLockCoverTime=0;targetLockClear=false;
    }
    void OnTargetLockScreen(Screen next){
        if(next is Screen.Play or Screen.Pause or Screen.Settings or Screen.Map or Screen.Inventory or Screen.SwordSkills)return;
        ClearHostileTargetLock();targetLockFraming=Vector3.zero;
    }
    void TickHostileTargetLock(bool pressed,float dt){
        if(screen!=Screen.Play||!walker)return;
        if(HorseMounted||aeloriaSwimming){ClearHostileTargetLock();return;}
        if(pressed){
            if(hostileTargetLock!=null){ClearHostileTargetLock();return;}
            hostileTargetLock=FindHostileTargetLock();
        }
        if(hostileTargetLock==null)return;
        if(!TargetLockCandidate(hostileTargetLock,TargetLockRetain)){ClearHostileTargetLock();return;}
        targetLockClear=TargetLockSight(hostileTargetLock,walker.position+Vector3.up*1.25f);
        targetLockCoverTime=targetLockClear?0:targetLockCoverTime+dt;
        if(targetLockCoverTime>=TargetLockCoverGrace){ClearHostileTargetLock();return;}
        Vector3 delta=hostileTargetLock.root.position-walker.position;
        float xz=new Vector2(delta.x,delta.z).magnitude;
        // At overlap keep the last heading; the lock should not roll over on
        // every frame just because enemy feet cross the player's origin.
        float t=1-Mathf.Exp(-dt*9.5f);
        if(xz>.82f)yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,t);
        float wantedPitch=Mathf.Clamp(13.3f-delta.y*.74f,7f,20f);
        pitch=Mathf.Lerp(pitch,wantedPitch,1-Mathf.Exp(-dt*5));
    }
    Vector3 TargetLockCameraLead(float blend){
        if(screen!=Screen.Play)return targetLockFraming;
        if(hostileTargetLock!=null&&(!TargetLockCandidate(hostileTargetLock,TargetLockRetain)||HorseMounted||aeloriaSwimming))
            ClearHostileTargetLock();
        Vector3 goal=Vector3.zero;
        if(hostileTargetLock!=null){
            var delta=hostileTargetLock.root.position-walker.position;
            goal=Vector3.ClampMagnitude(new Vector3(delta.x,0,delta.z)*.26f,2.12f);
            goal.y=Mathf.Clamp(delta.y*.19f+.03f,-.32f,.48f);
        }
        targetLockFraming=Vector3.Lerp(targetLockFraming,goal,blend);
        return targetLockFraming;
    }
    bool TryTargetLockHeading(out Vector3 heading,bool requireSight=true){
        heading=Vector3.zero;
        if(screen!=Screen.Play||hostileTargetLock==null||!TargetLockCandidate(hostileTargetLock,TargetLockRetain)
          ||(requireSight&&!targetLockClear))return false;
        Vector3 delta=hostileTargetLock.root.position-walker.position;
        delta.y=0;
        if(delta.sqrMagnitude<(requireSight?.06f*.06f:.82f*.82f))return false;
        heading=delta.normalized;
        return true;
    }
    Adversary TargetLockForSpell(Vector3 origin,bool school){
        var enemy=hostileTargetLock;
        if(screen!=Screen.Play||!targetLockClear||!TargetLockCandidate(enemy,TargetLockRetain))return null;
        return TetherWorldClear(origin,school?SchoolDartCenter(enemy):TetherCenter(enemy))?enemy:null;
    }

    bool TryTargetLockViewport(out Vector3 p){
        p=default;
        if(screen!=Screen.Play||!storyCamera||!targetLockClear||!TargetLockCandidate(hostileTargetLock,TargetLockRetain))return false;
        var target=TargetLockCenter(hostileTargetLock);
        p=storyCamera.WorldToViewportPoint(target);
        return p.z>.12f&&p.x>.025f&&p.x<.975f&&p.y>.025f&&p.y<.975f&&
            TetherWorldClear(storyCamera.transform.position,target);
    }
    void DrawHostileTargetLock(){
        if(!TryTargetLockViewport(out var p))return;
        // A small, recessed amber bracket at the hurt anchor; no floating name
        // banner or large ring competing with the boss's attack tells.
        float x=Mathf.Round(aelW*p.x),y=Mathf.Round(aelH*(1-p.y));
        float r=11,len=5;
        var edge=new Color(.09f,.05f,.07f,.90f);
        var gold=new Color(1f,.79f,.52f,.96f);
        for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
            float a=x+sx*r,b=y+sy*r;
            float hx=sx<0?a:a-len,hy=sy<0?b:b-len;
            AelFill(hx-1,b-1,len+3,4,edge);AelFill(a-1,hy-1,4,len+3,edge);
            AelFill(hx,b,len+1,2,gold);AelFill(a,hy,2,len+1,gold);
        }
        AelFill(x-2,y-2,4,4,edge);AelFill(x-1,y-1,2,2,gold);
    }
 }
}
