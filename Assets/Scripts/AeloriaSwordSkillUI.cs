using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int SwordTreeNodes=20, SwordTreePaths=4, SwordLoadoutSlots=4;
    const float SwordTreeNodeW=223, SwordTreeNodeH=29, SwordTreeStepX=243, SwordTreeStepY=37;
    static readonly Color swordTreeLearned=new(.61f,.82f,.66f), swordTreeEquipped=new(.45f,.80f,.93f);
    static readonly Color swordTreeLine=new(.20f,.24f,.28f), swordTreeCard=new(.069f,.064f,.092f,.98f);
    int swordTreePath,swordTreeNode,swordTreeSlot;
    string swordTreeNote="";

    int SwordTreeSkill=>swordTreePath*SwordTreeNodes+swordTreeNode;
    void OpenSwordSkillTree(){
        if(!sessionStarted||screen!=Screen.Pause)return;
        swordTreeNote="";
        SetStoryScreen(Screen.SwordSkills);
    }
    void CloseSwordSkillTree()=>SetStoryScreen(Screen.Pause);

    static int SwordTreeTier(int node)=>node==0?0:node==SwordTreeNodes-1?7:1+(node-1)/3;
    static int SwordTreeLane(int node)=>node==0||node==SwordTreeNodes-1?1:(node-1)%3;
    static int SwordTreeNodeAt(int tier,int lane)=>tier==0?0:tier==7?SwordTreeNodes-1:1+(tier-1)*3+Mathf.Clamp(lane,0,2);

    void SelectSwordTreePath(int path){
        if(swordTreePath==path)return;
        swordTreePath=path;swordTreeNode=0;swordTreeNote="";
    }
    void SelectSwordTreeNode(int node){
        if(swordTreeNode==node)return;
        swordTreeNode=node;swordTreeNote="";
    }
    void SelectSwordTreeSlot(int slot){
        if(swordTreeSlot==slot)return;
        swordTreeSlot=slot;swordTreeNote="";
    }
    bool TickSwordSkillTree(Keyboard keys){
        if(screen!=Screen.SwordSkills){
            if(screen!=Screen.Pause||keys?.kKey.wasPressedThisFrame!=true||BoundDown(Binding.Save,keys))return false;
            OpenSwordSkillTree();
            return screen==Screen.SwordSkills;
        }
        if(escapePressed){CloseSwordSkillTree();return true;}
        if(keys==null)return true;
        if(keys.digit1Key.wasPressedThisFrame)SelectSwordTreePath(0);
        else if(keys.digit2Key.wasPressedThisFrame)SelectSwordTreePath(1);
        else if(keys.digit3Key.wasPressedThisFrame)SelectSwordTreePath(2);
        else if(keys.digit4Key.wasPressedThisFrame)SelectSwordTreePath(3);
        if(keys.tabKey.wasPressedThisFrame){
            int direction=keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed?-1:1;
            SelectSwordTreeSlot((swordTreeSlot+direction+SwordLoadoutSlots)%SwordLoadoutSlots);
        }
        int horizontal=(keys.rightArrowKey.wasPressedThisFrame?1:0)-(keys.leftArrowKey.wasPressedThisFrame?1:0);
        int vertical=(keys.downArrowKey.wasPressedThisFrame?1:0)-(keys.upArrowKey.wasPressedThisFrame?1:0);
        if(horizontal!=0||vertical!=0){
            int tier=Mathf.Clamp(SwordTreeTier(swordTreeNode)+vertical,0,7);
            int lane=SwordTreeLane(swordTreeNode)+horizontal;
            SelectSwordTreeNode(SwordTreeNodeAt(tier,lane));
        }
        if(keys.deleteKey.wasPressedThisFrame)ClearSwordTreeSlot();
        else if(keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame)ConfirmSwordTreeSkill();
        return true;
    }
    int SwordTreeEquippedSlot(int skill){
        for(int i=0;i<SwordLoadoutSlots;i++)if(SwordSkillsInSlot(i)==skill)return i;
        return -1;
    }
    void ConfirmSwordTreeSkill(){
        int id=SwordTreeSkill;
        string name=AeloriaSwordSkills.All[id].Name;
        if(!SwordSkillUnlocked(id)){
            swordTreeNote=LearnSwordSkill(id)?"Learned "+name+".":SwordTreeLockMessage(id);
            return;
        }
        if(SwordSkillsInSlot(swordTreeSlot)==id){
            swordTreeNote=name+" is already in slot "+(swordTreeSlot+1)+".";
            return;
        }
        swordTreeNote=EquipSwordSkill(swordTreeSlot,id)?
            name+" is equipped in slot "+(swordTreeSlot+1)+".":"Could not equip "+name+".";
    }
    string SwordTreeLockMessage(int id){
        var skill=AeloriaSwordSkills.All[id];
        if(skill.Prerequisite>=0&&!SwordSkillUnlocked(skill.Prerequisite))
            return "Learn "+AeloriaSwordSkills.All[skill.Prerequisite].Name+" first.";
        return "You do not have enough sword skill points.";
    }
    void ClearSwordTreeSlot(){
        if(SwordSkillsInSlot(swordTreeSlot)<0){swordTreeNote="That slot is already empty.";return;}
        swordTreeNote=EquipSwordSkill(swordTreeSlot,-1)?"Cleared slot "+(swordTreeSlot+1)+".":"Could not clear this slot.";
    }

    static Vector2 SwordTreePosition(float x,float y,int node)=>new(
        x+SwordTreeLane(node)*SwordTreeStepX,y+SwordTreeTier(node)*SwordTreeStepY);
    void DrawSwordSkillTree(){
        GothicDialog(1148,650,out float x,out float y);
        float l=x+25;
        AelLabel(l,y+14,670,22,"AELORIA   /   SWORD MASTERY   /   CHRONICLE "+(selectedSlot+1),13,aelGold,true);
        AelLabel(l,y+35,665,56,"Sword skills",38,aelBone,true);
        AelLabel(x+690,y+38,273,45,SwordSkillPoints+" sword skill point"+(SwordSkillPoints==1?"":"s"),
            18,aelGold,true,TextAnchor.MiddleRight);
        if(GothicAction(x+984,y+43,139,36,"Back  [Esc]")){CloseSwordSkillTree();return;}
        for(int p=0;p<SwordTreePaths;p++){
            if(GothicAction(l+p*277,y+103,267,36,AeloriaSwordSkills.Paths[p]+"  ["+(p+1)+"]",swordTreePath==p))
                SelectSwordTreePath(p);
            if(GothicPaint)GothicDiamond(l+p*277+252,y+121,5,gothicPaths[p],swordTreePath==p);
        }
        GothicDivider(l,y+150,1098,gothicPaths[swordTreePath]);
        DrawSwordTreeNodes(l+3,y+163);
        DrawSwordTreeDetails(x+761,y+163);

        GothicDivider(l,y+469,1098,gothicSteel);
        AelLabel(l,y+478,590,28,"Equipped sword skills   /   Four slots across all paths",17,aelBone,true);
        if(GothicAction(x+972,y+477,151,27,"Clear slot  [Del]",false,SwordSkillsInSlot(swordTreeSlot)>=0))
            ClearSwordTreeSlot();
        for(int i=0;i<SwordLoadoutSlots;i++){
            float px=l+i*277;
            int id=SwordSkillsInSlot(i);
            GothicCard(px,y+512,267,64,i==swordTreeSlot);
            AelLabel(px+10,y+515,239,23,"SLOT "+(i+1)+"   /   "+BoundName(SwordSkillBinding(i)),
                12,i==swordTreeSlot?aelGold:aelDull,true);
            string name=id>=0?AeloriaSwordSkills.All[id].Name:"Empty";
            if(GothicAction(px+7,y+538,253,29,name,i==swordTreeSlot))SelectSwordTreeSlot(i);
        }
        GothicDivider(l,y+590,1098,gothicSteel);
        AelLabel(l,y+594,1098,26,"Arrows  Browse skills     1–4  Switch path     Tab  Select slot     Enter  Learn / equip     Delete  Clear slot",
            14,aelDull);
        if(!string.IsNullOrEmpty(swordTreeNote))
            AelLabel(l,y+620,1095,23,swordTreeNote,14,aelGold,true);
    }
    void DrawSwordTreeNodes(float x,float y){
        int first=swordTreePath*SwordTreeNodes;
        for(int local=1;local<SwordTreeNodes;local++){
            int child=first+local;
            int parent=AeloriaSwordSkills.All[child].Prerequisite;
            if(parent<first||parent>=first+SwordTreeNodes)continue;
            Vector2 p=SwordTreePosition(x,y,parent-first), c=SwordTreePosition(x,y,local);
            float px=p.x+SwordTreeNodeW*.5f,cx=c.x+SwordTreeNodeW*.5f;
            float mid=(p.y+SwordTreeNodeH+c.y)*.5f;
            Color line=child==SwordTreeSkill?gothicPaths[swordTreePath]:SwordSkillUnlocked(child)?swordTreeLearned:swordTreeLine;
            AelFill(px,p.y+SwordTreeNodeH,1,mid-p.y-SwordTreeNodeH,line);
            AelFill(Mathf.Min(px,cx),mid,Mathf.Max(1,Mathf.Abs(cx-px)),1,line);
            AelFill(cx,mid,1,c.y-mid,line);
        }
        for(int local=0;local<SwordTreeNodes;local++){
            int id=first+local;
            Vector2 pos=SwordTreePosition(x,y,local);
            var skill=AeloriaSwordSkills.All[id];
            bool selected=local==swordTreeNode;
            if(GothicAction(pos.x,pos.y,SwordTreeNodeW,SwordTreeNodeH,skill.Name,selected))SelectSwordTreeNode(local);
            Color dot=SwordTreeEquippedSlot(id)>=0?swordTreeEquipped:SwordSkillUnlocked(id)?swordTreeLearned:
                SwordSkillCanUnlock(id)?aelGold:aelBorder;
            if(GothicPaint)GothicDiamond(pos.x+SwordTreeNodeW-11,pos.y+14,4.5f,dot,SwordSkillUnlocked(id));
        }
        AelLabel(x+2,y+270,205,25,"Gray  Locked   /   Gold  Ready",12,aelDull);
        AelLabel(x+488,y+270,220,25,"Green  Learned   /   Blue  Equipped",12,aelDull);
    }
    void DrawSwordLoadoutHud(){
        bool any=false;
        for(int i=0;i<SwordLoadoutSlots&&!any;i++)any=SwordSkillsInSlot(i)>=0;
        if(!any)return;
        const float x=22,w=256,h=73;
        float y=aelH-192;
        AelHudPlate(x,y,w,h,aelHudEdge);
        AelLabel(x+10,y+2,w-20,16,"SWORD SKILLS",10,aelDull,true);
        for(int i=0;i<SwordLoadoutSlots;i++){
            float sx=x+10+(i%2)*120,sy=y+20+(i/2)*24;
            int id=SwordSkillsInSlot(i);
            string key=BoundName(SwordSkillBinding(i));
            float keyWidth=Mathf.Clamp(7f*key.Length+4,16,61);
            if(id<0){AelLabel(sx,sy,110,17,key+"  -",10,aelDull);continue;}
            var skill=AeloriaSwordSkills.All[id];
            float left=SwordSkillCooldownLeft(id);
            Color color=left>.01f?aelDull:swordTreeEquipped;
            AelLabel(sx,sy,keyWidth,17,key,11,color,true);
            AelLabel(sx+keyWidth,sy,117-keyWidth,17,skill.Name,10,color,left<=.01f);
            AelHudGauge(sx,sy+18,110,3,1-left/Mathf.Max(.01f,skill.Cooldown),color,false);
        }
    }

    void DrawSwordTreeDetails(float x,float y){
        const float width=362;
        GothicCard(x,y,width,288); GothicSeal(x+width-39,y+40,22,GothicFade(gothicPaths[swordTreePath],.60f),swordTreePath);
        int id=SwordTreeSkill;
        var skill=AeloriaSwordSkills.All[id];
        int equipped=SwordTreeEquippedSlot(id);
        bool learned=SwordSkillUnlocked(id),ready=!learned&&SwordSkillCanUnlock(id);
        AelLabel(x+13,y+10,width-26,25,equipped>=0?"EQUIPPED  /  SLOT "+(equipped+1):learned?"LEARNED":ready?"READY TO LEARN":"LOCKED",
            12,equipped>=0?swordTreeEquipped:learned?swordTreeLearned:ready?aelGold:aelDull,true);
        AelLabel(x+13,y+39,width-26,41,skill.Name,25,aelBone,true);
        AelLabel(x+13,y+81,width-26,79,skill.Description,15,aelBone);
        GothicDivider(x+13,y+162,width-26,gothicPaths[swordTreePath]);
        AelLabel(x+13,y+166,width-26,25,skill.StaminaCost.ToString("0.#")+" stamina   /   "+skill.Cooldown.ToString("0.#")+" s cooldown",
            14,aelGold,true);
        string prereq=skill.Prerequisite>=0?"Requires: "+AeloriaSwordSkills.All[skill.Prerequisite].Name:"Entry skill / no prerequisite";
        AelLabel(x+13,y+194,width-26,36,prereq,14,aelDull);
        bool same=learned&&SwordSkillsInSlot(swordTreeSlot)==id;
        bool click=GothicAction(x+12,y+239,width-24,35,learned?(same?"Already in this slot":"Equip to slot "+(swordTreeSlot+1)):
            ready?"Learn skill":"Cannot learn yet",true,(learned&&!same)||ready);
        if(click)ConfirmSwordTreeSkill();
    }
 }
}
