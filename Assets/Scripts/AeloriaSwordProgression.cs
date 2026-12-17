using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int SwordLoadoutSize=4, SwordStartingPoints=4, ContactsPerSwordPoint=7;
    const int SwordSkillCount=AeloriaSwordSkills.PathCount*AeloriaSwordSkills.SkillsPerPath;
    static readonly Key[] swordSkillHotkeys={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4};

    [Serializable] sealed class SwordSkillChronicle {
        public bool[] learned=new bool[SwordSkillCount];
        public int[] slots={-1,-1,-1,-1};
        public int contacts;
    }

    SwordSkillChronicle swordSkills=new();

    int SwordPointsEarned=>Mathf.Min(SwordSkillCount,SwordStartingPoints+
        swordSkills.contacts/ContactsPerSwordPoint+(stage>=2?2:0)+(echo.IsResolved?2:0)+
        (arcOne.rootwarden?3:0)+(arcOne.threadwidow?3:0));
    int SwordSkillPoints {
        get {
            int used=0;
            foreach(bool known in swordSkills.learned)if(known)used++;
            return Mathf.Max(0,SwordPointsEarned-used);
        }
    }

    static bool ValidSwordSkill(int id)=>id>=0&&id<SwordSkillCount;
    bool SwordSkillUnlocked(int id)=>ValidSwordSkill(id)&&swordSkills.learned[id];
    bool SwordSkillCanUnlock(int id){
        if(!ValidSwordSkill(id)||SwordSkillUnlocked(id)||SwordSkillPoints<1)return false;
        int requirement=AeloriaSwordSkills.All[id].Prerequisite;
        return requirement==-1||SwordSkillUnlocked(requirement);
    }
    bool LearnSwordSkill(int id){
        if(!SwordSkillCanUnlock(id))return false;
        swordSkills.learned[id]=true;
        return true;
    }
    int SwordSkillsInSlot(int slot)=>slot>=0&&slot<SwordLoadoutSize?swordSkills.slots[slot]:-1;
    bool EquipSwordSkill(int slot,int id){
        if(slot<0||slot>=SwordLoadoutSize||(id!=-1&&!SwordSkillUnlocked(id)))return false;
        if(id!=-1)for(int i=0;i<SwordLoadoutSize;i++)if(swordSkills.slots[i]==id)swordSkills.slots[i]=-1;
        swordSkills.slots[slot]=id;
        return true;
    }

    void LoadSwordSkills(SwordSkillChronicle saved){
        ResetSwordSkillCombat();
        swordSkills=new SwordSkillChronicle();
        if(saved==null)return;
        swordSkills.contacts=Mathf.Clamp(saved.contacts,0,SwordSkillCount*ContactsPerSwordPoint);
        if(saved.learned!=null)Array.Copy(saved.learned,swordSkills.learned,Math.Min(saved.learned.Length,SwordSkillCount));
        // Clear invalid descendants in old or truncated saves, even when a path is not sorted topologically.
        for(int pass=0;pass<SwordSkillCount;pass++){
            bool changed=false;
            for(int id=0;id<SwordSkillCount;id++){
                if(!SwordSkillUnlocked(id))continue;
                int parent=AeloriaSwordSkills.All[id].Prerequisite;
                if(parent==-1||SwordSkillUnlocked(parent))continue;
                swordSkills.learned[id]=false;changed=true;
            }
            if(!changed)break;
        }
        if(saved.slots==null)return;
        for(int slot=0;slot<Math.Min(saved.slots.Length,SwordLoadoutSize);slot++){
            int id=saved.slots[slot];
            if(SwordSkillUnlocked(id)&&Array.IndexOf(swordSkills.slots,id)<0)swordSkills.slots[slot]=id;
        }
    }

    void AwardSwordMasteryContact(){
        if(!sessionStarted||InBossPractice||swordSkills.contacts>=SwordSkillCount*ContactsPerSwordPoint)return;
        int before=SwordPointsEarned;
        swordSkills.contacts++;
        if(SwordPointsEarned>before)StoryNote("+1 Sword Mastery point. Open Sword Skills from the pause menu.");
    }

    static bool SwordSkillModifier(Keyboard keys)=>keys!=null&&(keys.leftAltKey.isPressed||keys.rightAltKey.isPressed);
    bool SwordSkillChordConsumes(Keyboard keys,int value)=>screen==Screen.Play&&value>=(int)Key.Digit1&&value<=(int)Key.Digit4&&SwordSkillModifier(keys);
    bool HandleSwordSkillInput(Keyboard keys,bool available){
        if(!SwordSkillModifier(keys))return false;
        for(int slot=0;slot<SwordLoadoutSize;slot++){
            if(!keys[swordSkillHotkeys[slot]].wasPressedThisFrame)continue;
            int id=SwordSkillsInSlot(slot);
            if(available&&SwordSkillUnlocked(id)){
                if(gear.weapon==RookStaff||gear.weapon==ArchiveStaff)StoryNote("Equip a sword to use sword skills.");
                else TryActivateSwordSkill(slot,id);
            }
            return true;
        }
        return false;
    }
 }
}