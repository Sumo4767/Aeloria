using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float WidowReaperRadius=3.4f, WidowRakeWidth=.78f;
        bool arcOneSpiderPhaseTwo;
        float arcOneSpiderPhaseIntro,arcOneSpiderSidestep,arcOneSpiderSidestepDuration;
        Vector3 arcOneSpiderLockedDrop,arcOneSpiderLeapFrom,arcOneSpiderLeapTo;
        readonly LineRenderer[] widowPhaseLines=new LineRenderer[4];
        readonly Vector3[] widowRakeStarts=new Vector3[2],widowRakeEnds=new Vector3[2];
        int widowRakePulsed;

        void BuildWidowPhaseSilk()
        {
            for(int i=0;i<widowPhaseLines.Length;i++)
                widowPhaseLines[i]=SpiderSilkLine("Brood Unbound / woven attack tell "+i,.032f,13,
                    new Color(.82f,.67f,.99f,.90f));
        }

        void ClearWidowPhaseTell()
        {
            foreach(var line in widowPhaseLines)if(line)line.enabled=false;
        }

        Vector3 WidowPhaseGround(Vector3 point)
        {
            return new Vector3(
                Mathf.Clamp(point.x,arcOneSpiderFloor.x-12.52f,arcOneSpiderFloor.x+12.52f),
                arcOneSpiderFloor.y+.076f,
                Mathf.Clamp(point.z,arcOneSpiderFloor.z-8.51f,arcOneSpiderFloor.z+12.22f));
        }

        Vector3 WidowClipPath(Vector3 from,Vector3 desired,float radius)
        {
            Vector3 target=WidowPhaseGround(desired);
            target.y=from.y;
            Vector3 delta=target-from;delta.y=0;
            float length=delta.magnitude;
            if(length<.01f)return from;
            var dir=delta/length;
            if(Physics.SphereCast(from+Vector3.up*.79f,radius,dir,out var wall,length+.05f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                target=from+dir*Mathf.Clamp(wall.distance-.11f,0,length);
            return target;
        }

        void PrepareWidowPhaseTell(ThreadwidowAttack move)
        {
            if(move==ThreadwidowAttack.ReaperDrop)
            {
                arcOneSpiderLockedDrop=ArcOneSpiderTravelGoal(arcOneSpider,move);
                return;
            }
            if(move!=ThreadwidowAttack.WebRake)return;
            widowRakePulsed=0;
            var facing=arcOneSpider.root.forward;
            Vector3 center=WidowPhaseGround(arcOneSpiderAim);
            for(int i=0;i<2;i++)
            {
                // Two crossing floor seams stay locked from the first warning onward.
                Vector3 lane=Quaternion.Euler(0,i==0?35f:-35f,0)*facing;
                widowRakeStarts[i]=WidowClipPath(center,center-lane*6.6f,.16f);
                widowRakeEnds[i]=WidowClipPath(center,center+lane*6.6f,.16f);
            }
        }

        void DrawWidowThread(int index,Vector3 a,Vector3 b,float lift,float width,Color color)
        {
            var line=widowPhaseLines[index];
            if(!line)return;
            line.enabled=true;line.widthMultiplier=width;
            line.startColor=color;line.endColor=color;
            for(int i=0;i<line.positionCount;i++)
            {
                float t=i/(line.positionCount-1f);
                line.SetPosition(i,Vector3.Lerp(a,b,t)+Vector3.up*Mathf.Abs(Mathf.Sin(t*15f))*lift);
            }
        }

        void DrawWidowPhaseTell(float ready)
        {
            if(arcOneSpiderMove==ThreadwidowAttack.ReaperDrop)
            {
                Vector3 center=WidowPhaseGround(arcOneSpiderLockedDrop);
                float opacity=Mathf.Lerp(.60f,.98f,ready);
                var ink=new Color(.85f,.55f,.95f,opacity);
                // Four short brackets mark the impact area without a floating warning circle.
                for(int i=0;i<4;i++)
                {
                    var dir=Quaternion.Euler(0,45+90*i,0)*Vector3.forward;
                    var edge=center+dir*WidowReaperRadius;
                    var across=Vector3.Cross(Vector3.up,dir)*.70f;
                    DrawWidowThread(i,WidowPhaseGround(edge-across),WidowPhaseGround(edge+across),
                        ready*.08f,Mathf.Lerp(.040f,.078f,ready),ink);
                }
                return;
            }
            if(arcOneSpiderMove!=ThreadwidowAttack.WebRake)return;
            for(int i=0;i<2;i++)
            {
                if((widowRakePulsed&(1<<i))!=0)continue;
                var ink=i==0?new Color(.88f,.61f,.97f,.80f):new Color(.63f,.47f,.92f,.67f);
                DrawWidowThread(i,widowRakeStarts[i],widowRakeEnds[i],.055f+ready*.09f,
                    Mathf.Lerp(.034f,.093f,ready),ink);
            }
        }

        void BeginWidowRake()
        {
            arcOneSpiderActive=arcOneSpiderActiveDuration=1.02f;
            DrawWidowPhaseTell(.73f);
        }

        void TickWidowRake(float dt)
        {
            var foe=arcOneSpider;
            arcOneSpiderActive=Mathf.Max(0,arcOneSpiderActive-dt);
            float age=arcOneSpiderActiveDuration-arcOneSpiderActive;
            for(int i=0;i<2;i++)
            {
                float fire=i==0?.21f:.63f;
                float pulse=age-fire;
                if(pulse<0)continue;
                var a=widowRakeStarts[i];var b=widowRakeEnds[i];
                if((widowRakePulsed&(1<<i))==0)
                {
                    widowRakePulsed|=1<<i;
                    for(int j=1;j<=6;j++)
                        BossBurst(Vector3.Lerp(a,b,j/7f),0,BossInk.Silk,j==3?.41f:0f,4,b-a,43f);
                    var player=walker.position;var flat=new Vector3(player.x,a.y,player.z);
                    Vector3 lane=b-a;
                    float along=Mathf.Clamp01(Vector3.Dot(flat-a,lane)/Mathf.Max(.001f,lane.sqrMagnitude));
                    var closest=Vector3.Lerp(a,b,along);
                    if(Mathf.Abs(player.y-a.y)<1.48f&&(flat-closest).sqrMagnitude<=WidowRakeWidth*WidowRakeWidth&&
                        TetherWorldClear(closest+Vector3.up*.61f,player+Vector3.up*.61f))
                    {
                        ApplyWalkerHarm(foe,16,false);
                        if(!foe.root||!arcOneSpiderFighting||widow!=foe)return;
                    }
                }
                if(pulse<.21f)
                    DrawWidowThread(i,a,b,.25f*(1-pulse/.21f),.16f,
                        new Color(1,.82f,1,1-pulse/.25f));
                else if(widowPhaseLines[i])widowPhaseLines[i].enabled=false;
            }
            DrawWidowPhaseTell(1f);
            PoseArcOneSpider(0,.28f,.64f*Mathf.Sin(age*16f)*Mathf.Sin(age*16f),0);
            if(arcOneSpiderActive<=0)
            {
                ClearWidowPhaseTell();
                foe.recover=ArcOneSpiderRecovery(ThreadwidowAttack.WebRake);
            }
        }

        bool TryWidowReposition()
        {
            var f=arcOneSpider;
            if(f==null||!f.root||arcOneSpiderStep.sqrMagnitude<.1f)return false;
            var start=f.root.position;
            float length=SpiderRandom(arcOneSpiderPhaseTwo?1.33f:.85f,arcOneSpiderPhaseTwo?2.25f:1.58f);
            var end=WidowClipPath(start,start+arcOneSpiderStep.normalized*length,.33f);
            if((end-start).sqrMagnitude<.32f)return false;
            arcOneSpiderLeapFrom=start;arcOneSpiderLeapTo=end;
            arcOneSpiderSidestep=arcOneSpiderSidestepDuration=arcOneSpiderPhaseTwo?.37f:.42f;
            return true;
        }

        void TickWidowReposition(float dt)
        {
            var f=arcOneSpider;
            arcOneSpiderSidestep=Mathf.Max(0f,arcOneSpiderSidestep-dt);
            float t=1f-arcOneSpiderSidestep/arcOneSpiderSidestepDuration;
            if(f.tetherRootLeft<=0f)
                TryStepArcOneSpider(Vector3.Lerp(arcOneSpiderLeapFrom,arcOneSpiderLeapTo,Mathf.SmoothStep(0,1,t))-f.root.position);
            arcOneSpiderHop=Mathf.Sin(Mathf.PI*t)*(arcOneSpiderPhaseTwo?.92f:.66f);
            if(arcOneSpiderSidestep<=0f)
            {
                arcOneSpiderHop=0;arcOneSpiderPaceLeft=0;
                arcOneSpiderLand=.22f;f.recover=Mathf.Max(f.recover,.24f);
            }
            PoseArcOneSpider(0,.21f,arcOneSpiderLand/.28f,0);
        }
    }
}
