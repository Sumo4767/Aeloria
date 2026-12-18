using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int SolvathTravelVersion=1;
        const float SolvathLegacySeam=58f,SolvathJourneyInsert=312f;
        const float SolvathReturnThreshold=72f+SolvathJourneyInsert;
        const float SolvathHalfWidth=96f,SolvathSouth=-60f,SolvathNorth=SolvathDescentSeam;
        static readonly Vector3 SolvathReturnArena=new(0,.06f,88f+SolvathJourneyInsert);
        static readonly Vector3 SolvathBellcourt=new(-49,0,143);
        static readonly Vector3 SolvathBridgePlaque=new(27.7f,.15f,248);
        static readonly Vector3 SolvathRefuge=new(-28,0,315);
        static readonly Vector3 SolvathHighLantern=new(43,6,438);
        static readonly Vector2[] SolvathOverlookTrail={new(18,415),new(23,420),new(29,426),new(34,431),new(43,438),new(48,443)};
        static readonly Vector2[] SolvathNorthRoad={
            new(0,-54),new(1,-34),new(.2f,-26),new(-1,-15),new(0,0),new(0,17),new(.8f,31),new(-1.8f,47),
            new(0,56),new(-11,82),new(-28,104),new(-35,118),new(-21,141),new(-6,159),new(13,177),new(24,200),
            new(24,249),new(16,269),new(-5,289),new(-18,307),new(-12,326),new(-1,351),new(0,369),
            new(1.4f,66+SolvathJourneyInsert),new(0,88+SolvathJourneyInsert),new(0,106+SolvathJourneyInsert),new(.2f,116+SolvathJourneyInsert)
        };
        static readonly Vector2[] SolvathBellTrail={
            new(-35,118),new(-50,131),new(-49,143),new(-40,154),new(-25,153),new(-6,159)
        };
        static readonly Vector2[] SolvathRefugeTrail={
            new(-18,307),new(-27,308),new(-33,312),new(-28,315),new(-22,321),new(-12,326)
        };
        static readonly Vector2[] SolvathRimTrail={
            new(13,177),new(42,184),new(51,198),new(54,218),new(63,232),new(56,249),new(43,258),new(16,269)
        };
        int solvathRest;

        static float SolTravelOldZ(float z)=>z<SolvathLegacySeam?z:z+SolvathJourneyInsert;
        static Vector3 SolTravelOldPoint(Vector3 p){p.z=SolTravelOldZ(p.z);return p;}

        static Vector3 SolvathRestoreMapPosition(Vector3 old,int version)
        {
            // v0 stored positions in the original single strip. The relocated northern slice keeps all
            // local offsets, including a save at either Vaelen court, the Spire, bridge-free trails and dock.
            if(IsMeridianPocket(old))return old;
            if(old.x>96&&InAshwatchShelfXZ(old.x,old.z))
                return new Vector3(old.x,AshwatchShelfFloor(old.x,old.z)+.12f,old.z);
            if(InVesperglassReachXZ(old.x,old.z))
                return new Vector3(old.x,VesperglassFloor(old.x,old.z)+.12f,old.z);
            if(InCharterlightCampusXZ(old.x,old.z))return RestoreCharterlightPosition(old); if(InSolvathFrontierXZ(old.x,old.z))return RestoreSolvathFrontierPosition(old);
            if(InSolvathCivicXZ(old.x,old.z))return RestoreCivicPosition(old);
            if(version<SolvathTravelVersion)old.z=SolTravelOldZ(old.z);
            // Terrain may now rise underneath an old off-road save, especially on the lookout spur.
            if(SolvathCanRestore(old))old.y=Mathf.Max(old.y,SolHeight(old.x,old.z)+.12f);
            return old;
        }
        static bool SolvathCanRestore(Vector3 p)
        {
            if(p.x>96&&InAshwatchShelfXZ(p.x,p.z)&&Mathf.Abs(p.y-AshwatchShelfFloor(p.x,p.z))<10)return true;
            if(InVesperglassReachXZ(p.x,p.z)&&Mathf.Abs(p.y-VesperglassFloor(p.x,p.z))<10)return true;
            if(IsMeridianPocket(p)||InAeloriaHouseInterior(p)||CanRestoreCharterlight(p)||CanRestoreSolvathFrontier(p))return true;
            return !float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)
                &&((p.x>-SolvathHalfWidth+1&&p.x<(p.z>SolvathDescentSeam?SolvathDescentEast:SolvathHalfWidth)-1
                    &&p.z>SolvathSouth&&p.z<SolvathDescentNorth-1)||InSolvathWildlandsXZ(p.x,p.z)||InSolvathCivicXZ(p.x,p.z))
                &&p.y>-12f&&p.y<80f;
        }
        Vector3 SolvathRespawnPosition()
        {
            if(solvathRest!=1)return stage>0?new Vector3(0,.08f,-7):Home;
            return new Vector3(-23,SolHeight(-23,314)+.12f,314);
        }

        bool TickSolvathJourneyContext(Vector3 p,bool pressed)
        {
            if(TickSolvathWildlandsContext(p,pressed))return true;
            if(TickSolvathDescentContext(p,pressed))return true;
            if(FlatDistance(p,SolvathRefuge)<3.9f)
            {
                nearbyText=InteractHint("Rest and save at Lantern Refuge");
                if(pressed)
                {
                    // An explicit rest updates only the active chronicle. Loading derives the same safe
                    // camp position; it does not restore or move characters from anyone else's slot.
                    solvathRest=1;hp=MaxHealth;energy=100;guardValue=GuardCapacity;guardBrokenLeft=0;guardRegenDelay=0;
                    SaveWorld();
                    StoryNote("Lantern Refuge restores you. This chronicle now returns here if you fall.");
                }
                return true;
            }
            if(FlatDistance(p,SolvathBellcourt)<3.7f)
            {
                nearbyText=InteractHint("Read Cedarfell's bell inscription");
                if(pressed)StoryNote("Before the road fell, the bell guided pilgrims through the fog. Its keeper carried the last flame north.");
                return true;
            }
            if(FlatDistance(p,SolvathBridgePlaque)<3.8f)
            {
                nearbyText=InteractHint("Read the Hollowglass waystone");
                if(pressed)StoryNote("Follow the warm lanterns past the far bank: Refuge first, Root-Spire beyond.");
                return true;
            }
            return false;
        }

        static float SolvathRoadDistanceSquared(Vector2 p,Vector2[] path)
        {
            float best=float.PositiveInfinity;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var d=path[i]-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.002f,d.sqrMagnitude));
                best=Mathf.Min(best,(p-a-d*t).sqrMagnitude);
            }
            return best;
        }
        static float SolvathJourneyHeight(float x,float z)
        {
            if(z>SolvathDescentSeam)return SolvathDescentHeight(x,z);
            float n=Mathf.PerlinNoise((x+105f)*.057f,(z+99f)*.046f);
            float side=Mathf.InverseLerp(13,62,Mathf.Abs(x));
            if(z<57||z>371)
            {
                float original=side*(.35f+Mathf.PerlinNoise((x+105f)*.057f,(z-(z>371?SolvathJourneyInsert:0)+99)*.046f)*2.7f);
                if(z>419&&x>19)
                {
                    float distance=SolvathRoadDistanceSquared(new Vector2(x,z),SolvathOverlookTrail);
                    float tooth=Mathf.PerlinNoise(x*.27f,z*.29f);
                    float shelf=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,96+tooth*43,distance));
                    float climb=Mathf.SmoothStep(0,1,Mathf.InverseLerp(420,435,z));
                    original=Mathf.Max(original,6f*shelf*climb);
                }
                return SolvathLedgeRamp(x,z,original);
            }

            var q=new Vector2(x,z);
            float low=Mathf.Min(SolvathRoadDistanceSquared(q,SolvathNorthRoad),SolvathRoadDistanceSquared(q,SolvathBellTrail));
            low=Mathf.Min(low,SolvathRoadDistanceSquared(q,SolvathRefugeTrail));
            low=Mathf.Min(low,SolvathRoadDistanceSquared(q,SolvathRimTrail));
            float lane=Mathf.InverseLerp(20f,380f,low);
            float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(197,221,z))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(259,237,z));
            // The ravine always has a walkable shore slope. The bridge stays at the road's y=0 datum.
            float profile=lane*(.22f+5.7f*n)+Mathf.InverseLerp(69,96,Mathf.Abs(x))*(.38f+3.2f*n);
            float ending=Mathf.Clamp01(Mathf.Min((z-57)/14,(371-z)/14));
            float bellFloor=Mathf.InverseLerp(6,14,Vector2.Distance(q,new Vector2(SolvathBellcourt.x,SolvathBellcourt.z)));
            float campFloor=Mathf.InverseLerp(7,16,Vector2.Distance(q,new Vector2(SolvathRefuge.x,SolvathRefuge.z)));
            profile*=Mathf.Min(bellFloor,campFloor);
            return Mathf.Lerp(side*(.35f+n*2.7f),profile,ending) - bank*(7.6f+(n-.5f)*1.25f);
        }

        static Vector2[] SolvathDensifyPath(Vector2[] path,float gap=2.5f)
        {
            var samples=new List<Vector2>{path[0]};
            for(int i=1;i<path.Length;i++)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(path[i-1],path[i])/gap));
                for(int k=1;k<=n;k++)samples.Add(Vector2.Lerp(path[i-1],path[i],k/(float)n));
            }
            return samples.ToArray();
        }

        static bool SolvathVistaClear(float x,float z)
        {
            // Leave the platform and the northeast view wedge clear of both collision trunks and distant 3D cliffs.
            return z>=428 && (x>=31 || SolvathRoadDistanceSquared(new Vector2(x,z),SolvathOverlookTrail)<84);
        }

        void BuildSolvathJourney()
        {
            BuildSolvathBellcourt();
            BuildHollowglassGorge();
            BuildLanternRefuge();
            BuildSolvathHighLantern();
            BuildSolvathJourneyMarkers();
            // Only this new section consumes the additional PRNG sequence. Old town silhouettes are unaffected.
            for(int strip=0;strip<8;strip++)
            {
                var scatter=new SolvathMesh();
                float from=68+strip*36;
                for(int pick=0;pick<36;pick++)
                {
                    float x=SolR(-93,93),z=from+SolR(0,36);
                    if(z>361||(z>199&&z<251))continue;
                    var q=new Vector2(x,z);
                    float d=SolvathRoadDistanceSquared(q,SolvathNorthRoad);
                    if(d<51||SolvathRoadDistanceSquared(q,SolvathBellTrail)<32||
                        SolvathRoadDistanceSquared(q,SolvathRimTrail)<27||SolvathRoadDistanceSquared(q,SolvathRefugeTrail)<38)continue;
                    if(Vector2.Distance(q,new Vector2(-43,145))<15f||Vector2.Distance(q,new Vector2(-28,315))<13f)continue;
                    var p=new Vector3(x,SolHeight(x,z),z);
                    if(pick%4==0)
                    {
                        float r=SolR(.5f,1.95f);
                        SolAddSprite(p,r*2.4f,r,pick%8==0?7:9);
                        SolAddSprite(p+new Vector3(1.1f,.03f,.23f),1.08f,.88f,8);
                        scatter.Disc(19,p+Vector3.up*.039f,r*1.08f,r*.53f,8);
                    }
                    else
                    {
                        bool fringes=Mathf.Abs(x)>64;
                        SolTree(scatter,p,strip==0||strip==1?SolR(11,23):SolR(8,17),strip<3&&pick%5==1,fringes);
                    }
                }
                if(scatter.vertices.Count>0)SolRender("Solvath route • scattered root beds "+strip,scatter);
            }
        }

        void BuildSolvathBellcourt()
        {
            var b=new SolvathMesh();
            float x=SolvathBellcourt.x,z=SolvathBellcourt.z;
            var court=new Vector3(x,SolHeight(x,z),z);
            SolRing(b,court,6.3f,34,30,33);
            SolRing(b,court,4.5f,26,43,46);
            // The tower sits off the loop. Its open bell arch, paired broken spires and teal moss distinguish it from Ashward.
            var facade=court+new Vector3(-8.9f,0,6.4f);
            SolArch(b,facade,4.15f,14.9f,1.22f,2.21f,-11,false);
            SolPilaster(b,facade+new Vector3(-5.1f,0,1.4f),22.1f,.95f,-1,true);
            SolPilaster(b,facade+new Vector3(5.62f,0,1.05f),18.2f,.79f,1,true);
            SolRuinSkirt(b,facade+new Vector3(-6,0,5.3f),10.2f,8.3f,-62);
            SolRuinSkirt(b,facade+new Vector3(4.9f,0,5.6f),9.8f,6.9f,59);
            var bell=facade+new Vector3(0,8.62f,-.43f);
            b.Tube(42,44,bell,bell+Vector3.up*2.8f,1.48f,.60f,10);
            b.Tube(35,26,bell-Vector3.up*.19f,bell+Vector3.up*.22f,1.61f,1.25f,10);
            b.Tube(7,24,bell+Vector3.up*2.69f,bell+Vector3.up*5.34f,.13f,.08f,6);
            b.Gem(24,25,bell-Vector3.up*.38f,new Vector3(.24f,.51f,.26f));
            SolAddSprite(facade+new Vector3(-5.3f,4.5f,-1.41f),6.2f,7.8f,6,false);
            SolAddSprite(facade+new Vector3(5.3f,1.2f,-1.57f),5.8f,6.9f,6,false);
            for(int i=0;i<14;i++)
            {
                float bx=x+SolR(-10,9),bz=z+SolR(-9,10);
                if((new Vector2(bx-x,bz-z)).sqrMagnitude<26||SolvathRoadDistanceSquared(new Vector2(bx,bz),SolvathBellTrail)<7)continue;
                var a=new Vector3(bx,SolHeight(bx,bz),bz);
                float tall=SolR(.52f,1.42f);
                b.Box(i%3==0?46:43,a+Vector3.up*(tall*.51f),new Vector3(SolR(.29f,.6f),tall,.38f),Quaternion.Euler(SolR(-8,10),SolR(-19,30),SolR(-10,8)));
                SolAddSprite(a+Vector3.right*.58f,1.14f,.75f,7);
            }
            SolTravelMarker(b,court,"Cedarfell bell inscription",false);
            SolLight("Teal oil at Cedarfell bell",court+new Vector3(0,2,.38f),new Color(.53f,.88f,.64f),2.6f,9);
            SolRender("Cedarfell Bellcourt • collapsed belfry, recovered bell and pilgrims' yard",b);
        }

        void BuildHollowglassGorge()
        {
            var b=new SolvathMesh();
            const float deckX=24,near=195,far=258;
            const float half=3.8f;
            SolSolid("Hollowglass Bridge • walkable span",new Vector3(deckX,.035f,(near+far)*.5f),new Vector3(half*2,.21f,far-near));
            for(int i=0;i<38;i++)
            {
                float z=near+(i+.5f)*(far-near)/38;
                float dx=i%5==0?.21f:-.03f;
                b.Box(i%4==0?43:i%3==0?45:44,new Vector3(deckX+dx,.087f,z),new Vector3(half*2-.046f,.13f,1.64f),Quaternion.identity);
                b.Box(47,new Vector3(deckX+dx,.18f,z-.81f),new Vector3(half*2-.22f,.047f,.062f),Quaternion.identity);
                if(i%5!=0)continue;
                int side=i%2==0?-1:1;
                b.Box(43,new Vector3(deckX+side*3.55f,-.12f,z),new Vector3(.95f,.48f,1.42f),Quaternion.identity);
                if(i%3==0)SolAddSprite(new Vector3(deckX+side*3.57f,.17f,z),.82f,2.2f,5);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=deckX+side*half;
                for(int a=0;a<6;a++)
                {
                    float z=near+4f+a*10.5f;
                    b.Box(42,new Vector3(x,.49f,z),new Vector3(.48f,.91f,3.2f),Quaternion.identity);
                    b.Box(46,new Vector3(x,.94f,z),new Vector3(.64f,.15f,3.42f),Quaternion.identity);
                    SolSolid("Hollowglass Bridge • broken parapet",new Vector3(x,.48f,z),new Vector3(.43f,.85f,3.1f));
                    if(a%2==0)
                    {
                        float floor=SolHeight(x,z);
                        b.Tube(42,44,new Vector3(x,floor-.42f,z),new Vector3(x,-.12f,z),1.29f,.88f,6);
                        b.Box(43,new Vector3(x,-.48f,z),new Vector3(2.24f,.49f,2.25f),Quaternion.identity);
                    }
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                float z=side<0?198.4f:253.6f;
                SolArch(b,new Vector3(deckX,0,z),4.55f,11.6f,1.06f,1.47f,0,side==1);
                SolLantern(b,new Vector3(deckX-4.55f,0,z-1.7f),true);
                SolLantern(b,new Vector3(deckX+4.55f,0,z-1.7f),true);
            }
            var plaque=SolvathBridgePlaque;
            SolTravelMarker(b,plaque,"Hollowglass waystone",true);
            SolRender("Hollowglass • continuous viaduct and broken river piers",b);

            var water=new SolvathMesh();
            water.Quad(12,new Vector3(-95,-5.52f,218),new Vector3(95,-5.52f,218),
                new Vector3(95,-5.52f,241),new Vector3(-95,-5.52f,241));
            RenderAeloriaPixelWater("Hollowglass / deep water",water,PixelWaterKind.Hollowglass);
            // Preserve the existing PRNG sequence of the boulders and following scenery.
            for(int j=0;j<91;j++){SolR(-91,91);SolR(219,240);SolR(.8f,4.9f);SolR(.12f,.57f);}
            var stones=new SolvathMesh();
            for(int j=0;j<24;j++)
            {
                float x=SolR(-91,91),z=j%2==0?SolR(205,219):SolR(238,255);
                if(Mathf.Abs(x-deckX)<9 || SolvathRoadDistanceSquared(new Vector2(x,z),SolvathRimTrail)<19)continue;
                var p=new Vector3(x,SolHeight(x,z),z);
                stones.Gem(41,31,p,new Vector3(SolR(2.2f,6.0f),SolR(2.5f,6f),SolR(1.7f,4.2f)),SolR(0,6));
            }
            SolRender("Hollowglass / drowned boulders",stones);
        }

        void BuildLanternRefuge()
        {
            var b=new SolvathMesh();
            var p=SolvathRefuge;p.y=SolHeight(p.x,p.z);
            SolCabin(b,p+new Vector3(-8,0,2.0f),13,true);
            SolCabin(b,p+new Vector3(-6,0,-9),-21,false);
            SolCandleReliquary(b,p+new Vector3(-2,0,-2.9f),1);
            SolLantern(b,p+new Vector3(5,0,-5.2f),true);
            SolLantern(b,p+new Vector3(3.6f,0,5.9f),true);
            SolRing(b,p,1.91f,17,32,33);
            b.Disc(24,p+Vector3.up*.038f,1.48f,1.0f,13);
            SolAddSprite(p+Vector3.up*.058f,3.37f,3.04f,10);
            SolLight("Lantern Refuge fire",p+Vector3.up*1.0f,new Color(1,.55f,.23f),4.8f,13);
            SolRuinSkirt(b,p+new Vector3(-9,0,8.8f),12,2.0f,4);
            for(int i=0;i<12;i++)
            {
                var q=p+new Vector3(SolR(-5,6),0,SolR(-9,8));
                if(FlatDistance(q,p)<2.3f)continue;
                q.y=SolHeight(q.x,q.z);
                SolFlagstone(b,q+Vector3.up*.047f,SolR(.44f,1.21f),SolR(.58f,1.33f),SolR(-14,17),i);
            }
            SolRender("Lantern Refuge • warm cabins, a safe hearth and resettable travel camp",b);
        }

        void BuildSolvathHighLantern()
        {
            var b=new SolvathMesh();
            var p=SolvathHighLantern;
            for(int side=-1;side<=1;side+=2)
            {
                var q=p+new Vector3(side*3.85f,0,side<0?-1.6f:1.39f);
                q.y=SolHeight(q.x,q.z);
                SolTravelMarker(b,q,"High Lantern sill marker",true);
            }
            // Small low side beams frame the valley, without creating a forward obstacle or a second gameplay gate.
            b.Box(42,p+new Vector3(-3.27f,.11f,.48f),new Vector3(3.98f,.28f,.62f),Quaternion.Euler(0,-45,0));
            b.Box(46,p+new Vector3(-3.27f,.24f,.48f),new Vector3(4.08f,.11f,.73f),Quaternion.Euler(0,-45,0));
            b.Box(42,p+new Vector3(1.28f,.11f,-3.89f),new Vector3(3.38f,.28f,.62f),Quaternion.Euler(0,-45,0));
            b.Box(46,p+new Vector3(1.28f,.24f,-3.89f),new Vector3(3.49f,.11f,.73f),Quaternion.Euler(0,-45,0));
            SolRender("High Lantern Overlook • open northeast camera corridor",b);
        }

        void BuildSolvathJourneyMarkers()
        {
            var b=new SolvathMesh();
            var points=SolvathDensifyPath(SolvathNorthRoad,15.5f);
            for(int i=0;i<points.Length;i++)
            {
                float z=points[i].y;
                if(z<69||z>367||z>192&&z<261)continue;
                var a=points[Mathf.Max(0,i-1)];var c=points[Mathf.Min(points.Length-1,i+1)];
                var d=(c-a).normalized;var side=new Vector2(d.y,-d.x)*(i%2==0?1:-1);
                var q=points[i]+side*3.95f;
                // Keep the refuge's horse pocket free of inherited roadside marker colliders.
                if((q-UpperRefugeTie).sqrMagnitude<20.25f)q=points[i]-side*3.95f;
                if((q-UpperRefugeTie).sqrMagnitude<20.25f)continue;
                var p=new Vector3(q.x,SolHeight(q.x,q.y),q.y);
                if(i%3==0)SolLantern(b,p,true);
                else SolTravelMarker(b,p,"Pilgrim road marker",true);
            }
            SolRender("Amber route stones and old lamp posts",b);
        }

        void SolTravelMarker(SolvathMesh b,Vector3 p,string label,bool warm)
        {
            float y=Mathf.Max(p.y,SolHeight(p.x,p.z));
            p.y=y;
            b.Box(43,p+Vector3.up*.18f,new Vector3(.99f,.35f,.82f),Quaternion.identity);
            b.Box(44,p+Vector3.up*.81f,new Vector3(.69f,1.1f,.57f),Quaternion.Euler(0,0,-4));
            b.Gem(43,46,p+Vector3.up*1.42f,new Vector3(.41f,.35f,.36f),-.22f);
            int glint=warm?27:21;
            b.Tube(24,glint,p+new Vector3(0,.67f,-.312f),p+new Vector3(0,1.24f,-.312f),.031f,.031f,4);
            b.Tube(24,glint,p+new Vector3(-.172f,1.0f,-.322f),p+new Vector3(0,1.24f,-.312f),.029f,.031f,4);
            b.Tube(24,glint,p+new Vector3(+.14f,1.0f,-.322f),p+new Vector3(0,1.24f,-.312f),.029f,.031f,4);
            SolSolid(label,p+Vector3.up*.49f,new Vector3(.64f,.98f,.51f));
        }
    }
}
