
using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    [Serializable] sealed class MeridianChronicle {
        public bool rootwarden,threadwidow,nightweft,endingSeen,veridiaUnlocked;
        public IronMemory iron=new();
        public int records,brassRoute,brassEvidence,outposts,veridiaApexFlags,veridiaApexOutcome;
    }
    static readonly Vector3 RootwardenFloor=new(15300,24,-15300),
        UnderkeepFloor=new(15400,18,-15300), IronDockFloor=new(16000,36,-15000);
    static Vector3 RootwardenDoor=>RootwardenFloor+new Vector3(0,.13f,-17);
    static Vector3 UnderkeepDoor=>UnderkeepFloor+new Vector3(0,.13f,-16);
    static Vector3 VeridiaArrival=>IronDockFloor+new Vector3(0,.13f,-44);
    static readonly Vector3 WatchBellRecord=new(-46,0,142), PilgrimLedgerRecord=new(-28,0,315), FractureRecord=new(11,0,419);
    const int RecordBell=1,RecordLedger=2,RecordRoot=4,RecordAshwatch=8,RecordAll=31;
    MeridianChronicle arcOne=new();
    bool arcOneFlight;int meridianArena;
    float arcOneFlightTime,arcOneFlightSteer;
    Transform meridianSkiff;
    bool ArcOneFinished=>arcOne.rootwarden&&arcOne.threadwidow&&arcOne.nightweft;
    static bool MeridianWithin(Vector3 p,Vector3 center,float x,float z,float lower,float higher)=>
        Mathf.Abs(p.x-center.x)<x&&Mathf.Abs(p.z-center.z)<z&&p.y>center.y-lower&&p.y<center.y+higher;
    static bool InArcOneRootwarden(Vector3 p)=>MeridianWithin(p,RootwardenFloor,28,30,9,22);
    static bool InArcOneUnderkeep(Vector3 p)=>MeridianWithin(p,UnderkeepFloor,24,26,10,21);
    static bool InVeridiaApproach(Vector3 p)=>MeridianWithin(p,IronDockFloor,94,100,10,95)||InFoundryRing(p)||InVeridiaApex(p);
    static bool IsMeridianPocket(Vector3 p)=>InAnvil(p)||InArcOneRootwarden(p)||InArcOneUnderkeep(p)||InVeridiaApproach(p);
    static bool NearMeridian(Vector3 p,Vector3 spot,float radius=3.3f)=>Mathf.Abs(p.y-spot.y)<3.4f&&FlatDistance(p,spot)<radius;
    static Vector3 SurfaceMeridian(Vector3 location)=>new(location.x,SolHeight(location.x,location.z)+.08f,location.z);

    void LoadMeridianChronicle(MeridianChronicle stored){
        arcOne=stored??new MeridianChronicle();
        MeridianOutpostReward=CompleteMeridianOutpost;
        MeridianOutpostResolved=MeridianOutpostWasResolved;
        arcOne.records&=RecordAll;arcOne.brassRoute=Mathf.Clamp(arcOne.brassRoute,0,5);
        arcOne.brassEvidence&=3;arcOne.outposts&=7;meridianArena=0;
        if(arcOne.nightweft){arcOne.threadwidow=true;arcOne.rootwarden=true;}
        if(!ArcOneFinished){arcOne.endingSeen=false;arcOne.veridiaUnlocked=false;arcOne.brassRoute=0;}
        arcOneFlight=false;arcOneFlightTime=arcOneFlightSteer=0;meridianWakeAt=-100;
        HideMeridianAmbushInk();
        if(meridianWreck)meridianWreck.gameObject.SetActive(arcOne.veridiaUnlocked);
        ResetFoundryRingClue();
        ResetApexLiftRide();ResetApexChronicle();LoadIronMemory();
    }
    Vector3 MeridianRestore(Vector3 p){
        if(InAnvil(p))return IronOpen?AnvilReturn:SurfaceMeridian(Dock);
        if(InArcOneRootwarden(p))return stage>=2&&rootFate>0?RootwardenDoor:SurfaceMeridian(Dock);
        if(InArcOneUnderkeep(p))return arcOne.rootwarden?UnderkeepDoor:SurfaceMeridian(Dock);
        if(InVeridiaApproach(p)){
            if(!arcOne.veridiaUnlocked)return SurfaceMeridian(Dock);
            if(ApexAdmitted&&TryApexSurface(p,out var apex))return apex;
            if(FoundryRingAdmitted&&TryFoundryRingSurface(p,out var foundry))return foundry;
            return VeridiaArrival;
        }
        return p;
    }
    Vector3 MeridianSavePosition(Vector3 p){
        if(InAnvil(p))return AnvilReturn;
        if(screen==Screen.ApexLiftRide)return ApexLiftSafeSave(p);
        if(arcOneFlight)return SurfaceMeridian(Dock);
        if(InArcOneRootwarden(p))return RootwardenDoor;
        if(InArcOneUnderkeep(p))return UnderkeepDoor;
        if(InVeridiaApproach(p)){
            if(ApexAdmitted&&TryApexSurface(p,out var apex))return apex;
            if(FoundryRingAdmitted&&TryFoundryRingSurface(p,out var foundry))return foundry;
            return VeridiaArrival;
        }
        return p;
    }
    // Encounters sit beyond ordinary combat and streaming. Build the actual floor
    // before moving the controller; a mid-fight save deliberately returns to its entry.
    void EnterMeridian(Vector3 target,float heading){
        if(HorseMounted&&!DismountAeloriaHorse()){StoryNote("Find a safe place for Bracken before leaving.");return;}
        CancelBladeForDodge();ClearSchoolEffects();ClearTetherArts();ResetDefense(false);
        attack=dodge=0;moveVelocity=Vector3.zero;
        yaw=heading;pitch=13;
        SetWalker(target);
        UpdateStoryCamera(true);
    }
    void AddMeridianRecord(int bit,string title,string line){
        if((arcOne.records&bit)!=0){StoryNote(line);return;}
        arcOne.records|=bit;
        StoryNote("Recorded: "+title+". "+line);
    }
    string ArcOneObjective(){
        if(ArcOneFinished){
            if(!arcOne.veridiaUnlocked)return "The skiff at Solvath's dock is ready for descent.";
            if(arcOne.brassRoute>=4)return ApexObjective()??"The Pump House in the Foundry Ring has a relief bypass.";
            if((arcOne.brassEvidence&1)!=0)return "Take the manifest to Marrow, or give it to the Foundry foreman.";
            if(arcOne.brassRoute>=2)return "Look for the Soul-Stoking manifest near the old pump yard.";
            return "Speak to Inspector Kaelen or find the scrappers' path beneath the inspection gallery.";
        }
        if(stage==0)return "Follow the lanterns to the broken core when you're ready.";
        if(!echo.IsResolved)return stage<2?"Face the Choir’s raid leader in Ashward.":"Follow the Pilgrim Road to confront Vaelen again.";
        if(rootFate==0)return "Return to the Root-Spire and decide what to do with its seal.";
        if(!arcOne.rootwarden)return "Enter the cracked threshold beside the Root-Spire.";
        if(!arcOne.threadwidow)return "Descend to the first floor of the Underkeep.";
        return "Retrieve the Nightweft Grimoire from the Threadwidow’s lair.";
    }

    bool TryArcOneOverworldContext(Vector3 p,bool pressed){
        if(arcOneFlight)return true;
        if(!IsMeridianPocket(p)){
            if(stage>0&&NearMeridian(p,SurfaceMeridian(WatchBellRecord),2.3f)){
                nearbyText=InteractHint("Read the watch-bell rubbing");if(pressed)AddMeridianRecord(RecordBell,"The Long Drop","The bells once marked descent lanes, before the roots tore the island free.");return true;
            }
            if(stage>0&&NearMeridian(p,SurfaceMeridian(PilgrimLedgerRecord),2.0f)){
                nearbyText=InteractHint("Read the refuge ledger");if(pressed)AddMeridianRecord(RecordLedger,"The Load Below","The Conclave traded ballast for our silence. Its skiffs still know the way down.");return true;
            }
            if(echo.IsResolved&&NearMeridian(p,SurfaceMeridian(FractureRecord),2.34f)){
                nearbyText=InteractHint("Study the Root-Spire fracture");if(pressed)AddMeridianRecord(RecordRoot,"The Seal Below","The roots hold something in as well as keeping us aloft. The old keeper still hears them.");return true;
            }
            if(rootFate>0&&NearMeridian(p,SurfaceMeridian(RootCourt),5.1f)){
                nearbyText=InteractHint(arcOne.rootwarden?"Descend to the Underkeep / Floor One":"Enter the Rootwarden’s chamber");
                if(pressed)EnterMeridian(arcOne.rootwarden?UnderkeepDoor:RootwardenDoor,0);return true;
            }
            if(NearMeridian(p,SurfaceMeridian(Dock),4.55f)){
                nearbyText=InteractHint(ArcOneFinished?"Fly down to Veridia":"Inspect the wind-skiff");
                if(pressed){
                    if(!ArcOneFinished)StoryNote(ArcOneObjective());
                    else if(!arcOne.endingSeen)FinishMeridianChapter();
                    else BeginMeridianFlight();
                }
                return true;
            }
        }
        if(InArcOneRootwarden(p)&&NearMeridian(p,RootwardenDoor,2.4f)){
            nearbyText=InteractHint(arcOne.rootwarden?"Continue down to the Underkeep":"Return to the Root-Spire");
            if(pressed)EnterMeridian(arcOne.rootwarden?UnderkeepDoor:SurfaceMeridian(RootCourt+Vector3.right*4),0);
            return true;
        }
        if(InArcOneUnderkeep(p)&&NearMeridian(p,UnderkeepDoor,2.4f)){
            nearbyText=InteractHint("Return to the Root-Spire");
            if(pressed)EnterMeridian(SurfaceMeridian(RootCourt+Vector3.right*4),0);
            return true;
        }
        if(InArcOneUnderkeep(p)&&arcOne.nightweft&&NearMeridian(p,UnderkeepFloor+new Vector3(0,.13f,19),3.2f)){
            nearbyText=InteractHint("Leave the Underkeep at the wind-skiff dock");
            if(pressed){EnterMeridian(SurfaceMeridian(Dock),0);FinishMeridianChapter();}
            return true;
        }
        return false;
    }

    void PrepareMeridianLocation(Vector3 p){
        int area=InAnvil(p)?4:InArcOneRootwarden(p)?1:InArcOneUnderkeep(p)?2:InVeridiaApproach(p)?3:0;
        if(area==meridianArena)return;
        if(meridianArena==1)ResetArcOneRootwarden(arcOne.rootwarden);
        if(meridianArena==2)ResetArcOneSpider(arcOne.threadwidow,arcOne.nightweft);
        if(meridianArena==4)StopIronDuel();
        if(anvilRoot)anvilRoot.gameObject.SetActive(area==4);
        meridianArena=area;
        if(area==1){
            ResetArcOneRootwarden(arcOne.rootwarden&&bossPractice!=1);
            ArcOneRootwardenReward=OnArcOneRootwardenDefeated;
            BuildArcOneRootwarden(RootwardenFloor);
        }else if(area==2){
            ArcOneSpiderClaimReward=OnArcOneSpiderGrimoireClaimed;
            ArcOneSpiderDefeatNotice=OnArcOneSpiderDefeated;
            ResetArcOneSpider(arcOne.threadwidow&&bossPractice!=2,arcOne.nightweft||bossPractice==2);
            BuildArcOneSpiderArena(UnderkeepFloor);
        }else if(area==3)EnsureVeridia();
    }
    void TickMeridianPockets(float dt){
        if(meridianArena==1)TickArcOneRootwarden(dt);
        else if(meridianArena==2){
            TickArcOneSpider(dt);
            if(ArcOneSpiderDefeated&&!arcOne.threadwidow)OnArcOneSpiderDefeated();
        }else if(meridianArena==3)TickFoundryRing(dt);
        else if(meridianArena==4)TickIronDuel(dt);
    }
    void DrawMeridianBoss(){
        if(meridianArena==4){DrawIronDuel();return;}
        if(meridianArena==1){DrawArcOneRootwardenHud();return;}
        if(meridianArena!=2||widow==null||widow.down||!widow.root||!widow.root.gameObject.activeInHierarchy)return;
        float x=(aelW-480)*.5f;
        AelHudPlate(x,32,480,53,aelHudEdge);
        AelLabel(x+13,32,454,26,meridianArena==1?"THE ROOTWARDEN":"THE THREADWIDOW",16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+18,65,444,8,widow.health/Mathf.Max(1,widow.max),aelBlood,false);
    }
    void DrawMeridianObjective(float x,float y,float w){
        if(IronOpen){
            if(AelAction(x,y,w,25,ironReportOpen?"Back to journal":"Echoes and contacts"))ironReportOpen=!ironReportOpen;
            AelLabel(x,y+27,w,82,ironReportOpen?IronReport:ArcOneObjective(),ironReportOpen?11:14,aelBone);
            return;
        }
        AelLabel(x,y,w,22,arcOne.veridiaUnlocked?"JOURNAL / VERIDIA":"JOURNAL / ARC I",13,aelGold,true);
        AelLabel(x,y+29,w,78,ArcOneObjective(),14,aelBone);
    }
    bool MeridianOutpostWasResolved(int id)=>id>=0&&id<3&&(arcOne.outposts&(1<<id))!=0;
    void CompleteMeridianOutpost(int id){
        if(id<0||id>=3||MeridianOutpostWasResolved(id))return;
        arcOne.outposts|=1<<id;
        civic.marks=Mathf.Min(99,civic.marks+3);
        if(id==0)arcOne.records|=RecordBell;
        if(id==2)arcOne.records|=RecordRoot;
        SaveWorld();StoryNote("Outpost cleared. +3 guild marks.");
    }
    bool TryMeridianFallRecovery(){
        var p=walker.position;
        if(meridianArena==4&&p.y<AnvilCenter.y-3){EnterMeridian(AnvilGate,0);return true;}
        if(meridianArena==3&&ApexAdmitted&&ApexBounds.Contains(MiniXZ(p))&&p.y<ApexFloor(p.x,p.z)-6f)
        {EnterMeridian(ApexEntry,90);return true;}
        if(meridianArena==3&&p.y<IronDockFloor.y-11f){EnterMeridian(VeridiaArrival,0);return true;}
        if(meridianArena==2&&p.y<UnderkeepFloor.y-10f){EnterMeridian(UnderkeepDoor,0);return true;}
        if(meridianArena==1&&p.y<RootwardenFloor.y-10f){EnterMeridian(RootwardenDoor,0);return true;}
        return false;
    }
    void OnArcOneRootwardenDefeated(){
        if(InBossPractice){StoryNote("Practice victory. Leave by the entrance to return unchanged.");return;}
        if(arcOne.rootwarden)return;
        arcOne.rootwarden=true;SaveWorld();
        StoryNote("The Rootwarden falls. The seal whispers from below: keeper, not king. Return to the threshold to descend.");
    }
    void OnArcOneSpiderDefeated(){
        if(InBossPractice){StoryNote("Practice victory. Leave by the entrance to return unchanged.");return;}
        if(arcOne.threadwidow)return;
        arcOne.threadwidow=true;SaveWorld();
        StoryNote("The Threadwidow is still. Its grimoire lies by the north arch.");
    }
    void OnArcOneSpiderGrimoireClaimed(){
        if(arcOne.nightweft)return;
        arcOne.threadwidow=true;arcOne.nightweft=true;
        if(!OwnGear(NightweftBook))gear.owned|=1<<NightweftBook;
        SaveWorld();
        StoryNote("Nightweft Grimoire acquired. Walk to the north arch to leave the Underkeep.");
    }
 }
}
