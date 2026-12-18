using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Aeloria {
 public sealed partial class AeloriaCampaign : MonoBehaviour {
    enum Screen { Title,Intro,Play,Pause,Choices,SpireDecision,VaelenYield,Settings,Civic,Designer,Inventory,Map,ArcOneEnding,ArcFlight,BrassTalk,SwordSkills,Tutorial,EncounterFate,VaelenExecution,ApexTalk,ApexLiftRide }
    [Serializable] sealed class StorySave {
        public int stage,rootFate,solvathMapVersion,solvathRest,waystones;
        public Vector3 position;
        public float hp=100,energy=100,yaw;
        public bool threadDown,schoolMagic;
        public int schoolSpell,schoolKnownSpells;
        public float[] schoolCooldown;
        public AeloriaEcho echo=new();
        public HorseChronicle horse;
        public CivicChronicle civic;
        public FrontierChronicle frontier;
        public GearChronicle gear;public MeridianChronicle meridian;public SwordSkillChronicle swordSkills;public EncounterFateChronicle encounterFates;
    }
    sealed class Adversary {
        public Transform root,rig,arm,forelimb,hurtAnchor;
        public float health,max,hit,warm,recover,guardStagger,guardLeft,guardGap,manaGap,windMax,poseRelease,poseReleaseMax;
        public bool manaWind;
        public Vector3 manaTarget;
        public int type;
        public bool returning,down,ally,pending;
        public float tetherChillLeft,tetherChillGap,tetherRootLeft,tetherRootGap;
    }
    const int Vaelen=0,Scout=1,Thread=2;
    static readonly Vector3 Home=new(0,.10f,-26), Core=new(0,0,0), RootCourt=new(0,0,106+SolvathJourneyInsert), Dock=new(22,0,106+SolvathJourneyInsert);
    static readonly AeloriaEcho.Magic[] artMagic={AeloriaEcho.Magic.Root,AeloriaEcho.Magic.Ember,AeloriaEcho.Magic.Frost,AeloriaEcho.Magic.Storm};
    static readonly Color ember=new(1,.29f,.14f),rootGlow=new(.36f,.87f,.61f),goldVein=new(1,.67f,.26f),cloakCrimson=new(.43f,.048f,.117f);
    readonly Dictionary<string,Material> aeloriaMaterials=new();
    Screen screen;
    AeloriaEcho echo=new();
    int selectedSlot,stage,rootFate,chosenMagic;
    float hp=100,energy=100,introAt,noticeUntil,vaelenHp,vaelenMax;
    float soundTravelSpeed;int prologueSoundBeat=-1;
    float yaw,pitch=13,fall,attack,contact,dodge,blink,combatClock,spellTimer;
    bool threadDown,attacked,heldToRelease,sessionStarted,confirmFresh;
    string nearbyText="",notice="";
    CharacterController body;
    Transform walker,walkerArt;
    Camera storyCamera;
    Material twilightSky;
    static readonly int BelowVistaVisibility=Shader.PropertyToID("_AelBelowVista");
    Adversary rival,scout,widow;
    LineRenderer castGlyph;
    Vector3 dashDirection;
    AeloriaEcho.Magic pendingMagic;
    int IntroCard=>Mathf.Clamp((int)((Time.unscaledTime-introAt)/PrologueBeatSeconds),0,3);
    bool VaelenVisible=>rival!=null&&!rival.down&&!rival.ally&&rival.root&&(rival.root.position-walker.position).sqrMagnitude<34*34;
    string SelectedTether=>artMagic[Mathf.Clamp(chosenMagic,0,3)].ToString();
    string StoryKey(int index)=>"Aeloria.Solvath.World."+(Mathf.Clamp(index,0,2)+1);
    bool HasWorld(int index)=>PlayerPrefs.HasKey(StoryKey(index));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartIfAshward(){
        if(SceneManager.GetActiveScene().name!="AshwardBasin")return;
        if(UnityEngine.Object.FindAnyObjectByType<AeloriaCampaign>())return;
        new GameObject("Aeloria / Solvath").AddComponent<AeloriaCampaign>();
    }
    void Awake(){
        LoadSettings();
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.29f,.31f,.42f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.117f,.093f,.176f);RenderSettings.fogStartDistance=36;RenderSettings.fogEndDistance=160;
        BuildAeloriaWorld();
        var cam=new GameObject("Aeloria camera");cam.transform.SetParent(transform,false);
        storyCamera=cam.AddComponent<Camera>();storyCamera.tag="MainCamera";
        storyCamera.clearFlags=CameraClearFlags.SolidColor;storyCamera.backgroundColor=new Color(.20f,.105f,.24f);
        var sky=Resources.Load<Shader>("AeloriaTwilight");
        if(sky&&sky.isSupported){twilightSky=new Material(sky);twilightSky.SetTexture("_PixelMatte",PaintAshwardAtlas());twilightSky.SetFloat(BelowVistaVisibility,0);RenderSettings.skybox=twilightSky;storyCamera.clearFlags=CameraClearFlags.Skybox;}
        storyCamera.fieldOfView=53;storyCamera.farClipPlane=270;storyCamera.nearClipPlane=.13f;
        cam.AddComponent<AudioListener>();InitInkPresentation();BuildAeloriaSound();
        var light=new GameObject("Violet twilight key");light.transform.SetParent(transform,false);
        light.transform.rotation=Quaternion.Euler(34,146,0);var key=light.AddComponent<Light>();
        key.type=LightType.Directional;key.intensity=1.15f;key.color=new Color(.68f,.74f,1);key.shadows=LightShadows.Hard;
        walker=new GameObject("Tether-Walker").transform;walker.SetParent(transform,false);walker.position=Home;
        walker.gameObject.layer=2;
        body=walker.gameObject.AddComponent<CharacterController>();body.height=1.82f;body.center=new Vector3(0,.91f,0);body.radius=.31f;body.stepOffset=.28f;
        walkerArt=new GameObject("Traveler silhouette").transform;walkerArt.SetParent(walker,false);
        BuildAeloriaPlayer(walkerArt);InitAeloriaHorse();InitBladeFeedback();InitDefenseFeedback();InitSchoolMagicFeedback();
        castGlyph=MakeRing(transform,"Tether cast");
        castGlyph.gameObject.SetActive(false);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        ApplyDisplaySettings();
        screen=Screen.Title;UpdateStoryCamera(true);
        Debug.Log("Aeloria "+Application.version+" / title ready");
    }
    void OnDestroy(){
        DesignerListen(null);ClearEnemyExecution();RestoreDisplayPacing();DisposeControlTutorial();
        RestoreMeridianSky();ResetCivicLight();DisposeSchoolMagic();DisposeAeloriaHorse();DisposeSolvathValleyAudio();ResetUpperSolvathLight();DisposeDefenseFeedback();DisposeAeloriaSound();DisposeBladeFeedback();DisposeAshwardAtlas();DisposeInkPresentation();DisposeAeloriaUI();DisposeAeloriaPlayerArt();DisposeAeloriaBossArt();DisposeAeloriaWorld();DisposeBossCombatArt();DisposeExecutionFoley();
        if(twilightSky){if(RenderSettings.skybox==twilightSky)RenderSettings.skybox=null;Destroy(twilightSky);}
        foreach(var mat in aeloriaMaterials.Values)if(mat)Destroy(mat);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void OnApplicationQuit(){if(screen==Screen.Settings)SaveSettings();if(sessionStarted)SaveWorld();}
    void OnApplicationFocus(bool focus){if(!focus&&(screen==Screen.Play||screen==Screen.Designer))SetStoryScreen(Screen.Pause);}

    void SetSlot(int slot){
        if(screen!=Screen.Title)return;
        int pick=Mathf.Clamp(slot,0,2);if(pick!=selectedSlot){CancelDeleteChronicle();AeloriaMenuSound(false);}
        selectedSlot=pick;confirmFresh=false;
    }
    void StartWorld(bool load){
        ClearTetherArts();
        if(screen!=Screen.Title||DeleteChroniclePending||deleteChronicleWaitForSubmitRelease||deleteChronicleClosedFrame==Time.frameCount)return;
        StorySave state=null;
        if(load){
            try{state=JsonUtility.FromJson<StorySave>(PlayerPrefs.GetString(StoryKey(selectedSlot),""));}
            catch(ArgumentException){}
            if(state==null){StoryNote("This world cannot be read.");return;}
        }else if(HasWorld(selectedSlot)&&!confirmFresh){
            confirmFresh=true;StoryNote("This world has a save. Choose New again to replace it when you save.");return;
        }
        AeloriaMenuSound(true);confirmFresh=false;ResetDesignerSession();ResetAdversaries();ResetVaelenPresentation();
        stage=Mathf.Clamp(state?.stage??0,0,2);rootFate=Mathf.Clamp(state?.rootFate??0,0,2);
        echo=state?.echo??new AeloriaEcho();threadDown=state?.threadDown??false;
        energy=Mathf.Clamp(state?.energy??100,0,100);
        yaw=state?.yaw??0;pitch=13;chosenMagic=0;attack=dodge=blink=0;ResetDefense(true);
        solvathRest=state?.solvathRest==1?1:0;
        LoadMeridianChronicle(state?.meridian);
        LoadWaystones(state?.waystones??0);
        ResetCivicChronicle(state?.civic);
        LoadSolvathFrontier(state?.frontier);
        ResetAeloriaHouseRoom();
        ResetUpperSolvathLight();
        SetWalker(state!=null?MeridianRestore(SolvathRestoreMapPosition(state.position,state.solvathMapVersion)):Home);
        RestoreAeloriaHorse(state?.horse);
        LoadSchoolMagic(state);
        LoadAeloriaGear(state?.gear);
        hp=Mathf.Clamp(state?.hp??MaxHealth,1,MaxHealth);guardValue=GuardCapacity;
        LoadSwordSkills(state?.swordSkills);
        LoadEncounterFates(state?.encounterFates);
        RefreshAeloriaGrimoireChests();
        sessionStarted=true;nearbyText="";notice="";
        if(load){SetStoryScreen(Screen.Play);RefreshAdversaries();StoryNote("Solvath remembered this world.");}
        else {introAt=Time.unscaledTime;SetStoryScreen(Screen.Intro);}
    }
    void AdvanceIntro(){
        int card=IntroCard;
        if(card>=3){FinishIntro();return;}AeloriaMenuSound(false);
        introAt=Time.unscaledTime-(card+1)*PrologueBeatSeconds-.02f;
    }
    void FinishIntro(){
        if(screen!=Screen.Intro)return;
        EnterControlTutorial();
    }
    void SetStoryScreen(Screen next){
        screen=next;introLensBeat=-1;prologueSoundBeat=-1;
        OnTargetLockScreen(next);
        if(twilightSky)twilightSky.SetFloat(BelowVistaVisibility,
            next==Screen.Title||next==Screen.Intro||(next==Screen.Settings&&settingsReturn==Screen.Title)?0:1);
        if(next==Screen.Title){ResetDesignerSession();ResetAeloriaHouseRoom();ClearTetherArts();}else if(next!=Screen.Play)HideTetherArt();
        if(next!=Screen.Title){aelMusicPanel=false;CancelDeleteChronicle();}
        if(next!=Screen.Intro&&prologueWalker)prologueWalker.enabled=false;
        bool playing=next==Screen.Play||next==Screen.Tutorial;
        Cursor.lockState=playing?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!playing;
        heldToRelease=BoundHeld(Binding.Blade,Keyboard.current);
        if(!playing){
            nearbyText="";soundTravelSpeed=0;
            if(next!=Screen.Map){attack=0;CancelBladeFeedback();ResetDefense(false);}
        }
    }
    void ResumeWorld(){if(screen==Screen.Pause)SetStoryScreen(Screen.Play);}
    void ReturnTitle(){EndReprisal();if(InBossPractice)FinishBossPractice("");if(screen==Screen.Tutorial)LeaveControlTutorial(false);if(sessionStarted&&screen!=Screen.Intro)SaveWorld();sessionStarted=false;SetStoryScreen(Screen.Title);confirmFresh=false;}
    void StoryNote(string message){notice=message;noticeUntil=Time.unscaledTime+5.6f;}
    void SaveWorld(){
        if(InBossPractice){StoryNote("Practice does not save.");return;}if(!sessionStarted||screen==Screen.Title||screen==Screen.Intro||screen==Screen.Tutorial||!body)return;
        var state=new StorySave{stage=stage,rootFate=rootFate,position=MeridianSavePosition(AeloriaHouseSavePosition(walker.position)),yaw=yaw,hp=Mathf.Max(1,hp),
            energy=energy,threadDown=threadDown,echo=echo,solvathMapVersion=SolvathTravelVersion,solvathRest=solvathRest,horse=CaptureAeloriaHorse(),civic=civic,frontier=frontier,gear=gear,meridian=arcOne,swordSkills=swordSkills,encounterFates=encounterFates,waystones=waystones};
        SaveSchoolMagic(state);
        PlayerPrefs.SetString(StoryKey(selectedSlot),JsonUtility.ToJson(state));PlayerPrefs.Save();
        StoryNote("World "+(selectedSlot+1)+" saved.");
    }
    void SetWalker(Vector3 position){
        EndReprisal();
        ClearTetherBolts();
        if(!SolvathCanRestore(position))position=Home;
        ResetAeloriaSwimming();
        if(!IsMeridianPocket(position)&&!arcOneFlight)RestoreMeridianSky();
        PrepareMeridianLocation(position);
        CaptureAeloriaHouseTransition(position);
        PrewarmSolvathFrontier(position);
        body.enabled=false;walker.position=position;body.enabled=true;fall=0;
        walkerArt.rotation=Quaternion.Euler(0,yaw,0);
    }

    void Update(){
        TickAeloriaWorld(Time.unscaledTime);
        var k=Keyboard.current;var m=Mouse.current;SampleBoundInput(k);
        if(screen==Screen.ApexLiftRide){TickApexLiftRide(escapePressed||k?.enterKey.wasPressedThisFrame==true||k?.numpadEnterKey.wasPressedThisFrame==true);return;}
        if(TickEnemyExecution())return;
        if(TickControlTutorial(k,m))return;
        if(TickMeridianFlight(k))return;
        if(TickEncounterFates(k))return;
        if(screen==Screen.BrassTalk){if(escapePressed)CloseBrassDialogue();return;}
        if(screen==Screen.ApexTalk){if(escapePressed)CloseApexDialogue();return;}
        if(TickDesignerInput(k)||TickAeloriaBigMap(k)||TickAeloriaInventory(k)||TickSwordSkillTree(k))return;
        if(!escapePressed)TickCivicClock(Time.deltaTime);
        TickUpperSolvathLight();TickSolvathCivicLight();TickCivicCrowd(Time.deltaTime);
        if(screen==Screen.Civic){if(escapePressed)CloseCivic();return;}
        if(screen==Screen.Settings){UpdateSettingsKeys(k);return;}
        if(screen==Screen.Title){
            if(TickDeleteChronicleKeys(k))return;
            if(k?.f10Key.wasPressedThisFrame==true){OpenSettings();return;}
            if(!HandleTitleMusicKeys(k)&&k?.enterKey.wasPressedThisFrame==true)StartWorld(HasWorld(selectedSlot));
            return;
        }
        if(screen==Screen.Intro){
            if(escapePressed||Time.unscaledTime-introAt>=PrologueBeatSeconds*4)FinishIntro();
            else if(k?.enterKey.wasPressedThisFrame==true||k?.numpadEnterKey.wasPressedThisFrame==true)AdvanceIntro();
            return;
        }
        if(screen==Screen.ArcOneEnding){TickArcOneEndCinematic(k);return;}
        if(screen==Screen.VaelenExecution){
            TickVaelenExecution(escapePressed||k?.enterKey.wasPressedThisFrame==true||BoundDown(Binding.Interact,k));
            return;
        }
        if(screen==Screen.VaelenYield){
            TickVaelenYield(escapePressed||k?.enterKey.wasPressedThisFrame==true||BoundDown(Binding.Interact,k));
            return;
        }
        if(escapePressed){
            if(screen==Screen.Play)SetStoryScreen(Screen.Pause);else SetStoryScreen(Screen.Play);
            return;
        }
        if(screen==Screen.Pause&&k?.f10Key.wasPressedThisFrame==true){OpenSettings();return;}
        if(screen==Screen.Pause&&BoundDown(Binding.Save,k))SaveWorld();
        if(screen!=Screen.Play||k==null)return;
        float dt=Mathf.Min(.045f,Time.deltaTime);
        combatClock+=dt;energy=Mathf.Min(100,energy+10*dt);TickDefense(dt);TickSchoolMagic(dt);TickCharterlightCampus(dt);
        if(screen!=Screen.Play)return;
        if(BoundDown(Binding.Mount,k))ToggleAeloriaHorse();
        if(BoundDown(Binding.Save,k))SaveWorld();
        if(BoundDown(Binding.Root,k))PickTether(0);if(BoundDown(Binding.SelectEmber,k))PickTether(1);
        if(BoundDown(Binding.Frost,k))PickTether(2);if(BoundDown(Binding.Storm,k))PickTether(3);
        if(!BoundHeld(Binding.Blade,k))heldToRelease=false;
        TickHostileTargetLock(BoundDown(Binding.TargetLock,k)&&Cursor.lockState==CursorLockMode.Locked,dt);
        if(m!=null&&hostileTargetLock==null){
            if(Cursor.lockState==CursorLockMode.Locked){
                var delta=m.delta.ReadValue();
                yaw+=delta.x*.118f*lookSensitivity; pitch=Mathf.Clamp(pitch-delta.y*.10f*lookSensitivity*(invertLook?-1:1),4,58);

            }
        }
        bool bladeTap=!heldToRelease&&Cursor.lockState==CursorLockMode.Locked&&BoundDown(Binding.Blade,k);
        bool guardTap=BoundDown(Binding.Guard,k),castTap=BoundDown(Binding.Cast,k),emberTap=BoundDown(Binding.Ember,k);
        bool schoolTap=SchoolCastDown(k);
        bool dashTap=BoundDown(Binding.Dash,k)&&dodge<=0&&dashCooldownLeft<=0;
        if(HorseMounted&&(bladeTap||guardTap||castTap||emberTap||schoolTap||dashTap))DismountAeloriaHorse();
        bool onFoot=!HorseMounted;
        bool guardNow=onFoot&&BoundHeld(Binding.Guard,k);
        SetGuardInput(onFoot&&!dashTap&&guardTap,guardNow);
        UpdateSchoolMagicInput(k,onFoot,dashTap,schoolTap);
        bool skillChord=HandleSwordSkillInput(k,onFoot&&!dashTap&&!schoolTap&&!guardNow&&Cursor.lockState==CursorLockMode.Locked);
        if(onFoot&&!dashTap&&!schoolTap&&!skillChord&&bladeTap)QueuePlayerBlade(CameraRelativeMove(k));
        if(onFoot&&!dashTap&&!schoolTap&&castTap)QueueStrike(artMagic[chosenMagic]);
        if(onFoot&&!dashTap&&!schoolTap&&emberTap)QueueStrike(AeloriaEcho.Magic.Ember);
        TickSolvathFrontier();
        float animatedSpeed=StepWalker(k,dt);soundTravelSpeed=animatedSpeed;
        RefreshAdversaries();
        TickStrike(dt);
        if(screen==Screen.Play)TickTetherArts(dt);
        if(screen==Screen.Play)TickMeridianPockets(dt);
        if(screen==Screen.Play)TickReprisals(dt);
        if(screen!=Screen.Play)return;
        if(!IsMeridianPocket(walker.position)&&!InSolvathCivic(walker.position)&&!InAeloriaHouseInterior(walker.position)){TickAdversary(rival,dt);TickAdversary(scout,dt);TickAdversary(widow,dt);}
        AnimateAeloriaPlayer(dt,animatedSpeed,body.isGrounded);
        TickBladeFeedback(dt);TickDefenseVisuals(dt);TickVaelenEffects(dt);
        TickMeridianOutposts(dt);
        TickContext(BoundDown(Binding.Interact,k));
        spellTimer=Mathf.Max(0,spellTimer-dt);
        castGlyph.gameObject.SetActive(spellTimer>0);
        if(spellTimer>0)castGlyph.transform.localScale=Vector3.one*Mathf.Lerp(1.55f,.55f,spellTimer/.45f);
    }
    void PickTether(int i){chosenMagic=i;if(stage>0)StoryNote(SelectedTether+" tether selected.");}
    void LateUpdate(){
        ResizeInkPresentation();UpdateBossCombatArt(Time.unscaledDeltaTime);UpdateStoryCamera(false);ApplyEnemyExecutionFraming();UpdatePrologueWalker();TickAeloriaHorsePresentation();FaceBrassCast();
        TickAeloriaSound(Time.unscaledDeltaTime,screen==Screen.Title||(screen==Screen.Settings&&settingsReturn==Screen.Title),screen==Screen.Intro,screen==Screen.Play,
            !HorseMounted&&!aeloriaSwimming&&soundTravelSpeed>.15f&&dodge<=0&&body.isGrounded,
            soundTravelSpeed>=4.65f);
        TickSolvathValleyAudio(Time.unscaledDeltaTime);
        TickSolvathFrontierSettlements(Time.unscaledTime);
        TickSolvathFrontierLight();TickCharterlightLight();
        if(screen==Screen.Intro&&prologueSoundBeat!=IntroCard&&IntroBeatAge>.55f){
            prologueSoundBeat=IntroCard;
            if(prologueSoundBeat==1)AeloriaCoreSound(false);
            if(prologueSoundBeat==2)AeloriaCastSound(3);
        }
    }
    void UpdateStoryCamera(bool snap){
        if(!storyCamera||!walker)return;
        if(screen==Screen.Tutorial){UpdateControlTutorialCamera(snap);return;}
        SyncMeridianSky();
        Vector3 look,eye;
        bool vaelenShot=HasVaelenCinematic;
        if(screen==Screen.Title||(screen==Screen.Settings&&settingsReturn==Screen.Title)){
            float drift=Mathf.Sin(Time.unscaledTime*.105f);
            eye=new Vector3(-9.6f+drift*1.9f,7.7f+drift*.44f,-34.6f);
            look=new Vector3(4.9f,12.7f,42);
            storyCamera.fieldOfView=55;
        }else if(screen==Screen.ApexLiftRide){
            ApexLiftCamera(out eye,out look,out float liftLens);storyCamera.fieldOfView=liftLens;
        }else if(screen==Screen.ArcFlight){
            MeridianFlightCamera(out eye,out look);
            float descentLens=60f;
            FrameCrownDescent(ref eye,ref look,ref descentLens);
            storyCamera.fieldOfView=descentLens;
        }else if(meridianArena==4&&ironFoe!=null&&screen!=Screen.EncounterFate){
            float range=FlatDistance(walker.position,ironFoe.root.position);
            float pull=form==1?1:Mathf.InverseLerp(12,2,range);
            look=walker.position+Vector3.up*(form==1?2.15f:1.48f);
            eye=look+Quaternion.Euler(Mathf.Clamp(pitch-2,-5,48),yaw,0)*Vector3.back*(form==1?8.3f:5.4f+pull*1.1f);
            storyCamera.fieldOfView=form==1?63:54;
        }else if(vaelenShot){
            GetVaelenYieldCamera(out eye,out look,out float field);storyCamera.fieldOfView=field;
        }else if(screen==Screen.Intro){
            int beat=IntroCard;
            if(beat!=introLensBeat){introLensBeat=beat;snap=true;}
            GetIntroShot(out eye,out look,out float field);
            storyCamera.fieldOfView=field;
        }else{
            look=walker.position+Vector3.up*(1.48f+HorseCameraLift-(aeloriaSwimming?.45f:0f));
            var dir=Quaternion.Euler(pitch,yaw,0)*Vector3.back;
            float length=7.0f+(dodge>0?.29f*Mathf.Sin(Mathf.PI*(1-dodge/DashDuration)):0);
            if(Physics.SphereCast(look,.21f,dir,out var hit,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))length=Mathf.Max(.5f,hit.distance-.24f);
            eye=look+dir*length;storyCamera.fieldOfView=58;
        }
        var t=storyCamera.transform;
        RemoveBossShake(t);
        float k=snap?1:1-Mathf.Exp(-Time.unscaledDeltaTime*18);
        t.position=Vector3.Lerp(t.position,eye,k);
        var aim=look+(screen==Screen.Title||screen==Screen.Intro||screen==Screen.ApexLiftRide||vaelenShot?Vector3.zero:Vector3.up*.52f);
        if(!vaelenShot&&screen!=Screen.ApexLiftRide)aim+=TargetLockCameraLead(k);
        t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(aim-t.position),k);
        if(screen==Screen.Play&&bladeJolt>0)
            t.rotation*=Quaternion.Euler(-.32f*(bladeJolt/.115f)*Mathf.Sin((.115f-bladeJolt)*43f),0,0);
        ApplyBossShake(t);
    }
    Vector3 CameraRelativeMove(Keyboard k){
        var axis=new Vector3((BoundHeld(Binding.Right,k)?1:0)-(BoundHeld(Binding.Left,k)?1:0),0,(BoundHeld(Binding.Forward,k)?1:0)-(BoundHeld(Binding.Backward,k)?1:0));
        if(TryTargetLockHeading(out var toward,false))
            return Vector3.Cross(Vector3.up,toward)*axis.normalized.x+toward*axis.normalized.z;
        return Quaternion.Euler(0,yaw,0)*axis.normalized;
    }
    float StepWalker(Keyboard k,float dt){
        var walk=CameraRelativeMove(k);
        if(TryMoveAeloriaHorse(walk,BoundHeld(Binding.Sprint,k),dt,out float mountedSpeed))return mountedSpeed;
        RefreshAeloriaSwimming();
        if(aeloriaSwimming&&dodge<=0)return StepAeloriaSwimming(walk,dt);
        if(BoundDown(Binding.Dash,k))BeginTetherDash(walk);
        bool dashing=dodge>0;
        bool planted=body.isGrounded;
        fall=planted?-2f:Mathf.Max(-25,fall-22*dt);
        Vector3 velocity;
        if(dashing){
            float phase=Mathf.Clamp01(1-(dodge-dt*.5f)/DashDuration);
            velocity=dashDirection*DashSpeed(phase);
            dodge=Mathf.Max(0,dodge-dt);
            if(dodge<=0)moveVelocity=Vector3.ClampMagnitude(velocity,2.8f);
        }else{
            float pace=guardHeld||guardParryLeft>0?2.07f:attack>0?2.48f:(BoundHeld(Binding.Sprint,k)?5.45f:4.0f)*GearFootSpeed;
            var desired=walk*pace;
            float accel=walk.sqrMagnitude<.01f?38f:planted?29f:17f;
            if(moveVelocity.sqrMagnitude>.15f&&Vector3.Dot(moveVelocity,desired)<-.05f)accel=45f;
            moveVelocity=Vector3.MoveTowards(moveVelocity,desired,accel*dt);
            velocity=moveVelocity;
        }
        var flags=body.Move((velocity+Vector3.up*fall)*dt);
        if(dashing&&(flags&CollisionFlags.Sides)!=0){
            dodge=Mathf.Min(dodge,DashDuration*.22f);moveVelocity=Vector3.zero;
        }
        if(!dashing&&!(attack>0&&pendingMagic==AeloriaEcho.Magic.Unmarked)){
            if(TryTargetLockHeading(out var facing,false))
                walkerArt.rotation=Quaternion.Slerp(walkerArt.rotation,Quaternion.LookRotation(facing),1-Mathf.Exp(-dt*15));
            else if(!guardHeld&&guardParryLeft<=0&&walk.sqrMagnitude>.01f)
                walkerArt.rotation=Quaternion.Slerp(walkerArt.rotation,Quaternion.LookRotation(walk),1-Mathf.Exp(-dt*14));
        }
        if(TryMeridianFallRecovery())return 0;
        if(walker.position.y<-10.5f){ResetDefense(false);ResetAeloriaHorseAfterFall();ClearSchoolEffects();ClearTetherArts();SetWalker(SolvathRespawnPosition());}
        RefreshAeloriaSwimming();
        Vector3 actual=body.velocity;
        return new Vector2(actual.x,actual.z).magnitude;
    }

    void CancelBladeForDodge(){
        if(attack<=0||pendingMagic!=AeloriaEcho.Magic.Unmarked)return;
        attack=0;attacked=true;CancelBladeFeedback();
    }
    bool QueueStrike(AeloriaEcho.Magic magic){
        if((screen!=Screen.Play&&(screen!=Screen.Tutorial||magic!=AeloriaEcho.Magic.Unmarked))||
            schoolCastLock>0||attack>0||dodge>0||guardHeld||guardParryLeft>0)return false;
        bool art=magic!=AeloriaEcho.Magic.Unmarked;
        float cost=GearMana(19f);
        if(art&&(stage<1||energy<cost)){
            StoryNote(stage<1?"The miniature Spire is still dormant.":"Not enough Tether energy.");return false;
        }
        pendingMagic=magic;
        if(!art)ArmBladeFeedback();
        else bladeChainUntil=0;
        attack=art?.62f:MeleeSwingDuration;
        contact=art?.31f:MeleeSwingDuration*(1-MeleeContactProgress);attacked=false;
        if(art){
            castGlyph.transform.position=walker.position+Vector3.up*.12f;
            SetRing(castGlyph,MagicTint(magic));spellTimer=.45f;
            AeloriaCastSound(Array.IndexOf(artMagic,magic));
        }
        return true;
    }
    void TickStrike(float dt){
        if(attack<=0)return;
        float previous=attack;attack=Mathf.Max(0,attack-dt);
        bool melee=pendingMagic==AeloriaEcho.Magic.Unmarked;
        if(melee)TickBladeAudio(1-attack/MeleeSwingDuration);
        if(!attacked&&previous>=contact&&attack<=contact){
            attacked=true;
            if(melee&&screen==Screen.Tutorial)ResolveTutorialBlade();
            else if(melee)ResolveBladeSweep();
            else BeginTetherArt(pendingMagic);
        }
        if(melee&&attack<=0&&bladeFollowBuffered&&screen==Screen.Play){
            bladeFollowBuffered=false;
            QueuePlayerBlade(bladeFollowHeading);
        }
    }
    void HitAdversary(Adversary e,AeloriaEcho.Magic magic,float strength){
        float healthBefore=e?.health??0;
        if((meridianArena==1&&TryHitArcOneRootwarden(e,magic,strength))||
           (meridianArena==2&&TryHitArcOneSpider(e,magic,strength))){
            RecordGearCombat(healthBefore-(e?.health??0));return;
        }
        if(e==null||e.down||e.ally)return;
        if(e==ironFoe){HitIronDuel(magic,strength);return;}
        float factor=e.type==Vaelen&&e.returning?echo.DamageMultiplier(magic):1f;
        float guardFactor=VaelenGuardFactor(e,magic);
        e.health=VaelenPhaseHealth(e,Mathf.Max(0,e.health-strength*factor*guardFactor));e.hit=.22f;DelayWaystoneTravel();RecordGearCombat(healthBefore-e.health);
        if(guardFactor<1)StoryNote("Vaelen caught your blade. Change your angle or use a Tether.");
        if(e.type==Vaelen){
            vaelenHp=e.health;
            if(magic==AeloriaEcho.Magic.Unmarked&&guardFactor>=1&&strength>0&&e.root)
                BossBlood(e.root.position+Vector3.up*1.36f,e.root.position-walker.position,false,e.health<=0);
        }
        if(factor<1)StoryNote("His scars resist "+magic+". Try "+echo.CounterMagic+".");
        if(e.health>0)return;
        e.down=true;e.pending=false;e.warm=0;
        QueueOrdinaryFate(e);
        if(e.type==Vaelen&&e.returning){
            if(echo.TryRecordReturnDefeat()){EarnGearMilestone(GearReturnVaelen);BeginVaelenYield(e);}
        }else if(e.type==Vaelen){
            if(echo.TryRecordFirstDefeat(magic)){stage=2;EarnGearMilestone(GearFirstVaelen);StoryNote("Vaelen falls into the roots. Follow the road past Cedarfell. +1 stat point.");}
            e.root.gameObject.SetActive(false);
        }else if(e.type==Thread){
            threadDown=true;e.root.gameObject.SetActive(false);StoryNote("The Threadwidow is still. The grove is quiet.");
        }else if(e.type==MeridianBandit){
            e.root.gameObject.SetActive(false);
        }else{
            e.root.gameObject.SetActive(false);StoryNote(echo.ScoutName+" falls back into the jungle.");
        }
    }
    void RefreshAdversaries(){
        if(stage<1||IsMeridianPocket(walker.position)||InSolvathCivic(walker.position)||InAeloriaHouseInterior(walker.position))return;
        if(rival==null&&echo.stage==AeloriaEcho.Stage.FirstEncounter)rival=MakeAdversary(Vaelen,new Vector3(0,.06f,17));
        if(echo.stage==AeloriaEcho.Stage.Adapting&&walker.position.z>=SolvathReturnThreshold&&echo.TryBeginReturn()){
            if(rival?.root)Destroy(rival.root.gameObject);
            rival=MakeAdversary(Vaelen,SolvathReturnArena,true);
            StoryNote(echo.DisplayName+" returns. "+echo.Scars);
        }
        if(rival==null&&echo.stage==AeloriaEcho.Stage.ReturnEncounter)rival=MakeAdversary(Vaelen,SolvathReturnArena,true);
        if(rival==null&&echo.stage==AeloriaEcho.Stage.AwaitingChoice){
            rival=MakeAdversary(Vaelen,SolvathReturnArena,true);
            rival.down=true;rival.health=0;vaelenHp=0;
        }
        if(echo.IsTethered&&rival==null)SpawnTetheredVaelen();
        if(rival==null&&echo.HasBoundAlly){
            rival=MakeAdversary(Vaelen,BoundVaelenSpawn(),true);rival.ally=true;
        }
        if(scout==null&&!EncounterFateCleared(FateScout))scout=MakeAdversary(Scout,new Vector3(-6,.06f,44));
        // Threadwidow is reserved for a later region; legacy threadDown is only preserved in existing saves.
    }
    Adversary MakeAdversary(int type,Vector3 location,bool returned=false){
        var holder=new GameObject(type==Vaelen?echo.DisplayName:type==Scout?echo.ScoutName:"The Threadwidow");
        holder.transform.SetParent(transform,false);holder.transform.position=location;
        var e=new Adversary{root=holder.transform,type=type,returning=returned};
        if(type==Thread)e.rig=CreateThreadwidow(e.root);
        else{
            e.rig=new GameObject("Armored silhouette").transform;e.rig.SetParent(e.root,false);
            e.rig.localScale=type==Vaelen?new Vector3(1.03f,returned?1.29f:1.25f,.99f):Vector3.one*(1+echo.scoutRank*.10f);
            if(type==Vaelen)BuildVaelenPilgrim(e);
            else HumanArt(e.rig,true,type==Scout,out e.arm,out e.forelimb);
        }
        e.max=e.health=type==Thread?154:type==Vaelen?VaelenEncounterHealth(returned):48+echo.scoutRank*19;
        if(type==Vaelen){e.guardGap=1.55f;e.manaGap=returned?1.4f:2.25f;vaelenHp=e.health;vaelenMax=e.max;}
        return e;
    }
    void TickAdversary(Adversary e,float dt){
        if(e==null||!e.root||!e.root.gameObject.activeSelf)return;
        if(e.down){
            if(e.type==Vaelen)PoseVaelen(e,0,0,false,false,0);
            else e.rig.localRotation=Quaternion.Slerp(e.rig.localRotation,Quaternion.Euler(24,0,-62),1-Mathf.Exp(-dt*6));
            return;
        }
        e.hit=Mathf.Max(0,e.hit-dt);
        if(e.guardStagger>0){
            e.guardStagger=Mathf.Max(0,e.guardStagger-dt);
            e.recover=Mathf.Max(0,e.recover-dt);
            if(e.type==Vaelen)PoseVaelen(e,0,0,false,false,.20f);
            else if(e.arm)e.arm.localRotation=Quaternion.Slerp(e.arm.localRotation,Quaternion.Euler(17,0,31),1-Mathf.Exp(-dt*18));
            return;
        }
        if(e.ally){TickEchoAlly(e,dt);return;}
        if(e.type==Vaelen){TickVaelenBattle(e,dt);return;}
        TickTetherStatuses(e,dt);
        var d=walker.position-e.root.position;d.y=0;float distance=d.magnitude;
        float limit=e.type==Thread?15:e.type==Vaelen?24:14;
        float reach=e.type==Thread?4.35f:e.type==Vaelen?2.46f:1.76f;
        if(distance>limit&&!e.pending){
            if(e.type==Thread)AnimateThreadwidow(e.rig,combatClock,0,0);
            return;
        }
        if(!e.pending&&distance>.05f)e.root.rotation=Quaternion.Slerp(e.root.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-dt*8));
        if(e.recover>0)e.recover-=dt;
        e.poseRelease=Mathf.Max(0,e.poseRelease-dt);
        float gait=0;
        if(e.pending){
            e.warm-=dt;
            if(e.warm<=0){
                e.pending=false;e.recover=e.type==Thread?1.8f:e.returning?1.05f:1.4f;
                e.poseRelease=e.poseReleaseMax=e.type==Thread?.46f:.29f;
                bool inReach=distance<=reach&&distance>.02f&&Vector3.Dot(e.root.forward,d/distance)>.43f;
                bool visible=!Physics.Linecast(e.root.position+Vector3.up*1.12f,walker.position+Vector3.up*.94f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(inReach&&visible&&blink<=0)HurtWalker(e,e.type==Thread?28:e.returning?21:e.type==Scout?10+echo.scoutRank*6:16);
            }
        }else if(e.recover<=0&&distance<=reach*.94f){
            e.pending=true;e.warm=e.type==Thread?1.18f:e.returning?.57f:.74f;
        }else if(e.tetherRootLeft<=0&&e.recover<.35f&&distance>reach*.77f&&distance>.1f){
            float speed=e.type==Thread?2.65f:e.returning?3.92f:e.type==Scout?3.05f+echo.scoutRank*.21f:3.15f;
            if(e.hit>0)speed*=.41f;
            if(e.tetherChillLeft>0)speed*=.54f;
            Vector3 step=d.normalized*speed*dt;
            if(!Physics.SphereCast(e.root.position+Vector3.up*.75f,.36f,d.normalized,out _,step.magnitude+.20f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                e.root.position+=step;gait=.86f;
            }
        }
        float wind=e.pending?Mathf.Clamp01(1-e.warm/(e.type==Thread?1.18f:e.returning?.57f:.74f)):0;
        if(e.type==Thread)AnimateThreadwidow(e.rig,combatClock,gait,wind);
        else{
            float swing=e.poseRelease>0?Mathf.SmoothStep(1f,0f,1f-e.poseRelease/e.poseReleaseMax):0f;
            e.arm.localRotation=Quaternion.Euler(e.pending?(-97*Mathf.SmoothStep(0,1,wind)):Mathf.Sin(combatClock*9)*gait*13+58*swing,0,e.hit*24-wind*27);
            e.forelimb.localRotation=Quaternion.Euler(3+Mathf.Sin(combatClock*6)*gait*9-34*wind+29*swing,0,wind*17);
        }
    }
    void TickEchoAlly(Adversary a,float dt)=>TickPurposefulVaelen(a,dt);
    void HurtWalker(Adversary source,float amount){ApplyWalkerHarm(source,amount,true);}
    void ApplyWalkerHarm(Adversary source,float amount,bool canGuard){
        if(screen!=Screen.Play||designerGod||blink>0||DashInvulnerable)return;
        bool blocked=false;
        float damage=GearHarm(ApplySchoolWard(canGuard?ResolveGuardStrike(source,amount,out blocked):amount));
        if(damage<=0)return;
        InterruptSchoolMend();hp=Mathf.Max(0,hp-damage);DelayWaystoneTravel();
        if(!blocked){
            blink=.44f;
            if(source!=null&&source.root&&(source==wardBoss||source==arcOneSpider||source==rival)){
                BossBlood(walker.position+Vector3.up*1.05f,walker.position-source.root.position,false,hp<=0);
                BossQuake(walker.position,.45f);
            }
        }
        if(hp>0)return;if(InBossPractice){FinishBossPractice("Practice ended. Your chronicle is unchanged.");return;}
        if(source!=null&&source==ironFoe){LoseIronDuel();return;}
        bool promoted=source!=null&&source.type==Scout&&echo.RecordPlayerDeath();
        hp=MaxHealth;energy=100;attack=dodge=0;CancelBladeFeedback();ResetDefense(true);ResetAeloriaHorseAfterFall();ClearSchoolEffects();ClearTetherArts();SetWalker(SolvathRespawnPosition());
        ResetAdversaries();RefreshAdversaries();
        StoryNote(promoted?"The Choir promotes your killer. Now: "+echo.ScoutName+".":solvathRest==1?"The Tether pulled you back to Lantern Refuge.":"The Tether pulled you back to Ashward.");
    }
    void ResetAdversaries(){
        foreach(var e in new[]{rival,scout,widow})if(e?.root){e.root.gameObject.SetActive(false);Destroy(e.root.gameObject);}
        rival=scout=widow=null;vaelenHp=vaelenMax=0;
        ResetMeridianOutposts();
    }

    void TickContext(bool e){
        nearbyText="";
        Vector3 p=walker.position;
        if(meridianArena==4){TryAnvilExit(p,e);return;}
        if(TryExitBossPractice(p,e)||TryWaystoneContext(p,e))return;
        if(meridianArena==2&&TryArcOneSpiderContext(p,e))return;
        if(TryVeridiaContext(p,e)||TryArcOneOverworldContext(p,e))return;
        if(TryVesperglassContext(p,e)||TryAshwatchShelfContext(p,e)||TryMeridianOutpostContext(p,e)||TryAeloriaHouseContext(p,e)||TryCharterlightContext(p,e)||TrySchoolMagicContext(p,e)||TryGrimoireChestContext(p,e)||TrySolvathFrontierSettlementContext(p,e)||TryCivicContext(p,e)||TryContextAeloriaHorse(p,e)||TickSolvathJourneyContext(p,e))return;
        if(stage==0&&FlatDistance(p,Core)<5.2f){
            nearbyText=InteractHint("Touch Ashward's broken core");
            if(e)Awaken();
        }else if(echo.stage==AeloriaEcho.Stage.AwaitingChoice&&rival!=null&&FlatDistance(p,rival.root.position)<4.9f){
            nearbyText=InteractHint("Decide Vaelen's fate");
            if(e)BeginVaelenYield(rival);
        }else if(echo.IsTethered&&rival!=null&&FlatDistance(p,rival.root.position)<4.9f){
            nearbyText=InteractHint("Speak to tethered Vaelen");
            if(e)StoryNote("Vaelen: Your seal holds. My loyalty was never yours.");
        }else if(FlatDistance(p,RootCourt)<6.2f){
            nearbyText=InteractHint(rootFate==0?"Listen to the Root-Spire":"Examine the Root-Spire");
            if(e){
                if(!echo.IsResolved)StoryNote("A living echo is tangled in these roots. Vaelen is still nearby.");
                else if(rootFate==0)SetStoryScreen(Screen.SpireDecision);
                else StoryNote(rootFate==1?"The Root-Spire holds at a cost. The forest is quiet.":"The released Tether shines where the prison seam opened.");
            }
        }else if(FlatDistance(p,Dock)<4.8f){
            nearbyText=InteractHint("Inspect the wind-skiff");
            if(e)StoryNote(rootFate>0?"Ashward Basin chapter complete. The other horizons are not playable in this build.":"The skiff is moored until the fate of the Root-Spire is decided.");
        }else if(FlatDistance(p,new Vector3(6,0,-5))<4.5f){
            nearbyText=InteractHint("Speak with Mera of the Verdant Hollow");
            if(e)StoryNote("Mera: The Spires do more than hold the seasons. Listen to what the roots remember.");
        }
    }
    static float FlatDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    void Awaken(){
        if(stage!=0)return;
        stage=1;energy=100;AeloriaCoreSound(false);castGlyph.transform.position=Core+Vector3.up*.13f;
        SetRing(castGlyph,goldVein);spellTimer=.45f;
        StoryNote("The core breaks inside your chest. You are a Tether-Walker. Vaelen enters Ashward.");
        RefreshAdversaries();
    }
    void ResolveChoice(AeloriaEcho.Choice choice){
        if(screen!=Screen.Choices||echo.stage!=AeloriaEcho.Stage.AwaitingChoice)return;
        if(choice==AeloriaEcho.Choice.Bind&&!TryEncounterBind(FateVaelen))return;
        if(!echo.TryResolve(choice))return;
        int result=choice==AeloriaEcho.Choice.Bind?FateBound:choice==AeloriaEcho.Choice.Tether?FateTethered:FateExecuted;
        encounterFates.encounters[FateVaelen]=result;
        ApplyEncounterFateReward(FateVaelen,result);
        if(choice==AeloriaEcho.Choice.Execute){BeginVaelenExecution();return;}
        if(rival!=null){
            if(choice==AeloriaEcho.Choice.Bind){rival.down=false;rival.ally=true;rival.health=rival.max;rival.rig.localRotation=Quaternion.identity;}
            else if(choice==AeloriaEcho.Choice.Tether)SpawnTetheredVaelen();
            else{rival.down=true;if(rival.root)rival.root.gameObject.SetActive(false);}
        }
        SetStoryScreen(Screen.Play);
        SaveWorld();
        StoryNote(choice==AeloriaEcho.Choice.Bind?"Vaelen: My word, not the Choir's. He joins you.":
            choice==AeloriaEcho.Choice.Tether?"Vaelen: You can hold me here. You cannot make me yours.":
            choice==AeloriaEcho.Choice.Fracture?"Vaelen retreats without his title.":"Vaelen's Ashward echo goes silent. No pact remains.");
    }
    void ChooseSpire(bool stabilize){
        if(screen!=Screen.SpireDecision||rootFate!=0||!echo.IsResolved)return;
        rootFate=stabilize?1:2;SetStoryScreen(Screen.Play);AeloriaCoreSound(true);
        castGlyph.transform.position=RootCourt+Vector3.up*.15f;SetRing(castGlyph,stabilize?goldVein:rootGlow);spellTimer=.45f;
                StoryNote(stabilize?"You held the Root-Spire together. Its keeper stirs beyond the broken threshold.":"You released the Root-Spire's Tether. Its keeper wakes below the roots.");
    }

    Color MagicTint(AeloriaEcho.Magic m)=>m switch{AeloriaEcho.Magic.Ember=>ember,AeloriaEcho.Magic.Frost=>new(.52f,.86f,1),AeloriaEcho.Magic.Storm=>new(.75f,.53f,1),_=>rootGlow};
    Material ActorPaint(Color c,bool glow=false){
        var key=ColorUtility.ToHtmlStringRGBA(c)+(glow?"glow":"lit");
        if(aeloriaMaterials.TryGetValue(key,out var existing))return existing;
        var shader=Shader.Find(glow?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
        if(!shader)shader=Shader.Find("Universal Render Pipeline/Unlit");
        var mat=new Material(shader);if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
        if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.26f);
        aeloriaMaterials.Add(key,mat);return mat;
    }
    Transform ActorPiece(Transform root,PrimitiveType shape,Vector3 pos,Vector3 size,Color c,bool glow=false){
        var g=GameObject.CreatePrimitive(shape);g.transform.SetParent(root,false);g.transform.localPosition=pos;g.transform.localScale=size;
        var collider=g.GetComponent<Collider>();if(collider){collider.enabled=false;Destroy(collider);}
        g.GetComponent<MeshRenderer>().sharedMaterial=ActorPaint(c,glow);return g.transform;
    }
    void HumanArt(Transform art,bool foe,bool small,out Transform arm,out Transform mantle){
        Color navy=new(.068f,.084f,.15f),brass=new(.55f,.32f,.15f),face=new(.66f,.43f,.30f);
        Color fabric=foe?new Color(.242f,.044f,.091f):cloakCrimson;
        ActorPiece(art,PrimitiveType.Capsule,new(0,.99f,0),new(.64f,.49f,.45f),navy);
        ActorPiece(art,PrimitiveType.Capsule,new(0,1.53f,.026f),new(.36f,.26f,.34f),navy);
        ActorPiece(art,PrimitiveType.Cube,new(0,1.51f,.179f),new(.23f,.11f,.10f),foe?brass:face);
        ActorPiece(art,PrimitiveType.Cube,new(0,1.15f,.198f),new(.38f,.19f,.07f),foe?brass:fabric);
        ActorPiece(art,PrimitiveType.Cube,new(0,.78f,.03f),new(.52f,.13f,.45f),fabric);
        for(int i=-1;i<=1;i+=2){
            ActorPiece(art,PrimitiveType.Capsule,new(.178f*i,.43f,0),new(.212f,.31f,.22f),navy);
            ActorPiece(art,PrimitiveType.Cube,new(.169f*i,.11f,.06f),new(.237f,.24f,.38f),navy);
        }
        arm=new GameObject("Tether arm").transform;arm.SetParent(art,false);arm.localPosition=new(.31f,1.18f,0);
        ActorPiece(arm,PrimitiveType.Capsule,new(.036f,-.21f,.051f),new(.154f,.25f,.147f),navy);
        ActorPiece(arm,PrimitiveType.Cube,new(.055f,-.32f,.18f),new(.068f,.095f,.90f),foe?brass:new Color(.37f,.21f,.14f));
        ActorPiece(arm,PrimitiveType.Sphere,new(.056f,-.31f,.66f),Vector3.one*(foe?.13f:.096f),foe?ember:goldVein,true);
        ActorPiece(art,PrimitiveType.Capsule,new(-.37f,.98f,.013f),new(.17f,.29f,.18f),navy);
        mantle=new GameObject("Cloth pivot").transform;mantle.SetParent(art,false);mantle.localPosition=new(0,1.29f,-.14f);
        var cloak=ActorPiece(mantle,PrimitiveType.Cube,new(0,-.51f,-.16f),new(foe?.74f:.63f,.97f,.107f),fabric);
        cloak.localRotation=Quaternion.Euler(16,0,small?11:0);
    }
    LineRenderer MakeRing(Transform parent,string name){
        var t=new GameObject(name);t.transform.SetParent(parent,false);t.transform.localPosition=new Vector3(0,.089f,0);
        var line=t.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=48;
        line.widthMultiplier=.052f;line.numCapVertices=1;line.sharedMaterial=ActorPaint(Color.white,true);
        for(int j=0;j<48;j++){float a=j*Mathf.PI*2/48;line.SetPosition(j,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));}
        return line;
    }
    void SetRing(LineRenderer line,Color c){
        if(!line)return;line.startColor=line.endColor=c;
        var data=new MaterialPropertyBlock();data.SetColor("_BaseColor",c);line.SetPropertyBlock(data);
    }
 }
}
