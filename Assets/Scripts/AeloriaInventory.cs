using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum GearSlot { Weapon, Armor, Grimoire }
    [Serializable] sealed class GearChronicle {
        public int owned=3,receipts,weapon,armor=1,book=-1;
        public int points=1,might,ward,focus,vitality,endurance,agility;
        public float training; public int drillMarks;
    }
    readonly struct GearItem {
        public readonly GearSlot slot;
        public readonly string name,source,flavor;
        public readonly float melee,armor,mana;
        public readonly int style;
        public GearItem(GearSlot slot,string name,string source,string flavor,int style=0,float melee=0,float armor=0,float mana=0){
            this.slot=slot;this.name=name;this.source=source;this.flavor=flavor;
            this.style=style;this.melee=melee;this.armor=armor;this.mana=mana;
        }
    }
    // Index is the permanent save ID. Never reorder entries; append new equipment.
    const int RoadBlade=0,TravelerKit=1,CopperSword=2,RookStaff=3,SablePlate=4,MereCoat=5,
        LampBook=6,MereBook=7,WayfarerBook=8,StillBook=9,BriarBook=10,BellSword=11,ArchiveStaff=12,BriarMail=13,NightweftBook=14;
    const int GearFirstVaelen=5,GearReturnVaelen=6,GearStatMax=100,GearStatCount=6;
    const float GearTrainingTarget=175f;
    static readonly GearItem[] gearItems={
        new(GearSlot.Weapon,"Roadworn blade","Starting kit","The short blade you brought to Ashward."),
        new(GearSlot.Armor,"Traveler's harness","Starting kit","Your familiar dark steel and faded red scarf."),
        new(GearSlot.Weapon,"Copperbell arming sword","Bram at Embermarket","A long, copper-hilted sword for stronger cuts.",1,4),
        new(GearSlot.Weapon,"Rookwood staff","Mirel in Lantern Walk","A lighter striking weapon with a clear mana channel.",2,-4,mana:.13f),
        new(GearSlot.Armor,"Sable guard plate","Bram at Embermarket","Reinforced shoulders and a dark gold hem.",1,armor:.10f),
        new(GearSlot.Armor,"Mereweave coat","Alder Mere chest","Waxed blue cloth over layered river leather.",2,armor:.08f,mana:.02f),
        new(GearSlot.Grimoire,"Lamplighter's Pocket Grimoire","Ashward south verge","A little field book with a brass-stitched lamp.",1),
        new(GearSlot.Grimoire,"Book of the Drowned Moon","Alder Mere chest","Moonlit pages chart the pull of the drowned stars.",2),
        new(GearSlot.Grimoire,"Wayfarer's Fold","Ashen Archive chest","Worn folds chart the hidden paths between the spires.",3),
        new(GearSlot.Grimoire,"Canticle of Still Air","Threefold Shrine chest","Measured verses hold the sky still for a breath.",4),
        new(GearSlot.Grimoire,"Briar Cantos","Watcher Stones chest","A thornbound folio of intertwined tethers.",5),
        new(GearSlot.Weapon,"Bellmetal sword","Threefold Shrine chest","A pale, heavy blade with an old bell-metal fuller.",3,6),
        new(GearSlot.Weapon,"Ashen Archive staff","Ashen Archive chest","A forked ash staff with a bright, efficient focus.",4,-5,mana:.18f),
                new(GearSlot.Armor,"Briar mail","Watcher Stones chest","Layered green iron with an overlapping shoulder guard.",3,armor:.14f),
        new(GearSlot.Grimoire,"Nightweft Grimoire","The Underkeep / Floor One","Ash-silk diagrams record where a spell can fold into its own shadow.",4)
    };
    static readonly string[] gearStatNames={"Might","Guard","Focus","Vitality","Endurance","Agility"};
    GearChronicle gear=new();
    Screen gearReturn=Screen.Play;
    GearSlot gearFilter;
    bool gearShowStats;
    int gearSelected,gearStatCursor,gearPreviewAngle=1;
    string gearNotice="";

    bool OwnGear(int id)=>id>=0&&id<gearItems.Length&&(gear.owned&(1<<id))!=0;
    bool GearSlotMatches(int id,GearSlot slot)=>OwnGear(id)&&gearItems[id].slot==slot;
    int EquippedGear(GearSlot slot)=>slot==GearSlot.Weapon?gear.weapon:slot==GearSlot.Armor?gear.armor:gear.book;
    static int SafeRank(int amount)=>Mathf.Clamp(amount,0,GearStatMax);
    // Ranks 1–5 retain their original bonuses. Later ranks still help, with diminishing returns.
    static float GearAdvancedRank(int rank){
        float t=Mathf.Clamp01((rank-5)/95f);
        return t*(1.55f-.55f*t);
    }
    int GearTotalRanks=>gear.might+gear.ward+gear.focus+gear.vitality+gear.endurance+gear.agility;
    float GearMightBonus=>Mathf.Min(gear.might,5)*1.5f+GearAdvancedRank(gear.might)*37.5f;
    float GearGuardBonus=>Mathf.Min(gear.ward,5)*.025f+GearAdvancedRank(gear.ward)*.18f;
    float GearFocusBonus=>1-(1-Mathf.Min(gear.focus,5)*.04f)*(1-.31f*GearAdvancedRank(gear.focus));
    float MaxHealth=>100f+gear.vitality;
    float GuardCapacity=>BaseGuardCapacity+gear.endurance*.6f;
    float GearGuardRegen=>29f+gear.endurance*.075f+(iron.ending==IronEnding.Repair?8:0);
    float GearFootSpeed=>1f+gear.agility*.0018f+(iron.ending==IronEnding.Shatter?.06f:0);
    float GearMelee(float baseDamage)=>Mathf.Max(1,baseDamage+gearItems[gear.weapon].melee+GearMightBonus);
    float GearHarm(float baseDamage)=>baseDamage*Mathf.Max(.53f,1-gearItems[gear.armor].armor-GearGuardBonus);
    float GearMana(float baseCost){
        float gearReduction=gearItems[gear.weapon].mana+gearItems[gear.armor].mana;
        float baseMultiplier=Mathf.Max(.53f,1-gearReduction-Mathf.Min(gear.focus,5)*.04f);
        float multiplier=baseMultiplier*(1-.31f*GearAdvancedRank(gear.focus));
        return multiplier==1?baseCost:Mathf.Max(1,Mathf.Ceil(baseCost*multiplier-.0001f));
    }
    string GearStatEffect(int stat)=>stat switch{
        0=>"+ "+GearMightBonus.ToString("0.0")+" melee damage",
        1=>(GearGuardBonus*100f).ToString("0.0")+"% less incoming damage",
        2=>(GearFocusBonus*100f).ToString("0.0")+"% mana savings before gear",
        3=>Mathf.RoundToInt(MaxHealth)+" maximum health",
        4=>Mathf.RoundToInt(GuardCapacity)+" guard; faster recovery",
        5=>"+ "+((GearFootSpeed-1f)*100f).ToString("0.0")+"% walk and sprint speed",
        _=>""
    };
    int GearWeaponStyle=>gearItems[gear.weapon].style;
    int GearArmorStyle=>gearItems[gear.armor].style;
    int GearBookStyle=>gear.book<0?0:gearItems[gear.book].style;

    void LoadAeloriaGear(GearChronicle saved){
        gear=saved??new GearChronicle();
        gear.owned=(gear.owned&((1<<gearItems.Length)-1))|3;gear.receipts&=127;
        gear.might=SafeRank(gear.might);gear.ward=SafeRank(gear.ward);gear.focus=SafeRank(gear.focus);
        gear.vitality=SafeRank(gear.vitality);gear.endurance=SafeRank(gear.endurance);gear.agility=SafeRank(gear.agility);
        gear.points=Mathf.Clamp(gear.points,0,GearStatMax*GearStatCount-GearTotalRanks);
        gear.training=float.IsFinite(gear.training)?Mathf.Clamp(gear.training,0,GearTrainingTarget-.001f):0;gear.drillMarks&=7;
        if(!GearSlotMatches(gear.weapon,GearSlot.Weapon))gear.weapon=RoadBlade;
        if(!GearSlotMatches(gear.armor,GearSlot.Armor))gear.armor=TravelerKit;
        if(!GearSlotMatches(gear.book,GearSlot.Grimoire))gear.book=-1;
        // Clean upgrades for chronicles that had already finished the original duel.
        if(stage>=2)GrantGearReceipt(GearFirstVaelen);
        if(echo.stage==AeloriaEcho.Stage.AwaitingChoice||echo.IsResolved)GrantGearReceipt(GearReturnVaelen);
        if(arcOne.nightweft)gear.owned|=1<<NightweftBook;
        gearPreviewAngle=1;gearNotice="";RefreshGearPixelArt();
    }
    bool GrantGearReceipt(int receipt){
        if(receipt<0||receipt>GearReturnVaelen)return false;
        int bit=1<<receipt;
        if((gear.receipts&bit)!=0)return false;
        gear.receipts|=bit;
        GrantGearPoints(1);
        return true;
    }
    void EarnGearMilestone(int receipt)=>GrantGearReceipt(receipt);
    int GrantGearPoints(int quantity){
        int granted=Mathf.Clamp(quantity,0,GearStatMax*GearStatCount-GearTotalRanks-gear.points);
        gear.points+=granted;return granted;
    }
    bool RecordGearDrill(int focus){
        if(!sessionStarted||screen!=Screen.Play||InBossPractice||focus<0||focus>=3)return false;
        gear.drillMarks|=1<<focus;
        if(gear.drillMarks!=7)return false;
        gear.drillMarks=0;
        return GrantGearPoints(1)>0;
    }
    int GearDrillCount=>((gear.drillMarks&1)!=0?1:0)+((gear.drillMarks&2)!=0?1:0)+((gear.drillMarks&4)!=0?1:0);
    void RecordGearCombat(float effectiveDamage){
        if(!sessionStarted||screen!=Screen.Play||InBossPractice||!float.IsFinite(effectiveDamage)||effectiveDamage<=0)return;
        gear.training+=Mathf.Min(1000f,effectiveDamage);
        if(gear.training<GearTrainingTarget)return;
        int earned=Mathf.FloorToInt(gear.training/GearTrainingTarget);
        gear.training-=earned*GearTrainingTarget;
        int granted=GrantGearPoints(earned);
        if(granted>0)StoryNote("Experience earned: +"+granted+" stat point"+(granted==1?"":"s")+".");
    }
    static int GearChestReceipt(int spell)=>spell switch { 8=>0,10=>1,4=>2,7=>3,9=>4,_=>-1 };
    bool GearChestUnclaimed(int spell){
        int id=GearChestReceipt(spell);return id>=0&&(gear.receipts&(1<<id))==0;
    }
    string ClaimGearChest(int spell){
        int receipt=GearChestReceipt(spell);if(!GrantGearReceipt(receipt))return "";
        int book=LampBook+receipt;
        int side=receipt switch {1=>MereCoat,2=>ArchiveStaff,3=>BellSword,4=>BriarMail,_=>-1};
        gear.owned|=1<<book;
        if(side>=0)gear.owned|=1<<side;
        return gearItems[book].name+(side>=0?" and "+gearItems[side].name:"")+"  /  +1 stat point";
    }
    bool EquipAeloriaGear(int id){
        if(!OwnGear(id))return false;
        var slot=gearItems[id].slot;
        if(EquippedGear(slot)==id)return false;
        if(slot==GearSlot.Weapon)gear.weapon=id;
        else if(slot==GearSlot.Armor)gear.armor=id;
        else gear.book=id;
        gearNotice="Equipped "+gearItems[id].name+".";
        RefreshGearPixelArt();return true;
    }
    void ClearAeloriaBook(){
        if(gear.book<0)return;
        gear.book=-1;gearNotice="Stowed the grimoire. Learned spells remain available.";RefreshGearPixelArt();
    }
    int GearRank(int stat)=>stat switch{
        0=>gear.might,1=>gear.ward,2=>gear.focus,3=>gear.vitality,4=>gear.endurance,5=>gear.agility,_=>0
    };
    bool SpendAeloriaStat(int stat){
        if(stat<0||stat>=GearStatCount||gear.points<=0||GearRank(stat)>=GearStatMax||InBossPractice)return false;
        gear.points--;
        switch(stat){
            case 0:gear.might++;break;
            case 1:gear.ward++;break;
            case 2:gear.focus++;break;
            case 3:gear.vitality++;hp=Mathf.Min(MaxHealth,hp+1f);break;
            case 4:gear.endurance++;guardValue=Mathf.Min(GuardCapacity,guardValue+.6f);break;
            case 5:gear.agility++;break;
        }
        gearNotice=gearStatNames[stat]+" increased to "+GearRank(stat)+".";
        return true;
    }
    bool BuyAeloriaGear(int id,int cost){
        if(screen!=Screen.Civic||!sessionStarted||OwnGear(id)||id<0||id>=gearItems.Length||cost<=0||civic==null||civic.marks<cost)return false;
        civic.marks-=cost;gear.owned|=1<<id;
        civicReply="Packed "+gearItems[id].name+". Open Inventory ["+BoundName(Binding.Inventory)+"] to equip it.";
        return true;
    }
    void DrawAeloriaGearOffer(float x,float y,CivicWalker resident){
        if(resident.name=="Bram Copperbell"){
            if(AelAction(x,y,324,34,OwnGear(CopperSword)?"Arming sword  /  Owned":"Copperbell arming sword  /  3 marks",
                false,!OwnGear(CopperSword)&&civic.marks>=3))BuyAeloriaGear(CopperSword,3);
            if(AelAction(x+337,y,352,34,OwnGear(SablePlate)?"Sable guard plate  /  Owned":"Sable guard plate  /  4 marks",
                false,!OwnGear(SablePlate)&&civic.marks>=4))BuyAeloriaGear(SablePlate,4);
        }else if(resident.name=="Mirel Voss"){
            if(AelAction(x,y,363,34,OwnGear(RookStaff)?"Rookwood staff  /  Owned":"Rookwood staff  /  3 marks",
                false,!OwnGear(RookStaff)&&civic.marks>=3))BuyAeloriaGear(RookStaff,3);
        }
    }

    void OpenAeloriaInventory(){
        if(!sessionStarted||(screen!=Screen.Play&&screen!=Screen.Pause))return;
        gearReturn=screen;gearShowStats=false;gearFilter=GearSlot.Weapon;
        gearSelected=gear.weapon;gearNotice="";
        SetStoryScreen(Screen.Inventory);
    }
    void CloseAeloriaInventory()=>SetStoryScreen(gearReturn==Screen.Pause?Screen.Pause:Screen.Play);
    bool TickAeloriaInventory(Keyboard keys){
        if(screen!=Screen.Inventory){
            if((screen!=Screen.Play&&screen!=Screen.Pause)||!BoundDown(Binding.Inventory,keys))return false;
            OpenAeloriaInventory();return true;
        }
        if(escapePressed||BoundDown(Binding.Inventory,keys)){CloseAeloriaInventory();return true;}
        if(BoundDown(Binding.Save,keys)){SaveWorld();gearNotice="Saved Chronicle "+(selectedSlot+1)+".";}
        if(keys?.digit1Key.wasPressedThisFrame==true)gearShowStats=false;
        if(keys?.digit2Key.wasPressedThisFrame==true)gearShowStats=true;
        int step=(keys?.downArrowKey.wasPressedThisFrame==true?1:0)-(keys?.upArrowKey.wasPressedThisFrame==true?1:0);
        bool accept=keys?.enterKey.wasPressedThisFrame==true||keys?.numpadEnterKey.wasPressedThisFrame==true;
        if(gearShowStats){
            gearStatCursor=Mathf.Clamp(gearStatCursor+step,0,GearStatCount-1);
            if(accept)SpendAeloriaStat(gearStatCursor);
        }else{
            int cycle=(keys?.rightArrowKey.wasPressedThisFrame==true?1:0)-(keys?.leftArrowKey.wasPressedThisFrame==true?1:0);
            if(cycle!=0)SetGearFilter((GearSlot)(((int)gearFilter+cycle+3)%3));
            if(step!=0)SelectNextInventoryItem(step);
            if(accept)EquipAeloriaGear(gearSelected);
        }
        return true;
    }
    void SetGearFilter(GearSlot slot){
        gearFilter=slot;gearSelected=EquippedGear(slot);
        if(gearSelected>=0)return;
        for(int i=0;i<gearItems.Length;i++)if(GearSlotMatches(i,slot)){gearSelected=i;break;}
    }
    void SelectNextInventoryItem(int step){
        if(gearSelected<0)return;
        for(int i=gearSelected+step;i>=0&&i<gearItems.Length;i+=step)
            if(GearSlotMatches(i,gearFilter)){gearSelected=i;break;}
    }
    static string GearEffect(GearItem v){
        if(v.slot==GearSlot.Weapon) {
            var power=v.melee==0?"Standard melee":(v.melee>0?"+":"")+v.melee.ToString("0")+" melee damage";
            return v.mana>0?power+"  /  "+Mathf.RoundToInt(v.mana*100)+"% mana reduction":power;
        }
        if(v.slot==GearSlot.Armor) {
            var armor=v.armor==0?"Standard protection":Mathf.RoundToInt(v.armor*100)+"% damage reduction";
            return v.mana>0?armor+"  /  "+Mathf.RoundToInt(v.mana*100)+"% mana reduction":armor;
        }
        return "";
    }

    void DrawAeloriaInventory(){
        GothicDialog(1050,611,out float x,out float y);
        AelLabel(x+26,y+16,622,21,"A E L O R I A   /   C H R O N I C L E  "+(selectedSlot+1),13,aelGold,true);
        AelLabel(x+24,y+40,600,52,"Inventory & character",35,aelBone,true);
        if(GothicAction(x+873,y+19,149,39,"Esc  Close")){CloseAeloriaInventory();return;}
        if(GothicAction(x+347,y+100,178,35,"Equipment [1]",!gearShowStats))gearShowStats=false;
        if(GothicAction(x+537,y+100,182,35,"Stats [2]",gearShowStats))gearShowStats=true;
        GothicSeal(x+746,y+117,11,gothicGold);
        AelLabel(x+759,y+100,261,35,gear.points+" unspent stat point"+(gear.points==1?"":"s"),16,aelGold,true,TextAnchor.MiddleRight);
        AelLabel(x+26,y+100,299,35,"LEVEL "+AeloriaCharacterLevel+"   /   BIND STRENGTH "+BindStrength,14,aelGold,true);
        GothicDivider(x+25,y+149,1000,gothicSteel);
        DrawEquippedTraveler(x+25,y+165);
        if(gearShowStats)DrawGearStats(x+347,y+165);
        else DrawGearRack(x+347,y+165);
        GothicDivider(x+25,y+557,1000,gothicSteel);
        AelLabel(x+27,y+564,997,33,string.IsNullOrEmpty(gearNotice)?
            "Arrows  Browse     Enter  Confirm     "+BoundName(Binding.Save)+"  Save chronicle":gearNotice,15,
            string.IsNullOrEmpty(gearNotice)?aelDull:aelGold);
    }
    void DrawEquippedTraveler(float x,float y){
        GothicCard(x,y,291,379); GothicSeal(x+145.5f,y+153,99,GothicFade(gothicViolet,.38f),1);
        AelLabel(x+15,y+9,261,29,"Your Tether-Walker",17,aelGold,true,TextAnchor.MiddleCenter);
        if(walkerPixelFrames!=null&&walkerPixelAtlas){
            var frame=walkerPixelFrames[Mathf.Clamp(gearPreviewAngle,0,4)*pixelFrames+pxIdleStart];
            if(frame){
                var r=frame.textureRect;
                var uv=new Rect(r.x/walkerPixelAtlas.width,r.y/walkerPixelAtlas.height,r.width/walkerPixelAtlas.width,r.height/walkerPixelAtlas.height);
                GUI.DrawTextureWithTexCoords(new Rect(x+9,y+44,273,220),walkerPixelAtlas,uv,true);
            }
        }else AelLabel(x+20,y+87,250,123,"Character portrait unavailable on this renderer.",15,aelDull,false,TextAnchor.MiddleCenter);
        if(GothicAction(x+21,y+267,58,28,"<"))gearPreviewAngle=(gearPreviewAngle+4)%5;
        if(GothicAction(x+212,y+267,58,28,">"))gearPreviewAngle=(gearPreviewAngle+1)%5;
        AelLabel(x+82,y+267,127,28,"Turn view",13,aelDull,false,TextAnchor.MiddleCenter);
        AelLabel(x+16,y+305,262,22,gearItems[gear.weapon].name,14,aelBone,true,TextAnchor.MiddleCenter);
        AelLabel(x+16,y+327,262,19,gearItems[gear.armor].name,13,aelDull,false,TextAnchor.MiddleCenter);
        AelLabel(x+12,y+347,267,19,gear.book<0?"No grimoire equipped":gearItems[gear.book].name,13,aelDull,false,TextAnchor.MiddleCenter);
    }
    void DrawGearRack(float x,float y){
        if(GothicAction(x,y,204,36,"Swords & staffs",gearFilter==GearSlot.Weapon))SetGearFilter(GearSlot.Weapon);
        if(GothicAction(x+215,y,201,36,"Armor",gearFilter==GearSlot.Armor))SetGearFilter(GearSlot.Armor);
        if(GothicAction(x+427,y,249,36,"Grimoires",gearFilter==GearSlot.Grimoire))SetGearFilter(GearSlot.Grimoire);
        int slot=0;
        for(int i=0;i<gearItems.Length;i++){
            if(!GearSlotMatches(i,gearFilter))continue;
            bool worn=EquippedGear(gearFilter)==i;
            if(GothicAction(x,y+53+slot*41,326,36,gearItems[i].name,gearSelected==i))gearSelected=i;
            if(worn)AelLabel(x+338,y+53+slot*41,69,36,"ON",13,aelGold,true);
            slot++;
        }
        if(slot==0)AelLabel(x,y+59,336,84,"Nothing carried yet. Search chests or visit the merchants in Solvath.",16,aelDull);
        AelFill(x+400,y+51,1,235,aelBorder);
        GothicCard(x+406,y+45,270,303);
        if(gearSelected>=0&&OwnGear(gearSelected)){
            var item=gearItems[gearSelected];
            AelLabel(x+414,y+54,257,55,item.name,20,aelBone,true);
            AelLabel(x+415,y+111,255,51,item.flavor,15,aelDull);
            AelLabel(x+415,y+168,255,43,item.slot==GearSlot.Grimoire?EquippedGrimoireSpellList(gearSelected):GearEffect(item),15,aelGold,true);
            AelLabel(x+415,y+214,255,36,item.source,14,aelDull);
            bool selected=EquippedGear(item.slot)==gearSelected;
            if(GothicAction(x+414,y+259,260,40,selected?"Equipped":"Equip  [Enter]",!selected,!selected))EquipAeloriaGear(gearSelected);
        }
        if(gearFilter==GearSlot.Grimoire&&gear.book>=0&&GothicAction(x+414,y+307,260,35,"Stow grimoire"))ClearAeloriaBook();
    }
    void DrawGearStats(float x,float y){
        AelLabel(x,y,675,36,"Spend points to grow your character",21,aelBone,true);
        AelLabel(x,y+37,675,29,"Earn points from combat, caches, milestones, and Charterlight drills.",14,aelDull);
        AelLabel(x,y+65,675,24,"Combat training: "+Mathf.FloorToInt(gear.training)+" / "+(int)GearTrainingTarget,13,aelGold);
        for(int i=0;i<GearStatCount;i++){
            float col=x+i%2*344,row=y+95+i/2*91;int rank=GearRank(i);
            GothicCard(col,row,331,79,i==gearStatCursor);
            AelLabel(col+11,row+5,183,26,gearStatNames[i],18,aelBone,true);
            AelLabel(col+209,row+5,111,26,rank+" / "+GearStatMax,15,aelGold,true,TextAnchor.MiddleRight);
            AelLabel(col+11,row+38,199,27,GearStatEffect(i),13,aelDull);
            if(GothicAction(col+219,row+37,101,29,rank==GearStatMax?"Max rank":"+1 point",
                i==gearStatCursor,gear.points>0&&rank<GearStatMax&&!InBossPractice)){gearStatCursor=i;SpendAeloriaStat(i);}
        }
    }
 }
}
