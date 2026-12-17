namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    readonly struct CivicDialogueTopic {
        internal readonly string Question,Answer;
        internal CivicDialogueTopic(string question,string answer){Question=question;Answer=answer;}
    }
    sealed class BrassConversation {
        internal readonly string Speaker;
        internal readonly CivicDialogueTopic[] Topics;
        internal BrassConversation(string speaker,params CivicDialogueTopic[] topics){Speaker=speaker;Topics=topics;}
    }
    int brassQuestion=-1,civicStoryQuestion=-1,vaelenQuestion=-1;
    static string DialogueQuote(string text)=>"\""+text+"\"";

    static readonly CivicDialogueTopic[] VaelenQuestions={
        new("Why did you raid Ashward?","The Choir told us the Basin was keeping warmth from settlements that went cold. I brought them across the bridge. When I saw who was holding the lanterns, it was too late to pretend they were soldiers."),
        new("How did you come back?","I thought the roots would pull me under. Instead they held me and kept repeating the last thing you did to me. I learned to brace against it. I don't know what the roots wanted in return.")
    };
    static readonly CivicDialogueTopic[] LarkQuestions={
        new("What is Charterlight for?","We train people who have to use their gifts in public: in markets, kitchens, and infirmaries. Visit Star Court if you'd rather start by practicing. You don't need to enroll to cross its threshold."),
        new("Where should a newcomer start?","Find the course timetable. Foundations teaches control, the garden teaches how to mend, and the archives tell you what Solvath remembers. Each room rings its own bell.")
    };
    static readonly CivicDialogueTopic[] RookQuestions={
        new("What makes a Tether different?","You're shaping a force already there. A good Tether starts with noticing where it wants to go; the hand gesture is the last part, not the first."),
        new("Where can I practice safely?","Star Court has practice pins, not spectators. Stand where you can see the whole court and test one cast at a time. That's how to tell whether you're aiming or merely getting lucky.")
    };
    static readonly CivicDialogueTopic[] ValeQuestions={
        new("What is growing at this height?","Moss keeps the rain that slips off the slate; the alder roots share it. Take only the leaves you came for. Nobody can brew root medicine from a dead tree."),
        new("What is a remedy lesson like?","We'll learn to find the hurt before trying to fix it. If nothing seems to happen after you cast, pay attention to the person, not the light.")
    };
    static readonly CivicDialogueTopic[] LinQuestions={
        new("What happened when the Spires cracked?","All five cracked the same night. That's where the reliable records end. One Ashward page remembers the cold by the number of households that kept their fires lit."),
        new("What should I look for on the road?","Look for ledgers and bell records where people stopped to rest. A map shows where a road went; a list of names can tell you why people kept it open.")
    };
    static readonly CivicDialogueTopic[] MirelQuestions={
        new("Can I learn outside the academy?","Anyone can learn from a book they can safely read. There are field grimoires in wilderness caches. The academy teaches its own lessons, but it doesn't own every spell."),
        new("Why does casting tire me out?","When you're tense, you try to hold everything in at once. Let the Tether go after the cast. Leave yourself enough breath to move if it misses.")
    };
    static CivicDialogueTopic[] CivicTopicsFor(CivicJob job)=>job switch {
        CivicJob.Headmaster=>LarkQuestions,CivicJob.Foundations=>RookQuestions,CivicJob.Herbs=>ValeQuestions,
        CivicJob.History=>LinQuestions,CivicJob.Mage=>MirelQuestions,_=>null
    };

    // Indexed by BrassDialogue. Asking questions only changes the selected paragraph;
    // the original ResolveBrassDialogue remains the sole writer of route and evidence.
    static readonly BrassConversation[] BrassConversations={
        new("Inspector Kaelen, the Iron Auditor",
            new CivicDialogueTopic("Why did you shoot down my skiff?","The watch saw an unregistered hull over a live furnace catchment. I signed the impound order, not the firing order. I won't pretend there's much comfort in that distinction."),
            new CivicDialogueTopic("What does the writ let me do?","It names you as a worker, not a witness. Take it to the Foundry inspection foreman. It won't open the upper hoist; carry a reason for the Directorate to take an interest."),
            new CivicDialogueTopic("What are the towers over the trenches?","Platforms built on the side of the last standing Spire. The Foundry Ring casts the braces below; the Directorate counts them from the top. Both insist they're why it hasn't fallen.")),
        new("Old Ore Chute",
            new CivicDialogueTopic("Follow the painted route","Yellow union marks follow the old tram line beneath the inspection gallery. The handrail is missing at the first bend. Marrow's yard is beyond the turn."),
            new CivicDialogueTopic("Read the old shift tally","The tram hauled ore until inspectors moved work to the higher level. Names in the margins record who repaired the route after it stopped appearing on the official maps."),
            new CivicDialogueTopic("Check for a return path","The chute stays open. Follow the same marks back to the landing. The sign at its mouth lists no writ requirement.")),
        new("Foundry inspection foreman",
            new CivicDialogueTopic("Where does the lift go?","Up to the Foundry Ring. The pump house overlooks the lower road, and the Night Bunks sit beyond Shift Row. Don't mistake the maintenance steps for a second way into the Crown."),
            new CivicDialogueTopic("What would the Directorate review?","Something I can hand up without it coming straight back down. A copied Soul-Stoking manifest will do. Look by the old pump yard if you haven't found it."),
            new CivicDialogueTopic("What happens if I bring you the record?","I log it with the Directorate, not the union. You'll get hoist clearance. I can't promise what they'll do with the names on that page.")),
        new("Marrow, union steward",
            new CivicDialogueTopic("What are the scrappers trying to do?","There's another shift due before the siren. We want to get them out before the company crosses off anyone else. I have people willing to move; I need proof they're in danger."),
            new CivicDialogueTopic("Where should I look next?","Near the old pump yard. Look past the ore chute instead of queuing at the inspection gallery. Copy the names on the manifest, not just the totals."),
            new CivicDialogueTopic("Can the union get me home?","Yes. Help us with the record and you'll get the clearance you need, plus access to a service cutter back at the landing. It won't be pretty, but it'll stay in the air.")),
        new("Soul-Stoking manifest",
            new CivicDialogueTopic("Read the crossed-out entries","The same ink was used for the deficit totals and the lines through the workers' names. Their final shifts are counted. Their pay isn't."),
            new CivicDialogueTopic("Check the seal on the cover","The stamp is official, but the sign-off is missing. A witness could carry a copy to Marrow or the Foundry inspection foreman. Nothing here commits you to either route."),
            new CivicDialogueTopic("Read the margin beside the totals","In a second hand: Compare the amber figures at the pressure gauge. Do not file with the wage sheets. The words pressure gauge are underlined twice."))
    };

    static string BrassOpening(BrassDialogue topic,bool evidence,int route){
        bool allied=route>=4;
        switch(topic){
            case BrassDialogue.Kaelen:return "Our watch brought you down. By charter the wreck is impounded. If you mean to go further on the Crown's roads, I can issue you a work writ.";
            case BrassDialogue.TrenchGate:return "The old tram dips below the inspection gallery. Someone keeps repainting the yellow marks, even though the Conclave struck the route off its charts.";
            case BrassDialogue.Foreman:return allied?
                (route==4?"You've got a stamped clearance all right. I won't ask who signed it; stay clear of the crews crossing the rails.":"The Directorate filed your record. The hoist is open. Watch for the service crews crossing the rails."):
                evidence?"That's a proper copy. Hand it over and I'll file it with the Directorate and clear the hoist.":
                "The Ring is still under guard. A writ gets you through the inspection gallery. Proof of shortages is worth more than a writ.";
            case BrassDialogue.Marrow:return allied?
                (route==5?"I hear the Directorate has your copy. You can get inside now; that puts you close enough to see whether anything actually changes.":"The hoist is open. You can leave from the landing or go up and see what the Ring has been doing with all that amber."):
                evidence?"You saw the names. Help us get the next crew out and I'll see that you get through the hoist. If you'd rather deal with the Directorate, take your copy to the foreman.":
                "They say it's an ore shortage. Find the manifest by the pump yard and see whose names they struck out. Come back when you've got a copy.";
            default:return evidence?"The record is already copied. A row of crossed-out names sits where the outbound payments should be.":
                "Inbound: amber vessels and slag. Outbound: miners who haven't come home. Their names have been crossed out, not paid.";
        }
    }
    static string BrassAnswer(BrassDialogue topic,int index,bool evidence,bool allied){
        if(topic==BrassDialogue.Marrow&&index==1&&evidence)return allied?
            "Take the hoist. Start with the pressure gauge in the pump house, then compare what you find with the roster in the Night Bunks.":
            "You have the right copy. It's your decision who gets to see it: the union here, or the Directorate through the foreman.";
        if(topic==BrassDialogue.Foreman&&index==1&&evidence)return allied?
            "You already have clearance. The next records are kept on the Ring itself. The pump house and Night Bunks aren't far apart.":
            "Yes, that copy is enough. Our file shows the missing workers as a shortfall. Your copy shows they had names.";
        return BrassConversations[(int)topic].Topics[index].Answer;
    }
    static string BrassProgressOption(BrassDialogue topic,int route,bool evidence)=>topic switch {
        BrassDialogue.Kaelen when route<2=>"Take the inspection writ",
        BrassDialogue.TrenchGate when route<3=>"Choose the scrappers' route",
        BrassDialogue.Ledger when !evidence=>"Copy the Soul-Stoking record",
        BrassDialogue.Marrow when evidence&&route<4=>"Agree to help the scrappers",
        BrassDialogue.Foreman when evidence&&route<4=>"Give the manifest to the Directorate",
        _=>null
    };
 }
}
