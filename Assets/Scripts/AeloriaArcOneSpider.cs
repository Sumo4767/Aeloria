using System;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float ArcOneSpiderMax=184f;
        const string ArcOneSpiderName="The Threadwidow";
        enum ThreadwidowAttack { None, TwinNeedle, Shear, CastWeb, SkitterLunge, SpindleFan, Loomfall }
        Transform arcOneSpiderArena, arcOneSpiderBook;
        Vector3 arcOneSpiderFloor, arcOneSpiderAim, arcOneSpiderWebAt, arcOneSpiderWebVelocity, arcOneSpiderLootAt, arcOneSpiderLootFrom, arcOneSpiderBladeContact;
        Adversary arcOneSpider;
        ThreadwidowArt arcOneSpiderArt;
        ThreadwidowAttack arcOneSpiderMove;
        bool arcOneSpiderFighting, arcOneSpiderDefeated, arcOneSpiderClaimed;
        float arcOneSpiderWind, arcOneSpiderWindMax, arcOneSpiderLand, arcOneSpiderFall, arcOneSpiderWebLeft, arcOneSpiderAge, arcOneSpiderLootFall;
        int arcOneSpiderAttacks;
        LineRenderer arcOneSpiderThreat, arcOneSpiderWeb;
        Action ArcOneSpiderClaimReward, ArcOneSpiderDefeatNotice;
        bool ArcOneSpiderDefeated=>arcOneSpiderDefeated;
        bool ArcOneSpiderClaimed=>arcOneSpiderClaimed;
        float ArcOneSpiderCameraLift=>arcOneSpiderFighting&&!arcOneSpiderDefeated?.52f:0;

        Vector3 SpiderFloorAt(float x,float z,float height=0)=>arcOneSpiderFloor+new Vector3(x,height,z);
        bool InArcOneSpiderChamber(Vector3 p)
        {
            var d=p-arcOneSpiderFloor;
            return arcOneSpiderArena&&Mathf.Abs(d.x)<19.7f&&d.y>-1.2f&&d.y<9.5f&&d.z>=-18f&&d.z<=20.5f;
        }

        void BuildArcOneSpiderArena(Vector3 groundCenter)
        {
            if(arcOneSpiderArena)return;
            arcOneSpiderFloor=groundCenter;
            arcOneSpiderArena=SolObject("Underkeep / level one / Threadwidow nave").transform;
            BuildArcOneSpiderMasonry();
            RestoreArcOneSpiderLootAtAltar();
            arcOneSpiderThreat=SpiderSilkLine("Visible silk strain",.018f,15,new Color(.72f,.65f,.84f,.83f));
            arcOneSpiderWeb=SpiderSilkLine("Flying spindle",.052f,7,new Color(.84f,.76f,1,.96f));
            BuildArcOneSpiderAttackSilk();
            RefreshArcOneSpiderBook();
        }

        void ResetArcOneSpider(bool defeated,bool claimed)
        {
            arcOneSpiderDefeated=defeated||claimed;arcOneSpiderClaimed=claimed;
            if(arcOneSpider?.root){arcOneSpider.root.gameObject.SetActive(false);Destroy(arcOneSpider.root.gameObject);}
            if(widow==arcOneSpider)widow=null;
            arcOneSpider=null;arcOneSpiderArt=null;arcOneSpiderFighting=false;
            arcOneSpiderFall=0;
            RestoreArcOneSpiderLootAtAltar();
            ClearArcOneSpiderAttack();
            RefreshArcOneSpiderBook();
        }

        void ClearArcOneSpiderAttack()
        {
            arcOneSpiderMove=ThreadwidowAttack.None;arcOneSpiderWind=arcOneSpiderWindMax=arcOneSpiderWebLeft=arcOneSpiderLand=0;
            ClearArcOneSpiderTell();
            if(arcOneSpiderWeb)arcOneSpiderWeb.enabled=false;
            ResetArcOneSpiderMotion();
        }

        void StartArcOneSpiderFight()
        {
            if(arcOneSpiderDefeated||arcOneSpiderFighting)return;
            if(arcOneSpider==null||!arcOneSpider.root)
            {
                var root=EchoArtPivot(arcOneSpiderArena,ArcOneSpiderName+" / attackable at planted legs",Vector3.zero);
                arcOneSpider=new Adversary{root=root,type=Thread,health=ArcOneSpiderMax,max=ArcOneSpiderMax};
                arcOneSpiderArt=BuildArcOneSpiderArt(root);
                arcOneSpider.rig=arcOneSpiderArt.root;
            }
            arcOneSpider.root.gameObject.SetActive(true);
            arcOneSpider.root.SetPositionAndRotation(SpiderFloorAt(0,6.75f,.035f),Quaternion.Euler(0,180,0));
            arcOneSpider.health=ArcOneSpiderMax;arcOneSpider.down=false;
            arcOneSpider.hit=arcOneSpider.tetherChillLeft=arcOneSpider.tetherRootLeft=arcOneSpider.tetherChillGap=arcOneSpider.tetherRootGap=0;
            arcOneSpider.guardStagger=0;arcOneSpider.recover=.80f;
            arcOneSpiderFighting=true;arcOneSpiderAge=arcOneSpiderFall=0;arcOneSpiderAttacks=0;widow=arcOneSpider;
            ClearArcOneSpiderAttack();ResetArcOneSpiderTactics();PoseArcOneSpider(0,0,0,0);
            StoryNote("The Threadwidow wakes. Watch the forelegs. Strike where they touch stone.");
        }

        void TickArcOneSpider(float dt)
        {
            if(!arcOneSpiderArena||screen!=Screen.Play||!walker||dt<=0)return;
            var p=walker.position;var q=p-arcOneSpiderFloor;
            bool inside=InArcOneSpiderChamber(p)&&q.z>=-13.8f;
            if(arcOneSpiderDefeated)
            {
                if(arcOneSpider?.root&&arcOneSpiderArt!=null)
                {
                    arcOneSpiderFall=Mathf.Min(1f,arcOneSpiderFall+dt*.92f);
                    PoseArcOneSpider(0,0,0,arcOneSpiderFall);
                    if(arcOneSpiderFall>=1){arcOneSpider.root.gameObject.SetActive(false);Destroy(arcOneSpider.root.gameObject);arcOneSpider=null;arcOneSpiderArt=null;}
                }
                if(arcOneSpiderBook&&arcOneSpiderBook.gameObject.activeSelf)
                {
                    arcOneSpiderLootFall=Mathf.Max(0,arcOneSpiderLootFall-dt);
                    float t=1f-arcOneSpiderLootFall/.62f;
                    arcOneSpiderBook.position=Vector3.Lerp(arcOneSpiderLootFrom,arcOneSpiderLootAt,t*t);
                    arcOneSpiderBook.localRotation=Quaternion.Euler(55f*Mathf.Sin(t*Mathf.PI),Time.time*16f+t*38f,14f);
                }
                return;
            }
            if(!inside)
            {
                if(arcOneSpiderFighting){arcOneSpiderFighting=false;if(widow==arcOneSpider)widow=null;
                    if(arcOneSpider?.root)arcOneSpider.root.gameObject.SetActive(false);
                    ClearArcOneSpiderAttack();}
                return;
            }
            StartArcOneSpiderFight();
            var foe=arcOneSpider;if(foe==null||!foe.root)return;
            arcOneSpiderAge+=dt;foe.hit=Mathf.Max(0,foe.hit-dt);
            TickTetherStatuses(foe,dt);
            foe.recover=Mathf.Max(0,foe.recover-dt);
            arcOneSpiderLand=Mathf.Max(0,arcOneSpiderLand-dt);
            MeasureArcOneSpiderSpacing(p,dt);
            TickArcOneSpiderWeb(dt);
            if(!foe.root||!InArcOneSpiderChamber(walker.position)||widow!=foe)return; // player may have fallen
            if(foe.guardStagger>0)
            {
                foe.guardStagger=Mathf.Max(0,foe.guardStagger-dt);
                arcOneSpiderMove=ThreadwidowAttack.None;arcOneSpiderWind=0;
                arcOneSpiderActive=arcOneSpiderHop=0;
                ClearArcOneSpiderTell();
                PoseArcOneSpider(0,0,0,Mathf.Sin(foe.guardStagger*4.15f)*.32f);return;
            }
            Vector3 to=p-foe.root.position;to.y=0;
            float d=to.magnitude;
            if(arcOneSpiderWind>0)
            {
                arcOneSpiderWind=Mathf.Max(0,arcOneSpiderWind-dt);
                float ready=1f-arcOneSpiderWind/arcOneSpiderWindMax;
                if(ArcOneSpiderUsesSilk(arcOneSpiderMove))DrawArcOneSpiderStrain(ready);
                PoseArcOneSpider(0,ready,0,0);
                if(arcOneSpiderWind<=0)ReleaseArcOneSpiderAttack();
                return;
            }
            if(arcOneSpiderActive>0){TickArcOneSpiderTravelStrike(dt);return;}
            if(d>.04f)
                foe.root.rotation=Quaternion.Slerp(foe.root.rotation,Quaternion.LookRotation(to),1-Mathf.Exp(-dt*5.8f));
            if(foe.recover<=0&&d>=.05f&&d<=17.4f&&!ArcOneSpiderSilkInFlight)
            {
                // A far-off player sometimes gets a short approach first rather than
                // being subjected to a metronome of ranged volleys.
                if(d<=10.3f||SpiderRandom(0,1)>.31f)
                {
                    var move=ChooseArcOneSpiderAttack(d);
                    if(move!=ThreadwidowAttack.None){StartArcOneSpiderAttack(move);return;}
                }
                foe.recover=SpiderRandom(.26f,.47f);
            }
            float gait=TickArcOneSpiderSpacing(to,d,dt);
            PoseArcOneSpider(gait,0,arcOneSpiderLand/.28f,0);
        }

        void StartArcOneSpiderAttack(ThreadwidowAttack move)
        {
            if(arcOneSpider==null||!arcOneSpider.root)return;
            arcOneSpiderAttacks++;arcOneSpiderMove=move;
            arcOneSpiderPrevious=arcOneSpiderLast;arcOneSpiderLast=move;
            arcOneSpiderAim=walker.position+Vector3.up*.86f;
            Vector3 facing=arcOneSpiderAim-arcOneSpider.root.position;facing.y=0;
            if(facing.sqrMagnitude>.015f)arcOneSpider.root.rotation=Quaternion.LookRotation(facing);
            arcOneSpiderPaceLeft=0;
            arcOneSpiderWind=arcOneSpiderWindMax=ArcOneSpiderWindTime(move);
            PoseArcOneSpider(0,.03f,0,0);
        }

        void ReleaseArcOneSpiderAttack()
        {
            if(arcOneSpider==null||!arcOneSpider.root)return;
            var foe=arcOneSpider;
            var move=arcOneSpiderMove;
            ClearArcOneSpiderTell();
            if(move is ThreadwidowAttack.SkitterLunge or ThreadwidowAttack.Loomfall)
            {
                BeginArcOneSpiderTravelStrike(move);return;
            }
            arcOneSpiderLand=.28f;
            foe.recover=ArcOneSpiderRecovery(move);
            if(ArcOneSpiderUsesSilk(move))
            {
                LaunchArcOneSpiderSilk(move==ThreadwidowAttack.SpindleFan);return;
            }
            bool needle=move==ThreadwidowAttack.TwinNeedle;
            BossBurst(foe.root.position,needle?5.7f:6.15f,BossInk.Silk,needle?.83f:1.03f,needle?23:31,foe.root.forward,needle?45.57f:98.63f);
            var to=walker.position-foe.root.position;
            if(Mathf.Abs(to.y)>1.55f)return;
            to.y=0;float distance=to.magnitude;
            if(distance<.07f)return;
            var dot=Vector3.Dot(to/distance,foe.root.forward);
            bool lands=move==ThreadwidowAttack.TwinNeedle?distance<=5.7f&&dot>.70f:distance<=6.15f&&dot>-.15f;
            if(lands&&TetherWorldClear(foe.root.position+Vector3.up*.95f,walker.position+Vector3.up*.95f))
                HurtWalker(foe,move==ThreadwidowAttack.TwinNeedle?24:20);
        }

        void DrawArcOneSpiderStrain(float ready)
        {
            if(!arcOneSpiderThreat)return;
            var from=arcOneSpiderArt?.silkMouth?arcOneSpiderArt.silkMouth.position:arcOneSpider.root.position+Vector3.up*2.7f;
            var target=arcOneSpiderAim;
            DrawArcOneSpiderFanThreads(from,ready);
            arcOneSpiderThreat.enabled=ready>.14f;
            arcOneSpiderThreat.widthMultiplier=Mathf.Lerp(.012f,.055f,ready);
            for(int i=0;i<arcOneSpiderThreat.positionCount;i++)
            {
                float t=i/(arcOneSpiderThreat.positionCount-1f);
                var wiggle=(arcOneSpider.root.right*Mathf.Sin(t*19f+arcOneSpiderAge*13f)+Vector3.up)*Mathf.Sin(t*Mathf.PI)*.25f*(1-ready);
                arcOneSpiderThreat.SetPosition(i,Vector3.Lerp(from,target,t)+wiggle);
            }
        }

        void TickArcOneSpiderWeb(float dt)
        {
            if(!ArcOneSpiderSilkInFlight)return;
            StepArcOneSpiderSilk(dt,ref arcOneSpiderWebAt,arcOneSpiderWebVelocity,ref arcOneSpiderWebLeft,arcOneSpiderWeb);
            for(int i=0;i<2;i++)
                StepArcOneSpiderSilk(dt,ref arcOneSpiderFlankAt[i],arcOneSpiderFlankVel[i],ref arcOneSpiderFlankLeft[i],arcOneSpiderFlankWeb[i]);
        }

        bool TryHitArcOneSpider(Adversary foe,AeloriaEcho.Magic magic,float strength)
        {
            if(foe==null||foe!=arcOneSpider)return false;
            if(foe.down||!arcOneSpiderFighting||arcOneSpiderDefeated||!InArcOneSpiderChamber(walker.position))return true;
            foe.health=Mathf.Max(0,foe.health-strength);foe.hit=.23f;
            if(magic==AeloriaEcho.Magic.Unmarked&&strength>0&&foe.root)
                BossBlood(foe.root.position+Vector3.up*2.15f,foe.root.position-walker.position,true,foe.health<=0);
            if(foe.health>0)return true;
            foe.down=true;arcOneSpiderDefeated=true;arcOneSpiderFighting=false;arcOneSpiderFall=0;
            if(widow==foe)widow=null;
            var ground=foe.root.position+foe.root.forward*1.19f;
            arcOneSpiderLootAt=new Vector3(ground.x,arcOneSpiderFloor.y+.32f,ground.z);
            arcOneSpiderLootFrom=arcOneSpiderArt.silkMouth.position;
            arcOneSpiderLootFall=.62f;
            if(arcOneSpiderBook)arcOneSpiderBook.position=arcOneSpiderLootFrom;
            ClearArcOneSpiderAttack();RefreshArcOneSpiderBook();
            StoryNote("The Threadwidow falls silent. The Nightweft Grimoire drops from its silk.");
            QueueEncounterFate(FateThreadwidow);
            ArcOneSpiderDefeatNotice?.Invoke();
            return true;
        }

        bool TryArcOneSpiderBlade(Adversary foe,out float nearest)
        {
            nearest=float.PositiveInfinity;
            if(foe==null||foe!=arcOneSpider||arcOneSpiderArt==null||!arcOneSpiderFighting||foe.down||!foe.root)return false;
            float reach=BladeReach();
            float low=BladeAngleLow(),high=BladeAngleHigh();
            var from=walker.position+Vector3.up*1.05f;
            for(int i=0;i<arcOneSpiderArt.feet.Length;i++)
            {
                Vector3 target=arcOneSpiderArt.root.TransformPoint(arcOneSpiderArt.feet[i]+Vector3.up*.31f);
                Vector3 to=target-from;float height=Mathf.Abs(to.y);to.y=0;
                float distance=to.magnitude;
                if(distance<.04f||distance>reach||distance>=nearest||height>1.16f)continue;
                float angle=Vector3.SignedAngle(bladeFacing*Vector3.forward,to,Vector3.up);
                if(angle>=low&&angle<=high&&TetherWorldClear(from,target)){nearest=distance;arcOneSpiderBladeContact=target;}
            }
            return nearest<float.PositiveInfinity;
        }

        // An unclaimed drop is recovered to the fixed nave altar after reloading.
        // This avoids saving transient rig/fight positions and leaves the reward reachable.
        void RestoreArcOneSpiderLootAtAltar()
        {
            arcOneSpiderLootFrom=arcOneSpiderLootAt=SpiderFloorAt(0,13.8f,.94f);
            arcOneSpiderLootFall=0;
            if(arcOneSpiderBook)arcOneSpiderBook.position=arcOneSpiderLootAt;
        }

        void RefreshArcOneSpiderBook()
        {
            if(arcOneSpiderBook)arcOneSpiderBook.gameObject.SetActive(arcOneSpiderDefeated&&!arcOneSpiderClaimed);
        }

        bool TryArcOneSpiderContext(Vector3 p,bool interact)
        {
            if(!arcOneSpiderDefeated||arcOneSpiderClaimed||!arcOneSpiderBook||!InArcOneSpiderChamber(p)||
                arcOneSpiderLootFall>0||FlatDistance(p,arcOneSpiderLootAt)>2.55f)return false;
            nearbyText=InteractHint("Read the Nightweft Grimoire");
            if(!interact)return true;
            if(ArcOneSpiderClaimReward==null){StoryNote("The Nightweft Grimoire is wrapped in old silk.");return true;}
            arcOneSpiderClaimed=true;RefreshArcOneSpiderBook();
            ArcOneSpiderClaimReward.Invoke();
            return true;
        }

        void DrawArcOneSpiderHud()
        {
            if(!arcOneSpiderFighting||arcOneSpiderDefeated||arcOneSpider==null||!arcOneSpider.root)return;
            float x=(aelW-460f)*.5f,y=aelH-90f;
            AelFrame(x,y,460,46,aelPlate);
            AelLabel(x+17,y+3,408,22,"THE THREADWIDOW  /  UNDERKEEP I",16,aelBone,true);
            AelFill(x+18,y+30,424,5,aelBorder);
            AelFill(x+18,y+30,424*Mathf.Clamp01(arcOneSpider.health/arcOneSpider.max),5,new Color(.66f,.25f,.38f));
        }
    }
}