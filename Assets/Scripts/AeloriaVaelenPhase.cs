using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    const float VaelenSecondThreshold=.49f;
    const float VaelenGuillotineReach=4.15f,VaelenGuillotineHalfWidth=.63f,VaelenTollRadius=2.20f;
    const float VaelenShiftDuration=.92f;

    internal static float VaelenEncounterHealth(bool returned)=>returned?242f:162f;
    internal static bool VaelenCrossesThreshold(float before,float after,float max)=>
        before>max*VaelenSecondThreshold&&after<=max*VaelenSecondThreshold;

    float VaelenPhaseHealth(Adversary e,float proposed)
    {
        if(e.type!=Vaelen||e.ally||e.down)return proposed;
        var s=VaelenSpecials(e);
        if(s.secondPhase||!VaelenCrossesThreshold(e.health,proposed,e.max))return proposed;
        ClearVaelenSpecial(e);
        s.secondPhase=true;s.shiftLeft=VaelenShiftDuration;
        s.guillotineGap=.35f;s.tollGap=.55f;
        e.pending=false;e.warm=0;e.manaWind=false;
        e.guardLeft=0;e.guardGap=Mathf.Max(1.55f,e.guardGap);
        e.recover=Mathf.Max(e.recover,VaelenShiftDuration);e.poseRelease=0;
        vaelenCastLife=0;if(vaelenCastArc)vaelenCastArc.gameObject.SetActive(false);
        BossBurst(e.root.position+Vector3.up*1.03f,0f,BossInk.Ember,.82f,30,e.root.forward,140f);
        PlayVaelenAttackCue(e,s,true,true);
        StoryNote("Phase II: Vaelen breaks the seal on his cross.");
        // A huge first blow still reaches the phase break, never the defeat branch.
        return Mathf.Max(proposed,e.max*VaelenSecondThreshold);
    }

    internal static VaelenSpecial PickVaelenPhaseAttack(float distance,float guillotineGap,float tollGap)
    {
        if(guillotineGap<=0&&distance>=.68f&&distance<=3.98f)return VaelenSpecial.Guillotine;
        if(tollGap<=0&&distance>=4.10f&&distance<=11.6f)return VaelenSpecial.AshenToll;
        return VaelenSpecial.None;
    }

    bool BeginVaelenPhaseAttack(Adversary e,VaelenSpecialState s,float distance,Vector3 delta)
    {
        if(!s.secondPhase||s.shiftLeft>0||s.waveAge>=0||s.chorusAge>=0)return false;
        var move=PickVaelenPhaseAttack(distance,s.guillotineGap,s.tollGap);
        if(move==VaelenSpecial.None)return false;
        s.pose=move;s.origin=e.root.position;s.axis=delta.normalized;s.phaseTarget=VaelenPlaceMark(walker.position);
        s.reach=VaelenGuillotineReach;
        if(move==VaelenSpecial.Guillotine){
            if(Physics.Raycast(s.origin+Vector3.up*.82f,s.axis,out var wall,s.reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                s.reach=Mathf.Max(0,wall.distance-.15f);
            if(distance>s.reach+.09f){s.pose=VaelenSpecial.None;return false;}
            s.guillotineGap=e.returning?5.25f:6.1f;
            e.warm=e.windMax=e.returning?.79f:.93f;
        }else{
            s.tollGap=e.returning?7.75f:8.6f;
            e.warm=e.windMax=e.returning?1.00f:1.14f;
        }
        e.root.rotation=Quaternion.LookRotation(s.axis,Vector3.up);
        e.pending=true;e.manaWind=false;s.phaseChime=false;
        for(int i=0;i<s.phaseMarks.Length;i++){
            if(!s.phaseMarks[i])s.phaseMarks[i]=MakeVaelenOpenStroke(e,"Vaelen phase II / warning edge "+i,3,true);
            s.phaseMarks[i].gameObject.SetActive(true);
        }
        PaintVaelenPhaseWarning(e,s,0f);
        return true;
    }

    bool PaintVaelenPhaseWarning(Adversary e,VaelenSpecialState s,float t)
    {
        bool guillotine=s.pose==VaelenSpecial.Guillotine;
        if(!guillotine&&s.pose!=VaelenSpecial.AshenToll)return false;
        if(t>.29f&&!s.phaseChime){s.phaseChime=true;PlayVaelenAttackCue(e,s,!guillotine,false);}
        var side=Vector3.Cross(Vector3.up,s.axis);
        for(int i=0;i<4;i++){
            var mark=s.phaseMarks[i];
            if(guillotine){
                var offset=side*(i%2==0?-VaelenGuillotineHalfWidth:VaelenGuillotineHalfWidth);
                Vector3 a=s.origin+s.axis*(i<2?.32f:s.reach*.66f)+offset;
                Vector3 b=s.origin+s.axis*(i<2?s.reach*.60f:s.reach)+offset;
                mark.SetPosition(0,VaelenPlaceMark(a));
                mark.SetPosition(1,VaelenPlaceMark(b));
                mark.SetPosition(2,VaelenPlaceMark(b+(i<2?-s.axis*.34f:-s.axis*.32f)+offset*-.69f));
            }else{
                // Four separate brackets outline the locked footprint instead of a filled circle.
                var radial=Quaternion.Euler(0,45f+i*90f,0)*s.axis;
                var tangent=Vector3.Cross(Vector3.up,radial);
                var at=s.phaseTarget+radial*VaelenTollRadius;
                mark.SetPosition(0,VaelenPlaceMark(at-radial*.26f-tangent*.59f));
                mark.SetPosition(1,VaelenPlaceMark(at));
                mark.SetPosition(2,VaelenPlaceMark(at-radial*.26f+tangent*.59f));
            }
            mark.startWidth=Mathf.Lerp(.028f,.099f,t*t);mark.endWidth=mark.startWidth*.72f;
            PaintVaelenAttack(s,mark,guillotine?Color.Lerp(new Color(.67f,.44f,.19f),new Color(1,.86f,.43f),t):
                Color.Lerp(new Color(.45f,.35f,.76f),new Color(.83f,.69f,1),t));
        }
        return true;
    }
    bool CompleteVaelenPhaseAttack(Adversary e,VaelenSpecialState s,bool clear)
    {
        bool blade=s.pose==VaelenSpecial.Guillotine;
        if(!blade&&s.pose!=VaelenSpecial.AshenToll)return false;
        HideVaelenPhaseMarks(s);
        e.pending=false;e.poseRelease=e.poseReleaseMax=.72f;e.recover=blade?1.18f:1.39f;
        PlayVaelenAttackCue(e,s,!blade,true);
        if(blade){
            BossBurst(s.origin+s.axis*s.reach*.59f+Vector3.up*.33f,0f,BossInk.Amber,.75f,24,s.axis,25f);
            if(clear&&VaelenInThrustLane(s.origin,s.axis,walker.position,s.reach,VaelenGuillotineHalfWidth))
                HurtWalker(e,e.returning?26f:21f);
        }else{
            BossBurst(s.phaseTarget,VaelenTollRadius,BossInk.Sorcery,1.05f,32);
            var d=walker.position-s.phaseTarget;
            bool inside=Mathf.Abs(d.y)<1.22f&&d.x*d.x+d.z*d.z<=VaelenTollRadius*VaelenTollRadius;
            if(inside&&TetherWorldClear(e.root.position+Vector3.up*1.18f,s.phaseTarget+Vector3.up*.82f)&&
                TetherWorldClear(s.phaseTarget+Vector3.up*.62f,walker.position+Vector3.up*.95f))
                ApplyWalkerHarm(e,e.returning?22f:17f,false);
        }
        return true;
    }
    static void HideVaelenPhaseMarks(VaelenSpecialState s){
        foreach(var mark in s.phaseMarks)if(mark)mark.gameObject.SetActive(false);
    }
 }
}
