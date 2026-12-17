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
        public float u,hold,pace,height,phase,ground;
        public Vector2 position,facing;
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
    static readonly string[] kingdomGiven={
        "Auden","Bria","Celan","Dema","Eris","Fen","Gilda","Hadren","Ilva","Jory","Kellen","Lira",
        "Marlo","Nera","Opal","Perrin","Quilla","Ren","Sola","Tova","Uma","Vero","Wells","Ysolde",
        "Arden","Bryn","Cyra","Daven","Etta","Fennel","Gareth","Helia","Ivo","Jora","Kest","Linn",
        "Maelin","Nora","Orin","Petra"
    };
    static readonly string[] kingdomHouse={"Vane","Sable","Loom","Dapple","Chantry","Hazel","Bell","Hill"};
    static readonly string[] kingdomStories={
        "The steps are just wide enough to carry a cello. I tried yesterday. My neighbor had to carry the bow.",
        "The shopkeepers put the little candles in the windows first so they're eye level for the children.",
        "You can follow the terraced lanterns home without looking up. My mother knew which door by the gaps.",
        "The castle bell rings for people coming home as well as for important news. Nobody is asked which they are.",
        "We leave a strip from each new bolt tied to a stair rail. You can tell who opened first by the color."
    };
    static readonly string[] kingdomMurmurs={
        "The roofs seem close enough to walk across. The slate tells a different story when it rains.",
        "Someone left a basket for the first robin. The cats are pretending not to notice.",
        "I saved a piece from the bakehouse for my uncle. He'll pretend I ate the bigger half.",
        "This is the long way home. I take it when I have time to talk.",
        "The market opened before I did. I could smell it from my window.",
        "If a song gets caught in these stairs, you hear it twice. There's been singing since lunch.",
        "A set of new keys was cut at the forge. The house they open belongs to my brother now."
    };
    static Vector2[] CivicPath(int index)=>index<civicRoutes.Length?civicRoutes[index]:SolvathKingdomResidentLoops[index-civicRoutes.Length];
    static string CivicWard(int index)=>index<civicHomes.Length?civicHomes[index]:
        SolvathKingdomDistrictNames[(index-civicHomes.Length)%SolvathKingdomDistrictNames.Length];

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

    readonly List<CivicWalker> civicWalkers=new();
    Mesh civicPeopleMesh;
    MeshRenderer civicPeopleRenderer;
    Bounds civicCrowdBounds;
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
        var loop=CivicPath(p.route);p.leg=(index*3+index/7)%loop.Length;
        p.u=.09f+(index*17%73)*.011f;
        if(p.route>=civicRoutes.Length)SpreadCivicRouteSpawn(p,index,loop);
        p.hold=(index%4)*.32f;p.phase=index*.91f;
        p.position=Vector2.Lerp(loop[p.leg],loop[(p.leg+1)%loop.Length],p.u);p.walking=false;
        p.facing=(loop[(p.leg+1)%loop.Length]-loop[p.leg]).normalized;
        SetCivicFloor(p);
    }
    static void SpreadCivicRouteSpawn(CivicWalker p,int index,Vector2[] loop) {
        float total=0;
        for(int i=0;i<loop.Length;i++)total+=(loop[(i+1)%loop.Length]-loop[i]).magnitude;
        float remaining=total*((index-56)%8+.24f)/8;
        for(int i=0;i<loop.Length;i++){
            float section=(loop[(i+1)%loop.Length]-loop[i]).magnitude;
            if(remaining<=section||i==loop.Length-1){
                p.leg=i;p.u=Mathf.Clamp01(remaining/Mathf.Max(.01f,section));return;
            }
            remaining-=section;
        }
    }

    void BuildCivicPeople(){
        void N(string name,string trade,int route,CivicJob job,string line,int favor=0){
            int i=civicWalkers.Count;
            var p=new CivicWalker{name=name,trade=trade,route=route,home=CivicWard(route),job=job,line=line,favorBit=favor,
                art=i>=56&&(job==CivicJob.Smith||job==CivicJob.Mage||job==CivicJob.Food)?
                    job==CivicJob.Smith?5:job==CivicJob.Mage?4:i%2==0?6:15:TownLookFor(i,job),pace=job==CivicJob.Child?1.35f:job==CivicJob.Headmaster?.69f:.86f+(i%7)*.089f,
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
        // Additional neighborhoods inherit the same inexpensive schedule, talk and drawing systems.
        for(int district=0;district<SolvathKingdomResidentLoops.Count;district++){
            var loop=SolvathKingdomResidentLoops[district];if(loop==null||loop.Length<2)continue;
            int route=civicRoutes.Length+district,start=civicWalkers.Count;
            for(int slot=0;slot<8;slot++){
                int label=(district*8+slot)%kingdomGiven.Length;
                bool family=(district==0||district==4)&&slot<2;
                var job=family?slot==0?CivicJob.Parent:CivicJob.Child:
                    slot==1&&district==1?CivicJob.Smith:slot==3&&district==2?CivicJob.Mage:
                    slot==0&&(district==1||district==3)?CivicJob.Food:CivicJob.Resident;
                string surname=kingdomHouse[(family?district*2:district+slot)%kingdomHouse.Length];
                string title=family?slot==0?"Parent":"Young neighbor":job==CivicJob.Smith?"Street blacksmith":
                    job==CivicJob.Mage?"Lantern mage":job==CivicJob.Food?"Market cook":slot==2?"Ward messenger":"Resident";
                N(kingdomGiven[label]+" "+surname,title,route,job,slot==0?kingdomStories[district%kingdomStories.Length]:
                    kingdomMurmurs[(district*3+slot-1)%kingdomMurmurs.Length],family&&slot==0?16<<district:0);
            }
            if(district==0||district==4)PairCivicFamily(start,start+1);
        }
        civicCrowdBounds=CivicRouteBounds();

        Shader shader=Resources.Load<Shader>("AeloriaPixelDressing");
        if(!shader||!shader.isSupported)return;
        var colors=BuildTownPortraitAtlas();
        var atlas=new Texture2D(TownAtlasW,TownAtlasH,TextureFormat.RGBA32,false,false){
            name="Solvath civilian art / five views, eight walking cels",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        atlas.SetPixels32(colors);atlas.Apply(false,true);
        var material=new Material(shader){name="Solvath citizens / one billboard batch"};
        material.SetTexture("_BaseMap",atlas);solvathResources.Add(atlas);solvathResources.Add(material);
        var billboards=SolObject("Solvath townspeople / "+civicWalkers.Count+" walkers and residents");
        civicPeopleMesh=new Mesh{name="Animated town street population"};civicPeopleMesh.MarkDynamic();
        solvathResources.Add(civicPeopleMesh);
        billboards.AddComponent<MeshFilter>().sharedMesh=civicPeopleMesh;
        civicPeopleRenderer=billboards.AddComponent<MeshRenderer>();
        civicPeopleRenderer.sharedMaterial=material;civicPeopleRenderer.shadowCastingMode=ShadowCastingMode.Off;
        civicPeopleRenderer.receiveShadows=false;civicPeopleRenderer.enabled=false;
    }

    static void SetCivicFloor(CivicWalker p){
        p.ground=p.route<civicRoutes.Length?0:SolvathKingdomFloor(p.position.x,p.position.y);
    }
    static Vector3 CivicResidentPoint(CivicWalker p,float height=0)=>CivicAt(p.position.x,p.position.y,p.ground+height);

    static Bounds CivicRouteBounds(){
        var bounds=new Bounds(CivicAt(0,4,1),new Vector3(78,8,84));
        foreach(var route in SolvathKingdomResidentLoops){
            if(route==null||route.Length==0)continue;
            for(int i=0;i<route.Length;i++){
                var a=route[i];var b=route[(i+1)%route.Length];
                // Sample intermediate floors once. Extra padding covers body heights between samples.
                for(int step=0;step<=4;step++){
                    var p=Vector2.Lerp(a,b,step*.25f);
                    bounds.Encapsulate(CivicAt(p.x,p.y,SolvathKingdomFloor(p.x,p.y)));
                }
            }
        }
        bounds.Expand(new Vector3(12,19,12));return bounds;
    }

    void PairCivicFamily(int adult,int child){
        civicWalkers[adult].familyChild=civicWalkers[child];civicWalkers[child].familyLeader=civicWalkers[adult];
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
            if(civicPeopleRenderer&&(CivicResidentPoint(citizen)-p).sqrMagnitude<52*52)
                AddCivicBillboard(citizen);
        }
        if(!civicPeopleRenderer)return;
        civicPeopleMesh.Clear();
        if(civicVerts.Count==0)return;
        civicPeopleMesh.SetVertices(civicVerts);civicPeopleMesh.SetUVs(0,civicUvs);civicPeopleMesh.SetUVs(1,civicAnchors);
        civicPeopleMesh.SetTriangles(civicTris,0,false);civicPeopleMesh.bounds=civicCrowdBounds;
    }
    void StepCivicWalker(CivicWalker p,float dt){
        if(p==civicTalk||(p.familyChild!=null&&p.familyChild==civicTalk)){
            var eye=walker.position-CivicResidentPoint(p);
            var facing=new Vector2(eye.x,eye.z);
            if(facing.sqrMagnitude>.01f)p.facing=facing.normalized;
            p.walking=false;return;
        }
        var loop=CivicPath(p.route);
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
            p.phase=adult.phase+1.25f;p.facing=(loop[familyNext]-loop[leg]).normalized;SetCivicFloor(p);return;
        }
        bool school=p.route==4&&CivicHour>=9&&CivicHour<17.5f;
        bool family=(p.job==CivicJob.Child||p.job==CivicJob.Parent)&&CivicHour>=14;
        bool rush=p.route==1&&CivicHour>=10&&CivicHour<14;
        if(p.hold>0){p.hold-=dt;p.walking=false;return;}
        int next=(p.leg+1)%loop.Length;
        float length=(loop[next]-loop[p.leg]).magnitude;
        float rate=p.pace*(family?.82f:rush?1.24f:1);
        p.u=Mathf.Min(1,p.u+dt*rate/Mathf.Max(.05f,length));
        p.position=Vector2.Lerp(loop[p.leg],loop[next],p.u);p.walking=true;p.phase=(p.phase+dt*rate*4.8f)%(2*Mathf.PI);
        p.facing=(loop[next]-loop[p.leg]).normalized;SetCivicFloor(p);
        if(p.u>=1){
            p.leg=next;p.u=0;
            // Expansion paths are baked at short intervals; intermediate points
            // describe a bend, not a separate social stop.
            if(p.route>=civicRoutes.Length)
                p.hold=(next+p.art)%11==0?(family?1.42f:.76f):0;
            else p.hold=school&&next%2==0?2.9f:family?2.1f:rush?.52f:1.18f;
        }
    }
    void AddCivicBillboard(CivicWalker p){
        float pixel=p.height/TownBodyPixels;
        var ground=CivicResidentPoint(p,.015f);
        var root=ground-Vector3.up*(TownTileH-1-TownGround)*pixel;
        int i=civicVerts.Count;
        float half=TownTileW*pixel*.5f, high=TownTileH*pixel;
        civicVerts.Add(root-Vector3.right*half);civicVerts.Add(root+Vector3.right*half);
        civicVerts.Add(root+new Vector3(half,high,0));civicVerts.Add(root+new Vector3(-half,high,0));

        var toEye=storyCamera?storyCamera.transform.position-ground:walker.position-ground;
        int view=TownView(p.facing,new Vector2(toEye.x,toEye.z),out bool flip);
        int frame=p.walking?1+Mathf.FloorToInt(p.phase*(8/(2*Mathf.PI)))%8:0;
        var uv=TownUv(TownCell(p.art,view,frame));
        bool mirror=flip&&view>0&&view<4;
        float a=mirror?uv.xMax:uv.xMin,c=mirror?uv.xMin:uv.xMax;
        civicUvs.Add(new Vector2(a,uv.yMin));civicUvs.Add(new Vector2(c,uv.yMin));
        civicUvs.Add(new Vector2(c,uv.yMax));civicUvs.Add(new Vector2(a,uv.yMax));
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
            var where=CivicResidentPoint(resident,.08f);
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
