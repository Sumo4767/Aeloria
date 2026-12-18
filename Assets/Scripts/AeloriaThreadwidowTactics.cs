using System;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        enum WidowPace { Wait, Approach, SideBurst, Recoil }
        System.Random arcOneSpiderTactics;
        readonly float[] arcOneSpiderWeights=new float[9];
        ThreadwidowAttack arcOneSpiderLast,arcOneSpiderPrevious;
        WidowPace arcOneSpiderPace;
        Vector3 arcOneSpiderStep,arcOneSpiderPreviousWalker,arcOneSpiderAttackOrigin,arcOneSpiderAttackGoal;
        float arcOneSpiderPaceLeft,arcOneSpiderOutward,arcOneSpiderActive,arcOneSpiderActiveDuration,arcOneSpiderHop;
        bool arcOneSpiderActionContact,arcOneSpiderVolleyTouched;
        readonly LineRenderer[] arcOneSpiderFlankTell=new LineRenderer[2],arcOneSpiderFlankWeb=new LineRenderer[2];
        readonly Vector3[] arcOneSpiderFlankAt=new Vector3[2],arcOneSpiderFlankVel=new Vector3[2];
        readonly float[] arcOneSpiderFlankLeft=new float[2];

        bool ArcOneSpiderWounded=>arcOneSpiderPhaseTwo;
        float SpiderRandom(float min,float max)=>(float)arcOneSpiderTactics.NextDouble()*(max-min)+min;

        void BuildArcOneSpiderAttackSilk()
        {
            BuildWidowPhaseSilk();
            var ink=new Color(.77f,.65f,.92f,.85f);
            for(int i=0;i<2;i++)
            {
                arcOneSpiderFlankTell[i]=SpiderSilkLine("Strained flank thread "+i,.016f,12,ink);
                arcOneSpiderFlankWeb[i]=SpiderSilkLine("Unspooled flank spindle "+i,.045f,7,ink);
            }
        }

        void ResetArcOneSpiderTactics()
        {
            arcOneSpiderTactics=new System.Random(UnityEngine.Random.Range(1,int.MaxValue));
            arcOneSpiderLast=arcOneSpiderPrevious=ThreadwidowAttack.None;
            arcOneSpiderOutward=0;arcOneSpiderPreviousWalker=walker.position;
            ResetArcOneSpiderMotion();
        }

        void ResetArcOneSpiderMotion()
        {
            arcOneSpiderPace=WidowPace.Wait;arcOneSpiderPaceLeft=0;arcOneSpiderStep=Vector3.zero;
            arcOneSpiderActive=arcOneSpiderActiveDuration=arcOneSpiderHop=arcOneSpiderSidestep=0;
            arcOneSpiderActionContact=arcOneSpiderVolleyTouched=false;
            for(int i=0;i<2;i++)
            {
                arcOneSpiderFlankLeft[i]=0;
                if(arcOneSpiderFlankTell[i])arcOneSpiderFlankTell[i].enabled=false;
                if(arcOneSpiderFlankWeb[i])arcOneSpiderFlankWeb[i].enabled=false;
            }
        }

        void MeasureArcOneSpiderSpacing(Vector3 p,float dt)
        {
            var from=p-arcOneSpider.root.position;from.y=0;
            var velocity=(p-arcOneSpiderPreviousWalker)/Mathf.Max(.012f,dt);velocity.y=0;
            float outward=from.sqrMagnitude>.01f?Vector3.Dot(Vector3.ClampMagnitude(velocity,8f),from.normalized):0;
            arcOneSpiderOutward=Mathf.Lerp(arcOneSpiderOutward,outward,1f-Mathf.Exp(-dt*5f));
            arcOneSpiderPreviousWalker=p;
        }

        // Sample once per opening. Hard range gates and the two-move memory keep
        // the variation readable; wounded changes the mix, not player reaction time.
        ThreadwidowAttack ChooseArcOneSpiderAttack(float d)
        {
            var w=arcOneSpiderWeights;Array.Clear(w,0,w.Length);
            bool wounded=ArcOneSpiderWounded;
            w[(int)ThreadwidowAttack.TwinNeedle]=d is >=.72f and <=6.1f?5.2f:0;
            w[(int)ThreadwidowAttack.Shear]=d is >=.72f and <=6.5f?(d<4.5f?5.5f:3):0;
            w[(int)ThreadwidowAttack.CastWeb]=d is >=4.1f and <=17.4f?(d>8?7:3):0;
            w[(int)ThreadwidowAttack.SkitterLunge]=d is >=3.45f and <=11.0f?(d>6?7.3f:3.35f)+(wounded?2.4f:0):0;
            w[(int)ThreadwidowAttack.SpindleFan]=d is >=5.15f and <=16.65f?(d>9?6.4f:3.3f)+(wounded?4.6f:0):0;
            w[(int)ThreadwidowAttack.Loomfall]=d is >=1.45f and <=9.5f?(wounded?9.4f:2.9f)+(d<4.8f?2.2f:0):0;
            if(wounded){
                w[(int)ThreadwidowAttack.ReaperDrop]=d is >=2.15f and <=13.2f&&arcOneSpiderSeveredCount<4&&arcOneSpider.tetherRootLeft<=0?12.6f:0;
                w[(int)ThreadwidowAttack.WebRake]=d is >=1.2f and <=14f?11.4f:0;
            }
            if(arcOneSpiderOutward>1.35f)
            {
                w[(int)ThreadwidowAttack.TwinNeedle]*=.63f;
                w[(int)ThreadwidowAttack.SkitterLunge]*=1.50f;
                w[(int)ThreadwidowAttack.SpindleFan]*=1.29f;
            }
            else if(arcOneSpiderOutward<-1.75f)
            {
                w[(int)ThreadwidowAttack.Shear]*=1.25f;
                w[(int)ThreadwidowAttack.CastWeb]*=.68f;
            }
            if(arcOneSpiderSeveredCount>0)
            {
                int claws=(ThreadwidowLimbSevered(0)?0:1)+(ThreadwidowLimbSevered(4)?0:1);
                w[(int)ThreadwidowAttack.TwinNeedle]*=claws==0?0:claws==1?.52f:1;
                bool forelegs=claws>0||!ThreadwidowLimbSevered(1)||!ThreadwidowLimbSevered(5);
                w[(int)ThreadwidowAttack.Shear]*=!forelegs?0:arcOneSpiderSeveredCount>=6?.46f:.84f;
                // With the front gone, close-range silk still threatens the player
                // but no invisible claw performs a contact attack.
                if(!forelegs&&d>=.60f&&d<4.1f)w[(int)ThreadwidowAttack.CastWeb]=3.4f;
                w[(int)ThreadwidowAttack.SkitterLunge]*=arcOneSpiderSeveredCount>=5?0:.66f;
                w[(int)ThreadwidowAttack.Loomfall]*=arcOneSpiderSeveredCount>=3?0:.72f;
                w[(int)ThreadwidowAttack.SpindleFan]*=1f+arcOneSpiderSeveredCount*.095f;
            }
            if(arcOneSpider.tetherRootLeft>0)
            {
                w[(int)ThreadwidowAttack.SkitterLunge]=0;
                w[(int)ThreadwidowAttack.Loomfall]=0;
            }
            int n=0;for(int i=1;i<w.Length;i++)if(w[i]>0)n++;
            if(n>=3)w[(int)arcOneSpiderLast]=0;
            else if(n==2)w[(int)arcOneSpiderLast]*=.17f; // two legal ranges should not become a strict A/B loop
            if(n>2)w[(int)arcOneSpiderPrevious]*=.37f;
            float total=0;for(int i=1;i<w.Length;i++)total+=w[i];
            if(total<=0)return ThreadwidowAttack.None;
            float roll=SpiderRandom(0,total);
            for(int i=1;i<w.Length;i++)
            {
                if(w[i]<=0)continue;
                roll-=w[i];if(roll<=0)return (ThreadwidowAttack)i;
            }
            return ThreadwidowAttack.None;
        }

        float ArcOneSpiderWindTime(ThreadwidowAttack move)=>move switch
        {
            ThreadwidowAttack.TwinNeedle=>1.08f,ThreadwidowAttack.Shear=>.91f,ThreadwidowAttack.CastWeb=>1.12f,
            ThreadwidowAttack.SkitterLunge=>1.02f,ThreadwidowAttack.SpindleFan=>1.24f,ThreadwidowAttack.Loomfall=>1.27f,
            ThreadwidowAttack.ReaperDrop=>1.19f,ThreadwidowAttack.WebRake=>1.10f,
            _=>1.1f
        };
        float ArcOneSpiderRecovery(ThreadwidowAttack move)=>move switch
        {
            ThreadwidowAttack.TwinNeedle=>SpiderRandom(1.13f,1.62f),
            ThreadwidowAttack.Shear=>SpiderRandom(1.06f,1.52f),
            ThreadwidowAttack.CastWeb=>SpiderRandom(1.38f,1.86f),
            ThreadwidowAttack.SpindleFan=>SpiderRandom(1.58f,2.02f),
            ThreadwidowAttack.SkitterLunge=>SpiderRandom(1.23f,1.72f),
            ThreadwidowAttack.Loomfall=>SpiderRandom(1.52f,1.92f),
            ThreadwidowAttack.ReaperDrop=>SpiderRandom(1.68f,2.10f),
            ThreadwidowAttack.WebRake=>SpiderRandom(1.35f,1.74f),
            _=>1.22f
        };

        static bool ArcOneSpiderUsesSilk(ThreadwidowAttack move)=>move is ThreadwidowAttack.CastWeb or ThreadwidowAttack.SpindleFan;

        bool TryStepArcOneSpider(Vector3 step)
        {
            var foe=arcOneSpider;
            if(foe==null||!foe.root||step.sqrMagnitude<.000001f)return false;
            step.y=0;
            var next=foe.root.position+step;var local=next-arcOneSpiderFloor;
            if(Mathf.Abs(local.x)>=12.6f||local.z<=-8.6f||local.z>=12.3f)return false;
            float length=step.magnitude;
            if(Physics.SphereCast(foe.root.position+Vector3.up*.74f,.33f,step/length,out _,length+.09f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            foe.root.position=next;return true;
        }

        float TickArcOneSpiderSpacing(Vector3 to,float d,float dt)
        {
            var f=arcOneSpider;if(f.recover>.47f||f.tetherRootLeft>0||d<.06f)return 0;
            Vector3 ahead=to/d;
            arcOneSpiderPaceLeft=Mathf.Max(0,arcOneSpiderPaceLeft-dt);
            if(arcOneSpiderPaceLeft<=0)
            {
                float r=SpiderRandom(0,1);
                float side=SpiderRandom(0,1)>.5f?1:-1;
                Vector3 cross=Vector3.Cross(Vector3.up,ahead)*side;
                if(d<2.05f&&r<.55f)
                {arcOneSpiderPace=WidowPace.Recoil;arcOneSpiderStep=-ahead*.88f+cross*.26f;arcOneSpiderPaceLeft=SpiderRandom(.20f,.35f);}
                else if(r<(d>8?.24f:.45f))
                {
                    arcOneSpiderPace=WidowPace.SideBurst;
                    arcOneSpiderStep=(cross*.92f+ahead*(d>5?.40f:-.18f)).normalized;
                    arcOneSpiderPaceLeft=SpiderRandom(.20f,.44f);
                }
                else if(d>8.15f||(d>4.4f&&r>.58f)||r>.78f)
                {arcOneSpiderPace=WidowPace.Approach;arcOneSpiderStep=ahead;arcOneSpiderPaceLeft=SpiderRandom(.38f,.79f);}
                else
                {arcOneSpiderPace=WidowPace.Wait;arcOneSpiderStep=Vector3.zero;arcOneSpiderPaceLeft=SpiderRandom(.22f,.60f);}
            }
            if((arcOneSpiderPace is WidowPace.SideBurst or WidowPace.Recoil)&&
                arcOneSpiderSeveredCount<4&&f.tetherChillLeft<=0&&TryWidowReposition())return .12f;
            float speed=arcOneSpiderPace switch{WidowPace.Approach=>3.12f,WidowPace.SideBurst=>5.35f,
                WidowPace.Recoil=>4.25f,_=>0};
            if(speed<=0)return 0;
            Vector3 wish=arcOneSpiderPace==WidowPace.Approach?ahead:arcOneSpiderStep;
            speed*=Mathf.Max(.44f,1f-arcOneSpiderSeveredCount*.085f);
            if(f.tetherChillLeft>0)speed*=.56f;
            if(!TryStepArcOneSpider(wish*(speed*dt))){arcOneSpiderPaceLeft=0;return 0;}
            return arcOneSpiderPace==WidowPace.SideBurst?1f:.74f;
        }

        void BeginArcOneSpiderTravelStrike(ThreadwidowAttack move)
        {
            var f=arcOneSpider;
            arcOneSpiderAttackOrigin=f.root.position;
            // Reaper Drop commits to the indicated landing point during its windup.
            arcOneSpiderAttackGoal=move==ThreadwidowAttack.ReaperDrop?arcOneSpiderLockedDrop:ArcOneSpiderTravelGoal(f,move);
            if(move==ThreadwidowAttack.SkitterLunge)
                BossBurst(f.root.position+f.root.forward*.65f,0f,BossInk.Silk,.59f,23,f.root.forward,40f);
            arcOneSpiderActive=arcOneSpiderActiveDuration=move switch{
                ThreadwidowAttack.ReaperDrop=>.86f,ThreadwidowAttack.SkitterLunge=>.45f,_=>.61f};
            arcOneSpiderActionContact=false;arcOneSpiderHop=0;
        }

        Vector3 ArcOneSpiderTravelGoal(Adversary f,ThreadwidowAttack move){
            Vector3 origin=f.root.position;
            if(f.tetherRootLeft>0)return origin;
            Vector3 direction=arcOneSpiderAim-origin;direction.y=0;
            float range=direction.magnitude;
            if(range<.03f)direction=f.root.forward;else direction/=range;
            float travel=move==ThreadwidowAttack.SkitterLunge?Mathf.Clamp(range-1.25f,2.4f,6.5f):
                Mathf.Clamp(range-1.65f,0,move==ThreadwidowAttack.ReaperDrop?8.3f:4.8f);
            if(Physics.SphereCast(origin+Vector3.up*.74f,.33f,direction,out var wall,travel+.09f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))travel=Mathf.Min(travel,Mathf.Max(0f,wall.distance-.12f));
            Vector3 goal=origin+direction*travel;
            goal.x=Mathf.Clamp(goal.x,arcOneSpiderFloor.x-12.55f,arcOneSpiderFloor.x+12.55f);
            goal.z=Mathf.Clamp(goal.z,arcOneSpiderFloor.z-8.55f,arcOneSpiderFloor.z+12.25f);
            return goal;
        }

        void TickArcOneSpiderTravelStrike(float dt)
        {
            var f=arcOneSpider;
            var move=arcOneSpiderMove;
            bool reaper=move==ThreadwidowAttack.ReaperDrop;
            bool vault=reaper||move==ThreadwidowAttack.Loomfall;
            Vector3 old=f.root.position;
            arcOneSpiderActive=Mathf.Max(0,arcOneSpiderActive-dt);
            float t=1f-arcOneSpiderActive/arcOneSpiderActiveDuration;
            float route=vault?Mathf.SmoothStep(0,1,t):1-Mathf.Pow(1-t,1.30f);
            var toward=Vector3.Lerp(arcOneSpiderAttackOrigin,arcOneSpiderAttackGoal,route)-old;
            if(f.tetherRootLeft<=0)TryStepArcOneSpider(toward);
            float lift=reaper?2.65f:vault?1.82f:.68f;
            if(arcOneSpiderSeveredCount>=4)lift*=.40f;
            arcOneSpiderHop=Mathf.Sin(Mathf.PI*t)*lift;
            if(reaper&&arcOneSpiderActive>0)DrawWidowPhaseTell(.92f);
            PoseArcOneSpider(vault?0:.96f,vault?.38f:.17f,0,0);
            if(!vault&&!arcOneSpiderActionContact&&t>=.09f)
            {
                var at=f.root.position;var test=walker.position;test.y=at.y;
                Vector3 strikeOffset=f.root.forward*1.65f;
                float pre=Vector3.Dot(test-old,f.root.forward);
                if(Mathf.Abs(walker.position.y-at.y)<1.52f&&pre>-.4f&&
                    ArcOneSpiderSegmentGap(test,old+strikeOffset,at+strikeOffset)<1.62f&&
                    TetherWorldClear(at+Vector3.up*.86f,walker.position+Vector3.up*.86f))
                {
                    arcOneSpiderActionContact=true;HurtWalker(f,23);
                    if(!f.root||f.guardStagger>0){arcOneSpiderActive=arcOneSpiderHop=0;return;}
                }
            }
            if(arcOneSpiderActive>0)return;
            arcOneSpiderHop=0;arcOneSpiderLand=.28f;
            f.recover=ArcOneSpiderRecovery(move);
            if(!vault)return;
            ClearWidowPhaseTell();
            if(reaper&&(f.tetherRootLeft>0||FlatDistance(f.root.position,arcOneSpiderLockedDrop)>.95f)){
                PoseArcOneSpider(0,0,1,0);return;
            }
            float landingRadius=reaper?WidowReaperRadius:WidowLoomRadius;
            BossBurst(f.root.position,landingRadius,reaper?BossInk.Ichor:BossInk.Silk,reaper?1.97f:1.83f,54);
            if(Mathf.Abs(walker.position.y-f.root.position.y)<1.55f&&
                FlatDistance(walker.position,f.root.position)<=landingRadius&&
                TetherWorldClear(f.root.position+Vector3.up*.9f,walker.position+Vector3.up*.9f))
            {
                // An impact on the ground isn't a blade: it can be dodged, not parried.
                ApplyWalkerHarm(f,reaper?30:26,false);
            }
            PoseArcOneSpider(0,0,1,0);
        }

        static float ArcOneSpiderSegmentGap(Vector3 p,Vector3 a,Vector3 b)
        {
            Vector3 step=b-a;
            float along=Mathf.Clamp01(Vector3.Dot(p-a,step)/Mathf.Max(.00001f,step.sqrMagnitude));
            return (p-a-step*along).magnitude;
        }

        Vector3 ArcOneSpiderSilkDirection(Vector3 from,int side)
        {
            Vector3 heading=(arcOneSpiderAim-from).normalized;
            return Quaternion.Euler(0,side*17.5f,0)*heading;
        }

        void LaunchArcOneSpiderSilk(bool fan)
        {
            var from=arcOneSpiderArt.silkMouth.position;
            arcOneSpiderWebAt=from;arcOneSpiderWebVelocity=ArcOneSpiderSilkDirection(from,0)*(fan?13.9f:14.7f);
            arcOneSpiderWebLeft=1.35f;arcOneSpiderVolleyTouched=false;
            for(int i=0;i<2;i++)
            {
                arcOneSpiderFlankLeft[i]=fan?1.35f:0;
                arcOneSpiderFlankAt[i]=from;
                arcOneSpiderFlankVel[i]=ArcOneSpiderSilkDirection(from,i==0?-1:1)*13.9f;
                if(arcOneSpiderFlankTell[i])arcOneSpiderFlankTell[i].enabled=false;
            }
        }

        void DrawArcOneSpiderFanThreads(Vector3 from,float ready)
        {
            float length=Vector3.Distance(from,arcOneSpiderAim);
            for(int i=0;i<2;i++)
            {
                var line=arcOneSpiderFlankTell[i];if(!line)continue;
                line.enabled=ready>.14f&&arcOneSpiderMove==ThreadwidowAttack.SpindleFan;
                if(!line.enabled)continue;
                line.widthMultiplier=Mathf.Lerp(.013f,.041f,ready);
                var to=from+ArcOneSpiderSilkDirection(from,i==0?-1:1)*length;
                for(int j=0;j<line.positionCount;j++)
                {
                    float t=j/(line.positionCount-1f);
                    var sag=Vector3.down*Mathf.Sin(t*Mathf.PI)*(.46f-.40f*ready);
                    line.SetPosition(j,Vector3.Lerp(from,to,t)+sag);
                }
            }
        }

        void StepArcOneSpiderSilk(float dt,ref Vector3 at,Vector3 velocity,ref float left,LineRenderer sprite)
        {
            if(!sprite)return;
            if(left<=0){sprite.enabled=false;return;}
            left=Mathf.Max(0,left-dt);
            var next=at+velocity*dt;
            if(!TetherWorldClear(at,next))left=0;
            else if(!arcOneSpiderVolleyTouched&&ArcOneSpiderSegmentGap(walker.position+Vector3.up*.91f,at,next)<.53f)
            {
                left=0;arcOneSpiderVolleyTouched=true;
                if(arcOneSpider!=null)HurtWalker(arcOneSpider,arcOneSpiderMove==ThreadwidowAttack.SpindleFan?16:18);
            }
            at=next;sprite.enabled=left>0;
            if(!sprite.enabled)return;
            var tail=velocity.normalized;
            var sideways=Vector3.Cross(Vector3.up,tail);
            for(int i=0;i<sprite.positionCount;i++)
                sprite.SetPosition(i,next-tail*(i*.24f)+sideways*(i*.028f*Mathf.Sin(i*2.07f+arcOneSpiderAge*19f)));
        }

        void ClearArcOneSpiderTell()
        {
            if(arcOneSpiderThreat)arcOneSpiderThreat.enabled=false;
            foreach(var tell in arcOneSpiderFlankTell)if(tell)tell.enabled=false;
            ClearWidowPhaseTell();
        }

        bool ArcOneSpiderSilkInFlight=>arcOneSpiderWebLeft>0||arcOneSpiderFlankLeft[0]>0||arcOneSpiderFlankLeft[1]>0;
    }
}