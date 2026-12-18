using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Saved values. Zero is the state of a pre-Iron-Spire chronicle.
    enum IronEnding { None, Repair, Shatter, Siphon }
    enum IronStage { Arrival, Riveter, Rematch, Artificer, Decision }
    [Serializable] sealed class IronMemory {
        public IronStage step;
        public IronEnding ending;
        public int rank,nia,iri;
        public bool tablet;
        public AeloriaEcho.Magic scar;
    }
    IronMemory iron=>arcOne.iron;
    IronEnding ironPreview;
    bool ironReportOpen;
    static Vector3 IronScholar=>UpperApexWorld(337,106);
    static Vector3 IronCourt=>UpperApexWorld(319,57);
    static Vector3 IronHeart=>UpperApexWorld(319,47);
    static Vector3 LostLamp=>UpperApexWorld(274,141);
    static Vector3 ReliefWheel=>UpperApexWorld(341,61);
    static Vector3 OldTablet=>UpperApexWorld(274,49);
    bool IronOpen=>ApexAccessible&&HasApexFlag(ApexDispatch);
    bool Covert=>arcOne.veridiaApexOutcome==ApexEvacuate;
    string RuskTitle=>iron.rank==2?"Marshal Rusk":iron.rank==1?"Captain Rusk":"Rusk the Riveter";
    string ScarName=>iron.scar==AeloriaEcho.Magic.Unmarked?"steel":iron.scar.ToString();
    void LoadIronMemory(){
        StopIronDuel();ironReportOpen=false;
        if(!IronOpen||iron==null||iron.step<IronStage.Arrival||iron.step>IronStage.Decision)arcOne.iron=new();
        if(iron.step!=IronStage.Decision||iron.ending<IronEnding.None||iron.ending>IronEnding.Siphon)iron.ending=IronEnding.None;
        iron.rank=Mathf.Clamp(iron.rank,0,2);
        iron.nia=Mathf.Clamp(iron.nia,0,3);
        iron.iri=Mathf.Clamp(iron.iri,0,3);
        RefreshIronCourt();
    }
    string IronObjective()=>iron.step switch {
        IronStage.Arrival=>"Cross either east bridge. Meet Scholar Mira by the East Lookout telescope.",
        IronStage.Riveter=>"Touch the Iron-Spire on the south deck to challenge Rusk. Nia and Iri offer help.",
        IronStage.Rematch=>RuskTitle+" returns at the south deck. His new plating resists "+ScarName+".",
        IronStage.Artificer=>"Face Grand Artificer Thorne at the Iron-Spire on the south deck.",
        _=>iron.ending switch {
            IronEnding.Repair=>"Veridia restored. The Conclave controls the trade lanes. +8 guard recovery per second.",
            IronEnding.Shatter=>"Veridia unbound. Roots hold up the damaged Crown. +6% base movement speed.",
            IronEnding.Siphon=>"Veridia drained. Dashing sends out a gravity pulse. The Crown runs on reserves.",
            _=>"Return to the Iron-Spire controls. Decide the fate of Veridia."
        }
    };
    StoryWaypoint IronWaypoint(Vector3 here){
        var target=iron.step==IronStage.Arrival?IronScholar:IronHeart;
        var local=here-IronDockFloor;
        if(local.x<UpperApexWest){
            float lane=iron.step==IronStage.Arrival?UpperBridgeNorth:UpperBridgeSouth;
            if(local.x>ApexEast)lane=UpperBridgeAt(local.z);
            return new StoryWaypoint(UpperApexWorld(272,lane),lane==UpperBridgeNorth?"Cross Signal Causeway":"Cross Rivetwork Causeway");
        }
        return new StoryWaypoint(target,iron.step switch {
            IronStage.Arrival=>"Find Scholar Mira",IronStage.Artificer=>"Face Thorne",
            IronStage.Decision=>"Decide the Iron-Spire's fate",_=>"Challenge "+RuskTitle
        });
    }
    void IronNote(string line){SaveWorld();StoryNote(line);}
    bool TryIronContext(Vector3 p,bool pressed){
        if(!IronOpen||InBossPractice)return false;
        if(ironFoe!=null){nearbyText="";return true;}
        bool Near(Vector3 at)=>Mathf.Abs(p.y-at.y)<1.6f&&FlatDistance(p,at)<3&&
            TetherWorldClear(p+Vector3.up,at+Vector3.up);
        if(Near(IronScholar)||Near(IronHeart)){
            bool scholar=Near(IronScholar);
            nearbyText=InteractHint(scholar?"Talk to Scholar Mira":"Touch the Iron-Spire");
            if(pressed){
                if(!scholar&&iron.step==IronStage.Arrival)StoryNote("The brass lock beats in time with your chest. Find Mira at the East Lookout.");
                else OpenApexDialogue(scholar?ApexTalk.Scholar:iron.step==IronStage.Decision?ApexTalk.Heart:ApexTalk.Challenge);
            }
            return true;
        }
        if(Near(OldTablet)){
            nearbyText=InteractHint("Trace the weathered tablet");
            if(pressed){
                if(!iron.tablet){iron.tablet=true;civic.marks=Mathf.Min(99,civic.marks+2);IronNote("A free hand carries the weight. Tablet recorded. +2 guild marks.");}
                else StoryNote("Five hands once held the chain. A sixth came empty, and went away carrying the weight.");
            }
            return true;
        }
        bool lamp=Near(LostLamp);
        if(!lamp&&!Near(ReliefWheel))return false;
        nearbyText=InteractHint(lamp?"Inspect the fallen signal lamp":"Inspect the relief wheel");
        if(pressed){
            if(lamp&&iron.nia<2){iron.nia=2;RefreshIronCourt();IronNote("Signal lens recovered. Bring it to Nia in the Signal Exchange.");}
            else if(!lamp&&iron.iri<2){iron.iri=2;RefreshIronCourt();IronNote("Pressure released. Tell Iri at the Pressure Guild.");}
            else StoryNote(lamp?"The lamp housing is empty.":"The gauge holds steady.");
        }
        return true;
    }
    bool IronWorker(CrownWorker worker){
        if(!IronOpen)return false;
        bool lamp=worker.name=="Signal keeper Nia";
        if(lamp||worker.name=="Pressure clerk Iri"){
            ref int state=ref (lamp?ref iron.nia:ref iron.iri);
            if(state<=1){
                state=1;
                IronNote(lamp?"Nia: My lens fell by the northwest rail. Fetch it and I'll light your way through the barrage.":
                    "Iri: Open the relief wheel on the southeast rail. I'll bleed the pressure from Thorne's hammer.");
            }else if(state==2){
                state=3;civic.marks=Mathf.Min(99,civic.marks+3);
                IronNote(lamp?"Nia: Watch for my light. Longer attack warnings. +3 guild marks.":
                    "Iri: You'll feel the difference. Thorne hits 25% less hard. +3 guild marks.");
            }else StoryNote(lamp?(Covert?"Nia: The cutter signalled back. All eighteen. I owe you a light.":"Nia: My brother signed the ledger. I'll stand beside him."):
                "Iri: I taught my apprentice your trick with the wheel. We can do this without feeding the furnace.");
            return true;
        }
        if(worker.name=="Broker Rhun"&&iron.ending==IronEnding.Repair){
            OpenApexDialogue(ApexTalk.Trade);
            return true;
        }
        if(worker.name=="Riveter Cala"){
            StoryNote(iron.ending==IronEnding.Shatter?"Cala: We lost the high berths. The roots caught the workshop before it fell.":
                iron.ending==IronEnding.Siphon?"Cala: Please step back. Every rivet on this bench lifts when you breathe.":
                FateStatus(FateRusk)==FateExecuted?"Cala: I saw you kill my foreman. Find another smith.":
                Covert?"Cala: Your cutter took my sister. I never saw the pilot. That's what I'll tell the guards.":"Cala: My sister's name is on that ledger. I'll be at the hearing.");
            return true;
        }
        return false;
    }
    void AcceptIronQuest(){
        if(!IronOpen||iron.step!=IronStage.Arrival||apexTalk!=ApexTalk.Scholar)return;
        iron.step=IronStage.Riveter;CloseApexDialogue();IronNote(IronObjective());
    }
    void DecideIron(IronEnding choice){
        if(!IronOpen||screen!=Screen.ApexTalk||apexTalk!=ApexTalk.Heart||iron.step!=IronStage.Decision||
            iron.ending!=IronEnding.None||choice<IronEnding.Repair||choice>IronEnding.Siphon||choice!=ironPreview)return;
        iron.ending=choice;
        CloseApexDialogue();RefreshIronCourt();
        BossBurst(IronHeart,5,choice==IronEnding.Shatter?BossInk.Root:choice==IronEnding.Repair?BossInk.Amber:BossInk.Sorcery,.62f,32);
        IronNote(IronObjective());
    }
    string IronReport=>RuskTitle+" / "+(iron.step<IronStage.Rematch?"Unscarred": ScarName+" ward")+
        " / "+IronFate(FateRusk)+"\nThorne / "+IronFate(FateThorne)+" / "+(iron.tablet?"Tablet recovered":"Tablet missing")+
        "\nNia / "+IronTask(iron.nia,true)+"\nIri / "+IronTask(iron.iri,false);
    string IronFate(int id)=>FateStatus(id) switch{
        FateBound=>"Bound",FateExecuted=>"Executed",FateTethered=>"Tethered",FateNone=>"At large",_=>"Defeated"
    };
    static string IronTask(int progress,bool lamp)=>progress switch {
        0=>lamp?"Signal Exchange":"Pressure Guild",1=>lamp?"Search the northwest rail":"Open the southeast wheel",
        2=>"Report back",_=>lamp?"Trusted ally, longer warnings":"Trusted ally, weaker hammer"
    };
    void DrawIronDialogue(){
        AelDialog(830,586,out float x,out float y);
        x+=28;
        if(apexTalk==ApexTalk.Trade){
            AelLabel(x,y+60,774,100,"Rhun: First convoy came through. One mark buys enough supplies to restore all your health and mana.",21,aelBone,true);
            if(AelAction(x,y+232,774,48,"Restock for 1 guild mark    /    You have "+civic.marks,true,civic.marks>0&&(hp<MaxHealth||energy<100))){
                civic.marks--;hp=MaxHealth;energy=100;CloseApexDialogue();IronNote("Fully supplied.");return;
            }
            if(AelAction(x,y+510,774,44,"Leave    [Esc]"))CloseApexDialogue();
            return;
        }
        bool scholar=apexTalk==ApexTalk.Scholar,heart=apexTalk==ApexTalk.Heart;
        bool thorne=iron.step==IronStage.Artificer;
        AelLabel(x,y+16,774,28,"VERIDIA   /   THE LAST FURNACE",14,aelGold,true);
        AelLabel(x,y+50,774,50,scholar?"Scholar Mira":heart?"The Iron-Spire":thorne?"Grand Artificer Thorne":RuskTitle,31,aelBone,true);
        bool Button(int top,string title,bool bright=false)=>AelAction(x,y+top,774,44,title,bright);
        void Text(string line)=>AelLabel(x,y+102,774,130,line,19,aelBone);
        if(heart&&iron.ending==IronEnding.None){
            Text(ironPreview switch {
                IronEnding.Repair=>"The Iron Conclave will police the trade lanes. Rhun can sell supplies. The emergency cells will hold for now. Gain 8 guard recovery per second.",
                IronEnding.Shatter=>"The Verdant Hollow's roots will catch the lower decks. The high berths will fall. Gain 6% of base walking and sprint speed.",
                IronEnding.Siphon=>"Take the gravity current into your fracture as the Choir would. The city will live on dwindling reserves. Your dash will stagger nearby enemies.",
                _=>"Three conduits answer your pulse. You can walk away. Sealing one of these choices permanently changes this chronicle."
            });
            if(Button(242,"Repair    /    Restore the Conclave's engine",ironPreview==IronEnding.Repair))ironPreview=IronEnding.Repair;
            if(Button(296,"Shatter    /    Free the roots beneath the Crown",ironPreview==IronEnding.Shatter))ironPreview=IronEnding.Shatter;
            if(Button(350,"Siphon    /    Carry the gravity current yourself",ironPreview==IronEnding.Siphon))ironPreview=IronEnding.Siphon;
            if(ironPreview!=IronEnding.None&&Button(426,"Seal this choice permanently    /    "+ironPreview,true)){DecideIron(ironPreview);return;}
        }else{
            Text(scholar&&iron.step==IronStage.Arrival?
                (Covert?"Marrow's pilot brought me your name. ":"I read your testimony at the docks. ")+
                "The scar from Ashward points to the other Spires. You're a Tether-Walker. You can turn the current, but holding too much will make you see things. Thorne just ordered the next shift into the furnace.":
                scholar||heart?IronObjective():thorne?
                "Thorne: I've counted the houses under this deck. Have you? When those cells go cold, every one of them falls. Give me one more shift.":
                iron.step==IronStage.Rematch?"Rusk: I fed the broken plates to the Maw. Its hide turns aside "+ScarName+". Let's see what else you know.":
                "Rusk: Touch that seal and the Spire will cast us both into its memory. In there I wear the armour of a hundred men.");
            AelFill(x,y+234,774,1,aelBorder);
            AelLabel(x,y+246,774,26,"ECHO HIERARCHY   /   CROWN CONTACTS",14,aelGold,true);
            AelLabel(x,y+273,774,122,IronReport,17,aelBone);
            if(heart&&iron.ending!=IronEnding.None){
                for(int i=0;i<3;i++)if(AelAction(x+260*i,y+418,252,44,"Replay / "+AnvilName(i))){
                    CloseApexDialogue();PracticeAnvil(i);return;
                }
            }
            if(scholar&&iron.step==IronStage.Arrival&&Button(418,"Follow the fracture to the south deck",true)){
                AcceptIronQuest();return;
            }
            if(!scholar&&!heart&&Button(418,"Touch the Spire    /    Enter the Hollow Anvil",true)){
                CloseApexDialogue();BeginIronDuel();return;
            }
        }
        if(Button(512,"Leave without acting    [Esc]"))CloseApexDialogue();
    }
 }
}
