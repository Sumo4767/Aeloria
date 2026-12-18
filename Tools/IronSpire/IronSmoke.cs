#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    public static void Smoke(){
        EditorSceneManager.OpenScene("Assets/Scenes/AshwardBasin.unity");
        SessionState.SetBool("IronRun",true);
        EditorApplication.EnterPlaymode();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ScheduleIron(){
        if(!SessionState.GetBool("IronRun",false))return;
        SessionState.SetBool("IronRun",false);
        Debug.Log("IRON START");EditorApplication.update+=RunSmoke;
    }
    static void RunSmoke(){
        EditorApplication.update-=RunSmoke;
            try{
                var c=FindAnyObjectByType<AeloriaCampaign>();
                c.IronTest();
                c.sessionStarted=false;
                Debug.Log("IRON PASS");
                EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogError("IRON FAILED "+e);EditorApplication.Exit(2);}
    }
    void IronTest(){
        if(!StoryKey(0).StartsWith("Aeloria.IsolatedSmoke."))throw new Exception("Run only in an isolated test copy.");
        void Check(bool ok,string label){if(!ok)throw new Exception(label+" "+walker.position+" "+nearbyText+" "+screen);}
        void Visit(Vector3 point,string needle){
            SetWalker(point+Vector3.forward*1.2f);
            Physics.SyncTransforms();
            TickContext(false);
            Check(nearbyText.Contains(needle),"context "+needle);
            TickContext(true);
        }
        void Fight(){
            Visit(IronHeart,"Iron-Spire");
            Check(apexTalk==ApexTalk.Challenge,"challenge");
            CloseApexDialogue();BeginIronDuel();
            Check(meridianArena==4&&InAnvil(walker.position)&&MeridianSavePosition(walker.position)==AnvilReturn,"dimension");
            Check(ironFoe!=null&&TetherTargetable(ironFoe)&&MeridianCombatEnemy(MeridianCombatTargetCount-1)==ironFoe,"target");
            for(int j=0;j<30;j++)TickIronDuel(.05f);
            Check(ironFoe.pending&&ironWarning.enabled,"warning");
        }
        void Fate(int id){
            Check(TickEncounterFates(null)&&fateSelection==id,"fate "+id);
            ResolveEncounterFate(FateTethered);
            Check(FateStatus(id)==FateTethered,"tether");
        }
        for(int route=4;route<=5;route++){
            for(int outcome=1;outcome<=3;outcome++){
                sessionStarted=false;screen=Screen.Title;
                var s=new StorySave{stage=2,rootFate=1,solvathMapVersion=SolvathTravelVersion,position=ApexDockWatch,
                    meridian=new MeridianChronicle{iron=null,rootwarden=true,threadwidow=true,nightweft=true,endingSeen=true,veridiaUnlocked=true,brassRoute=route,brassEvidence=3,veridiaApexFlags=15,veridiaApexOutcome=route-3},
                    encounterFates=new EncounterFateChronicle{encounters=new int[FateRusk]}};
                s.encounterFates.encounters[FateRootwarden]=s.encounterFates.encounters[FateThreadwidow]=FateTethered;
                PlayerPrefs.SetString(StoryKey(0),JsonUtility.ToJson(s));
                StartWorld(true);
                Check(!IronOpen&&iron.step==0&&iron.ending==0&&!ironCast.gameObject.activeSelf,"before Iven");
                OpenApexDialogue(ApexTalk.Watch);ConfirmApexDispatch();
                Check(IronOpen&&ironCast.gameObject.activeInHierarchy&&TryStoryWaypoint(walker.position,out var wp),"dispatch");
                Visit(IronScholar,"Mira");AcceptIronQuest();
                Check(iron.step==IronStage.Riveter,"start");
                Visit(UpperApexWorld(332.2f,124.8f),"Nia");Visit(LostLamp,"lamp");Visit(UpperApexWorld(332.2f,124.8f),"Nia");
                Visit(ReliefWheel,"wheel");Visit(UpperApexWorld(282.7f,130.8f),"Iri");
                Visit(OldTablet,"tablet");
                Check(iron.tablet&&iron.nia==3&&iron.iri==3,"tasks");
                Fight();
                hp=1;blink=0;ApplyWalkerHarm(ironFoe,999,false);
                Check(iron.rank==1&&ironFoe==null,"promotion");
                Fight();HitAdversary(ironFoe,AeloriaEcho.Magic.Ember,999);
                Check(iron.step==IronStage.Rematch&&!EncounterFateCleared(FateRusk),"retreat");
                ReturnTitle();StartWorld(true);
                Check(iron.step==IronStage.Rematch&&iron.rank==1,"reload");
                Fight();
                HitAdversary(ironFoe,AeloriaEcho.Magic.Ember,100);
                Check(Mathf.Abs(ironFoe.max-ironFoe.health-55)<.01f,"resist");
                HitAdversary(ironFoe,AeloriaEcho.Magic.Frost,999);Fate(FateRusk);
                Fight();HitAdversary(ironFoe,AeloriaEcho.Magic.Root,9999);
                Check(ironOverdrive&&ironFoe.health==ironFoe.max*.5f,"phase");
                for(int j=0;j<50;j++)TickIronDuel(.05f);
                HitAdversary(ironFoe,AeloriaEcho.Magic.Root,9999);Fate(FateThorne);
                Visit(IronHeart,"Iron-Spire");
                ironPreview=(IronEnding)outcome;DecideIron(ironPreview);
                ReturnTitle();StartWorld(true);
                Check(iron.ending==(IronEnding)outcome&&ironViews[outcome].gameObject.activeInHierarchy&&iron.tablet,"ending save");
                Check(!TryStoryWaypoint(walker.position,out var end),"no stale pointer");
                for(int f=0;f<3;f++){
                    PracticeAnvil(f);
                    Check(meridianArena==4&&form==f,"replay");
                    designerGod=true;
                    for(int k=0;k<560;k++){
                        TickIronDuel(.045f);
                        if(k==275&&f==2)HitAdversary(ironFoe,AeloriaEcho.Magic.Ember,600);
                    }
                    designerGod=false;
                    Check(ironPattern>=3,"combo");
                    FinishBossPractice("");
                    Check(meridianArena==3&&!InBossPractice&&ironFoe==null,"exit");
                }
                if(route==4&&outcome==1){
                    StartBossPractice("rootwarden");
                    SetWalker(RootwardenFloor+new Vector3(0,.14f,-7));
                    TickArcOneRootwarden(.04f);
                    Check(wardBoss!=null,"Rootwarden practice");
                    FinishBossPractice("");
                    StartBossPractice("threadwidow");
                    StartArcOneSpiderFight();
                    Check(arcOneSpider!=null&&!arcOneSpider.down,"Threadwidow practice");
                    FinishBossPractice("");
                }
                Debug.Log("IRON ROUTE "+route+" "+IronObjective());
            }
        }
    }
 }
}
#endif
