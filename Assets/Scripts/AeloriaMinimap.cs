using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int MiniSize=216,MiniSamples=25,MiniCapacity=4;
        const int MiniValley=0,MiniCity=1,MiniFrontier=2;
        readonly Dictionary<Vector3Int,MiniPage> miniPages=new();
        readonly List<MiniRoad> miniRoads=new();
        readonly List<MiniFootprint> miniFootprints=new();
        readonly List<MiniLandmark> miniLandmarks=new();
        readonly List<MiniExtraRegion> miniExtraRegions=new();
        readonly List<Rect> miniLabels=new(7);
        MiniBuild miniBuild;
        MiniPage miniVisible;
        Texture2D miniArrow;
        bool miniInitialized;
        int miniStamp=-1,miniSequence;

        sealed class MiniExtraRegion
        {
            public Rect bounds;
            public System.Func<float,float,float> floor;
            public string name;
        }
        // Optional independent world regions can add their chart data without patching the core.
        // Called once after the base world initializes; all arguments are world X/Z.
        partial void RegisterSolvathMiniMapExtensions();
        void MiniChartAddOutdoor(Rect bounds,string title,System.Func<float,float,float> floor)
        {
            if(floor!=null&&bounds.width>0&&bounds.height>0)
                miniExtraRegions.Add(new MiniExtraRegion{bounds=bounds,name=title,floor=floor});
        }
        void MiniChartAddRoute(IReadOnlyList<Vector2> points,float width,bool paved=true)
        {
            if(points==null)return;
            for(int i=1;i<points.Count;i++)
                miniRoads.Add(new MiniRoad(points[i-1],points[i],width,paved?(byte)2:(byte)0));
        }
        void MiniChartAddRoute(IReadOnlyList<Vector3> points,float width,bool paved=true)
        {
            if(points==null)return;
            for(int i=1;i<points.Count;i++)
                miniRoads.Add(new MiniRoad(MiniXZ(points[i-1]),MiniXZ(points[i]),width,paved?(byte)2:(byte)0));
        }
        void MiniChartAddFootprint(Vector2 center,Vector2 size,float yaw=0,int pigment=1)
        {
            float r=yaw*Mathf.Deg2Rad;
            miniFootprints.Add(new MiniFootprint(center,new Vector2(Mathf.Cos(r),-Mathf.Sin(r)),
                new Vector2(Mathf.Sin(r),Mathf.Cos(r)),size,Mathf.Clamp(pigment,0,3)));
        }
        void MiniChartAddLandmark(string title,Vector2 point,int priority=2)
        {
            if(!string.IsNullOrEmpty(title))miniLandmarks.Add(new MiniLandmark(point,title,Mathf.Clamp(priority,1,3)));
        }
        MiniExtraRegion MiniExtension(Vector2 p)
        {
            foreach(var region in miniExtraRegions)if(region.bounds.Contains(p))return region;
            return null;
        }
        bool MiniOutdoor(Vector2 p)
        {
            return TryUpperApexDeck(p.x,p.y,out _)||InVesperglassReachXZ(p.x,p.y)||InAshwatchShelfXZ(p.x,p.y)||InSolvathCivicXZ(p.x,p.y)||InSolvathFrontierXZ(p.x,p.y)||InSolvathWildlandsXZ(p.x,p.y)||
               InFrontierLegacyGate(p.x,p.y)||MiniExtension(p)!=null||
               (p.y>=SolvathSouth&&p.y<=SolvathDescentNorth&&p.x>=-SolvathHalfWidth&&
               p.x<=(p.y>=SolvathDescentSeam?SolvathDescentEast:SolvathHalfWidth));
        }

        sealed class MiniPage
        {
            public Texture2D image;
            public Rect bounds;
            public Vector3Int key;
            public int stamp;
        }
        sealed class MiniBuild
        {
            public Vector3Int key;
            public Rect bounds;
            public int phase,row,next;
            public readonly float[] height=new float[MiniSamples*MiniSamples];
            public readonly byte[] kind=new byte[MiniSamples*MiniSamples];
            public readonly Color32[] pixels=new Color32[MiniSize*MiniSize];
        }
        readonly struct MiniRoad
        {
            public readonly Vector2 a,b;
            public readonly float width;
            public readonly byte type;
            public MiniRoad(Vector2 a,Vector2 b,float width,byte type){this.a=a;this.b=b;this.width=width;this.type=type;}
        }
        readonly struct MiniFootprint
        {
            public readonly Vector2 p,r,f,size;
            public readonly int variant;
            public MiniFootprint(Vector2 p,Vector2 r,Vector2 f,Vector2 size,int variant)
            {this.p=p;this.r=r;this.f=f;this.size=size;this.variant=variant;}
        }
        readonly struct MiniLandmark
        {
            public readonly Vector2 p;
            public readonly string name;
            public readonly int importance;
            public MiniLandmark(Vector2 p,string name,int importance){this.p=p;this.name=name;this.importance=importance;}
        }
        static readonly Color32[] miniLand={
            new(31,34,47,255),new(91,103,92,255),new(105,109,88,255),new(84,110,97,255),
            new(127,117,105,255),new(147,147,130,255),
            new(110,111,82,255),new(78,106,91,255),new(104,111,81,255),
            new(112,114,129,255),new(157,173,179,255),new(134,111,91,255)
        };
        static readonly Color32 miniBank=new(54,86,100,255),miniDeep=new(36,66,84,255);
        static readonly Color32 miniRoadEdge=new(75,61,58,255),miniRoadBright=new(207,174,122,255);
        static readonly Color32 miniRoadFaint=new(160,143,106,255),miniCityRoad=new(186,158,121,255);
        static readonly Color32 miniBridge=new(229,187,127,255),miniWall=new(75,65,74,255);
        static readonly Color32[] miniBuilding={new(110,88,81,255),new(134,108,91,255),new(119,102,96,255),new(149,123,101,255)};

        static Vector2 MiniXZ(Vector3 p)=>new(p.x,p.z);
        static Vector2 MiniCityAt(float x,float z)=>new(CivicOrigin.x+x,CivicOrigin.z+z);
        int MiniZone(Vector2 p)=>InSolvathCivicXZ(p.x,p.y)||MiniExtension(p)!=null?MiniCity:
            InSolvathFrontierXZ(p.x,p.y)?MiniFrontier:MiniValley;
        static float MiniSpan(int zone)=>zone==MiniCity?108f:zone==MiniFrontier?980f:154f;
        static Vector3Int MiniTileKey(Vector2 p,int zone)
        {
            float step=MiniSpan(zone)*.50f;
            return new Vector3Int(Mathf.FloorToInt(p.x/step),Mathf.FloorToInt(p.y/step),zone);
        }
        static Rect MiniTileBounds(Vector3Int key)
        {
            float span=MiniSpan(key.z),step=span*.50f;
            return new Rect((key.x+.5f)*step-span,(key.y+.5f)*step-span,span*2,span*2);
        }
        static Rect MiniView(Vector2 p,int zone)
        {
            float span=MiniSpan(zone);
            return new Rect(p.x-span*.5f,p.y-span*.5f,span,span);
        }
        static bool MiniContains(Rect outer,Rect inner)=>
            outer.xMin<=inner.xMin&&outer.xMax>=inner.xMax&&outer.yMin<=inner.yMin&&outer.yMax>=inner.yMax;

        void InitMiniChart()
        {
            if(miniInitialized)return;
            miniInitialized=true;
            void Roads(Vector2[] path,float width,byte type,Vector2 shift=default)
            {
                for(int i=1;i<path.Length;i++)miniRoads.Add(new MiniRoad(path[i-1]+shift,path[i]+shift,width,type));
            }
            void Route(Vector3[] path,float width,byte type)
            {
                for(int i=1;i<path.Length;i++)miniRoads.Add(new MiniRoad(MiniXZ(path[i-1]),MiniXZ(path[i]),width,type));
            }
            void Bridge(float x0,float z0,float x1,float z1,float width)=>
                miniRoads.Add(new MiniRoad(new Vector2(x0,z0),new Vector2(x1,z1),width,3));
            void Mark(string text,Vector3 point,int priority=1)=>miniLandmarks.Add(new MiniLandmark(MiniXZ(point),text,priority));
            void CityMark(string text,float x,float z,int priority=1)=>miniLandmarks.Add(new MiniLandmark(MiniCityAt(x,z),text,priority));
            void AxisFoot(Vector2 center,Vector2 size,int use)=>
                miniFootprints.Add(new MiniFootprint(center,Vector2.right,Vector2.up,size,use));

            Roads(SolvathNorthRoad,5.6f,1);
            Roads(SolvathBellTrail,3.2f,0);
            Roads(SolvathRimTrail,2.9f,0);
            Roads(SolvathRefugeTrail,3.4f,0);
            Roads(SolvathOverlookTrail,3.1f,0);
            Roads(ReedwaterShoreTrail,2.6f,0);
            Route(SolvathDescentRoad,7.3f,1);
            Route(wildlandsMain,7.1f,1);
            Route(wildlandsScenic,4.4f,0);
            foreach(var path in SolvathFrontierRoutes)Route(path,14f,1);
            Bridge(24,195,24,258,7.6f);
            Bridge(MereBridgeA.x,MereBridgeA.z,MereBridgeB.x,MereBridgeB.z,6.3f);
            Bridge(ReedwaterCrossingX,ReedwaterBridgeStart,ReedwaterCrossingX,ReedwaterBridgeEnd,9.6f);

            foreach(var road in kingdomRoads)
                Roads(road.Path,road.Width,road.Street?(byte)2:(byte)0,MiniXZ(CivicOrigin));
            // The original Gate Square old ward links the exact five authored district entrances.
            Roads(new[]{new Vector2(-36,18),new Vector2(-7,18),new Vector2(-4,17),new Vector2(-4,7),new Vector2(0,2),
                        new Vector2(8,9),new Vector2(11,18),new Vector2(36,18)},4.8f,2,MiniXZ(CivicOrigin));
            Roads(new[]{new Vector2(0,-32),new Vector2(0,2),new Vector2(5,6),new Vector2(6,17),new Vector2(11,30),new Vector2(11,42)},5.1f,2,MiniXZ(CivicOrigin));
            Roads(new[]{new Vector2(-12,-34),new Vector2(-10,-15),new Vector2(0,-7),new Vector2(10,-10),new Vector2(17,-34)},4.4f,2,MiniXZ(CivicOrigin));
            foreach(var lot in kingdomLots)
                miniFootprints.Add(new MiniFootprint(lot.p+MiniXZ(CivicOrigin),lot.r,lot.f,lot.size,lot.style%4));
            // Old-ward solid rectangles are actual shared building, piazza, and outer-wall footprints.
            foreach(var solid in civicObstacles)
                if(KingdomOldWard(solid.center.x,solid.center.y)&&solid.width>=.6f&&solid.height>=.6f)
                    AxisFoot(solid.center+MiniXZ(CivicOrigin),solid.size,1);
            // Read actual collider sizes/orientation for older hamlet homes and castle/gate pieces.
            // This narrow whitelist deliberately excludes chests, NPCs, signs, and world interactables.
            if(solvathRoot)foreach(Transform child in solvathRoot.transform)
            {
                var label=child.name;
                bool landmark=label.StartsWith("Bark house side walls",System.StringComparison.Ordinal)||
                    label.StartsWith("Crown gate /",System.StringComparison.Ordinal)||
                    label.StartsWith("Crown court /",System.StringComparison.Ordinal)||
                    label.StartsWith("River Gate watchtower",System.StringComparison.Ordinal)||
                    label.StartsWith("River Gate outer curtain wall",System.StringComparison.Ordinal)||
                    label.StartsWith("River Gate masonry beside",System.StringComparison.Ordinal);
                if(!landmark||!child.TryGetComponent<BoxCollider>(out var box))continue;
                var position=child.TransformPoint(box.center);
                var r=MiniXZ(child.right).normalized;
                var f=MiniXZ(child.forward).normalized;
                var size=new Vector2(box.size.x*Mathf.Abs(child.lossyScale.x),box.size.z*Mathf.Abs(child.lossyScale.z));
                miniFootprints.Add(new MiniFootprint(MiniXZ(position),r,f,size,2));
            }

            Mark("Ashward Basin",Home,3);Mark("Ashward Core",Core,1);
            Mark("Cedarfell Bellcourt",SolvathBellcourt,2);Mark("Hollowglass Bridge",SolvathBridgePlaque,2);
            Mark("Lantern Refuge",SolvathRefuge,3);Mark("Root-Spire",RootCourt,3);
            Mark("High Lantern",SolvathHighLantern,2);Mark("Hollowbark Abbey",AbbeyCourt,3);
            Mark("Alder Mere",new Vector3(-221,0,532),2);
            Mark("Lamplighter Falls",new Vector3(47.8f,0,549.9f),1);Mark("Lantern Arches",new Vector3(104,0,557),2);
            Mark("River Gate",SolvathGateCourt,3);
            Mark("West Pass",SolvathFrontierGates[0],2);Mark("Reed Pass",SolvathFrontierGates[1],2);
            CityMark("Gate Square",0,8,3);CityMark("Embermarket",-23,10,2);CityMark("Larkhomes",22,-18,2);
            Mark("Town Registry",CivicAcademyBoard,2);CityMark("Crown Keep",0,226,3);
            CityMark(SolvathKingdomDistrictNames[0],-84,46,2);
            CityMark(SolvathKingdomDistrictNames[1],91,45,2);
            CityMark(SolvathKingdomDistrictNames[2],-42,119,2);
            CityMark(SolvathKingdomDistrictNames[3],11,164,2);
            CityMark(SolvathKingdomDistrictNames[4],-47,-53,2);
            for(int i=0;i<frontierTowns.Length&&i<SolvathFrontierAnchors.Length;i++)
                Mark(frontierTowns[i],SolvathFrontierAnchors[i],3);
            for(int i=0;i<frontierAdditionalSites.Length&&i+6<frontierNames.Length;i++)
                Mark(frontierNames[i+6],frontierAdditionalSites[i],2);
            MiniChartAddRoute(AshwatchShelfRoute,2.5f,false);
            MiniChartAddLandmark("Ashwatch Shelf",AshwatchRelic,2);
            MiniChartAddRoute(VesperglassMainRoute,2.6f);
            MiniChartAddRoute(VesperglassReturnRoute,2.1f,false);
            MiniChartAddRoute(VesperglassVistaRoute,2.1f,false);
            MiniChartAddRoute(VesperglassShrineRoute,2.1f,false);
            MiniChartAddLandmark("Vesperglass Shrine",VesperglassShrine,3);
            MiniChartAddLandmark("Vesperglass Outlook",VesperglassOverlook,2);
            var brass=MiniXZ(IronDockFloor);
            Roads(new Vector2[]{new(0,-58),new(0,-1),new(30,1),new(38,42),new(65,42),new(86,64),new(92,105)},5.2f,2,brass);
            Roads(new Vector2[]{new(0,-1),new(-17,4),new(-37,21),new(-30,46)},3.6f,0,brass);
            MiniChartAddLandmark("Impound Pier",brass+new Vector2(0,-44),2);
            MiniChartAddLandmark("Inspection Fork",brass+new Vector2(0,1),1);
            MiniChartAddLandmark("Foundry Ring",brass+new Vector2(92,105),2);
            RegisterSolvathMiniMapExtensions();
        }

        void MiniSample(float x,float z,out float y,out byte kind)
        {
            float dockX=x-IronDockFloor.x,dockZ=z-IronDockFloor.z;
            if(TryUpperApexDeck(x,z,out float upperY)){y=upperY-IronDockFloor.y;kind=5;return;}
            if(ApexLowerBounds.Contains(new Vector2(x,z))){y=ApexFloor(x,z)-IronDockFloor.y;kind=4;return;}
            if(FoundryRingBounds.Contains(new Vector2(x,z))||(dockX>=38&&dockX<=65&&Mathf.Abs(dockZ-42)<=3))
            {y=FoundryRingFloor(x,z)-IronDockFloor.y;kind=4;return;}
            if(dockX>=-49&&dockX<=49&&dockZ>=-59&&dockZ<=54&&
               (dockZ>=-11||Mathf.Abs(dockX)<8.6f||Mathf.Abs(dockX)>=17.75f))
            {y=0;kind=5;return;}
            if(x>96&&InAshwatchShelfXZ(x,z)){y=AshwatchShelfFloor(x,z);kind=2;return;}
            if(InVesperglassReachXZ(x,z)){y=VesperglassFloor(x,z);kind=2;return;}
            var extra=MiniExtension(new Vector2(x,z));
            if(extra!=null){y=extra.floor(x,z);kind=5;return;}
            if(InSolvathCivicXZ(x,z))
            {
                float lx=x-CivicOrigin.x,lz=z-CivicOrigin.z;
                y=SolvathKingdomFloor(lx,lz);kind=(byte)(KingdomOldWard(lx,lz)?4:5);
                return;
            }
            if(InSolvathFrontierXZ(x,z))
            {
                y=SolvathFrontierGround(x,z);
                kind=(byte)(6+(int)FrontierClimate(x,z));
                return;
            }
            if(x>=WildWest&&x<WildSeam&&z>=WildSouth&&z<=WildNorth)
            {
                y=WildlandsTerrain(x,z);kind=3;return;
            }
            if(z>=SolvathSouth&&z<=SolvathDescentNorth&&x>=-SolvathHalfWidth&&
               x<=(z>=SolvathDescentSeam?SolvathDescentEast:SolvathHalfWidth))
            {
                y=z>=SolvathDescentSeam?SolvathDescentTerrain(x,z):SolvathJourneyHeight(x,z);
                kind=(byte)(z>382?2:1);
                return;
            }
            y=0;kind=0;
        }

        static float MiniWater(float x,float z,float h)
        {
            if(x>-95&&x<95&&z>=218&&z<=241)
                return Mathf.SmoothStep(.3f,1,Mathf.Min((z-218)*.30f,(241-z)*.32f));
            if(x>=-96&&x<=SolvathDescentEast&&z>528&&z<580)
            {
                float width=ReedwaterSpan(x)+2.4f;
                float off=Mathf.Abs(z-ReedwaterAxis(x));
                if(off<width)return Mathf.SmoothStep(.36f,1,1-off/width);
            }
            if(x>-254&&x<-131&&z>486&&z<585)
            {
                float radius=WildMereRadius(x,z);
                if(radius<1.10f)return Mathf.SmoothStep(.24f,.96f,(1.10f-radius)*2.7f);
            }
            // Chart the existing Ashward seep pools, at their translated journey coordinates.
            if(MiniPond(x,z,-14,44,5.2f)||MiniPond(x,z,35,52,8)||
                MiniPond(x,z,-18,SolTravelOldZ(78),5.2f)||MiniPond(x,z,23,SolTravelOldZ(112),8)||
                MiniPond(x,z,-12,-29,5.2f))return .72f;
            return 0;
        }
        static bool MiniPond(float x,float z,float a,float b,float radius)
        {
            float dz=(z-b)/6.6f;
            return Mathf.Abs(dz)<1&&(x-a)*(x-a)/(radius*radius)+dz*dz<1;
        }

        void PumpMiniChart(Vector2 position,int zone)
        {
            InitMiniChart();
            if(miniStamp==Time.frameCount)return;
            miniStamp=Time.frameCount;
            AdvanceMiniChart(position,zone);
        }
        // Exposed only inside the partial so a Unity fixture can advance a bounded number of slices
        // without waiting for fake camera changes. Live gameplay calls once per HUD frame at most.
        void AdvanceMiniChart(Vector2 position,int zone)
        {
            var desired=MiniTileKey(position,zone);var view=MiniView(position,zone);
            if(miniPages.TryGetValue(desired,out var ready))
            {
                ready.stamp=++miniSequence;miniVisible=ready;miniBuild=null;return;
            }
            if(miniVisible==null||miniVisible.key.z!=zone||!MiniContains(miniVisible.bounds,view))
            {
                miniVisible=null;
                foreach(var entry in miniPages)
                    if(entry.Key.z==zone&&MiniContains(entry.Value.bounds,view)&&
                       (miniVisible==null||entry.Value.stamp>miniVisible.stamp))miniVisible=entry.Value;
            }
            if(miniBuild==null||miniBuild.key.z!=zone||
               (miniBuild.key!=desired&&!MiniContains(miniBuild.bounds,view)))
                miniBuild=new MiniBuild{key=desired,bounds=MiniTileBounds(desired)};
            if(StepMiniBuild(miniBuild))CommitMiniChart(miniBuild,view);
        }
        bool StepMiniBuild(MiniBuild job)
        {
            var budget=Stopwatch.StartNew();
            if(job.phase==0)
            {
                for(int i=0;i<6&&job.row<MiniSamples&&(i==0||budget.ElapsedTicks*1000.0/Stopwatch.Frequency<1.85);i++,job.row++)
                {
                    int k=job.row;
                    float z=Mathf.Lerp(job.bounds.yMin,job.bounds.yMax,k/(float)(MiniSamples-1));
                    for(int j=0;j<MiniSamples;j++)
                    {
                        float x=Mathf.Lerp(job.bounds.xMin,job.bounds.xMax,j/(float)(MiniSamples-1));
                        int q=k*MiniSamples+j;
                        MiniSample(x,z,out job.height[q],out job.kind[q]);
                    }
                }
                if(job.row==MiniSamples){job.phase=1;job.row=0;}
                return false;
            }
            if(job.phase==1)
            {
                for(int i=0;i<33&&job.row<MiniSize&&(i==0||budget.ElapsedTicks*1000.0/Stopwatch.Frequency<2.05);i++,job.row++)
                    PaintMiniRow(job,job.row);
                if(job.row==MiniSize){job.phase=2;job.next=0;}
                return false;
            }
            if(job.phase==2)
            {
                for(int i=0;i<85&&job.next<miniRoads.Count&&(i==0||budget.ElapsedTicks*1000.0/Stopwatch.Frequency<2.0);i++,job.next++)
                    PaintMiniRoad(job,miniRoads[job.next]);
                if(job.next==miniRoads.Count){job.phase=3;job.next=0;}
                return false;
            }
            if(job.phase==3)
            {
                if(job.key.z!=MiniFrontier)
                    for(int i=0;i<95&&job.next<miniFootprints.Count&&(i==0||budget.ElapsedTicks*1000.0/Stopwatch.Frequency<2.0);i++,job.next++)
                        PaintMiniFootprint(job,miniFootprints[job.next]);
                if(job.key.z==MiniFrontier||job.next==miniFootprints.Count)job.phase=4;
                if(job.phase!=4)return false;
            }
            return true;
        }

        static void PaintMiniRow(MiniBuild job,int row)
        {
            const float step=MiniSamples-1;
            float v=(row+.5f)/MiniSize;
            float hz=v*step;
            int iz=Mathf.Min((int)hz,MiniSamples-2);
            float tz=hz-iz;
            float worldZ=job.bounds.yMin+job.bounds.height*v;
            float contour=job.key.z==MiniFrontier?11f:job.key.z==MiniCity?3.2f:3.7f;
            int z0=iz*MiniSamples,z1=z0+MiniSamples;
            for(int col=0;col<MiniSize;col++)
            {
                float u=(col+.5f)/MiniSize,hx=u*step;
                int ix=Mathf.Min((int)hx,MiniSamples-2);
                float tx=hx-ix;
                int q=row*MiniSize+col;
                float worldX=job.bounds.xMin+job.bounds.width*u;
                byte style=job.kind[(tz>.5f?z1:z0)+(tx>.5f?ix+1:ix)];
                if(style==0){job.pixels[q]=((row+col)%13==0)?new Color32(37,40,53,255):miniLand[0];continue;}
                float a=job.height[z0+ix],b=job.height[z0+ix+1],c=job.height[z1+ix],d=job.height[z1+ix+1];
                float h=Mathf.Lerp(Mathf.Lerp(a,b,tx),Mathf.Lerp(c,d,tx),tz);
                float tilt=Mathf.Clamp((a-b+c-d+b-d+a-c)/(3.6f*contour),-.31f,.36f);
                float band=Mathf.Repeat(h/contour,1);
                float relief=1+tilt+(h/(job.key.z==MiniFrontier?660f:142f))+
                    (band<.115f&&Mathf.Abs(a-d)+Mathf.Abs(b-c)>contour*.36f?-.10f:band<.43f?-.027f:.018f);
                if(((col*127+row*59+(row/4)*20)&15)==0)relief*=.97f;
                var pigment=MiniTone(miniLand[style],relief);
                // The frontier has no authored coastline here; only actual rivers and pools are blue.
                float wet=style>=6||style==4||style==5?0:MiniWater(worldX,worldZ,h);
                if(wet>0)pigment=Color32.Lerp(miniBank,miniDeep,wet);
                job.pixels[q]=pigment;
            }
        }
        static Color32 MiniTone(Color32 p,float gain)=>new((byte)Mathf.Clamp(Mathf.RoundToInt(p.r*gain),0,255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(p.g*gain),0,255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(p.b*gain),0,255),255);
        static Vector2 MiniPixel(Rect page,Vector2 point)=>(point-page.min)*(MiniSize/page.width);
        static void PaintMiniRoad(MiniBuild job,MiniRoad road)
        {
            float width=Mathf.Max(road.width*(MiniSize/job.bounds.width)*.5f,road.type==3?1.4f:road.type==1?1.22f:.84f);
            var a=MiniPixel(job.bounds,road.a);
            var b=MiniPixel(job.bounds,road.b);
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-width-1));
            int x1=Mathf.Min(MiniSize-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+width+1));
            int z0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-width-1));
            int z1=Mathf.Min(MiniSize-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+width+1));
            if(x0>x1||z0>z1)return;
            Vector2 axis=b-a;
            float inv=1/Mathf.Max(.001f,axis.sqrMagnitude),edge=(width+.43f)*(width+.43f),core=width*width;
            Color32 paint=road.type==3?miniBridge:road.type==2?miniCityRoad:road.type==1?miniRoadBright:miniRoadFaint;
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                Vector2 p=new Vector2(x+.5f,z+.5f)-a;
                float f=Mathf.Clamp01(Vector2.Dot(p,axis)*inv);
                float sq=(p-axis*f).sqrMagnitude;
                if(sq>edge)continue;
                int idx=z*MiniSize+x;
                if(sq<=core)job.pixels[idx]=paint;
                else if(job.pixels[idx].r<145)job.pixels[idx]=Color32.Lerp(job.pixels[idx],miniRoadEdge,.65f);
            }
        }
        static void PaintMiniFootprint(MiniBuild job,MiniFootprint b)
        {
            float scale=MiniSize/job.bounds.width;
            var p=MiniPixel(job.bounds,b.p);
            var half=b.size*(scale*.5f);
            Vector2 e=new(Mathf.Abs(b.r.x*half.x)+Mathf.Abs(b.f.x*half.y),Mathf.Abs(b.r.y*half.x)+Mathf.Abs(b.f.y*half.y));
            int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-e.x-.18f)),x1=Mathf.Min(MiniSize-1,Mathf.CeilToInt(p.x+e.x+.18f));
            int z0=Mathf.Max(0,Mathf.FloorToInt(p.y-e.y-.18f)),z1=Mathf.Min(MiniSize-1,Mathf.CeilToInt(p.y+e.y+.18f));
            if(x0>x1||z0>z1)return;
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                var own=new Vector2(x+.5f-p.x,z+.5f-p.y);
                float dx=Vector2.Dot(own,b.r),dz=Vector2.Dot(own,b.f);
                float distance=Mathf.Min(half.x-Mathf.Abs(dx),half.y-Mathf.Abs(dz));
                if(distance<-.06f)continue;
                job.pixels[z*MiniSize+x]=distance<.59f?miniWall:
                    Mathf.Abs(dx)<.5f?MiniTone(miniBuilding[b.variant],1.16f):miniBuilding[b.variant];
            }
        }
        static Texture2D MakeMiniTexture(MiniBuild job,string label)
        {
            var tex=new Texture2D(MiniSize,MiniSize,TextureFormat.RGBA32,false)
            {name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            tex.SetPixels32(job.pixels);tex.Apply(false,true);
            return tex;
        }
        void CommitMiniChart(MiniBuild job,Rect view)
        {
            var tex=MakeMiniTexture(job,"Solvath chart cache "+job.key);
            if(miniPages.Count>=MiniCapacity)
            {
                MiniPage old=null;
                foreach(var entry in miniPages)
                    if(old==null||entry.Value.stamp<old.stamp)old=entry.Value;
                if(old!=null)
                {
                    if(miniVisible==old)miniVisible=null;
                    if(old.image)Destroy(old.image);
                    miniPages.Remove(old.key);
                }
            }
            var page=new MiniPage{key=job.key,bounds=job.bounds,image=tex,stamp=++miniSequence};
            miniPages[page.key]=page;
            if(MiniContains(page.bounds,view))miniVisible=page;
            miniBuild=null;
        }

        static Rect MiniUV(Rect page,Rect view)=>new((view.x-page.x)/page.width,(view.y-page.y)/page.height,
            view.width/page.width,view.height/page.height);
        static Vector2 MiniScreenPoint(Rect image,Rect view,Vector2 world)=>new(
            image.x+(world.x-view.xMin)/view.width*image.width,
            image.y+(view.yMax-world.y)/view.height*image.height);
        static float MiniHeading(Vector3 forward)=>Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;

        string MiniAreaTitle(Vector2 p,int zone)
        {
            if(zone==MiniCity)return MiniExtension(p)?.name??"SOLVATH CITY";
            if(zone==MiniFrontier)return "THE FRONTIER";
            if(p.x>=AshwatchBridgeStart&&InAshwatchShelfXZ(p.x,p.y))return "ASHWATCH SHELF";
            if(InVesperglassReachXZ(p.x,p.y))return "VESPERGLASS REACH";
            if(p.x<-96&&p.y>408)return "WEST WILDLANDS";
            if(p.y>464)return "REEDWATER";
            if(p.y>73)return "PILGRIM ROAD";
            return "ASHWARD BASIN";
        }
        Rect MiniPanelRect()
        {
            float w=aelW/aelH<1.21f?272f:226f;
            return new Rect(aelW-w-22,22,w,w+43);
        }

        void DrawSolvathMiniMap()
        {
            if(screen!=Screen.Play||!walker)return;
            InitMiniChart();
            var p=MiniXZ(walker.position);
            if(!MiniOutdoor(p))return;
            int zone=MiniZone(p);
            PumpMiniChart(p,zone);
            var panel=MiniPanelRect();
            AelHudPlate(panel.x,panel.y,panel.width,panel.height,aelHudEdge);
            AelLabel(panel.x+10,panel.y+2,panel.width-58,22,MiniAreaTitle(p,zone),12,aelBone,true);
            AelLabel(panel.x+panel.width-41,panel.y+2,32,22,"N ↑",12,aelGold,true,TextAnchor.MiddleRight);
            var picture=new Rect(panel.x+8,panel.y+26,panel.width-16,panel.width-16);
            AelFill(picture.x,picture.y,picture.width,picture.height,new Color(.102f,.123f,.158f,1));
            var view=MiniView(p,zone);
            if(miniVisible?.image&&MiniContains(miniVisible.bounds,view))
            {
                var tint=GUI.color;GUI.color=Color.white;
                GUI.DrawTextureWithTexCoords(picture,miniVisible.image,MiniUV(miniVisible.bounds,view),false);
                GUI.color=tint;
                DrawMiniLandmarks(picture,view);
            }
            else
            {
                AelLabel(picture.x+8,picture.y+picture.height*.75f,picture.width-16,19,"Charting the area…",11,aelDull,false,TextAnchor.MiddleCenter);
            }
            DrawStoryChartMarker(picture,view,walker.position,6);
            DrawMiniPlayer(picture.center,MiniHeading(HorseMounted?AeloriaHorseFacing:walkerArt.forward));
            float bar=zone==MiniFrontier?300f:zone==MiniCity?30f:50f;
            float distance=picture.width*bar/view.width;
            float y=picture.yMax+12;
            AelFill(picture.x+4,y,distance,1,aelDull);
            AelFill(picture.x+4,y-3,1,4,aelDull);
            AelFill(picture.x+3+distance,y-3,1,4,aelDull);
            AelLabel(picture.x+10+distance,y-8,62,16,bar+" m",10,aelDull);
            AelLabel(picture.xMax-94,y-8,91,16,"Chart ["+BoundName(Binding.Map)+"]",10,aelGold,true,TextAnchor.MiddleRight);
        }

        void DrawMiniLandmarks(Rect picture,Rect view,int labelLimit=4)
        {
            miniLabels.Clear();
            miniLabels.Add(new Rect(picture.center.x-20,picture.center.y-20,40,40));
            int placed=0;
            for(int priority=3;priority>=1;priority--)
            for(int i=0;i<miniLandmarks.Count;i++)
            {
                var spot=miniLandmarks[i];
                if(spot.importance!=priority||!view.Contains(spot.p))continue;
                var s=MiniScreenPoint(picture,view,spot.p);
                if(s.x<picture.x+6||s.x>picture.xMax-6||s.y<picture.y+6||s.y>picture.yMax-6||
                    (s-picture.center).sqrMagnitude<13*13)continue;
                AelFill(s.x-3,s.y-3,7,7,new Color(.15f,.13f,.17f,.97f));
                AelFill(s.x-1,s.y-1,3,3,priority==3?aelGold:aelBone);
                if(placed>=labelLimit)continue;
                float w=Mathf.Min(picture.width-12,spot.name.Length*5.85f+10);
                var note=new Rect(Mathf.Clamp(s.x-w*.5f,picture.x+4,picture.xMax-w-4),s.y+6,w,14);
                if(note.yMax>picture.yMax-3)note.y=s.y-20;
                bool intersects=false;
                foreach(var rect in miniLabels)if(rect.Overlaps(note)){intersects=true;break;}
                if(intersects||note.y<picture.y+2)continue;
                miniLabels.Add(note);placed++;
                AelFill(note.x,note.y,note.width,note.height,new Color(.051f,.047f,.065f,.89f));
                AelLabel(note.x+1,note.y,note.width-2,note.height,spot.name,10,aelBone,true,TextAnchor.MiddleCenter);
            }
        }
        Texture2D GetMiniArrow()
        {
            if(!miniArrow)
            {
                const int w=21,h=23;
                var data=new Color32[w*h];
                for(int y=1;y<h-1;y++)
                {
                    int notch=y<6?6+(int)(y*.56f):Mathf.RoundToInt(Mathf.Lerp(9,1,(y-6)/15f));
                    for(int x=w/2-notch;x<=w/2+notch;x++)
                    {
                        if(y<6&&Mathf.Abs(x-w/2)<6-y)continue;
                        bool edge=x==w/2-notch||x==w/2+notch||y is 1 or 21;
                        data[x+y*w]=edge?new Color32(34,31,39,255):x<=w/2?new Color32(255,221,137,255):new Color32(194,132,69,255);
                    }
                }
                miniArrow=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {name="Solvath facing marker",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                miniArrow.SetPixels32(data);miniArrow.Apply(false,true);
            }
            return miniArrow;
        }
        static Matrix4x4 MiniPlayerMarkerMatrix(Matrix4x4 hud,Vector2 center,float yaw)
        {
            // The HUD is already scaled to fit the window. Place and rotate the
            // marker in that logical space, so rotation cannot move its center.
            return hud*Matrix4x4.TRS(new Vector3(center.x,center.y,0),
                Quaternion.Euler(0,0,yaw),Vector3.one);
        }
        void DrawMiniPlayer(Vector2 p,float yaw)
        {
            var arrow=GetMiniArrow();
            var matrix=GUI.matrix;var tint=GUI.color;
            try{
                GUI.matrix=MiniPlayerMarkerMatrix(matrix,p,yaw);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(-9,-10,18,20),arrow,ScaleMode.StretchToFill,true);
            }finally{GUI.matrix=matrix;GUI.color=tint;}
        }

        void DisposeSolvathMiniMap()
        {
            foreach(var entry in miniPages)if(entry.Value.image)Destroy(entry.Value.image);
            miniPages.Clear();
            if(miniArrow)Destroy(miniArrow);
            miniArrow=null;miniVisible=null;miniBuild=null;
            miniRoads.Clear();miniFootprints.Clear();miniLandmarks.Clear();miniExtraRegions.Clear();
            miniLabels.Clear();miniStamp=-1;miniInitialized=false;
            DisposeAtlasTerrain();
        }
    }
}
