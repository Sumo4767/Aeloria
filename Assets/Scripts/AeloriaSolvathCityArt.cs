using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        void BuildReedwaterArches()
        {
            var b=new SolvathMesh();
            float from=ReedwaterBridgeStart-.5f,to=ReedwaterBridgeEnd+.5f;
            float floor=ReedwaterDeck;
            float x=ReedwaterCrossingX;
            b.Box(62,new Vector3(x,floor-.35f,(from+to)*.5f),new Vector3(9.62f,.7f,to-from),Quaternion.identity);
            SolSolid("Lantern Arches / solid riding deck",new Vector3(x,floor-.19f,(from+to)*.5f),new Vector3(9.6f,.38f,to-from));

            // Three masonry spans, with actual empty space above the river.
            const int arches=3,n=18;
            float span=(to-from)/arches;
            for(int a=0;a<arches;a++)
            {
                float mid=from+span*(a+.5f),radius=span*.386f;
                float spring=floor-3.36f,top=floor-.47f,baseY=ReedwaterLevel-.7f;
                float leftEdge=mid-radius,rightEdge=mid+radius;
                float deckL=x-4.08f,deckR=x+4.08f;
                Vector3 At(float x0,float h,float z)=>new(x0,h,z);
                b.Box(60,At(x,(top+baseY)*.5f,(mid-span*.5f+leftEdge)*.5f),new Vector3(8.16f,top-baseY,leftEdge-(mid-span*.5f)),Quaternion.identity);
                b.Box(61,At(x,(top+baseY)*.5f,(rightEdge+mid+span*.5f)*.5f),new Vector3(8.16f,top-baseY,mid+span*.5f-rightEdge),Quaternion.identity);
                for(int k=0;k<n;k++)
                {
                    float theta0=Mathf.PI*(1-k/(float)n),theta1=Mathf.PI*(1-(k+1)/(float)n);
                    float z0=mid+radius*Mathf.Cos(theta0),z1=mid+radius*Mathf.Cos(theta1);
                    float y0=spring+2.45f*Mathf.Sin(theta0),y1=spring+2.45f*Mathf.Sin(theta1);
                    b.Quad(k%4==0?62:61,At(deckL,y0,z0),At(deckL,y1,z1),At(deckL,top,z1),At(deckL,top,z0));
                    b.Quad(k%4==1?63:62,At(deckR,y0,z0),At(deckR,top,z0),At(deckR,top,z1),At(deckR,y1,z1));
                    b.Quad(60,At(deckL,y0,z0),At(deckR,y0,z0),At(deckR,y1,z1),At(deckL,y1,z1));
                    if(k%2==0)
                    {
                        var brick=new Vector3(deckR+.07f,(y0+y1)*.5f+.19f,(z0+z1)*.5f);
                        b.Box(k%4==0?64:63,brick,new Vector3(.23f,.42f,.44f),Quaternion.Euler(-Mathf.Atan2(y1-y0,z1-z0)*Mathf.Rad2Deg,0,0));
                        brick.x=deckL-.07f;
                        b.Box(k%4==0?63:62,brick,new Vector3(.23f,.42f,.44f),Quaternion.Euler(-Mathf.Atan2(y1-y0,z1-z0)*Mathf.Rad2Deg,0,0));
                    }
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                float xx=x+side*4.69f;
                b.Box(61,new Vector3(xx,floor+.24f,(from+to)*.5f),new Vector3(.57f,.52f,to-from),Quaternion.identity);
                b.Box(64,new Vector3(xx,floor+.64f,(from+to)*.5f),new Vector3(.64f,.18f,to-from),Quaternion.identity);
                SolSolid("Low aqueduct parapet",new Vector3(xx,floor+.47f,(from+to)*.5f),new Vector3(.56f,.94f,to-from));
                for(int i=0;i<12;i++)
                {
                    var p=new Vector3(xx,floor,Mathf.Lerp(from+.5f,to-.5f,i/11f));
                    b.Box(i%2==0?62:63,p+Vector3.up*.46f,new Vector3(.76f,.92f,.51f),Quaternion.identity);
                    b.Box(64,p+Vector3.up*.99f,new Vector3(.82f,.17f,.58f),Quaternion.identity);
                    if(i==1||i==10)SolLanternOnFooting(b,p+Vector3.up*1.075f);
                }
            }
            // Foundation cutwaters and stone staining extend beneath the visible river.
            for(int i=0;i<4;i++)
            {
                float z=Mathf.Lerp(from,to,i/3f);
                b.Gem(60,61,new Vector3(x+4.25f,ReedwaterLevel+1.23f,z),new Vector3(1.68f,2.1f,.84f),-.15f);
                b.Gem(60,61,new Vector3(x-4.25f,ReedwaterLevel+1.23f,z),new Vector3(1.61f,2.03f,.83f),.15f);
            }
            SolRender("Lantern Arches / rideable masonry aqueduct with open spans",b);
        }

        void BuildReedwaterDressing()
        {
            var rng=new System.Random(711594);
            float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            for(int mile=0;mile<8;mile++)
            {
                var stone=new SolvathMesh();
                float start=465+mile*22.7f;
                for(int i=0;i<49;i++)
                {
                    float x=R(-44,175),z=start+R(0,22.7f);
                    float d=DescentRoadSample(x,z,out _);
                    if(d<6.35f||(x>94&&x<143&&z>595))continue;
                    if(x>41&&x<53&&z>544&&z<552)continue;
                    float h=SolvathDescentTerrain(x,z);
                    Vector3 p=new(x,h,z);
                    bool ford=Mathf.Abs(z-ReedwaterAxis(x))<ReedwaterSpan(x)+5;
                    if(h<ReedwaterLevel+.11f)
                    {
                        if(i%8==0) SolAddSprite(p+Vector3.up*.25f,R(.85f,1.6f),R(.43f,.91f),7);
                        continue;
                    }
                    if(i%3==0&&!ford)
                    {
                        float tall=R(5.1f,11.8f)*(d>28?1.22f:.82f);
                        int tree=(i+mile*3)%7<5?16+(i%2):i%3;
                        SolAddSprite(p,tall*R(.68f,.92f),tall,tree);
                        stone.Disc(52,p+Vector3.up*.036f,tall*.24f,tall*.102f,10);
                        if(d<23&&i%2==0)
                            SolSolid("Copper wood trunk",p+Vector3.up*1.18f,new Vector3(.42f,2.36f,.49f));
                    }
                    else
                    {
                        float r=ford?R(.76f,2.29f):R(.43f,1.52f);
                        if(i%2==0)UpperSolvathStrata(stone,p-Vector3.up*.21f,r,r*.30f,R(0,6.28f),i+3*mile);
                        SolAddSprite(p+new Vector3(R(-.45f,.45f),-.067f,R(-.45f,.45f)),r*R(1.62f,2.36f),r*R(.62f,1.33f),ford?7:i%4==0?9:18);
                    }
                }
                if(stone.vertices.Count>0)SolRender("Reedwater / copper woods, low moss and bank strata "+mile,stone);
            }

            var cliffs=new SolvathMesh();
            foreach(var q in new [] {
                new Vector3(31,16,475),new Vector3(22,17,484),new Vector3(33,14,491),
                new Vector3(17,19,511),new Vector3(23,21,520),new Vector3(32,15,525),
                new Vector3(41,15,541.4f),new Vector3(53.1f,13,541.9f),new Vector3(47.5f,7,543.6f),
                new Vector3(6,24,537),new Vector3(-16,30,533),new Vector3(-27,36,577),
                new Vector3(-42,36,579),new Vector3(18,23,583),new Vector3(33,24,589),
                new Vector3(143,22,526),new Vector3(151,25,541),new Vector3(160,32,545),
                new Vector3(157,21,564),new Vector3(69,18,589),new Vector3(72,23,596),
                new Vector3(160,24,601),new Vector3(170,32,610),new Vector3(-13,43,629),
                new Vector3(-42,48,652),new Vector3(8,29,640),new Vector3(52,29,624),
                new Vector3(52,38,661),new Vector3(173,35,646)
            })
            {
                float baseY=SolvathDescentTerrain(q.x,q.z);
                bool waterfall=q.x>=41&&q.x<=54&&q.z>540&&q.z<545;
                float width=waterfall?(q.x==47.5f?4.35f:3.41f):R(5.4f,10.6f);
                float r=waterfall?R(.67f,1.06f):R(.79f,1.64f);
                DrawReedwaterCliff(cliffs,new Vector3(q.x,baseY-1.3f,q.z),width,q.y,r,rng,waterfall);
                if(!waterfall)
                {
                    var edge=new Vector3(q.x+width*.49f,baseY,q.z-width*.35f);
                    SolAddSprite(edge,R(4.4f,7.7f),R(6.9f,10.2f),16+rng.Next(2));
                }
            }
            SolRender("Reedwater valley / layered rock shoulders and the Lamplighter Falls",cliffs);
        }

        static void DrawReedwaterCliff(SolvathMesh mesh,Vector3 foot,float width,float height,float depth,System.Random rng,bool small)
        {
            const int sides=10;
            float turn=(float)rng.NextDouble()*6.28f;
            float Drift(float m)=>(float)(rng.NextDouble()-.5)*m;
            var profile=new Vector3[5,sides];
            float cap=height*.95f;
            for(int level=0;level<5;level++)
            {
                for(int i=0;i<sides;i++)
                {
                    float ang=turn+i*(Mathf.PI*2/sides);
                    float r=1+Drift(level<3?.24f:.41f);
                    float t=level*.25f;
                    float span=Mathf.Lerp(1,.62f,t);
                    profile[level,i]=foot+new Vector3(Mathf.Cos(ang)*width*r*span+(t*t*width*.21f),
                        cap*t+Drift(.1f+.31f*t),Mathf.Sin(ang)*width*depth*r*span-.17f*width*t);
                }
            }
            for(int i=0;i<sides;i++)
            {
                int next=(i+1)%sides;
                for(int level=0;level<4;level++)
                {
                    int pigment=60+(level+i%3)%4;
                    if((i+level*2)%7==1)pigment=55;
                    mesh.Quad(pigment,profile[level,i],profile[level,next],profile[level+1,next],profile[level+1,i]);
                    if(level>0&&i%2==0&&!small)
                    {
                        Vector3 a=profile[level,i],b=profile[level,next];
                        Vector3 f=Vector3.Lerp(a,b,.38f),outward=(f-foot);outward.y=0;
                        f+=outward.normalized*.28f;
                        mesh.Face(54,a+outward.normalized*.29f,b+outward.normalized*.27f,f+Vector3.up*(.28f+height*.044f));
                    }
                }
                mesh.Face(i%2==0?54:63,profile[4,i],profile[4,next],foot+new Vector3(width*.22f,cap*1.10f,-width*.09f));
            }
        }

        void BuildSolvathRiverGate()
        {
            var front=new SolvathMesh();
            var skyline=new SolvathMesh();
            var rng=new System.Random(55304);
            float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            float x=SolvathRiverGate.x,z=SolvathRiverGate.z,y=SolvathRiverGate.y;
            var centre=new Vector3(x,y,z);
            // Designed to be walked and ridden through, then stop at the lower court's shut gate.
            CityPointedVault(front,centre,7.14f,7.15f,14.05f,1.85f,7f,15.65f);
            for(int side=-1;side<=1;side+=2)
            {
                var p=centre+new Vector3(side*11.65f,0,-.45f);
                CityTower(front,p,7.45f,7.22f,24.3f,side>0?10.4f:8.2f,side*4f,10+side,63);
                SolSolid("River Gate watchtower",p+Vector3.up*5.1f,new Vector3(7.0f,10.2f,7.1f));
                var buttress=p+new Vector3(side*1.12f,0,-4.19f);
                front.Box(62,buttress+Vector3.up*2.95f,new Vector3(2.85f,5.9f,2.34f),Quaternion.identity);
                front.Box(64,buttress+Vector3.up*6.02f,new Vector3(3.0f,.35f,2.45f),Quaternion.identity);
                SolAddSprite(p+new Vector3(side*.51f,8.22f,-3.63f),2.15f,4.48f,13,false);
                var lantern=centre+new Vector3(side*6.23f,0,-4.2f);
                lantern.y=SolHeight(lantern.x,lantern.z);
                SolLanternOnFooting(front,lantern);
                CityRetainingWall(front,new Vector3(x+side*37, y-.24f,z+.6f),42.0f,9.14f,3.0f,side<0?16:29);
                SolSolid("River Gate outer curtain wall",new Vector3(x+side*38,y+4.2f,z+.55f),new Vector3(46.5f,9.0f,2.97f));
                SolSolid("River Gate masonry beside the arch",new Vector3(x+side*8.85f,y+4.25f,z),new Vector3(3.5f,8.5f,7.0f));
                CityRetainingWall(front,new Vector3(x+side*15.08f,y,634.6f),21.5f,5.6f,1.85f,13*side,90);
                SolSolid("River Gate lower court side wall",new Vector3(x+side*15.08f,y+2.71f,634.6f),new Vector3(1.85f,5.42f,21.3f));
                for(int i=0;i<3;i++)
                {
                    var butt=centre+new Vector3(side*(20.1f+i*8.41f),0,.16f);
                    CityTower(front,butt,4.82f,5.65f,13.3f+i*1.58f,i%2==0?2.7f:.25f,0,side*4+i,62);
                }
            }
            // Stone court paving, a quiet dry fountain and an intentionally closed inner entrance.
            for(int a=0;a<14;a++)
            for(int c=0;c<13;c++)
            {
                var tile=new Vector3(105.2f+a*1.91f+c%2*.168f,y+.045f,621.92f+c*1.91f);
                if(Mathf.Abs(tile.x-x)>13.1f)continue;
                SolFlagstone(front,tile,R(1.74f,1.88f),R(1.62f,1.84f),R(-1.5f,1.5f),a+c*14);
            }
            var waterhouse=new Vector3(x-8.33f,y,637.45f);
            front.Tube(61,63,waterhouse,waterhouse+Vector3.up*.39f,2.03f,2.07f,10);
            front.Tube(62,65,waterhouse+Vector3.up*.39f,waterhouse+Vector3.up*.64f,2.06f,2.19f,10);
            front.Disc(69,waterhouse+Vector3.up*.649f,1.73f,1.66f,12);
            front.Tube(61,64,waterhouse+Vector3.up*.64f,waterhouse+Vector3.up*2.01f,.28f,.13f,7);
            front.Gem(64,67,waterhouse+Vector3.up*1.73f,new Vector3(.38f,.41f,.40f),0);
            SolSolid("River Gate fountain rim",waterhouse+Vector3.up*.27f,new Vector3(3.10f,.53f,3.1f));
            var shut=new Vector3(x,y,647.40f);
            CityPointedVault(front,shut,4.67f,4.81f,9.12f,1.37f,2.88f,9.9f);
            front.Box(76,shut+Vector3.up*3.15f,new Vector3(10.1f,6.3f,.57f),Quaternion.identity);
            for(int i=0;i<14;i++)
            {
                var beam=shut+new Vector3((i-6.5f)*.657f,3.5f,-.32f);
                front.Box(i%2==0?77:78,beam,new Vector3(.13f,7.0f,.13f),Quaternion.identity);
                front.Gem(67,74,beam+Vector3.up*3.61f,new Vector3(.11f,.21f,.13f),.11f);
            }
            front.Box(GothicPittedIron,shut+new Vector3(0,2.48f,-.41f),new Vector3(10.10f,.255f,.18f),Quaternion.identity);
            front.Box(67,shut+new Vector3(0,4.42f,-.41f),new Vector3(10.10f,.225f,.18f),Quaternion.identity);
            for(int side=-1;side<=1;side+=2)
                CityRetainingWall(front,shut+new Vector3(side*10.27f,0,0),10.58f,7.9f,2.63f,side+7);
            SolSolid("Closed inner city entrance",shut+Vector3.up*3.8f,new Vector3(30.5f,7.6f,2.65f));
            CityRetainingWall(front,new Vector3(27.6f,y-.55f,647.1f),149.8f,7.2f,4.23f,12);
            CityRetainingWall(front,new Vector3(160.6f,y-.55f,647.1f),55.3f,8.2f,4.23f,16);
            SolSolid("City wall holding the west basin",new Vector3(4f,y+3.9f,647.1f),new Vector3(200,8.7f,4.22f));
            SolSolid("City wall holding the east basin",new Vector3(162f,y+3.9f,647.1f),new Vector3(56,8.7f,4.22f));
            var gothicPaint=new Dictionary<int,Material>();
            RenderGothicCastle("Solvath River Gate / weathered slate, watchtowers, walkable court and sealed inner door",front,gothicPaint);
            BuildSolvathCitySilhouette(skyline,rng);
            RenderGothicCastle("Solvath above the river / slate roofs, tiered citadel and crown spire",skyline,gothicPaint);
        }

        static void CityPointedVault(SolvathMesh b,Vector3 centre,float half,float spring,float apex,float rim,float depth,float top)
        {
            const int rows=18;
            float radius=half+rim;
            Vector3 At(float x,float y,float z)=>centre+new Vector3(x,y,z);
            for(int k=0;k<rows;k++)
            {
                float t0=k/(float)rows,t1=(k+1f)/rows;
                float x0=Mathf.Lerp(-half,half,t0),x1=Mathf.Lerp(-half,half,t1);
                float H(float x)=>spring+(apex-spring)*Mathf.Pow(1-Mathf.Abs(x/half),.63f);
                float y0=H(x0),y1=H(x1);
                float a=-depth*.5f,bk=depth*.5f;
                // Front and back spandrels, segmented slate voussoirs and a dark traversable vault.
                b.Quad(k%4==0?64:63,At(x0,y0,a),At(x1,y1,a),At(x1,top,a),At(x0,top,a));
                b.Quad(62,At(x0,y0,bk),At(x0,top,bk),At(x1,top,bk),At(x1,y1,bk));
                b.Quad(GothicVaultInk,At(x0,y0,a),At(x0,y0,bk),At(x1,y1,bk),At(x1,y1,a));
                b.Quad(k%3==0?65:GothicRibStone,At(x0,y0,a-.175f),At(x1,y1,a-.175f),At(x1,y1+.59f,a-.175f),At(x0,y0+.59f,a-.175f));
                if(k%2==0)b.Quad(66,At(x0,y0+.70f,a-.225f),At(x1,y1+.67f,a-.225f),At(x1,y1+.86f,a-.225f),At(x0,y0+.87f,a-.225f));
            }
            for(int s=-1;s<=1;s+=2)
            {
                b.Box(62,At(s*(half+rim*.5f),top*.5f,0),new Vector3(rim,top,depth),Quaternion.identity);
                for(int i=0;i<11;i++)
                {
                    float h=(i+.5f)*spring/11;
                    b.Box(i%3==0?65:64,At(s*(half+.11f),h,-depth*.5f-.15f),new Vector3(.47f,spring/11-.055f,.36f),Quaternion.identity);
                }
                b.Box(63,At(s*(half-.004f),spring-.18f,-depth*.5f),new Vector3(.84f,.39f,.55f),Quaternion.identity);
            }
            b.Box(65,At(0,top,.045f),new Vector3(radius*2.03f,.42f,depth*1.015f),Quaternion.identity);
            // A carved diamond under the tracery.
            b.Gem(67,74,At(0,apex+.94f,-depth*.53f),new Vector3(.59f,.64f,.17f),0);
        }

        static void CityRetainingWall(SolvathMesh b,Vector3 p,float width,float height,float depth,int seed,float yaw=0)
        {
            var r=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>p+r*new Vector3(x,y,z);
            b.Box(62,At(0,height*.5f,0),new Vector3(width,height,depth),r);
            b.Box(64,At(0,height*.19f,0),new Vector3(width+.11f,.33f,depth+.24f),r);
            b.Box(63,At(0,height*.70f,0),new Vector3(width+.19f,.22f,depth+.31f),r);
            b.Box(65,At(0,height+.11f,0),new Vector3(width+.18f,.24f,depth+.29f),r);
            int count=Mathf.Max(3,Mathf.RoundToInt(width/2.4f));
            for(int i=0;i<count;i++)
            {
                float x=Mathf.Lerp(-width*.48f,width*.48f,(i+.5f)/count);
                b.Box((i+seed)%3==0?64:63,At(x,height+.56f,-depth*.27f),new Vector3(1.11f,1.0f,depth*.54f),r);
                if(i%3==1)b.Box(61,At(x,height*.31f,-depth*.5f),new Vector3(.82f,height*.64f,.44f),r);
            }
        }

        static void CityTower(SolvathMesh b,Vector3 p,float wide,float deep,float high,float spire,float yaw,int seed,int main)
        {
            var r=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>p+r*new Vector3(x,y,z);
            b.Box(main,At(0,high/2,0),new Vector3(wide,high,deep),r);
            b.Box(62,At(0,high*.085f,0),new Vector3(wide*1.10f,high*.17f,deep*1.11f),r);
            b.Box(64,At(0,high*.79f,0),new Vector3(wide*1.06f,.355f,deep*1.07f),r);
            b.Box(65,At(0,high-.295f,0),new Vector3(wide*1.10f,.43f,deep*1.1f),r);
            for(int side=-1;side<=1;side+=2)
            {
                var butt=At(side*wide*.474f,high*.425f,-deep*.488f);
                b.Box(main==64?63:64,butt,new Vector3(wide*.126f,high*.85f,wide*.151f),r);
                b.Box(62,At(side*wide*.43f,high*.52f,deep*.45f),new Vector3(wide*.148f,high*.75f,deep*.15f),r);
                b.Box(63,At(side*wide*.45f,high+.5f,-deep*.39f),new Vector3(.79f,1.08f,deep*.22f),r);
            }
            int stories=Mathf.Max(2,Mathf.RoundToInt(high/5.4f));
            for(int floor=1;floor<stories;floor++)
            {
                float h=Mathf.Lerp(high*.21f,high*.83f,floor/(float)stories);
                int columns=wide>7.1f?3:2;
                for(int i=0;i<columns;i++)
                {
                    float offset=(i-(columns-1)*.5f)*wide*.25f;
                    float window=Mathf.Min(1.37f,high*.084f);
                    CityLancet(b,p,r,offset,h,deep,window,(i+floor+seed)%6==1,p.z<661||high>30);
                    if(i==0)b.Box(75,At(wide*.503f,h,.08f),new Vector3(.11f,window*1.31f,window*.64f),r);
                }
            }
            if(spire>.75f)
            {
                var roof=At(0,high+.15f,0);
                float half=wide*.53f,dep=deep*.54f;
                var four=new[]{At(-half,high,-dep),At(half,high,-dep),At(half,high,dep),At(-half,high,dep)};
                for(int i=0;i<4;i++)b.Face(i%2==0?72:73,four[i],four[(i+1)%4],roof+Vector3.up*spire);
                for(int i=0;i<4;i++)
                    b.Tube(67,64,four[i],roof+Vector3.up*spire,.054f,.028f,4);
                b.Tube(67,74,roof+Vector3.up*(spire-.21f),roof+Vector3.up*(spire+Mathf.Min(2.89f,high*.105f)),.127f,.021f,5);
            }
        }


        const int GothicVaultInk=79,GothicRibStone=80,GothicWindowFrame=81,
            GothicWindowRecess=82,GothicLeadPane=83,GothicPittedIron=84,GothicShortGlass=85;

        // Keep the valley's worldwide paint untouched. These materials and batches
        // only belong to the two River Gate/citadel objects.
        void RenderGothicCastle(string label,SolvathMesh batch,Dictionary<int,Material> library)
        {
            var go=SolObject(label);
            var mesh=new Mesh {
                name=label,indexFormat=batch.vertices.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(batch.vertices);
            mesh.subMeshCount=batch.faces.Count;
            var materials=new Material[batch.faces.Count];
            int index=0;
            foreach(var pair in batch.faces)
            {
                mesh.SetTriangles(pair.Value,index,false);
                if(!library.TryGetValue(pair.Key,out var material))
                    library[pair.Key]=material=GothicCastlePaint(pair.Key);
                materials[index++]=material;
            }
            mesh.RecalculateBounds();mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=materials;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            solvathResources.Add(mesh);
        }

        Material GothicCastlePaint(int swatch)
        {
            // Swatches 4/69 are the actual lantern foot and existing fountain water.
            if(swatch==4||swatch==69)return SolPigment(swatch);
            var shader=Resources.Load<Shader>("AeloriaSolvathGothicMasonry");
            if(!shader||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Universal Render Pipeline/Lit");
            (int rgb,float mode)=swatch switch {
                42=>(0x3E414C,7),43=>(0x484B57,7),44=>(0x515661,7),45=>(0x5A5B67,7),46=>(0x64626B,7),47=>(0x474952,7),
                60=>(0x3C4553,0),61=>(0x444E5C,0),62=>(0x535D68,0),63=>(0x646875,0),
                64=>(0x69717C,1),65=>(0x78808A,1),66=>(0x55606D,1),67=>(0x766955,8),
                72=>(0x343D4C,3),73=>(0x424D5B,3),74=>(0xD99155,6),75=>(0x28313F,5),
                76=>(0x383440,4),77=>(0x4D4A55,4),78=>(0x686354,8),
                GothicVaultInk=>(0x394353,2),GothicRibStone=>(0x657180,1),GothicWindowFrame=>(0x707987,1),
                GothicWindowRecess=>(0x313C49,5),GothicLeadPane=>(0x352C34,4),
                GothicPittedIron=>(0x454855,4),GothicShortGlass=>(0xB57850,6),_=>(0x515B69,0)
            };
            var mat=new Material(shader){name="Solvath River Gate / gothic stone "+swatch};
            Color tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",tint);
            if(mat.HasProperty("_StoneMode"))
            {
                mat.SetFloat("_StoneMode",mode);
                var p=SolvathRiverGate;
                mat.SetVector("_GateOrigin",new Vector4(p.x,p.y,p.z,0));
            }
            if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
            solvathResources.Add(mat);
            return mat;
        }

        static void CityLancet(SolvathMesh b,Vector3 pivot,Quaternion facing,float offset,float h,float depth,float width,bool warm,bool detailed)
        {
            Vector3 At(float x,float y,float z)=>pivot+facing*new Vector3(offset+x,h+y,-depth*.5f-z);
            // Three planes: open dark well on the wall, sloped reveal, dressed outer archivolt.
            // The maximal projections stay within the previous window boxes.
            var shape=new [] {
                new Vector2(-.52f,-.87f),new Vector2(.52f,-.87f),new Vector2(.52f,.46f),
                new Vector2(.40f,.79f),new Vector2(.20f,1.03f),new Vector2(0,1.23f),
                new Vector2(-.20f,1.03f),new Vector2(-.40f,.79f),new Vector2(-.52f,.46f)
            };
            Vector3 Outer(Vector2 q)=>At(q.x*width,q.y*width,.048f);
            Vector3 Lip(Vector2 q)=>At(q.x*width*.79f,(q.y*.88f+.005f)*width,.117f);
            Vector3 Well(Vector2 q)=>At(q.x*width*.70f,(q.y*.813f+.01f)*width,.024f);
            var fill=At(0,0,.024f);
            for(int k=0;k<shape.Length;k++)
            {
                Vector2 a=shape[k],c=shape[(k+1)%shape.Length];
                b.Quad(k==0||k==2||k==7?64:GothicWindowFrame,Outer(a),Outer(c),Lip(c),Lip(a));
                b.Quad(k>=3&&k<=6?GothicWindowRecess:75,Lip(a),Lip(c),Well(c),Well(a));
                b.Face(warm?(k==0||k==7?GothicShortGlass:74):75,fill,Well(a),Well(c));
            }
            if(detailed&&warm)
            {
                // Narrow leading and a small iron crosspiece break up the amber glass.
                b.Tube(GothicLeadPane,GothicLeadPane,At(0,-.66f*width,.037f),At(0,.98f*width,.037f),width*.023f,width*.018f,4);
                b.Tube(GothicLeadPane,GothicLeadPane,At(-.355f*width,.26f*width,.038f),At(.355f*width,.26f*width,.038f),width*.014f,width*.014f,4);
            }
            if(detailed)
            {
                b.Quad(GothicRibStone,At(-.56f*width,-.93f*width,.073f),At(.56f*width,-.93f*width,.073f),
                    At(.56f*width,-.85f*width,.108f),At(-.56f*width,-.85f*width,.108f));
            }
        }

        void BuildSolvathCitySilhouette(SolvathMesh city,System.Random rng)
        {
            float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            // City terraces are a real skyline beyond a closed gate: no fake roof collisions or card crops.
            foreach(var t in new[]{
                new Vector3(42,4,660),new Vector3(60,8,669),new Vector3(82,13,676),
                new Vector3(101,11,671),new Vector3(118,12,678),new Vector3(145,8,677),
                new Vector3(165,13,672),new Vector3(184,9,680),new Vector3(199,8,686)})
            {
                city.Box(61,t+Vector3.up*1.10f,new Vector3(29.6f,18.2f,22.3f),Quaternion.identity);
                CityRetainingWall(city,t+new Vector3(0,3.9f,-10.5f),26.6f,6.6f,2.67f,rng.Next(19));
                for(int i=0;i<3;i++)
                {
                    var pos=t+new Vector3((i-1)*R(7.5f,10.0f),8.3f,R(-2.5f,6.0f));
                    CityTower(city,pos,R(5.8f,10.0f),R(5.1f,9.2f),R(9.8f,26.2f),R(2.7f,12.3f),R(-12,12),rng.Next(25),i%2==0?62:63);
                }
            }

            var citadel=new Vector3(137,9.5f,657);
            // Tall central needle, flanking lantern towers and tiered flying buttresses.
            city.Box(61,citadel+Vector3.up*4.15f,new Vector3(22.7f,12.5f,20.6f),Quaternion.identity);
            CityTower(city,citadel+Vector3.up*7.9f,16.12f,14.73f,35.25f,2.1f,3,45,64);
            CityTower(city,citadel+Vector3.up*38.7f,9.22f,8.90f,22.02f,18.76f,3,46,65);
            city.Tube(67,74,citadel+Vector3.up*75.7f,citadel+Vector3.up*85.4f,.15f,.024f,6);
            for(int side=-1;side<=1;side+=2)
            {
                CityTower(city,citadel+new Vector3(side*11.2f,4.65f,-2.07f),6.77f,7.61f,27.94f,11.2f,side*6,side,63);
                CityTower(city,citadel+new Vector3(side*20.56f,-.73f,2.09f),6.12f,7.71f,23.23f,7.06f,side*5,side*5,62);
                for(int i=0;i<3;i++)
                {
                    var a=citadel+new Vector3(side*(9.2f+i*3.82f),6.55f+i*1.0f,-8.12f);
                    city.Tube(62,64,a,a+new Vector3(-side*3.99f,10.85f,2.29f),.48f,.36f,5);
                    city.Tube(64,65,a+Vector3.up*.72f,a+new Vector3(-side*4.12f,11.31f,2.29f),.28f,.26f,5);
                }
            }
        }
    }
}
