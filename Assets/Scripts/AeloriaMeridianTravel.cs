
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum BrassDialogue { Kaelen, TrenchGate, Foreman, Marrow, Ledger, None }
    BrassDialogue brassTalk=BrassDialogue.None;
    bool veridiaBuilt;
    static Vector3 BrassSite(float x,float z)=>IronDockFloor+new Vector3(x,.13f,z);
    static Vector3 BrassKaelen=>BrassSite(0,-22);
    static Vector3 BrassForeman=>BrassSite(25,20);
    static Vector3 BrassTrench=>BrassSite(-27,19);
    static Vector3 BrassLedger=>BrassSite(-32,30);
    static Vector3 BrassMarrow=>BrassSite(-36,37);

    void RegisterVeridiaChart(){
        MiniChartAddOutdoor(new Rect(IronDockFloor.x-75,IronDockFloor.z-57,150,125),"VERIDIA / ASH-TRENCHES",(x,z)=>IronDockFloor.y);
        MiniChartAddRoute(new[]{BrassSite(0,-49),BrassSite(0,-20),BrassSite(0,-3),BrassSite(25,6),BrassForeman,BrassSite(25,36)},3.1f);
        MiniChartAddRoute(new[]{BrassSite(0,-3),BrassSite(-15,8),BrassTrench,BrassLedger,BrassMarrow},2.6f,false);
        MiniChartAddLandmark("Impound Pier",MiniXZ(VeridiaArrival),3);
        MiniChartAddLandmark("Iron Auditor",MiniXZ(BrassKaelen),2);
        MiniChartAddLandmark("Foundry Gate",MiniXZ(BrassForeman),3);
        MiniChartAddLandmark("Ore Chute",MiniXZ(BrassTrench),2);
        MiniChartAddLandmark("Pump Yard",MiniXZ(BrassLedger),2);
        MiniChartAddLandmark("Marrow",MiniXZ(BrassMarrow),3);
        MiniChartAddFootprint(MiniXZ(BrassMarrow+Vector3.forward*2),new Vector2(12,13),0,2);
        MiniChartAddOutdoor(FoundryRingBounds,"VERIDIA / FOUNDRY RING",FoundryRingFloor);
        MiniChartAddRoute(new[]{BrassForeman,BrassSite(25,38),FoundryRingEntry,FoundryRingWorld(64,42),FoundryRingWorld(76,48),FoundryRingPumpHouse},4.2f);
        MiniChartAddRoute(new[]{FoundryRingWorld(70,57),FoundryRingWorld(75,75),FoundryRingWorld(89,82),FoundryRingShiftRow,FoundryRingWorld(113,118),FoundryRingWorld(131,110),FoundryRingWorld(130,87)},3f);
        MiniChartAddLandmark("Foundry Hoist",MiniXZ(FoundryRingEntry),2);
        MiniChartAddLandmark("Gauge Court",MiniXZ(FoundryRingPumpHouse),3);
        MiniChartAddLandmark("Shift Row",MiniXZ(FoundryRingShiftRow),2);
        MiniChartAddLandmark("Apex Lift",MiniXZ(IronDockFloor+new Vector3(114,ringUpperY,81.7f)),3);
        MiniChartAddOutdoor(ApexLowerBounds,"VERIDIA / GILDED APEX",ApexFloor);
        MiniChartAddRoute(new[]{ApexEntry,GildedApexWorld(174,82),GildedApexWorld(200,82),GildedApexWorld(219,82),GildedApexWorld(222,101)},4.6f);
        MiniChartAddRoute(new[]{GildedApexWorld(200,82),GildedApexWorld(204,71)},3.5f);
        MiniChartAddRoute(new[]{GildedApexWorld(174,82),GildedApexWorld(179,105),GildedApexWorld(179,118)},3.8f);
        MiniChartAddLandmark("Gilded Apex",MiniXZ(GildedApexWorld(175,82)),3);
        MiniChartAddLandmark("Observatory",MiniXZ(GildedApexWorld(204,71)),2);
        MiniChartAddLandmark("Conclave Boardroom",MiniXZ(GildedApexWorld(222,101)),2);
        MiniChartAddLandmark("Apex Docks",MiniXZ(GildedApexWorld(179,118)),2);
        MiniChartAddOutdoor(UpperApexBounds,"VERIDIA / UPPER CROWN",ApexFloor);
        MiniChartAddRoute(new[]{GildedApexWorld(221,71),UpperApexWorld(275,71),UpperApexWorld(298,71),UpperApexWorld(336,71)},4.1f);
        MiniChartAddRoute(new[]{GildedApexWorld(221,122),UpperApexWorld(275,122),UpperApexWorld(298,122),UpperApexWorld(335,122)},4.1f);
        MiniChartAddRoute(new[]{UpperApexWorld(298,54),UpperApexWorld(298,71),UpperApexWorld(298,95),UpperApexWorld(298,122),UpperApexWorld(298,139)},4.6f);
        MiniChartAddLandmark("Iron-Spire",MiniXZ(IronHeart),2);
        MiniChartAddLandmark("East Lookout",MiniXZ(IronScholar),2);
        MiniChartAddLandmark("Rivetwright Row",MiniXZ(UpperApexWorld(282,94)),2);
        MiniChartAddLandmark("Airframe Works",MiniXZ(UpperApexWorld(314,94)),2);
        MiniChartAddLandmark("Pressure Guild",MiniXZ(UpperApexWorld(282,132)),2);
        MiniChartAddLandmark("Signal Exchange",MiniXZ(UpperApexWorld(328,121)),2);
    }

    Material meridianSky,previousMeridianSky;
    static readonly int MeridianSkyFlavor=Shader.PropertyToID("_Flavor");
    void SyncMeridianSky(){
        bool visible=screen!=Screen.Title&&screen!=Screen.Intro&&!(screen==Screen.Settings&&settingsReturn==Screen.Title);
        if(!visible||(!arcOneFlight&&meridianArena==0)){RestoreMeridianSky();return;}
        if(!meridianSky){
            var source=Resources.Load<Shader>("AeloriaMeridianSky");
            if(!source||!source.isSupported)return;
            meridianSky=new Material(source){name="Meridian air / chamber, cloud and smog"};
            solvathResources.Add(meridianSky);
        }
        if(RenderSettings.skybox!=meridianSky){
            previousMeridianSky=RenderSettings.skybox;
            RenderSettings.skybox=meridianSky;
        }
        SyncCrownAtmosphere();
    }
    void RestoreMeridianSky(){
        RestoreCrownAtmosphere();
        if(meridianSky&&RenderSettings.skybox==meridianSky)
            RenderSettings.skybox=previousMeridianSky?previousMeridianSky:twilightSky;
    }

    void EnsureVeridia(){
        if(veridiaBuilt)return;
        BuildVeridiaIronDock(IronDockFloor);
        BuildVeridiaApex();BuildApexLiftVisual();
        BuildBrassCast();
        BuildApexCast();
        if(arcOne.veridiaUnlocked)ShowMeridianWreck();
        veridiaBuilt=true;
    }
    readonly System.Collections.Generic.List<SpriteRenderer> brassCast=new();
    void BuildBrassCast(){
        void Person(string name,Vector3 at,int portrait,Color tint,float height){
            var person=SolObject("Veridia / "+name).AddComponent<SpriteRenderer>();
            person.transform.position=at-Vector3.up*.105f;person.transform.localScale=Vector3.one*height;
            person.sprite=FrontierSprite(portrait,0,0);person.color=tint;
            brassCast.Add(person);
        }
        Person("Inspector Kaelen",BrassKaelen+new Vector3(1.2f,0,.65f),14,new Color(1,.89f,.76f),1.15f);
        Person("Foundry foreman",BrassForeman+new Vector3(-1.25f,0,1.16f),11,new Color(.96f,.85f,.72f),1.13f);
        Person("Marrow",BrassMarrow+new Vector3(1.36f,0,.89f),13,new Color(.89f,.78f,.70f),1.10f);
        Person("City scrapper",BrassSite(-27.9f,18.6f),4,new Color(.82f,.76f,.66f),1.02f);
        Person("Impound guard",BrassSite(-2.8f,-37.6f),11,new Color(.88f,.87f,.77f),1.12f);
        Person("Crewhand",BrassSite(-15.3f,10.7f),8,new Color(.82f,.84f,.75f),.98f);
        Person("Trench mechanic",BrassSite(-32.2f,26.7f),9,new Color(.84f,.74f,.61f),1.02f);
        Person("Pipe fitter",BrassSite(22.8f,18.1f),10,new Color(.92f,.78f,.64f),1.02f);
    }
    void FaceBrassCast(){
        TickCrownLiftworks();
        if(!veridiaBuilt||!storyCamera||(meridianArena!=3&&!arcOneFlight))return;
        foreach(var person in brassCast){
            if(!person)continue;
            Vector3 toward=person.transform.position-storyCamera.transform.position;toward.y=0;
            if(toward.sqrMagnitude>.04f)person.transform.rotation=Quaternion.LookRotation(toward);
        }
    }

    void FinishMeridianChapter(){
        if(!ArcOneFinished||arcOne.endingSeen)return;
        // Store Seen only on completion/skip so quitting during the sequence does not consume it.
        BeginArcOneEndCinematic(()=>{
            arcOne.endingSeen=true;SaveWorld();
            StoryNote("Arc I complete. The wind-skiff can now descend to Veridia.");
        });
    }

    void BuildMeridianSkiff(){
        if(meridianSkiff)return;
        var b=new SolvathMesh();
        int sides=10;
        for(int i=0;i<sides;i++){
            float t=i*Mathf.PI*2/sides,next=(i+1)*Mathf.PI*2/sides;
            Vector3 Rim(float a)=>new(Mathf.Cos(a)*1.35f,0,Mathf.Sin(a)*3.2f);
            Vector3 Keel(float a)=>new(Mathf.Cos(a)*.79f,-.68f,Mathf.Sin(a)*2.47f);
            b.Quad(69,Rim(t),Rim(next),Keel(next),Keel(t));
            b.Face(76,new Vector3(0,.031f,0),Rim(next)+Vector3.up*.02f,Rim(t)+Vector3.up*.02f);
        }
        b.Tube(69,24,Vector3.zero,Vector3.up*3.20f,.062f,.052f,5);
        b.Tube(69,24,new Vector3(-1.44f,2.78f,0),new Vector3(1.44f,2.78f,0),.046f,.044f,5);
        b.Quad(36,new Vector3(-1.43f,2.76f,0),new Vector3(1.43f,2.76f,0),new Vector3(1.02f,1.26f,-.54f),new Vector3(-1.02f,1.26f,-.54f));
        b.Quad(37,new Vector3(-.09f,2.76f,-.03f),new Vector3(.09f,2.76f,-.03f),new Vector3(.09f,1.35f,-.55f),new Vector3(-.09f,1.35f,-.55f));
        b.Gem(24,74,new Vector3(0,.26f,2.68f),new Vector3(.16f,.26f,.14f));
        b.Gem(24,74,new Vector3(.60f,.23f,-1.62f),new Vector3(.12f,.18f,.12f));
        meridianSkiff=SolRender("Meridian wind-skiff / wrought ash and oxblood sail",b);
        meridianSkiff.gameObject.SetActive(false);
    }
    void BeginMeridianFlight(){
        if(!ArcOneFinished||!arcOne.endingSeen||screen!=Screen.Play)return;
        if(HorseMounted&&!DismountAeloriaHorse()){StoryNote("Find level ground before leaving Bracken.");return;}
        EnsureVeridia();BuildMeridianSkiff();ClearSchoolEffects();ClearTetherArts();
        arcOneFlight=true;arcOneFlightTime=arcOneFlightSteer=0;meridianStrikePlayed=false;meridianPeacefulFlight=arcOne.veridiaUnlocked;
        ResetMeridianCrashCues();
        meridianSkiff.gameObject.SetActive(true);
        SetStoryScreen(Screen.ArcFlight);UpdateMeridianSkiff();UpdateStoryCamera(true);
    }
    void MarkMeridianFlightDone(bool landed){
        if(!arcOneFlight)return;
        arcOneFlight=false;HideMeridianAmbushInk();
        if(meridianSkiff)meridianSkiff.gameObject.SetActive(false);
        SetStoryScreen(Screen.Play);
        if(landed){
            arcOne.veridiaUnlocked=true;ShowMeridianWreck();
            EnterMeridian(VeridiaArrival,0);
            SaveWorld();
            if(!meridianPeacefulFlight)meridianWakeAt=Time.unscaledTime;
            StoryNote(meridianPeacefulFlight?"You returned to the Crown's service landing.":"ARC II / VERIDIA. You survived the crash. The Iron Conclave has seized the wreck.");
        }else EnterMeridian(SurfaceMeridian(Dock),0);
    }
    bool TickMeridianFlight(Keyboard keys){
        if(screen!=Screen.ArcFlight)return false;
        if(!arcOneFlight){SetStoryScreen(Screen.Play);return true;}
        if(escapePressed){MarkMeridianFlightDone(MeridianFlightIsHit);return true;}
        float guide=MeridianFlightIsHit?0:(BoundHeld(Binding.Right,keys)?1:0)-(BoundHeld(Binding.Left,keys)?1:0);
        arcOneFlightSteer=Mathf.MoveTowards(arcOneFlightSteer,guide*7.5f,Time.unscaledDeltaTime*(MeridianFlightIsHit?1.05f:8.8f));
        arcOneFlightTime+=Mathf.Min(.05f,Time.unscaledDeltaTime);
        if(arcOneFlightTime>=MeridianCrashFinish)MarkMeridianFlightDone(true);
        else {UpdateMeridianSkiff();TickMeridianAmbush();}
        return true;
    }
    void UpdateMeridianSkiff(){
        if(!meridianSkiff)return;
        float age=arcOneFlightTime;
        float t=FlightResponse(age,0,MeridianCrashFinish);
        float drop=meridianPeacefulFlight?0:FlightResponse(age,MeridianCrashImpact,MeridianTouchdown);
        Vector3 offset=Vector3.Lerp(new Vector3(48,123,-143),MeridianImpactPier,t);
        float drift=Mathf.Sin(t*Mathf.PI)*arcOneFlightSteer;
        float bank=Mathf.Sin(drop*Mathf.PI)*7.6f;
        float shockAge=age-MeridianCrashImpact;
        float jolt=!meridianPeacefulFlight&&shockAge>=0?Mathf.Sin(shockAge*33)*Mathf.Max(0,.45f-shockAge)*.60f:0;
        float slam=meridianPeacefulFlight?0:Mathf.Pow(drop,2.1f);
        offset+=new Vector3(drift+bank,Mathf.Sin(t*14)*.38f+jolt,0);
        offset=Vector3.Lerp(offset,MeridianImpactPier,slam);
        meridianSkiff.SetPositionAndRotation(IronDockFloor+offset,
            Quaternion.Euler(-4+6*t-40*drop,-25*(1-t)+26*drop,-(drift+bank)*1.35f-39*drop));
    }
    void MeridianFlightCamera(out Vector3 eye,out Vector3 look){
        Vector3 p=meridianSkiff?meridianSkiff.position:VeridiaArrival;
        eye=p+new Vector3(7,4.3f,-12.8f);
        look=p+new Vector3(-2,-5.1f,14);
        if(meridianPeacefulFlight)return;
        float age=arcOneFlightTime;
        float frame=FlightResponse(age,9.25f,10.63f);
        float ground=FlightResponse(age,MeridianTouchdown-1.33f,MeridianTouchdown);
        float strike=age-MeridianCrashImpact,touch=age-MeridianTouchdown;
        float shake=(strike>=0?Mathf.Max(0,.36f-strike)*1.32f:0)+(touch>=0?Mathf.Max(0,.48f-touch)*1.60f:0);
        eye=Vector3.Lerp(eye,p+new Vector3(Mathf.Lerp(8.8f,10.2f,ground),Mathf.Lerp(3.05f,3.8f,ground),-10.5f),frame);
        eye+=new Vector3(Mathf.Sin(age*63),Mathf.Sin(age*81),0)*shake;
        look=Vector3.Lerp(look,p+new Vector3(Mathf.Lerp(-.35f,-2.65f,ground),Mathf.Lerp(.62f,.13f,ground),1.2f),frame);
    }
    void DrawMeridianFlight(){
        AelFill(0,aelH-111,aelW,111,new Color(.017f,.013f,.022f,.85f));
        bool landed=MeridianFlightIsHit&&arcOneFlightTime>=MeridianTouchdown;
        bool ripped=MeridianFlightIsHit&&arcOneFlightTime>=MeridianRupture;
        AelLabel(38,aelH-96,740,32,landed?"VERIDIA   /   IMPOUND PIER":MeridianFlightIsHit?
            "VERIDIA   /   SKIFF HIT":"DESCENT   /   THE CROWN OF BRASS",20,aelGold,true);
        string line=landed?"The broken hull slides across the iron pier.":ripped?
            "The keel is splitting. Brace for the pier.":MeridianFlightIsHit?
            "Conclave magic has torn through the lift sail.":MeridianFlightUnderFire?
            "Shots from the Conclave watchtowers cross the lane.":"Steer with your movement keys. Esc returns to Solvath.";
        AelLabel(39,aelH-56,820,29,line,16,aelBone);
        AelHudGauge(aelW-277,aelH-56,234,10,Mathf.Clamp01(arcOneFlightTime/MeridianCrashFinish),aelGold,false);
        float cover=MeridianFlightCover(arcOneFlightTime);
        if(cover>.004f)AelFill(0,0,aelW,aelH,new Color(.014f,.014f,.021f,cover));
    }

    void OpenBrassDialogue(BrassDialogue topic){
        brassTalk=topic;brassQuestion=-1;SetStoryScreen(Screen.BrassTalk);
    }
    void CloseBrassDialogue(){
        brassTalk=BrassDialogue.None;brassQuestion=-1;SetStoryScreen(Screen.Play);
    }
    bool TryVeridiaContext(Vector3 p,bool pressed){
        if(!arcOne.veridiaUnlocked||!InVeridiaApproach(p))return false;
        if(TryApexContext(p,pressed)||TryUpperApexContext(p,pressed))return true;
        if(NearMeridian(p,BrassKaelen)){
            nearbyText=InteractHint("Speak with Inspector Kaelen");if(pressed)OpenBrassDialogue(BrassDialogue.Kaelen);return true;
        }
        if(NearMeridian(p,BrassForeman)){
            nearbyText=InteractHint("Approach the Foundry foreman's gate");if(pressed)OpenBrassDialogue(BrassDialogue.Foreman);return true;
        }
        if(NearMeridian(p,BrassTrench)){
            nearbyText=InteractHint("Enter the Ash-Trenches through the scrappers' post");if(pressed)OpenBrassDialogue(BrassDialogue.TrenchGate);return true;
        }
        if(NearMeridian(p,BrassLedger,2.65f)){
            nearbyText=InteractHint("Examine the Soul-Stoking manifest");if(pressed)OpenBrassDialogue(BrassDialogue.Ledger);return true;
        }
        if(NearMeridian(p,BrassMarrow)){
            nearbyText=InteractHint("Speak with Marrow");if(pressed)OpenBrassDialogue(BrassDialogue.Marrow);return true;
        }
        if(NearMeridian(p,VeridiaArrival+Vector3.back*1.9f,2.7f)){
            nearbyText=InteractHint(arcOne.brassRoute>=4?"Take the service cutter back to Solvath":"Inspect the impounded wreck");
            if(pressed){
                if(arcOne.brassRoute>=4)EnterMeridian(SurfaceMeridian(Dock),180);
                else StoryNote("A Conclave seal binds the wreck to the landing. Find a way through the inspection gate or into the trenches.");
            }
            return true;
        }
        return TryFoundryRingContext(p,pressed);
    }
    void DrawBrassDialogue(){
        var topic=brassTalk;
        if(topic==BrassDialogue.None)return;
        AelDialog(822,553,out float x,out float y);
        var conversation=BrassConversations[(int)topic];
        bool hasEvidence=(arcOne.brassEvidence&1)!=0, allied=arcOne.brassRoute>=4;
        string opening=BrassOpening(topic,hasEvidence,arcOne.brassRoute);
        string answer=brassQuestion>=0?BrassAnswer(topic,brassQuestion,hasEvidence,allied):opening;
        if(topic!=BrassDialogue.TrenchGate&&topic!=BrassDialogue.Ledger)answer=DialogueQuote(answer);
        AelLabel(x+30,y+18,763,30,"VERIDIA   /   ASH-TRENCHES",14,aelGold,true);
        AelLabel(x+28,y+53,769,54,conversation.Speaker,34,aelBone,true);
        AelLabel(x+29,y+112,763,25,brassQuestion<0?"OPENING REMARK":conversation.Topics[brassQuestion].Question,13,aelGold,true);
        AelLabel(x+29,y+145,760,102,answer,19,aelBone);
        AelFill(x+28,y+254,766,1,aelBorder);
        AelLabel(x+29,y+263,752,25,"ASK OR EXAMINE   /   DOES NOT COMMIT YOUR CHOICE",13,aelDull,true);
        for(int i=0;i<conversation.Topics.Length;i++){
            if(AelAction(x+29,y+295+i*41,763,35,conversation.Topics[i].Question,brassQuestion==i)){
                brassQuestion=brassQuestion==i?-1:i;return;
            }
        }
        string option=BrassProgressOption(topic,arcOne.brassRoute,hasEvidence);
        if(option!=null){
            if(AelAction(x+29,y+443,763,43,option,true)){ResolveBrassDialogue(topic);return;}
            if(AelAction(x+29,y+499,763,34,"Leave without acting  [Esc]"))CloseBrassDialogue();
        }else if(AelAction(x+29,y+463,763,44,"Leave  [Esc]",true))CloseBrassDialogue();
    }
    void ResolveBrassDialogue(BrassDialogue topic){
        if(screen!=Screen.BrassTalk||brassTalk!=topic)return;
            if(topic==BrassDialogue.Kaelen&&arcOne.brassRoute<2)arcOne.brassRoute=2;
            if(topic==BrassDialogue.TrenchGate&&arcOne.brassRoute<4)arcOne.brassRoute=3;
            if(topic==BrassDialogue.Ledger)arcOne.brassEvidence|=1;
            if(topic==BrassDialogue.Marrow&&(arcOne.brassEvidence&1)!=0&&arcOne.brassRoute<4)arcOne.brassRoute=4;
            if(topic==BrassDialogue.Foreman&&(arcOne.brassEvidence&1)!=0&&arcOne.brassRoute<4)arcOne.brassRoute=5;
        CloseBrassDialogue();SaveWorld();
    }
 }
}
