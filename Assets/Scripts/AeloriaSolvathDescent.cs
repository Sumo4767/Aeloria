using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float SolvathDescentSeam=464f, SolvathDescentNorth=664f, SolvathDescentEast=180f;
        const float ReedwaterLevel=-8.56f, ReedwaterCrossingX=104f;
        const float ReedwaterBridgeStart=541f, ReedwaterBridgeEnd=573f, ReedwaterDeck=-3.67f;
        static readonly Vector3 SolvathRiverGate=new(118,-1.55f,617);
        static readonly Vector3 SolvathGateCourt=new(118,-1.55f,638);

        // High Lantern -> Sundial Steps -> Reedwater -> Lantern Arches -> River Gate.
        // x/z are route centres and y is the lane altitude. The original lookout and all
        // old terrain stay fixed; the first two entries guide the player down the old shoulder.
        static readonly Vector3[] SolvathDescentRoad={
            new(43,6,438),new(48,6,443),new(55,3.7f,449),new(64,1.65f,457),
            new(67,1.49f,464),new(66,1.08f,471),new(58,.43f,480),new(46,-.34f,488),
            new(37,-1.52f,500),new(38,-2.66f,513),new(48,-3.84f,524),new(62,-5.55f,530),
            new(74,-5.45f,530),new(83,-4.76f,524),new(91,-4.33f,525),new(101,-3.73f,532),
            new(104,ReedwaterDeck,ReedwaterBridgeStart),new(104,ReedwaterDeck,ReedwaterBridgeEnd),
            new(110,-3.38f,581),new(118,-2.4f,596),new(118,-1.55f,609),
            new(118,-1.55f,621),new(118,-1.55f,638),new(118,-1.55f,644)
        };

        static readonly Vector2[] ReedwaterShoreTrail={new(59,529),new(57,533),new(59,538),new(63,542),new(69,542),new(73,538),new(74,530)};
        static float ReedwaterAxis(float x)=>556.4f-5.2f*Mathf.Sin(x*.027f+.42f)+.022f*(x-104);
        static float ReedwaterSpan(float x)=>7.0f+2.7f*Mathf.PerlinNoise(x*.037f,18.8f);
        static bool OnReedwaterDeck(float x,float z)=>Mathf.Abs(x-ReedwaterCrossingX)<4.58f
            &&z>=ReedwaterBridgeStart-.7f&&z<=ReedwaterBridgeEnd+.7f;

        static float DescentRoadSample(float x,float z,out float altitude,int first=5,int last=-1)
        {
            var q=new Vector2(x,z);
            float best=float.PositiveInfinity;
            altitude=0;
            if(last<0)last=SolvathDescentRoad.Length-1;
            for(int i=first;i<=last;i++)
            {
                Vector3 a=SolvathDescentRoad[i-1],b=SolvathDescentRoad[i];
                var v=new Vector2(b.x-a.x,b.z-a.z);
                var from=new Vector2(a.x,a.z);
                float t=Mathf.Clamp01(Vector2.Dot(q-from,v)/v.sqrMagnitude);
                float d=(q-from-t*v).sqrMagnitude;
                if(d>=best)continue;
                best=d;altitude=Mathf.Lerp(a.y,b.y,t);
            }
            return Mathf.Sqrt(best);
        }
        static float SolvathLedgeRamp(float x,float z,float old)
        {
            if(x<40||x>77||z<443)return old;
            float d=DescentRoadSample(x,z,out float lane,2,5);
            float shoulder=(1-DescentSmooth(4.75f,11.0f,d))*DescentSmooth(443,447.4f,z);
            return Mathf.Lerp(old,lane,shoulder);
        }
        static float DescentSmooth(float lo,float hi,float n)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,n));
        static float SolvathDescentTerrain(float x,float z)
        {
            float d=DescentRoadSample(x,z,out float lane);
            float r=Mathf.Abs(z-ReedwaterAxis(x));
            float width=ReedwaterSpan(x);
            float moss=Mathf.PerlinNoise(x*.051f+14,z*.032f+1.3f);
            float layers=Mathf.PerlinNoise(x*.009f+3.4f,z*.015f+1.5f);
            float tooth=Mathf.PerlinNoise(x*.153f,z*.121f);
            float bank=DescentSmooth(width*.55f,width+8.7f,r);
            float low=ReedwaterLevel-.37f+.09f*tooth;
            // Behind the route, distant terrain itself rises into non-colliding illustrated skyline rocks.
            float ridge=(Mathf.Max(0,layers-.22f)*10+5.3f*moss+1.2f*tooth);
            float leftShoulder=DescentSmooth(40,-28,x)*DescentSmooth(3,42,r);
            float mountain=leftShoulder*14.8f+DescentSmooth(128,176,x)*8.7f
                +DescentSmooth(646,685,z)*7.7f;
            float body=Mathf.Lerp(low,-7.95f+ridge+mountain,bank);
            float outside=DescentSmooth(4.8f,14.5f,d);

            // Full water below the crossing, rather than a terrain strip sealing the arches.
            float bridgeSlot=DescentSmooth(ReedwaterBridgeStart-.6f,ReedwaterBridgeStart+2.8f,z)
                *(1-DescentSmooth(ReedwaterBridgeEnd-3.7f,ReedwaterBridgeEnd+.6f,z));
            float channel=bridgeSlot*(1-DescentSmooth(5.2f,14.8f,Mathf.Abs(x-ReedwaterCrossingX)));
            float trail=Mathf.Lerp(lane,body,Mathf.Max(outside,channel));
            // Keep both banks beneath the horizontal slab and leave a long, shallow grade
            // at the abutments: terrain must never climb through the playable bridge deck.
            float cap=DescentSmooth(ReedwaterBridgeStart-4.1f,ReedwaterBridgeStart-.65f,z)
                *(1-DescentSmooth(ReedwaterBridgeEnd+.65f,ReedwaterBridgeEnd+5.8f,z))
                *(1-DescentSmooth(5.1f,8.4f,Mathf.Abs(x-ReedwaterCrossingX)));
            trail=Mathf.Lerp(trail,Mathf.Min(ReedwaterDeck-.05f,trail),cap);

            // Flat, open maneuvering space at the split gate and inside the playable court.
            float gate=DescentSmooth(593,606,z)*(1-DescentSmooth(645,653,z))
                *(1-DescentSmooth(14,26,Mathf.Abs(x-118)));
            trail=Mathf.Lerp(trail,-1.55f,gate);
            if(z<SolvathDescentSeam+11f)
            {
                // Sample the original last row of terrain for a watertight artwork and collision join.
                float left=Mathf.Floor(x*.25f)*4;
                float old=Mathf.Lerp(SolvathJourneyHeight(left,SolvathDescentSeam),
                    SolvathJourneyHeight(left+4,SolvathDescentSeam),(x-left)*.25f);
                trail=Mathf.Lerp(old,trail,DescentSmooth(SolvathDescentSeam,SolvathDescentSeam+11f,z));
            }
            return trail;
        }
        static float SolvathDescentHeight(float x,float z)
        {
            float ground=SolvathDescentTerrain(x,z);
            return OnReedwaterDeck(x,z)?Mathf.Max(ground,ReedwaterDeck):ground;
        }

        bool TickSolvathDescentContext(Vector3 p,bool pressed)
        {
            var q=new Vector2(p.x,p.z);
            if((q-new Vector2(46.13f,438.40f)).sqrMagnitude<10.24f)
            {
                nearbyText=InteractHint("Read the River Gate waystone");
                if(pressed)StoryNote("Reedwater road: follow the copper trees down to Lantern Arches and Solvath's River Gate.");
                return true;
            }
            if((q-new Vector2(67.8f,534.4f)).sqrMagnitude<11.22f)
            {
                nearbyText=InteractHint("Read the Reedwater inscription");
                if(pressed)StoryNote("The Lamplighters built these arches before the Spires cracked. They still cross the river every dawn.");
                return true;
            }
            if((q-new Vector2(125.75f,637.3f)).sqrMagnitude<13.69f)
            {
                nearbyText=InteractHint("Read the River Gate ledger");
                if(pressed)StoryNote("The lower wards are open to visitors. Walk to the inner gate to enter, or stay here and follow the river back.");
                return true;
            }
            return false;
        }

        void BuildSolvathValleyDescent()
        {
            BuildReedwaterLand();
            BuildReedwaterPath();
            BuildReedwaterWater();
            BuildReedwaterArches();
            BuildReedwaterDressing();
            BuildSolvathRiverGate();
        }

        void BuildReedwaterLand()
        {
            const int edge=24,step=2;
            for(int z0=(int)SolvathDescentSeam;z0<SolvathDescentNorth;z0+=edge)
            {
                var terrain=new SolvathMesh();
                int stop=Mathf.Min(z0+edge,(int)SolvathDescentNorth);
                for(int z=z0;z<stop;z+=step)
                for(int x=-(int)SolvathHalfWidth;x<SolvathDescentEast;x+=step)
                {
                    Vector3 Tap(int ax,int az)=>new(ax,SolvathWildlandsGrade(ax,az,SolvathDescentTerrain(ax,az)),az);
                    var a=Tap(x,z);var b=Tap(x+step,z);var c=Tap(x+step,z+step);var d=Tap(x,z+step);
                    float noise=Mathf.PerlinNoise(x*.114f+17,z*.063f+3);
                    float bank=Mathf.Abs(z-ReedwaterAxis(x));
                    bool wet=bank<ReedwaterSpan(x)+3;
                    int ink=wet?noise>.53f?56:55:noise>.72f?54:noise>.46f?53:52;
                    terrain.Quad(ink,a,d,c,b);
                }
                SolRender("Reedwater watershed / traversable stone and heath "+z0,terrain,true);
            }
            float h=(SolvathDescentNorth-SolvathDescentSeam)*.5f;
            BuildWildlandsWestBoundary(SolvathDescentSeam,SolvathDescentNorth,true);
            SolSolid("East bank boundary behind the crest",new Vector3(SolvathDescentEast-1,5,SolvathDescentSeam+h),new Vector3(1,45,h*2));
            SolSolid("North boundary beyond the upper city wall",new Vector3(42,5,SolvathDescentNorth-1),new Vector3(276,45,1));
            SolSolid("South face of the eastern rock shelf",new Vector3(138,5,SolvathDescentSeam+.55f),new Vector3(84,45,1));
        }

        static Vector2[] ReedwaterPathPoints()
        {
            var q=new Vector2[SolvathDescentRoad.Length-1];
            for(int i=1;i<SolvathDescentRoad.Length;i++)
                q[i-1]=new Vector2(SolvathDescentRoad[i].x,SolvathDescentRoad[i].z);
            return SolvathDensifyPath(q,1.7f);
        }
        void BuildReedwaterPath()
        {
            var b=new SolvathMesh();
            var rng=new System.Random(99423);
            float R(float a,float c)=>(float)(a+(c-a)*rng.NextDouble());
            Vector2[] q=ReedwaterPathPoints();
            Vector3[] last=null;
            for(int i=0;i<q.Length;i++)
            {
                var dir=(q[Mathf.Min(i+1,q.Length-1)]-q[Mathf.Max(0,i-1)]).normalized;
                var cross=new Vector2(dir.y,-dir.x);
                bool bridge=OnReedwaterDeck(q[i].x,q[i].y);
                var row=new Vector3[9];
                for(int k=0;k<row.Length;k++)
                {
                    float side=(k-4)*1.00f+(k==0||k==8?.29f*Mathf.Sin(i*2.22f+k):0);
                    var u=q[i]+cross*side;
                    row[k]=new Vector3(u.x,SolHeight(u.x,u.y)+(bridge?.057f:.078f),u.y);
                }
                if(i>0)
                for(int k=0;k<8;k++)
                {
                    int rim=k==0||k==7?54:k<3||k>4?57:58;
                    if(bridge)rim=k%2==0?62:63;
                    else if((k*19+i*7)%21==0 && (k==1||k==6))rim=59;
                    b.Quad(rim,last[k],row[k],row[k+1],last[k+1]);
                }
                if(i>2&&i%2==0&&!bridge)
                {
                    Vector2 u=q[i]+cross*R(-3.30f,3.3f);
                    var p=new Vector3(u.x,SolHeight(u.x,u.y)+.089f,u.y);
                    SolFlagstone(b,p,R(.36f,1.04f),R(.27f,.64f),R(-28,22),i);
                }
                if(i%5==1&&!bridge&&i<q.Length-18)
                {
                    int sign=i%3==0?1:-1;
                    float offset=R(4.6f,5.8f)*sign;
                    Vector2 u=q[i]+cross*offset;
                    var p=new Vector3(u.x,SolHeight(u.x,u.y),u.y);
                    if(i%10==1&&u.y>459)SolLantern(b,p,true);
                    else SolAddSprite(p,R(.9f,1.6f),R(.56f,1.0f),i%2==0?18:7);
                }
                last=row;
            }
            SolTravelMarker(b,new Vector3(67.8f,SolHeight(67.8f,534.4f),534.4f),"Reedwater inscription",true);
            SolTravelMarker(b,new Vector3(125.75f,-1.55f,637.3f),"River Gate ledger",true);
            SolTrail(b,SolvathDensifyPath(ReedwaterShoreTrail,1.45f),2.6f);
            SolRender("Pilgrim descent / sun-bleached trail, broken flagstones and amber lamps",b);
        }

        void BuildReedwaterWater()
        {
            var river=new SolvathMesh();
            const int count=104;
            Vector3 Across(float x,float step)=>new(x,ReedwaterLevel,ReedwaterAxis(x)
                +(ReedwaterSpan(x)+2.4f)*step);
            for(int i=0;i<count;i++)
            {
                float left=-96+(SolvathDescentEast+96)*i/count,right=-96+(SolvathDescentEast+96)*(i+1)/count;
                for(int j=-2;j<2;j++)
                    river.Quad(j is -2 or 1?69:68,Across(left,j*.5f),Across(left,(j+1)*.5f),Across(right,(j+1)*.5f),Across(right,j*.5f));
            }
            RenderAeloriaPixelWater("Reedwater / slow-moving pixel reflections",river,PixelWaterKind.Reedwater);
            var fallMesh=new SolvathMesh();
            for(int layer=0;layer<7;layer++)
            {
                float x=45.1f+layer*.74f,w=.77f;
                fallMesh.Quad(layer%3==0?71:70,new Vector3(x,1.43f,546.18f),new Vector3(x+w,1.44f,546.20f),
                    new Vector3(x+w,ReedwaterLevel+.015f,549.92f+Mathf.Sin(layer)*.18f),new Vector3(x,ReedwaterLevel+.015f,549.92f+Mathf.Sin(layer)*.18f));
            }
            RenderAeloriaPixelWater("Reedwater waterfall / pale stepped water and quiet foam",fallMesh,PixelWaterKind.Falls);
            var splash=new SolvathMesh();
            splash.Disc(70,new Vector3(47.85f,ReedwaterLevel+.032f,549.57f),4.5f,1.28f,14);
            splash.Disc(71,new Vector3(47.35f,ReedwaterLevel+.038f,549.43f),3.95f,.87f,14);
            RenderAeloriaPixelWater("Reedwater waterfall / broken splash",splash,PixelWaterKind.Splash);
        }
    }
}
