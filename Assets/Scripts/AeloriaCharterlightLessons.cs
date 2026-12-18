using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        readonly float[] charterTargetPulse=new float[3];
        Vector3 charterOldDart;
        float charterDartLife;
        static readonly string[] charterRoomNames={"Foundation Hall","Glass Conservatory","Archivum"};
        static readonly Vector3 CharterlightOldRegistry=new(479,.12f,729);
        static readonly Vector3 CharterlightOldDesk=new(486,.12f,730);

        void BuildCharterInterior(SolvathMesh b,int kind,Vector3 c,float hx,float hz)
        {
            Vector3 P(float x,float y,float z)=>c+new Vector3(x,y,z);
            void Prop(string what,int pigment,Vector3 p,Vector3 size)
            {
                b.Box(pigment,p,size,Quaternion.identity);
                CharterCollider("Charterlight / "+what,p,size);
            }
            void Table(float x,float z,float wide,float depth)
            {
                Prop("wood table",77,P(x,.59f,z),new Vector3(wide,1.18f,depth));
                b.Box(65,P(x,1.17f,z),new Vector3(wide+.08f,.14f,depth+.085f),Quaternion.identity);
                for(int j=0;j<3;j++)
                    b.Box(j==1?49:74,P(x+(j-1)*Mathf.Min(.7f,wide/3),1.27f,z),new Vector3(.40f,.115f,.38f),Quaternion.Euler(0,j*13-11,0));
            }
            void Shelf(float x,float z)
            {
                Prop("bookcase",77,P(x,1.64f,z),new Vector3(2.6f,3.28f,.76f));
                bool face=z>0;
                for(int shelf=0;shelf<4;shelf++){
                    float h=.52f+shelf*.73f;
                    b.Box(63,P(x,h,z+(face?-.28f:.28f)),new Vector3(2.53f,.13f,.80f),Quaternion.identity);
                    for(int j=0;j<7;j++){
                        int ink=(j+shelf)%5==0?48:(j+shelf)%4==0?20:(j+shelf)%3==0?70:64;
                        b.Box(ink,P(x+(j-3)*.32f,h+.22f,z+(face?-.44f:.44f)),new Vector3(.27f,.34f+(j%3)*.067f,.19f),Quaternion.identity);
                    }
                }
            }
            foreach(int side in new[]{-1,1})
            {
                for(int j=0;j<3;j++){
                    var light=P(side*(hx-2.01f),1.72f,-hz+5.7f+j*(hz*.64f));
                    b.Gem(74,78,light,new Vector3(.31f,.31f,.32f),j);
                    b.Box(63,light-Vector3.up*.55f,new Vector3(.24f,1.0f,.21f),Quaternion.identity);
                    if(j==1)SolLight("Charterlight spill / reading lamp",light+Vector3.up*.85f,new Color(1,.66f,.44f),3.1f,8.3f,decorative:true);
                }
            }
            if(kind==1){
                for(int row=0;row<4;row++){
                    Table(-7.4f,-6+row*4.3f,5.5f,1.7f);Table(7.4f,-6+row*4.3f,5.5f,1.7f);
                }
                b.Disc(70,P(0,.057f,1),3.13f,3.13f,28);
                b.Disc(65,P(0,.07f,1),2.8f,2.8f,26);
                b.Gem(69,74,P(0,1.27f,5.9f),new Vector3(.77f,1.12f,.73f));
                Prop("teacher lectern",61,P(0,.48f,5.9f),new Vector3(1.42f,.96f,.94f));
                b.Box(48,P(0,4.08f,hz-.93f),new Vector3(5.4f,5.9f,.14f),Quaternion.identity);
                CharterBanner(b,P(0,7.9f,hz-1.02f),3.25f,4.7f,70);
            }else if(kind==2){
                foreach(int side in new[]{-1,1}){
                    for(int j=0;j<3;j++){Shelf(side*(3.9f+j*3),9);Shelf(side*(3.9f+j*3),-5);}
                    Table(side*7.6f,1.55f,3.64f,1.45f);
                }
                // Real 24-step gallery flight at east; keep the deck front flush with the final riser.
                const int steps=24;const float rise=.185f,run=.63f;
                for(int i=0;i<steps;i++){
                    float h=(i+1)*rise,z=-6+(i+.5f)*run;
                    Prop("archivum gallery stair",i%4==0?65:62,P(hx-2.05f,h*.5f,z),new Vector3(2.44f,h,run));
                }
                float start=-6+steps*run, finish=hz-.84f, y=steps*rise;
                Prop("walkable library gallery deck",61,P(0,y-.135f,(start+finish)*.5f),new Vector3(hx*2-1.3f,.27f,finish-start));
                Prop("gallery guard rail west span",65,P(-2.4f,y+.54f,start+.12f),new Vector3(hx*2-7.8f,1.07f,.14f));
                for(int j=-3;j<=3;j++){
                    b.Box(63,P(j*3.52f,y+.63f,start+.16f),new Vector3(.13f,1.25f,.16f),Quaternion.identity);
                    b.Box(j%2==0?70:35,P(j*3.22f,y+.88f,finish-.74f),new Vector3(2.95f,1.76f,1.06f),Quaternion.identity);
                }
                CivicSign("UPPER ARCHIVE WALK",P(hx-2.0f,2.48f,-7.4f),0,37);
            }else if(kind==3){
                foreach(int side in new[]{-1,1}){
                    for(int j=0;j<3;j++)Table(side*8.5f,-6.3f+j*5.25f,6.1f,2.1f);
                    b.Box(47,P(side*9.2f,4.13f,hz-.94f),new Vector3(4.5f,6.5f,.12f),Quaternion.identity);
                    CharterBanner(b,P(side*5.2f,7.4f,hz-.88f),2.2f,3.8f,70);
                }
                Prop("admissions desk",77,P(0,.5f,2.45f),new Vector3(3.15f,1.0f,.99f));
                b.Box(65,P(0,1.06f,2.45f),new Vector3(3.31f,.14f,1.04f),Quaternion.identity);
                b.Box(74,P(0,1.17f,2.37f),new Vector3(.57f,.15f,.37f),Quaternion.Euler(0,-16,0));
                CivicSign("ADMISSIONS AND CLASS HOURS",P(0,3.12f,3.10f),0,40);
            }else if(kind==4){
                for(int j=0;j<3;j++)
                {
                    var target=CharterlightDuelTargets[j];
                    b.Disc(61,target+Vector3.up*.025f,2.5f,2.5f,22);
                    b.Disc(74,target+Vector3.up*.032f,1.82f,1.82f,22);
                    b.Box(77,target+Vector3.up*.58f,new Vector3(.27f,1.1f,.27f),Quaternion.identity);
                    b.Box(63,target+Vector3.up*1.21f,new Vector3(1.13f,.87f,.24f),Quaternion.identity);
                    var dummy=new SolvathMesh();
                    dummy.Gem(70,74,Vector3.zero,new Vector3(.33f,.44f,.25f),j*.76f);
                    var visual=SolRender("Charterlight warded practice focus "+(j+1),dummy);
                    visual.SetParent(charterBuilt,false);visual.position=target+Vector3.up*1.25f+Vector3.back*.22f;
                    charterPracticePins.Add(visual);
                }
                for(int j=-1;j<=1;j++){
                    b.Box(70,P(j*13,0.08f,-4.5f),new Vector3(3.8f,.055f,.12f),Quaternion.identity);
                    b.Box(63,P(j*13,0.07f,-5.1f),new Vector3(4.3f,.04f,.23f),Quaternion.identity);
                }
                CivicSign("STAND BEHIND THE BRASS STRIPE",P(0,2.69f,-2.9f),0,38);
            }else if(kind==5){
                foreach(int s in new[]{-1,1})for(int row=0;row<4;row++){
                    float z=-7+row*4.56f,x=s*8.0f;
                    Prop("conservatory planting table",64,P(x,.41f,z),new Vector3(4.2f,.82f,2.34f));
                    for(int j=0;j<8;j++){
                        float a=x+(j%4-1.5f)*.90f,v=z+(j/4==0?-.48f:.48f);
                        b.Gem(j%3==0?20:21,j%2==0?74:22,P(a,1.05f,v),new Vector3(.39f,.56f+(j%4)*.11f,.37f),j*1.3f);
                        b.Tube(19,52,P(a,.85f,v),P(a+.06f,1.64f+(j%3)*.15f,v+.09f),.047f,.02f,4);
                    }
                }
                Table(0,4.15f,3.13f,1.22f);
                CivicSign("MOONFLOWER SHADING BENCH",P(0,2.95f,6.5f),0,38);
            }
            // Keep furniture by walls and desks, clear of the aisles, spell lanes and gallery stairs.
            void Seat(string use,float x,float z,float width)
            {
                Prop(use,77,P(x,.25f,z),new Vector3(width,.5f,.45f));
                b.Box(65,P(x,.51f,z),new Vector3(width+.035f,.14f,.59f),Quaternion.identity);
            }
            for(int s=-1;s<=1;s+=2){
                if(kind==1){
                    for(int row=0;row<4;row++)
                        Seat("scholars' lecture bench",s*7.4f,-7.55f+row*4.3f,4.95f);
                }else if(kind==2){
                    Seat("archive reading bench",s*7.6f,.31f,2.65f);
                    if(s<0){
                        Prop("archivist's accession chest",65,P(-hx+1.6f,.39f,1.8f),new Vector3(1.38f,.78f,2.24f));
                        for(int j=0;j<3;j++)
                            b.Box(j==0?74:63,P(-hx+1.65f,.87f,1.15f+j*.56f),new Vector3(.46f,.17f,.36f),Quaternion.identity);
                    }
                }else if(kind==3){
                    Seat("admissions queue bench",s*(hx-2.06f),-8.8f,1.52f);
                    Seat("admissions queue bench",s*(hx-2.06f),-6.6f,1.52f);
                    b.Box(47,P(s*2.1f,.065f,-5.3f),new Vector3(.16f,.036f,6.7f),Quaternion.identity);
                }else if(kind==4){
                    Seat("duelists' waiting bench",s*(hx-3.0f),-8.75f,3.16f);
                    Prop("practice equipment chest",63,P(s*(hx-1.72f),.4f,-5.95f),new Vector3(1.04f,.8f,1.52f));
                    b.Tube(62,74,P(s*(hx-1.36f),.02f,-5.7f),P(s*(hx-1.6f),2.14f,-5.6f),.061f,.044f,5);
                    b.Tube(62,74,P(s*(hx-1.33f),.02f,-6.2f),P(s*(hx-1.6f),1.87f,-6.1f),.06f,.038f,5);
                }else if(kind==5){
                    float x=s*(hx-1.62f);
                    Prop("conservatory potting supply shelf",65,P(x,.76f,3.75f),new Vector3(1.01f,1.52f,2.6f));
                    for(int j=0;j<4;j++){
                        float z=2.85f+j*.57f;
                        b.Tube(63,48,P(x,1.51f,z),P(x,1.87f,z),.127f,.198f,6);
                        b.Disc(19,P(x,1.85f,z),.173f,.173f,8);
                    }
                }
            }
        }

        void BuildCharterlightSpire()
        {
            var b=new SolvathMesh();
            var central=new Vector3(622,charterG,1168);
            void Tower(Vector3 p,float h,float r,float crest,int paint)
            {
                b.Tube(60,paint,p,p+Vector3.up*(h*.82f),r,r*.76f,8);
                b.Tube(61,65,p+Vector3.up*(h*.82f),p+Vector3.up*h,r*.76f,r*.80f,8);
                var peak=p+new Vector3(-.55f,h+crest,.25f);
                b.Tube(72,73,p+Vector3.up*h,peak,r*.80f,.04f,8);
                b.Gem(74,78,peak,new Vector3(.58f,1.36f,.52f));
                for(int j=0;j<4;j++){
                    float a=j*Mathf.PI*.5f;
                    var u=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    CharterLancet(b,p+u*(r*.80f)+Vector3.up*(h*.62f),Quaternion.Euler(0,a*Mathf.Rad2Deg+180,0),r*.26f,h*.149f,74);
                }
                CharterCollider("Charterlight belfry solid stem",p+Vector3.up*(h*.43f),new Vector3(r*1.37f,h*.86f,r*1.37f));
            }
            Tower(central,30,5.9f,13.8f,62);
            Tower(new Vector3(568,charterG,1171),21.4f,4.8f,8.8f,61);
            Tower(new Vector3(614,charterG,1161),18.4f,3.7f,7.4f,63);
            Tower(new Vector3(520,charterG,1136),17.1f,4.2f,8.4f,61);
            Tower(new Vector3(663,charterG,1141),23.2f,3.5f,8.0f,62);
            for(int i=-1;i<=1;i+=2){
                CharterBar(b,63,central+new Vector3(i*3.1f,10,3.5f),central+new Vector3(i*9.1f,5.5f,5.13f),.89f,.91f);
                b.Gem(69,74,central+new Vector3(i*6.1f,8.4f,4.8f),new Vector3(.54f,1.25f,.61f));
            }
            CharterRender("Charterlight original Star Bell and offset tower silhouette",b);
        }

        static bool CharterNear(Vector3 a,Vector3 b,float r) => Mathf.Abs(a.y-b.y)<2.35f&&FlatDistance(a,b)<r;

        bool TryCharterlightContext(Vector3 p,bool interact)
        {
            if(!InCharterlightCampusXZ(p.x,p.z))
            {
                if(!CharterNear(p,CharterlightOldRegistry,2.24f)&&!CharterNear(p,CharterlightOldDesk,3.04f))return false;
                nearbyText=InteractHint("Charterlight registry / directions to the hill campus");
                if(interact)OpenCharterlightBoard();
                return true;
            }
            if(CharterNear(p,CharterlightRegistrar,2.9f))
            {
                nearbyText=InteractHint("Read the timetable or enroll at Charterlight");
                if(interact)OpenCharterlightBoard();
                return true;
            }
            for(int i=0;i<CharterlightClassrooms.Length;i++)
            {
                if(!CharterNear(p,CharterlightClassrooms[i],3.03f))continue;
                bool open=CivicCourseOpen(i);
                nearbyText=InteractHint(civic.enrolled?(open?"Attend "+civicCourses[i].name:"Wait for "+civicCourses[i].name):
                    "Classes require free enrollment at the Charter Hall desk");
                if(!interact)return true;
                if(HorseMounted){StoryNote("Dismount before entering class.");return true;}
                if(!civic.enrolled){StoryNote("Enroll free at the Charter Hall desk, in the middle of campus.");return true;}
                if(!open){WaitCivicCourse(i);StoryNote("The school bell rings. Use this desk again to attend.");return true;}
                civicTalk=null;civicBoard=false;
                if(AttendCivicCourse(i))SetStoryScreen(Screen.Civic);
                return true;
            }
            for(int i=0;i<CharterlightRuneTablets.Length;i++)
            {
                if(!CharterNear(p,CharterlightRuneTablets[i]+Vector3.back*1.12f,2.55f))continue;
                bool credit=(civic.lessons&(1<<i))!=0,done=true;
                foreach(int spell in SchoolLessonSpells[i])if(!SchoolSpellKnown(spell))done=false;
                nearbyText=InteractHint(done?"Review the known runes":!credit?"Earn the matching class credit first":"Practice the tablet's rune sequence");
                if(!interact)return true;
                if(HorseMounted){StoryNote("Dismount before working with the tablet.");return true;}
                if(done){schoolBookPeek=4;StoryNote("Runes already known. Try them on the Dueling Gallery's practice foci.");}
                else if(!credit)StoryNote("First pass "+civicCourses[i].name+" at "+charterRoomNames[i]+".");
                else if(NextSchoolLesson()!=i)StoryNote("Work through the earlier unlearned rune tablets, from left to right.");
                else TeachSolvathMagic();
                return true;
            }
            var duel=new Vector3(544,32.13f,1193.3f);
            if(CharterNear(p,duel,3.05f))
            {
                nearbyText=InteractHint("Read the Charterlight focus drill rules");
                if(interact)StoryNote(SchoolSpellKnown(0)?"Use Cinder Dart to hit all three different foci. Each completed set grants one stat point; repeat to earn more.":
                    "Pass Foundations, then use the first rune tablet in Star Court to learn Cinder Dart.");
                return true;
            }
            return false;
        }

        void OpenCharterlightBoard()
        {
            if(HorseMounted){StoryNote("Dismount to read the Charterlight notice.");return;}
            civicTalk=null;civicBoard=true;civicQuiz=-1;civicReply="";
            SetStoryScreen(Screen.Civic);
        }

        void DrawCharterlightTimetable(float x,float y)
        {
            bool campus=walker&&InCharterlightCampusXZ(walker.position.x,walker.position.z);
            if(!campus)
            {
                AelLabel(x+27,y+153,690,39,"Charterlight Town Registry",25,aelGold,true);
                AelLabel(x+27,y+205,682,93,
                    "Classes moved to the hill campus. Follow Crown Lantern Road uphill, then turn east of Crown Keep onto the bronze-marked Charterlight Way. Cross the North Postern and walk to the Academy Gate.",18,aelBone);
                AelLabel(x+27,y+321,669,48,"No story progress or enrollment is required to enter the grounds.",16,aelDull,true);
                AelLabel(x+27,y+380,670,46,"Admissions are in Charter Hall. Rune practice is in Star Court, behind the lecture wings.",17,aelDull);
                return;
            }
            bool atDesk=CharterNear(walker.position,CharterlightRegistrar,3.45f);
            AelLabel(x+27,y+150,438,54,civic.enrolled?"You are enrolled. Attend each lesson at its room, then practice in Star Court.":"Enrollment is free at the Charter Hall desk.",17,aelBone);
            if(!civic.enrolled&&atDesk&&AelAction(x+481,y+153,228,42,"Enroll at Charterlight",true))EnrollCivic();
            for(int i=0;i<civicCourses.Length;i++)
            {
                var course=civicCourses[i];float row=y+215+i*75;
                AelLabel(x+27,row,440,27,$"{(int)course.starts:00}:00   /   {course.name}",19,aelBone,true);
                AelLabel(x+28,row+28,437,29,charterRoomNames[i]+(((civic.lessons&(1<<i))!=0)?"   /   CREDIT EARNED":""),15,aelDull,true);
                bool open=CivicCourseOpen(i);
                if(open)AelLabel(x+478,row+7,228,33,"In session / walk there",15,aelGold,true);
                else if(AelAction(x+478,row+3,230,44,"Wait for the bell",false,civic.enrolled))WaitCivicCourse(i);
            }
        }

        bool RedirectCharterlightTownLecturer(float x,float y,CivicJob job)
        {
            if(job!=CivicJob.Headmaster&&job!=CivicJob.Foundations&&job!=CivicJob.Herbs&&job!=CivicJob.History)return false;
            if(walker&&InCharterlightCampusXZ(walker.position.x,walker.position.z))return false;
            AelLabel(x+26,y+268,667,49,"The hill campus is open. Admissions and lessons are no longer held at the town registry.",17,aelDull,true);
            if(AelAction(x+27,y+334,337,46,"Read route to Charterlight")){civicBoard=true;civicReply="";}
            return true;
        }

        void TickCharterlightCampus(float dt)
        {
            bool inside=walker&&screen==Screen.Play&&InCharterlightCampusXZ(walker.position.x,walker.position.z);
            if(!inside){charterDartLife=0;return;}
            // The global Civic clock is shared with the ridge; never skip the night here.
            for(int i=0;i<charterPracticePins.Count;i++){
                charterTargetPulse[i]=Mathf.Max(0,charterTargetPulse[i]-dt);
                var pin=charterPracticePins[i];
                if(pin)pin.localScale=Vector3.one*(1+Mathf.SmoothStep(0,.78f,charterTargetPulse[i]));
            }
            if(schoolDartLeft>0){
                Vector3 last=charterDartLife>=schoolDartLeft&&charterDartLife>0?charterOldDart:schoolDartPosition;
                Vector3 delta=schoolDartPosition-last;
                for(int i=0;i<CharterlightDuelTargets.Length;i++){
                    if(charterTargetPulse[i]>.39f)continue;
                    Vector3 center=CharterlightDuelTargets[i]+Vector3.up*1.2f;
                    float t=Vector3.Dot(center-last,delta)/Mathf.Max(.00001f,delta.sqrMagnitude);
                    if((Vector3.Lerp(last,schoolDartPosition,Mathf.Clamp01(t))-center).sqrMagnitude>1.24f*1.24f)continue;
                    charterTargetPulse[i]=.60f;
                    schoolDartLeft=0;
                    SchoolImpact(0,center,false);
                    StoryNote(RecordGearDrill(i)?"Charterlight drill complete: +1 stat point.":"Practice focus "+(i+1)+" rings true. Drill "+GearDrillCount+" / 3.");
                    break;
                }
            }
            charterDartLife=schoolDartLeft;charterOldDart=schoolDartPosition;
        }

        void TickCharterlightLight()
        {
            if(!storyCamera||!walker)return;
            bool inside=screen!=Screen.Title&&screen!=Screen.Intro&&InCharterlightCampusXZ(walker.position.x,walker.position.z);
            if(inside)
            {
                if(!charterLightOn){charterLightOn=true;charterPrevFar=storyCamera.farClipPlane;
                    charterPrevFog=RenderSettings.fogColor;charterPrevFogStart=RenderSettings.fogStartDistance;charterPrevFogEnd=RenderSettings.fogEndDistance;}
                storyCamera.farClipPlane=470;
                RenderSettings.fogColor=new Color(.183f,.22f,.286f);
                RenderSettings.fogStartDistance=58;RenderSettings.fogEndDistance=281;
            }
            else if(charterLightOn)
            {
                charterLightOn=false;storyCamera.farClipPlane=charterPrevFar;
                if(Mathf.Abs(RenderSettings.fogEndDistance-281)<.6f){
                    RenderSettings.fogColor=charterPrevFog;RenderSettings.fogStartDistance=charterPrevFogStart;
                    RenderSettings.fogEndDistance=charterPrevFogEnd;}
            }
        }
    }
}
