using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Baked street centers plus clearance-tested joints. Social choices never steer
    // directly toward a point through a wall, and the renderer still uses one mesh.
    sealed class CivicStreet {
        public Vector2 at;
        public bool post;
        public readonly List<CivicLink> links=new(5);
        public CivicStreet(Vector2 position){at=position;}
    }
    readonly struct CivicLink {
        public readonly int to;
        public readonly float clearance;
        public CivicLink(int node,float lane){to=node;clearance=lane;}
    }
    enum CivicIntent { Roam, Home, Class, Work, Market, Family }
    sealed class CivicRoutine {
        public uint random;
        public int id,node,home,goal=-1,last=-1,part,claimed=-1;
        public readonly List<int> trail=new(14);
        public CivicIntent intent;
        public float wait,walkClock,edgeDistance,offset,lane,temper,jitter,fx;
        public bool onEdge,departed;
        public CivicWalker social;
        public CivicVendor customerAt,owns;
    }
    sealed class CivicVendor {
        public CivicWalker host,guest;
        public string homeName;
        public int post,front,home,turns;
        public float opens,closes,claimUntil,next;
    }
    readonly List<CivicStreet> civicStreets=new();
    readonly Dictionary<Vector2Int,int> civicStreetPositions=new();
    readonly List<int[]> civicSeedStreets=new();
    readonly List<CivicVendor> civicVendors=new();
    readonly Dictionary<Vector2Int,int> civicTraffic=new(128);
    int[] civicHeadNext,civicSearchParent,civicSearchDepth,civicSearchIds,civicSearchStamp,civicStopOwner;
    int civicVisitMark,civicPlanLimit;
    float civicRoutineTime,civicTrafficAt,civicOutsideTick;
    int civicActiveChats,civicBranchJoins;
    const float CivicSearchCell=1.7f;
    const float CivicLaneWidth=.81f;

    static float CivicStreetY(Vector2 at)=>SolvathKingdomFloor(at.x,at.y);
    static Vector2 CivicAcross(Vector2 d)=>new(d.y,-d.x);
    static Vector2Int CivicBucket(Vector2 at)=>new(Mathf.FloorToInt(at.x/CivicSearchCell),Mathf.FloorToInt(at.y/CivicSearchCell));

    void BuildCivicRoutines(){
        civicStreets.Clear();civicStreetPositions.Clear();civicSeedStreets.Clear();civicVendors.Clear();civicBranchJoins=0;
        Physics.SyncTransforms();
        for(int i=0;i<civicRoutes.Length;i++)civicSeedStreets.Add(MapCivicRoute(civicRoutes[i],true,true));
        for(int i=0;i<SolvathKingdomResidentLoops.Count;i++)civicSeedStreets.Add(MapCivicRoute(SolvathKingdomResidentLoops[i],true,false));
        foreach(var road in kingdomRoads)MapCivicRoute(road.Path,false,false);

        // Nearby old-ward intersections and square entrances, not a line through a building.
        // Some come from different hand-authored loops and some cut a corner in a broad plaza.
        AddCivicStreet(new Vector2(-29.6f,18));
        AddCivicStreet(new Vector2(-25.3f,17.6f));
        AddCivicStreet(new Vector2(27,17.9f));
        AddCivicStreet(new Vector2(11,33));
        AddCivicStreet(new Vector2(-10,-30));
        AddCivicStreet(new Vector2(15.3f,-30));
        AddCivicStreet(new Vector2(-19.79f,9.58f)); // pastry stand side aisle
        AddCivicStreet(new Vector2(-15.13f,9.57f));
        AddCivicStreet(new Vector2(-13.38f,10.68f));
        AddCivicStreet(new Vector2(-9.84f,10.80f));
        AddCivicStreet(new Vector2(-15.15f,-10.1f));
        AddCivicStreet(new Vector2(-16.77f,-12));
        AddCivicStreet(new Vector2(-12.1f,-9.4f));
        AddCivicStreet(new Vector2(-21.03f,6.22f));
        AddCivicStreet(new Vector2(-21,-2.71f));
        AddCivicStreet(new Vector2(-21.1f,1.03f));
        AddCivicStreet(new Vector2(-23.5f,1.03f));
        AddCivicStreet(new Vector2(-22.63f,-2.81f));
        AddCivicStreet(new Vector2(-24.85f,-2.86f));

        // Three physical Embermarket counters. The historic west stall backs
        // onto the guildhouse: its usable patron spot is the public side aisle.
        RegisterCivicVendor(5,new Vector2(-23,10.77f),new Vector2(-20.92f,10.42f),
            new Vector2(-26.94f,-2.88f),"Ember smith frontage",7.35f,18.05f);
        RegisterCivicVendor(15,new Vector2(-17.4f,10.77f),new Vector2(-17.4f,8.43f),
            new Vector2(-25.94f,.93f),"Market guild doorstep",8.05f,18.35f);
        RegisterCivicVendor(6,new Vector2(-11.8f,10.77f),new Vector2(-11.8f,8.43f),
            new Vector2(-18.9f,-13.49f),"Ashwood bakery frontage",7,17.25f);
        RegisterStreetVendor(10,CivicJob.Mage,5,5,8.6f,17.6f);
        RegisterStreetVendor(9,CivicJob.Smith,1,7,7.9f,18.3f);
        RegisterStreetVendor(9,CivicJob.Food,1,8,8.45f,17.65f);
        RegisterStreetVendor(11,CivicJob.Food,2,7,8.3f,19.1f);

        int count=civicStreets.Count;
        for(int a=0;a<count;a++){
            var here=civicStreets[a];
            if(!KingdomOldWard(here.at.x,here.at.y))continue;
            // A cap on degree avoids huge fan-outs at grid intersections.
            for(int b=a+1;b<count&&here.links.Count<6;b++){
                var there=civicStreets[b];float gap=(here.at-there.at).sqrMagnitude;
                if(gap<.12f||gap>5.8f*5.8f||there.links.Count>=6)continue;
                if(LinkCivicStreet(a,b))civicBranchJoins++;
            }
        }
        // Reserved targets get their own final arrival link even if the street degree is already full.
        for(int i=civicVendors.Count-1;i>=0;i--){
            var stand=civicVendors[i];
            ConnectCivicPost(stand.post);ConnectCivicPost(stand.front);ConnectCivicPost(stand.home);
            if(civicStreets[stand.post].links.Count==0||civicStreets[stand.front].links.Count==0||
                civicStreets[stand.home].links.Count==0)civicVendors.RemoveAt(i);
        }
        civicHeadNext=new int[civicWalkers.Count];
        civicSearchParent=new int[count];civicSearchDepth=new int[count];civicSearchIds=new int[count];civicSearchStamp=new int[count];civicStopOwner=new int[count];
        ResetCivicRoutines();
    }

    void RegisterStreetVendor(int route,CivicJob role,int road,int point,float opens,float closes){
        int index=civicWalkers.FindIndex(p=>p.route==route&&p.job==role);
        if(index<0)return;
        var strand=kingdomRoads[road];
        int n=KingdomPointIndex(strand.Path,strand.Points[point]);
        Vector2 at=strand.Path[n];
        var direction=(strand.Path[Mathf.Min(strand.Path.Length-1,n+1)]-strand.Path[Mathf.Max(0,n-1)]).normalized;
        var cross=CivicAcross(direction);
        Vector2 home=at+direction*5f;
        float closest=42*42;
        foreach(var plot in kingdomLots){
            Vector2 approach=plot.p+plot.f*(plot.size.y*.5f+.64f);
            float d=(approach-at).sqrMagnitude;
            if(d>12*12&&d<closest&&CivicStreetClear(approach,.29f)){home=approach;closest=d;}
        }
        RegisterCivicVendor(index,at+cross*1.91f,at+cross*.47f+direction*.40f,home,CivicWard(route)+" house frontage",opens,closes);
    }

    void RegisterCivicVendor(int host,Vector2 post,Vector2 front,Vector2 home,string homeName,float opens,float closes){
        if(host<0||host>=civicWalkers.Count||!CivicStreetClear(post,.29f)||!CivicStreetClear(front,.29f)||!CivicStreetClear(home,.29f))return;
        int a=AddCivicStreet(post),b=AddCivicStreet(front),c=AddCivicStreet(home);
        civicStreets[a].post=civicStreets[b].post=civicStreets[c].post=true;
        civicVendors.Add(new CivicVendor{host=civicWalkers[host],post=a,front=b,home=c,homeName=homeName,opens=opens,closes=closes});
    }
    void ConnectCivicPost(int post){
        var node=civicStreets[post];
        for(int attempt=0;attempt<2;attempt++){
            int best=-1;float distance=8.7f*8.7f;
            for(int i=0;i<civicStreets.Count;i++){
                if(i==post||civicStreets[i].post||node.links.Exists(x=>x.to==i))continue;
                float d=(node.at-civicStreets[i].at).sqrMagnitude;
                if(d>=distance||d<.105f||!CivicStreetLinkClear(node.at,civicStreets[i].at,0))continue;
                distance=d;best=i;
            }
            if(best>=0)LinkCivicStreet(post,best);
        }
    }

    int[] MapCivicRoute(Vector2[] route,bool closed,bool split){
        if(route==null||route.Length<2)return System.Array.Empty<int>();
        var nodes=new List<int>(route.Length*(split?4:1));
        int edges=closed?route.Length:route.Length-1;
        for(int seg=0;seg<edges;seg++){
            var a=route[seg];var b=route[(seg+1)%route.Length];
            int cuts=split?Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/3.4f)):1;
            for(int i=0;i<cuts;i++)nodes.Add(AddCivicStreet(Vector2.Lerp(a,b,(float)i/cuts)));
        }
        if(!closed)nodes.Add(AddCivicStreet(route[route.Length-1]));
        for(int i=1;i<nodes.Count;i++)LinkCivicStreet(nodes[i-1],nodes[i]);
        if(closed)LinkCivicStreet(nodes[nodes.Count-1],nodes[0]);
        return nodes.ToArray();
    }
    int AddCivicStreet(Vector2 at){
        var key=new Vector2Int(Mathf.RoundToInt(at.x*8),Mathf.RoundToInt(at.y*8));
        if(civicStreetPositions.TryGetValue(key,out int id))return id;
        id=civicStreets.Count;civicStreets.Add(new CivicStreet(at));civicStreetPositions.Add(key,id);return id;
    }
    bool LinkCivicStreet(int a,int b){
        if(a==b||civicStreets[a].links.Exists(x=>x.to==b))return false;
        var p=civicStreets[a].at;var q=civicStreets[b].at;
        if(!CivicStreetLinkClear(p,q,0))return false;
        float w=CivicStreetLinkClear(p,q,CivicLaneWidth)?CivicLaneWidth:CivicStreetLinkClear(p,q,.40f)?.40f:0;
        civicStreets[a].links.Add(new CivicLink(b,w));civicStreets[b].links.Add(new CivicLink(a,w));return true;
    }
    static bool CivicStreetLinkClear(Vector2 a,Vector2 b,float width){
        var across=CivicAcross((b-a).normalized)*width;
        int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/1.11f));
        for(int i=0;i<=n;i++){
            var at=Vector2.Lerp(a,b,i/(float)n);
            if(!CivicStreetClear(at,.28f)||width>0&&(!CivicStreetClear(at+across,.28f)||!CivicStreetClear(at-across,.28f)))return false;
        }
        return true;
    }
    static bool CivicStreetClear(Vector2 p,float radius){
        if(!InSolvathKingdomLocal(p.x,p.y))return false;
        Vector3 foot=CivicAt(p.x,p.y,CivicStreetY(p));
        if(!Physics.Raycast(foot+Vector3.up*.73f,Vector3.down,out var floor,1.07f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||Mathf.Abs(floor.point.y-foot.y)>.225f||floor.normal.y<.68f)return false;
        return !Physics.CheckCapsule(foot+Vector3.up*.35f,foot+Vector3.up*1.42f,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    static float CivicRandom(CivicRoutine r){
        uint x=r.random;x^=x<<13;x^=x>>17;x^=x<<5;r.random=x;
        return (x&16777215u)/16777216f;
    }
    static float CivicRange(CivicRoutine r,float low,float high)=>Mathf.Lerp(low,high,CivicRandom(r));
    int CivicSeedNode(int route,int offset){
        int[] options=civicSeedStreets[route];
        if(options.Length==0)return 0;
        for(int i=0;i<options.Length;i++){
            int id=options[(offset+i)%options.Length];
            if(!civicStreets[id].post&&civicStreets[id].links.Count>0)return id;
        }
        for(int id=0;id<civicStreets.Count;id++)if(civicStreets[id].links.Count>0)return id;
        return 0;
    }
    void ResetCivicRoutines(){
        if(civicStreets.Count==0||civicHeadNext==null)return;
        civicRoutineTime=0;civicTrafficAt=-1;civicOutsideTick=0;civicActiveChats=0;
        for(int n=0;n<civicStopOwner.Length;n++)civicStopOwner[n]=-1;
        foreach(var v in civicVendors){v.guest=null;v.next=0;v.turns=0;v.claimUntil=0;}
        for(int i=0;i<civicWalkers.Count;i++){
            var p=civicWalkers[i];var r=p.routine??=new CivicRoutine();
            r.id=i;r.random=unchecked(0x1492ec87u+(uint)(i+1)*0x79cf5a63u+(uint)civic.day*0x40f8713u);
            if(r.random==0)r.random=1;
            int n=civicSeedStreets[p.route].Length;
            int slot=p.route>=civicRoutes.Length?(i-56)%8:-1;
            int node=CivicSeedNode(p.route,slot>=0?(int)(n*(slot+CivicRange(r,.14f,.84f))/8):Mathf.FloorToInt(CivicRandom(r)*n));
            if(p.familyLeader!=null){
                int parent=p.familyLeader.routine.node;
                var exits=civicStreets[parent].links;
                if(exits.Count>0)node=exits[(i/2)%exits.Count].to;
            }
            r.node=r.home=node;r.goal=r.last=r.claimed=-1;r.part=0;r.trail.Clear();
            r.walkClock=0;r.edgeDistance=r.offset=0;r.lane=0;r.temper=CivicRange(r,.83f,1.15f);
            r.jitter=CivicRange(r,.23f,1.50f);r.fx=CivicRange(r,0,1);
            r.wait=CivicRange(r,.22f,6.5f);r.onEdge=r.departed=false;
            r.customerAt=r.owns=null;r.social=null;r.intent=CivicIntent.Roam;
            p.position=civicStreets[node].at;p.facing=new Vector2(CivicRange(r,-1,1),CivicRange(r,-1,1)).normalized;
            p.phase=CivicRange(r,0,Mathf.PI*2);p.walking=false;SetCivicFloor(p);
        }
        foreach(var v in civicVendors){
            var p=v.host;var r=p.routine;r.owns=v;
            bool atWork=CivicVendorOpen(v);
            r.home=v.home;r.node=r.goal=atWork?v.post:v.home;r.intent=atWork?CivicIntent.Work:CivicIntent.Home;
            r.wait=CivicRange(r,.45f,2.1f);r.departed=false;
            p.position=civicStreets[r.node].at;
            p.facing=(civicStreets[atWork?v.front:v.post].at-p.position).normalized;SetCivicFloor(p);
        }
    }
    bool CivicVendorOpen(CivicVendor v)=>!CivicIsNight&&CivicHour>=v.opens&&CivicHour<v.closes;
    bool AtCivicCounter(CivicWalker p)=>p.routine?.owns!=null&&p.routine.node==p.routine.owns.post&&!p.routine.onEdge&&CivicVendorOpen(p.routine.owns);
    void TickCivicRoutines(float dt){
        civicRoutineTime+=dt;
        // Refresh an allocation-free 1.7m traffic grid periodically, not through per-NPC scene searches.
        if(civicRoutineTime>=civicTrafficAt){
            civicTrafficAt=civicRoutineTime+.12f;
            civicTraffic.Clear();
            for(int i=civicWalkers.Count-1;i>=0;i--){
                var cell=CivicBucket(civicWalkers[i].position);
                civicHeadNext[i]=civicTraffic.TryGetValue(cell,out int head)?head:-1;
                civicTraffic[cell]=i;
            }
        }
        foreach(var v in civicVendors)
            if(v.guest!=null&&(!CivicVendorOpen(v)||civicRoutineTime>=v.claimUntil))
                EndCivicVisit(v.guest);
        civicPlanLimit=3;
        foreach(var p in civicWalkers)StepCivicRoutine(p,dt);
    }
    void StepCivicRoutine(CivicWalker p,float dt){
        var r=p.routine;
        if(p==civicTalk){
            FaceCivic(p,new Vector2(walker.position.x-CivicOrigin.x,walker.position.z-CivicOrigin.z));
            p.walking=false;return;
        }
        if(AtCivicCounter(p)){
            var v=r.owns;
            if(v.guest!=null&&v.guest.routine.node==v.front&&!v.guest.routine.onEdge)
                FaceCivic(p,v.guest.position);
            else FaceCivic(p,civicStreets[v.front].at);
            p.walking=false;return;
        }
        if(r.owns!=null&&!CivicVendorOpen(r.owns)&&r.node==r.owns.home&&!r.onEdge){
            // Home is a real door frontage, not a hidden vendor copy. Stand clear
            // of the street until morning; the next open hour starts a fresh walk.
            p.walking=false;r.wait=0;r.trail.Clear();r.part=0;return;
        }
        if(r.wait>0){
            r.wait-=dt;p.walking=false;
            if(r.social!=null&&r.social!=p)FaceCivic(p,r.social.position);
            if(r.customerAt!=null&&r.node==r.customerAt.front)FaceCivic(p,r.customerAt.host.position);
            return;
        }
        if(r.social!=null){
            if(r.social.routine.social==p)r.social.routine.social=null;
            r.social=null;if(civicActiveChats>0)civicActiveChats--;
        }
        if(r.customerAt!=null&&r.node==r.customerAt.front&&!r.onEdge)EndCivicVisit(p);
        if(r.onEdge){
            AdvanceCivicStreet(p,dt);return;
        }
        if(r.part>=r.trail.Count){
            p.walking=false;
            if(civicPlanLimit>0){
                civicPlanLimit--;
                PickCivicRoutine(p);
            }
            return;
        }
        int next=r.trail[r.part];
        if(next==r.node){r.part++;return;}
        var links=civicStreets[r.node].links;
        for(int i=0;i<links.Count;i++)if(links[i].to==next){r.lane=links[i].clearance;break;}
        r.onEdge=true;r.departed=true;r.edgeDistance=r.offset=0;
        AdvanceCivicStreet(p,dt);
    }

    static void FaceCivic(CivicWalker p,Vector2 at){
        Vector2 d=at-p.position;
        if(d.sqrMagnitude>.028f)p.facing=d.normalized;
    }
    void AdvanceCivicStreet(CivicWalker p,float dt){
        var r=p.routine;int to=r.trail[r.part];
        Vector2 a=civicStreets[r.node].at,b=civicStreets[to].at;
        Vector2 d=b-a;float length=Mathf.Max(.026f,d.magnitude);
        Vector2 facing=d/length,across=CivicAcross(facing);
        float pace=p.pace*r.temper*(r.intent==CivicIntent.Market?1.12f:r.intent==CivicIntent.Family?.88f:1);
        float side=r.lane*Mathf.Lerp(.38f,.89f,r.fx)+r.lane*.08f*Mathf.Sin(r.walkClock*.80f+r.jitter);
        float speed=1,veer=side;
        Vector2Int cell=CivicBucket(p.position);
        for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
            if(!civicTraffic.TryGetValue(new Vector2Int(cell.x+x,cell.y+z),out int j))continue;
            for(int k=0;j>=0&&k<12;j=civicHeadNext[j],k++){
                var other=civicWalkers[j];if(other==p)continue;
                Vector2 gap=other.position-p.position;
                if(gap.sqrMagnitude>1.75f*1.75f)continue;
                float ahead=Vector2.Dot(facing,gap),lateral=Vector2.Dot(across,gap);
                if(ahead<-.09f||ahead>1.52f||Mathf.Abs(lateral)>.72f)continue;
                bool aligned=Vector2.Dot(facing,other.facing)>.36f;
                if(r.lane>.6f&&aligned&&other.walking&&other.pace<p.pace*1.07f&&lateral>-.38f){
                    veer=-r.lane*.84f;
                    if(ahead<.87f&&Mathf.Abs(lateral)<.42f)speed=Mathf.Min(speed,.58f);
                }else{
                    // Opposing walkers stay to their own right. The stronger yield is
                    // deterministic, so a crowded narrow joint cannot deadlock.
                    if(r.lane>.38f&&lateral<=.34f)veer=r.lane*.96f;
                    if(ahead<1.29f&&Mathf.Abs(lateral)<.51f){
                        float floor=aligned||!other.walking?.18f:r.id<other.routine.id?.69f:.29f;
                        speed=Mathf.Min(speed,Mathf.Lerp(floor,1,Mathf.InverseLerp(.30f,1.22f,ahead)));
                    }
                }
            }
        }
        r.walkClock+=dt;
        float move=pace*speed*dt;
        r.edgeDistance=Mathf.Min(length,r.edgeDistance+move);
        float t=r.edgeDistance/length;
        float fade=Mathf.Min(Mathf.Clamp01(r.edgeDistance/.64f),Mathf.Clamp01((length-r.edgeDistance)/.64f));
        r.offset=Mathf.MoveTowards(r.offset,veer*fade,dt*(r.lane*2.7f+.27f));
        Vector2 dest=r.edgeDistance>=length?b:Vector2.Lerp(a,b,t)+across*(r.offset*fade);
        p.position=dest;p.facing=facing;p.walking=true;
        p.phase=(p.phase+move*5.1f)%(Mathf.PI*2);SetCivicFloor(p);
        if(r.edgeDistance<length)return;
        r.last=r.node;r.node=to;r.part++;r.onEdge=false;r.offset=0;
        if(r.part>=r.trail.Count)ArriveCivicRoutine(p);
    }

    void ArriveCivicRoutine(CivicWalker p){
        var r=p.routine;p.walking=false;
        switch(r.intent){
            case CivicIntent.Market:
                var stand=r.customerAt;
                if(stand!=null&&stand.guest==p&&stand.host.routine.node==stand.post&&!stand.host.routine.onEdge&&CivicVendorOpen(stand)){
                    r.wait=CivicRange(r,2.7f,5.8f);stand.turns++;
                    stand.claimUntil=civicRoutineTime+r.wait+.4f;
                    FaceCivic(p,stand.host.position);FaceCivic(stand.host,p.position);return;
                }
                EndCivicVisit(p);r.wait=CivicRange(r,.5f,1.9f);return;
            case CivicIntent.Work:r.wait=.35f;return;
            case CivicIntent.Home:r.wait=CivicRange(r,7,18);break;
            case CivicIntent.Class:r.wait=CivicRange(r,4,10);break;
            case CivicIntent.Family:r.wait=CivicRange(r,2.5f,6);break;
            default:r.wait=CivicRange(r,.65f,4.4f);break;
        }
        if(CivicRandom(r)<.34f)TryCivicSocial(p);
    }
    void EndCivicVisit(CivicWalker p){
        var r=p.routine;var stand=r.customerAt;
        if(stand==null)return;
        if(stand.guest==p){stand.guest=null;stand.next=civicRoutineTime+CivicRange(r,1.8f,5);}
        r.customerAt=null;
        if(r.intent==CivicIntent.Market)r.intent=CivicIntent.Roam;
    }
    void TryCivicSocial(CivicWalker p){
        if(civicActiveChats>=9||p.routine.owns!=null||p.routine.customerAt!=null)return;
        var r=p.routine;
        Vector2Int cell=CivicBucket(p.position);
        for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
            if(!civicTraffic.TryGetValue(new Vector2Int(cell.x+x,cell.y+z),out int j))continue;
            for(int n=0;j>=0&&n<10;j=civicHeadNext[j],n++){
                var q=civicWalkers[j];var s=q.routine;
                if(q==p||q==civicTalk||q.walking||s.onEdge||s.social!=null||s.customerAt!=null||s.owns!=null)continue;
                float sq=(p.position-q.position).sqrMagnitude;
                if(sq<.68f*.68f||sq>1.70f*1.70f||Mathf.Abs(p.ground-q.ground)>.25f)continue;
                if(Physics.Linecast(CivicResidentPoint(p,1),CivicResidentPoint(q,1),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                s.social=p;r.social=q;r.wait=s.wait=CivicRange(r,2.0f,4.9f);civicActiveChats++;
                FaceCivic(p,q.position);FaceCivic(q,p.position);return;
            }
        }
    }

    void PickCivicRoutine(CivicWalker p){
        var r=p.routine;r.part=0;r.trail.Clear();
        if(r.claimed>=0&&civicStopOwner[r.claimed]==r.id)civicStopOwner[r.claimed]=-1;
        r.claimed=-1;r.wait=.12f;
        // Walk to work at opening and away at closing. Class helpers keep to
        // Charterlight's actual plaza; the player's timetable and lessons are unchanged.
        if(r.owns!=null){
            bool open=CivicVendorOpen(r.owns);
            if(PlanCivicTo(p,open?r.owns.post:r.owns.home,open?CivicIntent.Work:CivicIntent.Home))return;
        }
        bool acad=p.job==CivicJob.Headmaster||p.job==CivicJob.Foundations||p.job==CivicJob.Herbs||p.job==CivicJob.History;
        if(acad&&CivicHour>=8.4f&&CivicHour<17.5f){
            int i=(r.id*5+9+civic.day)%civicSeedStreets[4].Length;
            if(PlanCivicTo(p,CivicSeedNode(4,i),CivicIntent.Class))return;
        }
        if((CivicIsNight||CivicHour>18.5f+r.fx*1.7f)&&CivicRandom(r)<.65f&&PlanCivicTo(p,r.home,CivicIntent.Home))return;
        // Each neighbor makes an independent shopping choice. An occupied or
        // closed vendor is simply skipped; this never interacts with player money.
        if(p.job!=CivicJob.Child&&r.owns==null&&!acad&&CivicRandom(r)<.46f&&TryCivicErrand(p))return;

        ExploreCivicStreet(r.node,17);
        Vector2 home=civicStreets[r.home].at;
        float radius=p.job==CivicJob.Child?18:p.route<civicRoutes.Length?38:52;
        float desired=CivicRange(r,9,25);
        int choice=-1;float best=-1000;
        for(int i=1;i<civicExploreCount;i++){
            int node=civicSearchIds[i];var goal=civicStreets[node];
            if(goal.post||node==r.last||node==r.goal||civicStopOwner[node]>=0)continue;
            float fromHome=Vector2.Distance(goal.at,home);
            if(fromHome>radius+4)continue;
            float distance=Vector2.Distance(goal.at,p.position);
            if(distance<3.2f)continue;
            float score=CivicRange(r,-5.2f,5.2f)-Mathf.Abs(desired-distance)*.35f-fromHome*.095f;
            if(CivicCrowded(goal.at,p))score-=4.7f;
            if(score>best){best=score;choice=node;}
        }
        if(choice<0){
            var links=civicStreets[r.node].links;
            if(links.Count==0){r.wait=5;return;}
            int offset=Mathf.FloorToInt(CivicRandom(r)*links.Count);
            for(int i=0;i<links.Count;i++){
                int n=links[(i+offset)%links.Count].to;
                if(civicStreets[n].post||civicStopOwner[n]>=0)continue;
                choice=n;break;
            }
            if(choice<0){r.wait=CivicRange(r,.38f,1.65f);return;}
        }
        if(!AssignCivicTrail(p,choice,CivicIntent.Roam)){r.wait=CivicRange(r,.5f,1.5f);return;}
        var child=p.familyChild;
        if(child!=null&&CivicHour>=12.5f&&CivicHour<18.6f&&!child.routine.onEdge&&child.routine.social==null&&
            child.routine.part>=child.routine.trail.Count&&(child.position-p.position).sqrMagnitude<12*12&&CivicRandom(r)<.49f){
            var space=civicStreets[choice].links;
            int nearby=space.Count>0?space[(r.id+choice)%space.Count].to:choice;
            if(PlanCivicTo(child,nearby,CivicIntent.Family)){
                child.routine.wait=CivicRange(child.routine,.28f,.85f);r.intent=CivicIntent.Family;
            }
        }
    }

    bool CivicCrowded(Vector2 position,CivicWalker owner){
        var cell=CivicBucket(position);
        for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
            if(!civicTraffic.TryGetValue(new Vector2Int(cell.x+x,cell.y+z),out int i))continue;
            for(int depth=0;i>=0&&depth<9;i=civicHeadNext[i],depth++)
                if(civicWalkers[i]!=owner&&!civicWalkers[i].walking&&(position-civicWalkers[i].position).sqrMagnitude<.86f*.86f)return true;
        }
        return false;
    }
    bool TryCivicErrand(CivicWalker p){
        CivicVendor chosen=null;
        float best=99999;
        var rng=p.routine;
        foreach(var v in civicVendors){
            if(v.guest!=null||v.host==civicTalk||!CivicVendorOpen(v)||v.next>civicRoutineTime||
                v.host.routine.node!=v.post||v.host.routine.onEdge)continue;
            float d=(civicStreets[v.front].at-p.position).sqrMagnitude;
            if(d<3.2f||d>38f*38f)continue;
            float desirability=d*CivicRange(rng,.6f,1.53f);
            if(desirability<best){chosen=v;best=desirability;}
        }
        if(chosen==null||!PlanCivicTo(p,chosen.front,CivicIntent.Market))return false;
        float travel=0;Vector2 at=p.position;
        foreach(int next in rng.trail){var there=civicStreets[next].at;travel+=Vector2.Distance(at,there);at=there;}
        if(travel>48){rng.trail.Clear();rng.goal=-1;rng.intent=CivicIntent.Roam;return false;}
        chosen.guest=p;chosen.claimUntil=civicRoutineTime+Mathf.Clamp(travel/(p.pace*.65f)+7,9,62);
        rng.customerAt=chosen;return true;
    }

    int civicExploreCount;
    void ExploreCivicStreet(int start,int steps,int destination=-1){
        civicVisitMark++;
        int stamp=civicVisitMark;
        civicSearchStamp[start]=stamp;civicSearchParent[start]=-1;civicSearchDepth[start]=0;civicSearchIds[0]=start;
        civicExploreCount=1;
        for(int read=0;read<civicExploreCount&&civicExploreCount<560;read++){
            int n=civicSearchIds[read],depth=civicSearchDepth[n];
            if(depth>=steps)continue;
            foreach(var link in civicStreets[n].links){
                int to=link.to;
                // Doorsteps and counter spaces are destinations, never a shortcut
                // through an occupied porch, queue or stationary merchant.
                if(civicSearchStamp[to]==stamp||(civicStreets[to].post&&to!=destination))continue;
                civicSearchStamp[to]=stamp;civicSearchParent[to]=n;civicSearchDepth[to]=depth+1;
                civicSearchIds[civicExploreCount++]=to;
                if(to==destination||civicExploreCount>=560)return;
            }
        }
    }
    bool PlanCivicTo(CivicWalker p,int goal,CivicIntent intent){
        if(goal<0)return false;
        if(goal==p.routine.node){p.routine.intent=intent;ArriveCivicRoutine(p);return true;}
        ExploreCivicStreet(p.routine.node,28,goal);
        return AssignCivicTrail(p,goal,intent);
    }
    bool AssignCivicTrail(CivicWalker p,int goal,CivicIntent intent){
        if(goal==p.routine.node||civicSearchStamp[goal]!=civicVisitMark)return false;
        var r=p.routine;
        bool claim=intent==CivicIntent.Roam||intent==CivicIntent.Family||intent==CivicIntent.Class;
        if(claim&&civicStopOwner[goal]>=0&&civicStopOwner[goal]!=r.id)return false;
        r.trail.Clear();
        for(int i=goal;i>=0&&i!=r.node;i=civicSearchParent[i])r.trail.Add(i);
        if(r.trail.Count==0)return false;
        if(r.claimed>=0&&civicStopOwner[r.claimed]==r.id)civicStopOwner[r.claimed]=-1;
        r.claimed=claim?goal:-1;if(claim)civicStopOwner[goal]=r.id;
        r.trail.Reverse();r.part=0;r.goal=goal;r.intent=intent;return true;
    }
 }
}
