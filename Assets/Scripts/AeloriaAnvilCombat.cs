using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum AnvilBlow { Rush, Breaker, Fault, Crown, Bite, Spit, Leap, Tremor, Lances, Orbit, Gravity, Judgment }
    static readonly AnvilBlow[][] anvilCombos={
        new[]{AnvilBlow.Rush,AnvilBlow.Breaker,AnvilBlow.Fault,AnvilBlow.Crown,AnvilBlow.Breaker},
        new[]{AnvilBlow.Leap,AnvilBlow.Bite,AnvilBlow.Spit,AnvilBlow.Tremor,AnvilBlow.Rush,AnvilBlow.Bite},
        new[]{AnvilBlow.Lances,AnvilBlow.Orbit,AnvilBlow.Judgment,AnvilBlow.Breaker},
        new[]{AnvilBlow.Gravity,AnvilBlow.Judgment,AnvilBlow.Lances,AnvilBlow.Leap,AnvilBlow.Orbit,AnvilBlow.Fault}
    };
    sealed class AnvilZone {
        public LineRenderer rim,clock;
        public Vector3 center,dir;
        public float r,halfLength,inner;
        public bool Contains(Vector3 p){
            var d=p-center;d.y=0;
            if(halfLength>0)return Mathf.Abs(Vector3.Dot(d,dir))<=halfLength&&Mathf.Abs(Vector3.Dot(d,Vector3.Cross(dir,Vector3.up)))<=r;
            return d.sqrMagnitude>=inner*inner&&d.sqrMagnitude<=r*r;
        }
    }
    readonly AnvilZone[] zones=new AnvilZone[9];
    AnvilBlow blow;
    int zoneCount;
    float titanImpact;
    Vector3 landing,launch;
    void ClearAnvilWarnings(){
        for(int i=0;i<zoneCount;i++)zones[i].rim.enabled=zones[i].clock.enabled=false;
        zoneCount=0;
    }
    LineRenderer ironWarning=>zones[0]?.rim;
    void Zone(Vector3 at,float radius,float inner=0,Vector3 axis=default,float half=0){
        int index=zoneCount++;
        if(zones[index]==null){
            var rim=MakeRing(anvilRoot,"Anvil / strike perimeter");
            var clock=MakeRing(anvilRoot,"Anvil / rising fuse");
            rim.widthMultiplier=.16f;clock.widthMultiplier=.093f;
            SetRing(rim,new Color(1,.075f,.015f));SetRing(clock,new Color(1,.83f,.21f));
            zones[index]=new AnvilZone{rim=rim,clock=clock};
        }
        var z=zones[index];at.y=AnvilCenter.y+.097f;
        z.center=at;z.dir=axis;z.r=radius;z.inner=inner;z.halfLength=half;
        for(int k=0;k<2;k++){
            var l=k==0?z.rim:z.clock;
            l.enabled=true;l.transform.position=at;l.transform.rotation=half>0?Quaternion.LookRotation(axis):Quaternion.identity;
            l.transform.localScale=Vector3.one;
            l.positionCount=half>0?4:64;
            for(int j=0;j<l.positionCount;j++)l.SetPosition(j,half>0?new Vector3(j<2?-radius:radius,0,j==1||j==2?half:-half):
                Wheel(j*Mathf.PI/32)*(l==z.clock&&inner>0?inner:radius));
        }
    }
    void WindAnvil(Vector3 p,Vector3 d,float distance){
        var seq=anvilCombos[ironOverdrive?3:form];
        blow=seq[ironPattern++%seq.Length];
        if(distance>9&&(blow==AnvilBlow.Bite||blow==AnvilBlow.Breaker))blow=form==0?AnvilBlow.Rush:AnvilBlow.Leap;
        var mark=walker.position;mark.y=p.y;
        launch=landing=p;
        float duration=1.32f;
        Vector3 Rot(float a)=>Quaternion.Euler(0,a,0)*d;
        void Lane(Vector3 v,float range,float halfWidth)=>Zone(p+v*range*.5f,halfWidth,0,v,range*.5f);
        ironHammer=false;
        switch(blow){
            case AnvilBlow.Rush:
                ironMove="IRON CHARGE   /   STEP ASIDE";
                landing=AnvilPoint(p+d*Mathf.Min(24,distance+3));
                Lane(d,FlatDistance(landing,p)+1,form==1?2.4f:1.53f);break;
            case AnvilBlow.Breaker:
                ironMove="CROWN BREAKER   /   PARRY";
                ironHammer=true;duration=.96f;Zone(p+d*1.43f,2.56f);break;
            case AnvilBlow.Fault:
                ironMove="FIVE FAULTS   /   SLIP BETWEEN";
                for(int j=-2;j<=2;j++)Lane(Rot(24*j),29,1.12f);break;
            case AnvilBlow.Crown:
                ironMove="THORN CROWN   /   CLOSE IN";Zone(p,17,5.6f);duration=1.93f;break;
            case AnvilBlow.Bite:
                ironMove="GNAW   /   PARRY OR FLANK";ironHammer=true;duration=.93f;Zone(p+d*3.4f,3.5f);break;
            case AnvilBlow.Spit:
                ironMove="CINDER BROOD   /   LEAVE THE NEST";
                Zone(mark,2.53f);for(int j=0;j<6;j++)Zone(mark+Rot(j*60)*6,2.05f);duration=1.55f;break;
            case AnvilBlow.Leap:
                ironMove="SKYFALL   /   DODGE THE LANDING";landing=AnvilPoint(mark);Zone(landing,4.66f);duration=1.58f;break;
            case AnvilBlow.Tremor:
                ironMove="HUNGER RINGS   /   FIND THE GAP";Zone(p,7,2.7f);Zone(p,16,10);duration=1.76f;break;
            case AnvilBlow.Lances:
                ironMove="CATHEDRAL LANCES   /   SIDESTEP";
                for(int j=-2;j<=2;j++)Zone(mark+Rot(90)*j*6,1.46f,0,d,21);break;
            case AnvilBlow.Orbit:
                ironMove="ECLIPSE   /   LEAVE THE CROSS";
                Zone(mark,1.85f,0,d,27);Zone(mark,1.85f,0,Rot(90),27);break;
            case AnvilBlow.Gravity:
                ironMove="GRAVITY WELL   /   RUN OUT";
                body.Move(Vector3.ClampMagnitude(p-mark,3));
                Zone(walker.position,5.1f);duration=1.69f;break;
            case AnvilBlow.Judgment:
                ironMove="JUDGMENT   /   BETWEEN THE RAYS";
                for(int j=0;j<8;j++)Lane(Rot(45*j),36,1.56f);
                duration=1.62f;break;
        }
        ironFoe.pending=true;
        ironFoe.warm=ironFoe.windMax=duration+(iron.nia==3?.29f:0);
    }
    static Vector3 AnvilPoint(Vector3 p){
        var offset=p-AnvilCenter;offset.y=0;
        return AnvilCenter+Vector3.ClampMagnitude(offset,32)+Vector3.up*.06f;
    }
    void TickIronDuel(float dt){
        var e=ironFoe;
        if(e==null)return;
        TickTetherStatuses(e,dt);
        e.hit=Mathf.Max(0,e.hit-dt);e.guardStagger=Mathf.Max(0,e.guardStagger-dt);
        titanImpact=Mathf.Max(0,titanImpact-dt*3);
        e.recover=Mathf.Max(0,e.recover-dt);
        var p=e.root.position;var v=walker.position-p;v.y=0;
        var d=v.sqrMagnitude>.01f?v.normalized:e.root.forward;
        float distance=v.magnitude;
        if(!e.pending){
            if(zoneCount!=0)ClearAnvilWarnings();
            bool moving=e.guardStagger<=0&&distance>(form==1?3.25f:1.96f)&&e.tetherRootLeft<=0;
            AnimateTitan(0,titanImpact,moving?1:0);
            e.root.rotation=Quaternion.Slerp(e.root.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-dt*8));
            if(e.guardStagger>0)return;
            if(moving)e.root.position=AnvilPoint(p+d*(dt*(form==1?6.2f:4.6f)*(e.tetherChillLeft>0?.48f:1)));
            if(e.recover<=0)WindAnvil(p,d,distance);
            return;
        }
        e.warm=Mathf.Max(0,e.warm-dt);
        float time=1-e.warm/e.windMax;
        AnimateTitan(Mathf.Sin(time*1.95f),0,0);
        if(blow==AnvilBlow.Leap||blow==AnvilBlow.Rush){
            float fly=blow==AnvilBlow.Leap?Mathf.SmoothStep(0,1,time):Mathf.InverseLerp(.78f,1,time);
            e.root.position=Vector3.Lerp(launch,landing,fly);
            if(blow==AnvilBlow.Leap)e.rig.position+=Vector3.up*(Mathf.Sin(time*Mathf.PI)*(form==1?5.7f:3.8f));
        }
        for(int i=0;i<zoneCount;i++){
            var z=zones[i];
            if(z.inner>0)continue;
            z.clock.transform.localScale=new Vector3(time,1,z.halfLength>0?1:time);
        }
        if(e.warm>0)return;
        bool hit=false;
        for(int i=0;i<zoneCount;i++){
            var z=zones[i];hit|=z.Contains(walker.position);
            var ink=form==1?BossInk.Ichor:form==2?BossInk.Sorcery:BossInk.Ember;
            if(z.halfLength>0){
                for(int j=-2;j<=2;j++)BossBurst(z.center+z.dir*(j*.45f*z.halfLength),z.r,ink,.045f,4);
            }else BossBurst(z.center,z.r,ink,.22f,16);
        }
        if(blow==AnvilBlow.Leap||blow==AnvilBlow.Rush)e.root.position=landing;
        ClearAnvilWarnings();titanImpact=1;
        e.pending=false;e.recover=ironOverdrive?.86f:1.21f;
        AnimateTitan(0,1,0);PlayDefenseSound(0,e.root.position);
        if(hit)ApplyWalkerHarm(e,form==2?(ironOverdrive?36:28)*(iron.iri==3?.75f:1):17+iron.rank*2,ironHammer);
    }
 }
}
