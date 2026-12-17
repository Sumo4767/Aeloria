using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    const float VaelenHookNear=.32f,VaelenHookWide=60f;
    const float VaelenChorusSpeed=11.8f,VaelenChorusLife=1.27f,VaelenChorusPadding=.42f;
    const int VaelenChorusSize=3;

    internal static VaelenSpecial PickVaelenAttack(float distance,bool returned,float hookGap,
        float chorusGap,bool chorusFlying)
    {
        if(!chorusFlying&&distance>=1.28f&&distance<=(returned?3.03f:2.76f)&&hookGap<=0)
            return VaelenSpecial.Gravehook;
        if(returned&&!chorusFlying&&distance>=7.65f&&distance<=13.2f&&chorusGap<=0)
            return VaelenSpecial.PaleVespers;
        return VaelenSpecial.None;
    }

    internal static bool VaelenHookHits(Vector3 origin,Vector3 axis,Vector3 target,float reach)
    {
        Vector3 delta=target-origin;
        if(Mathf.Abs(delta.y)>1.22f)return false;
        delta.y=axis.y=0;
        float horizontal=delta.magnitude;
        return horizontal>=VaelenHookNear&&horizontal<=reach&&axis.sqrMagnitude>.001f&&
            Vector3.Dot(delta/horizontal,axis.normalized)>=Mathf.Cos(VaelenHookWide*Mathf.Deg2Rad);
    }

    internal static bool VaelenNeedleContact(Vector3 from,Vector3 to,Vector3 walkerFeet)
    {
        // Compare swept points to the centreline of the player's capsule. This sees low-FPS
        // crossings without turning thin magical needles into wall-penetrating target snaps.
        Vector3 a=from-walkerFeet,b=to-walkerFeet;
        Vector2 horizontal=new(a.x,a.z), travel=new(b.x-a.x,b.z-a.z);
        float norm=travel.sqrMagnitude;
        float t=norm>.000001f?Mathf.Clamp01(-Vector2.Dot(horizontal,travel)/norm):0;
        Vector3 near=Vector3.LerpUnclamped(a,b,t);
        float vertical=near.y-Mathf.Clamp(near.y,.37f,1.45f);
        return near.x*near.x+near.z*near.z+vertical*vertical<=VaelenChorusPadding*VaelenChorusPadding;
    }

    bool BeginVaelenNewAttack(Adversary e,VaelenSpecialState s,VaelenSpecial special,
        Vector3 origin,Vector3 axis)
    {
        if(special!=VaelenSpecial.Gravehook&&special!=VaelenSpecial.PaleVespers)return false;
        s.pose=special;s.origin=origin;s.axis=axis;
        e.root.rotation=Quaternion.LookRotation(axis,Vector3.up);
        e.pending=true;e.manaWind=false;s.chorusChime=false;
        if(special==VaelenSpecial.Gravehook){
            s.hookGap=e.returning?5.75f:6.85f;
            s.reach=e.returning?3.24f:2.96f;
            e.warm=e.windMax=e.returning?.79f:.98f;
            if(!s.hook)s.hook=MakeVaelenOpenStroke(e,"Vaelen / Gravehook raised edge",17,true);
            s.hookAge=-1f;
            s.hook.gameObject.SetActive(true);
        }else{
            s.chorusGap=8.35f;
            s.chorusTarget=walker.position;
            s.chorusAge=-1f;
            e.warm=e.windMax=1.10f;
            for(int n=0;n<VaelenChorusSize;n++){
                if(!s.needles[n])s.needles[n]=MakeVaelenOpenStroke(e,"Vaelen / Pale Vespers needle "+(n+1),5,true);
                s.needles[n].gameObject.SetActive(true);
            }
        }
        PaintVaelenNewWarning(e,s,0f);
        return true;
    }

    Vector3 VaelenAttackCrown(Adversary e)
    {
        var m=ReadVaelenMotion(e);
        return m.staff?m.staff.TransformPoint(new Vector3(0,.88f,0)):e.root.position+Vector3.up*1.98f;
    }

    void PlayVaelenAttackCue(Adversary e,VaelenSpecialState s,bool chorus,bool release)
    {
        var clip=chorus?(aelCastClips!=null?aelCastClips[release?3:2]:null):
            (defenseClips!=null?defenseClips[0]:null);
        if(!clip)return;
        if(!s.voice){
            var source=new GameObject("Vaelen / relic foley").transform;source.SetParent(e.root,false);
            source.localPosition=Vector3.up*1.08f;
            s.voice=source.gameObject.AddComponent<AudioSource>();
            s.voice.playOnAwake=false;s.voice.spatialBlend=.57f;s.voice.minDistance=4.5f;s.voice.dopplerLevel=0;
        }
        s.voice.pitch=chorus?(release?.76f:.91f):(release?.66f:.57f);
        s.voice.PlayOneShot(clip,(release?.68f:.32f)*aelEffectsGain);
    }

    static Color AttackInk(float r,float g,float b)=>new(r,g,b,1f);

    // The stroke is an open section of a waist-high sweep, never a floor circle.
    static void DrawGravehook(VaelenSpecialState s,float amount,bool release)
    {
        float t=Mathf.Clamp01(amount),radius=s.reach*(release?Mathf.Lerp(.96f,1f,t):1f);
        var right=Vector3.Cross(Vector3.up,s.axis);
        for(int i=0;i<s.hook.positionCount;i++){
            float progress=i/(float)(s.hook.positionCount-1);
            float degrees=Mathf.Lerp(-VaelenHookWide,VaelenHookWide,progress)*Mathf.Deg2Rad;
            Vector3 ray=s.axis*Mathf.Cos(degrees)+right*Mathf.Sin(degrees);
            float lift=.70f+.23f*progress+(release?.17f*Mathf.Sin(progress*Mathf.PI):0);
            s.hook.SetPosition(i,s.origin+ray*radius+Vector3.up*lift);
        }
        s.hook.startWidth=release?Mathf.Lerp(.116f,.018f,t):Mathf.Lerp(.012f,.039f,t);
        s.hook.endWidth=release?Mathf.Lerp(.040f,.008f,t):Mathf.Lerp(.005f,.023f,t);
        PaintVaelenAttack(s,s.hook,release?Color.Lerp(AttackInk(1f,.79f,.52f),AttackInk(.45f,.27f,.14f),t):
            Color.Lerp(AttackInk(.50f,.34f,.14f),AttackInk(.93f,.74f,.44f),t));
    }

    static Vector3 ChorusDirection(Vector3 axis,float rise,int n)
    {
        float angle=(n-1)*12.5f;
        return (Quaternion.AngleAxis(angle,Vector3.up)*axis+Vector3.up*rise).normalized;
    }

    static void PaintVaelenAttack(VaelenSpecialState s,LineRenderer line,Color color)
    {
        line.startColor=line.endColor=color;
        // Unity copies the supplied property values; one persistent brush across all four strokes.
        s.attackInk.SetColor("_BaseColor",color);
        line.SetPropertyBlock(s.attackInk);
    }

    static void DrawVespersNeedle(VaelenSpecialState s,int n,Vector3 tip,Vector3 dir,float length,
        float flare,bool fired)
    {
        var line=s.needles[n];
        var side=Vector3.Cross(Vector3.up,dir).normalized;
        Vector3 hilt=tip-dir*(length*.34f);
        line.SetPosition(0,tip-dir*length);
        line.SetPosition(1,tip);
        line.SetPosition(2,hilt+side*(.06f+flare*.10f));
        line.SetPosition(3,tip);
        line.SetPosition(4,hilt-side*(.06f+flare*.10f));
        line.startWidth=fired?.068f:.021f+.043f*flare;
        line.endWidth=fired?.030f:.012f+.024f*flare;
        PaintVaelenAttack(s,line,Color.Lerp(AttackInk(.29f,.52f,.86f),AttackInk(.78f,.94f,1f),fired?1f:flare));
    }

    void PaintVaelenNewWarning(Adversary e,VaelenSpecialState s,float t)
    {
        if(!s.chorusChime&&t>.31f){
            s.chorusChime=true;PlayVaelenAttackCue(e,s,s.pose==VaelenSpecial.PaleVespers,false);
        }
        if(s.pose==VaelenSpecial.Gravehook){
            DrawGravehook(s,VaelenEase((t-.16f)/.84f),false);
        }else if(s.pose==VaelenSpecial.PaleVespers){
            var side=Vector3.Cross(Vector3.up,s.axis);
            var at=VaelenAttackCrown(e)+Vector3.up*.09f;
            float flare=VaelenEase((t-.10f)/.90f);
            for(int n=0;n<VaelenChorusSize;n++){
                float wing=n-1;
                Vector3 aim=s.chorusTarget-(at+s.axis*.29f);
                aim.y=0;
                Vector3 direction=ChorusDirection(aim.sqrMagnitude>.01f?aim.normalized:s.axis,0,n);
                Vector3 tip=at+side*wing*Mathf.Lerp(.18f,.57f,flare)+
                    s.axis*(.29f-.14f*Mathf.Abs(wing))+Vector3.up*(.18f+.17f*Mathf.Abs(wing));
                s.needleAt[n]=tip;
                DrawVespersNeedle(s,n,tip,direction,Mathf.Lerp(.24f,.77f,flare),flare,false);
            }
        }
    }

    bool CompleteVaelenNewAttack(Adversary e,VaelenSpecialState s,bool clear)
    {
        if(s.pose==VaelenSpecial.Gravehook){
            e.pending=false;e.poseRelease=e.poseReleaseMax=.66f;e.recover=e.returning?1.17f:1.33f;
            s.hookAge=0f;DrawGravehook(s,0f,true);PlayVaelenAttackCue(e,s,false,true);
            BossBurst(s.origin,0f,BossInk.Amber,.72f,22,s.axis,100f);
            if(clear&&VaelenHookHits(s.origin,s.axis,walker.position,s.reach)){
                HurtWalker(e,e.returning?24f:19f);
                if(e.guardStagger>0){e.poseRelease=0;s.pose=VaelenSpecial.None;}
            }
            return true;
        }
        if(s.pose!=VaelenSpecial.PaleVespers)return false;
        e.pending=false;e.poseRelease=e.poseReleaseMax=.79f;e.recover=1.52f;
        s.chorusAge=0f;s.chorusHit=false;
        BossBurst(s.needleAt[1],0f,BossInk.Sorcery,.43f,21,s.axis,43f);
        PlayVaelenAttackCue(e,s,true,true);
        Vector3 aim=s.chorusTarget-s.needleAt[1];aim.y=0;
        Vector3 horizontal=aim.sqrMagnitude>.01f?aim.normalized:s.axis;
        for(int n=0;n<VaelenChorusSize;n++){
            var tip=s.needleAt[n];
            float rise=Mathf.Clamp((s.chorusTarget.y+1.07f-tip.y)/Mathf.Max(4f,FlatDistance(tip,s.chorusTarget)),-.36f,.19f);
            s.needleHeading[n]=ChorusDirection(horizontal,rise,n);
            s.needleLive[n]=true;
            DrawVespersNeedle(s,n,tip,s.needleHeading[n],1.18f,1f,true);
        }
        return true;
    }

    static void ClearVaelenNewEffects(VaelenSpecialState s)
    {
        if(s.hook)s.hook.gameObject.SetActive(false);
        for(int n=0;n<VaelenChorusSize;n++){
            s.needleLive[n]=false;
            if(s.needles[n])s.needles[n].gameObject.SetActive(false);
        }
        if(s.voice)s.voice.Stop();
        s.hookAge=s.chorusAge=-1f;s.chorusChime=false;
    }

    void TickVaelenNewEffects(float dt)
    {
        var e=rival;
        if(e==null||!e.root||!vaelenSpecials.TryGetValue(e,out var s))return;
        if(e.down||e.ally||!e.root.gameObject.activeInHierarchy){
            ClearVaelenNewEffects(s);return;
        }
        if(s.hookAge>=0){
            s.hookAge+=dt;
            if(s.hookAge>=.23f){s.hookAge=-1f;if(s.hook)s.hook.gameObject.SetActive(false);}
            else DrawGravehook(s,s.hookAge/.23f,true);
        }
        if(s.chorusAge<0)return;
        s.chorusAge+=dt;
        for(int n=0;n<VaelenChorusSize;n++){
            if(!s.needleLive[n])continue;
            Vector3 from=s.needleAt[n],dir=s.needleHeading[n];
            float step=VaelenChorusSpeed*dt;
            bool stopped=Physics.SphereCast(from,.13f,dir,out var wall,step,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Vector3 to=from+dir*(stopped?Mathf.Max(0,wall.distance-.14f):step);
            if(!s.chorusHit&&VaelenNeedleContact(from,to,walker.position)&&
                !Physics.Linecast(from,walker.position+Vector3.up*.95f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                // One missed/invulnerable/blocked/parried projectile cannot hit again or stack a fan.
                s.chorusHit=true;stopped=true;
                int priorParries=landedParries;
                HurtWalker(e,18f);
                if(rival!=e)return;
                if(landedParries!=priorParries){
                    e.poseRelease=0;s.pose=VaelenSpecial.None;ClearVaelenNewEffects(s);return;
                }
            }
            s.needleAt[n]=to;
            if(stopped||s.chorusAge>=VaelenChorusLife){
                s.needleLive[n]=false;s.needles[n].gameObject.SetActive(false);
            }else{
                DrawVespersNeedle(s,n,to,dir,Mathf.Lerp(1.18f,.76f,s.chorusAge/VaelenChorusLife),1f,true);
            }
        }
        if(s.chorusAge>=VaelenChorusLife||
            !s.needleLive[0]&&!s.needleLive[1]&&!s.needleLive[2])s.chorusAge=-1f;
    }
 }
}
