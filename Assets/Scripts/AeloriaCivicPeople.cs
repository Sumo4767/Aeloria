using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    [Serializable] sealed class CivicChronicle {
        public float hour=8.6f;
        public int day=1,marks,lessons,favors;
        public bool enrolled,gateReturn;
    }
    enum CivicJob { Resident,Child,Parent,Food,Smith,Mage,Headmaster,Foundations,Herbs,History }
    sealed class CivicWalker {
        public string name,trade,home,line;
        public CivicJob job;
        public int route,leg,art,favorBit;
        public float u,hold,pace,height,phase;
        public Vector2 position;
        public bool walking;
        public CivicWalker familyLeader,familyChild;
    }
    sealed class CivicCourse {
        public string name,professor,lecture,question;
        public string[] answers;
        public int correct;
        public float starts;
        public CivicCourse(string name,string professor,float starts,string lecture,string question,int correct,params string[] answers){
            this.name=name;this.professor=professor;this.starts=starts;this.lecture=lecture;
            this.question=question;this.correct=correct;this.answers=answers;
        }
    }
    static readonly CivicCourse[] civicCourses={
        new("Tether Foundations","Professor Iven Rook",9,
            "A tether is a connection, not a command. Watch what changes when you give it slack: a caught thing can settle rather than snap.",
            "What do you give a strained tether?",1,"More weight","A little slack","A second knot"),
        new("Garden Remedies","Professor Senna Vale",13,
            "A bruised moonflower stores its scent in the petals. A bruised stem turns bitter. Dry the petals in shade, not on the forge.",
            "Where should moonflower petals dry?",2,"On the forge","In a sealed jar","In the shade"),
        new("Living City Records","Professor Daro Lin",16,
            "The oldest ward ledger lists the name of every keeper who left a public lantern burning. The names are a map of neighbors, not a list of rulers.",
            "Whose names are in the lantern ledger?",0,"Lantern keepers","Crown guards","The original kings")
    };
    static readonly Vector2[][] civicRoutes={
        new Vector2[]{new(-3.1f,-24),new(3.1f,-22),new(3.4f,-13),new(-3.4f,-11),new(-3.8f,-17)}, // coach lane
        new Vector2[]{new(-21,-5.1f),new(-14,-7.1f),new(-7,-4.9f),new(-6,3.9f),new(-15,6.5f),new(-21,4.7f)}, // market
        new Vector2[]{new(10,-12),new(17,-13.1f),new(22,-9),new(21,-2),new(12,-1)}, // homes
        new Vector2[]{new(-4.1f,8.3f),new(4.6f,8.4f),new(4.8f,15.8f),new(-4.7f,17),new(-5.1f,12)}, // fountain
        new Vector2[]{new(14.2f,13.4f),new(20.2f,14.6f),new(31.7f,14.5f),new(31.6f,25.4f),new(22.4f,26.1f),new(15,22.8f)}, // academy
        new Vector2[]{new(-19,14),new(-8.4f,15.6f),new(-5.3f,22.9f),new(-11.6f,24),new(-19.5f,22.2f)}, // lantern walk
        new Vector2[]{new(6,-10),new(7.1f,-3),new(8.1f,6),new(12.1f,9),new(12,-1)}, // cross street
        new Vector2[]{new(-9.1f,12),new(-6.9f,7),new(-5.1f,4),new(-6.7f,-1),new(-10.2f,3),new(-9.1f,10)} // bakery runners
    };
    static readonly string[] civicHomes={"Coach Lane","Embermarket","Larkhomes","Gate Square","Charterlight Academy","Lantern Walk","Plover Street","Embermarket"};
    static readonly string[] civicFirst={"Miri","Tess","Pell","Sami","Rufus","Ilya","Bess","Hollis","Enna","Faro","Kess","Maia",
        "Ira","Oswin","Ciel","Jules","Marin","Nell","Asta","Gian","Tarin","Venn","Vera","Oli","Kira","Rami","Fenna","Briar","Edan","Tillo",
        "Isla","Cato","Luz","Beck","Mila","Ari","Oria","Leto","Nima","Kes"};
    static readonly string[] civicLast={"Bramble","Flint","Rowan","Vale","Birch","Hearth","Wren","Salter","Rill","Dove","Stone","Lark"};
    static readonly string[] civicChatter={
        "I can hear the supper bell from here. It always gets two streets ahead of me.",
        "The market smells of cider today. I bought a little extra for my neighbor.",
        "Someone tied blossoms to every stair rail. I still don't know who.",
        "My sister told me to hurry. Then she stopped to speak to four different people.",
        "The lamps look lovely before anyone needs them.",
        "I'm returning a borrowed cup. It only took me three weeks.",
        "The academy students raced the bell to lunch. The bell won.",
        "There's a spare seat by the fountain if you don't mind hearing a few stories."
    };

    const int CivicOutfits=20,CivicFrames=3,CivicTileW=24,CivicTileH=38,CivicAtlasW=192,CivicAtlasH=304;
    static readonly int[] civicFabrics={0x9E5467,0x547C79,0xA96F48,0x7974A2,0x587C9C,0x956D93,0x73884F,0xA78954,
        0x916552,0x486B62,0xA16157,0x767E9B,0xB67759,0x6A7888,0x89734E,0x6B8791,0x936958,0x5F6B98,0x986950,0x4A755C};
    static readonly int[] civicSkins={0xE2B28B,0xBD8864,0x9A5F49,0x704B42,0xD59B71};
    static readonly int[] civicHair={0x39313C,0x5C4138,0x986A45,0xBA945B,0x77506A};
    readonly List<CivicWalker> civicWalkers=new();
    Mesh civicPeopleMesh;
    MeshRenderer civicPeopleRenderer;
    readonly List<Vector3> civicVerts=new();
    readonly List<Vector2> civicUvs=new();
    readonly List<Vector4> civicAnchors=new();
    readonly List<int> civicTris=new();
    CivicChronicle civic=new();
    CivicWalker civicTalk;
    bool civicBoard;
    int civicQuiz=-1;
    string civicReply="";
    float CivicHour=>civic?.hour??8.6f;
    public int SolvathCitizenCount=>civicWalkers.Count;
    public static int SolvathCourseCount=>civicCourses.Length;

    void ResetCivicChronicle(CivicChronicle saved){
        ResetCivicLight();
        civic=saved??new CivicChronicle();
        civic.hour=float.IsNaN(civic.hour)||float.IsInfinity(civic.hour)?8.6f:Mathf.Clamp(civic.hour,7,20.95f);
        civic.day=Mathf.Clamp(civic.day,1,99999);civic.marks=Mathf.Clamp(civic.marks,0,99);
        civic.lessons&=7;civic.favors&=0x3ff;
        civicTalk=null;civicBoard=false;civicQuiz=-1;civicReply="";
        for(int i=0;i<civicWalkers.Count;i++)PrimeCivicWalker(civicWalkers[i],i);
    }
    void PrimeCivicWalker(CivicWalker p,int index){
        var loop=civicRoutes[p.route];p.leg=(index*3+index/7)%loop.Length;
        p.u=.09f+(index*17%73)*.011f;
        p.hold=(index%4)*.32f;p.phase=index*.91f;
        p.position=Vector2.Lerp(loop[p.leg],loop[(p.leg+1)%loop.Length],p.u);p.walking=false;
    }
    void BuildCivicPeople(){
        void N(string name,string trade,int route,CivicJob job,string line,int favor=0){
            int i=civicWalkers.Count;
            var p=new CivicWalker{name=name,trade=trade,route=route,home=civicHomes[route],job=job,line=line,favorBit=favor,
                art=(i*7+i/5)%CivicOutfits,pace=job==CivicJob.Child?1.35f:job==CivicJob.Headmaster?.69f:.86f+(i%7)*.089f,
                height=job==CivicJob.Child?1.12f:1.63f+(i%5)*.06f};
            PrimeCivicWalker(p,i);civicWalkers.Add(p);
        }
        N("Headmaster Soren Lark","Headmaster",4,CivicJob.Headmaster,"Every coat in this school hangs next to somebody else's. That's the first lesson.");
        N("Professor Iven Rook","Tether professor",4,CivicJob.Foundations,"An honest question beats a flawless spell. Try me before the morning bell.");
        N("Professor Senna Vale","Garden-remedy professor",4,CivicJob.Herbs,"The infirmary cupboards are full because the gardening students keep forgetting to go home.");
        N("Professor Daro Lin","Civic history professor",4,CivicJob.History,"Records are not only kings and disasters. Some of our best pages are lists of who brought soup.");
        N("Mirel Voss","Guild mage",5,CivicJob.Mage,"You can practice without putting on a show. Let me lend you a little quiet.");
        N("Bram Copperbell","Blacksmith",1,CivicJob.Smith,"My good hammer is older than I am. It's also less interested in an audience.");
        N("Elin Oatmere","Baker",7,CivicJob.Food,"Fresh bread, warm fruit and enough little buns for the kids hiding behind you.");
        N("Tavia Oatmere","Parent",2,CivicJob.Parent,"Tumm swears the fountain is a sea. I promised to help him sail a walnut shell after chores.",1);
        N("Tumm Oatmere","Paper-boat captain",2,CivicJob.Child,"I'm allowed to sail to the other end of the fountain all by myself.");
        N("Jessa Quill","Parent",2,CivicJob.Parent,"I used to carry ledgers across this road. Now she races me carrying my hand.",2);
        N("Pia Quill","Student",2,CivicJob.Child,"Professor Lin lets me write the page numbers. I made it to thirty before I forgot twenty-nine.");
        N("Rona Moss","Grandparent",3,CivicJob.Parent,"We gave every baby born after the gates reopened a flower. My granddaughter keeps hers in a book.",4);
        N("Lita Moss","Grandchild",3,CivicJob.Child,"Grandma tells the good stories after she says there aren't any left.");
        N("Garret Sedge","Coach keeper",0,CivicJob.Resident,"The last run of the day is never empty. There's always somebody going home.");
        N("Mella Peregrin","Lamplighter",5,CivicJob.Parent,"I carry a spare wick for every bridge. Can you set this basket on my other arm?",8);
        N("Orra Pike","Pastry seller",1,CivicJob.Food,"Two pastries if you're hungry. One if you're just trying them out.");
        // Children keep to the same routes and footsteps as their adults.
        PairCivicFamily(7,8);PairCivicFamily(9,10);PairCivicFamily(11,12);
        for(int i=0;i<40;i++){
            int route=i%8;
            var job=(route==2||route==3||route==4)&&i%4==2?CivicJob.Child:CivicJob.Resident;
            N(civicFirst[i]+" "+civicLast[(i*7+i/5)%civicLast.Length],job==CivicJob.Child?"Apprentice":route==1?"Market regular":
                route==4?"Academy student":route==5?"Lantern walker":"Resident",route,job,civicChatter[(i*3+i/8)%civicChatter.Length]);
        }
        Shader shader=Resources.Load<Shader>("AeloriaPixelDressing");
        if(!shader||!shader.isSupported)return;
        var colors=new Color32[CivicAtlasW*CivicAtlasH];
        for(int outfit=0;outfit<CivicOutfits;outfit++)for(int frame=0;frame<CivicFrames;frame++)
            PaintCivicWalker(colors,outfit,frame);
        var atlas=new Texture2D(CivicAtlasW,CivicAtlasH,TextureFormat.RGBA32,false,false){
            name="Solvath resident and student pixel atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        atlas.SetPixels32(colors);atlas.Apply(false,true);
        var material=new Material(shader){name="Solvath citizens / one billboard batch"};
        material.SetTexture("_BaseMap",atlas);solvathResources.Add(atlas);solvathResources.Add(material);
        var billboards=SolObject("Solvath townspeople / 56 authored walkers and residents");
        civicPeopleMesh=new Mesh{name="Animated town street population"};civicPeopleMesh.MarkDynamic();
        solvathResources.Add(civicPeopleMesh);
        billboards.AddComponent<MeshFilter>().sharedMesh=civicPeopleMesh;
        civicPeopleRenderer=billboards.AddComponent<MeshRenderer>();
        civicPeopleRenderer.sharedMaterial=material;civicPeopleRenderer.shadowCastingMode=ShadowCastingMode.Off;
        civicPeopleRenderer.receiveShadows=false;civicPeopleRenderer.enabled=false;
    }

    void PairCivicFamily(int adult,int child){
        civicWalkers[adult].familyChild=civicWalkers[child];civicWalkers[child].familyLeader=civicWalkers[adult];
    }

    static void PaintCivicWalker(Color32[] atlas,int outfit,int frame){
        int tile=outfit*CivicFrames+frame,left=tile%8*CivicTileW,bottom=tile/8*CivicTileH;
        Color32 ColorOf(int rgb)=>new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        void Box(int x,int y,int w,int h,int rgb){
            var pigment=ColorOf(rgb);
            for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)if(i>=0&&i<CivicTileW&&j>=0&&j<CivicTileH)
                atlas[(bottom+j)*CivicAtlasW+left+i]=pigment;
        }
        int cloth=civicFabrics[outfit],skin=civicSkins[outfit%civicSkins.Length],hair=civicHair[(outfit/2)%civicHair.Length];
        const int ink=0x262331,boot=0x34333D,cream=0xEED3A1;
        int stride=frame==0?0:frame==1?1:-1;
        Box(6,2+Mathf.Max(0,stride),5,10,ink);Box(13,2+Mathf.Max(0,-stride),5,10,ink);
        Box(7,3+Mathf.Max(0,stride),3,8,boot);Box(14,3+Mathf.Max(0,-stride),3,8,boot);
        Box(5,9,14,15,ink);Box(6,10,12,14,cloth);Box(8,25,8,10,ink);
        Box(9,26,6,7,skin);Box(9,32,6,2,hair);Box(8,30,2,2,hair);Box(14,31,2,2,hair);
        Box(10,29,1,1,ink);Box(13,29,1,1,ink);Box(11,27,2,1,cream);
        Box(7,22,10,3,ink);Box(8,23,8,2,outfit%4==1?0xD18F61:cream);
        Box(6,18,3,4,cloth);Box(15,18,3,4,cloth);
        Box(7,14+stride,2,3,skin);Box(15,14-stride,2,3,skin);
        Box(7,11,10,1,0x49404B);Box(12,12,1,9,cream);
        if(outfit%4==0){Box(7,32,10,2,ink);Box(8,34,8,2,cloth);}
        if(outfit%5==3){Box(8,27,1,5,hair);Box(15,26,1,5,hair);}
        if(outfit%3==1)Box(14,15,4,3,0xBA895E);
    }

    void TickCivicCrowd(float delta){
        bool inside=walker&&InSolvathCivic(walker.position)&&(screen==Screen.Play||screen==Screen.Civic);
        if(civicPeopleRenderer)civicPeopleRenderer.enabled=inside;
        if(!inside)return;
        if(screen==Screen.Play){
            civic.hour+=Mathf.Min(delta,.05f)*.051f;
            if(civic.hour>=21){civic.hour=7;civic.day=Mathf.Min(civic.day+1,99999);}
        }
        Vector3 p=walker.position;
        civicVerts.Clear();civicUvs.Clear();civicAnchors.Clear();civicTris.Clear();
        foreach(var citizen in civicWalkers){
            StepCivicWalker(citizen,delta);
            if(civicPeopleRenderer&&(CivicAt(citizen.position.x,citizen.position.y)-p).sqrMagnitude<52*52)
                AddCivicBillboard(citizen);
        }
        if(!civicPeopleRenderer)return;
        civicPeopleMesh.Clear();
        if(civicVerts.Count==0)return;
        civicPeopleMesh.SetVertices(civicVerts);civicPeopleMesh.SetUVs(0,civicUvs);civicPeopleMesh.SetUVs(1,civicAnchors);
        civicPeopleMesh.SetTriangles(civicTris,0,false);civicPeopleMesh.bounds=new Bounds(CivicAt(0,4,1),new Vector3(79,9,84));
    }
    void StepCivicWalker(CivicWalker p,float dt){
        if(p==civicTalk||(p.familyChild!=null&&p.familyChild==civicTalk)){p.walking=false;return;}
        var loop=civicRoutes[p.route];
        if(p.familyLeader!=null){
            var adult=p.familyLeader;
            int leg=adult.leg,familyNext=(leg+1)%loop.Length;
            float section=Mathf.Max(.05f,(loop[familyNext]-loop[leg]).magnitude);
            float step=adult.u-.76f/section;
            if(step<0){
                familyNext=leg;leg=(leg+loop.Length-1)%loop.Length;
                step=1+step*section/Mathf.Max(.05f,(loop[familyNext]-loop[leg]).magnitude);
            }
            p.position=Vector2.Lerp(loop[leg],loop[familyNext],Mathf.Clamp01(step));p.walking=adult.walking;
            p.phase=adult.phase+1.25f;return;
        }
        bool school=p.route==4&&CivicHour>=9&&CivicHour<17.5f;
        bool family=(p.job==CivicJob.Child||p.job==CivicJob.Parent)&&CivicHour>=14;
        bool rush=p.route==1&&CivicHour>=10&&CivicHour<14;
        if(p.hold>0){p.hold-=dt;p.walking=false;return;}
        int next=(p.leg+1)%loop.Length;
        float length=(loop[next]-loop[p.leg]).magnitude;
        float rate=p.pace*(family?.82f:rush?1.24f:1);
        p.u=Mathf.Min(1,p.u+dt*rate/Mathf.Max(.05f,length));
        p.position=Vector2.Lerp(loop[p.leg],loop[next],p.u);p.walking=true;p.phase+=dt*rate*4.8f;
        if(p.u>=1){p.leg=next;p.u=0;p.hold=school&&next%2==0?2.9f:family?2.1f:rush?.52f:1.18f;}
    }
    void AddCivicBillboard(CivicWalker p){
        var root=CivicAt(p.position.x,p.position.y,.055f);
        int i=civicVerts.Count;
        float half=p.height*CivicTileW/CivicTileH*.5f;
        civicVerts.Add(root-Vector3.right*half);civicVerts.Add(root+Vector3.right*half);
        civicVerts.Add(root+new Vector3(half,p.height,0));civicVerts.Add(root+new Vector3(-half,p.height,0));
        int frame=p.walking?1+(Mathf.FloorToInt(p.phase)%2):0;
        int tile=p.art*CivicFrames+frame;
        float a=(tile%8*CivicTileW+.02f)/CivicAtlasW,b=(tile/8*CivicTileH+.02f)/CivicAtlasH;
        float c=a+(CivicTileW-.04f)/CivicAtlasW,d=b+(CivicTileH-.04f)/CivicAtlasH;
        civicUvs.Add(new Vector2(a,b));civicUvs.Add(new Vector2(c,b));civicUvs.Add(new Vector2(c,d));civicUvs.Add(new Vector2(a,d));
        for(int k=0;k<4;k++)civicAnchors.Add(new Vector4(root.x,root.y,root.z,1));
        civicTris.Add(i);civicTris.Add(i+1);civicTris.Add(i+2);civicTris.Add(i);civicTris.Add(i+2);civicTris.Add(i+3);
    }

    bool TryCivicContext(Vector3 p,bool interact){
        if(!InSolvathCivic(p)){
            bool coach=FlatDistance(p,CivicCoach)<2.6f,gate=FlatDistance(p,CivicRiverEntry)<2.75f;
            if(!coach&&!gate)return false;
            nearbyText=InteractHint(gate?"Enter lower Solvath":"Take the coach to Solvath");
            if(interact)TravelCivic(true,gate);
            return true;
        }
        if(FlatDistance(p,CivicArrival)<2.05f){
            nearbyText=InteractHint(civic.gateReturn?"Leave through River Gate":"Take the coach to Ashward");
            if(interact)TravelCivic(false,civic.gateReturn);
            return true;
        }
        if(FlatDistance(p,CivicAcademyBoard)<1.6f){
            nearbyText=InteractHint("Read Charterlight Academy's timetable");
            if(interact){civicTalk=null;civicBoard=true;civicQuiz=-1;civicReply="";SetStoryScreen(Screen.Civic);}
            return true;
        }
        CivicWalker choice=null;float best=2.45f*2.45f;
        foreach(var resident in civicWalkers){
            var where=CivicAt(resident.position.x,resident.position.y,.08f);
            float dist=(where-p).sqrMagnitude;if(dist>=best)continue;
            if(Physics.Linecast(p+Vector3.up*.85f,where+Vector3.up*.81f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            choice=resident;best=dist;
        }
        if(choice==null)return false;
        nearbyText=InteractHint("Speak with "+choice.name);
        if(interact){civicTalk=choice;civicBoard=false;civicQuiz=-1;civicReply="";SetStoryScreen(Screen.Civic);}
        return true;
    }
    void TravelCivic(bool enter,bool byGate){
        if(HorseMounted&&!DismountAeloriaHorse()){StoryNote("Give Bracken space to stop first.");return;}
        moveVelocity=Vector3.zero;dodge=0;
        if(enter)civic.gateReturn=byGate;
        Vector3 end=enter?CivicArrival+new Vector3(0,0,2.45f):byGate?CivicGateBack:new Vector3(CivicCoach.x-.1f,SolHeight(CivicCoach.x,CivicCoach.z-2.1f)+.13f,CivicCoach.z-2.4f);
        yaw=enter?0:180;
        SetWalker(end);UpdateStoryCamera(true);
        StoryNote(enter?"Solvath lower wards. Charterlight Academy is northeast, through Gate Square.":
            byGate?"River Gate. The lower wards remain open.":"Ashward Basin. The coach stays by the lantern.");
    }
    void CloseCivic(){
        civicTalk=null;civicBoard=false;civicQuiz=-1;civicReply="";
        SetStoryScreen(Screen.Play);
    }
    bool CivicCourseOpen(int index)=>CivicHour>=civicCourses[index].starts&&CivicHour<civicCourses[index].starts+1.55f;
    void WaitCivicCourse(int index){
        float next=civicCourses[index].starts+.08f;
        if(CivicHour>next)civic.day=Mathf.Min(99999,civic.day+1);
        civic.hour=next;civicReply="The school bell rings for "+civicCourses[index].name+".";
    }
    void EnrollCivic(){
        if(civic.enrolled)return;
        civic.enrolled=true;civic.marks=Mathf.Min(99,civic.marks+2);
        civicReply="Enrolled. Your first two guild marks cover supplies. Come back at the start of any class.";
    }
    bool AttendCivicCourse(int index){
        if(!civic.enrolled||!CivicCourseOpen(index))return false;
        civicQuiz=index;civicReply="";return true;
    }
    void AnswerCivicCourse(int answer){
        if(civicQuiz<0||civicQuiz>=civicCourses.Length)return;
        var lesson=civicCourses[civicQuiz];
        if(answer!=lesson.correct){civicReply="Think back to the demonstration. You can try again.";return;}
        int bit=1<<civicQuiz;
        if((civic.lessons&bit)==0){
            civic.lessons|=bit;civic.marks=Mathf.Min(99,civic.marks+2);
            if(civicQuiz==0)energy=100;
            else if(civicQuiz==1)hp=Mathf.Min(100,hp+18);
            civicReply="Lesson recorded. Charterlight awards two guild marks.";
        }else civicReply="Correct. You've already earned the mark for this class.";
        civicQuiz=-1;
    }
    void CivicFavor(CivicWalker p){
        if(p==null||p.favorBit==0||(civic.favors&p.favorBit)!=0)return;
        civic.favors|=p.favorBit;civic.marks=Mathf.Min(99,civic.marks+1);
        civicReply="You helped with the load. One guild mark, and a promise to return the favor.";
    }
    void CivicPurchase(int cost,int amount){
        if(civic.marks<cost||hp>=100)return;
        int gain=Mathf.Min(amount,Mathf.CeilToInt(100-hp));
        civic.marks-=cost;hp=Mathf.Min(100,hp+amount);
        civicReply="You take a breather and recover "+gain+" health.";
    }
 }
}
