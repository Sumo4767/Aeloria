using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float WardChargeLimit=8.8f,WardChargeSeconds=.54f,WardChargeRadius=1.04f;
    const float WardBloomHalfWidth=.77f,WardBloomSeconds=.61f;
    const float WardVolleySeconds=1.80f,WardAmberSpeed=16.8f,WardAmberRange=17f;
    static readonly Color WardBriar=new(.57f,.93f,.66f),WardBloom=new(.82f,.57f,1f);
    static readonly Color WardShard=new(1f,.68f,.27f),WardShardHot=new(1f,.92f,.68f);
    static readonly float[] WardPulseAt={.045f,.26f,.49f};
    readonly System.Random wardTactics=new();
    readonly LineRenderer[] wardBloomLines=new LineRenderer[2],wardAmberLines=new LineRenderer[3];
    readonly Vector3[] wardBloomA=new Vector3[2],wardBloomB=new Vector3[2];
    readonly Vector3[] wardAmberAt=new Vector3[3],wardAmberAim=new Vector3[3];
    readonly float[] wardAmberFlight=new float[3];
    LineRenderer wardChargeLeft,wardChargeRight;
    RootwardenMove wardLastMove;
    Vector3 wardAmberOrigin;
    float wardReleaseSpan=.33f,wardChargeDistance;
    int wardAmberFired;
    bool wardExtraHit;

    // Exclude the previous move, and only draw from moves that make sense *here*.
    // Weights overlap in each spacing band so the same dodge never predicts the next attack.
    static RootwardenMove ChooseWardMove(float distance,bool second,RootwardenMove last,float sample,float runway){
        if(float.IsNaN(distance)||distance<0)return RootwardenMove.None;
        float total=0;
        for(int i=1;i<=(int)RootwardenMove.AmberFault;i++){
            var move=(RootwardenMove)i;
            if(move!=last)total+=WardMoveWeight(move,distance,second,runway);
        }
        if(total<=0)return RootwardenMove.None;
        float pick=Mathf.Clamp(sample,0,.999999f)*total;
        for(int i=1;i<=(int)RootwardenMove.AmberFault;i++){
            var move=(RootwardenMove)i;
            if(move==last)continue;
            float weight=WardMoveWeight(move,distance,second,runway);
            if(weight<=0)continue;
            if(pick<weight)return move;
            pick-=weight;
        }
        return RootwardenMove.None;
    }
    static float WardMoveWeight(RootwardenMove move,float d,bool second,float runway){
        switch(move){
            case RootwardenMove.StoneSweep: return d<=4.32f?(d<2.6f?5f:3.9f):0;
            case RootwardenMove.Shackle: return d>=.4f&&d<=8.60f?(d>=4.1f?3.1f:1.50f):0;
            case RootwardenMove.RootEruption: return second&&d>=2.9f&&d<=14f?(d>=6?3.1f:1.74f):0;
            case RootwardenMove.BriarCharge: return d>=3.6f&&d<=10.05f&&runway>=Mathf.Min(d+.35f,7.95f)?(d>=5.2f?4.15f:2.4f):0;
            case RootwardenMove.CageBloom: return second&&d>=2.8f&&d<=10.6f?(d<=7.4f?3.75f:2.75f):0;
            case RootwardenMove.AmberVolley: return d>=(second?4.9f:6.55f)&&d<=15.2f?(d>=8.5f?4.1f:2.55f):0;
            case RootwardenMove.KeystoneDrop: return second&&d>=3.9f&&d<=8.55f&&runway>=d-.18f?3.85f:0;
            case RootwardenMove.AmberFault: return second&&d>=3.25f&&d<=12.50f?(d>=6.8f?4.2f:2.95f):0;
            default: return 0;
        }
    }
    Vector3 ClampWardFoot(Vector3 p){
        p.x=Mathf.Clamp(p.x,wardCenter.x-12.25f,wardCenter.x+12.25f);
        p.z=Mathf.Clamp(p.z,wardCenter.z-8.4f,wardCenter.z+13.45f);
        return p;
    }
    float WardRunway(Vector3 from,Vector3 direction){
        float DistanceToEdge(float origin,float delta,float low,float high)=>
            delta>.0001f?(high-origin)/delta:delta<-.0001f?(low-origin)/delta:float.PositiveInfinity;
        float limit=Mathf.Min(WardChargeLimit,
            DistanceToEdge(from.x,direction.x,wardCenter.x-12.25f,wardCenter.x+12.25f),
            DistanceToEdge(from.z,direction.z,wardCenter.z-8.40f,wardCenter.z+13.45f));
        if(limit<=.05f)return 0;
        if(Physics.SphereCast(from+Vector3.up*.91f,.77f,direction,out var wall,limit,
           Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))limit=Mathf.Max(0,wall.distance-.12f);
        return limit;
    }
    static float WardLineOffset(Vector3 a,Vector3 b,Vector3 target){
        var d=b-a;d.y=0;
        var p=target-a;p.y=0;
        float t=Mathf.Clamp01(Vector3.Dot(p,d)/Mathf.Max(d.sqrMagnitude,.00001f));
        return (p-d*t).sqrMagnitude;
    }
    static bool WardBloomContains(Vector3 a,Vector3 b,Vector3 feet)=>
        Mathf.Abs(feet.y-a.y)<=1.30f&&WardLineOffset(a,b,feet)<=WardBloomHalfWidth*WardBloomHalfWidth;

    bool StartExtraWard(RootwardenMove move,Vector3 heading){
        if((int)move<(int)RootwardenMove.BriarCharge)return false;
        wardExtraHit=false;wardAmberFired=0;
        var side=Vector3.Cross(Vector3.up,heading);
        if(move==RootwardenMove.BriarCharge){
            float distance=FlatDistance(wardFrom,walker.position);
            wardChargeDistance=Mathf.Min(distance+1.11f,WardRunway(wardFrom,heading));
            wardWind=wardWindMax=wardSecond?.93f:1.05f;
            wardChargeLeft??=WardStroke("Rootwarden / Briar Charge left tusks",8);
            wardChargeRight??=WardStroke("Rootwarden / Briar Charge right tusks",8);
            PlayDefenseSound(3,wardFrom+Vector3.up*1.30f);
        }else if(move==RootwardenMove.CageBloom){
            wardWind=wardWindMax=1.34f;
            var point=walker.position;
            point.y=wardCenter.y+.045f;
            bool toRight=Vector3.Dot(point-wardCenter,side)<0f;
            for(int i=0;i<2;i++){
                var at=point+side*(i==0?0:toRight?3.24f:-3.24f);
                wardBloomA[i]=ClampWardFoot(at-heading*3.05f);
                wardBloomB[i]=ClampWardFoot(at+heading*3.24f);
                wardBloomLines[i]??=WardStroke("Rootwarden / Cage Bloom root "+i,13);
            }
            AeloriaCastSound(2);
        }else{
            wardWind=wardWindMax=1.23f;
            wardAmberOrigin=wardFrom+heading*.53f+Vector3.up*1.73f;
            var direct=(walker.position+Vector3.up*.98f-wardAmberOrigin).normalized;
            for(int i=0;i<3;i++){
                wardAmberAt[i]=wardAmberOrigin;
                wardAmberAim[i]=Quaternion.AngleAxis(i==0?0:i==1?-10.8f:10.8f,Vector3.up)*direct;
                wardAmberFlight[i]=0;
                wardAmberLines[i]??=WardStroke("Rootwarden / Amber Volley shard "+i,6);
            }
            AeloriaCastSound(0);
        }
        PaintExtraWard(0,false);
        return true;
    }
    bool ReleaseExtraWard(){
        if((int)wardMove<(int)RootwardenMove.BriarCharge)return false;
        float recover;
        if(wardMove==RootwardenMove.BriarCharge){
            wardReleaseSpan=WardChargeSeconds;recover=.85f;
            PlayDefenseSound(0,wardFrom+Vector3.up*1.16f);
        }else if(wardMove==RootwardenMove.CageBloom){
            wardReleaseSpan=WardBloomSeconds;recover=1.12f;
            AeloriaCastSound(1);
        }else{
            wardReleaseSpan=WardVolleySeconds;recover=.63f;
        }
        wardRelease=wardReleaseSpan;wardRecover=wardReleaseSpan+recover;
        return true;
    }
    bool TickExtraWard(Adversary foe,float elapsed,float dt){
        if((int)wardMove<(int)RootwardenMove.BriarCharge)return false;
        float phase=Mathf.Clamp01(elapsed/Mathf.Max(.001f,wardReleaseSpan));
        if(wardMove==RootwardenMove.BriarCharge){
            // The movement and hit both follow the lane locked during the tell.
            float dist=wardChargeDistance*Mathf.SmoothStep(0,1,phase);
            Vector3 from=foe.root.position,to=ClampWardFoot(wardFrom+wardAxis*dist);
            bool contact=!wardExtraHit&&Mathf.Abs(walker.position.y-from.y)<1.28f
                &&WardLineOffset(from,to,walker.position)<=WardChargeRadius*WardChargeRadius&&WardLine(from,walker.position);
            if(contact){
                wardExtraHit=true;
                HurtWalker(foe,wardSecond?25f:22f);
                if(wardBoss!=foe||!foe.root||!foe.root.gameObject.activeSelf)return true;
                if(foe.guardStagger>0){wardRiposte=true;AbortWardMove(foe);return true;}
            }
            foe.root.position=to;
        }else if(wardMove==RootwardenMove.CageBloom){
            bool active=phase>=.28f&&phase<=.81f;
            if(active&&!wardExtraHit){
                for(int i=0;i<wardBloomA.Length;i++){
                    if(!WardBloomContains(wardBloomA[i],wardBloomB[i],walker.position))continue;
                    wardExtraHit=true;ApplyWalkerHarm(foe,22f,false);break;
                }
            }
        }else{
            for(int i=0;i<3;i++){
                if((wardAmberFired&(1<<i))==0&&elapsed>=WardPulseAt[i]){
                    wardAmberFired|=1<<i;wardAmberFlight[i]=WardAmberRange;
                    BossBurst(wardAmberAt[i],0f,BossInk.Amber,.31f,12,wardAmberAim[i],37f);
                    AeloriaCastSound(i==0?0:1);
                }
                if(wardAmberFlight[i]<=0)continue;
                float step=Mathf.Min(dt*WardAmberSpeed,wardAmberFlight[i]);
                Vector3 a=wardAmberAt[i],axis=wardAmberAim[i];
                bool blocked=Physics.SphereCast(a,.15f,axis,out var wall,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                var b=a+axis*(blocked?Mathf.Max(0,wall.distance-.016f):step);
                if(!wardExtraHit&&WardShardContact(a,b,walker.position)&&
                    !Physics.Linecast(a,walker.position+Vector3.up*.97f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                    wardExtraHit=true;wardAmberFlight[i]=0;
                    ApplyWalkerHarm(foe,wardSecond?19f:16f,false);
                    if(wardBoss!=foe||!foe.root||!foe.root.gameObject.activeSelf)return true;
                    continue;
                }
                wardAmberAt[i]=b;wardAmberFlight[i]=blocked?0:Mathf.Max(0,wardAmberFlight[i]-step);
            }
        }
        PaintExtraWard(phase,true);
        return true;
    }
    static bool WardShardContact(Vector3 a,Vector3 b,Vector3 feet){
        var v=b-a;var w=feet-a;
        float fraction=Mathf.Clamp01((v.x*w.x+v.z*w.z)/Mathf.Max(.00001f,v.x*v.x+v.z*v.z));
        var off=Vector3.LerpUnclamped(a,b,fraction)-feet;
        float vertical=off.y-Mathf.Clamp(off.y,.34f,1.56f);
        return off.x*off.x+off.z*off.z+vertical*vertical<=.48f*.48f;
    }
    void ClearExtraWard(){
        if(wardChargeLeft)wardChargeLeft.enabled=false;
        if(wardChargeRight)wardChargeRight.enabled=false;
        foreach(var line in wardBloomLines)if(line)line.enabled=false;
        for(int i=0;i<wardAmberFlight.Length;i++){
            wardAmberFlight[i]=0;
            if(wardAmberLines[i])wardAmberLines[i].enabled=false;
        }
    }

    bool PaintExtraWard(float phase,bool release){
        if((int)wardMove<(int)RootwardenMove.BriarCharge)return false;
        float t=Mathf.Clamp01(phase);
        if(wardMove==RootwardenMove.BriarCharge){
            PaintWardChargeRail(wardChargeLeft,-1,t,release);
            PaintWardChargeRail(wardChargeRight,1,t,release);
        }else if(wardMove==RootwardenMove.CageBloom){
            var side=Vector3.Cross(Vector3.up,wardAxis);
            for(int i=0;i<wardBloomLines.Length;i++){
                var line=wardBloomLines[i];line.enabled=true;
                for(int j=0;j<line.positionCount;j++){
                    float u=j/(line.positionCount-1f);
                    float height= (j%2==0?.13f:release?Mathf.Lerp(.51f,2.31f,Mathf.Sin(t*Mathf.PI)):.30f+t*.42f);
                    line.SetPosition(j,Vector3.Lerp(wardBloomA[i],wardBloomB[i],u)+Vector3.up*height+
                        side*(j%2==0?-.21f:.28f)*Mathf.Sin(u*Mathf.PI));
                }
                line.startWidth=line.endWidth=release?Mathf.Lerp(.20f,.04f,t):Mathf.Lerp(.024f,.11f,t);
                InkWard(line,Color.Lerp(WardBloom,WardWhite,release?1-t:t*.40f));
            }
        }else{
            for(int i=0;i<wardAmberLines.Length;i++){
                var line=wardAmberLines[i];
                bool fired=(wardAmberFired&(1<<i))!=0;
                line.enabled=!fired||wardAmberFlight[i]>0f;
                if(!line.enabled)continue;
                var d=wardAmberAim[i];var side=Vector3.Cross(Vector3.up,d).normalized;
                float orb=release?1f:Mathf.SmoothStep(.24f,.84f,t);
                Vector3 tip=fired?wardAmberAt[i]:wardAmberOrigin+wardAmberAim[i]*(.51f+Mathf.Abs(i-1)*.16f)+side*(i-1)*.21f;
                Vector3 heel=tip-d*(orb*(fired?1.02f:.53f));
                line.SetPosition(0,heel);
                line.SetPosition(1,tip+side*.17f*orb-Vector3.up*.12f*orb);
                line.SetPosition(2,tip+d*.31f*orb);
                line.SetPosition(3,tip-side*.17f*orb+Vector3.up*.12f*orb);
                line.SetPosition(4,heel);
                line.SetPosition(5,tip+d*.31f*orb);
                line.startWidth=fired?.090f:.033f+orb*.024f;line.endWidth=line.startWidth*.40f;
                InkWard(line,Color.Lerp(WardShard,WardShardHot,fired?1f:orb*.59f));
            }
        }
        return true;
    }
    void PaintWardChargeRail(LineRenderer line,int sign,float t,bool release){
        line.enabled=true;
        var side=Vector3.Cross(Vector3.up,wardAxis);
        float near=release?Mathf.SmoothStep(0,1,t):0;
        for(int i=0;i<line.positionCount;i++){
            float u=i/(line.positionCount-1f);
            float along=Mathf.Lerp(near*.87f,1,u)*wardChargeDistance;
            Vector3 p=wardFrom+wardAxis*along+side*(sign*(i%2==0?1.01f:.76f));
            p.y=wardCenter.y+((i%2)==0?.71f:.28f)+u*.35f;
            line.SetPosition(i,p);
        }
        line.startWidth=line.endWidth=release?Mathf.Lerp(.14f,.025f,t):Mathf.Lerp(.024f,.077f,t);
        InkWard(line,Color.Lerp(WardBriar,WardWhite,release?1-t:t*.47f));
    }
 }
}
