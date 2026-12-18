using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    Adversary ironFoe,ironRusk,ironThorne;
    int ironPattern;
    bool ironOverdrive,ironHammer;
    string ironMove;
    void BeginIronDuel(){
        if(!IronOpen||ironFoe!=null||bossPractice<3&&(iron.step<IronStage.Riveter||iron.step>IronStage.Artificer))return;
        form=bossPractice>=3?bossPractice-3:(int)iron.step-1;
        BuildAnvil();EnterMeridian(AnvilGate,0);
        var e=ironFoe=(titans[form]??=MakeTitan(form)).foe;
        if(form==2)ironThorne=e;else ironRusk=e;
        ironPattern=0;ironOverdrive=false;titanImpact=0;
        e.down=e.pending=false;
        e.warm=e.hit=e.guardStagger=e.tetherRootLeft=e.tetherChillLeft=e.tetherRootGap=e.tetherChillGap=0;
        e.recover=1.27f;
        e.health=e.max=form==2?(Covert?1040:895):form==1?550+iron.rank*40:365+iron.rank*40;
        e.root.position=AnvilCenter+Vector3.up*.06f+Vector3.back*(form==1?3:10);
        e.root.rotation=Quaternion.Euler(0,180,0);
        e.root.gameObject.SetActive(true);
        AnimateTitan(0,0,0);
        if(Covert){hp=MaxHealth;energy=100;}
        UpdateStoryCamera(true);
        BossBurst(walker.position,2.5f,BossInk.Sorcery,.33f,24);
        StoryNote(InBossPractice?"Echo practice. Return to the gold ring to leave.":Covert?"Marrow's crew supplied you. The Spire gives your foe a new shape.":"The audit seized Thorne's spare cells. His armour is weaker.");
        DelayWaystoneTravel();
    }
    void StopIronDuel(){
        if(ironFoe!=null){ironFoe.down=true;ironFoe.pending=false;if(ironFoe.root)ironFoe.root.gameObject.SetActive(false);}
        ClearAnvilWarnings();
        ironFoe=null;
    }
    void LoseIronDuel(){
        bool rusk=ironFoe==ironRusk;
        if(rusk)iron.rank=Mathf.Min(2,iron.rank+1);
        StopIronDuel();
        hp=MaxHealth;energy=100;blink=1;
        EnterMeridian(UpperApexWorld(319,71),180);
        IronNote(rusk?RuskTitle+" holds the court. His plating grows heavier.":"Mira pulls you clear of the furnace. Return when ready.");
    }
    void HitIronDuel(AeloriaEcho.Magic magic,float damage){
        var e=ironFoe;
        bool scar=form==1&&magic==iron.scar;
        float old=e.health;
        e.health=Mathf.Max(0,old-damage*(scar?.55f:1));
        if(e==ironThorne&&!ironOverdrive&&e.health<=e.max*.5f){
            ironOverdrive=true;e.health=e.max*.5f;
            e.pending=false;e.recover=.75f;ironPattern=0;
            ClearAnvilWarnings();
            BossBurst(e.root.position,4,BossInk.Ember,.55f,24);
            StoryNote("Thorne opens the gravity feed. Watch for the pull before the hammer.");
        }
        e.hit=.21f;DelayWaystoneTravel();RecordGearCombat(old-e.health);
        if(e.health>0)return;
        e.down=true;e.pending=false;
        if(InBossPractice){FinishBossPractice("The echo fades. Your chronicle is unchanged.");return;}
        StopIronDuel();
        EnterMeridian(AnvilReturn,180);
        if(iron.step==IronStage.Riveter){
            iron.scar=magic;iron.step=IronStage.Rematch;
            IronNote("Rusk escapes through the steam. He returns plated against "+ScarName+". Challenge him again at the controls.");
            return;
        }
        bool master=e==ironThorne;
        iron.step=master?IronStage.Decision:IronStage.Artificer;
        QueueEncounterFate(master?FateThorne:FateRusk);
        IronNote(IronObjective());
    }
    void DrawIronDuel(){
        if(ironFoe==null)return;
        float x=(aelW-526)*.5f;
        AelHudPlate(x,26,526,80,aelHudEdge);
        string title=(form==2?"THORNE":RuskTitle)+"   /   "+AnvilName(form)+(ironOverdrive?"   II":"");
        AelLabel(x+8,29,510,23,title,16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+18,56,490,8,ironFoe.health/ironFoe.max,aelBlood,false);
        AelLabel(x+8,69,510,28,ironFoe.pending?ironMove:form==1?"Resists "+ScarName:"THE HOLLOW ANVIL",14,aelGold,true,TextAnchor.MiddleCenter);
    }
    void IronGravityPulse(){
        if(InBossPractice)return;
        BossBurst(walker.position,4,BossInk.Sorcery,.08f,7);
        for(int i=0;i<MeridianCombatTargetCount;i++){
            var foe=MeridianCombatEnemy(i);
            if(!TetherTargetable(foe)||Vector3.Distance(foe.root.position,walker.position)>4||
                !TetherWorldClear(walker.position+Vector3.up,TetherCenter(foe)))continue;
            foe.guardStagger=Mathf.Max(.45f,foe.guardStagger);
            foe.tetherRootLeft=Mathf.Max(.85f,foe.tetherRootLeft);
        }
    }
 }
}
