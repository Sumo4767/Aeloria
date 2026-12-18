using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int ApexRoster=1, ApexBadge=2, ApexRegister=4, ApexWitness=8, ApexDispatch=16;
        const int ApexEvacuate=1,ApexAudit=2;
        static Vector3 ApexFoundryLift=>IronDockFloor+new Vector3(114,15.83f,81.7f);
        static Vector3 ApexClerk=>GildedApexWorld(173,82);
        static Vector3 ApexObservatory=>GildedApexWorld(204,71);
        static Vector3 ApexDockWatch=>GildedApexWorld(179,118);
        static Vector3 ApexBoardroom=>GildedApexWorld(222,101);
        enum ApexTalk { None,Clerk,Watch,Boardroom,Scholar,Challenge,Heart,Trade }
        ApexTalk apexTalk;
        int apexQuestion=-1;
        Transform apexCutterDispatch,apexAuditDispatch;

        bool ApexReady=>arcOne.veridiaUnlocked&&arcOne.brassRoute>=4&&(arcOne.brassEvidence&2)!=0;
        bool HasApexFlag(int flag)=>(arcOne.veridiaApexFlags&flag)==flag;
        bool ApexAccessible=>ApexReady&&HasApexFlag(ApexRoster);
        bool ApexAdmitted=>ApexAccessible;
        bool ApexCaseComplete=>HasApexFlag(ApexRegister|ApexWitness);
        bool ApexIsDirectorate=>arcOne.brassRoute==5;
        void ResetApexChronicle()
        {
            apexTalk=ApexTalk.None;
            apexQuestion=-1;
            if(!ApexReady)
            {
                arcOne.veridiaApexFlags=arcOne.veridiaApexOutcome=0;
                RefreshApexDispatch();
                return;
            }
            arcOne.veridiaApexFlags&=ApexRoster|ApexBadge|ApexRegister|ApexWitness|ApexDispatch;
            arcOne.veridiaApexOutcome=Mathf.Clamp(arcOne.veridiaApexOutcome,0,ApexAudit);
            if(!HasApexFlag(ApexRoster))arcOne.veridiaApexFlags=0;
            else if(!HasApexFlag(ApexBadge))arcOne.veridiaApexFlags&=ApexRoster;
            if(!ApexCaseComplete)arcOne.veridiaApexOutcome=0;
            if(arcOne.veridiaApexOutcome==0)arcOne.veridiaApexFlags&=~ApexDispatch;
            RefreshApexDispatch();
        }
        void RecordApexRoster()
        {
            if(!ApexReady)return;
            if(HasApexFlag(ApexRoster)){StoryNote(ApexObjective());return;}
            SetApexFlag(ApexRoster,"The missing workers were reassigned as fuel. Take the roster to the lift on the Maintenance Vista.");
        }
        void SetApexFlag(int flag,string note)
        {
            if(!HasApexFlag(flag)){
                arcOne.veridiaApexFlags|=flag;
                SaveWorld();
            }
            StoryNote(note);
        }

        void BuildApexCast()
        {
            Transform Person(string name,Vector3 at,int portrait,Color tint,float scale){
                var actor=SolObject("Gilded Apex / "+name).AddComponent<SpriteRenderer>();
                actor.transform.position=at-Vector3.up*.105f;
                actor.transform.localScale=Vector3.one*scale;
                actor.sprite=FrontierSprite(portrait,0,0);
                actor.color=tint;
                brassCast.Add(actor);
                return actor.transform;
            }
            Person("Lift Clerk Sella",ApexClerk+new Vector3(.8f,0,.55f),16,new Color(.96f,.82f,.61f),1.10f);
            Person("Dock Watch Iven",ApexDockWatch+new Vector3(1.05f,0,.60f),11,new Color(.81f,.90f,.94f),1.15f);
            apexCutterDispatch=Person("Marrow's cutter pilot",ApexDockWatch+new Vector3(-2.8f,0,1.65f),13,new Color(.94f,.70f,.54f),1.10f);
            apexAuditDispatch=Person("Independent relief auditor",ApexDockWatch+new Vector3(-2.8f,0,1.65f),14,new Color(.72f,.95f,.95f),1.12f);
            RefreshApexDispatch();
        }

        void RefreshApexDispatch()
        {
            if(apexCutterDispatch)apexCutterDispatch.gameObject.SetActive(arcOne.veridiaApexOutcome==ApexEvacuate&&!HasApexFlag(ApexDispatch));
            if(apexAuditDispatch)apexAuditDispatch.gameObject.SetActive(arcOne.veridiaApexOutcome==ApexAudit);
        }

        bool TryApexContext(Vector3 p,bool pressed)
        {
            if(!ApexReady||InBossPractice)return false;
            bool Near(Vector3 at,float r=3.05f)=>Mathf.Abs(p.y-at.y)<1.5f&&FlatDistance(p,at)<r&&
                TetherWorldClear(p+Vector3.up*.92f,at+Vector3.up*.92f);
            if(Near(ApexFoundryLift,3.25f)){
                nearbyText=InteractHint(ApexAccessible?"Ride the lift to the Gilded Apex":"Inspect the Apex lift");
                if(pressed){
                    if(!ApexAccessible)StoryNote("The inspector wants proof of the missing workers. Read the Night Bunks roster after opening the relief bypass.");
                    else BeginApexLiftRide(true);
                }
                return true;
            }
            if(!ApexAccessible||!InVeridiaApex(p))return false;
            if(Near(ApexEntry,2.55f)){
                nearbyText=InteractHint("Ride the lift down to the Foundry Ring");
                if(pressed)BeginApexLiftRide(false);
                return true;
            }
            if(Near(ApexClerk)){
                nearbyText=InteractHint("Speak with Lift Clerk Sella");
                if(pressed)OpenApexDialogue(ApexTalk.Clerk);
                return true;
            }
            if(Near(ApexObservatory)){
                nearbyText=InteractHint(HasApexFlag(ApexRegister)?"Review the Crown feed register":"Examine the Crown feed register");
                if(pressed){
                    if(!HasApexFlag(ApexBadge))StoryNote("The register case has a double seal. Ask Lift Clerk Sella to sponsor your inspection.");
                    else SetApexFlag(ApexRegister,"Register copied: the Spire could draw from emergency cells while the shelters empty. Find the Dock Watch or present the evidence.");
                }
                return true;
            }
            if(Near(ApexDockWatch)){
                nearbyText=InteractHint("Speak with Dock Watch Iven");
                if(pressed)OpenApexDialogue(ApexTalk.Watch);
                return true;
            }
            if(Near(ApexBoardroom)){
                nearbyText=InteractHint("Examine the Conclave routing desk");
                if(pressed)OpenApexDialogue(ApexTalk.Boardroom);
                return true;
            }
            return false;
        }

        string ApexObjective()
        {
            if(!ApexReady)return null;
            if(!ApexAccessible)return "Read the Night Bunks roster again now that the Pump House bypass is open.";
            if(!HasApexFlag(ApexBadge))return "Ride the Maintenance Vista lift to the Gilded Apex and speak with Clerk Sella.";
            if(!HasApexFlag(ApexRegister))return "Copy the Crown feed register in the glass observatory.";
            if(!HasApexFlag(ApexWitness))return "Find Dock Watch Iven and obtain a signed witness statement.";
            if(arcOne.veridiaApexOutcome==0)return "Take the register and testimony to the Conclave routing desk.";
            if(!HasApexFlag(ApexDispatch))return "Return to Iven at the docks and make sure the first shift got out.";
            return IronObjective();
        }

        bool TryApexWaypoint(Vector3 here,out StoryWaypoint waypoint)
        {
            waypoint=default;
            if(!ApexReady||ironFoe!=null)return false;
            if(!ApexAccessible){
                waypoint=new StoryWaypoint(InFoundryRing(here)?IronDockFloor+ringRecordAt:FoundryRingEntry,
                    InFoundryRing(here)?"Read the Night Bunks roster":"Enter the Foundry Ring");
            }else if(HasApexFlag(ApexDispatch)&&iron.ending!=IronEnding.None){
                return false;
            }else if(!InVeridiaApex(here)){
                waypoint=new StoryWaypoint(InFoundryRing(here)?ApexFoundryLift:FoundryRingEntry,
                    InFoundryRing(here)?"Ride the Maintenance Vista lift":"Enter the Foundry Ring");
            }else if(HasApexFlag(ApexDispatch)){
                waypoint=IronWaypoint(here);
            }else if(!HasApexFlag(ApexBadge))waypoint=new StoryWaypoint(ApexClerk,"Speak with Lift Clerk Sella");
            else if(!HasApexFlag(ApexRegister))waypoint=new StoryWaypoint(ApexObservatory,"Copy the Crown feed register");
            else if(!HasApexFlag(ApexWitness))waypoint=new StoryWaypoint(ApexDockWatch,"Get the Dock Watch statement");
            else if(arcOne.veridiaApexOutcome==0)waypoint=new StoryWaypoint(ApexBoardroom,"Decide how to protect the night shift");
            else waypoint=new StoryWaypoint(ApexDockWatch,"Confirm the first shift is safe");
            return true;
        }

        void OpenApexDialogue(ApexTalk talk)
        {
            ironPreview=IronEnding.None;
            apexTalk=talk;
            apexQuestion=-1;
            SetStoryScreen(Screen.ApexTalk);
        }
        void CloseApexDialogue()
        {
            apexTalk=ApexTalk.None;
            apexQuestion=-1;
            SetStoryScreen(Screen.Play);
        }
        string ApexOpening()=>apexTalk switch {
            ApexTalk.Clerk=>HasApexFlag(ApexBadge)?"Sella: The seal is valid. Take the east walk to the observatory. The Dock Watch has the original boarding tally.":
                ApexIsDirectorate?"Sella: Your Directorate writ gets you past the lift. The roster is a different matter. If you put it on my desk, I can sponsor a second seal.":
                "Sella: Marrow promised a list of names, not another broken gauge. Show me the roster and I'll risk stamping you in.",
            ApexTalk.Watch=>arcOne.veridiaApexOutcome==ApexEvacuate?"Iven: The cutter is away. Nobody called the names over the speaking pipes.":
                arcOne.veridiaApexOutcome==ApexAudit?"Iven: We read the names at the gate. The inspectors couldn't pretend there was nobody in the bunks.":
                HasApexFlag(ApexWitness)?"Iven: You have my tally. Don't put it in the same drawer as the other missing signatures.":
                "Iven: I checked eighteen workers onto the lower dock. Their return slips are blank. The feed registrar calls that a rounding error.",
            ApexTalk.Boardroom=>arcOne.veridiaApexOutcome==ApexEvacuate?"The desk shows the feed on emergency cells. The outbound cutter sailed under an ordinary freight code.":
                arcOne.veridiaApexOutcome==ApexAudit?"The desk shows the feed on emergency cells. The evidence went to the public hearing and copies are posted in the Ring.":
                ApexCaseComplete?"The register and tally agree. Isolate the workers' feed and keep the Crown aloft on emergency cells. Choose how the shift gets out.":
                "The desk needs a copied feed register and a witness tally before it will release the workers' line.",
            _=>""
        };
        string ApexAsk(int question)=>apexTalk switch {
            ApexTalk.Clerk=>question==0?"What is in the feed register?":"What does my route change?",
            ApexTalk.Watch=>question==0?"What happened to the night shift?":"Can the Crown stay aloft?",
            _=>question==0?"What does the cutter route do?":"What does the public audit do?"
        };
        string ApexAnswer(int question)=>apexTalk switch {
            ApexTalk.Clerk=>question==0?"Sella: The register names who approved each pressure transfer. The board calls the entries maintenance, but the hour stamps give the lie away.":
                ApexIsDirectorate?"Sella: Your writ leaves a paper trail. Use it to make the higher clerks acknowledge the evidence; you still choose where to send the workers.":
                "Sella: Marrow's courier knows the unlisted berths. I can get you a legitimate seal; nobody can claim the copied register was stolen.",
            ApexTalk.Watch=>question==0?"Iven: The slips mark them as returning passengers. Then somebody transferred their numbers onto the furnace intake schedule.":
                "Iven: For a time. The reserve cells can lift us while the shift leaves. Someone will still have to decide what the Spire runs on afterward.",
            _=>question==0?"Put the roster under a freight cipher and use Marrow's service cutter. Safer for the shift tonight; the Conclave can still deny what happened.":
                "Send the tally and register to the auditors and the Ring notice boards. The shift gains named protection, but witnesses must stand behind their testimony."
        };

        void DrawApexDialogue()
        {
            if(apexTalk==ApexTalk.None)return;
            if(apexTalk>=ApexTalk.Scholar){DrawIronDialogue();return;}
            AelDialog(830,586,out float x,out float y);
            AelLabel(x+28,y+16,775,28,"VERIDIA   /   GILDED APEX",14,aelGold,true);
            string title=apexTalk==ApexTalk.Clerk?"Lift Clerk Sella":apexTalk==ApexTalk.Watch?"Dock Watch Iven":"Conclave routing desk";
            AelLabel(x+28,y+50,775,51,title,33,aelBone,true);
            AelLabel(x+28,y+114,775,117,apexQuestion<0?ApexOpening():ApexAnswer(apexQuestion),19,aelBone);
            AelFill(x+28,y+232,776,1,aelBorder);
            for(int i=0;i<2;i++){
                if(AelAction(x+28,y+249+i*44,776,38,ApexAsk(i),apexQuestion==i)){
                    apexQuestion=apexQuestion==i?-1:i;
                    return;
                }
            }
            if(apexTalk==ApexTalk.Clerk&&!HasApexFlag(ApexBadge)){
                if(AelAction(x+28,y+369,776,47,ApexIsDirectorate?"Submit the roster with the Directorate writ":"Present Marrow's roster and request the second seal",true)){StampApexBadge();return;}
            }else if(apexTalk==ApexTalk.Watch){
                if(arcOne.veridiaApexOutcome!=0&&!HasApexFlag(ApexDispatch)){
                    if(AelAction(x+28,y+369,776,48,"Confirm the first shift is safe",true)){ConfirmApexDispatch();return;}
                }else if(HasApexFlag(ApexBadge)&&!HasApexFlag(ApexWitness)){
                    if(AelAction(x+28,y+369,776,48,"Take a signed copy of the boarding tally",true)){GatherApexWitness();return;}
                }
            }else if(apexTalk==ApexTalk.Boardroom&&arcOne.veridiaApexOutcome==0&&ApexCaseComplete){
                if(AelAction(x+28,y+359,776,46,"Isolate the feed and send the workers on Marrow's cutter",true)){ResolveApexOutcome(ApexEvacuate);return;}
                if(AelAction(x+28,y+418,776,46,"Isolate the feed and publish the evidence with the auditors",false)){ResolveApexOutcome(ApexAudit);return;}
            }
            if(AelAction(x+28,y+519,776,38,"Leave without acting  [Esc]"))CloseApexDialogue();
        }
        void StampApexBadge(){
            if(screen!=Screen.ApexTalk||apexTalk!=ApexTalk.Clerk||!ApexAccessible||HasApexFlag(ApexBadge))return;
            CloseApexDialogue();
            SetApexFlag(ApexBadge,"Sella stamps the roster. The observatory register and the Dock Watch are now available.");
        }
        void GatherApexWitness(){
            if(screen!=Screen.ApexTalk||apexTalk!=ApexTalk.Watch||!HasApexFlag(ApexBadge)||HasApexFlag(ApexWitness))return;
            CloseApexDialogue();
            SetApexFlag(ApexWitness,"Iven signed a copy of the boarding tally. Use it with the feed register at the routing desk.");
        }
        void ResolveApexOutcome(int outcome){
            if(screen!=Screen.ApexTalk||apexTalk!=ApexTalk.Boardroom||!ApexCaseComplete||arcOne.veridiaApexOutcome!=0||
                (outcome!=ApexEvacuate&&outcome!=ApexAudit))return;
            arcOne.veridiaApexOutcome=outcome;
            RefreshApexDispatch();
            CloseApexDialogue();SaveWorld();
            StoryNote(outcome==ApexEvacuate?
                "Emergency cells engaged. Marrow's cutter has a clear berth; check in with Iven.":
                "Emergency cells engaged. Copies are on their way to the Ring; confirm the escort with Iven.");
        }
        void ConfirmApexDispatch(){
            if(screen!=Screen.ApexTalk||apexTalk!=ApexTalk.Watch||arcOne.veridiaApexOutcome==0||HasApexFlag(ApexDispatch))return;
            CloseApexDialogue();
            SetApexFlag(ApexDispatch,arcOne.veridiaApexOutcome==ApexEvacuate?
                "Gilded Apex complete. All eighteen workers are aboard Marrow's cutter.":
                "Gilded Apex complete. All eighteen workers reached the protected dock; the evidence is public.");
            RefreshApexDispatch();
            RefreshIronCourt();
            StoryNote("The first shift is safe. Find Scholar Mira at the East Lookout across the bridges.");
        }
    }
}
