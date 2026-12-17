using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int KingdomWest=-156,KingdomEast=152,KingdomSouth=-76,KingdomNorth=240,KingdomGrid=4;
    public const int SolvathKingdomNeighborhoodCount=5;
    public static readonly Rect SolvathKingdomLocalBounds=new(KingdomWest,KingdomSouth,KingdomEast-KingdomWest,KingdomNorth-KingdomSouth);
    public static readonly string[] SolvathKingdomDistrictNames={"Vesper Steps","Candlewick East","Lantern Terraces","Bellmantle Climb","South Weavers"};
    // All positions are Civic-local X/Z. The renderer, house placement and collision tests share these strands.
    sealed class KingdomRoad {
        public readonly string Name;
        public readonly int Ward;
        public readonly float Width;
        public readonly bool Street;
        public readonly Vector2[] Points,Path;
        public KingdomRoad(string name,int ward,float width,bool street,params Vector2[] points){
            Name=name;Ward=ward;Width=width;Street=street;Points=points;Path=KingdomCurve(points);
        }
    }
    static readonly Vector2[] vesperSpine={new(-31,18),new(-36,18),new(-46,18),new(-56,21),new(-70,31),
        new(-82,45),new(-92,59),new(-101,78),new(-109,99),new(-101,122),new(-83,139),new(-61,153),new(-43,175),new(-20,194),new(-1,205)};
    static readonly Vector2[] candleSpine={new(31,18),new(36,18),new(47,18),new(58,28),new(74,38),new(89,43),new(103,57),
        new(111,78),new(104,96),new(85,111),new(77,132),new(67,155),new(44,181),new(20,197),new(-1,205)};
    static readonly Vector2[] crownSpine={new(11,37),new(11,42),new(11,52),new(8,66),new(11,89),new(11,111),
        new(7,133),new(14,152),new(19,175),new(20,197),new(-1,205),new(0,226)};
    static readonly Vector2[] southWest={new(-12,-29),new(-12,-34),new(-12,-44),new(-23,-57),new(-40,-62),
        new(-58,-53),new(-75,-37),new(-83,-17),new(-83,5),new(-82,45)};
    static readonly Vector2[] southEast={new(17,-29),new(17,-34),new(17,-44),new(32,-57),new(48,-62),
        new(66,-53),new(87,-42),new(102,-24),new(105,-5),new(105,16),new(103,57)};
    static readonly Vector2[] lanternCross={new(-101,78),new(-81,72),new(-64,67),new(-43,71),new(-25,70),new(-6,63),
        new(8,66),new(26,58),new(44,57),new(62,63),new(79,66),new(98,72),new(111,78)};
    static readonly Vector2[] bellCross={new(-109,99),new(-86,95),new(-66,91),new(-47,93),new(-29,101),new(-10,109),
        new(11,111),new(34,103),new(52,102),new(66,111),new(85,111)};
    static readonly Vector2[] laceTerrace={new(-83,139),new(-68,126),new(-52,125),new(-37,134),new(-22,134),new(-7,130),
        new(7,133),new(25,131),new(46,121),new(66,118),new(85,111)};
    static readonly Vector2[] underBell={new(-61,153),new(-42,152),new(-23,155),new(-7,154),new(14,152),
        new(31,146),new(49,147),new(67,155)};
    static readonly Vector2[] westRim={new(-82,45),new(-105,43),new(-124,49),new(-136,68),new(-137,91),new(-126,108),new(-101,122)};
    static readonly Vector2[] eastRim={new(105,16),new(126,27),new(134,49),new(135,73),new(127,91),new(104,96)};
    static readonly Vector2[] vesperStairs={new(-82,45),new(-72,50),new(-66,56),new(-64,67)};
    static readonly Vector2[] copperCut={new(74,38),new(74,50),new(76,60),new(79,66)};
    static readonly Vector2[] smokeCut={new(-83,-17),new(-65,-12),new(-57,1),new(-53,13),new(-56,21)};
    static readonly Vector2[] dyersLane={new(105,-5),new(87,-7),new(72,1),new(61,9),new(58,28)};
    static readonly Vector2[] terraceStair={new(-66,91),new(-57,102),new(-54,113),new(-52,125)};
    static readonly Vector2[] lamplightCut={new(52,102),new(50,109),new(46,121)};
    static readonly Vector2[] westShelf={new(-101,122),new(-121,132),new(-128,153),new(-118,173),new(-98,183),new(-76,182),new(-43,175)};
    static readonly Vector2[] eastShelf={new(104,96),new(118,111),new(127,131),new(119,154),new(106,170),
        new(88,176),new(70,171),new(67,155)};
    static readonly KingdomRoad[] kingdomRoads={
        new("Vesper Steps",0,6.3f,true,vesperSpine),new("Candlewick Lane",1,6.3f,true,candleSpine),
        new("Crown Lantern Road",3,7.24f,true,crownSpine),new("Weavers South",4,6.28f,true,southWest),
        new("Fullers South",4,6.65f,true,southEast),new("Lantern Terrace",2,6.42f,true,lanternCross),
        new("Bell Cross",2,6.1f,true,bellCross),new("Lace Terrace",2,5.5f,true,laceTerrace),
        new("Underbell",3,6.2f,true,underBell),new("Vesper Outer Rows",0,5.6f,true,westRim),
        new("Candlewick Outer Rows",1,5.6f,true,eastRim),new("Vesper Stone Steps",0,4.95f,false,vesperStairs),
        new("Copper Cut",1,4.48f,true,copperCut),new("Smoke Alley",4,4.52f,true,smokeCut),
        new("Dyers' Galleries",1,5.2f,true,dyersLane),new("Stair of Bells",2,5.0f,false,terraceStair),
        new("Lamplight Cut",2,4.6f,true,lamplightCut),new("West Belfry Shelf",0,5.75f,true,westShelf),
        new("East Belfry Shelf",1,5.8f,true,eastShelf)
    };
    public static IReadOnlyList<Vector2[]> SolvathKingdomWalkingRoutes=>kingdomWalk;
    static readonly Vector2[][] kingdomWalk=GatherKingdomPaths();
    static Vector2[][] GatherKingdomPaths(){
        var a=new Vector2[kingdomRoads.Length][];
        for(int i=0;i<a.Length;i++)a[i]=kingdomRoads[i].Path;
        return a;
    }
    static readonly Vector2[][] kingdomResidents={
        LoopKingdom((0,7,9),(9,6,0),(0,5,7)), // Vesper Steps
        LoopKingdom((1,6,8),(10,5,0),(4,9,10)), // Candlewick East
        LoopKingdom((5,6,0),(0,7,8),(6,0,6),(2,5,3)), // Lantern Terraces
        LoopKingdom((2,5,10),(1,14,9),(6,10,6)), // Bellmantle Climb
        LoopKingdom((3,7,9),(0,5,3),(13,4,0)) // South Weavers
    };
    public static IReadOnlyList<Vector2[]> SolvathKingdomResidentLoops=>kingdomResidents;
    static Vector2[] LoopKingdom(params (int road,int from,int to)[] segments){
        var loop=new List<Vector2>();
        foreach(var leg in segments){
            var road=kingdomRoads[leg.road];
            if(leg.from>=road.Points.Length||leg.to>=road.Points.Length)continue;
            var first=road.Points[leg.from];var last=road.Points[leg.to];
            int a=KingdomPointIndex(road.Path,first),b=KingdomPointIndex(road.Path,last);
            int step=a<=b?1:-1;
            for(int i=a;;i+=step){
                if(loop.Count==0||(loop[loop.Count-1]-road.Path[i]).sqrMagnitude>.001f)loop.Add(road.Path[i]);
                if(i==b)break;
            }
        }
        if(loop.Count>2&&(loop[0]-loop[loop.Count-1]).sqrMagnitude<.01f)loop.RemoveAt(loop.Count-1);
        return loop.ToArray();
    }
    static int KingdomPointIndex(Vector2[] path,Vector2 x){
        float min=float.MaxValue;int id=0;
        for(int i=0;i<path.Length;i++){
            float d=(path[i]-x).sqrMagnitude;
            if(d<min){min=d;id=i;}
        }
        return id;
    }
    static Vector2[] KingdomCurve(Vector2[] p){
        var result=new List<Vector2>{p[0]};
        for(int j=0;j<p.Length-1;j++){
            var a=p[Mathf.Max(0,j-1)];var b=p[j];var c=p[j+1];var d=p[Mathf.Min(j+2,p.Length-1)];
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(b,c)/2.85f));
            for(int k=1;k<=n;k++){
                float t=k/(float)n,t2=t*t,t3=t*t*t;
                result.Add(.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3));
            }
        }
        return result.ToArray();
    }
    public static Vector3 SolvathKingdomFootView=>KingdomWorld(new Vector2(-65.9f,28.1f),SolvathKingdomFloor(-65.9f,28.1f)+1.67f);
    public static Vector3 SolvathKingdomHorseView=>KingdomWorld(new Vector2(16.7f,154.25f),SolvathKingdomFloor(16.7f,154.25f)+2.65f);
    public static Vector3 SolvathKingdomHorseTarget=>KingdomWorld(new Vector2(-4,218),38);
    static Vector3 KingdomWorld(Vector2 p,float y)=>CivicAt(p.x,p.y,y);
    public int SolvathKingdomHouseCount {get;private set;}

    static bool KingdomOldWard(float x,float z)=>Mathf.Abs(x)<=37&&z>=-35&&z<=43;
    static bool InSolvathKingdomLocal(float x,float z)=>
        x>KingdomWest+1&&x<KingdomEast-1&&z>KingdomSouth+1&&z<KingdomNorth-1;
    static float KingdomEase(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static float KingdomRawHeight(float x,float z){
        float edges=Mathf.Max(Mathf.Abs(x)-37,Mathf.Max(-35-z,z-43));
        float seam=KingdomEase(0,18,edges);
        float hill=KingdomEase(48,218,z)*19.6f;
        float vesper=KingdomEase(-21,-119,x)*(2.7f+5.4f*KingdomEase(-41,100,z));
        float candle=KingdomEase(34,132,x)*(2.7f+3.9f*KingdomEase(-18,94,z));
        float apron=KingdomEase(-42,-76,z)*3.36f;
        float moss=(Mathf.PerlinNoise(x*.023f+17,z*.023f+6)-.39f)*1.75f;
        float apronCrowns=(1-KingdomEase(24,58,Mathf.Abs(x)))*KingdomEase(186,215,z);
        return Mathf.Lerp(-.046f,Mathf.Lerp(hill+vesper+candle+apron+moss,20.3f,apronCrowns),seam);
    }
    public static float SolvathKingdomFloor(float localX,float localZ){
        if(KingdomOldWard(localX,localZ))return 0;
        float x=Mathf.Floor(localX/KingdomGrid)*KingdomGrid,z=Mathf.Floor(localZ/KingdomGrid)*KingdomGrid;
        float u=(localX-x)/KingdomGrid,v=(localZ-z)/KingdomGrid;
        float a=KingdomRawHeight(x,z),b=KingdomRawHeight(x+KingdomGrid,z),c=KingdomRawHeight(x,z+KingdomGrid),
            d=KingdomRawHeight(x+KingdomGrid,z+KingdomGrid);
        return u+v<=1?a+(b-a)*u+(c-a)*v:d+(c-d)*(1-u)+(b-d)*(1-v);
    }
    static float KingdomDistanceSq(Vector2 p,Vector2 a,Vector2 b){
        Vector2 d=b-a;
        return (p-a-d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude))).sqrMagnitude;
    }
    static float KingdomRoadMargin(Vector2 p){
        float nearest=9999;
        foreach(var road in kingdomRoads){
            int n=road.Path.Length;
            // The coarse centerline is enough to reject distant roads before detailed checks.
            float last=999999;
            for(int i=1;i<road.Points.Length;i++)last=Mathf.Min(last,KingdomDistanceSq(p,road.Points[i-1],road.Points[i]));
            if(last>(nearest+road.Width*.5f+5)*(nearest+road.Width*.5f+5))continue;
            float d=999999;
            for(int i=1;i<n;i++)d=Mathf.Min(d,KingdomDistanceSq(p,road.Path[i-1],road.Path[i]));
            nearest=Mathf.Min(nearest,Mathf.Sqrt(d)-road.Width*.5f);
        }
        return nearest;
    }

    struct KingdomLot {
        public Vector2 p,r,f,size;
        public float high,y;
        public int seed,ward,style;
    }
    readonly List<KingdomLot> kingdomLots=new();
    static float KingdomFootRadius(KingdomLot a,Vector2 axis)=>Mathf.Abs(Vector2.Dot(a.r,axis))*a.size.x*.5f+Mathf.Abs(Vector2.Dot(a.f,axis))*a.size.y*.5f;
    static bool KingdomOverlap(KingdomLot a,KingdomLot b){
        var d=b.p-a.p;
        if(d.sqrMagnitude>18*18)return false;
        bool Gap(Vector2 axis)=>Mathf.Abs(Vector2.Dot(d,axis))>KingdomFootRadius(a,axis)+KingdomFootRadius(b,axis)+.37f;
        return !Gap(a.r)&&!Gap(a.f)&&!Gap(b.r)&&!Gap(b.f);
    }
    bool KingdomPlotOK(KingdomLot lot){
        var p=lot.p;
        if(!InSolvathKingdomLocal(p.x,p.y)||Mathf.Abs(p.x)>141||p.y>192||p.y< -68)return false;
        if(Mathf.Abs(p.x)<39&&p.y> -37&&p.y<45)return false;
        if(Mathf.Abs(p.x)<22&&p.y>185)return false;
        foreach(var old in kingdomLots)if(KingdomOverlap(lot,old))return false;
        var high=lot.size*.5f;
        for(int x=-1;x<=1;x++){
            for(int z=-1;z<=1;z++){
                var q=p+lot.r*(x*high.x)+lot.f*(z*high.y);
                if(KingdomOldWard(q.x,q.y)||KingdomRoadMargin(q)<.12f||!InSolvathKingdomLocal(q.x,q.y))return false;
            }
        }
        return true;
    }
    void BuildKingdomPlots(){
        var rng=new System.Random(514032);
        float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
        kingdomLots.Clear();
        foreach(var road in kingdomRoads){
            if(!road.Street)continue;
            for(int side=-1;side<=1;side+=2){
                float at=R(1.1f,4.7f);
                for(int i=1;i<road.Path.Length;i++){
                    var d=road.Path[i]-road.Path[i-1];
                    float length=d.magnitude;
                    at-=length;
                    if(at>0)continue;
                    var center=road.Path[i]+d.normalized*at;
                    float w=R(5.1f,8.65f),dep=R(5.95f,10.64f),buildHeight=R(7.5f,14.6f);
                    if(rng.Next(10)==2)buildHeight+=R(2.45f,6.8f);
                    var outwards=new Vector2(d.y,-d.x).normalized*side;
                    var forward=-outwards;
                    var right=new Vector2(forward.y,-forward.x);
                    int seed=rng.Next(12,190890);
                    float twist=R(-.13f,.13f);
                    var turned=(forward+right*twist).normalized;
                    right=new Vector2(turned.y,-turned.x);
                    var p=center+outwards*(road.Width*.5f+dep*.5f+R(.59f,1.89f));
                    var home=new KingdomLot{p=p,r=right,f=turned,size=new(w,dep),high=buildHeight,
                        seed=seed,ward=road.Ward,style=(seed/7+road.Ward)%7,y=SolvathKingdomFloor(p.x,p.y)};
                    at+=w+R(.92f,2.48f);
                    if(KingdomPlotOK(home))kingdomLots.Add(home);
                }
            }
        }
        SolvathKingdomHouseCount=kingdomLots.Count;
    }

    void CutOldWardWalls(SolvathMesh b){
        void Split(bool vertical,float fixedAxis,float a,float end,params float[] portals){
            foreach(float center in portals){Make(a,center-4.85f);a=center+4.85f;}
            Make(a,end);
            void Make(float lo,float hi){
                if(hi<=lo+.18f)return;
                float c=(lo+hi)*.5f;
                if(vertical)CivicWall(b,fixedAxis,c,1.3f,hi-lo);else CivicWall(b,c,fixedAxis,hi-lo,1.3f);
            }
        }
        Split(true,-36,-34.45f,42.5f,18);
        Split(true,36,-34.45f,42.5f,18);
        Split(false,42,-36,36,11);
        Split(false,-34,-36,36,-12,17);
    }
    void BuildSolvathKingdom(){
        BuildKingdomGround();
        BuildKingdomPlots();
        BuildKingdomHouses();
        BuildKingdomStreets();
        BuildKingdomCastle();
        BuildKingdomOldWardDetails();
    }
    void BuildKingdomGround(){
        const int tile=36,unit=KingdomGrid;
        for(int startZ=KingdomSouth;startZ<KingdomNorth;startZ+=tile)
        for(int startX=KingdomWest;startX<KingdomEast;startX+=tile){
            var b=new SolvathMesh();
            for(int z=startZ;z<Mathf.Min(startZ+tile,KingdomNorth);z+=unit)
            for(int x=startX;x<Mathf.Min(startX+tile,KingdomEast);x+=unit){
                Vector3 P(float a,float c)=>KingdomWorld(new(a,c),KingdomRawHeight(a,c));
                var at=new Vector2(x+unit*.5f,z+unit*.5f);
                float dirty=Mathf.PerlinNoise(at.x*.093f+7,at.y*.074f+2);
                int pigment=KingdomRoadMargin(at)<4?dirty>.69f?63:dirty>.41f?61:60:
                    dirty>.72f?62:dirty>.46f?60:dirty>.30f?55:52;
                var a=P(x,z);var r=P(x+unit,z);var f=P(x,z+unit);var c=P(x+unit,z+unit);
                b.Face(pigment,a,f,r);b.Face(pigment,r,f,c);
            }
            if(b.vertices.Count>0)SolRender($"Solvath Kingdom / street ground {startX} {startZ}",b,true);
        }
        SolSolid("Kingdom west cliff line",CivicAt(KingdomWest+.9f,82,14),new Vector3(1.2f,50,316));
        SolSolid("Kingdom east cliff line",CivicAt(KingdomEast-.9f,82,14),new Vector3(1.2f,50,316));
        SolSolid("Kingdom south curtain",CivicAt(-2,KingdomSouth+.9f,14),new Vector3(308,50,1.2f));
        SolSolid("Kingdom north cliff line",CivicAt(-2,KingdomNorth-.9f,20),new Vector3(308,62,1.2f));
    }
 }
}
