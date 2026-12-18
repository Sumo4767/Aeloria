using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float EnemyExecutionContact=.64f,EnemyExecutionLength=1.32f;
    sealed class EnemyExecutionBeat {
        public Action impact,finish;
        public float began,age;
        public Vector3 at,heading,impactPoint,eye,aim;
        public Transform target,rig;
        public Quaternion rigStart,walkerStart;
        public string name; public BossInk impactInk;
        public bool echo,staff,hit;
    }
    EnemyExecutionBeat enemyExecution;
    Transform executionRemnant;
    LineRenderer executionArc,executionEdge;

    Adversary EnemyForExecution(int id)=>id switch {
        FateRusk=>ironRusk,FateThorne=>ironThorne,
        FateRootwarden=>wardBoss,FateThreadwidow=>arcOneSpider,FateScout=>scout,FateGrove=>widow,
        _=>id>=FateFirstGuard&&id-FateFirstGuard<meridianGuards.Length?meridianGuards[id-FateFirstGuard]:null
    };

    bool BeginEnemyExecution(Transform target,Action impact)=>BeginEnemyExecutionShot(target,null,"",impact,null);
    bool BeginEnemyExecutionShot(Transform target,Transform rig,string name,Action impact,Action finish,BossInk impactInk=BossInk.Blood){
        if(enemyExecution!=null||!sessionStarted||!walker||!walkerArt||InBossPractice||screen!=Screen.EncounterFate||impact==null)return false;
        var delta=target?Vector3.ProjectOnPlane(target.position-walker.position,Vector3.up):Vector3.zero;
        Vector3 heading=delta.sqrMagnitude>.03f?delta.normalized:walkerArt.forward;
        heading.y=0;heading.Normalize();
        if(heading.sqrMagnitude<.1f)heading=Vector3.forward;
        // Long-range finishes sever an echo within reach, never teleport the player to a corpse.
        bool useEcho=!target||!target.gameObject.activeInHierarchy||delta.sqrMagnitude<.12f||delta.sqrMagnitude>3.0f*3.0f||
            Mathf.Abs(target.position.y-walker.position.y)>1f||
            !TetherWorldClear(walker.position+Vector3.up*.98f,target.position+Vector3.up*.84f);
        Vector3 start=walker.position;
        Vector3 at=useEcho?start+heading*1.43f:target.position;
        if(useEcho&&!TetherWorldClear(start+Vector3.up*.98f,at+Vector3.up*.81f))at=start+heading*.67f;
        var aim=Vector3.Lerp(start,at,.50f)+Vector3.up*.86f;
        Vector3 flank=Vector3.Cross(Vector3.up,heading);
        var eye=aim+flank*3.9f-heading*.48f+Vector3.up*.32f;
        if(Physics.Linecast(aim,eye,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            eye=aim-flank*3.9f-heading*.40f+Vector3.up*.32f;
            if(Physics.Linecast(aim,eye,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                eye=start-heading*3.55f+Vector3.up*1.59f;
                Vector3 dir=eye-aim;
                if(Physics.SphereCast(aim,.12f,dir.normalized,out var hit,dir.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    eye=aim+dir.normalized*Mathf.Max(.55f,hit.distance-.18f);
            }
        }
        CancelBladeFeedback();ResetDefense(false);dodge=attack=blink=0;
        var contact=at+Vector3.up*(useEcho?.94f:Mathf.Clamp(.96f+(target.position.y-start.y)*.38f,.64f,1.26f));
        enemyExecution=new EnemyExecutionBeat{impact=impact,finish=finish,began=Time.unscaledTime,at=at,heading=heading,impactPoint=contact,
            eye=eye,aim=aim,target=target,rig=rig,rigStart=rig?rig.localRotation:Quaternion.identity,
            walkerStart=walkerArt.rotation,name=name,impactInk=impactInk,echo=useEcho,staff=GearWeaponStyle==2||GearWeaponStyle==4};
        PrepareExecutionArt();
        if(useEcho){
            executionRemnant.position=at+Vector3.up*.87f;
            executionRemnant.rotation=Quaternion.LookRotation(heading);
            executionRemnant.localScale=Vector3.one;
            executionRemnant.gameObject.SetActive(true);
        }
        PoseExecutionWalker(heading,0,EnemyExecutionContact);
        return true;
    }

    bool TickEnemyExecution()=>enemyExecution!=null&&AdvanceEnemyExecution(Time.unscaledTime-enemyExecution.began);

    bool AdvanceEnemyExecution(float age){
        var beat=enemyExecution;
        if(beat==null)return false;
        beat.age=Mathf.Max(beat.age,age);
        PoseExecutionWalker(beat.heading,beat.age,EnemyExecutionContact);
        if(beat.age>=.43f&&beat.age<EnemyExecutionContact&&!beat.hit&&executionArc&&!executionArc.enabled){
            if(bladeAir&&bladeClips!=null){
                bladeAir.transform.position=walker.position+Vector3.up*1.0f;
                bladeAir.pitch=beat.staff?.88f:.81f;
                bladeAir.PlayOneShot(bladeClips[0,2],.77f*aelEffectsGain);
            }
            executionArc.enabled=true;
        }
        if(beat.age>=EnemyExecutionContact&&!beat.hit){
            beat.hit=true;
            var impact=beat.impact;beat.impact=null;
            PlayExecutionContact(beat.impactPoint,beat.heading,!beat.staff,beat.echo,beat.impactInk);
            impact?.Invoke();
        }
        float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(EnemyExecutionContact,1.03f,beat.age));
        if(beat.echo&&executionRemnant){
            executionRemnant.localScale=Vector3.one*(1-settle*.96f);
            executionRemnant.position=beat.at+Vector3.up*(.87f-.58f*settle);
            executionRemnant.rotation=Quaternion.LookRotation(beat.heading)*Quaternion.Euler(45f*settle,64f*settle,10f*settle);
            if(settle>=.99f)executionRemnant.gameObject.SetActive(false);
        }else if(beat.rig&&beat.target&&beat.target.gameObject.activeInHierarchy){
            beat.rig.localRotation=beat.rigStart*Quaternion.Euler(beat.rig!=beat.target?19f*settle:7f*settle,0,beat.rig!=beat.target?24f*settle:4f*settle);
        }
        UpdateExecutionArt(beat);
        if(beat.age<EnemyExecutionLength)return true;
        if(beat.rig)beat.rig.localRotation=beat.rigStart;
        if(walkerArt)walkerArt.rotation=beat.walkerStart;
        AnimateAeloriaPlayer(0,0,true);
        ClearEnemyExecution();
        beat.finish?.Invoke();
        return true;
    }

    void PrepareExecutionArt(){
        if(!executionArc){
            executionArc=MakeRing(transform,"Execution / committed cut");
            executionArc.useWorldSpace=true;executionArc.loop=false;executionArc.positionCount=11;
            executionEdge=MakeRing(transform,"Execution / light on the edge");
            executionEdge.useWorldSpace=true;executionEdge.loop=false;executionEdge.positionCount=11;
            executionArc.gameObject.SetActive(true);executionEdge.gameObject.SetActive(true);
        }
        executionArc.enabled=false;executionEdge.enabled=false;
        if(executionRemnant)return;
        executionRemnant=new GameObject("Execution / fading encounter remnant").transform;
        executionRemnant.SetParent(transform,false);
        var coal=new Color(.32f,.12f,.24f);var bright=new Color(.99f,.51f,.32f);
        ActorPiece(executionRemnant,PrimitiveType.Cube,Vector3.zero,new Vector3(.38f,.59f,.25f),coal,true).localRotation=Quaternion.Euler(0,0,30);
        ActorPiece(executionRemnant,PrimitiveType.Cube,new Vector3(.015f,.06f,0),new Vector3(.115f,.49f,.27f),bright,true).localRotation=Quaternion.Euler(0,0,32);
        for(int i=0;i<5;i++){
            float a=i*1.2566f;
            ActorPiece(executionRemnant,PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*.31f,Mathf.Sin(a)*.43f,0),
                new Vector3(.054f,.081f,.05f),bright,true).localRotation=Quaternion.Euler(0,0,i*21f);
        }
        executionRemnant.gameObject.SetActive(false);
    }

    void UpdateExecutionArt(EnemyExecutionBeat beat){
        if(!executionArc||!executionEdge)return;
        float pulse=Mathf.Clamp01((beat.age-.43f)/.25f);
        bool live=beat.age>=.43f&&beat.age<.94f;
        executionArc.enabled=executionEdge.enabled=live;
        if(!live)return;
        float fade=1-Mathf.InverseLerp(EnemyExecutionContact,.94f,beat.age);
        var cross=Vector3.Cross(Vector3.up,beat.heading);
        var from=walker.position+Vector3.up*(beat.staff?1.37f:1.80f)-cross*.30f;
        var through=beat.impactPoint+beat.heading*.19f;
        var shape=beat.staff?new Color(.53f,.19f,.67f,fade):new Color(.78f,.27f,.19f,fade);
        SetRing(executionArc,shape);
        SetRing(executionEdge,new Color(1f,.87f,.66f,fade));
        executionArc.widthMultiplier=Mathf.Lerp(.025f,beat.staff?.13f:.22f,fade);
        executionEdge.widthMultiplier=Mathf.Lerp(.012f,.048f,fade);
        for(int i=0;i<11;i++){
            float t=(i/10f)*pulse;
            Vector3 link=Vector3.Lerp(from,through,t)+cross*Mathf.Sin(t*Mathf.PI)*.54f+Vector3.up*Mathf.Sin(t*Mathf.PI)*.15f;
            executionArc.SetPosition(i,link);
            executionEdge.SetPosition(i,link+Vector3.up*.036f);
        }
    }

    void PoseExecutionWalker(Vector3 heading,float age,float contactTime){
        if(!walkerArt||heading.sqrMagnitude<.01f)return;
        var facing=Quaternion.LookRotation(heading,Vector3.up);
        walkerArt.rotation=Quaternion.Slerp(walkerArt.rotation,facing,age<=.02f?.54f:.85f);
        float contact=Mathf.Max(.18f,contactTime);
        float phase=age<contact?.56f*Mathf.Clamp01(age/contact):.56f+.44f*Mathf.Clamp01((age-contact)/.45f);
        bool staff=GearWeaponStyle==2||GearWeaponStyle==4;
        if(walkerPixelRenderer){
            walkerStrideLive=false;
            walkerPixelFrame=staff?pxCastStart+Mathf.Clamp(Mathf.FloorToInt(phase*4),0,3):pxChopStart+PixelSlashCel(phase);
            UpdateAeloriaPixelFacing();
            return;
        }
        float oldAttack=attack;
        int oldPattern=bladePattern;
        var oldMagic=pendingMagic;
        pendingMagic=staff?AeloriaEcho.Magic.Root:AeloriaEcho.Magic.Unmarked;
        bladePattern=2;attack=(staff?.62f:MeleeSwingDuration)*(1-phase);
        AnimateAeloriaPlayer3D(.017f,0,true);
        attack=oldAttack;bladePattern=oldPattern;pendingMagic=oldMagic;
    }

    void PlayExecutionContact(Vector3 position,Vector3 heading,bool steel=true,bool spectral=false,BossInk ink=BossInk.Blood){
        if(bladeClash&&bladeClips!=null){
            bladeClash.transform.position=position;bladeClash.pitch=steel?.76f:.66f;
            if(steel&&!spectral)bladeClash.PlayOneShot(bladeClips[1,2],.26f*aelEffectsGain);
        }
        PlayExecutionFoley(position,steel,spectral);
        PaintExecutionSpray(position,heading,spectral?BossInk.Sorcery:ink);
    }

    void ApplyEnemyExecutionFraming(){
        if(enemyExecution==null||!storyCamera)return;
        var beat=enemyExecution;
        Vector3 move=Vector3.Cross(Vector3.up,beat.heading)*Mathf.Lerp(.18f,-.17f,beat.age/EnemyExecutionLength);
        var eye=beat.eye+move;
        var t=storyCamera.transform;
        RemoveBossShake(t);
        t.SetPositionAndRotation(eye,Quaternion.LookRotation(beat.aim-eye));
        storyCamera.fieldOfView=43;
        ApplyBossShake(t);
    }

    void DrawEnemyExecution(){
        var beat=enemyExecution;
        if(beat==null)return;
        AelFill(0,0,aelW,33,aelBlack);
        AelFill(0,aelH-56,aelW,56,aelBlack);
        AelLabel(32,aelH-48,aelW-64,34,beat.echo?"E X E C U T E   /   S E V E R   T H E   E C H O":"E X E C U T E   /   "+beat.name,13,aelGold,true);
    }

    void ClearEnemyExecution(){
        enemyExecution=null;
        if(executionArc)executionArc.enabled=false;
        if(executionEdge)executionEdge.enabled=false;
        if(executionRemnant)executionRemnant.gameObject.SetActive(false);
    }
 }
}
