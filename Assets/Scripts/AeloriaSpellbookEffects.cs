using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float SchoolSunRadius=4.15f, SchoolSunWind=.96f;
        struct SchoolThorn { public Vector3 p,dir; public float left; }
        readonly SchoolThorn[] schoolThorns=new SchoolThorn[3];
        readonly Adversary[] schoolFanHit=new Adversary[3],schoolSealHit=new Adversary[3];
        readonly Vector3[] schoolChain=new Vector3[3];
        Vector3 schoolSealPoint,schoolSunPoint,schoolWellPoint,schoolLanternPoint;
        float schoolSealLeft,schoolSunWait,schoolWellLeft,schoolLanternLeft,schoolChainLeft,schoolIronLeft;
        int schoolChainCount;
        Vector3 SchoolForward=>TryTargetLockHeading(out var facing)?facing:Quaternion.Euler(0,yaw,0)*Vector3.forward;
        static int schoolLampId=>Shader.PropertyToID("_AelSchoolLantern");
        Adversary SchoolAdversary(int i)=>MeridianCombatEnemy(i);
        static bool SchoolVisible(Vector3 a,Vector3 b)=>!Physics.Linecast(a,b,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);

        Adversary FindSchoolEnemy(Vector3 from,Vector3 forward,float max,float cone,Adversary omit=null)
        {
            var locked=omit==null?TargetLockForSpell(from,true):null;
            if(omit==null&&hostileTargetLock!=null)return locked!=null&&(SchoolDartCenter(locked)-from).sqrMagnitude<=max*max?locked:null;
            Adversary best=null;float merit=float.NegativeInfinity;
            for(int i=0;i<MeridianCombatTargetCount;i++)
            {
                var e=SchoolAdversary(i);
                if(e==omit||!SchoolDartTarget(e))continue;
                var aim=SchoolDartCenter(e);var d=aim-from;float length=d.magnitude;
                if(length<.05f||length>max)continue;
                d.y=0;
                float dot=Vector3.Dot(d.normalized,forward);
                float score=cone<-.99f?-length:(dot-.98f)*22-length*.07f;
                if(dot<cone||score<=merit||!SchoolVisible(from,aim))continue;
                best=e;merit=score;
            }
            return best;
        }
        void StaggerSchoolEnemy(Adversary e,float seconds,bool catchVaelen)
        {
            if(!SchoolDartTarget(e))return;
            // Vaelen's fight and mana windup remain readable: he shrugs off the field/stinging
            // darts, and Hush disrupts only his blade windup, not a mana cast or scripted yield.
            if(e.type==Vaelen)
            {
                if(!catchVaelen||!e.pending||e.manaWind)return;
                seconds=Mathf.Min(seconds,.27f);
                if(vaelenSpecials.TryGetValue(e,out var special)&&
                    (special.pose==VaelenSpecial.Gravehook||special.pose==VaelenSpecial.PaleVespers)){
                    ClearVaelenNewEffects(special);special.pose=VaelenSpecial.None;e.poseRelease=0;
                }
            }
            e.guardStagger=Mathf.Max(e.guardStagger,seconds);
            e.pending=false;e.warm=0;
        }

        bool TrySchoolGround(float range,out Vector3 point)
        {
            var p=walker.position;
            var origin=p+Vector3.up*1.14f;var heading=SchoolForward;
            float distance=range;
            if(range>0)
            {
                var e=FindSchoolEnemy(origin,heading,range,.92f);
                if(e!=null)
                {
                    var toward=e.root.position-p;toward.y=0;
                    distance=Mathf.Min(range,toward.magnitude);heading=toward.normalized;
                }
                if(Physics.SphereCast(origin,.11f,heading,out var wall,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    distance=Mathf.Max(.27f,wall.distance-.64f);
            }
            var q=p+heading*distance;
            if(Physics.Raycast(q+Vector3.up*2.05f,Vector3.down,out var floor,4.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
               &&floor.normal.y>=.67f&&SolvathCanRestore(floor.point+Vector3.up*.095f)
               &&(range<=0||SchoolVisible(origin,floor.point+Vector3.up*.55f)))
            {point=floor.point+Vector3.up*.075f;return true;}
            point=default;return false;
        }

        bool FindSchoolBlink(out Vector3 landing)
        {
            landing=walker.position;
            var p=landing;
            var d=Keyboard.current!=null?CameraRelativeMove(Keyboard.current):Vector3.zero;
            if(d.sqrMagnitude<.002f)d=SchoolForward;
            float radius=body.radius*.9f;
            Vector3 bottom=p+Vector3.up*(radius+.10f),top=p+Vector3.up*(body.height-radius-.04f);
            float reach=4.75f;
            if(Physics.CapsuleCast(bottom,top,radius,d,out var wall,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                reach=Mathf.Min(reach,wall.distance-.16f);
            for(float traveled=.37f;traveled<=reach+.003f;traveled+=.37f)
            {
                var q=p+d*traveled;q.y=landing.y;
                if(!Physics.Raycast(q+Vector3.up*1.02f,Vector3.down,out var floor,1.76f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                   ||floor.normal.y<.70f||Mathf.Abs(floor.point.y-landing.y)>.56f||Mathf.Abs(floor.point.y-p.y)>1.17f)break;
                var step=floor.point+Vector3.up*.11f;
                if(!SolvathCanRestore(step)||
                   Physics.CheckCapsule(step+Vector3.up*(radius+.02f),step+Vector3.up*(body.height-radius-.05f),radius,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;
                // Also sweep the actual rising/decreasing displacement between tested points.
                var rise=step-landing;
                if(rise.sqrMagnitude>.003f&&Physics.CapsuleCast(landing+Vector3.up*(radius+.095f),
                    landing+Vector3.up*(body.height-radius-.037f),radius*.98f,rise.normalized,out _,rise.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;
                landing=step;
            }
            return FlatDistance(landing,p)>.84f;
        }

        void CastSchoolAdvanced(int spell,Vector3 center,Vector3 landing)
        {
            if(spell==3)
            {
                schoolSealPoint=landing;schoolSealLeft=4.2f;System.Array.Clear(schoolSealHit,0,3);
                SchoolImpact(3,landing,false);
            }
            else if(spell==4)
            {
                SchoolTrace(center+Vector3.up*.92f,landing+Vector3.up*.92f,4);
                moveVelocity=Vector3.zero;
                SetWalker(landing);
                SchoolImpact(4,landing+Vector3.up*.63f,false);
            }
            else if(spell==5)
            {
                guardValue=Mathf.Min(GuardCapacity,guardValue+46f);
                guardBrokenLeft=Mathf.Min(guardBrokenLeft,.24f);guardRegenDelay=0;
                schoolIronLeft=.78f;SchoolImpact(5,center+Vector3.up*.79f,false);
            }
            else if(spell==6)
            {
                Vector3 from=center+Vector3.up*1.28f;
                var first=FindSchoolEnemy(from,SchoolForward,13.8f,.91f);
                schoolChain[0]=from;schoolChainCount=2;schoolChainLeft=.32f;
                if(first==null)
                {
                    schoolChain[1]=TrySchoolGround(8.3f,out var spot)?spot+Vector3.up*.55f:from+SchoolForward*3.3f;
                    SchoolImpact(6,schoolChain[1],false);return;
                }
                var impact=SchoolDartCenter(first);
                schoolChain[1]=impact;
                var next=FindSchoolEnemy(impact,SchoolForward,5.4f,-1,first);
                HitAdversary(first,AeloriaEcho.Magic.Storm,27f);StaggerSchoolEnemy(first,.25f,false);
                SchoolImpact(6,impact,false);
                if(next!=null&&screen==Screen.Play)
                {
                    schoolChain[2]=SchoolDartCenter(next);schoolChainCount=3;
                    HitAdversary(next,AeloriaEcho.Magic.Storm,18f);StaggerSchoolEnemy(next,.22f,false);
                    SchoolImpact(6,schoolChain[2],false);
                }
            }
            else if(spell==7)
            {
                var forward=SchoolForward;var origin=center+Vector3.up*.95f;
                SchoolTrace(origin,origin+forward*5.15f,7);
                for(int i=0;i<MeridianCombatTargetCount;i++)
                {
                    var e=SchoolAdversary(i);
                    if(!SchoolDartTarget(e))continue;
                    var aim=SchoolDartCenter(e);var d=aim-origin;d.y=0;
                    if(d.sqrMagnitude>36f||Vector3.Dot(d.normalized,forward)<.60f||!SchoolVisible(origin,aim))continue;
                    StaggerSchoolEnemy(e,.69f,true);
                    SchoolImpact(7,aim,false);
                }
            }
            else if(spell==8)
            {
                schoolLanternLeft=19f;schoolLanternPoint=center+new Vector3(.56f,1.97f,.18f);
            }
            else if(spell==9)
            {
                System.Array.Clear(schoolFanHit,0,3);
                var from=center+Vector3.up*1.09f;
                var aim=SchoolDartAim(from);
                for(int i=0;i<3;i++)
                {
                    var d=Quaternion.Euler(0,(i-1)*15.6f,0)*aim;
                    schoolThorns[i]=new SchoolThorn{p=from,dir=d,left=9.8f};
                }
            }
            else if(spell==10)
            {
                schoolWellPoint=landing;schoolWellLeft=5.8f;SchoolImpact(10,landing,false);
            }
            else if(spell==11)
            {
                schoolSunPoint=landing;schoolSunWait=SchoolSunWind;
            }
        }
        static bool RecordSchoolHit(Adversary[] list,Adversary hit)
        {
            for(int i=0;i<3;i++)if(list[i]==hit)return false;
            for(int i=0;i<3;i++)if(list[i]==null){list[i]=hit;return true;}
            return false;
        }

        void TickSchoolAdvanced(float dt)
        {
            if(dt<=0)return;
            if(schoolSealLeft>0)
            {
                schoolSealLeft=Mathf.Max(0,schoolSealLeft-dt);
                for(int i=0;i<MeridianCombatTargetCount&&screen==Screen.Play;i++)
                {
                    var e=SchoolAdversary(i);
                    if(!SchoolDartTarget(e))continue;
                    var aim=SchoolDartCenter(e);
                    if(FlatDistance(aim,schoolSealPoint)>2.55f||Mathf.Abs(e.root.position.y-schoolSealPoint.y)>1.25f||
                        !SchoolVisible(schoolSealPoint+Vector3.up*.48f,aim)||!RecordSchoolHit(schoolSealHit,e))continue;
                    HitAdversary(e,AeloriaEcho.Magic.Frost,16);StaggerSchoolEnemy(e,.84f,true);
                    SchoolImpact(3,aim,false);
                }
            }
            for(int i=0;i<3&&screen==Screen.Play;i++)
            {
                if(schoolThorns[i].left<=0)continue;
                var dart=schoolThorns[i];
                float length=Mathf.Min(dart.left,dt*22);
                var hit=SweepSchoolDart(dart.p,dart.dir,.071f,length,out float d);
                if(!float.IsPositiveInfinity(d))
                {
                    schoolThorns[i].left=0;SchoolImpact(9,dart.p+dart.dir*d,false);
                    if(hit!=null&&RecordSchoolHit(schoolFanHit,hit))
                    {HitAdversary(hit,AeloriaEcho.Magic.Root,24f);StaggerSchoolEnemy(hit,.27f,false);}
                }
                else
                {
                    schoolThorns[i].p+=dart.dir*length;
                    schoolThorns[i].left=Mathf.Max(0,dart.left-length);
                }
            }
            if(schoolSunWait>0)
            {
                schoolSunWait=Mathf.Max(0,schoolSunWait-dt);
                if(schoolSunWait<=0&&screen==Screen.Play)
                {
                    SchoolImpact(11,schoolSunPoint+Vector3.up*.09f,true);
                    SpawnCombatBloom(BloomKind.Sunfall,schoolSunPoint+Vector3.up*.06f,SchoolSunRadius);
                    for(int i=0;i<MeridianCombatTargetCount&&screen==Screen.Play;i++)
                    {
                        var e=SchoolAdversary(i);
                        if(!SchoolDartTarget(e))continue;
                        var aim=SchoolDartCenter(e);float r=FlatDistance(aim,schoolSunPoint);
                        if(r>SchoolSunRadius||Mathf.Abs(e.root.position.y-schoolSunPoint.y)>1.55f||
                            !SchoolVisible(schoolSunPoint+Vector3.up*.56f,aim))continue;
                        HitAdversary(e,AeloriaEcho.Magic.Ember,Mathf.Lerp(62,34,r/SchoolSunRadius));
                        StaggerSchoolEnemy(e,.59f,true);
                    }
                }
            }
            if(schoolWellLeft>0)
            {
                float sample=Mathf.Min(schoolWellLeft,dt);schoolWellLeft-=sample;
                if(FlatDistance(walker.position,schoolWellPoint)<2.28f&&Mathf.Abs(walker.position.y-schoolWellPoint.y)<1.28f)
                    energy=Mathf.Min(100,energy+sample*8.4f);
            }
            if(schoolLanternLeft>0)
            {
                schoolLanternLeft=Mathf.Max(0,schoolLanternLeft-dt);
                Vector3 at=walker.position+Vector3.up*(2.03f+.11f*Mathf.Sin(combatClock*2.5f))+
                    (Quaternion.Euler(0,yaw,0)*new Vector3(.68f,0,.23f));
                if((schoolLanternPoint-at).sqrMagnitude>50)schoolLanternPoint=at;
                else schoolLanternPoint=Vector3.Lerp(schoolLanternPoint,at,1-Mathf.Exp(-dt*5.4f));
                var p=schoolLanternPoint-Vector3.up*.84f;
                Shader.SetGlobalVector(schoolLampId,new Vector4(p.x,p.y,p.z,Mathf.Clamp01(schoolLanternLeft*2)));
            }
            schoolChainLeft=Mathf.Max(0,schoolChainLeft-dt);
            schoolIronLeft=Mathf.Max(0,schoolIronLeft-dt);
        }
        void ResetSchoolAdvanced()
        {
            schoolSealLeft=schoolSunWait=schoolWellLeft=schoolLanternLeft=schoolChainLeft=schoolIronLeft=0;
            schoolChainCount=0;
            System.Array.Clear(schoolThorns,0,3);
            System.Array.Clear(schoolFanHit,0,3);
            System.Array.Clear(schoolSealHit,0,3);
            Shader.SetGlobalVector(schoolLampId,Vector4.zero);
        }
    }
}
