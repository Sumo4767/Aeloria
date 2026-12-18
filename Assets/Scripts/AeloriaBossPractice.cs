using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    int bossPractice;
    Vector3 practiceReturn;
    float practiceHp,practiceMana,practiceYaw,practicePitch,practiceGuard,practiceGuardDelay,practiceGuardBreak;
    int practiceMagic,practiceSchool;
    bool practiceGod;
    float[] practiceCooldowns;
    bool InBossPractice=>bossPractice!=0;

    string StartBossPractice(string name){
        int choice=DesignerEquals(name,"rootwarden")?1:DesignerEquals(name,"threadwidow")?2:0;
        if(meridianArena==4)return "Leave the Anvil before starting another practice.";
        if(choice==0)return "Usage: practice rootwarden | practice threadwidow";
        if(HorseMounted)return "Dismount Bracken before using the practice chamber.";
        if(choice==1&&!arcOne.rootwarden)return "The Rootwarden practice unlocks after your first victory.";
        if(choice==2&&(!arcOne.threadwidow||!arcOne.nightweft))return "Defeat the Threadwidow and claim its grimoire first.";
        RememberPractice();
        bossPractice=choice;
        CloseDesigner();
        SetStoryScreen(Screen.Play);
        EnterMeridian(choice==1?RootwardenDoor:UnderkeepDoor,0);
        if(choice==1)ResetArcOneRootwarden(false);
        else ResetArcOneSpider(false,true);
        hp=MaxHealth;energy=100;designerGod=false;
        ResetDefense(true);Array.Clear(schoolCooldown,0,schoolCooldown.Length);
        StoryNote("Practice only. No rewards or saving. Press the interact key at the entrance to leave.");
        return "";
    }
    void RememberPractice(){
        practiceReturn=walker.position;practiceHp=hp;practiceMana=energy;practiceYaw=yaw;practicePitch=pitch;
        practiceGuard=guardValue;practiceGuardDelay=guardRegenDelay;practiceGuardBreak=guardBrokenLeft;
        practiceMagic=chosenMagic;practiceSchool=schoolSpell;practiceGod=designerGod;
        practiceCooldowns=(float[])schoolCooldown.Clone();
    }
    void PracticeAnvil(int form){
        RememberPractice();bossPractice=3+form;
        hp=MaxHealth;energy=100;designerGod=false;
        ResetDefense(true);Array.Clear(schoolCooldown,0,schoolCooldown.Length);
        BeginIronDuel();
    }
    bool TryExitBossPractice(Vector3 p,bool pressed){
        if(!InBossPractice)return false;
        var door=bossPractice==1?RootwardenDoor:UnderkeepDoor;
        if(!NearMeridian(p,door,2.65f))return false;
        nearbyText=InteractHint("Leave boss practice");
        if(pressed)FinishBossPractice("Practice ended. Your chronicle is unchanged.");
        return true;
    }
    void FinishBossPractice(string message){
        if(!InBossPractice)return;
        int choice=bossPractice;bossPractice=0;
        if(choice==1)ResetArcOneRootwarden(arcOne.rootwarden);
        else if(choice==2)ResetArcOneSpider(arcOne.threadwidow,arcOne.nightweft);
        else StopIronDuel();
        SetStoryScreen(Screen.Play);
        EnterMeridian(practiceReturn,practiceYaw);
        hp=practiceHp;energy=practiceMana;yaw=practiceYaw;pitch=practicePitch;
        guardValue=practiceGuard;guardRegenDelay=practiceGuardDelay;guardBrokenLeft=practiceGuardBreak;
        chosenMagic=practiceMagic;schoolSpell=practiceSchool;designerGod=practiceGod;
        if(practiceCooldowns!=null){Array.Copy(practiceCooldowns,schoolCooldown,schoolCooldown.Length);practiceCooldowns=null;}
        UpdateStoryCamera(true);
        if(!string.IsNullOrEmpty(message))StoryNote(message);
    }
 }
}
