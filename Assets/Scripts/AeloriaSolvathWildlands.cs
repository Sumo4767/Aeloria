using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float WildWest=-284,WildSeam=-96,WildSouth=408,WildNorth=624;
        const float WildHighPortal=440,WildReedPortal=582,WildPortalHalf=9.0f;
        public const float AlderMereWaterY=-2.63f, AlderMereDeckY=1.65f;
        static readonly Vector3 MereBridgeA=new(-197,AlderMereDeckY,523),MereBridgeB=new(-164,AlderMereDeckY,551);
        static readonly Vector3 AbbeyCourt=new(-148,11.1f,471),MereLookout=new(-247,11.4f,536);
        static readonly Vector3[] wildlandsMain={
            new(0,0,424),new(-20,1.3f,425),new(-43,2.5f,427),new(-66,3.5f,430),
            new(-84,4.35f,436),new(-98,5.2f,441),new(-123,8.15f,453),AbbeyCourt,
            new(-176,9.2f,484),new(-195,5.2f,499),new(-201,2.7f,513),MereBridgeA,MereBridgeB,
            new(-150,3.22f,563),new(-128,4.22f,573),new(-100,4.55f,581),new(-83,4.35f,585),
            new(-54,4.05f,592),new(-24,3.34f,599),new(6,2.66f,603),new(34,1.78f,609),
            new(46,.29f,594),new(55,-1.19f,578),new(75,-2.05f,576),new(98,-3.10f,579),new(110,-3.38f,581)
        };
        static readonly Vector3[] wildlandsScenic={
            new(-195,5.2f,499),new(-215,6.6f,502),new(-234,9.7f,515),MereLookout,
            new(-233,9.65f,552),new(-210,7.0f,566),new(-182,4.25f,573),new(-150,3.22f,563)
        };
        public static IReadOnlyList<Vector3> SolvathWildlandsRoute=>wildlandsMain;
        public static IReadOnlyList<Vector3> SolvathWildlandsLookoutRoute=>wildlandsScenic;
        public static Vector3 WildlandsCompanionMuster=>new(-145.9f,
            SolvathWildlandsSurface(-145.9f,470.7f,0)+.07f,470.7f);

        static bool InSolvathWildlandsXZ(float x,float z)=>x>WildWest+1&&x<WildSeam+2&&z>WildSouth+1&&z<WildNorth-1;

        void BuildWildlandsWestBoundary(float from,float to,bool reedwater)
        {
            float gate=reedwater?WildReedPortal:WildHighPortal;
            void Wall(float lo,float hi)
            {
                lo=Mathf.Max(lo,from);hi=Mathf.Min(hi,to);
                if(hi>lo)
                    SolSolid(reedwater?"Reedwater west boundary / beyond the trail":
                        "High-road west boundary / beyond the trail",new Vector3(-95,4,(lo+hi)*.5f),new Vector3(1,36,hi-lo));
            }
            Wall(from,gate-WildPortalHalf);
            Wall(gate+WildPortalHalf,to);
        }

        static float WildProjection(float x,float z,Vector3 a,Vector3 b)
        {
            float dx=b.x-a.x,dz=b.z-a.z;
            return ((x-a.x)*dx+(z-a.z)*dz)/Mathf.Max(.0001f,dx*dx+dz*dz);
        }
        static float WildSample(float x,float z,Vector3[] path,out float y)
        {
            float best=float.PositiveInfinity;
            y=0;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];float t=Mathf.Clamp01(WildProjection(x,z,a,b));
                float dx=x-Mathf.Lerp(a.x,b.x,t),dz=z-Mathf.Lerp(a.z,b.z,t),square=dx*dx+dz*dz;
                if(square>=best)continue;
                best=square;
                y=Mathf.Lerp(a.y,b.y,t);
            }
            return Mathf.Sqrt(best);
        }
        static float WildTrackSample(float x,float z,out float y)
        {
            float main=WildSample(x,z,wildlandsMain,out y);
            float scenic=WildSample(x,z,wildlandsScenic,out var alt);
            if(scenic+.001f<main){y=alt;return scenic;}
            return main;
        }
        static float WildSmooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        static float WildMereRadius(float x,float z)
        {
            float dx=(x+190)/55f,dz=(z-535)/44f;
            return Mathf.Sqrt(dx*dx+dz*dz)+.10f*(Mathf.PerlinNoise(x*.034f+12,z*.041f)-.49f);
        }
        static float WildBridgeDistance(float x,float z,out float t)
        {
            t=WildProjection(x,z,MereBridgeA,MereBridgeB);
            float dx=x-Mathf.LerpUnclamped(MereBridgeA.x,MereBridgeB.x,t);
            float dz=z-Mathf.LerpUnclamped(MereBridgeA.z,MereBridgeB.z,t);
            return Mathf.Sqrt(dx*dx+dz*dz);
        }
        static bool OnAlderMereCauseway(float x,float z)
        {
            float off=WildBridgeDistance(x,z,out var t);
            return off<=3.17f&&t>=-.031f&&t<=1.031f;
        }

        // A presentation/ground-query wrapper. Existing old-map coordinates and old bridge remain untouched.
        static float SolvathWildlandsSurface(float x,float z,float oldGround)
        {
            if(x<WildSeam&&z>=WildSouth&&z<=WildNorth&&x>=WildWest)
            {
                float y=WildlandsTerrain(x,z);
                return OnAlderMereCauseway(x,z)?Mathf.Max(y,AlderMereDeckY):y;
            }
            return SolvathWildlandsGrade(x,z,oldGround);
        }
        // Older surfaces call this narrow shoulder overlay for their real collision mesh.
        static float SolvathWildlandsGrade(float x,float z,float oldGround)
        {
            if(x<WildSeam||x>111||z<411||z>622||OnReedwaterDeck(x,z))return oldGround;
            float d=WildSample(x,z,wildlandsMain,out var lane);
            if(d>12.8f)return oldGround;
            return Mathf.Lerp(oldGround,lane,1-WildSmooth(4.45f,12.8f,d));
        }

        static float WildBoundaryTerrain(float z)
        {
            // The old high-road tiles use a four-metre grid; the descent uses two metres.
            // Split the new seam at the exact same points and interpolate old vertices.
            if(z>=SolvathDescentSeam)
                return SolvathWildlandsGrade(WildSeam,z,SolvathDescentTerrain(WildSeam,z));
            float from=Mathf.Floor(z*.25f)*4;
            float a=SolvathWildlandsGrade(WildSeam,from,SolvathJourneyHeight(WildSeam,from));
            float b=SolvathWildlandsGrade(WildSeam,from+4,SolvathJourneyHeight(WildSeam,from+4));
            return Mathf.Lerp(a,b,(z-from)*.25f);
        }
        static float WildlandsTerrain(float x,float z)
        {
            float mere=WildMereRadius(x,z);
            float large=Mathf.PerlinNoise(x*.018f+9.16f,z*.016f+13.7f);
            float small=Mathf.PerlinNoise(x*.073f+6.24f,z*.066f+1.23f);
            float ridge=WildSmooth(-222,-270,x)*9.3f+WildSmooth(460,411,z)*5.6f+WildSmooth(596,626,z)*8.4f;
            float land=3.7f+(large-.25f)*8.15f+1.5f*small+ridge;
            float bottom=-6.8f+small*.89f;
            float waterCut=WildSmooth(.71f,1.22f,mere);
            float bed=Mathf.Lerp(bottom,land,waterCut);
            float d=WildTrackSample(x,z,out var lane);
            float rail=1-WildSmooth(4.4f,12.7f,d);
            float terrain=Mathf.Lerp(bed,lane,rail);
            float bridge=WildBridgeDistance(x,z,out var t);
            float slot=(1-WildSmooth(5.1f,10.5f,bridge))*WildSmooth(-.026f,.11f,t)*(1-WildSmooth(.89f,1.025f,t));
            terrain=Mathf.Lerp(terrain,Mathf.Min(bed,-3.22f),slot);
            if(OnAlderMereCauseway(x,z)){
                float cap=WildSmooth(-.031f,.016f,t)*(1-WildSmooth(.984f,1.031f,t));
                terrain=Mathf.Lerp(terrain,Mathf.Min(terrain,AlderMereDeckY-.032f),cap);
            }
            float east=WildSmooth(WildSeam-19,WildSeam,x);
            if(east>0)terrain=Mathf.Lerp(terrain,WildBoundaryTerrain(z),east);
            return terrain;
        }
        static float WildGround(float x,float z)=>x<WildSeam?WildlandsTerrain(x,z):
            SolvathWildlandsGrade(x,z,z>SolvathDescentSeam?SolvathDescentTerrain(x,z):SolvathJourneyHeight(x,z));
        static float WildWalkingY(float x,float z)
        {
            float y=WildGround(x,z);
            return OnAlderMereCauseway(x,z)?Mathf.Max(y,AlderMereDeckY):y;
        }
        bool wildlandsBuilt;

        void BuildSolvathWildlands()
        {
            if(wildlandsBuilt)return;
            wildlandsBuilt=true;
            ClearOldWildlandsApproaches();
            BuildWildlandsGround();
            BuildWildlandsRoads();
            BuildHollowbarkAbbey();
            BuildAlderMereCauseway();
            BuildAlderMereWater();
            BuildWildlandsLookout();
            BuildWildlandsDressing();
            BuildWildlandsWaymarks();
        }

        void ClearOldWildlandsApproaches()
        {
            // Only pre-existing procedurally scattered trunks inside the signed new travel lane.
            // Keep all old buildings, guards, walls, and unrelated terrain collision.
            bool Cut(float x,float z)=>x>=WildSeam&&x<=110&&((z>=421&&z<=454)||(z>=574&&z<=611))&&
                WildSample(x,z,wildlandsMain,out _)<3.8f;
            for(int i=0;i<solvathRoot.transform.childCount;i++)
            {
                var node=solvathRoot.transform.GetChild(i);
                if(node.name!="Copper wood trunk"&&node.name!="Root collision below pixel tree")continue;
                var p=node.position;
                if(Cut(p.x,p.z))node.gameObject.SetActive(false);
            }
            for(int i=solSprites.Count-1;i>=0;i--)
            {
                var tree=solSprites[i];
                if((tree.art<=4||tree.art==16||tree.art==17)&&Cut(tree.at.x,tree.at.z))solSprites.RemoveAt(i);
            }
        }

        void BuildWildlandsGround()
        {
            const int step=2,blockX=48,blockZ=36;
            // Chunks keep colliders local, preserve the original pixel swatches and have no hidden art floor.
            for(int z0=(int)WildSouth;z0<WildNorth;z0+=blockZ)
            for(int x0=(int)WildWest;x0<WildSeam;x0+=blockX)
            {
                int stopX=Mathf.Min(x0+blockX,(int)WildSeam),stopZ=Mathf.Min(z0+blockZ,(int)WildNorth);
                var land=new SolvathMesh();
                for(int iz=z0;iz<stopZ;iz+=step)
                for(int ix=x0;ix<stopX;ix+=step)
                {
                    Vector3 V(float x,float z)=>new(x,WildlandsTerrain(x,z),z);
                    var a=V(ix,iz);var b=V(ix+step,iz);var c=V(ix+step,iz+step);var d=V(ix,iz+step);
                    float wet=WildMereRadius(ix+1,iz+1);
                    float grain=Mathf.PerlinNoise(ix*.141f+14,iz*.078f+19);
                    float y=(a.y+b.y+c.y+d.y)*.25f;
                    int shade=wet<.94f&&y<-.52f?grain>.56f?56:55:y>11.7f?grain>.68f?61:60:
                        grain>.67f?54:grain>.39f?53:52;
                    land.Quad(shade,a,d,c,b);
                }
                SolRender($"The western wildlands / ground {x0} {z0}",land,true);
            }
            float mx=(WildWest+WildSeam)*.5f,mz=(WildSouth+WildNorth)*.5f;
            SolSolid("Wildlands / behind the western ridge",new Vector3(WildWest+1,6,mz),new Vector3(1,45,WildNorth-WildSouth));
            SolSolid("Wildlands / behind the southern ridge",new Vector3(mx,6,WildSouth+1),new Vector3(WildSeam-WildWest,45,1));
            SolSolid("Wildlands / behind the northern ridge",new Vector3(mx,6,WildNorth-1),new Vector3(WildSeam-WildWest,45,1));
        }

        void BuildWildlandsRoads()
        {
            var roads=new SolvathMesh();
            void RenderLane(Vector3[] path,float width,bool lookout)
            {
                var points=new Vector2[path.Length];
                for(int i=0;i<path.Length;i++)points[i]=new Vector2(path[i].x,path[i].z);
                points=SolvathDensifyPath(points,1.72f);
                Vector3[] previous=null;
                for(int i=0;i<points.Length;i++)
                {
                    var u=points[i];
                    var d=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                    var side=new Vector2(d.y,-d.x);
                    if(OnAlderMereCauseway(u.x,u.y)){previous=null;continue;}
                    var row=new Vector3[7];
                    for(int k=0;k<row.Length;k++)
                    {
                        float fringe=(k==0||k==6)?.19f*Mathf.Sin(i*1.38f+k):0;
                        var p=u+side*((k/6f-.5f)*width+fringe);
                        row[k]=new Vector3(p.x,WildWalkingY(p.x,p.y)+.081f,p.y);
                    }
                    if(previous!=null)
                    for(int k=0;k<6;k++)roads.Quad(k==0||k==5?54:k==2||k==3?lookout?57:58:57,
                        previous[k],row[k],row[k+1],previous[k+1]);
                    if(i%4==2)
                    {
                        var p=u+side*Mathf.Sin(i*.47f)*width*.29f;
                        SolFlagstone(roads,new Vector3(p.x,WildWalkingY(p.x,p.y)+.10f,p.y),
                            .43f+Mathf.Sin(i*.97f)*.18f,.37f,Mathf.Sin(i*.54f)*27,i);
                    }
                    previous=row;
                }
            }
            RenderLane(wildlandsMain,6.5f,false);
            RenderLane(wildlandsScenic,4.95f,true);
            SolRender("The west pilgrimage: abbey, ford, ledge and Reedwater return",roads);
        }

        static Quaternion WildTurn(Vector3 from,Vector3 to)
        {
            var delta=to-from;delta.y=0;
            return delta.sqrMagnitude>.001f?Quaternion.LookRotation(delta):Quaternion.identity;
        }
        void WildSolid(string label,Vector3 center,Vector3 size,Quaternion turn)
        {
            var go=SolObject(label);
            go.transform.SetPositionAndRotation(center,turn);
            go.AddComponent<BoxCollider>().size=size;
        }
        void WildAbbeyArch(SolvathMesh art,Vector3 p,Quaternion turn,float half,float high,bool broken)
        {
            Vector3 M(float x,float y,float z=0)=>p+turn*new Vector3(x,y,z);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*half;
                var foundation=M(x,.37f);
                art.Box(60,foundation,new Vector3(1.79f,.74f,1.54f),turn);
                for(int course=0;course<8;course++)
                {
                    float lean=.055f*Mathf.Sin(course*1.9f);
                    art.Box(course%4==1?65:course%3==0?63:62,M(x+lean,.96f+course*.58f),new Vector3(1.21f,.555f,1.18f),turn);
                }
                WildSolid("Hollowbark / stable aisle pier",M(x,2.62f),new Vector3(1.30f,5.21f,1.22f),turn);
                var at=M(x,5.05f);
                int teeth=broken&&side>0?5:9;
                for(int k=1;k<=teeth;k++)
                {
                    float t=k/9f;
                    var tip=M(x*(1-t*t),Mathf.Lerp(5.05f,high,t));
                    art.Tube(k%3==0?62:63,k%2==0?64:61,at,tip,.51f,.46f,5);
                    art.Tube(60,65,at+turn*new Vector3(0,0,.43f),tip+turn*new Vector3(0,0,.43f),.117f,.101f,5);
                    at=tip;
                }
            }
            if(!broken)art.Gem(27,24,M(0,high-.35f,.41f),new Vector3(.37f,.72f,.26f),.3f);
        }

        void BuildHollowbarkAbbey()
        {
            var b=new SolvathMesh();
            var entry=AbbeyCourt;
            entry.y=WildGround(entry.x,entry.z);
            var turn=WildTurn(new Vector3(-123,0,453),new Vector3(-176,0,484));
            Vector3 M(float x,float z)
            {
                var p=entry+turn*new Vector3(x,0,z);
                p.y=WildGround(p.x,p.z);
                return p;
            }
            WildAbbeyArch(b,entry,turn,4.25f,10.7f,false);
            // The second pair is broken; the void and sky show through the real aisle.
            WildAbbeyArch(b,M(0,7.65f),turn,4.29f,10.3f,true);
            WildAbbeyArch(b,M(0,15.4f),turn,4.52f,11.9f,true);
            for(int span=0;span<9;span++)
            {
                var floor=M(0,-3+span*2.55f);
                for(int tile=-2;tile<=2;tile++)
                {
                    var cell=M(tile*1.63f,-3+span*2.55f);
                    float low=.035f+(span+tile+3)%3*.027f;
                    b.Box((tile+span+14)%5==0?65:63,cell+Vector3.up*low,
                        new Vector3(1.39f,.10f,1.64f),turn*Quaternion.Euler(0,Mathf.Sin(tile*3+span)*10,0));
                }
                if(span%3!=0)continue;
                foreach(int side in new[]{-1,1})
                {
                    var foot=M(side*7.2f,-2+span*2.41f);
                    for(int course=0;course<4+span%4;course++)
                        b.Box(course%3==0?61:64,foot+Vector3.up*(.38f+course*.58f),
                            new Vector3(1.52f,.542f,2.58f-course*.13f),turn*Quaternion.Euler(0,side*course*2.6f,0));
                    WildSolid("Hollowbark / side-wall footprint",foot+Vector3.up*.98f,new Vector3(1.43f,1.96f,2.25f),turn);
                }
            }
            var tower=M(10.55f,12f);
            for(int i=0;i<17;i++)
            {
                var layer=tower+Vector3.up*(.47f+i*.66f);
                for(int j=-1;j<=1;j+=2)
                {
                    var side=turn*Vector3.right*j*(1.83f-i*.027f);
                    b.Box(i%4==0?65:61,layer+side,new Vector3(.73f,.64f,3.12f-i*.032f),turn);
                }
                if(i%3!=0)b.Box(i%2==0?63:62,layer+turn*Vector3.forward*1.36f,new Vector3(3.66f,.64f,.64f),turn);
            }
            WildSolid("Hollowbark / bell-house foundation",tower+Vector3.up*3.2f,new Vector3(3.82f,6.4f,3.37f),turn);
            var bell=tower+Vector3.up*11.02f;
            b.Tube(60,65,bell,bell+Vector3.up*1.45f,1.01f,.47f,8);
            b.Tube(65,67,bell-Vector3.up*.14f,bell+Vector3.up*.11f,1.08f,.9f,8);
            b.Tube(61,66,bell+Vector3.up*1.40f,bell+Vector3.up*2.92f,.071f,.058f,6);
            var court=M(-10f,9f);
            SolRing(b,court,4.1f,52,60,62);
            b.Disc(57,court+Vector3.up*.09f,2.77f,1.98f,16);
            var rest=M(-8.8f,4.12f);
            b.Box(64,rest+Vector3.up*.31f,new Vector3(2.85f,.48f,.81f),turn);
            var warm=M(-6.4f,-3.24f);
            SolLantern(b,warm,true);
            SolLight("Hollowbark / amber on wet stone",warm+Vector3.up*2.25f,new Color(.99f,.62f,.38f),2.23f,10);
            var second=M(7.05f,19.85f);
            SolLantern(b,second,false);
            SolAddSprite(court+Vector3.up*.08f,2.4f,1.18f,18);
            SolRender("Hollowbark Abbey / open cloister, ragged vault and belfry",b);
        }

        void BuildAlderMereCauseway()
        {
            var b=new SolvathMesh();
            var a=MereBridgeA;var c=MereBridgeB;
            var turn=WildTurn(a,c);
            var length=Vector3.Distance(a,c);
            const float width=6.7f;
            Vector3 M(float x,float y,float z)=>a+turn*new Vector3(x,y,z);
            WildSolid("Alder Mere / continuous horse-safe causeway",M(0,-.15f,length*.5f),
                new Vector3(width,.30f,length+2.64f),turn);
            for(int i=0;i<29;i++)
            {
                float z=-1.30f+(length+2.60f)*(i+.5f)/29;
                b.Box(i%5==1?61:i%3==0?62:64,M(0,-.076f,z),
                    new Vector3(width+.04f,.187f,(length+2.60f)/29+.053f),turn);
                if(i%5==0)b.Box(65,M(0,.019f,z-.43f),new Vector3(width*.95f,.035f,.10f),turn);
                if(i%4!=0)continue;
                foreach(int side in new[]{-1,1})
                {
                    float x=side*(width*.5f-.17f);
                    b.Box(62,M(x,.40f,z),new Vector3(.44f,.84f,1.94f),turn);
                    b.Box(65,M(x,.837f,z),new Vector3(.58f,.13f,2.02f),turn);
                    WildSolid("Alder Mere / low guard stone",M(x,.40f,z),new Vector3(.39f,.85f,1.8f),turn);
                    if(i%8==0)
                    {
                        var top=M(x,-.19f,z);
                        float y=WildlandsTerrain(top.x,top.z)-.26f;
                        b.Tube(61,63,new Vector3(top.x,y,top.z),top+Vector3.right*.13f,1.06f,.73f,6);
                    }
                }
            }
            foreach(float z in new[]{-1.6f,length+1.5f})
            {
                var post=M(3.44f,0,z);
                post.y=WildWalkingY(post.x,post.z);
                SolLantern(b,post,true);
            }
            SolRender("Alder Mere / open stone causeway and mossed piers",b);
        }

        void BuildAlderMereWater()
        {
            var water=new SolvathMesh();
            for(int z=487;z<585;z+=4)
            for(int x=-253;x<-132;x+=4)
            {
                float r=WildMereRadius(x+2,z+2);
                if(r>1.10f)continue;
                int ink=r>.88f?69:68;
                water.Quad(ink,new Vector3(x,AlderMereWaterY,z),new Vector3(x,AlderMereWaterY,z+4),
                    new Vector3(x+4,AlderMereWaterY,z+4),new Vector3(x+4,AlderMereWaterY,z));
            }
            var rng=new System.Random(250872);
            float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            for(int i=0;i<120;i++)
            {
                float x=R(-241,-143),z=R(493,577);
                if(WildMereRadius(x,z)>.98f||WildlandsTerrain(x,z)>AlderMereWaterY-.08f)continue;
                water.Disc(i%6==0?71:70,new Vector3(x,AlderMereWaterY+.031f,z),R(.77f,5.95f),R(.039f,.17f),8);
            }
            SolRender("Alder Mere / copper ink reflections over real ground",water);
        }

        void BuildWildlandsLookout()
        {
            var b=new SolvathMesh();
            var p=MereLookout;
            p.y=WildGround(p.x,p.z);
            // Geological bench follows the lookout's actual shaped hillside, not a backdrop.
            for(int i=0;i<12;i++)
            {
                float a=-1.58f+i*.24f;
                float x=p.x+8.3f*Mathf.Cos(a),z=p.z+8.3f*Mathf.Sin(a);
                if(WildTrackSample(x,z,out _)<3.1f)continue;
                var at=new Vector3(x,WildGround(x,z),z);
                var q=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                b.Box(i%3==0?63:61,at+Vector3.up*.31f,new Vector3(.83f,.54f,2.16f),q);
                if(i%2==0)WildSolid("Alder Mere lookout / low parapet",at+Vector3.up*.28f,new Vector3(.74f,.53f,1.93f),q);
            }
            var west=new Vector3(p.x-5.35f,0,p.z+.65f);
            west.y=WildGround(west.x,west.z);
            SolLantern(b,west,true);
            SolLight("Alder Mere / overlook lamp",west+Vector3.up*2.35f,new Color(1,.64f,.37f),2.35f,10.8f);
            SolRender("Alder Mere / Westglass look-out stone and clear approach",b);
        }

        void BuildWildlandsDressing()
        {
            var rng=new System.Random(81502);
            float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            for(int zone=0;zone<7;zone++)
            {
                var b=new SolvathMesh();
                float zFrom=416+zone*28;
                for(int i=0;i<34;i++)
                {
                    float x=R(-280,-99),z=R(zFrom,zFrom+27);
                    float d=WildTrackSample(x,z,out _);
                    if(d<7.4f||WildDistSq(x,z,AbbeyCourt)<17*17||WildDistSq(x,z,MereLookout)<16*16)continue;
                    float y=WildlandsTerrain(x,z),mere=WildMereRadius(x,z);
                    if(y<AlderMereWaterY+.21f)
                    {
                        if(mere>.92f||i%3!=0)continue;
                        float h=R(3.9f,7.6f),width=R(.28f,.54f);
                        var p=new Vector3(x,y,z);
                        var crown=new Vector3(x+R(-.9f,1.05f),AlderMereWaterY+h,z+R(-.73f,1.06f));
                        b.Tube(6,9,p,crown,width,.083f,6);
                        b.Tube(7,8,Vector3.Lerp(p,crown,.77f),crown+new Vector3(R(1.43f,2.16f),R(-.85f,.72f),R(-1.7f,1.6f)),.12f,.021f,4);
                    }
                    else if(i%6==0)
                    {
                        var p=new Vector3(x,y,z);
                        float tall=R(2.4f,9.6f),wide=R(2.1f,6.33f);
                        // These strata sit above a shaped collision hill, never across the marked path.
                        for(int layer=0;layer<3;layer++)
                            b.Gem(layer%2==0?60:61,layer%2==0?63:52,p+Vector3.up*tall*.24f*layer,
                                new Vector3(wide*(1-layer*.19f),tall*.52f,wide*R(.65f,1.1f)),R(0,5));
                        if(d>11&&i%2==0)
                            SolSolid("Wildlands / exposed rock",p+Vector3.up*.93f,new Vector3(wide*.87f,1.92f,wide*.73f));
                    }
                    else
                    {
                        var p=new Vector3(x,y,z);
                        var peak=p+new Vector3(R(-1.3f,1.4f),R(7.9f,20.2f),R(-1.1f,1.5f));
                        float width=R(.31f,.94f);
                        b.Tube(6,9,p,peak,width,.055f,6);
                        for(int tier=0;tier<4;tier++)
                        {
                            var crown=Vector3.Lerp(p,peak,.54f+tier*.092f)+new Vector3(R(-.66f,.66f),0,R(-.55f,.55f));
                            float radius=R(2.1f,3.64f)*(1-tier*.179f);
                            b.Gem(i%4==0?34:11,i%4==0?36:18,crown,new Vector3(radius,peak.y-p.y>14?2.54f:1.84f,radius*.89f),R(0,6));
                        }
                        if(i%3==0)SolSolid("Wildlands / alder trunk",p+Vector3.up*1.56f,new Vector3(width*1.6f,3.2f,width*1.6f));
                    }
                }
                // Existing pixel ground plants supplement the original modeled canopy, not its collision.
                for(int pick=0;pick<17;pick++)
                {
                    float x=R(-265,-101),z=R(zFrom,zFrom+27),y=WildlandsTerrain(x,z);
                    if(WildTrackSample(x,z,out _)<=4.1f||y<AlderMereWaterY-.31f)continue;
                    SolAddSprite(new Vector3(x,y,z),R(.72f,2.37f),R(.56f,1.8f),pick%5==0?18:pick%3==0?8:5);
                }
                if(b.vertices.Count>0)SolRender("Wildlands / silhouette sector "+zone,b);
            }
        }
        static float WildDistSq(float x,float z,Vector3 at)=>(x-at.x)*(x-at.x)+(z-at.z)*(z-at.z);

        static readonly Vector2[] wildWaymarkXZ={new(-3.5f,421.4f),new(-88.1f,431.5f),new(-145.9f,463.4f),
            new(-207.5f,497.8f),new(-199.1f,519.7f),new(-92.6f,577.3f),new(103.4f,584.3f),new(-253.4f,534.1f)};
        static readonly string[] wildWaymarkPlate={"HOLLOWBARK","WEST TRACK","ABBEY","WESTGLASS","ALDER MERE","LANTERN ARCHES","WEST TRACK","WESTGLASS"};
        static readonly string[] wildWaymarkTitle={"Hollowbark waystone","Old west portal","Abbey cloister stone","Westglass fork",
            "Causeway marker","Reedwater fork","Western loop marker","Alder Mere overlook"};
        static readonly string[] wildWaymarkNote={
            "Hollowbark and Alder Mere lie west. The track rejoins the north bank beside Lantern Arches.",
            "The left-hand lamps go to the abbey. The return track from Reedwater is marked with copper.",
            "Hollowbark still has a roof of bellsong. The people who rang it left their boats, not their names.",
            "Stay lower for the stone causeway. The climb to Westglass rejoins it on the far side.",
            "The middle spans are still sound. Cross by the lamps and keep the mare to the stones.",
            "East to Lantern Arches and the River Gate. West returns to Alder Mere and Hollowbark.",
            "This branch returns by Alder Mere and Hollowbark without retracing the river descent.",
            "Below are the drowned alders and the old causeway. Both tracks return to the Lamplighters' road."
        };
        void BuildWildlandsWaymarks()
        {
            var b=new SolvathMesh();
            for(int i=0;i<wildWaymarkXZ.Length;i++)
            {
                var q=wildWaymarkXZ[i];
                var p=new Vector3(q.x,WildWalkingY(q.x,q.y),q.y);
                // Some boards sit beside the old route and face the approaching traveler.
                float angle=i==0?-38f:i==6?139f:i==7?73f:i==5?17f:-8f;
                var turn=Quaternion.Euler(0,angle,0);
                b.Box(60,p+Vector3.up*.72f,new Vector3(.21f,1.44f,.26f),turn);
                var board=p+Vector3.up*1.39f;
                BuildWildlandsPlate(b,board,turn,wildWaymarkPlate[i]);
                var a=turn*Vector3.right;
                b.Box(74,p+Vector3.up*.52f+a*.31f,new Vector3(.19f,.24f,.19f),turn);
                if(i%2==1)b.Gem(24,26,p+Vector3.up*1.76f,new Vector3(.17f,.34f,.12f));
            }
            SolRender("West road / hand-cut directional waymarks",b);
        }
        static ulong WildlandsGlyph(char c)=>c switch
        {
            'A'=>0x4631FC62EUL,'B'=>0x7A31F463EUL,'C'=>0x3A308422EUL,'D'=>0x7A318C63EUL,
            'E'=>0x7E10F421FUL,'F'=>0x4210F421FUL,'G'=>0x3E31BC22EUL,'H'=>0x4631FC631UL,
            'I'=>0x38842108EUL,'J'=>0x325210847UL,'K'=>0x4654C5251UL,'L'=>0x7E1084210UL,
            'M'=>0x4631AD771UL,'N'=>0x46319D731UL,'O'=>0x3A318C62EUL,'P'=>0x4210F463EUL,
            'Q'=>0x36558C62EUL,'R'=>0x4654F463EUL,'S'=>0x78217420FUL,'T'=>0x10842109FUL,
            'U'=>0x3A318C631UL,'V'=>0x11518C631UL,'W'=>0x2AB5AC631UL,'X'=>0x462A22A31UL,
            'Y'=>0x108422A31UL,'Z'=>0x7E082083FUL,
            _=>0UL
        };

        static void BuildWildlandsPlate(SolvathMesh mesh,Vector3 center,Quaternion turn,string label)
        {
            // Two closed opaque faces, each painted in its own observer's left-to-right order.
            // No transparent/coplanar text meshes, so the far inscription cannot bleed through.
            int columns=label.Length*6-1;
            float width=Mathf.Clamp(columns*.034f+.24f,1.57f,2.44f);
            const float halfH=.265f,halfDepth=.081f;
            float halfW=width*.5f;
            float cell=Mathf.Min(.040f,(width-.24f)/columns);
            float wordX=cell*columns*.5f,wordY=cell*3.5f;
            Vector3 Corner(float x,float y,float z)=>center+turn*new Vector3(x,y,z);
            mesh.Quad(60,Corner(-halfW,-halfH,-halfDepth),Corner(-halfW,-halfH,halfDepth),
                Corner(-halfW,halfH,halfDepth),Corner(-halfW,halfH,-halfDepth));
            mesh.Quad(60,Corner(halfW,-halfH,halfDepth),Corner(halfW,-halfH,-halfDepth),
                Corner(halfW,halfH,-halfDepth),Corner(halfW,halfH,halfDepth));
            mesh.Quad(67,Corner(-halfW,halfH,halfDepth),Corner(halfW,halfH,halfDepth),
                Corner(halfW,halfH,-halfDepth),Corner(-halfW,halfH,-halfDepth));
            mesh.Quad(60,Corner(-halfW,-halfH,-halfDepth),Corner(halfW,-halfH,-halfDepth),
                Corner(halfW,-halfH,halfDepth),Corner(-halfW,-halfH,halfDepth));
            for(int side=-1;side<=1;side+=2)
            {
                // A viewer on +Z points down -Z, so their right is local -X; reverse on the other face.
                Vector3 P(float x,float y)=>Corner(-side*x,y,side*halfDepth);
                void Field(int swatch,float x0,float y0,float x1,float y1)
                {
                    if(x1<=x0||y1<=y0)return;
                    mesh.Quad(swatch,P(x0,y0),P(x0,y1),P(x1,y1),P(x1,y0));
                }
                Field(75,-halfW,-halfH,halfW,-wordY);
                Field(75,-halfW,wordY,halfW,halfH-.039f);
                Field(67,-halfW,halfH-.039f,halfW,halfH);
                Field(75,-halfW,-wordY,-wordX,wordY);
                Field(75,wordX,-wordY,halfW,wordY);
                for(int row=0;row<7;row++)
                {
                    bool InkAt(int x)
                    {
                        int column=x%6;
                        return column<5&&((WildlandsGlyph(label[x/6])>>(row*5+4-column))&1UL)!=0;
                    }
                    float top=wordY-row*cell,bottom=top-cell;
                    bool lit=InkAt(0);int start=0;
                    for(int x=1;x<=columns;x++)
                    {
                        bool next=x<columns&&InkAt(x);
                        if(x<columns&&next==lit)continue;
                        Field(lit?28:75,-wordX+start*cell,bottom,-wordX+x*cell,top);
                        start=x;lit=next;
                    }
                }
            }
        }

        bool TickSolvathWildlandsContext(Vector3 pos,bool pressed)
        {
            for(int i=0;i<wildWaymarkXZ.Length;i++)
            {
                var q=wildWaymarkXZ[i];
                float dx=pos.x-q.x,dz=pos.z-q.y;
                if(dx*dx+dz*dz>8.4f||Mathf.Abs(pos.y-WildWalkingY(q.x,q.y))>2f)continue;
                nearbyText=InteractHint("Read "+wildWaymarkTitle[i]);
                if(pressed)StoryNote(wildWaymarkNote[i]);
                return true;
            }
            return false;
        }
    }
}
