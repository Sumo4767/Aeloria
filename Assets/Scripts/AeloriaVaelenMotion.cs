using System.Runtime.CompilerServices;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float VaelenThigh=.417f, VaelenShin=.389f;
        readonly ConditionalWeakTable<Adversary, VaelenMotionState> vaelenMotion=new();

        sealed class VaelenLegMotion
        {
            public Transform hip,knee,ankle;
        }

        sealed class VaelenMotionState
        {
            public Vector3 bodyRest,lastRoot;
            public Quaternion restTurn,armRest,cloakRest,headRest;
            public Transform left,leftPalm,cloth,head,rightElbow,leftElbow,staff,lantern;
            public Vector3 lanternRest;
            public VaelenLegMotion rightLeg,leftLeg;
            public float phase,move,guarded,yielded;
        }

        struct VaelenPose
        {
            public Vector3 body,weapon,palm,cloth;
            public float drop,spread,lead,shift;
            public VaelenPose(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float low=0,float wide=0,float planted=0,float weight=0)
            { body=a;weapon=b;palm=c;cloth=d;drop=low;spread=wide;lead=planted;shift=weight; }
        }

        // wind: anticipation progress while pending. release: 0 when inactive, then epsilon through 1
        // from impact/cast release to idle. Keep mana true until that cast's recovery finishes.
        void PoseVaelen(Adversary e,float gait,float wind,bool guarding,bool mana,float release)
        {
            if(e==null||e.type!=Vaelen||!e.root||!e.rig)return;
            var m=ReadVaelenMotion(e);
            float dt=Mathf.Clamp(Time.deltaTime,.001f,.07f);
            var travel=e.root.position-m.lastRoot;travel.y=0;m.lastRoot=e.root.position;
            float strideUnits=e.ally?1.27f:e.returning?1.33f:1.23f;
            if(travel.sqrMagnitude<2.75f&&gait>.02f&&!e.down)
                m.phase=Mathf.Repeat(m.phase+travel.magnitude/Mathf.Max(.2f,strideUnits*e.rig.lossyScale.y),1);
            m.move=Mathf.MoveTowards(m.move,e.down?0:Mathf.Clamp01(gait),dt*5.8f);
            m.guarded=Mathf.MoveTowards(m.guarded,guarding&&!e.down&&!e.pending&&release<=0?1:0,dt*9);
            m.yielded=Mathf.MoveTowards(m.yielded,e.down?1:0,dt*2.9f);
            float clock=Time.time*(e.returning?1.46f:1.76f);
            float cycle=m.phase*Mathf.PI*2, step=Mathf.Sin(cycle)*m.move, rise=Mathf.Cos(cycle*2)*m.move;
            float breath=Mathf.Sin(clock)*(1-m.move*.70f), hit=e.down?0:Mathf.Clamp01(e.hit/.23f);
            var idle=new VaelenPose(
                new Vector3(.8f+5.4f*m.move+breath*1.08f,3.3f*step,step*2.7f),
                new Vector3(-7-20*step,7,-7+step*3),
                new Vector3(5+25*step,-5,8),
                new Vector3(6+16*m.move+Mathf.Sin(cycle-.65f)*m.move*8,Mathf.Sin(clock*.64f)*3+step*6,-step*5),
                m.move*.035f-rise*.016f-breath*.009f,0,0,step*.023f);
            var guarded=new VaelenPose(
                new Vector3(12.5f,-17,7.5f),
                new Vector3(-59,-62,23),new Vector3(-56,43,12),new Vector3(17,7,-11),
                .094f,.046f,.145f,-.028f);
            var pose=VaelenBlend(idle,guarded,VaelenEase(m.guarded));

            if(!e.down&&(e.pending||wind>0||release>0))
            {
                var load=mana
                    ?new VaelenPose(new Vector3(-13.5f,22,-8),new Vector3(-24,28,-26),new Vector3(-92,31,22),new Vector3(-9,-8,20),.111f,.045f,.18f,-.032f)
                    :new VaelenPose(new Vector3(-11,31,-10),new Vector3(-111,56,-26),new Vector3(-25,27,27),new Vector3(9,-23,18),.109f,.065f,.23f,.047f);
                var strike=mana
                    ?new VaelenPose(new Vector3(16,-12,11),new Vector3(-13,27,-23),new Vector3(-114,-8,-9),new Vector3(26,12,-15),.073f,.045f,.20f,-.063f)
                    :new VaelenPose(new Vector3(17,-28,9),new Vector3(-40,-56,18),new Vector3(-41,-8,13),new Vector3(28,21,-12),.097f,.063f,.26f,-.047f);
                var settle=mana
                    ?new VaelenPose(new Vector3(9,-8,4),new Vector3(-11,13,-15),new Vector3(-63,2,7),new Vector3(19,10,-10),.065f,.030f,.17f,-.045f)
                    :new VaelenPose(new Vector3(18,-38,13),new Vector3(2,-75,34),new Vector3(-9,12,21),new Vector3(26,32,-18),.132f,.052f,.19f,-.045f);
                if(release>0)
                {
                    float t=Mathf.Clamp01(release);
                    float contact=mana?.14f:.08f;
                    pose=t<contact?strike:
                        t<.46f?VaelenBlend(strike,settle,VaelenEase((t-contact)/(.46f-contact))):
                        VaelenBlend(settle,idle,VaelenEase((t-.46f)/.54f));
                }
                else
                {
                    float t=Mathf.Clamp01(wind);
                    var brace=mana
                        ?new VaelenPose(new Vector3(8,13,-4),new Vector3(-24,19,-16),new Vector3(-46,21,31),new Vector3(5,-6,8),.112f,.03f,.13f,-.015f)
                        :new VaelenPose(new Vector3(11,9,-5),new Vector3(-41,29,-29),new Vector3(-32,13,24),new Vector3(15,-11,13),.085f,.05f,.12f,.019f);
                    // The last beat crosses the target line before the controller applies contact.
                    float strikeAt=mana?.91f:.84f;
                    pose=t<.40f?VaelenBlend(pose,brace,VaelenEase(t/.40f)):
                        t<strikeAt?VaelenBlend(brace,load,VaelenEase((t-.40f)/(strikeAt-.40f))):
                        VaelenBlend(load,strike,VaelenEase((t-strikeAt)/(1-strikeAt)));
                    if(e.returning)pose.cloth.z+=7*t;
                }
            }
            VaelenSpecial special=VaelenMotionSpecial(e);
            float advance=0f;
            if(special!=VaelenSpecial.None&&!e.down)
                pose=ShapeVaelenSpecial(idle,special,wind,release,out advance);
            TuneGraveswordBody(e,m,idle,special,wind,release,ref pose,ref advance);
            if(e.guardStagger>0&&!e.down)
            {
                if(!e.pending)HideVaelenManaMark(e);
                float stumble=Mathf.Clamp01(e.guardStagger/.76f);
                var reeling=new VaelenPose(new Vector3(-14f,12f,-12f),new Vector3(12f,22f,-21f),
                    new Vector3(-48f,-14f,24f),new Vector3(-10f,4f,16f),.065f,.024f,.12f,-.016f);
                pose=VaelenBlend(idle,reeling,VaelenEase(stumble));
                advance=0f;
            }

            if(e.down)
            {
                var kneel=new VaelenPose(new Vector3(27,-7,-11),new Vector3(23,21,-27),new Vector3(-19,26,17),
                    new Vector3(15,-12,11),.373f,.045f,.18f,-.078f);
                pose=VaelenBlend(idle,kneel,VaelenEase(m.yielded));
            }
            else if(hit>0)
            {
                pose.body+=new Vector3(-7,-4,-8)*hit;
                pose.weapon+=new Vector3(5,1,-7)*hit;
                pose.cloth+=new Vector3(-5,3,8)*hit;
            }

            e.rig.localPosition=m.bodyRest+new Vector3(pose.shift,-pose.drop,advance)*e.rig.localScale.y;
            e.rig.localRotation=m.restTurn*Quaternion.Euler(pose.body);
            if(e.arm)e.arm.localRotation=m.armRest*Quaternion.Euler(pose.weapon);
            if(m.left)m.left.localRotation=Quaternion.Euler(pose.palm);
            if(m.cloth)m.cloth.localRotation=Quaternion.Euler(pose.cloth);
            if(e.forelimb)e.forelimb.localRotation=m.cloakRest*Quaternion.Euler(pose.cloth*.68f);
            if(m.head)m.head.localRotation=m.headRest*Quaternion.Euler(-pose.body.x*.32f,-pose.body.y*.31f,-pose.body.z*.19f);
            PosePilgrimLantern(e,m,pose,special,wind,release,step,m.guarded,m.yielded);

            float planted=Mathf.Clamp01(m.move*(1-m.guarded)*(e.pending||release>0?.29f:1)*(1-m.yielded));
            PlaceVaelenBoot(e,m,m.rightLeg,1,m.phase,planted,pose);
            PlaceVaelenBoot(e,m,m.leftLeg,-1,Mathf.Repeat(m.phase+.5f,1),planted,pose);
            PoseGravesword(e,m,special,wind,release);
        }

        static VaelenPose ShapeVaelenSpecial(VaelenPose idle,VaelenSpecial move,float wind,float release,out float advance)
        {
            bool thrust=move==VaelenSpecial.StaffThrust;
            var load=thrust
                ?new VaelenPose(new Vector3(6,19,-7),new Vector3(-34,35,-23),new Vector3(-52,-18,14),
                    new Vector3(-1,-13,6),.105f,.054f,.13f,.027f)
                :new VaelenPose(new Vector3(-8,-8,6),new Vector3(-18,12,-24),new Vector3(-76,21,19),
                    new Vector3(-8,10,-11),.086f,.043f,.12f,-.014f);
            var contact=thrust
                ?new VaelenPose(new Vector3(19,-14,7),new Vector3(-87,-13,-17),new Vector3(-78,35,5),
                    new Vector3(27,13,-8),.133f,.063f,.26f,-.020f)
                :new VaelenPose(new Vector3(20,4,-6),new Vector3(-39,-17,-11),new Vector3(-91,-12,17),
                    new Vector3(23,-14,7),.115f,.045f,.18f,.011f);
            var settle=thrust
                ?new VaelenPose(new Vector3(10,-12,7),new Vector3(-57,-9,-15),new Vector3(-64,18,8),
                    new Vector3(19,11,-4),.085f,.046f,.15f,-.014f)
                :new VaelenPose(new Vector3(16,3,2),new Vector3(-21,-8,-10),new Vector3(-55,-2,13),
                    new Vector3(18,-12,6),.076f,.034f,.12f,.005f);
            if(release>0){
                float t=Mathf.Clamp01(release);
                advance=(thrust?.39f:.14f)*(1-VaelenEase((t-.095f)/.65f));
                if(t<.15f)return contact;
                return t<.52f?VaelenBlend(contact,settle,VaelenEase((t-.15f)/.37f)):
                    VaelenBlend(settle,idle,VaelenEase((t-.52f)/.48f));
            }
            float w=Mathf.Clamp01(wind),strikeAt=thrust?.77f:.88f;
            advance=(thrust?.39f:.14f)*VaelenEase((w-strikeAt)/(1-strikeAt));
            if(w<.37f)return VaelenBlend(idle,load,VaelenEase(w/.37f));
            return w<strikeAt?load:VaelenBlend(load,contact,VaelenEase((w-strikeAt)/(1-strikeAt)));
        }

        static void PosePilgrimLantern(Adversary e,VaelenMotionState m,VaelenPose pose,VaelenSpecial kind,
                                       float wind,float release,float step,float guard,float yield)
        {
            if(!m.staff)return;
            float bend=kind==VaelenSpecial.StaffThrust?-30f*(1-VaelenEase((wind-.62f)/.35f)):-14f;
            if(release>0&&kind==VaelenSpecial.StaffThrust)bend=-9f-11f*release;
            if(m.rightElbow)m.rightElbow.localRotation=Quaternion.Euler(bend-10f*guard-3f*step,0f,-6f);
            if(m.leftElbow)m.leftElbow.localRotation=Quaternion.Euler(-25f-19f*guard-9f*step,0f,8f);
            float action=e.pending?wind:(release>0?1f-VaelenEase(release):0f);
            float pitch=7f+step*7f+7*m.move+25f*guard;
            float yaw=10f+pose.weapon.y*.20f,roll=-12f-step*4f-26f*guard;
            if(kind==VaelenSpecial.StaffThrust){
                float drive=release>0?1f-VaelenEase((release-.19f)/.73f):VaelenEase((wind-.24f)/.69f);
                pitch=Mathf.Lerp(21f,86f,drive);yaw=Mathf.Lerp(9f,1f,drive);roll=Mathf.Lerp(-18f,-1f,drive);
            }else if(kind==VaelenSpecial.EmberSteps){
                pitch+=43f*action;yaw-=14f*action;roll-=14f*action;
            }else if(action>0f){
                pitch+=(e.manaWind?20f:55f)*action;
                yaw+=pose.weapon.y*(e.manaWind?.23f:.72f)*action;
                roll+=(e.manaWind?-17f:11f)*action;
            }
            if(e.guardStagger>0){pitch-=17f*e.guardStagger;roll-=23f*e.guardStagger;}
            if(yield>0f){pitch=Mathf.Lerp(pitch,-17f,yield);roll=Mathf.Lerp(roll,-37f,yield);}
            m.staff.rotation=e.root.rotation*Quaternion.Euler(pitch,yaw,roll);
            if(m.lantern){
                float charge=e.pending?VaelenEase((wind-.22f)/.76f):release>0?.76f*(1-VaelenEase(release)):0;
                float flicker=.991f+Mathf.Sin(Time.time*13f)*.012f;
                m.lantern.localScale=m.lanternRest*(flicker+charge*.43f);
                ShadePilgrimWithLantern(m.lantern.position,.58f+.20f*charge+Mathf.Sin(Time.time*8.7f)*.024f);
            }
        }

        Vector3 VaelenManaHand(Adversary e)
        {
            if(e==null||!e.root)return Vector3.zero;
            if(!e.rig||e.type!=Vaelen)return e.root.position+e.root.up*1.30f;
            var m=ReadVaelenMotion(e);
            return m.leftPalm?m.leftPalm.position:e.rig.TransformPoint(new Vector3(-.33f,1.17f,.51f));
        }

        static float VaelenEase(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        static VaelenPose VaelenBlend(VaelenPose a,VaelenPose b,float t)
        {
            return new VaelenPose(Vector3.Lerp(a.body,b.body,t),Vector3.Lerp(a.weapon,b.weapon,t),Vector3.Lerp(a.palm,b.palm,t),
                Vector3.Lerp(a.cloth,b.cloth,t),Mathf.Lerp(a.drop,b.drop,t),Mathf.Lerp(a.spread,b.spread,t),Mathf.Lerp(a.lead,b.lead,t),Mathf.Lerp(a.shift,b.shift,t));
        }

        VaelenMotionState ReadVaelenMotion(Adversary e)
        {
            if(vaelenMotion.TryGetValue(e,out var m))return m;
            m=BindVaelenMotion(e);vaelenMotion.Add(e,m);return m;
        }

        VaelenMotionState BindVaelenMotion(Adversary e)
        {
            var rig=e.rig;
            var m=new VaelenMotionState{
                bodyRest=rig.localPosition,lastRoot=e.root.position,restTurn=rig.localRotation,
                armRest=e.arm?e.arm.localRotation:Quaternion.identity,cloakRest=e.forelimb?e.forelimb.localRotation:Quaternion.identity};
            m.head=FindVaelenJoint(rig,"Pilgrim / Cowl");
            if(m.head)
            {
                m.headRest=m.head.localRotation;
                m.left=FindVaelenJoint(rig,"Pilgrim / Left shoulder");
                m.leftElbow=FindVaelenJoint(m.left,"Pilgrim / Elbow");
                m.leftPalm=FindVaelenJoint(m.leftElbow,"Pilgrim / Palm");
                m.rightElbow=FindVaelenJoint(e.arm,"Pilgrim / Elbow");
                var grip=FindVaelenJoint(m.rightElbow,"Pilgrim / Grip");
                m.staff=FindVaelenJoint(grip,"Pilgrim / Lantern staff");
                m.lantern=FindVaelenJoint(m.staff,"Warm lantern heart");
                if(m.lantern)m.lanternRest=m.lantern.localScale;
                m.rightLeg=ReadPilgrimLeg(rig,"Pilgrim / Right hip");
                m.leftLeg=ReadPilgrimLeg(rig,"Pilgrim / Left hip");
                return m;
            }
            Transform thighL=null,thighR=null,footL=null,footR=null,offhand=null;
            for(int i=0;i<rig.childCount;i++)
            {
                var part=rig.GetChild(i);
                var q=part.localPosition;
                if(Mathf.Abs(Mathf.Abs(q.x)-.178f)<.030f&&Mathf.Abs(q.y-.43f)<.09f)
                {if(q.x<0)thighL=part;else thighR=part;}
                else if(Mathf.Abs(Mathf.Abs(q.x)-.169f)<.028f&&Mathf.Abs(q.y-.11f)<.07f)
                {if(q.x<0)footL=part;else footR=part;}
                else if(Mathf.Abs(q.x+.37f)<.07f&&Mathf.Abs(q.y-.98f)<.09f)
                    offhand=part;
            }
            if(offhand)
            {
                m.left=VaelenVisualPivot(rig,"Vaelen / free gauntlet",new Vector3(-.333f,1.21f,.01f));
                offhand.SetParent(m.left,true);
                m.leftPalm=VaelenVisualPivot(m.left,"Vaelen / cast exit",new Vector3(-.045f,-.491f,.061f));
            }
            m.rightLeg=BindVaelenLeg(rig,thighR,footR,1);
            m.leftLeg=BindVaelenLeg(rig,thighL,footL,-1);
            var outfit=rig.Find("Vaelen / Brass and Briar");
            if(outfit)
            {
                m.head=outfit.Find("Choir crown");
                m.headRest=m.head?m.head.localRotation:Quaternion.identity;
                var mantle=outfit.Find("Ragged crimson mantle");
                var pleats=outfit.Find("Mantle pleats");
                if(mantle||pleats)
                {
                    m.cloth=VaelenVisualPivot(outfit,"Vaelen / mantle articulation",new Vector3(0,1.36f,-.20f));
                    if(mantle)mantle.SetParent(m.cloth,true);
                    if(pleats)pleats.SetParent(m.cloth,true);
                }
            }
            return m;
        }

        static Transform FindVaelenJoint(Transform parent,string name)
        {
            if(!parent)return null;
            for(int i=0;i<parent.childCount;i++)
                if(parent.GetChild(i).name==name)return parent.GetChild(i);
            return null;
        }

        static VaelenLegMotion ReadPilgrimLeg(Transform rig,string name)
        {
            var hip=FindVaelenJoint(rig,name);
            var knee=FindVaelenJoint(hip,"Pilgrim / Knee");
            var ankle=FindVaelenJoint(knee,"Pilgrim / Ankle");
            return ankle?new VaelenLegMotion{hip=hip,knee=knee,ankle=ankle}:null;
        }

        static Transform VaelenVisualPivot(Transform parent,string label,Vector3 local)
        {
            var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=local;return t;
        }

        static VaelenLegMotion BindVaelenLeg(Transform rig,Transform thigh,Transform boot,int side)
        {
            if(!thigh||!boot)return null;
            var l=new VaelenLegMotion();
            l.hip=VaelenVisualPivot(rig,side>0?"Vaelen / right hip":"Vaelen / left hip",new Vector3(side*.178f,.735f,0));
            l.knee=VaelenVisualPivot(l.hip,"Vaelen / knee",Vector3.down*.304f);
            l.ankle=VaelenVisualPivot(l.knee,"Vaelen / ankle",Vector3.down*.292f);
            var oldMesh=thigh.GetComponent<MeshFilter>();
            var oldRender=thigh.GetComponent<MeshRenderer>();
            thigh.SetParent(l.hip,false);
            thigh.localPosition=new Vector3(0,-.145f,.006f);thigh.localScale=new Vector3(.212f,.171f,.22f);
            boot.SetParent(l.ankle,false);
            boot.localPosition=new Vector3(-.009f*side,-.027f,.06f);
            if(oldMesh&&oldRender)
            {
                var shin=VaelenVisualPivot(l.knee,"Vaelen / iron greave",new Vector3(0,-.135f,.012f));
                shin.localScale=new Vector3(.166f,.154f,.179f);
                shin.gameObject.AddComponent<MeshFilter>().sharedMesh=oldMesh.sharedMesh;
                shin.gameObject.AddComponent<MeshRenderer>().sharedMaterial=oldRender.sharedMaterial;
            }
            return l;
        }

        static void PlaceVaelenBoot(Adversary e,VaelenMotionState m,VaelenLegMotion l,int side,float cycle,float move,VaelenPose p)
        {
            if(l==null)return;
            const float stance=.63f;
            bool pilgrim=m.staff!=null;
            float longStep=pilgrim?.308f:.240f;
            float down=Mathf.Clamp01(m.yielded), flight=(cycle-stance)/(1-stance);
            float roll=cycle<stance?Mathf.Lerp(longStep,-longStep,cycle/stance):Mathf.Lerp(-longStep,longStep,VaelenEase(flight));
            float lift=cycle<stance?0:Mathf.Sin(flight*Mathf.PI)*(pilgrim?.148f:.123f);
            float toe=cycle<stance?0:Mathf.Sin(flight*2*Mathf.PI)*18;
            float forward=roll*move-side*p.lead;
            if(side>0&&down>0)forward-=.13f*down;
            var floor=new Vector3(side*((pilgrim?.165f:.173f)+p.spread),(pilgrim?.109f:.135f)+lift*move+(side>0?.047f*down:0),forward);
            var world=e.root.TransformPoint(m.bodyRest+Vector3.Scale(e.rig.localScale,floor));
            var point=e.rig.InverseTransformPoint(world);
            var start=l.hip.localPosition;
            var delta=point-start;
            float thigh=pilgrim?VaelenThigh:.304f,shin=pilgrim?VaelenShin:.292f;
            float distance=Mathf.Clamp(delta.magnitude,.16f,thigh+shin-.002f);
            var direction=delta.sqrMagnitude>.000001f?delta.normalized:Vector3.down;
            var along=Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;
            var reach=(distance*distance+thigh*thigh-shin*shin)/(2*distance);
            var arch=Mathf.Sqrt(Mathf.Max(0,thigh*thigh-reach*reach));
            var knee=start+direction*reach+along*arch;
            var end=start+direction*distance;
            l.hip.localRotation=Quaternion.FromToRotation(Vector3.down,knee-start);
            var calf=Quaternion.FromToRotation(Vector3.down,end-knee);
            l.knee.localRotation=Quaternion.Inverse(l.hip.localRotation)*calf;
            var sole=Quaternion.Inverse(e.rig.rotation)*e.root.rotation*Quaternion.Euler(toe*move,side*5,0);
            l.ankle.localRotation=Quaternion.Inverse(calf)*sole;
        }
    }
}
