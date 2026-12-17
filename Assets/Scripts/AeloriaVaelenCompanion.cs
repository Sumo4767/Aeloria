using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        public enum BoundVaelenState { Absent, Escort, ScoutAhead, StandWatch, Intercept, RecoverTrail }
        BoundVaelenState boundIntent;
        public BoundVaelenState VaelenCompanionIntent=>echo!=null&&echo.HasBoundAlly&&rival!=null&&rival.ally&&rival.root&&boundOwner==rival?
            boundIntent:BoundVaelenState.Absent;
        public bool VaelenCompanionStriking=>VaelenCompanionIntent==BoundVaelenState.Intercept&&(boundWind>0||boundRelease>0);

        const int BoundTrailLimit=24, BoundGroundMask=Physics.DefaultRaycastLayers;
        const float BoundShoulder=1.73f, BoundFootRadius=.27f;
        readonly RaycastHit[] boundGroundHits=new RaycastHit[16];
        readonly Vector3[] boundTrail=new Vector3[BoundTrailLimit];
        Adversary boundOwner,boundContact;
        int boundTrailCount,boundTrailNext,boundSide=1,boundDetour=1;
        Vector3 boundLastWalker,boundLastFootprint,boundCourse,boundGoal,boundStride;
        float boundPlanAfter,boundMotionAge,boundHoldAge,boundScoutLeft,boundUntilScout,boundInterpose,
            boundWind,boundRelease,boundStall,boundGait,boundSideLock;
        bool boundWalking;

        // Spawn is used only when the saved Bind outcome recreates the companion, not to catch up.
        Vector3 BoundVaelenSpawn()
        {
            var origin=walker.position;
            var forward=BoundFlat(walkerArt?walkerArt.forward:walker.forward);
            if(forward.sqrMagnitude<.05f)forward=Vector3.forward;
            forward.Normalize();
            var right=Vector3.Cross(Vector3.up,forward);
            for(int i=0;i<5;i++)
            {
                float side=i==0?1.63f:i==1?-1.63f:i==2?.85f:i==3?-.85f:0;
                var candidate=origin+right*side-forward*(i==4?1.25f:1.55f);
                if(BoundStand(candidate,origin.y,out var grounded)&&BoundCorridor(origin,grounded,3.1f))
                    return grounded;
            }
            // The player's standing surface is a safer fallback than an unprobed offset over a ledge.
            return BoundFloor(origin,origin.y,out var y)?new Vector3(origin.x,y,origin.z):origin;
        }

        void ResetBoundMotion(Adversary ally)
        {
            boundOwner=ally;boundContact=null;
            boundLastWalker=boundLastFootprint=walker.position;
            boundCourse=BoundFlat(walkerArt?walkerArt.forward:walker.forward).normalized;
            if(boundCourse.sqrMagnitude<.01f)boundCourse=Vector3.forward;
            boundSide=Vector3.Dot(ally.root.position-walker.position,Vector3.Cross(Vector3.up,boundCourse))<-.45f?-1:1;
            boundDetour=boundSide;boundStride=Vector3.zero;boundGoal=ally.root.position;
            boundPlanAfter=boundMotionAge=boundHoldAge=boundScoutLeft=boundInterpose=boundWind=boundRelease=boundStall=boundGait=boundSideLock=0;
            boundIntent=BoundVaelenState.StandWatch;
            boundUntilScout=2.9f;boundTrailCount=boundTrailNext=0;boundWalking=false;
        }

        void TickPurposefulVaelen(Adversary ally,float dt)
        {
            if(ally==null||!ally.root||ally.down||!ally.ally||echo==null||!echo.HasBoundAlly||!walker||dt<=0)return;
            if(boundOwner!=ally)ResetBoundMotion(ally);
            float frame=Mathf.Min(dt,.09f);
            ally.recover=Mathf.Max(0,ally.recover-frame);
            boundSideLock=Mathf.Max(0,boundSideLock-frame);
            var playerAt=walker.position;
            var travel=BoundFlat(playerAt-boundLastWalker);
            boundLastWalker=playerAt;
            bool separation=travel.sqrMagnitude>4.5f*4.5f;
            float playerSpeed=separation?0:Mathf.Min(8.2f,travel.magnitude/Mathf.Max(.001f,dt));
            if(separation)
            {
                // Ignore scene/reset displacement. Do not replay old crumbs across a gap or warp.
                boundTrailCount=boundTrailNext=0;boundLastFootprint=playerAt;
                boundStride=Vector3.zero;boundPlanAfter=0;boundScoutLeft=0;boundWind=boundRelease=0;boundContact=null;
            }
            bool wasMoving=boundWalking;
            if(playerSpeed>.62f&&travel.sqrMagnitude>.000001f)
            {
                var heading=travel.normalized;
                float turn=Vector3.Dot(boundCourse,heading)<.04f?13f:6.5f;
                boundCourse=Vector3.Slerp(boundCourse,heading,1-Mathf.Exp(-frame*turn)).normalized;
                boundMotionAge+=frame;boundHoldAge=0;
                boundWalking=true;
                if(Vector3.Dot(boundCourse,heading)<.51f)boundScoutLeft=0;
            }
            else
            {
                boundHoldAge+=frame;
                if(boundHoldAge>.16f){boundWalking=false;boundMotionAge=0;boundScoutLeft=0;}
            }
            if(wasMoving!=boundWalking)boundPlanAfter=0;
            RecordBoundTrail(playerAt);
            var root=ally.root;
            var actorPosition=root.position;
            var threat=BoundThreat(actorPosition,playerAt);
            if(threat!=null)
            {
                boundScoutLeft=0;
                boundInterpose=.33f;
            }
            else boundInterpose=Mathf.Max(0,boundInterpose-frame);

            boundScoutLeft=Mathf.Max(0,boundScoutLeft-frame);
            if(boundWalking&&threat==null)
            {
                boundUntilScout=Mathf.Max(0,boundUntilScout-frame);
                if(boundUntilScout<=0&&boundMotionAge>1.45f&&playerSpeed>.95f&&BoundDistance(playerAt,actorPosition)<4.5f)
                {
                    var right=Vector3.Cross(Vector3.up,boundCourse);
                    var ahead=playerAt+boundCourse*3.25f+right*boundSide*.82f;
                    if(BoundStand(ahead,playerAt.y,out var spot)&&BoundCorridor(actorPosition,spot,5.8f))
                    {
                        boundScoutLeft=1.83f;
                        boundPlanAfter=0;
                    }
                    boundUntilScout=5.2f;
                }
            }
            boundPlanAfter-=frame;
            bool watchThreat=threat!=null&&boundInterpose>0;
            if(boundPlanAfter<=0)
            {
                boundGoal=BoundPlanGoal(actorPosition,playerAt,threat);
                boundPlanAfter=watchThreat?.12f:.19f;
            }
            float windPose=0,releasePose=0;
            bool arranging=TickBoundContact(ally,threat,frame,out windPose,out releasePose);
            // Deceleration is driven by distance to the post; there's no stand/sprint threshold snap.
            var toGoal=BoundFlat(boundGoal-actorPosition);
            float remaining=toGoal.magnitude;
            float gap=BoundDistance(playerAt,actorPosition);
            float trailSpeed=Mathf.Clamp(playerSpeed+.50f,1.52f,5.72f);
            float limit=watchThreat?4.75f:boundScoutLeft>0?4.9f:gap>7?6.05f:trailSpeed;
            if(!boundWalking&&!watchThreat&&gap<4f)limit=Mathf.Min(limit,2.05f);
            float radius=watchThreat?.37f:boundWalking?.37f:.28f;
            float speed=arranging?0:Mathf.Min(limit,Mathf.Sqrt(Mathf.Max(0,remaining-radius)*7.8f));
            var direction=remaining>.005f?toGoal/remaining:Vector3.zero;
            var targetVelocity=direction*speed;
            if(arranging)boundStride=Vector3.zero;
            else boundStride=Vector3.MoveTowards(boundStride,targetVelocity,frame*(speed<boundStride.magnitude?10f:8.4f));
            Vector3 moved=actorPosition;
            float step=Mathf.Min(boundStride.magnitude*frame,Mathf.Max(.0f,remaining-radius*.55f));
            if(!arranging&&step>.004f)
            {
                var forward=boundStride.normalized;
                if(!BoundStep(actorPosition,forward,step,playerAt,out moved))
                {
                    // Try alternating steering arcs. Remember which side already cleared.
                    int side=boundDetour;
                    bool freed=TryBoundArc(actorPosition,forward,step,playerAt,31*side,out moved)||
                               TryBoundArc(actorPosition,forward,step,playerAt,-43*side,out moved)||
                               TryBoundArc(actorPosition,forward,step,playerAt,67*side,out moved)||
                               TryBoundArc(actorPosition,forward,step,playerAt,-70*side,out moved);
                    if(freed&&BoundDistance(actorPosition,moved)>.01f)
                    {
                        Vector3 slide=BoundFlat(moved-actorPosition).normalized;
                        boundDetour=Vector3.Cross(forward,slide).y<0?-1:1;
                        boundStride=slide*(boundStride.magnitude*.76f);
                    }
                    else
                    {
                        moved=actorPosition;boundStride*=.36f;boundStall+=frame;
                        if(boundStall>.42f)boundPlanAfter=Mathf.Min(boundPlanAfter,.025f);
                    }
                }
            }
            if(!arranging&&step<=.004f&&remaining<.39f&&(gap>3.4f||watchThreat))
                boundStall+=frame;
            float displacement=BoundDistance(actorPosition,moved);
            if(displacement>.004f)
            {
                root.position=moved;boundStall=Mathf.Max(0,boundStall-frame*2.1f);
            }
            else if(BoundFloor(actorPosition,actorPosition.y,out var floor)&&Mathf.Abs(floor-actorPosition.y)<.39f)
            {
                // A tiny vertical correction for an old spawn pose; no horizontal teleport or cliff drop.
                root.position=new Vector3(actorPosition.x,Mathf.MoveTowards(actorPosition.y,floor,frame*2.6f),actorPosition.z);
            }
            float actual=displacement/frame;
            float gaitGoal=Mathf.Clamp01(actual/5.3f);
            boundGait=Mathf.MoveTowards(boundGait,gaitGoal,frame*(gaitGoal<boundGait?6.9f:4.7f));
            var look=watchThreat?BoundFlat(threat.root.position-root.position):
                displacement>.012f?BoundFlat(moved-actorPosition):BoundLookAtPost(root.position);
            if(look.sqrMagnitude>.006f)
            {
                float turning=watchThreat?285:actual>.17f?215:boundHoldAge<.65f?93:57;
                root.rotation=Quaternion.RotateTowards(root.rotation,Quaternion.LookRotation(look),turning*frame);
            }
            boundIntent=watchThreat?BoundVaelenState.Intercept:boundScoutLeft>0?BoundVaelenState.ScoutAhead:
                boundStall>.35f||gap>6.3f?BoundVaelenState.RecoverTrail:boundWalking||actual>.18f?
                    BoundVaelenState.Escort:BoundVaelenState.StandWatch;
            bool stance=watchThreat&&!arranging&&actual<.33f;
            PoseVaelen(ally,boundGait,windPose,stance,false,releasePose);
            if(!watchThreat&&!arranging&&boundHoldAge>.43f&&boundGait<.14f&&ally.rig)
            {
                var m=ReadVaelenMotion(ally);
                if(m.head)
                {
                    float scan=Mathf.Sin((boundHoldAge-.43f)*1.14f)*16*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,1.04f,boundHoldAge));
                    m.head.localRotation*=Quaternion.Euler(-1.8f+Mathf.Sin(boundHoldAge*.62f)*2.8f,scan,0);
                }
            }
        }

        Adversary BoundThreat(Vector3 from,Vector3 playerAt)
        {
            if(scout==null||scout.down||!scout.root||!scout.root.gameObject.activeSelf)return null;
            var at=scout.root.position;
            float d=BoundDistance(at,playerAt);
            if(d>13.5f||Mathf.Abs(at.y-playerAt.y)>1.2f||BoundDistance(from,playerAt)>15.8f)return null;
            var toward=BoundFlat(playerAt-at).normalized;
            bool pressing=scout.pending||d<8.2f||d<11.5f&&Vector3.Dot(scout.root.forward,toward)>.56f;
            if(!pressing||Physics.Linecast(at+Vector3.up*.89f,playerAt+Vector3.up*.95f,BoundGroundMask,QueryTriggerInteraction.Ignore))return null;
            return scout;
        }

        bool TickBoundContact(Adversary ally,Adversary foe,float dt,out float windPose,out float releasePose)
        {
            const float thrust=.23f, follow=.44f, reach=1.94f;
            windPose=releasePose=0;
            if(boundRelease>0)
            {
                boundRelease=Mathf.Max(0,boundRelease-dt);
                if(boundRelease>0)releasePose=Mathf.Max(.001f,1-boundRelease/follow);
                return boundRelease>.17f;
            }
            if(boundWind>0)
            {
                if(foe==null||foe!=boundContact||BoundDistance(ally.root.position,foe.root.position)>2.65f)
                {
                    boundWind=0;boundContact=null;ally.recover=.31f;
                    return false;
                }
                boundWind=Mathf.Max(0,boundWind-dt);
                if(boundWind>0)
                {
                    windPose=Mathf.Clamp01(1-boundWind/thrust);
                    return true;
                }
                if(BoundCanTouch(ally,foe,reach))HitAdversary(foe,AeloriaEcho.Magic.Root,16);
                boundContact=null;boundRelease=follow;ally.recover=.86f;
                releasePose=.001f;
                return true;
            }
            if(foe!=null&&ally.recover<=0&&BoundCanTouch(ally,foe,reach))
            {
                boundContact=foe;boundWind=thrust;windPose=.008f;
                return true;
            }
            return false;
        }
        bool BoundCanTouch(Adversary ally,Adversary foe,float reach)
        {
            if(foe==null||foe.down||!foe.root)return false;
            var a=ally.root.position;var b=foe.root.position;
            if(Mathf.Abs(a.y-b.y)>.78f||BoundDistance(a,b)>reach)return false;
            var attackLine=BoundFlat(b-a);
            if(attackLine.sqrMagnitude>.03f&&Vector3.Dot(ally.root.forward,attackLine.normalized)<.21f)return false;
            return !Physics.Linecast(a+Vector3.up*.93f,b+Vector3.up*.90f,BoundGroundMask,QueryTriggerInteraction.Ignore);
        }

        void RecordBoundTrail(Vector3 playerAt)
        {
            if(BoundDistance(playerAt,boundLastFootprint)<.95f)return;
            if(!BoundFloor(playerAt,playerAt.y,out var ground)||Mathf.Abs(ground-playerAt.y)>.42f)return;
            var point=new Vector3(playerAt.x,ground,playerAt.z);
            boundTrail[boundTrailNext]=point;
            boundTrailNext=(boundTrailNext+1)%BoundTrailLimit;
            boundTrailCount=Mathf.Min(boundTrailCount+1,BoundTrailLimit);
            boundLastFootprint=point;
        }
        Vector3 BoundLookAtPost(Vector3 at)
        {
            if(boundWalking)return boundCourse;
            float best=13*13;
            var guide=boundCourse;
            BoundTrailTangent(at,SolvathNorthRoad,ref best,ref guide);
            BoundTrailTangent(at,SolvathBellTrail,ref best,ref guide);
            BoundTrailTangent(at,SolvathRefugeTrail,ref best,ref guide);
            BoundTrailTangent(at,SolvathRimTrail,ref best,ref guide);
            BoundTrailTangent(at,SolvathOverlookTrail,ref best,ref guide);
            return best<13*13?Vector3.Slerp(boundCourse,guide,.56f):boundCourse;
        }
        void BoundTrailTangent(Vector3 from,Vector2[] road,ref float closest,ref Vector3 guide)
        {
            var p=new Vector2(from.x,from.z);
            for(int i=1;i<road.Length;i++)
            {
                var start=road[i-1];var d=road[i]-start;
                float t=Mathf.Clamp01(Vector2.Dot(p-start,d)/Mathf.Max(.001f,d.sqrMagnitude));
                float q=(p-start-d*t).sqrMagnitude;
                if(q>=closest)continue;
                closest=q;guide=new Vector3(d.x,0,d.y).normalized;
                if(Vector3.Dot(guide,boundCourse)<0)guide=-guide;
            }
        }

        Vector3 BoundPlanGoal(Vector3 from,Vector3 playerAt,Adversary foe)
        {
            var forward=boundCourse;
            var right=Vector3.Cross(Vector3.up,forward);
            Vector3 want;
            if(foe!=null)
            {
                var site=foe.root.position;
                var toward=BoundFlat(playerAt-site).normalized;
                want=site+toward*1.57f;
                if(BoundStand(want,from.y,out var safe)&&BoundCorridor(from,safe,4.1f))return safe;
            }
            else
            {
                float lead=boundScoutLeft>0?3.25f:boundWalking?-.13f:-.55f;
                float offset=boundScoutLeft>0?.84f:BoundShoulder;
                want=playerAt+forward*lead+right*(boundSide*offset);
                if(!boundWalking&&BoundDistance(from,playerAt)<2.9f&&BoundDistance(from,want)<.87f)
                    return from; // Finish the plant instead of pacing around a stopped player.
                if(BoundStand(want,playerAt.y,out var first)&&BoundCorridor(from,first,3.95f))return first;
                if(boundSideLock<=0)
                {
                    var mirror=playerAt+forward*Mathf.Min(-.23f,lead)-right*(boundSide*offset);
                    if(BoundStand(mirror,playerAt.y,out var second)&&BoundCorridor(from,second,3.4f))
                    {boundSide=-boundSide;boundSideLock=1.6f;return second;}
                }
                var singleFile=playerAt-forward*(boundWalking?1.86f:1.65f);
                if(BoundStand(singleFile,playerAt.y,out var behind)&&BoundCorridor(from,behind,3.55f))return behind;
            }
            // Route history uses actual walker footfalls, favoring the newest visible one that
            // helps progress. This preserves the path over a bridge instead of a cliff shortcut.
            int attempts=0;
            float range=BoundDistance(from,playerAt);
            for(int n=0;n<boundTrailCount&&attempts<7;n++)
            {
                var crumb=boundTrail[(boundTrailNext-1-n+BoundTrailLimit)%BoundTrailLimit];
                float walk=BoundDistance(from,crumb);
                if(walk<.52f||walk>9.8f||Mathf.Abs(from.y-crumb.y)>2.45f||
                    BoundDistance(crumb,playerAt)>range+1.30f)continue;
                attempts++;
                if(BoundCorridor(from,crumb,Mathf.Min(walk,4.2f)))return crumb;
            }
            if(boundStall>.32f)
            {
                var goal=BoundFlat(want-from);
                if(goal.sqrMagnitude>.01f)
                {
                    var sideways=Vector3.Cross(Vector3.up,goal.normalized);
                    for(int i=0;i<4;i++)
                    {
                        float side=(i%2==0?boundDetour:-boundDetour)*(i/2==0?1.72f:2.36f);
                        var around=from+sideways*side+goal.normalized*(i<2?.44f:-.46f);
                        if(BoundStand(around,from.y,out var turn)&&BoundCorridor(from,turn,2.45f))return turn;
                    }
                }
            }
            return from;  // No viable ground path: wait on this side.
        }

        bool TryBoundArc(Vector3 at,Vector3 dir,float step,Vector3 playerAt,float degrees,out Vector3 moved)
        {
            return BoundStep(at,Quaternion.AngleAxis(degrees,Vector3.up)*dir,step*.79f,playerAt,out moved);
        }
        bool BoundStep(Vector3 at,Vector3 dir,float step,Vector3 playerAt,out Vector3 moved)
        {
            moved=at;
            var p=at+dir*step;
            if(BoundDistance(p,playerAt)<.76f&&BoundDistance(p,playerAt)<BoundDistance(at,playerAt))return false;
            if(!BoundStand(p,at.y,out var safe))return false;
            var lateral=Vector3.Cross(Vector3.up,dir)*BoundFootRadius;
            if(!BoundFloor(safe+lateral,safe.y,out _)||!BoundFloor(safe-lateral,safe.y,out _))return false;
            var motion=safe-at;
            if(motion.y>.30f||motion.y<-.35f||!BoundSweep(at,motion.normalized,motion.magnitude+.044f))return false;
            moved=safe;
            return true;
        }
        bool BoundCorridor(Vector3 from,Vector3 toward,float horizon)
        {
            var d=BoundFlat(toward-from);
            float n=d.magnitude;
            if(n<.075f)return true;
            var axis=d/n;
            float length=Mathf.Min(n,horizon);
            // Trace the actual slope, so the sweep doesn't hit the uphill trail itself.
            var prior=from;
            int samples=Mathf.Max(1,Mathf.CeilToInt(length/.65f));
            for(int i=1;i<=samples;i++)
            {
                var point=from+axis*(length*i/samples);
                if(!BoundFloor(point,prior.y,out float next)||Mathf.Abs(next-prior.y)>.42f)return false;
                point.y=next;
                var rise=point-prior;
                if(!BoundSweep(prior,rise.normalized,rise.magnitude))return false;
                prior=point;
            }
            return length<n-.04f||Mathf.Abs(prior.y-toward.y)<.59f;
        }
        bool BoundSweep(Vector3 from,Vector3 axis,float distance)
        {
            return !Physics.CapsuleCast(from+Vector3.up*.54f,from+Vector3.up*1.48f,BoundFootRadius,
                axis,out _,distance,BoundGroundMask,QueryTriggerInteraction.Ignore);
        }
        bool BoundStand(Vector3 candidate,float expected,out Vector3 safe)
        {
            safe=candidate;
            if(!BoundFloor(candidate,expected,out float level))return false;
            safe.y=level;
            return !Physics.CheckCapsule(safe+Vector3.up*.47f,safe+Vector3.up*1.52f,BoundFootRadius,
                BoundGroundMask,QueryTriggerInteraction.Ignore);
        }
        bool BoundFloor(Vector3 target,float expected,out float y)
        {
            y=expected;
            if(!SolvathCanRestore(new Vector3(target.x,expected,target.z)))
                return false;
            int hits=Physics.RaycastNonAlloc(new Vector3(target.x,expected+.72f,target.z),Vector3.down,
                boundGroundHits,1.46f,BoundGroundMask,QueryTriggerInteraction.Ignore);
            if(hits==0||hits>=boundGroundHits.Length)return false;
            float highest=float.NegativeInfinity;
            for(int i=0;i<hits;i++)
            {
                var h=boundGroundHits[i];
                if(!h.collider||h.normal.y<.59f||h.point.y<expected-.58f||h.point.y>expected+.36f)continue;
                highest=Mathf.Max(highest,h.point.y);
            }
            if(float.IsNegativeInfinity(highest))return false;
            y=highest+.026f;
            return true;
        }
        static Vector3 BoundFlat(Vector3 p)=>new(p.x,0,p.z);
        static float BoundDistance(Vector3 a,Vector3 b)
        {
            float dx=a.x-b.x,dz=a.z-b.z;
            return Mathf.Sqrt(dx*dx+dz*dz);
        }
    }
}
