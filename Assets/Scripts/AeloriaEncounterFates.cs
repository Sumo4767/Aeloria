using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Persistent encounter IDs. Never reorder or reuse them.
    const int FateVaelen=0,FateRootwarden=1,FateThreadwidow=2,FateScout=3,FateGrove=4,FateFirstGuard=5;
    const int FateRusk=FateFirstGuard+MeridianOutpostCount*outpostGuardsPerSite;
    const int FateThorne=FateRusk+1,FateCount=FateThorne+1;
    const int FateNone=0,FateAwaiting=1,FateTethered=2,FateExecuted=3,FateBound=4,FateBindBroken=5;

    [Serializable] sealed class EncounterFateChronicle {
        public int[] encounters=new int[FateCount];
        public int salt;
        public int spirit=-1;
    }
    EncounterFateChronicle encounterFates=new();
    Transform boundFateSpirit,boundFateSpiritRig;
    LineRenderer boundFateTrail;
    int fateSelection=-1;
    float boundFateReadyAt,boundFateTrailUntil;

    void LoadEncounterFates(EncounterFateChronicle saved){
        encounterFates=new EncounterFateChronicle { salt=saved?.salt??0 };
        if(encounterFates.salt==0)encounterFates.salt=Guid.NewGuid().GetHashCode()|1;
        if(saved?.encounters!=null)
            for(int id=0;id<Math.Min(saved.encounters.Length,FateCount);id++)
                if(saved.encounters[id]>=FateNone&&saved.encounters[id]<=FateBindBroken)
                    encounterFates.encounters[id]=saved.encounters[id];
        if(saved!=null&&ValidFateId(saved.spirit)&&saved.spirit!=FateVaelen&&FateStatus(saved.spirit)==FateBound)
            encounterFates.spirit=saved.spirit;
        if(encounterFates.spirit<0)
            for(int id=FateRootwarden;id<FateCount;id++)if(FateStatus(id)==FateBound){encounterFates.spirit=id;break;}
        if(echo.IsResolved&&FateStatus(FateVaelen)==FateNone)
            encounterFates.encounters[FateVaelen]=echo.HasBoundAlly?FateBound:echo.IsTethered?FateTethered:FateExecuted;
        // Carry forward victories from earlier versions without requiring a rematch or another loot pickup.
        if(arcOne.rootwarden&&FateStatus(FateRootwarden)==FateNone)encounterFates.encounters[FateRootwarden]=FateAwaiting;
        if(arcOne.threadwidow&&FateStatus(FateThreadwidow)==FateNone)encounterFates.encounters[FateThreadwidow]=FateAwaiting;
        if(threadDown&&FateStatus(FateGrove)==FateNone)encounterFates.encounters[FateGrove]=FateAwaiting;
        fateSelection=-1;boundFateReadyAt=Time.time+5;boundFateTrailUntil=0;
        HideBoundFateSpirit();
    }

    static bool ValidFateId(int id)=>id>=0&&id<FateCount;
    int FateStatus(int id)=>ValidFateId(id)?encounterFates.encounters[id]:FateNone;
    bool EncounterFateCleared(int id)=>FateStatus(id)!=FateNone;
    bool EncounterAwaitingFate(int id)=>FateStatus(id)==FateAwaiting||FateStatus(id)==FateBindBroken;
    void QueueEncounterFate(int id){
        if(!sessionStarted||InBossPractice||!ValidFateId(id)||EncounterFateCleared(id))return;
        encounterFates.encounters[id]=FateAwaiting;
    }
    void QueueOrdinaryFate(Adversary foe){
        if(foe.type==Scout)QueueEncounterFate(FateScout);
        else if(foe.type==Thread)QueueEncounterFate(FateGrove);
        else if(foe.type==MeridianBandit){
            int slot=Array.IndexOf(meridianGuards,foe);
            if(slot>=0)QueueEncounterFate(FateFirstGuard+slot);
        }
    }

    int AeloriaCharacterLevel=>1+GearTotalRanks+(stage>=2?2:0)+(echo.IsResolved?1:0)
        +(arcOne.rootwarden?2:0)+(arcOne.threadwidow?2:0);
    int BindStrength=>AeloriaCharacterLevel;
    static int CalculateBindChance(int id,int strength){
        int baseOdds=id==FateThorne?12:id==FateRusk?24:id==FateVaelen?26:id==FateRootwarden?13:id==FateThreadwidow?18:id==FateGrove?21:id==FateScout?45:55;
        int cap=id<FateRusk&&id>=FateScout&&id!=FateGrove?98:90;
        return Mathf.Clamp(baseOdds+Mathf.Clamp(strength,0,25)*3,5,cap);
    }
    int BindChance(int id)=>CalculateBindChance(id,BindStrength);
    static int CalculateBindDraw(int salt,int id){
        unchecked {
            uint roll=(uint)salt+0x9e3779b9u*(uint)(id+1);
            roll^=roll>>16;roll*=0x7feb352du;roll^=roll>>15;roll*=0x846ca68bu;roll^=roll>>16;
            return (int)(roll%100u);
        }
    }
    bool TryEncounterBind(int id){
        if(!ValidFateId(id)||FateStatus(id)==FateBindBroken)return false;
        if(CalculateBindDraw(encounterFates.salt,id)<BindChance(id)){
            encounterFates.encounters[id]=FateBound;return true;
        }
        encounterFates.encounters[id]=FateBindBroken;
        SaveWorld();
        return false;
    }
    string FateName(int id)=>id switch {
        FateVaelen=>echo.DisplayName,FateRootwarden=>"Rootwarden, the First Key",FateThreadwidow=>"The Underkeep Threadwidow",
        FateRusk=>"Rusk, the Riveter",FateThorne=>"Grand Artificer Thorne",
        FateScout=>echo.ScoutName,FateGrove=>"The Grove Threadwidow",
        _=>outpostNames[(id-FateFirstGuard)/outpostGuardsPerSite]+((id-FateFirstGuard)%outpostGuardsPerSite==0?" lookout":" runner")
    };

    bool TickEncounterFates(Keyboard keys){
        if(screen==Screen.EncounterFate){
            if(keys?.digit1Key.wasPressedThisFrame==true)ResolveEncounterFate(FateTethered);
            else if(keys?.digit2Key.wasPressedThisFrame==true)ResolveEncounterFate(FateExecuted);
            else if(keys?.digit3Key.wasPressedThisFrame==true)ResolveEncounterFate(FateBound);
            return true;
        }
        if(screen!=Screen.Play||!sessionStarted||InBossPractice){HideBoundFateSpirit();return false;}
        for(int id=FateRootwarden;id<FateCount;id++)if(EncounterAwaitingFate(id)){
            fateSelection=id;
            HideBoundFateSpirit();
            SetStoryScreen(Screen.EncounterFate);
            return true;
        }
        int tethers=0;
        foreach(int fate in encounterFates.encounters)if(fate==FateTethered)tethers++;
        if(tethers>0)energy=Mathf.Min(100,energy+Mathf.Min(5,tethers*.65f)*Mathf.Min(.045f,Time.deltaTime));
        TickBoundFateSpirit();
        return false;
    }

    void ApplyEncounterFateReward(int id,int result){
        if(result==FateExecuted){
            hp=Mathf.Min(MaxHealth,hp+22);
            guardValue=Mathf.Min(GuardCapacity,guardValue+30);
        }else if(result==FateBound&&id!=FateVaelen){
            encounterFates.spirit=id;boundFateReadyAt=Time.time+2;
        }
    }
    void ResolveEncounterFate(int result){
        int id=fateSelection;
        if(enemyExecution!=null||screen!=Screen.EncounterFate||!ValidFateId(id)||!EncounterAwaitingFate(id))return;
        if(result==FateExecuted){
            var enemy=EnemyForExecution(id);
            BeginEnemyExecutionShot(enemy?.root,enemy?.rig,FateName(id),()=>{
                if(!EncounterAwaitingFate(id))return;
                encounterFates.encounters[id]=FateExecuted;
                ApplyEncounterFateReward(id,FateExecuted);
            },()=>CompleteEncounterFate(id,FateExecuted),
                id==FateRootwarden?BossInk.Root:id==FateThreadwidow||id==FateGrove?BossInk.Ichor:BossInk.Blood);
            return;
        }
        if(result==FateBound){if(!TryEncounterBind(id))return;}
        else if(result==FateTethered)encounterFates.encounters[id]=result;
        else return;
        ApplyEncounterFateReward(id,result);
        CompleteEncounterFate(id,result);
    }
    void CompleteEncounterFate(int id,int result){
        fateSelection=-1;SetStoryScreen(Screen.Play);
        SaveWorld();
        StoryNote(FateName(id)+(result==FateTethered?" is tethered. Your mana now recovers faster.":
            result==FateExecuted?" is executed. Health and guard are restored.":
            " is bound. Its echo will strike beside you."));
    }

    string BindStrengthLine=>"Bind strength "+BindStrength+"  /  Spend stat points and advance the story to raise your level and odds.";
    void AelEncounterFate(){
        if(enemyExecution!=null){DrawEnemyExecution();return;}
        if(!ValidFateId(fateSelection))return;
        bool broken=FateStatus(fateSelection)==FateBindBroken;
        AelDialog(824,473,out float x,out float y);
        AelLabel(x+28,y+21,765,26,"A E L O R I A   /   C H O O S E   A   F A T E",13,aelGold,true);
        AelLabel(x+28,y+53,765,57,FateName(fateSelection),32,aelBone,true);
        AelLabel(x+28,y+116,765,42,broken?"The pact broke. You can still Tether or Execute; this foe cannot be bound again.":BindStrengthLine,16,broken?aelBlood:aelDull);
        if(AelDecisionLine(x+28,y+169,768,"Tether [1]","Seal the echo; each sealed foe increases mana recovery.")){ResolveEncounterFate(FateTethered);return;}
        if(AelDecisionLine(x+28,y+253,768,"Execute [2]","End the encounter and restore some health and guard.")){ResolveEncounterFate(FateExecuted);return;}
        if(!broken){
            if(AelDecisionLine(x+28,y+337,768,"Bind "+BindChance(fateSelection)+"% [3]","One attempt. On success, this echo follows you and aids you in combat."))ResolveEncounterFate(FateBound);
        }else{
            AelFrame(x+28,y+337,768,72,aelPlate);
            AelLabel(x+43,y+348,734,48,"Bind failed. Tether or Execute to finish.",16,aelDull);
        }
    }

    void HideBoundFateSpirit(){
        if(boundFateSpirit&&boundFateSpirit.gameObject.activeSelf)boundFateSpirit.gameObject.SetActive(false);
        if(boundFateTrail&&boundFateTrail.enabled)boundFateTrail.enabled=false;
    }
    void TickBoundFateSpirit(){
        int id=encounterFates.spirit;
        if(!ValidFateId(id)||id==FateVaelen||FateStatus(id)!=FateBound||!walker||HorseMounted){
            HideBoundFateSpirit();return;
        }
        if(!boundFateSpirit){
            boundFateSpirit=new GameObject("Bound encounter echo").transform;boundFateSpirit.SetParent(transform,false);
            boundFateSpiritRig=new GameObject("Binding lantern fragments").transform;boundFateSpiritRig.SetParent(boundFateSpirit,false);
            var blue=new Color(.24f,.69f,.76f);
            var gold=new Color(.95f,.80f,.46f);
            ActorPiece(boundFateSpiritRig,PrimitiveType.Cube,Vector3.zero,new Vector3(.18f,.18f,.18f),gold,true).localRotation=Quaternion.Euler(0,0,45);
            for(int i=0;i<4;i++){
                float a=i*1.57f;
                ActorPiece(boundFateSpiritRig,PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*.23f,0,Mathf.Sin(a)*.23f),
                    new Vector3(.06f,.13f,.06f),blue,true).localRotation=Quaternion.Euler(0,0,45);
            }
            boundFateTrail=MakeRing(boundFateSpirit,"Bound echo / intervention");
            boundFateTrail.loop=false;boundFateTrail.useWorldSpace=true;boundFateTrail.positionCount=3;
            boundFateTrail.gameObject.SetActive(true);boundFateTrail.enabled=false;
            SetRing(boundFateTrail,new Color(.42f,.88f,.86f));
        }
        Vector3 goal=walker.position+Quaternion.Euler(0,yaw,0)*new Vector3(-.89f,1.48f,-.86f);
        goal.y+=Mathf.Sin(Time.time*3.2f)*.11f;
        if(!boundFateSpirit.gameObject.activeSelf||Vector3.SqrMagnitude(boundFateSpirit.position-goal)>25)
            boundFateSpirit.position=goal;
        else boundFateSpirit.position=Vector3.Lerp(boundFateSpirit.position,goal,1-Mathf.Exp(-Mathf.Min(.045f,Time.deltaTime)*9));
        boundFateSpirit.gameObject.SetActive(true);
        boundFateSpiritRig.localRotation=Quaternion.Euler(14,Time.time*65,0);
        boundFateTrail.enabled=Time.time<boundFateTrailUntil;
        if(Time.time<boundFateReadyAt)return;

        Adversary target=null;float best=4.8f*4.8f;
        for(int i=0;i<MeridianCombatTargetCount;i++){
            var foe=MeridianCombatEnemy(i);
            if(TetherTargetable(foe)&&(foe.pending||foe.hit>0))Consider(foe);
        }
        if(target==null)return;
        Vector3 at=target.root.position+Vector3.up*1.12f;
        boundFateReadyAt=Time.time+(4.8f-Mathf.Min(.8f,(BindStrength-1)*.04f));
        boundFateTrailUntil=Time.time+.22f;
        boundFateTrail.enabled=true;
        boundFateTrail.SetPosition(0,boundFateSpirit.position);
        boundFateTrail.SetPosition(1,Vector3.Lerp(boundFateSpirit.position,at,.5f)+Vector3.up*.45f);
        boundFateTrail.SetPosition(2,at);
        float spiritPower=(id==FateRootwarden?14:id==FateThreadwidow||id==FateGrove?12:8)+Mathf.Min(8,(BindStrength-1)*.55f);
        HitAdversary(target,AeloriaEcho.Magic.Unmarked,spiritPower);
        void Consider(Adversary foe){
            var offset=foe.root.position-walker.position;
            float distance=offset.sqrMagnitude;
            if(distance>=best||Mathf.Abs(offset.y)>2.75f||
                !TetherWorldClear(boundFateSpirit.position,foe.root.position+Vector3.up*1.12f))return;
            target=foe;best=distance;
        }
    }
 }
}
