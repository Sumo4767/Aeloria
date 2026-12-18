using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        public readonly struct CharterlightFootprint
        {
            public readonly string Name;
            public readonly Vector2 Center, Size, Entrance;
            public readonly bool Interior;
            public CharterlightFootprint(string name,float x,float z,float width,float depth,bool interior)
            {Name=name;Center=new(x,z);Size=new(width,depth);Entrance=new(x,z-depth*.5f-1.1f);Interior=interior;}
        }

        public static readonly Rect CharterlightCampusBounds=new(472,949,272,349);
        public static readonly Vector3[] CharterlightCampusRoad={
            new(504,20,891),new(520,21.5f,902),new(530,23.5f,917),new(535,25,935),new(535,26,950),
            new(541,27,969),new(556,28.3f,994),new(576,30,1020),new(592,32,1052),new(592,32,1071)
        };
        static readonly CharterlightFootprint[] charterlightFootprints={
            new("Moon Court",592,1092,60,40,false),
            new("Foundation Hall",548,1118,30,34,true),
            new("Archivum",641,1118,32,36,true),
            new("Charter Hall",592,1157,46,31,true),
            new("Dueling Gallery",544,1198,38,28,true),
            new("Glass Conservatory",647,1199,34,25,true),
            new("Star Court",592,1233,51,37,false)
        };
        public static IReadOnlyList<CharterlightFootprint> CharterlightCampusFootprints=>charterlightFootprints;
        partial void RegisterSolvathMiniMapExtensions(){
            MiniChartAddOutdoor(CharterlightCampusBounds,"Charterlight Academy",CharterlightCampusFloor);
            MiniChartAddRoute(CharterlightCampusRoad,4.4f);
            foreach(var building in charterlightFootprints){
                MiniChartAddFootprint(building.Center,building.Size,0,building.Interior?2:3);
                MiniChartAddLandmark(building.Name,building.Center,building.Interior?2:1);
            }
            MiniChartAddLandmark("Charterlight Academy",new Vector2(592,1052),3);
            RegisterVeridiaChart();
            for(int i=0;i<MeridianOutpostCount;i++)MiniChartAddLandmark(MeridianOutpostName(i),MiniXZ(MeridianOutpostMarker(i)),2);
        }
        public static readonly Vector3 CharterlightMainGate=new(592,32,1052);
        public static readonly Vector3 CharterlightRegistrar=new(592,32.13f,1153);
        public static readonly Vector3[] CharterlightClassrooms={new(548,32.13f,1119),new(647,32.13f,1199),new(641,32.13f,1120)};
        public static readonly Vector3[] CharterlightRuneTablets={new(583.5f,32.13f,1224),new(592,32.13f,1224),new(600.5f,32.13f,1224)};
        public static readonly Vector3[] CharterlightDuelTargets={new(531,32.13f,1202),new(544,32.13f,1202),new(557,32.13f,1202)};
        const float charterG=32f, charterTerrainStep=4;
        const int campusN=88;
        Transform charterBuilt;
        bool charterLightOn;
        float charterPrevFar,charterPrevFogStart,charterPrevFogEnd;
        Color charterPrevFog;
        readonly List<Transform> charterPracticePins=new();

        public static bool InCharterlightCampusXZ(float x,float z)=>x>=CharterlightCampusBounds.xMin&&x<=CharterlightCampusBounds.xMax
            &&z>=CharterlightCampusBounds.yMin&&z<=CharterlightCampusBounds.yMax;
        static bool InCharterlightApproachSeam(float x,float z)=>x>526&&x<544&&z>941&&z<961;
        static bool CanRestoreCharterlight(Vector3 p)=>(InCharterlightCampusXZ(p.x,p.z)||InCharterlightApproachSeam(p.x,p.z))
            &&p.y> -3&&p.y<94&&!float.IsInfinity(p.y)&&!float.IsNaN(p.y);

        static float CharterSmooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float CharterRoadDistance(float x,float z)
        {
            float distance=99999;
            var p=new Vector2(x,z);
            for(int i=1;i<CharterlightCampusRoad.Length;i++){
                var a=CharterlightCampusRoad[i-1];var b=CharterlightCampusRoad[i];
                distance=Mathf.Min(distance,KingdomDistanceSq(p,new Vector2(a.x,a.z),new Vector2(b.x,b.z)));
            }
            return Mathf.Sqrt(distance);
        }
        static float CharterRoadGrade(float z)
        {
            float source=SolvathKingdomFloor(75,238);
            return Mathf.Lerp(source,charterG,CharterSmooth(949,1052,z));
        }
        static float CharterRawGround(float x,float z)
        {
            var old=SolvathKingdomFloor(Mathf.Clamp(x-460,-155,151),Mathf.Clamp(z-710,236,240));
            float n=Mathf.PerlinNoise(x*.018f+42,z*.021f+38);
            float off=Mathf.Max(Mathf.Abs(x-595)-105,Mathf.Max(1038-z,z-1257));
            float rims=CharterSmooth(0,46,off);
            float grade=CharterRoadGrade(z);
            float ground=Mathf.Lerp(charterG,24+7*n,rims);
            float road=CharterRoadDistance(x,z);
            ground=Mathf.Lerp(grade,ground,CharterSmooth(6,26,road));
            return Mathf.Lerp(old,ground,CharterSmooth(949,985,z));
        }

        // Mirrors the diagonal of the horizontal collision grid.
        public static float CharterlightCampusFloor(float x,float z)
        {
            var rect=CharterlightCampusBounds;
            if(z<rect.yMin)return SolvathKingdomFloor(x-460,z-710);
            float stepZ=rect.height/campusN;
            float fx=Mathf.Clamp((x-rect.xMin)/charterTerrainStep,0,68),fz=Mathf.Clamp((z-rect.yMin)/stepZ,0,campusN);
            int gx=Mathf.Min((int)fx,67),gz=Mathf.Min((int)fz,campusN-1);
            float px=rect.xMin+gx*charterTerrainStep,pz=rect.yMin+gz*stepZ,u=fx-gx,v=fz-gz;
            float a=CharterRawGround(px,pz),d=CharterRawGround(px+charterTerrainStep,pz+stepZ);
            return u<=v?a+(d-a)*u+(CharterRawGround(px,pz+stepZ)-a)*(v-u):
                a+(d-a)*v+(CharterRawGround(px+charterTerrainStep,pz)-a)*(u-v);
        }

        static Vector3 RestoreCharterlightPosition(Vector3 p)
        {
            if(!CanRestoreCharterlight(p))
                return CharterlightMainGate+Vector3.up*.13f;
            if(Physics.Raycast(p+Vector3.up*.75f,Vector3.down,out var h,4.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                &&h.normal.y>.67f&&Mathf.Abs(p.y-h.point.y)<2.8f)
                return new Vector3(p.x,h.point.y+.13f,p.z);
            return new Vector3(p.x,CharterlightCampusFloor(p.x,p.z)+.13f,p.z);
        }

        void BuildCharterlightCampus()
        {
            if(!solvathRoot||charterBuilt)return;
            charterBuilt=SolObject("Charterlight / northern terraced campus").transform;
            foreach(var b in solvathRoot.GetComponentsInChildren<BoxCollider>())
                if(b.name=="Kingdom north cliff line")b.enabled=false;
            // Replace only the barrier; surrounding legacy streets, castle and save XY stay unchanged.
            CharterCollider("Legacy crown escarpment, west span",new Vector3(415,20,949.1f),new Vector3(222,62,1.2f));
            CharterCollider("Legacy crown escarpment, east span",new Vector3(578,20,949.1f),new Vector3(68,62,1.2f));
            var bounds=CharterlightCampusBounds;
            CharterCollider("Charterlight western ridge edge",new(bounds.xMin+.4f,34,bounds.center.y),new(.8f,48,bounds.height));
            CharterCollider("Charterlight eastern ridge edge",new(bounds.xMax-.4f,34,bounds.center.y),new(.8f,48,bounds.height));
            CharterCollider("Charterlight northern ridge edge",new(bounds.center.x,34,bounds.yMax-.4f),new(bounds.width,48,.8f));
            CharterCollider("Charterlight south wooded edge, left",new(499,25,949),new(54,50,.9f));
            CharterCollider("Charterlight south wooded edge, right",new(644,24,949),new(200,50,.9f));
            BuildCharterlightLand();
            BuildCharterlightApproach();
            BuildCharterlightCourts();BuildCharterlightCourtFurniture();
            for(int i=1;i<=5;i++)BuildCharterlightHall(i,charterlightFootprints[i]);
            BuildCharterlightSpire();
        }

        void CharterCollider(string name,Vector3 center,Vector3 size,Quaternion? rotation=null)
        {
            var t=SolObject(name).transform;t.SetParent(charterBuilt,false);
            t.SetPositionAndRotation(center,rotation??Quaternion.identity);
            t.gameObject.AddComponent<BoxCollider>().size=size;
        }

        void CharterRender(string label,SolvathMesh mesh,bool collision=false)
        {
            if(mesh.vertices.Count==0)return;
            SolRender(label,mesh,collision).SetParent(charterBuilt,true);
        }

        void BuildCharterlightLand()
        {
            var rect=CharterlightCampusBounds;float dz=rect.height/campusN;
            for(int block=0;block<campusN;block+=22)
            {
                var mesh=new SolvathMesh();
                for(int j=block;j<Mathf.Min(block+22,campusN);j++)
                for(int i=0;i<68;i++)
                {
                    float x=rect.xMin+i*charterTerrainStep,z=rect.yMin+j*dz;
                    Vector3 At(float a,float b)=>new(a,CharterRawGround(a,b),b);
                    float n=Mathf.PerlinNoise(x*.074f+78,z*.093f+54),verge=CharterRoadDistance(x+2,z+2);
                    int ink=verge<7?(n>.56f?62:63):(n>.70f?61:n>.43f?55:n>.30f?52:53);
                    var a=At(x,z);var b=At(x+charterTerrainStep,z);var d=At(x,z+dz);var c=At(x+charterTerrainStep,z+dz);
                    mesh.Quad(ink,a,d,c,b);
                }
                CharterRender("Charterlight ridge and turf / "+block,mesh,true);
            }
        }

        void BuildCharterlightApproach()
        {
            var roads=new SolvathMesh();var seam=new SolvathMesh();
            for(int j=1;j<CharterlightCampusRoad.Length;j++)
            {
                var a=CharterlightCampusRoad[j-1];var b=CharterlightCampusRoad[j];
                Vector3 side=Vector3.Cross(Vector3.up,(b-a).normalized)*5.8f;
                int count=Mathf.CeilToInt(Vector3.Distance(a,b)/2.2f);
                for(int t=0;t<count;t++)
                {
                    var p=Vector3.Lerp(a,b,(float)t/count);var q=Vector3.Lerp(a,b,(float)(t+1)/count);
                    Vector3 At(Vector3 v)=>new(v.x,CharterlightCampusFloor(v.x,v.z)+.063f,v.z);
                    var layer=(p.z+q.z)*.5f>944&&(p.z+q.z)*.5f<958?seam:roads;
                    layer.Quad(t%4==0?62:63,At(p-side),At(q-side),At(q+side),At(p+side));
                    if(t%3!=0)continue;
                    var line=q-p;
                    roads.Quad(60,At(p+side*.96f),At(p+side*1.08f),At(p+side*1.08f+line*.28f),At(p+side*.96f+line*.28f));
                }
            }
            CharterRender("Charterlight Way / lamp-lined slope",roads);
            CharterRender("Charterlight Way / physical north gate apron",seam,true);
            var g=new SolvathMesh();
            void Gate(float px,float pz,float width,float rise){
                float y=CharterlightCampusFloor(px,pz);
                var a=new Vector3(px,y,pz);
                foreach(int s in new[]{-1,1}){
                    var post=a+new Vector3(s*(width*.5f+.78f),rise*.47f,0);
                    g.Box(61,post,new Vector3(1.61f,rise,2.36f),Quaternion.identity);
                    g.Box(66,post+Vector3.up*(rise*.48f),new Vector3(1.80f,.39f,2.6f),Quaternion.identity);
                    CharterCollider("Charterlight / open gate pier",post,new Vector3(1.59f,rise,2.32f));
                    var lamp=a+new Vector3(s*(width*.5f+.45f),0,-2.2f);
                    lamp.y=CharterlightCampusFloor(lamp.x,lamp.z);
                    SolLanternOnFooting(g,lamp);
                }
                CharterArch(g,a,width*.5f,rise*.6f,rise*.34f,.76f,.63f,62,65);
                CharterBanner(g,a+new Vector3(0,rise+1.5f,-.6f),2.45f,2.1f,48);
            }
            Gate(535,947,12f,7.1f);
            Gate(592,1052,13.2f,10f);
            for(int j=0;j<CharterlightCampusRoad.Length;j+=2){
                var p=CharterlightCampusRoad[j];p.x+=5.9f;p.y=CharterlightCampusFloor(p.x,p.z);
                SolLanternOnFooting(g,p);
            }
            CharterRender("Crown Postern, Academy Gate, and bronze way markers",g);
            CivicSign("CHARTERLIGHT WAY",new Vector3(517,CharterlightCampusFloor(517,905)+2.3f,905),0,53,CharterlightCampusFloor(517,905));
            CivicSign("CHARTERLIGHT ACADEMY",new Vector3(592,43.35f,1051.36f),0,67);
            CivicSign("CROWN COURT",new Vector3(534,CharterlightCampusFloor(534,969)+2f,969),180,45,CharterlightCampusFloor(534,969));
        }

        static void CharterBar(SolvathMesh b,int paint,Vector3 a,Vector3 c,float thickness,float depth)
        {
            var d=c-a;if(d.sqrMagnitude<.0001f)return;
            b.Box(paint,(a+c)*.5f,new Vector3(thickness,depth,d.magnitude),Quaternion.LookRotation(d));
        }

        static void CharterArch(SolvathMesh b,Vector3 baseAt,float half,float leg,float crest,float band,float depth,int stone,int trim)
        {
            foreach(int side in new[]{-1,1})
            {
                var a=baseAt+Vector3.right*(side*half);
                CharterBar(b,stone,a,a+Vector3.up*leg,band,depth);
                Vector3 Last(float t)=>a+new Vector3(-side*half*t,leg+crest*Mathf.Sin(t*1.47f),0);
                for(int i=0;i<10;i++){
                    var p=Last(i*.1f);var c=Last((i+1)*.1f);
                    CharterBar(b,i%3==0?trim:stone,p,c,band,depth);
                }
            }
        }

        static void CharterBanner(SolvathMesh b,Vector3 p,float w,float h,int glow)
        {
            b.Box(74,p+Vector3.up*.05f,new Vector3(w+.31f,.09f,.09f),Quaternion.identity);
            var a=p+new Vector3(-w*.5f,0,0);var c=p+new Vector3(w*.5f,0,0);
            b.Quad(glow,a,c,c-Vector3.up*(h-.33f),a-Vector3.up*(h-.33f));
            b.Face(glow,a-Vector3.up*(h-.33f),c-Vector3.up*(h-.33f),p-Vector3.up*h);
            b.Quad(74,p+new Vector3(-.14f,-.35f,-.012f),p+new Vector3(.14f,-.35f,-.012f),
                p+new Vector3(.14f,-h*.71f,-.012f),p+new Vector3(-.14f,-h*.71f,-.012f));
        }

        void BuildCharterlightCourts()
        {
            var b=new SolvathMesh();
            Vector3 F(float x,float z,float h=.035f)=>new(x,CharterlightCampusFloor(x,z)+h,z);
            void Pave(float x,float z,float w,float d,int col) =>
                b.Quad(col,F(x-w*.5f,z-d*.5f),F(x-w*.5f,z+d*.5f),F(x+w*.5f,z+d*.5f),F(x+w*.5f,z-d*.5f));
            Pave(592,1082,70,59,62);
            Pave(592,1150,75,96,63);
            Pave(550,1100,15,41,61);Pave(641,1099,15,42,62);
            Pave(545,1180,17,45,63);Pave(647,1180,17,45,62);
            Pave(592,1230,55,42,63);
            for(int z=1060;z<=1238;z+=6){
                int gap=z%12==0?60:62;
                Pave(589.6f,z,1.3f,5.4f,gap);Pave(594.4f,z,1.3f,5.4f,gap);
            }
            var fountain=F(592,1090);
            b.Disc(61,fountain+Vector3.up*.20f,6.7f,5.2f,26);
            b.Disc(70,fountain+Vector3.up*.29f,5.86f,4.44f,24);
            b.Tube(60,63,fountain,fountain+Vector3.up*.98f,1.72f,1.19f,8);
            b.Tube(60,65,fountain+Vector3.up*.85f,fountain+Vector3.up*3.85f,.55f,.27f,7);
            b.Gem(74,78,fountain+Vector3.up*3.52f,new Vector3(.73f,1.28f,.76f));
            CharterCollider("Moon Court fountain basin",fountain+Vector3.up*.24f,new Vector3(12.4f,.48f,9.6f));
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<6;j++){
                    float z=1070+10.2f*j,x=592+s*36.5f;
                    var p=F(x,z);
                    b.Box(60,p+Vector3.up*.19f,new Vector3(2.6f,.38f,2.54f),Quaternion.identity);
                    b.Box(62,p+Vector3.up*1.57f,new Vector3(.51f,3.1f,.51f),Quaternion.identity);
                    b.Box(61,p+Vector3.up*3.16f,new Vector3(.8f,.28f,.8f),Quaternion.identity);
                    SolLantern(b,p+new Vector3(-s*1.15f,0,.55f),j%2==0);
                    if(j<5)CharterBar(b,61,p+Vector3.up*3.23f,F(x,z+10.2f)+Vector3.up*3.23f,.33f,.43f);
                }
                for(int j=0;j<4;j++){
                    var f=F(592+s*(25+3*j),1222+7*j);
                    b.Box(60,f+Vector3.up*.31f,new Vector3(1.86f,.62f,1.74f),Quaternion.identity);
                    b.Box(64,f+Vector3.up*.97f,new Vector3(.73f,1.25f,.82f),Quaternion.identity);
                    b.Gem(21,74,f+Vector3.up*1.48f,new Vector3(.46f,.88f,.51f),j);
                }
            }
            foreach(var p in CharterlightRuneTablets){
                b.Box(61,p+Vector3.up*.37f,new Vector3(2.06f,.74f,1.48f),Quaternion.identity);
                b.Box(63,p+Vector3.up*.92f,new Vector3(1.52f,.32f,1.11f),Quaternion.Euler(-11,0,0));
                b.Gem(21,74,p+Vector3.up*1.04f,new Vector3(.32f,.51f,.40f));
                CharterCollider("Star Court / rune lectern",p+Vector3.up*.31f,new Vector3(2.01f,.62f,1.42f));
            }
            var ridge=new SolvathMesh();
            var random=new System.Random(1919);
            float R(float a,float c)=>Mathf.Lerp(a,c,(float)random.NextDouble());
            for(int i=0;i<170;i++)
            {
                float x=R(474,741), z=R(971,1295);
                if(x>510&&x<678&&z>1040&&z<1261||CharterRoadDistance(x,z)<16)continue;
                var p=F(x,z);float h=R(4,13);
                if(i%3!=0){
                    ridge.Tube(7,8,p,p+Vector3.up*(h*.72f),.28f,.17f,4);
                    ridge.Tube(52,54,p+Vector3.up*(h*.27f),p+Vector3.up*h,h*.225f,.04f,6);
                    if(i%4==0)ridge.Tube(19,52,p+Vector3.up*(h*.48f),p+Vector3.up*(h*1.04f),h*.15f,.03f,5);
                }else ridge.Gem(60,62,p+Vector3.up*.42f,new Vector3(R(1.6f,4),R(.8f,3.8f),R(1.7f,4)),i*.72f);
            }
            CharterRender("Cedar ridges framing Charterlight",ridge);
            CharterRender("Moon and Star courts / cloister, basin and rune tablets",b);
            CivicSign("MOON COURT",F(604,1072,2.15f),0,46,CharterlightCampusFloor(604,1072));
            CivicSign("STAR COURT / RUNE PRACTICE",F(587,1211,2.15f),0,48,CharterlightCampusFloor(587,1211));
        }

        void BuildCharterlightHall(int index,CharterlightFootprint room)
        {
            var b=new SolvathMesh();
            float w=room.Size.x,d=room.Size.y,
                rise=index==3?15.6f:index==2?13.6f:index==4?11.6f:index==5?9.6f:12.7f;
            float hx=w*.5f,hz=d*.5f;
            var c=new Vector3(room.Center.x,charterG,room.Center.y);
            Vector3 P(float x,float y,float z)=>c+new Vector3(x,y,z);
            void Solid(string label,int paint,Vector3 p,Vector3 size){
                b.Box(paint,p,size,Quaternion.identity);
                CharterCollider("Charterlight "+room.Name+" / "+label,p,size);
            }
            Solid("foundation and interior floor",60,P(0,-.12f,0),new Vector3(w,.24f,d));
            b.Box(index==5?64:62,P(0,.018f,0),new Vector3(w-1.35f,.032f,d-1.25f),Quaternion.identity);
            for(float z=-hz+1.25f;z<hz-1;z+=2.5f)
                b.Box(61,P(0,.038f,z),new Vector3(w-1.6f,.018f,.057f),Quaternion.identity);
            foreach(int s in new[]{-1,1}){
                Solid("outer side wall",index==5?69:61,P(s*(hx-.39f),rise*.5f,0),new Vector3(.78f,rise,d));
                Solid("front gate jamb",62,P(s*(hx+2.7f)*.5f,rise*.5f,-hz+.38f),new Vector3(hx-2.7f,rise,.76f));
            }
            Solid("rear wall",index==5?69:61,P(0,rise*.5f,hz-.37f),new Vector3(w,rise,.75f));
            Solid("overhead transom above open door",61,P(0,(rise+6.6f)*.5f,-hz+.37f),new Vector3(5.4f,rise-6.6f,.76f));
            CharterArch(b,P(0,.03f,-hz-.055f),2.62f,4.44f,2.19f,.36f,.45f,65,63);
            CharterArch(b,P(0,.03f,-hz+.79f),2.62f,4.44f,2.19f,.31f,.42f,62,74);
            CharterBanner(b,P(0,rise-.65f,-hz-.10f),2.9f,index==3?4.2f:3.3f,index==4?47:index==5?19:48);
            // Gothic glass and lancet masonry in both the real interiors and street facades.
            for(int s=-1;s<=1;s+=2){
                for(float z=-hz+4;z<hz-2;z+=5.1f){
                    float x=hx-.42f;
                    CharterLancet(b,P(s*x,2.8f,z),s<0?Quaternion.Euler(0,90,0):Quaternion.Euler(0,-90,0),
                        index==5?1.58f:1.18f,rise*.49f,index==5?21:index==2?70:74);
                    CharterLancet(b,P(s*hx,3.02f,z),s<0?Quaternion.Euler(0,-90,0):Quaternion.Euler(0,90,0),
                        index==5?1.52f:1.05f,rise*.47f,index==5?21:index==4?35:69);
                    var r=P(s*(hx+.04f),-.12f,z);
                    b.Box(63,r+Vector3.up*(rise*.46f),new Vector3(1.32f,rise*.88f,.68f),Quaternion.identity);
                    b.Box(65,r+Vector3.up*(rise*.90f),new Vector3(1.46f,.24f,.86f),Quaternion.identity);
                }
                for(int j=1;j<=2;j++){
                    float x=s*(3.8f+j*(hx-4.1f)*.31f);
                    CharterLancet(b,P(x,2.5f,-hz-.03f),Quaternion.identity,1.1f,7.25f,index==4?35:70);
                }
            }
            float ridge=rise+(index==3?12:index==2?9:index==4?7.5f:index==5?5.2f:7.5f);
            b.Quad(index==5?69:72,P(-hx-.6f,rise-.14f,-hz-1),P(0,ridge,-hz-1),P(0,ridge,hz+1),P(-hx-.6f,rise-.14f,hz+1));
            b.Quad(index==5?70:73,P(0,ridge,-hz-1),P(hx+.6f,rise-.14f,-hz-1),P(hx+.6f,rise-.14f,hz+1),P(0,ridge,hz+1));
            b.Face(61,P(-hx,rise,-hz),P(0,ridge,-hz),P(hx,rise,-hz));
            b.Face(62,P(hx,rise,hz),P(0,ridge,hz),P(-hx,rise,hz));
            for(int j=0;j<11;j++){
                float z=-hz+(.7f+j*(d+1.4f)/10);
                CharterBar(b,73,P(-hx-.62f,rise-.09f,z),P(0,ridge+.07f,z),.15f,.18f);
                CharterBar(b,73,P(0,ridge+.07f,z),P(hx+.62f,rise-.09f,z),.15f,.18f);
            }
            CharterBar(b,74,P(0,ridge+.16f,-hz-1.1f),P(0,ridge+.16f,hz+1.1f),.21f,.26f);
            for(int j=1;j<=3;j++){
                float z=-hz+j*d*.24f;
                CharterArch(b,P(0,0,z),hx-1.28f,rise*.56f,rise*.37f,.47f,.61f,63,65);
            }
            foreach(int s in new[]{-1,1}){
                b.Box(65,P(s*(hx+.31f),rise+.29f,-hz+.2f),new Vector3(1.28f,.6f,1.22f),Quaternion.identity);
                b.Tube(72,74,P(s*(hx+.31f),rise+.57f,-hz+.2f),P(s*(hx+.24f),rise+3.2f,-hz+.41f),.53f,.06f,6);
                SolLantern(b,P(s*(2.9f),.02f,-hz-1.35f),true);
            }
            BuildCharterInterior(b,index,c,hx,hz);
            CharterRender("Charterlight / "+room.Name+" / actual walkable hall",b);
            BuildCharterlightRoofline(index,c,hx,hz,rise,ridge);
            CivicSign(room.Name.ToUpperInvariant(),P(0,7.12f,-hz-.12f),0,50);
        }

        void CharterLancet(SolvathMesh b,Vector3 at,Quaternion rotation,float half,float h,int glass)
        {
            Vector3 P(float x,float y,float z=0)=>at+rotation*new Vector3(x,y,z);
            float leg=h*.74f;
            b.Quad(glass,P(-half,0,.018f),P(half,0,.018f),P(half,leg,.018f),P(-half,leg,.018f));
            b.Face(glass,P(-half,leg,.018f),P(0,h,.018f),P(half,leg,.018f));
            for(int i=-1;i<=1;i++)
                CharterBar(b,63,P(i*half*.46f,.06f,.026f),P(i*half*.46f,leg+1.0f-Mathf.Abs(i)*.45f,.026f),.064f,.068f);
            CharterBar(b,63,P(-half,leg*.55f,.026f),P(half,leg*.55f,.026f),.095f,.074f);
            foreach(int s in new[]{-1,1}){
                CharterBar(b,65,P(s*(half+.02f),0),P(s*(half+.02f),leg),.15f,.19f);
                CharterBar(b,65,P(s*(half+.02f),leg),P(s*half*.58f,leg+(h-leg)*.59f),.16f,.19f);
                CharterBar(b,65,P(s*half*.58f,leg+(h-leg)*.59f),P(0,h+.10f),.16f,.19f);
            }
        }

    }
}
