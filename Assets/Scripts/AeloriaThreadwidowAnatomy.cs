using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int ThreadwidowTorso=-1,ThreadwidowMiss=-2,ThreadwidowLegCount=8;
        const float ThreadwidowMeleeHeight=1.16f;
        readonly float[] arcOneSpiderLimbHp=new float[ThreadwidowLegCount];
        readonly ThreadwidowSeverFx[] arcOneSpiderFragments=new ThreadwidowSeverFx[ThreadwidowLegCount];
        int arcOneSpiderBladePart=ThreadwidowMiss,arcOneSpiderSeveredCount,arcOneSpiderMissingMask;
        bool ThreadwidowLimbSevered(int index)=>(arcOneSpiderMissingMask&(1<<index))!=0;
        sealed class ThreadwidowSeverFx
        {
            public Transform fragment;
            public Vector3 velocity,spin;
            public float age;
            public readonly Transform[] blood=new Transform[7];
            public readonly Vector3[] bloodVelocity=new Vector3[7];
        }

        void ResetThreadwidowLimbState()
        {
            arcOneSpiderSeveredCount=arcOneSpiderMissingMask=0;
            arcOneSpiderBladePart=ThreadwidowMiss;
            for(int i=0;i<ThreadwidowLegCount;i++)
            {
                arcOneSpiderLimbHp[i]=i%4<2?28f:22f;
                SetThreadwidowLegVisible(i,true);
                ClearThreadwidowSeverFx(i);
            }
        }

        float ThreadwidowLegLean()
        {
            int left=0,right=0;
            for(int i=0;i<4;i++)
            {
                if(ThreadwidowLimbSevered(i))left++;
                if(ThreadwidowLimbSevered(i+4))right++;
            }
            return Mathf.Clamp((right-left)*.28f,-1f,1f);
        }

        void SetThreadwidowLegVisible(int i,bool visible)
        {
            var art=arcOneSpiderArt;
            if(art==null)return;
            art.knees[i].gameObject.SetActive(visible);
            art.stilt[i].gameObject.SetActive(visible);
            art.hooks[i].gameObject.SetActive(visible);
            art.veins[i].gameObject.SetActive(visible);
        }

        // Evaluate actual animated anatomy. The chest and abdomen are the damage
        // volumes; legs are secondary, separately breakable contact targets.
        bool FindThreadwidowBladePart(float reach,float low,float high,out float nearest)
        {
            nearest=float.PositiveInfinity;
            arcOneSpiderBladePart=ThreadwidowMiss;
            Vector3 from=walker.position+Vector3.up*1.05f;
            var a=arcOneSpiderArt;
            ThreadwidowBladeBodyPoint(from,a.breast.position,.94f,reach,low,high,ref nearest);
            ThreadwidowBladeBodyPoint(from,a.abdomen.position,1.08f,reach,low,high,ref nearest);
            for(int i=0;i<ThreadwidowLegCount;i++)
            {
                if(ThreadwidowLimbSevered(i))continue;
                Vector3 hip=a.root.TransformPoint(a.hips[i]);
                Vector3 knee=a.knees[i].position;
                Vector3 ankle=a.root.TransformPoint(a.ankles[i]);
                ThreadwidowBladeLegSegment(from,hip,knee,i,reach,low,high,ref nearest);
                ThreadwidowBladeLegSegment(from,knee,ankle,i,reach,low,high,ref nearest);
            }
            return arcOneSpiderBladePart!=ThreadwidowMiss;
        }

        void ThreadwidowBladeBodyPoint(Vector3 from,Vector3 center,float radius,float reach,float low,float high,ref float nearest)
        {
            float y=Mathf.Clamp(center.y,from.y-ThreadwidowMeleeHeight,from.y+ThreadwidowMeleeHeight);
            var centerSlice=new Vector3(center.x,y,center.z);
            float rise=Mathf.Abs(center.y-y);
            if(rise>=radius)return;
            var outward=Vector3.ProjectOnPlane(centerSlice-from,Vector3.up);
            float flatRadius=Mathf.Sqrt(radius*radius-rise*rise);
            Vector3 point=outward.sqrMagnitude>.001f?
                centerSlice-outward.normalized*Mathf.Min(flatRadius,Mathf.Max(0,outward.magnitude-.06f)):centerSlice+(bladeFacing*Vector3.forward)*.06f;
            TryThreadwidowBladePoint(from,point,ThreadwidowTorso,reach,low,high,ref nearest);
        }

        void ThreadwidowBladeLegSegment(Vector3 from,Vector3 start,Vector3 end,int part,float reach,float low,float high,ref float nearest)
        {
            // A shank swings several metres, so sample it across its length
            // instead of leaving a single invisible target at the planted foot.
            for(int sample=0;sample<=8;sample++)
                TryThreadwidowBladePoint(from,Vector3.Lerp(start,end,sample/8f),part,reach,low,high,ref nearest);
        }

        void TryThreadwidowBladePoint(Vector3 from,Vector3 point,int part,float reach,float low,float high,ref float nearest)
        {
            Vector3 offset=point-from;
            if(Mathf.Abs(offset.y)>ThreadwidowMeleeHeight)return;
            offset.y=0;
            float distance=offset.magnitude;
            if(distance<.04f||distance>reach||distance>=nearest)return;
            float angle=Vector3.SignedAngle(bladeFacing*Vector3.forward,offset,Vector3.up);
            if(angle<low||angle>high||!TetherWorldClear(from,point))return;
            nearest=distance;arcOneSpiderBladePart=part;arcOneSpiderBladeContact=point;
        }

        // Called only for a resolved player's sword swing. Magic and other
        // damage sources always hurt the boss itself and never reuse a leg hit.
        float AdjustThreadwidowBladeDamage(Adversary foe,float strength)
        {
            if(!TryArcOneSpiderBlade(foe,out _))return 0;
            int i=arcOneSpiderBladePart;
            if(i==ThreadwidowTorso)return strength;
            if(i<0||i>=ThreadwidowLegCount||ThreadwidowLimbSevered(i))return 0;
            arcOneSpiderLimbHp[i]=Mathf.Max(0,arcOneSpiderLimbHp[i]-strength*(bladePattern==2?1.22f:1f));
            if(arcOneSpiderLimbHp[i]<=0)
            {
                arcOneSpiderMissingMask|=1<<i;
                arcOneSpiderSeveredCount++;
                SpillThreadwidowLeg(i);
                SetThreadwidowLegVisible(i,false);
                // Break the current physical tell rather than letting missing limbs hit.
                foe.guardStagger=Mathf.Max(foe.guardStagger,.38f);
                foe.recover=Mathf.Max(foe.recover,.72f);
                StoryNote("Leg severed  /  "+arcOneSpiderSeveredCount+" of 8. "+(arcOneSpiderSeveredCount>=2?
                    "The lower torso is exposed.":"The Threadwidow buckles."));
            }
            // Leg wounds still count as blows, but the torso remains the best target.
            return strength*.24f;
        }

        void SpillThreadwidowLeg(int i)
        {
            var leg=arcOneSpiderArt.stilt[i];
            var side=arcOneSpider.root.right*(i<4?-1:1);
            var fx=new ThreadwidowSeverFx();
            var chitin=EchoArtMaterial("Severed Threadwidow obsidian",new Color32(46,25,40,255));
            var ichor=EchoArtMaterial("Threadwidow crimson pixels",new Color32(179,31,60,255),true);
            var core=EchoArtMaterial("Threadwidow red sparks",new Color32(224,77,77,255),true);
            fx.fragment=EchoArtPiece(arcOneSpiderArena,"Severed chitin",Vector3.zero,new Vector3(.28f,Mathf.Min(2.8f,leg.localScale.y*.7f),.30f),chitin,true);
            fx.fragment.SetPositionAndRotation(leg.position,leg.rotation);
            fx.velocity=side*3.9f+arcOneSpider.root.forward*.8f+Vector3.up*1.8f;
            fx.spin=new Vector3(113f,163f,218f)*(i<4?-1f:1f);
            for(int j=0;j<fx.blood.Length;j++)
            {
                float phi=(i*1.9f+j*2.399963f);
                Vector3 fan=arcOneSpider.root.forward*Mathf.Sin(phi)+side*(.55f+Mathf.Cos(phi)*.45f);
                fx.blood[j]=EchoArtPiece(arcOneSpiderArena,"Pixel ichor",Vector3.zero,Vector3.one*(.075f+.028f*(j%3)),j%3==0?core:ichor);
                fx.blood[j].position=arcOneSpiderBladeContact+Vector3.up*.16f;
                fx.bloodVelocity[j]=fan*(1.8f+j*.27f)+Vector3.up*(1.0f+(j%4)*.46f);
            }
            arcOneSpiderFragments[i]=fx;
        }

        void ClearThreadwidowSeverFx(int i)
        {
            var fx=arcOneSpiderFragments[i];
            if(fx==null)return;
            if(fx.fragment){fx.fragment.gameObject.SetActive(false);Destroy(fx.fragment.gameObject);}
            foreach(var piece in fx.blood)if(piece){piece.gameObject.SetActive(false);Destroy(piece.gameObject);}
            arcOneSpiderFragments[i]=null;
        }

        void TickThreadwidowSeverFx(float dt)
        {
            float stone=arcOneSpiderFloor.y+.12f;
            for(int i=0;i<ThreadwidowLegCount;i++)
            {
                var fx=arcOneSpiderFragments[i];
                if(fx==null)continue;
                fx.age+=dt;
                if(fx.age>3.4f){ClearThreadwidowSeverFx(i);continue;}
                if(fx.fragment&&fx.fragment.position.y>stone+.04f)
                {
                    fx.velocity+=Vector3.down*(dt*12.4f);
                    Vector3 next=fx.fragment.position+fx.velocity*dt;
                    var from=fx.fragment.position;
                    if(Physics.Linecast(from,next,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))next=from;
                    if(next.y<=stone+.04f)
                    {
                        next.y=stone;
                        fx.fragment.rotation=Quaternion.Euler(0,fx.fragment.eulerAngles.y,90);
                    }
                    else fx.fragment.Rotate(fx.spin*dt);
                    fx.fragment.position=next;
                }
                for(int j=0;j<fx.blood.Length;j++)
                {
                    var piece=fx.blood[j];
                    if(!piece||!piece.gameObject.activeSelf)continue;
                    if(fx.age>.72f+(j%3)*.12f){piece.gameObject.SetActive(false);continue;}
                    fx.bloodVelocity[j]+=Vector3.down*(dt*11.7f);
                    Vector3 next=piece.position+fx.bloodVelocity[j]*dt;
                    next.y=Mathf.Max(stone,next.y);
                    piece.position=next;
                }
            }
        }
    }
}