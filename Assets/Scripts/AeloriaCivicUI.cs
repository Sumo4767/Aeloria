using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    string CivicTime()=>Mathf.FloorToInt(CivicHour).ToString("00")+":"+Mathf.FloorToInt((CivicHour%1)*60).ToString("00");
    int CivicCreditCount()=>((civic.lessons&1)!=0?1:0)+((civic.lessons&2)!=0?1:0)+((civic.lessons&4)!=0?1:0);
    void DrawSolvathCivic(){
        AelFill(0,0,aelW,aelH,new Color(.014f,.016f,.025f,.49f));
        float x=aelW*.5f-373,y=aelH*.5f-276;
        AelFrame(x,y,746,552,aelPlate);
        bool academy=civicBoard||civicQuiz>=0;
        string subject=academy?(walker&&InCharterlightCampusXZ(walker.position.x,walker.position.z)?"Charterlight Academy":"Charterlight Town Registry"):civicTalk?.name??"Solvath";
        string corner=academy?"S O L V A T H  /  A C A D E M Y":"S O L V A T H  /  L O W E R  W A R D S";
        AelLabel(x+25,y+15,527,23,corner,13,aelGold,true);
        AelLabel(x+22,y+43,657,54,subject,33,aelBone,true);
        if(AelAction(x+598,y+19,120,36,"Esc  Close")){CloseCivic();return;}
        AelLabel(x+26,y+103,690,31,academy?"ENROLLMENT   /   CLASSES   /   CREDITS":
            (civicTalk==null?"":civicTalk.trade+"   /   "+civicTalk.home),14,aelDull,true);
        AelFill(x+25,y+141,695,1,aelBorder);

        if(civicQuiz>=0)DrawCivicQuiz(x,y);
        else if(civicBoard)DrawCivicTimetable(x,y);
        else if(civicTalk!=null){DrawCivicConversation(x,y,civicTalk);DrawAeloriaGearOffer(x+27,y+411,civicTalk);}

        if(!string.IsNullOrEmpty(civicReply))
            AelLabel(x+27,y+462,687,52,civicReply,17,aelGold);
        AelLabel(x+27,y+518,694,23,$"DAY {civic.day}   /   {CivicTime()}   /   {civic.marks} GUILD MARKS   /   {CivicCreditCount()} OF 3 CREDITS",13,aelDull,true);
    }
    void DrawCivicTimetable(float x,float y)=>DrawCharterlightTimetable(x,y);
    void DrawCivicQuiz(float x,float y){
        var lesson=civicCourses[civicQuiz];
        AelLabel(x+26,y+151,693,35,lesson.name+"  /  "+lesson.professor,19,aelGold,true);
        AelLabel(x+26,y+190,694,79,lesson.lecture,19,aelBone);
        AelLabel(x+26,y+276,692,36,lesson.question,18,aelBone,true);
        for(int i=0;i<lesson.answers.Length;i++)
            if(AelAction(x+26,y+324+i*44,692,39,lesson.answers[i])){AnswerCivicCourse(i);return;}
    }
    void DrawCivicConversation(float x,float y,CivicWalker p){
        CivicDialogueTopic[] topics=CivicTopicsFor(p.job);
        bool inCampus=walker&&InCharterlightCampusXZ(walker.position.x,walker.position.z);
        bool lecture=p.job==CivicJob.Headmaster||p.job==CivicJob.Foundations||p.job==CivicJob.Herbs||p.job==CivicJob.History;
        bool showAnswer=topics!=null&&civicStoryQuestion>=0&&civicStoryQuestion<topics.Length;
        string statement=showAnswer?topics[civicStoryQuestion].Answer:p.line;
        AelLabel(x+25,y+158,695,112,DialogueQuote(statement),showAnswer?19:23,aelBone);
        if(topics!=null){
            float at=lecture&&!inCampus?389:352;
            for(int i=0;i<topics.Length;i++){
                float column=i==0?x+27:x+381;
                if(AelAction(column,y+at,337,38,topics[i].Question,civicStoryQuestion==i)){
                    civicStoryQuestion=civicStoryQuestion==i?-1:i;civicReply="";return;
                }
            }
        }
        CivicJob job=p.job;
        if(RedirectCharterlightTownLecturer(x,y,job))return;
        if(job==CivicJob.Headmaster){
            if(AelAction(x+27,y+286,332,50,civic.enrolled?"Enrollment confirmed":"Enroll at Charterlight",true,!civic.enrolled))EnrollCivic();
            if(AelAction(x+381,y+286,337,50,"Open class timetable")){civicBoard=true;civicReply="";}
        }
        else if(job==CivicJob.Foundations||job==CivicJob.Herbs||job==CivicJob.History){
            int lesson=(int)job-(int)CivicJob.Foundations;
            bool open=CivicCourseOpen(lesson);
            string title=!civic.enrolled?"Enroll with the headmaster first":open?"Attend "+civicCourses[lesson].name:"Wait until the lesson";
            if(AelAction(x+27,y+286,450,48,title,open,civic.enrolled)){
                if(open)AttendCivicCourse(lesson);else WaitCivicCourse(lesson);
            }
            if(AelAction(x+491,y+286,226,48,"Read timetable")){civicBoard=true;civicReply="";}
        }
        else if(job==CivicJob.Smith){
            if(AelAction(x+27,y+286,444,49,"Fit a padded travel wrap  /  2 marks",false,civic.marks>=2&&hp<MaxHealth))CivicPurchase(2,32);
            if(AelAction(x+27,y+348,444,49,"Ask how the forge keeps time"))civicReply="“Three strikes means a delivery. Two means hot coals. One means my apprentice is bored.”";
        }
        else if(job==CivicJob.Mage){
            if(AelAction(x+27,y+286,476,49,"Take a grounding breath")){
                energy=100;civicReply="Mirel's quiet lesson restores Tether energy. Charterlight practice moved to Star Court at the northern hill campus.";
            }
        }
        else if(job==CivicJob.Food){
            if(AelAction(x+27,y+286,427,49,"Buy a hot bun  /  1 mark",false,civic.marks>=1&&hp<MaxHealth))CivicPurchase(1,22);
            if(AelAction(x+27,y+348,427,49,"Ask what came out of the oven"))civicReply="“Poppyseed rolls. That one is uneven because I put the most filling in it.”";
        }
        else if(job==CivicJob.Parent&&p.favorBit!=0){
            bool helped=(civic.favors&p.favorBit)!=0;
            if(AelAction(x+27,y+286,427,49,helped?"Already helped":"Lend them a hand",false,!helped))CivicFavor(p);
        }
        else {
            if(AelAction(x+27,y+286,427,49,job==CivicJob.Child?"Hear about their afternoon":"Ask what's good in Solvath"))
                civicReply=job==CivicJob.Child?"“After the bell we get to draw on the stones. Not on the doors, though.”":
                    "“The fountain's always busiest just after lunch. Bring a seat and you'll make a friend.”";
        }
    }
 }
}
