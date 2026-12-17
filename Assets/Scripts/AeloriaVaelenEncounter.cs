using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly string[] vaelenSubtitles={
        "The Choir has marked these roads. Turn back.",
        "You left me for the roots. They taught me your Tether.",
        "The Choir… cannot hear me now.",
        "If you would bind me, let it be by your word. Not theirs."
    };
    static readonly float[] vaelenReadingSeconds={3.4f,4.0f,2.6f,4.2f};
    int vaelenTalking=-1,vaelenYieldBeat=-1;
    float vaelenTalkUntil,vaelenYieldAt,vaelenSettledUntil;
    bool vaelenWarnedFirst,vaelenWarnedReturn;
    Vector3 vaelenCineSide;
    LineRenderer vaelenAnchorRing;

    void ResetVaelenPresentation(){
        vaelenWarnedFirst=vaelenWarnedReturn=false;vaelenQuestion=-1;
        vaelenYieldBeat=-1;vaelenTalking=-1;vaelenTalkUntil=0;vaelenSettledUntil=0;
        ClearVaelenSpecial(rival);
        vaelenCastLife=0;
        if(vaelenCastArc)vaelenCastArc.gameObject.SetActive(false);
        if(vaelenAnchorRing)vaelenAnchorRing.gameObject.SetActive(false);
    }
    void ShowVaelenDialogue(int index,Adversary v){
        if(v==null||!v.root)return;
        vaelenTalking=index;
        vaelenTalkUntil=Time.unscaledTime+vaelenReadingSeconds[index]+.24f;
    }
    void BeginVaelenYield(Adversary v){
        if(screen==Screen.VaelenYield||screen==Screen.Choices||echo.stage!=AeloriaEcho.Stage.AwaitingChoice||v==null||!v.root)return;
        var toward=walker.position-v.root.position;toward.y=0;
        if(toward.sqrMagnitude<.1f)toward=Vector3.back;
        ClearVaelenSpecial(v);
        toward.Normalize();v.root.rotation=Quaternion.LookRotation(toward);
        vaelenCineSide=toward;vaelenYieldAt=Time.unscaledTime;vaelenYieldBeat=-1;
        SetStoryScreen(Screen.VaelenYield);
        TickVaelenYield(false);UpdateStoryCamera(true);
    }
    void TickVaelenYield(bool skip){
        if(screen!=Screen.VaelenYield)return;
        if(skip||rival==null||!rival.root){FinishVaelenYield();return;}
        float age=Time.unscaledTime-vaelenYieldAt;
        float second=.56f+vaelenReadingSeconds[2]+.35f;
        if(age>=second&&vaelenYieldBeat<3){vaelenYieldBeat=3;ShowVaelenDialogue(3,rival);}
        else if(age>=.42f&&vaelenYieldBeat<2){vaelenYieldBeat=2;ShowVaelenDialogue(2,rival);}
        PoseVaelen(rival,0,0,false,false,0);
        if(age>=second+vaelenReadingSeconds[3]+.65f)FinishVaelenYield();
    }
    void FinishVaelenYield(){
        vaelenTalking=-1;vaelenQuestion=-1;SetStoryScreen(Screen.Choices);
    }
    void GetVaelenYieldCamera(out Vector3 eye,out Vector3 look){
        var root=rival.root.position;
        var right=Vector3.Cross(Vector3.up,vaelenCineSide);
        float age=Time.unscaledTime-vaelenYieldAt;
        float cut=vaelenReadingSeconds[2]+.9f;
        float t=age<cut?Mathf.Clamp01(age/cut):Mathf.Clamp01((age-cut)/(vaelenReadingSeconds[3]+.65f));
        if(age<cut){
            eye=root+vaelenCineSide*Mathf.Lerp(5.06f,4.13f,t)+right*Mathf.Lerp(-2.8f,-1.74f,t)+Vector3.up*2.67f;
            look=root+Vector3.up*2.07f;
        }else{
            eye=root+vaelenCineSide*Mathf.Lerp(3.83f,3.3f,t)+right*Mathf.Lerp(1.36f,1.04f,t)+Vector3.up*2.35f;
            look=root+Vector3.up*2.23f;
        }
    }
    void AelVaelenSpeech(bool cinematic){
        if(vaelenTalking<0||Time.unscaledTime>=vaelenTalkUntil)return;
        float y=cinematic?aelH-108f:aelH-198f;
        float w=622,x=(aelW-w)*.5f;
        AelFrame(x,y,w,55,new Color(.034f,.029f,.047f,.95f));
        AelLabel(x+15,y+3,w-30,15,"V A E L E N",10,aelGold,true,TextAnchor.MiddleCenter);
        AelLabel(x+13,y+17,w-26,33,vaelenSubtitles[vaelenTalking],17,aelBone,false,TextAnchor.MiddleCenter);
    }
    void AelVaelenYield(){
        AelFill(0,0,aelW,34,aelBlack);
        AelFill(0,aelH-120,aelW,120,aelBlack);
        AelVaelenSpeech(true);
        AelLabel(24,aelH-54,275,30,"ROOT-SPIRE  /  VAELEN YIELDS",11,aelGold);
        if(AelAction(aelW-179,aelH-52,151,31,"Skip scene [Esc]"))FinishVaelenYield();
    }

    void SpawnTetheredVaelen(){
        if(rival==null)rival=MakeAdversary(Vaelen,SolvathReturnArena,true);
        rival.down=true;rival.ally=false;rival.health=0;vaelenHp=0;
        if(!vaelenAnchorRing)vaelenAnchorRing=MakeRing(transform,"Vaelen / restraint seal");
        vaelenAnchorRing.transform.position=rival.root.position+Vector3.up*.065f;
        vaelenAnchorRing.transform.localScale=Vector3.one*1.24f;
        SetRing(vaelenAnchorRing,new Color(.61f,.51f,.94f));
        vaelenAnchorRing.gameObject.SetActive(true);
        PoseVaelen(rival,0,0,false,false,0);
    }
    float VaelenGuardFactor(Adversary v,AeloriaEcho.Magic incoming){
        if(v.type!=Vaelen||v.guardLeft<=0||incoming!=AeloriaEcho.Magic.Unmarked||v.guardStagger>0)return 1f;
        var towards=walker.position-v.root.position;towards.y=0;
        if(towards.sqrMagnitude<.003f||Vector3.Dot(v.root.forward,towards.normalized)<.44f)return 1f;
        return .34f;
    }
    void TickVaelenBattle(Adversary e,float dt){
        Vector3 delta=walker.position-e.root.position;delta.y=0;float distance=delta.magnitude;
        if(distance<12.5f){
            if(!e.returning&&!vaelenWarnedFirst){vaelenWarnedFirst=true;ShowVaelenDialogue(0,e);}
            if(e.returning&&!vaelenWarnedReturn){vaelenWarnedReturn=true;ShowVaelenDialogue(1,e);}
        }
        e.guardLeft=Mathf.Max(0,e.guardLeft-dt);
        e.guardGap=Mathf.Max(0,e.guardGap-dt);e.manaGap=Mathf.Max(0,e.manaGap-dt);
        e.recover=Mathf.Max(0,e.recover-dt);
        e.poseRelease=Mathf.Max(0,e.poseRelease-dt);
        var special=VaelenSpecials(e);
        special.thrustGap=Mathf.Max(0,special.thrustGap-dt);
        special.emberGap=Mathf.Max(0,special.emberGap-dt);
        special.hookGap=Mathf.Max(0,special.hookGap-dt);
        special.chorusGap=Mathf.Max(0,special.chorusGap-dt);
        if(!e.pending&&e.poseRelease<=0)special.pose=VaelenSpecial.None;
        float gait=0;
        bool clear=!Physics.Linecast(e.root.position+Vector3.up*1.18f,walker.position+Vector3.up*.95f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(!e.pending&&distance>.05f&&distance<26)
            e.root.rotation=Quaternion.Slerp(e.root.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-dt*7));
        if(e.pending){
            e.warm-=dt;
            if(special.pose!=VaelenSpecial.None){
                if(e.warm<=0)CompleteVaelenSpecial(e,clear);
                else VaelenSpecialWarningTick(e,special);
            }else if(e.warm<=0){
                e.pending=false;e.recover=e.manaWind?1.36f:e.returning?.84f:1.05f;
                e.poseRelease=e.manaWind?.57f:.47f;e.poseReleaseMax=e.poseRelease;
                if(e.manaWind){
                    e.manaGap=e.returning?5.65f:7.35f;
                    HideVaelenManaMark(e);
                    VaelenManaRelease(e);
                    BossBurst(e.manaTarget,1.72f,BossInk.Sorcery,1.14f,33);
                    if(clear&&VaelenManaHitsLockedPoint(e.manaTarget,walker.position))
                        ApplyWalkerHarm(e,e.returning?20:14,false);
                }else if(clear&&distance<=2.44f&&distance>.01f&&Vector3.Dot(e.root.forward,delta/distance)>.22f)
                    HurtWalker(e,e.returning?21:16);
            }else if(e.manaWind)TickVaelenManaMark(e);
        }else if(distance<24&&e.recover<=0&&e.guardLeft<=0&&clear){
            if(distance<3.2f&&attack>0&&e.guardGap<=0&&!e.manaWind){
                e.guardLeft=.57f;e.guardGap=e.returning?3.8f:4.6f;e.recover=.78f;
            }else if(distance>=3.1f&&distance<10.5f&&e.manaGap<=0){
                special.pose=VaelenSpecial.None;
                e.pending=true;e.manaWind=true;e.warm=e.windMax=e.returning?.99f:1.15f;
                e.manaTarget=walker.position;
                ShowVaelenManaMark(e);
            }else if(TryBeginVaelenSpecial(e,distance,delta)){
                // Position and direction stay locked through the entire warning.
            }else if(distance<2.36f){
                special.pose=VaelenSpecial.None;
                e.pending=true;e.manaWind=false;e.warm=e.windMax=e.returning?.59f:.77f;
                // Vaelen's planted wind-up and lantern swing are the entire close-range warning.
            }
        }
        if(!e.pending&&e.guardLeft<=0&&e.recover<.31f&&distance>1.86f&&distance<24f&&distance>.1f){
            float speed=(e.returning?3.75f:2.96f)*(e.hit>0?.55f:1f);
            Vector3 direction=delta/distance;
            if(!Physics.SphereCast(e.root.position+Vector3.up*.82f,.33f,direction,out _,speed*dt+.15f,
                                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                e.root.position+=direction*(speed*dt);gait=e.returning?.95f:.77f;
            }
        }
        float wind=e.pending?Mathf.Clamp01(1-e.warm/Mathf.Max(.1f,e.windMax)):0;
        float release=e.poseRelease>0?Mathf.Max(.001f,1-e.poseRelease/Mathf.Max(.1f,e.poseReleaseMax)):0;
        if(!e.pending&&e.poseRelease<=0)e.manaWind=false;
        PoseVaelen(e,gait,wind,e.guardLeft>0,e.manaWind,release);
    }
    LineRenderer vaelenCastArc;
    float vaelenCastLife;
    void VaelenManaRelease(Adversary e){
        // This impact lands where the warning cross was drawn, not where the player now stands.
        if(e.root){
            if(!vaelenCastArc){
                vaelenCastArc=MakeRing(transform,"Vaelen / released mana");
                vaelenCastArc.positionCount=9;vaelenCastArc.loop=false;vaelenCastArc.useWorldSpace=true;
            }
            var from=VaelenManaHand(e);var to=e.manaTarget+Vector3.up*.27f;
            for(int i=0;i<9;i++){
                float f=i/8f;
                var p=Vector3.Lerp(from,to,f)+Vector3.up*(Mathf.Sin(Mathf.PI*f)*.61f);
                if(i>0&&i<8)p+=e.root.right*(i%2==0?-.114f:.113f);
                vaelenCastArc.SetPosition(i,p);
            }
            vaelenCastArc.startWidth=.14f;vaelenCastArc.endWidth=.036f;
            SetRing(vaelenCastArc,new Color(.73f,.62f,1,1));vaelenCastArc.gameObject.SetActive(true);
            vaelenCastLife=.19f;
        }
        AeloriaCastSound(3);
    }
    void TickVaelenEffects(float dt){
        TickVaelenEmberEffects(dt);TickVaelenNewEffects(dt);
        if(vaelenCastLife<=0||!vaelenCastArc)return;
        vaelenCastLife=Mathf.Max(0,vaelenCastLife-dt);
        SetRing(vaelenCastArc,new Color(.73f,.62f,1,vaelenCastLife/.19f));
        if(vaelenCastLife<=0)vaelenCastArc.gameObject.SetActive(false);
    }
 }
}
