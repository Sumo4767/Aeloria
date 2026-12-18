using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    readonly struct RelicPose {
        public readonly Vector3 grip,axis;
        public RelicPose(Vector3 grip,Vector3 axis){this.grip=grip;this.axis=axis.normalized;}
    }
    static RelicPose Relic(float x,float y,float z,float a,float b,float c)
        =>new(new Vector3(x,y,z),new Vector3(a,b,c));
    static readonly RelicPose relicRest=Relic(.270f,1.483f,.27f,-.973f,.025f,-.230f),
        relicReady=Relic(.355f,1.463f,.152f,-.61f,.59f,-.52f),
        relicRaise=Relic(.413f,1.553f,-.159f,.27f,.667f,-.695f),
        relicStrike=Relic(.18f,1.26f,.44f,-.14f,.12f,1),
        relicCarry=Relic(-.057f,1.053f,.35f,-.82f,-.23f,.48f),
        relicBrace=Relic(.245f,1.255f,.395f,-.69f,.71f,.16f),
        relicStagger=Relic(.45f,1.09f,.09f,.46f,.76f,.43f),
        relicKneel=Relic(.415f,.99f,.28f,.07f,1,-.07f),
        relicPull=Relic(.40f,1.15f,-.015f,.05f,.25f,.973f),
        relicDrive=Relic(.195f,1.31f,.47f,-.045f,.075f,1),
        relicThrustSettle=Relic(.345f,1.18f,.25f,.17f,.46f,.91f),
        relicCastLoad=Relic(.42f,1.39f,.225f,-.16f,.96f,.25f),
        relicCastHit=Relic(.34f,1.15f,.46f,-.13f,.89f,.45f),
        relicEmberLoad=Relic(.40f,1.48f,.04f,.27f,.90f,-.33f),
        relicEmberHit=Relic(.33f,1.01f,.39f,.10f,.985f,.12f),
        relicHookBrace=Relic(.332f,1.17f,.143f,.85f,.33f,-.39f),
        relicHookLoad=Relic(.386f,1.036f,-.196f,.73f,.29f,-.62f),
        relicHookEdge=Relic(.09f,1.116f,.466f,-.60f,.21f,.77f),
        relicHookFollow=Relic(-.034f,.99f,.33f,-.963f,.10f,.25f),
        relicChoirLoad=Relic(.372f,1.476f,.309f,-.11f,.985f,.13f),
        relicChoirHit=Relic(.267f,1.334f,.494f,-.12f,.78f,.61f);
    static RelicPose RelicMix(RelicPose a,RelicPose b,float t)
        =>new(Vector3.Lerp(a.grip,b.grip,t),Vector3.Slerp(a.axis,b.axis,t));

    static RelicPose ReliquaryKey(bool pending,bool magic,VaelenSpecial move,float wind,float release)
    {
        bool thrust=move==VaelenSpecial.StaffThrust,ember=move==VaelenSpecial.EmberSteps;
        bool hook=move==VaelenSpecial.Gravehook,choir=move==VaelenSpecial.PaleVespers;
        if(move==VaelenSpecial.Guillotine){
            float t=release>0?VaelenEase(release):VaelenEase((wind-.70f)/.30f);
            var up=Relic(.18f,1.91f,.14f,-.03f,.90f,-.40f);
            var cut=Relic(.16f,1.09f,.48f,.08f,-.66f,.75f);
            return release>0?RelicMix(cut,relicRest,t):wind<.32f?RelicMix(relicRest,up,VaelenEase(wind/.32f)):RelicMix(up,cut,t);
        }
        choir=choir||move==VaelenSpecial.AshenToll;
        var load=hook?relicHookLoad:choir?relicChoirLoad:magic?relicCastLoad:ember?relicEmberLoad:thrust?relicPull:relicRaise;
        var impact=hook?relicHookEdge:choir?relicChoirHit:magic?relicCastHit:ember?relicEmberHit:thrust?relicDrive:relicStrike;
        var follow=hook?relicHookFollow:choir?relicChoirLoad:magic?relicCastLoad:ember?relicEmberHit:thrust?relicThrustSettle:relicCarry;
        if(release>0){
            float t=Mathf.Clamp01(release);
            if(t<.11f)return impact;
            return t<.48f?RelicMix(impact,follow,VaelenEase((t-.11f)/.37f)):
                RelicMix(follow,relicRest,VaelenEase((t-.48f)/.52f));
        }
        if(!pending)return relicRest;
        float w=Mathf.Clamp01(wind),drive=hook?.82f:choir?.90f:magic?.86f:ember?.84f:thrust?.77f:.80f;
        var brace=hook?relicHookBrace:magic||choir||ember||thrust?load:relicReady;
        if(w<.34f)return RelicMix(relicRest,brace,VaelenEase(w/.34f));
        if(w<drive)return RelicMix(brace,load,VaelenEase((w-.34f)/(drive-.34f)));
        return RelicMix(load,impact,VaelenEase((w-drive)/(1-drive)));
    }

    static void ShapeCrossBody(Adversary e,VaelenMotionState m,VaelenPose idle,VaelenSpecial move,
        float wind,float release,ref VaelenPose pose,ref float advance)
    {
        if(!m.staff||e.down||e.ally||e.manaWind||e.guardStagger>0||move!=VaelenSpecial.None)return;
        if(!e.pending&&release<=0){
            float rest=(1-m.move*.73f)*(1-m.guarded*.72f);
            pose.body.x+=9.0f*rest;pose.drop+=.038f*rest;pose.spread+=.069f*rest;pose.lead+=.048f*rest;
            return;
        }
        var brace=new VaelenPose(new Vector3(7,10,-5),Vector3.zero,Vector3.zero,
            new Vector3(4,-9,4),.073f,.053f,.11f,.021f);
        var load=new VaelenPose(new Vector3(-10,22,-12),Vector3.zero,Vector3.zero,
            new Vector3(16,-18,18),.099f,.068f,.19f,.039f);
        var contact=new VaelenPose(new Vector3(29,-20,9),Vector3.zero,Vector3.zero,
            new Vector3(39,16,-15),.122f,.073f,.25f,-.055f);
        var settle=new VaelenPose(new Vector3(24,-28,8),Vector3.zero,Vector3.zero,
            new Vector3(32,22,-14),.151f,.071f,.23f,-.058f);
        if(release>0){
            float t=Mathf.Clamp01(release);
            pose=t<.11f?contact:t<.48f?VaelenBlend(contact,settle,VaelenEase((t-.11f)/.37f)):
                VaelenBlend(settle,idle,VaelenEase((t-.48f)/.52f));
            advance=.17f*(1-VaelenEase((t-.11f)/.65f));
        }else{
            float t=Mathf.Clamp01(wind),push=VaelenEase((t-.80f)/.20f);
            pose=t<.34f?VaelenBlend(idle,brace,VaelenEase(t/.34f)):
                t<.80f?VaelenBlend(brace,load,VaelenEase((t-.34f)/.46f)):VaelenBlend(load,contact,push);
            advance=.17f*push;
        }
    }

    static Quaternion CrossJoint(Vector3 direction,Vector3 facing)
    {
        var up=-direction.normalized;
        var face=Vector3.ProjectOnPlane(facing,up).normalized;
        if(face.sqrMagnitude<.01f)face=Vector3.ProjectOnPlane(Vector3.right,up).normalized;
        return Quaternion.LookRotation(face,up);
    }
    static void PutCrossWrist(Transform shoulder,Transform elbow,Transform wrist,Vector3 desired,Vector3 pole,Vector3 front)
    {
        if(!shoulder||!elbow||!wrist)return;
        Vector3 start=shoulder.position,offset=desired-start;
        float upper=Vector3.Distance(start,elbow.position),lower=Vector3.Distance(elbow.position,wrist.position);
        if(upper<.04f||lower<.04f||offset.sqrMagnitude<.002f)return;
        float length=Mathf.Clamp(offset.magnitude,.103f,upper+lower-.006f);
        Vector3 axis=offset.normalized,side=Vector3.ProjectOnPlane(pole,axis).normalized;
        if(side.sqrMagnitude<.01f)side=Vector3.ProjectOnPlane(front,axis).normalized;
        float reach=(length*length+upper*upper-lower*lower)/(2*length);
        Vector3 hinge=start+axis*reach+side*Mathf.Sqrt(Mathf.Max(0,upper*upper-reach*reach));
        shoulder.rotation=CrossJoint(hinge-start,front);
        elbow.rotation=CrossJoint(start+axis*length-hinge,front);
    }

    static void PoseCrossReliquary(Adversary e,VaelenMotionState m,VaelenSpecial move,float wind,float release,float step)
    {
        if(!m.rightGrip||!m.staff)return;
        var k=ReliquaryKey(e.pending,e.manaWind,move,wind,release);
        if(e.down)k=RelicMix(relicRest,relicKneel,VaelenEase(m.yielded));
        else if(e.guardStagger>0)k=RelicMix(relicRest,relicStagger,VaelenEase(e.guardStagger/.76f));
        else if(!e.pending&&release<=0)k=RelicMix(k,relicBrace,VaelenEase(m.guarded));
        var motion=e.rig;
        var right=motion.right;var up=motion.up;var forward=motion.forward;
        float cadence=e.pending||release>0||e.down?0:step;
        Vector3 target=motion.TransformPoint(k.grip+new Vector3(0,-.013f*cadence,.09f*cadence));
        Vector3 axis=motion.TransformDirection(k.axis+new Vector3(0,0,.07f*cadence)).normalized;
        if(e.down){
            // A walking relic hangs off the hand; it is never swapped for a second weapon.
            axis=Vector3.Slerp(axis,Vector3.up,.90f);
            if(e.down)target.y=Mathf.Max(target.y,e.root.position.y+.96f);
        }
        PutCrossWrist(e.arm,m.rightElbow,m.rightGrip,target,right-up*.41f,forward);
        var face=Vector3.ProjectOnPlane(forward+right*.22f,axis).normalized;
        if(face.sqrMagnitude<.06f)face=Vector3.ProjectOnPlane(right,axis).normalized;
        var hilt=m.rightGrip.position;
        m.staff.SetPositionAndRotation(hilt,Quaternion.LookRotation(face,axis));
        bool support=!e.down&&!e.manaWind&&move!=VaelenSpecial.EmberSteps&&move!=VaelenSpecial.PaleVespers&&
            (!e.pending||wind>.13f)&&e.guardStagger<=0;
        if(support)PutCrossWrist(m.left,m.leftElbow,m.leftPalm,hilt-axis*(.218f*motion.lossyScale.y)-right*.029f,-right-up*.51f,forward);
        else if(m.leftElbow)m.leftElbow.localRotation=Quaternion.Euler(-12f-step*9f,0,7);
    }
 }
}
