using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Counts to blade contact, not merely the button press. The HUD uses the
    // shorter start window so a fresh swing still has time to reach the foe.
    const float ParryRiposteWindow=.74f,ParryRiposteDamage=9f,ParryRiposteFacing=.69f;
    const float RiposteCutDuration=.235f;
    static readonly Color RiposteMint=new Color(.36f,1f,.76f),RiposteIce=new Color(.88f,1f,.94f);
    Adversary riposteTarget;
    float riposteTime,riposteCutLeft;
    int landedRipostes,riposteCutFrame;
    LineRenderer riposteBracketLeft,riposteBracketRight,riposteCut,riposteCutEcho;
    Vector3 riposteCutCenter,riposteCutHeading;

    static bool ValidRiposteFoe(Adversary foe)=>foe!=null&&!foe.down&&!foe.ally&&foe.root
        &&foe.root.gameObject.activeInHierarchy&&foe.guardStagger>0;
    float ParryRiposteSeconds=>ValidRiposteFoe(riposteTarget)?Mathf.Max(0,Mathf.Min(riposteTime,riposteTarget.guardStagger)):0;
    float ParryRiposteStartSeconds=>Mathf.Max(0,ParryRiposteSeconds-BladeDuration(UpcomingBladePattern)*MeleeContactProgress);
    bool ParryRiposteAvailable=>ParryRiposteStartSeconds>0&&screen==Screen.Play&&dodge<=0&&guardBrokenLeft<=0;

    void InitParryRiposte(Transform group){
        if(!guardInk)return;
        riposteBracketLeft=BuildParryStroke(group,"Riposte opening / left",3,3);
        riposteBracketRight=BuildParryStroke(group,"Riposte opening / right",3,3);
        riposteCut=BuildParryStroke(group,"Riposte cut",3,5);
        riposteCutEcho=BuildParryStroke(group,"Riposte trailing cut",3,4);
    }

    void OpenParryRiposte(Adversary foe){
        riposteTarget=foe;riposteTime=ParryRiposteWindow;
    }
    void ClearParryRiposte(){
        riposteTarget=null;riposteTime=0;
        if(riposteBracketLeft)riposteBracketLeft.enabled=false;
        if(riposteBracketRight)riposteBracketRight.enabled=false;
    }
    void TickParryRiposte(float dt){
        if(riposteTarget==null)return;
        riposteTime=Mathf.Max(0,riposteTime-dt);
        if(ParryRiposteSeconds<=0)ClearParryRiposte();
    }

    static bool RiposteAngleMatches(Vector3 swing,Vector3 toward){
        swing.y=0;toward.y=0;
        return swing.sqrMagnitude>.001f&&toward.sqrMagnitude>.001f
            &&Vector3.Dot(swing.normalized,toward.normalized)>=ParryRiposteFacing;
    }

    // Call only on actual sword contact, never from input, ticks or Tether casts.
    // The ordinary sword arc/range/linecast still gate the same target before the bonus.
    float ConsumeParryRiposte(Adversary foe){
        if(foe==null||foe!=riposteTarget||ParryRiposteSeconds<=0||screen!=Screen.Play
            ||dodge>0||guardHeld||guardBrokenLeft>0||pendingMagic!=AeloriaEcho.Magic.Unmarked)return 0;
        Vector3 heading=foe.root.position-walker.position;
        if(!RiposteAngleMatches(bladeFacing*Vector3.forward,heading)||!InBladeArc(foe,out _))return 0;
        heading.y=0;riposteCutHeading=heading.normalized;
        riposteCutCenter=foe.root.position-riposteCutHeading*.31f+Vector3.up*(foe.returning?1.37f:1.16f);
        riposteCutLeft=RiposteCutDuration;riposteCutFrame=Time.frameCount;
        landedRipostes++;
        ClearParryRiposte();
        return ParryRiposteDamage;
    }

    void ResetParryRiposte(){
        ClearParryRiposte();riposteCutLeft=0;
        if(riposteCut)riposteCut.enabled=false;
        if(riposteCutEcho)riposteCutEcho.enabled=false;
    }
    void TickParryRiposteVisuals(float dt){
        if(!riposteBracketLeft||!storyCamera)return;
        var view=storyCamera.transform;
        var foe=riposteTarget;
        bool ready=ParryRiposteAvailable;
        bool committed=ParryRiposteSeconds>0&&attack>0&&!attacked&&pendingMagic==AeloriaEcho.Magic.Unmarked
            &&RiposteAngleMatches(bladeFacing*Vector3.forward,foe.root.position-walker.position);
        bool show=(ready||committed)
            &&!Physics.Linecast(walker.position+Vector3.up*1.2f,foe.root.position+Vector3.up*1.05f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(show){
            float portion=Mathf.Clamp01(ParryRiposteStartSeconds/(ParryRiposteWindow-BladeDuration(UpcomingBladePattern)*MeleeContactProgress));
            Vector3 anchor=foe.root.position+Vector3.up*(foe.returning?1.89f:1.61f)-view.forward*.45f;
            DrawRiposteBracket(riposteBracketLeft,anchor,-view.right,view.up,portion,committed);
            DrawRiposteBracket(riposteBracketRight,anchor,view.right,view.up,portion,committed);
        }else{
            riposteBracketLeft.enabled=false;riposteBracketRight.enabled=false;
        }
        if(riposteCutFrame!=Time.frameCount)riposteCutLeft=Mathf.Max(0,riposteCutLeft-dt);
        float life=riposteCutLeft/RiposteCutDuration;
        if(life<=0){riposteCut.enabled=false;riposteCutEcho.enabled=false;return;}
        float turn=Vector3.Dot(view.right,riposteCutHeading)<0?-1:1;
        Vector3 diagonal=(view.right*turn*.8f+view.up*.6f).normalized;
        Vector3 center=riposteCutCenter-view.forward*.12f+diagonal*((1-life)*.45f);
        DrawRiposteCut(riposteCut,center,diagonal,1.13f,.125f,life);
        DrawRiposteCut(riposteCutEcho,center+view.up*.27f,diagonal,.74f,.062f,life*.60f);
    }

    static void DrawRiposteBracket(LineRenderer line,Vector3 center,Vector3 side,Vector3 vertical,float time,bool committed){
        float spacing=.34f+.24f*time;
        float corner=.18f+.10f*time;
        Vector3 tip=center+side*spacing;
        line.SetPosition(0,tip+vertical*corner+side*.16f);
        line.SetPosition(1,tip);
        line.SetPosition(2,tip-vertical*corner+side*.16f);
        float a=committed?.96f:.58f+time*.34f;
        line.widthMultiplier=committed?.071f:.057f;
        line.startColor=ParryTint(RiposteIce,a);
        line.endColor=ParryTint(RiposteMint,a);line.enabled=true;
    }
    static void DrawRiposteCut(LineRenderer line,Vector3 center,Vector3 diagonal,float reach,float width,float life){
        float flare=.70f+(1-life)*.42f;
        line.SetPosition(0,center-diagonal*reach*flare);
        line.SetPosition(1,center);
        line.SetPosition(2,center+diagonal*reach*flare);
        line.widthMultiplier=width*(.40f+.60f*life);
        line.startColor=ParryTint(RiposteMint,life*life);
        line.endColor=ParryTint(RiposteIce,life);
        line.enabled=true;
    }
 }
}
