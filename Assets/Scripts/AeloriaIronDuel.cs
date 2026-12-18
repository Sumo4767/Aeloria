using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    Adversary ironFoe,ironRusk,ironThorne;
    LineRenderer ironWarning,ironClock;
    int ironPattern;
    bool ironOverdrive,ironHammer;
    float ironRadius;
    string ironMove;
    Adversary ForgeOpponent(bool master){
        var root=new GameObject(master?"Grand Artificer Thorne":"Rusk").transform;
        root.SetParent(veridiaIronDockRoot,false);
        var rig=new GameObject("Pressure armour").transform;
        rig.SetParent(root,false);
        BuildMeridianFigure(rig,master?2:0,true,out var arm,out var mantle);
        rig.localScale=Vector3.one*(master?1.65f:1.24f);
        var brass=new Color(.66f,.36f,.13f);
        ActorPiece(rig,PrimitiveType.Cube,new(0,1.21f,.02f),new(.53f,.39f,.41f),brass);
        ActorPiece(rig,PrimitiveType.Cube,new(0,1.51f,.15f),new(.33f,.08f,.12f),master?goldVein:ember,true);
        ActorPiece(arm,PrimitiveType.Cube,new(.05f,-.33f,.61f),master?new(.53f,.43f,.35f):new Vector3(.21f,.33f,.25f),brass);
        if(master){
            for(int n=0;n<12;n++){
                var q=Quaternion.Euler(0,0,n*30);
                ActorPiece(rig,PrimitiveType.Cube,new Vector3(0,1.38f,-.32f)+q*Vector3.up*.66f,
                    new(.26f,n%2==0?.54f:.28f,.21f),n%2==0?brass:goldVein,n%2==1).localRotation=q;
            }
        }else ironCrest=ActorPiece(rig,PrimitiveType.Cube,new(-.26f,1.28f,.04f),new(.32f,.28f,.46f),goldVein,true);
        return new Adversary{type=master?71:70,root=root,rig=rig,arm=arm,forelimb=mantle};
    }
    void BeginIronDuel(){
        if(!IronOpen||InBossPractice||ironFoe!=null||iron.step<IronStage.Riveter||iron.step>IronStage.Artificer)return;
        EnterMeridian(UpperApexWorld(319,65),180);
        bool master=iron.step==IronStage.Artificer;
        if(master)ironFoe=ironThorne??=ForgeOpponent(true);
        else{
            ironFoe=ironRusk??=ForgeOpponent(false);
            ironCrest.gameObject.SetActive(iron.step==IronStage.Rematch||iron.rank>0);
        }
        if(!ironWarning){
            ironWarning=MakeRing(veridiaIronDockRoot,"Furnace strike boundary");
            ironClock=MakeRing(veridiaIronDockRoot,"Furnace impact countdown");
            SetRing(ironWarning,ember);SetRing(ironClock,goldVein);
            ironWarning.widthMultiplier=.14f;ironClock.widthMultiplier=.085f;
        }
        ironWarning.enabled=ironClock.enabled=false;
        ironPattern=0;ironOverdrive=false;
        var e=ironFoe;
        e.down=e.pending=false;
        e.warm=e.hit=e.guardStagger=e.tetherRootLeft=e.tetherChillLeft=e.tetherRootGap=e.tetherChillGap=0;
        e.recover=1.1f;
        e.health=e.max=master?(Covert?780:680):(iron.step==IronStage.Riveter?160:250)+iron.rank*32;
        e.root.position=IronCourt-Vector3.up*.075f;
        e.root.gameObject.SetActive(true);
        if(Covert){hp=MaxHealth;energy=100;}
        StoryNote(Covert?"Marrow's crew left supplies. Health and mana restored.":"The audit seized Thorne's spare cells. His armour is weaker.");
        DelayWaystoneTravel();
    }
    void StopIronDuel(){
        if(ironFoe!=null){ironFoe.down=true;ironFoe.pending=false;if(ironFoe.root)ironFoe.root.gameObject.SetActive(false);}
        if(ironWarning)ironWarning.enabled=ironClock.enabled=false;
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
        bool scar=iron.step==IronStage.Rematch&&magic==iron.scar;
        float old=e.health;
        e.health=Mathf.Max(0,old-damage*(scar?.55f:1));
        if(e==ironThorne&&!ironOverdrive&&e.health<=e.max*.5f){
            ironOverdrive=true;e.health=e.max*.5f;
            e.pending=false;e.recover=.75f;ironPattern=0;
            ironClock.enabled=ironWarning.enabled=false;
            BossBurst(e.root.position,4,BossInk.Ember,.55f,24);
            StoryNote("Thorne opens the gravity feed. Watch for the pull before the hammer.");
        }
        e.hit=.21f;DelayWaystoneTravel();RecordGearCombat(old-e.health);
        if(e.health>0)return;
        e.down=true;e.pending=false;
        StopIronDuel();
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
    void TickIronDuel(float dt){
        var e=ironFoe;
        if(e==null)return;
        if(FlatDistance(walker.position,IronCourt)>15||Mathf.Abs(walker.position.y-IronCourt.y)>3){
            StopIronDuel();StoryNote("You left the court. Challenge your opponent again at the controls.");return;
        }
        TickTetherStatuses(e,dt);
        e.hit=Mathf.Max(0,e.hit-dt);
        e.guardStagger=Mathf.Max(0,e.guardStagger-dt);
        e.recover=Mathf.Max(0,e.recover-dt);
        bool master=e==ironThorne;
        var p=e.root.position;
        var dir=walker.position-p;dir.y=0;
        float distance=dir.magnitude;
        e.arm.localRotation=Quaternion.Euler(e.pending?-105:Mathf.Min(1,e.recover)*42,0,9);
        e.rig.localPosition=Vector3.up*(.04f*Mathf.Abs(Mathf.Sin(combatClock*6))+e.hit*.27f);
        if(!e.pending){
            if(dir.sqrMagnitude>.01f)e.root.rotation=Quaternion.LookRotation(dir);
            if(e.guardStagger>0)return;
            if(distance>2.35f&&e.tetherRootLeft<=0){
                float speed=(master?2.5f:3.6f)*(e.tetherChillLeft>0?.48f:1);
                var next=p+dir.normalized*(speed*dt);
                if(FlatDistance(next,IronCourt)<10)e.root.position=next;
            }
            if(e.recover>0)return;
            ironHammer=distance<3.1f&&ironPattern%2==1;
            bool pull=ironOverdrive&&ironPattern%3==0;
            if(pull){
                ironHammer=false;
                var toCenter=IronCourt-walker.position;toCenter.y=0;
                body.Move(Vector3.ClampMagnitude(toCenter,2.25f));
            }
            ironPattern++;
            ironMove=ironHammer?"HAMMER   /   PARRY OR DODGE":pull?"GRAVITY WELL   /   DASH OUT":master?"FURNACE VENT   /   MOVE":"RIVET SALVO   /   MOVE";
            ironRadius=ironHammer?3.35f:pull?3.8f:master?3.1f:2.4f;
            e.manaTarget=ironHammer?p:walker.position;
            e.manaTarget.y=IronCourt.y-.035f;
            e.warm=e.windMax=(ironHammer?.76f:pull?1.18f:1f)+(iron.nia==3?.29f:0);
            e.pending=true;
            ironWarning.transform.position=ironClock.transform.position=e.manaTarget;
            ironWarning.transform.localScale=Vector3.one*ironRadius;
            ironClock.enabled=ironWarning.enabled=true;
        }
        e.warm=Mathf.Max(0,e.warm-dt);
        ironClock.transform.localScale=Vector3.one*(ironRadius*(1-e.warm/e.windMax));
        if(e.warm>0)return;
        e.pending=false;e.recover=ironOverdrive?.52f:.92f;
        ironWarning.enabled=ironClock.enabled=false;
        BossBurst(e.manaTarget,ironRadius,master?BossInk.Ember:BossInk.Amber,.35f,18);
        PlayDefenseSound(0,e.manaTarget);
        if(FlatDistance(walker.position,e.manaTarget)<=ironRadius)
            ApplyWalkerHarm(e,master?(ironOverdrive?36:28)*(iron.iri==3?.75f:1):17+iron.rank*2,ironHammer);
    }
    void DrawIronDuel(){
        if(ironFoe==null)return;
        float x=(aelW-526)*.5f;
        AelHudPlate(x,26,526,80,aelHudEdge);
        string title=ironFoe==ironThorne?(ironOverdrive?"THORNE   /   GRAVITY FEED":"GRAND ARTIFICER THORNE"):RuskTitle;
        AelLabel(x+8,29,510,23,title,16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+18,56,490,8,ironFoe.health/ironFoe.max,aelBlood,false);
        AelLabel(x+8,69,510,28,ironFoe.pending?ironMove:iron.step==IronStage.Rematch?"Resists "+ScarName:"Stay inside the furnace court",14,aelGold,true,TextAnchor.MiddleCenter);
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
