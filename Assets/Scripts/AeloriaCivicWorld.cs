using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly Vector3 CivicOrigin=new(460,0,710);
    static readonly Vector3 CivicArrival=new(460,.12f,686);
    static readonly Vector3 CivicCoach=new(-3.6f,0,-20);
    static readonly Vector3 CivicRiverEntry=new(118,-1.55f,643.8f);
    static readonly Vector3 CivicGateBack=new(118,-1.43f,642.0f);
    static readonly Vector3 CivicAcademyBoard=new(479,.12f,729);
    // Public integration anchor: leave a walkable five-meter bubble for lesson practice.
    public static readonly Vector3 SolvathAcademyPractice=new(486,.12f,730);
    static Vector3 CivicAt(float x,float z,float y=0)=>CivicOrigin+new Vector3(x,y,z);
    static bool InSolvathCivicXZ(float x,float z)=>InSolvathKingdomLocal(x-CivicOrigin.x,z-CivicOrigin.z);
    static bool InSolvathCivic(Vector3 p)=>InSolvathCivicXZ(p.x,p.z)&&p.y>-1f&&p.y<42f;
    static Vector3 RestoreCivicPosition(Vector3 p){
        float floor=SolvathKingdomFloor(p.x-CivicOrigin.x,p.z-CivicOrigin.z);
        return new(p.x,Mathf.Clamp(p.y,floor+.12f,floor+1.22f),p.z);
    }

    readonly List<Rect> civicObstacles=new();
    Light civicSun;
    Material civicSky,oldCivicSky;
    Color civicOldFog,civicOldAmbient,civicOldSun;
    float civicOldPower,civicOldFogStart,civicOldFogEnd;
    Quaternion civicOldRotation;
    CameraClearFlags civicOldClear;
    bool civicLightActive;

    void BuildSolvathCivicWorld(){
        civicObstacles.Clear();
        var b=new SolvathMesh();
        // Flat walking geometry, separate from distant vista rock shapes; no loading screen.
        CivicBlock(b,61,0,-.30f,4,74,.60f,78);
        SolSolid("Solvath lower wards / continuous ground",CivicAt(0,4,-.30f),new Vector3(74,.60f,78));
        var speck=new System.Random(42178);
        for(int z=-32;z<=40;z+=2)for(int x=-35;x<=35;x+=2){
            int swatch=Mathf.Abs(x)<5?63:Mathf.Abs(z-8)<3?64:62;
            if(speck.Next(6)==0)swatch+=1;
            b.Box(swatch,CivicAt(x+speck.Next(3)*.046f,z,.018f),new Vector3(1.92f,.034f,1.88f),
                Quaternion.Euler(0,speck.Next(-4,5),0));
        }
        // Distinct zones can be read by color, porch scale and roof profile without HUD markers.
        CivicHouse(b,-19,-19,12,8,4.8f,66,69,"Ashwood bakery");
        CivicHouse(b,17,-20,11,8,5.2f,65,70,"Larkhouse");
        CivicHouse(b,27,-11,9,8,4.6f,63,70,"Fisher's rooms");
        CivicHouse(b,26,4,11,8,5.9f,64,69,"Moonflower tower");
        CivicHouse(b,-27,-8,9,8,5.1f,65,68,"Ember smith");
        CivicHouse(b,-26,6,9,8,5.6f,66,68,"Market guild");
        CivicHouse(b,-26,25,11,10,6.3f,64,71,"Lamplighters' Hall");
        CivicHouse(b,-10,32,11,9,5.6f,65,70,"Paper archive");
        CivicHouse(b,4,34,10,9,6.4f,64,68,"Charter gallery");
        CivicSchool(b);
        CivicStalls(b);
        CivicFountain(b);
        CivicDressing(b);
        // Keep camera and movement inside the visible ring of civic structures.
        CutOldWardWalls(b);
        SolRender("Solvath Civic Ward / gate square, markets, homes and academy",b);
        CivicSign("COACH TO ASHWARD",CivicAt(-1,-27,2.7f),180,63);
        CivicSign("EMBERMARKET",CivicAt(-24,-1,3.3f),90,62);
        CivicSign("LARKHOMES",CivicAt(20,-16,2.7f),180,62);
        CivicSign("CHARTERLIGHT TOWN REGISTRY",CivicAt(25,29.12f,4.75f),0,44);
        CivicSign("COACH TO SOLVATH",new Vector3(CivicCoach.x,SolHeight(CivicCoach.x,CivicCoach.z)+1.9f,CivicCoach.z),0,40);
        var sky=Resources.Load<Shader>("AeloriaCivicSky");
        if(sky&&sky.isSupported){civicSky=new Material(sky){name="Solvath lower ward daylight"};solvathResources.Add(civicSky);}
        BuildSolvathKingdom();
        BuildCivicPeople();
    }

    void CivicBlock(SolvathMesh b,int ink,float x,float y,float z,float sx,float sy,float sz)=>
        b.Box(ink,CivicAt(x,z,y),new Vector3(sx,sy,sz),Quaternion.identity);
    void CivicBarrier(string label,float x,float y,float z,float sx,float sy,float sz){
        SolSolid(label,CivicAt(x,z,y),new Vector3(sx,sy,sz));
        civicObstacles.Add(new Rect(x-sx*.5f,z-sz*.5f,sx,sz));
    }
    void CivicWall(SolvathMesh b,float x,float z,float width,float depth){
        CivicBlock(b,62,x,2.42f,z,width,4.84f,depth);
        CivicBlock(b,64,x,4.87f,z,width+.09f,.32f,depth+.09f);
        CivicBarrier("Lower Solvath ward boundary",x,2.5f,z,width,5,depth);
        int ticks=Mathf.Max(2,Mathf.RoundToInt(Mathf.Max(width,depth)/3.85f));
        for(int i=0;i<ticks;i++){
            float along=(i+.5f)/ticks-.5f;
            CivicBlock(b,65,x+(width>depth?along*width:0),5.27f,z+(depth>width?along*depth:0),1.15f,.61f,1.17f);
        }
    }
    void CivicHouse(SolvathMesh b,float x,float z,float sx,float sz,float high,int stone,int roof,string label){
        int seed=Mathf.RoundToInt((x+40)*137+(z+40)*29);
        var use=label switch{
            "Ashwood bakery" or "Market guild"=>HouseUse.Shop,
            "Ember smith"=>HouseUse.Workshop,
            "Paper archive" or "Charter gallery"=>HouseUse.Archive,
            "Lamplighters' Hall"=>HouseUse.Hall,
            _=>HouseUse.Residence
        };
        RegisterAeloriaHouse(CivicAt(x,z-sz*.5f-.10f,.05f),Vector3.back,new Vector2(sx,sz),label,use,seed);
        CivicBlock(b,HouseSurface(seed,(int)use),x,high*.5f,z,sx,high,sz);
        CivicBarrier(label,x,high*.5f,z,sx,high,sz);
        CivicBlock(b,63,x,.31f,z,sx+.16f,.57f,sz+.17f);
        CivicBlock(b,64,x,high-.09f,z,sx+.30f,.22f,sz+.25f);
        float rise=high*.54f;
        Vector3 At(float a,float y,float c)=>CivicAt(x+a,z+c,y);
        float w=sx*.56f,d=sz*.59f;
        b.Quad(roof,At(-w,high,-d),At(-w,high,d),At(0,high+rise,d),At(0,high+rise,-d));
        b.Quad(roof+1,At(0,high+rise,-d),At(0,high+rise,d),At(w,high,d),At(w,high,-d));
        b.Face(stone,At(-w,high,-d),At(0,high+rise,-d),At(w,high,-d));
        b.Face(stone,At(-w,high,d),At(w,high,d),At(0,high+rise,d));
        b.Tube(68,74,At(0,high+rise,-d-.23f),At(0,high+rise,d+.23f),.14f,.12f,5);
        // Framed pointed windows, lower paneling, and individual color awnings.
        for(int side=-1;side<=1;side+=2){
            float face=z+side*(sz*.5f+.047f);
            for(int i=-1;i<=1;i++){
                float dx=i*sx*.265f,h=high*.67f;
                CivicBlock(b,62,x+dx,h,face,.95f,1.41f,.11f);
                CivicBlock(b,i==0?69:74,x+dx,h-.09f,face+side*.072f,.62f,.88f,.05f);
                b.Face(65,CivicAt(x+dx-.48f,face+side*.06f,h+.69f),
                    CivicAt(x+dx,face+side*.06f,h+1.13f),CivicAt(x+dx+.48f,face+side*.06f,h+.69f));
                CivicBlock(b,64,x+dx,h-.68f,face,1.07f,.17f,.29f);
            }
            CivicBlock(b,stone==66?29:24,x,1.04f,face,1.50f,2.08f,.17f);
            CivicBlock(b,67,x-.35f,1.12f,face+side*.11f,.12f,.15f,.065f);
        }
    }
    void CivicSchool(SolvathMesh b){
        const float x=25,z=34;
        void Wall(float dx,float dz,float sx,float sz){
            CivicBlock(b,65,x+dx,3.12f,z+dz,sx,6.24f,sz);
            CivicBarrier("Charterlight cloister wall",x+dx,3.12f,z+dz,sx,6.24f,sz);
        }
        Wall(-9,0,1.10f,10.8f);Wall(9,0,1.10f,10.8f);Wall(0,5.0f,18.8f,1.2f);
        Wall(-6.2f,-5,5.9f,.81f);Wall(6.2f,-5,5.9f,.81f);
        CivicBlock(b,63,x,5.31f,z-5,6.6f,1.82f,.88f);
        b.Quad(68,CivicAt(x-10,z-5.75f,6.23f),CivicAt(x-10,z+6.0f,6.23f),
            CivicAt(x,z+6.0f,9.43f),CivicAt(x,z-5.75f,9.43f));
        b.Quad(69,CivicAt(x,z-5.75f,9.43f),CivicAt(x,z+6.0f,9.43f),
            CivicAt(x+10,z+6.0f,6.23f),CivicAt(x+10,z-5.75f,6.23f));
        b.Face(64,CivicAt(x-10,z-5.75f,6.23f),CivicAt(x,z-5.75f,9.44f),CivicAt(x+10,z-5.75f,6.23f));
        // Open colonnade, jewel windows and two rows of desks toward the back of the hall.
        for(int j=-2;j<=2;j++){
            float xx=x+j*2.45f;
            CivicBlock(b,62,xx,4.98f,z-5.45f,.70f,1.19f,.20f);
            CivicBlock(b,j%2==0?74:20,xx,5.05f,z-5.57f,.38f,.81f,.077f);
        }
        for(int side=-1;side<=1;side+=2){
            CivicBlock(b,62,x+side*3.35f,1.67f,z-5.46f,.69f,3.35f,.66f);
            SolAddSprite(CivicAt(x+side*5.4f,z-5.67f,3.1f),1.35f,2.52f,13,false);
            for(int j=0;j<2;j++){
                float zz=z+1.8f+j*1.59f;
                CivicBlock(b,24,x+side*4.98f,.59f,zz,2.83f,.92f,.44f);
                CivicBlock(b,25,x+side*4.98f,1.06f,zz,3.02f,.15f,.66f);
            }
        }
        // Practice mark centers on the anchor. Its interactive surface belongs to the magic agent.
        SolRing(b,SolvathAcademyPractice,2.86f,25,63,67);
        SolRing(b,SolvathAcademyPractice,2.39f,20,19,20);
        CivicBlock(b,24,18.98f,.57f,19.05f,.67f,1.18f,.59f);
        CivicBlock(b,74,18.98f,1.18f,18.99f,.79f,.10f,.59f);
    }
    void CivicStalls(SolvathMesh b){
        for(int i=0;i<3;i++){
            float x=-23+i*5.6f,z=9.6f;
            CivicBlock(b,24,x,.54f,z,3.52f,.99f,.63f);
            CivicBlock(b,25,x,1.08f,z,3.62f,.12f,.77f);
            CivicBarrier("Embermarket fixed counter",x,.53f,z,3.5f,1.06f,.74f);
            for(int sign=-1;sign<=1;sign+=2){
                CivicBlock(b,24,x+sign*1.71f,1.49f,z+.32f,.112f,2.98f,.112f);
                CivicBlock(b,26,x+sign*.97f,1.26f,z,.51f,.31f,.43f);
            }
            for(int bar=0;bar<6;bar++)
                CivicBlock(b,bar%2==0?36+i:27,x+(bar-2.5f)*.62f,2.79f,z,.62f,.112f,1.81f);
        }
        // Forge anvil, stacked trade goods and cloth shade at the west alley edge.
        CivicBlock(b,60,-24,.29f,-4f,.81f,.58f,.80f);
        CivicBlock(b,63,-24,.66f,-4f,1.21f,.18f,.61f);
        CivicBlock(b,74,-23.6f,.80f,-4f,.27f,.085f,.11f);
        SolLight("Embermarket coals",CivicAt(-25,-5,.83f),new Color(1,.57f,.28f),2.0f,7.8f,decorative:true);
        RegisterCivicPractical(CivicAt(-23.6f,-4,.85f),Vector3.zero,new Color(1,.46f,.19f),4.18f,1.52f);
    }
    void CivicFountain(SolvathMesh b){
        var p=CivicAt(0,11.8f);
        b.Tube(62,65,p,p+Vector3.up*.47f,2.22f,2.34f,16);
        b.Disc(69,p+Vector3.up*.481f,1.94f,1.94f,17);
        b.Tube(61,64,p+Vector3.up*.48f,p+Vector3.up*2.12f,.35f,.23f,9);
        b.Gem(67,74,p+Vector3.up*1.89f,new Vector3(.34f,.54f,.32f));
        CivicBarrier("Gate Square fountain rim",0,.26f,11.8f,3.23f,.52f,3.23f);
    }
    void CivicDressing(SolvathMesh b){
        for(int i=0;i<11;i++){
            float x=i%2==0?-6.7f:6.7f,z=-27+(i/2)*11;
            CivicBlock(b,24,x,.55f,z,1.71f,1.05f,.20f);
            CivicBlock(b,19,x,1.06f,z,.93f,.15f,.13f);
            SolAddSprite(CivicAt(x,z,.027f),.94f,2.46f,5);
            RegisterCivicPractical(CivicAt(x,z,1.94f),Vector3.zero,new Color(1,.60f,.26f),4.56f,1.62f);
        }
        for(int i=0;i<8;i++){
            float x=9+(i%4)*5.2f,z=-15+(i/4)*17;
            b.Disc(19,CivicAt(x,z,.058f),1.12f,.86f,11);
            SolAddSprite(CivicAt(x,z,.065f),1.46f,1.09f,18);
            b.Gem(20,21,CivicAt(x+.45f,z+.23f,.34f),new Vector3(.27f,.42f,.30f),i*.45f);
        }
        for(int i=0;i<8;i++){
            float x=-29+2.9f*i,z=19.7f;
            CivicBlock(b,25,x,.25f,z,1.90f,.48f,.38f);
            CivicBlock(b,63,x,.09f,z,.62f,.20f,.60f);
        }
        SolAddSprite(new Vector3(CivicCoach.x,SolHeight(CivicCoach.x,CivicCoach.z),CivicCoach.z),.89f,2.26f,5);
    }
    void CivicSign(string text,Vector3 at,float yaw,int font){
        var go=SolObject(text);go.transform.position=at;go.transform.rotation=Quaternion.Euler(0,yaw,0);
        var tag=go.AddComponent<TextMesh>();
        tag.text=text;tag.fontSize=font;tag.characterSize=.095f;tag.anchor=TextAnchor.MiddleCenter;
        tag.alignment=TextAlignment.Center;tag.color=new Color(.98f,.85f,.59f);tag.fontStyle=FontStyle.Bold;
    }
    void TickSolvathCivicLight(){
        bool inside=storyCamera&&walker&&screen!=Screen.Title&&screen!=Screen.Intro&&InSolvathCivic(walker.position);
        if(inside&&!civicLightActive){
            var key=transform.Find("Violet twilight key");
            if(key)civicSun=key.GetComponent<Light>();
            if(civicSun){civicOldRotation=civicSun.transform.rotation;civicOldSun=civicSun.color;civicOldPower=civicSun.intensity;}
            civicOldFog=RenderSettings.fogColor;civicOldAmbient=RenderSettings.ambientLight;
            civicOldFogStart=RenderSettings.fogStartDistance;civicOldFogEnd=RenderSettings.fogEndDistance;
            oldCivicSky=RenderSettings.skybox;civicOldClear=storyCamera.clearFlags;
            if(civicSky){RenderSettings.skybox=civicSky;storyCamera.clearFlags=CameraClearFlags.Skybox;}
            civicLightActive=true;
        }else if(!inside&&civicLightActive){ResetCivicLight();return;}
        if(!inside)return;
        ApplyCivicLightingFromClock();
    }
    void ResetCivicLight(){
        if(!civicLightActive)return;
        if(civicSun){
            civicSun.color=civicOldSun;civicSun.intensity=civicOldPower;civicSun.transform.rotation=civicOldRotation;
        }
        RenderSettings.fogColor=civicOldFog;RenderSettings.ambientLight=civicOldAmbient;
        RenderSettings.fogStartDistance=civicOldFogStart;RenderSettings.fogEndDistance=civicOldFogEnd;
        if(civicSky&&RenderSettings.skybox==civicSky)RenderSettings.skybox=oldCivicSky;
        if(storyCamera)storyCamera.clearFlags=civicOldClear;
        civicLightActive=false;
        ClearCivicLightingGlobals();
    }
 }
}
