using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float AshwatchBridgeStart=93.2f,AshwatchBridgeEnd=115.6f,AshwatchShelfEnd=163f;
        static readonly Rect AshwatchShelfBounds=Rect.MinMaxRect(AshwatchBridgeStart,402,AshwatchShelfEnd,450);
        static readonly Vector2[] AshwatchShelfRoute={
            new(43,438),new(49,434),new(58,430),new(70,425),new(82,421.7f),new(93.2f,421),
            new(106,421),new(116,421),new(124,422),new(131,426),new(139,428),new(149,432),new(156,434)
        };
        static readonly Vector2 AshwatchRelic=new(152.5f,435.2f);
        Transform ashwatchShelfRoot;

        static float AshwatchAxis(float x)
        {
            float t=Mathf.InverseLerp(AshwatchBridgeEnd,AshwatchShelfEnd,x);
            return 421f+12.35f*t+1.35f*Mathf.Sin(t*Mathf.PI);
        }
        static float AshwatchHalfSpan(float x)
        {
            if(x<=AshwatchBridgeEnd)return 2.28f;
            float open=Mathf.SmoothStep(0,1,Mathf.InverseLerp(AshwatchBridgeEnd,133f,x));
            float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(150f,AshwatchShelfEnd,x));
            return Mathf.Lerp(2.28f+(18.3f+.65f*Mathf.Sin(x*.30f))*open,.34f,rim);
        }
        static bool InAshwatchShelfXZ(float x,float z)=>
            x>=AshwatchBridgeStart&&x<=AshwatchShelfEnd&&Mathf.Abs(z-AshwatchAxis(x))<=AshwatchHalfSpan(x);

        // The original 4m terrain quads split along the southwest-to-northeast
        // diagonal. Sample that existing collider exactly at the approaching seam.
        static float AshwatchOldGround(float x,float z)
        {
            float ix=Mathf.Floor(x*.25f)*4, iz=Mathf.Floor((z-SolvathSouth)*.25f)*4+SolvathSouth;
            float u=(x-ix)*.25f,v=(z-iz)*.25f;
            float H(float a,float b)=>SolvathWildlandsSurface(a,b,SolvathJourneyHeight(a,b));
            float av=H(ix,iz),cv=H(ix+4,iz+4);
            return v>=u?av*(1-v)+H(ix,iz+4)*(v-u)+cv*u:av*(1-u)+H(ix+4,iz)*(u-v)+cv*v;
        }
        static float AshwatchShelfFloor(float x,float z)
        {
            float old=AshwatchOldGround(AshwatchBridgeStart,421f);
            if(x<=96f)return AshwatchOldGround(x,z)+.064f;
            float bridgeT=Mathf.InverseLerp(96f,AshwatchBridgeEnd,x);
            float deck=Mathf.Lerp(AshwatchOldGround(96,421)+.064f,old+1.38f,bridgeT);
            if(x<AshwatchBridgeEnd)
            {
                // Keep the cross-fall at the terrain seam instead of twisting one
                // corner into a step; level out over the next two stone courses.
                float local=AshwatchOldGround(96f,z)-AshwatchOldGround(96f,421f);
                return deck+local*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(96f,100f,x)));
            }
            float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(117,160,x));
            float shelf=Mathf.SmoothStep(0,1,Mathf.InverseLerp(116,125,x));
            float cross=(z-AshwatchAxis(x))/Mathf.Max(1,AshwatchHalfSpan(x));
            return old+1.38f+3.35f*up+shelf*(.54f*cross*cross+.14f*Mathf.Sin(x*.63f+z*.26f));
        }

        Vector3 AshwatchAt(float x,float z,float offset=0)=>new(x,AshwatchShelfFloor(x,z)+offset,z);

        void BuildAshwatchShelf()
        {
            if(ashwatchShelfRoot)return;
            ashwatchShelfRoot=SolObject("Ashwatch Shelf / new eastern sky-land").transform;
            var top=new SolvathMesh();
            var skin=new SolvathMesh();
            // Explicit station at x=96 certifies the join with the final old terrain tile.
            const int n=10, lanes=10;
            Vector3 At(float x,float v)=>AshwatchAt(x,AshwatchAxis(x)+AshwatchHalfSpan(x)*v);
            float[] stations=new float[38];
            stations[0]=AshwatchBridgeStart;stations[1]=96f;
            for(int i=2;i<=n;i++)stations[i]=Mathf.Lerp(96f,AshwatchBridgeEnd,(i-1)/(float)(n-1));
            for(int i=n+1;i<stations.Length;i++)stations[i]=Mathf.Lerp(AshwatchBridgeEnd,AshwatchShelfEnd,(i-n)/(float)(stations.Length-1-n));
            for(int i=1;i<stations.Length;i++)
            {
                float a=stations[i-1],b=stations[i];
                bool bridge=b<=AshwatchBridgeEnd;
                for(int j=0;j<lanes;j++)
                {
                    float u=j/(float)lanes*2-1,v=(j+1)/(float)lanes*2-1;
                    int shade=bridge?(i%4==0?33:((i*11+j*7)%5==0?43:37)):
                        Mathf.PerlinNoise(a*.124f,j*.48f)>.54f?52:56;
                    top.Quad(shade,At(a,u),At(a,v),At(b,v),At(b,u));
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var ledgeA=At(a,side);var ledgeB=At(b,side);
                    if(bridge)
                    {
                        skin.Quad(31,ledgeA,ledgeB,ledgeB-Vector3.up*.62f,ledgeA-Vector3.up*.62f);
                        if(i%2==0)skin.Box(32,ledgeA+Vector3.up*.22f,new Vector3(.62f,.51f,.28f),Quaternion.identity);
                        continue;
                    }
                    float Down(float x)=>7.2f+8.9f*Mathf.PerlinNoise(x*.23f,side*.54f+4);
                    Vector3 Stratum(Vector3 p,float z,float depth)=>p+new Vector3(0,-depth,z*side);
                    var shoulderA=Stratum(ledgeA,.83f,2.2f);
                    var shoulderB=Stratum(ledgeB,.83f,2.2f);
                    var midA=Stratum(ledgeA,-1.4f,Down(a)*.47f);
                    var midB=Stratum(ledgeB,-1.4f,Down(b)*.47f);
                    var rootA=Stratum(ledgeA,-AshwatchHalfSpan(a)*.75f,Down(a));
                    var rootB=Stratum(ledgeB,-AshwatchHalfSpan(b)*.75f,Down(b));
                    skin.Quad(i%3==0?32:53,ledgeA,ledgeB,shoulderB,shoulderA);
                    skin.Quad(i%4==0?31:60,shoulderA,shoulderB,midB,midA);
                    skin.Quad(i%2==0?30:61,midA,midB,rootB,rootA);
                }
            }
            // Cropped stone caps are visual only, leaving every open rim free of invisible walls.
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 edgeA=At(AshwatchShelfEnd,0),edgeB=At(AshwatchShelfEnd,side);
                skin.Quad(60,edgeA,edgeB,edgeB-Vector3.up*7.2f,edgeA-Vector3.up*7.2f);
                for(int i=0;i<3;i++)
                {
                    float xa=96f+i*6.55f,xb=xa+6.55f;
                    Vector3 A(float f)=>AshwatchAt(Mathf.Lerp(xa,xb,f),421+side*2.08f,
                        -.64f-3.4f*Mathf.Sin(f*Mathf.PI));
                    var last=A(0);
                    for(int j=1;j<=7;j++)
                    {
                        var next=A(j/7f);skin.Tube(j%2==0?33:31,32,last,next,.36f,.36f,5);last=next;
                    }
                }
            }
            SolRender("Ashwatch / contiguous bridge deck and walkable shelf",top,true).SetParent(ashwatchShelfRoot,true);
            SolRender("Ashwatch / hanging basalt strata and Gothic bridge ribs",skin).SetParent(ashwatchShelfRoot,true);
            PaintAshwatchTrail();
            BuildAshwatchLandedRuins();
        }

        void PaintAshwatchTrail()
        {
            var glyphs=new SolvathMesh();
            var route=SolvathDensifyPath(AshwatchShelfRoute,1.16f);
            Vector3 L(Vector2 p)=>new(p.x,p.x>=AshwatchBridgeStart?AshwatchShelfFloor(p.x,p.y)+.038f:AshwatchOldGround(p.x,p.y)+.043f,p.y);
            for(int i=1;i<route.Length;i++)
            {
                var a=route[i-1];var b=route[i];
                if(a.x>=AshwatchBridgeStart&&b.x<=AshwatchBridgeEnd)continue;
                var heading=(b-a).normalized;var cross=new Vector2(heading.y,-heading.x);
                float width=1.12f+.19f*Mathf.Sin(i*.71f);
                var inner=L(a+cross*width);var outer=L(a-cross*width);
                var next=L(b+cross*width);var nextOuter=L(b-cross*width);
                glyphs.Quad(i%7==0?65:64,outer,inner,next,nextOuter);
                if(i%6==0&&a.x is >67 and <89)
                {
                    Vector3 foot=L(a+cross*(1.5f+width*.22f));
                    glyphs.Box(59,foot+Vector3.up*.48f,new Vector3(.32f,.91f,.40f),Quaternion.Euler(0,i*14,12));
                    glyphs.Gem(26,24,foot+Vector3.up*.98f,new Vector3(.16f,.156f,.168f),0);
                }
            }
            SolRender("Ashwatch / split slate path and cairn blazes",glyphs).SetParent(ashwatchShelfRoot,true);
        }

        void BuildAshwatchLandedRuins()
        {
            var b=new SolvathMesh();
            // Tower footprint sits away from the through path; a real, open pointed
            // threshold and a largely preserved exterior silhouette, not a matte.
            float cx=137.2f,cz=416.5f,cy=AshwatchShelfFloor(cx,cz);
            Vector3 T(float a,float h,float d)=>new(cx+a,cy+h,cz+d);
            void Stone(string name,int pigment,Vector3 at,Vector3 size,bool solid=true)
            {
                b.Box(pigment,at,size,Quaternion.identity);
                if(solid)
                {
                    var collider=EchoArtPivot(ashwatchShelfRoot,name,at);
                    collider.gameObject.AddComponent<BoxCollider>().size=size;
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                Stone("Ashwatch tower side",58,T(side*3.42f,3.15f,0),new Vector3(1.1f,7.2f,6.15f));
                Stone("Ashwatch tower front jamb",31,T(side*2.63f,2.01f,2.85f),new Vector3(1.46f,4.24f,1.05f));
                Stone("Ashwatch foundation ribs",32,T(side*3.73f,.27f,.08f),new Vector3(.81f,.86f,6.71f));
                Stone("Ashwatch buttress",53,T(side*3.88f,1.93f,-1.32f),new Vector3(.95f,4.03f,1.45f));
                var a=T(side*1.95f,2.52f,3.07f);var c=T(side*1.37f,4.40f,3.07f);
                var d=T(0,5.83f,3.07f);
                b.Tube(33,34,a,c,.39f,.43f,6);b.Tube(32,34,c,d,.43f,.31f,6);
                b.Tube(32,34,a-Vector3.forward*.78f,c-Vector3.forward*.78f,.42f,.43f,6);
                b.Tube(31,32,c-Vector3.forward*.78f,d-Vector3.forward*.78f,.42f,.36f,6);
                b.Tube(31,34,T(side*3.45f,6.8f,-.42f),T(side*3.12f,9.85f,-.41f),.54f,.074f,6);
                for(int i=0;i<5;i++)
                    Stone("Ashwatch ruined crenel",i%2==0?31:32,T(side*3.46f,7.13f+(i%3)*.21f,-2.72f+i*1.26f),
                        new Vector3(1.1f,.72f,1.01f),false);
            }
            Stone("Ashwatch closed old bricked window",58,T(0,2.85f,-2.61f),new Vector3(6.15f,6.35f,.74f));
            b.Tube(63,74,T(0,5.67f,-2.0f),T(0,8.46f,-2.0f),.14f,.064f,5);
            b.Gem(25,26,T(0,8.28f,-2.0f),new Vector3(.17f,.54f,.18f),.64f);
            for(int j=0;j<16;j++)
            {
                float x=121+j*2.48f;
                float sign=j%2==0?-1:1,z=AshwatchAxis(x)+sign*AshwatchHalfSpan(x)*.76f;
                if(x is >134 and <143&&sign<0)continue;
                var p=AshwatchAt(x,z,.038f);
                b.Gem(60,31,p,new Vector3(.88f+(j%4)*.16f,.53f+(j%5)*.14f,.48f+(j%3)*.24f),j*.67f);
                if(j%3==0)for(int k=0;k<5;k++)
                {
                    var q=p+new Vector3((k-2)*.15f,.02f,sign*.29f);
                    b.Tube(38,49,q,q+new Vector3(.05f,.23f+k*.032f,.05f),.035f,.015f,4);
                }
            }
            var relic=AshwatchAt(AshwatchRelic.x,AshwatchRelic.y);
            Stone("Border Watch reliquary pedestal",30,relic+Vector3.up*.51f,new Vector3(.94f,1.08f,.91f));
            b.Box(33,relic+Vector3.up*1.02f,new Vector3(1.06f,.14f,.99f),Quaternion.Euler(0,18,0));
            b.Gem(23,26,relic+Vector3.up*1.20f,new Vector3(.23f,.29f,.24f),.81f);
            b.Tube(32,74,relic+Vector3.up*1.28f,relic+Vector3.up*1.91f,.046f,.039f,5);
            b.Gem(25,26,relic+Vector3.up*1.85f,new Vector3(.14f,.36f,.15f),.24f);
            SolLight("Ashwatch / candle in the reliquary",relic+Vector3.up*2.13f,new Color(1f,.66f,.43f),3.3f,9.5f,decorative:true);
            SolRender("Ashwatch / ruined Gothic watch, basalt and Border Watch reliquary",b).SetParent(ashwatchShelfRoot,true);
        }

        bool TryAshwatchShelfContext(Vector3 p,bool interact)
        {
            if(!ashwatchShelfRoot||!InAshwatchShelfXZ(p.x,p.z)||Mathf.Abs(p.y-AshwatchShelfFloor(p.x,p.z))>2.2f||
                new Vector2(p.x-AshwatchRelic.x,p.z-AshwatchRelic.y).sqrMagnitude>7.4f)return false;
            nearbyText=InteractHint("Read the Ashwatch reliquary");
            if(interact)AddMeridianRecord(RecordAshwatch,"The Last Watch","Leave the lantern lit, even when the roads are gone.");
            return true;
        }
    }
}