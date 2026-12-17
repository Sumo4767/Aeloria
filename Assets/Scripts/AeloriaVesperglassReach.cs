using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float VesperglassBridgeNorth=414.8f,VesperglassBridgeSouth=389f,VesperglassSouth=247f;
    const int RecordVesperglass=16;
    static readonly Vector2 VesperglassShrine=new(205.20f,329.89f);
    static readonly Vector2 VesperglassOverlook=new(252f,314.9f);
    static readonly Vector2 VesperglassPool=new(162.2f,313.6f);
    static readonly Vector2[] VesperglassMainRoute={
        new(150.8f,429.4f),new(147,421.5f),new(147,414.8f),new(147,403),new(147,389),
        new(149.1f,380),new(155,369),new(165.5f,357),new(176.2f,343.2f),new(189.6f,336.5f),
        new(193.7f,317.5f),new(198.4f,297.0f),new(196.3f,278.7f),new(194.1f,260.3f)
    };
    static readonly Vector2[] VesperglassReturnRoute={
        new(194.1f,260.3f),new(179,271.7f),new(163.8f,284.5f),new(149.5f,302.5f),new(139.0f,321.6f),
        new(139.2f,342),new(143.3f,364.8f),new(149.1f,380)
    };
    static readonly Vector2[] VesperglassVistaRoute={
        new(189.6f,336.5f),new(195.0f,345.7f),new(212.1f,348.2f),new(226.8f,337.0f),
        new(235.9f,325.7f),new(244.3f,319.9f),VesperglassOverlook
    };
    static readonly Vector2[] VesperglassShrineRoute={new(195,345.7f),new(205.2f,345.7f),new(205.2f,336.8f),new(205.2f,331.4f)};
    Transform vesperglassRoot;

    static float VesperglassEase(float low,float high,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(low,high,v));
    static float VesperglassAxis(float z){
        float t=Mathf.InverseLerp(VesperglassBridgeSouth,269,z);
        return 147f+50f*Mathf.SmoothStep(0,1,t)+8.7f*Mathf.Sin(t*Mathf.PI);
    }
    static float VesperglassWidth(float z){
        if(z>=VesperglassBridgeSouth)return 2.46f;
        float open=VesperglassEase(VesperglassBridgeSouth,359f,z);
        float rim=VesperglassEase(VesperglassSouth,276,z);
        float breadth=2.46f+open*(64.5f+2.9f*Mathf.Sin(z*.087f)+1.52f*Mathf.Sin(z*.184f));
        return Mathf.Min(VesperglassAxis(z)-103.85f,Mathf.Lerp(.42f,breadth,rim));
    }
    static bool InVesperglassReachXZ(float x,float z)=>
        z>=VesperglassSouth&&z<=VesperglassBridgeNorth&&Mathf.Abs(x-VesperglassAxis(z))<=VesperglassWidth(z);

    static float VesperglassFloor(float x,float z){
        if(z>=410f)return AshwatchShelfFloor(x,z)+.038f;
        float shoulder=AshwatchShelfFloor(147f,410f)+.038f;
        if(z>=VesperglassBridgeSouth){
            float progress=Mathf.InverseLerp(410f,VesperglassBridgeSouth,z);
            float fall=AshwatchShelfFloor(x,410)-AshwatchShelfFloor(147f,410);
            return shoulder+2.08f*progress+fall*(1-VesperglassEase(410f,405f,z));
        }
        float expansion=VesperglassEase(VesperglassBridgeSouth,373f,z);
        float along=Mathf.InverseLerp(VesperglassBridgeSouth,VesperglassSouth,z);
        var point=new Vector2(x,z);
        float main=Mathf.Min(SolvathRoadDistanceSquared(point,VesperglassMainRoute),SolvathRoadDistanceSquared(point,VesperglassReturnRoute));
        float track=Mathf.Min(main,Mathf.Min(SolvathRoadDistanceSquared(point,VesperglassVistaRoute),SolvathRoadDistanceSquared(point,VesperglassShrineRoute)));
        float untracked=VesperglassEase(8f,86f,track);
        float bluff=(1-VesperglassEase(15f,61f,Vector2.Distance(point,new Vector2(245,314))))*6.1f;
        float knoll=(1-VesperglassEase(8f,36f,Vector2.Distance(point,new Vector2(187,274))))*3.16f;
        float hollow=1-VesperglassEase(.32f,1f,new Vector2((x-VesperglassPool.x)/6.1f,(z-VesperglassPool.y)/4.6f).sqrMagnitude);
        float grade=along*2.2f+bluff+knoll-.66f*hollow;
        float rock=untracked*(.11f+1.76f*Mathf.PerlinNoise(x*.079f+7,z*.065f+4))+.12f*Mathf.Sin(x*.17f+z*.22f);
        // Keep the chapel's crossing and doors on one level with a gradual landing.
        float nave=1-VesperglassEase(7f,14f,Vector2.Distance(point,new Vector2(205.2f,334.3f)));
        grade=Mathf.Lerp(grade+rock,1.60f,nave*.96f);
        return shoulder+2.08f+expansion*grade;
    }
    static Vector3 VesperglassAt(float x,float z,float lift=0)=>new(x,VesperglassFloor(x,z)+lift,z);

    void BuildVesperglassReach(){
        if(vesperglassRoot)return;
        vesperglassRoot=SolObject("Vesperglass Reach / connected sky-land district").transform;
        var surface=new SolvathMesh();var cliffs=new SolvathMesh();
        const int slices=16, bridgeSteps=12, inlandSteps=64;
        Vector3 P(float z,float u)=>VesperglassAt(VesperglassAxis(z)+VesperglassWidth(z)*u,z);
        float Station(int i)=>i<=bridgeSteps?Mathf.Lerp(VesperglassBridgeNorth,VesperglassBridgeSouth,i/(float)bridgeSteps):
            Mathf.Lerp(VesperglassBridgeSouth,VesperglassSouth,(i-bridgeSteps)/(float)inlandSteps);
        for(int i=1;i<=bridgeSteps+inlandSteps;i++){
            float a=Station(i-1),b=Station(i);
            bool deck=b>=VesperglassBridgeSouth;
            for(int j=0;j<slices;j++){
                float left=j*2f/slices-1f,right=(j+1)*2f/slices-1f;
                var p=P(a,left);
                int pigment;
                if(deck)pigment=(i+j)%9==0?33:((i+j)%5==0?42:59);
                else{
                    float damp=Mathf.PerlinNoise(p.x*.082f+1,p.z*.075f);
                    pigment=damp>.68f?18:damp>.52f?52:damp>.36f?55:60;
                }
                surface.Quad(pigment,p,P(a,right),P(b,right),P(b,left));
            }
            for(int side=-1;side<=1;side+=2){
                Vector3 topA=P(a,side),topB=P(b,side);
                if(deck){
                    cliffs.Quad(31,topA,topB,topB+Vector3.down*.79f,topA+Vector3.down*.79f);
                    if(i%2==0){
                        cliffs.Box(i%3==0?33:31,topA+new Vector3(-side*.16f,.24f,-.24f),new(.30f,.59f,.54f),Quaternion.Euler(0,4*side,0));
                        cliffs.Box(60,topA+new Vector3(-side*.16f,.53f,-.24f),new(.42f,.12f,.65f),Quaternion.identity);
                    }
                    continue;
                }
                float Mass(float z)=>VesperglassEase(389f,364f,z)*VesperglassEase(247f,276f,z);
                Vector3 Ledge(Vector3 p,int layer){
                    float rough=Mathf.PerlinNoise(p.z*.095f+side*2.35f,layer*.361f+12);
                    float broad=Mass(p.z);
                    float toe=(VesperglassAxis(p.z)-p.x)*broad;
                    float dy=layer switch{1=>2.04f+rough*2.1f,2=>6.32f+broad*(14.0f+rough*11f),3=>9.9f+broad*(29+rough*15),_=>12.25f+broad*(48+rough*17f)};
                    float dx=layer switch{1=>side*(.68f+rough*1.67f),2=>toe*.16f+side*(rough*3.3f+1.17f),3=>toe*.52f+side*rough*3.1f,_=>toe*.91f};
                    return p+new Vector3(dx,-dy,layer<3?(rough-.5f)*1.89f:0);
                }
                for(int layer=1;layer<=4;layer++){
                    var p=layer==1?topA:Ledge(topA,layer-1);
                    var q=layer==1?topB:Ledge(topB,layer-1);
                    cliffs.Quad(layer==1?(i%5==0?54:60):layer==2?(i%3==0?53:31):layer==3?30:38,p,q,Ledge(topB,layer),Ledge(topA,layer));
                }
            }
        }
        Vector3 tipL=P(VesperglassSouth,-1),tipR=P(VesperglassSouth,1);
        cliffs.Quad(30,tipL,tipR,tipR+Vector3.down*12.2f,tipL+Vector3.down*12.2f);
        for(int part=0;part<3;part++)
        for(int side=-1;side<=1;side+=2){
            float a=410-part*7.01f,b=a-7.01f;
            Vector3 Arc(float u)=>VesperglassAt(147+side*1.9f,Mathf.Lerp(a,b,u),-.78f-2.3f*Mathf.Sin(u*Mathf.PI));
            var last=Arc(0);
            for(int k=1;k<=7;k++){
                var next=Arc(k/7f);cliffs.Tube(k%2==0?30:31,33,last,next,.34f,.34f,5);last=next;
            }
        }
        SolRender("Vesperglass / traversable bridge and bluegrass land",surface,true).SetParent(vesperglassRoot,true);
        SolRender("Vesperglass / fractured hanging basalt and bridge vaults",cliffs).SetParent(vesperglassRoot,true);
        PaintVesperglassPaths();
        BuildVesperglassShrine();
        DressVesperglassReach();
    }
    void PaintVesperglassPaths(){
        var lines=new SolvathMesh();
        void Pave(Vector2[] source,bool secondary){
            var route=SolvathDensifyPath(source,1.23f);
            for(int i=1;i<route.Length;i++){
                Vector2 a=route[i-1],b=route[i];
                if(a.y>VesperglassBridgeNorth||b.y>=VesperglassBridgeSouth)continue;
                Vector2 forward=(b-a).normalized,side=new(forward.y,-forward.x);
                float width=(secondary?.84f:1.38f)+.19f*Mathf.Sin(i*.96f);
                Vector3 At(Vector2 d)=>VesperglassAt(d.x,d.y,.096f);
                float next=width+(i%3==0?.13f:-.035f);
                lines.Quad(secondary?(i%5==0?59:53):(i%7==0?64:65),At(a-side*width),At(a+side*width),At(b+side*next),At(b-side*next));
                if(i%11==2){
                    var p=At(a+side*(width+.61f));
                    lines.Box(58,p+Vector3.up*.25f,new(.35f,.52f,.38f),Quaternion.Euler(0,i*8%160,9));
                    lines.Gem(70,74,p+Vector3.up*.57f,new(.094f,.16f,.096f),i*.43f);
                }
            }
        }
        Pave(VesperglassMainRoute,false);Pave(VesperglassReturnRoute,true);
        Pave(VesperglassVistaRoute,true);Pave(VesperglassShrineRoute,false);
        SolRender("Vesperglass / worn pilgrim slate and the shaded return loop",lines).SetParent(vesperglassRoot,true);
    }
    void BuildVesperglassShrine(){
        var b=new SolvathMesh();var glints=new SolvathMesh();
        const float x=205.2f,z=334.0f;
        float y=VesperglassFloor(x,z);
        Vector3 T(float a,float h,float d)=>new(x+a,y+h,z+d);
        void Solid(string label,int tone,Vector3 p,Vector3 size){
            b.Box(tone,p,size,Quaternion.identity);
            SolSolid("Vesperglass / "+label,p,size);
        }
        // Walk between preserved front piers, through the open nave, to a functioning lore lectern.
        for(int side=-1;side<=1;side+=2){
            Solid("south crossing foundations",58,T(side*4.89f,2.87f,0),new(1.12f,6.18f,15.4f));
            Solid("north nave doorway jamb",31,T(side*3.53f,2.48f,7.7f),new(2.72f,5.24f,1.25f));
            for(int pier=0;pier<5;pier++){
                float d=-6.02f+pier*3.01f;
                b.Box(61,T(side*4.21f,.98f,d),new(.44f,2.10f,.79f),Quaternion.identity);
                b.Tube(30,33,T(side*4.15f,1.3f,d),T(side*4.12f,5.89f,d),.46f,.39f,6);
                b.Tube(31,34,T(side*4.22f,5.89f,d),T(side*2.54f,7.34f,d),.39f,.32f,6);
                if(pier==1||pier==3)b.Tube(30,34,T(side*2.54f,7.34f,d),T(0,9.30f,d),.31f,.23f,5);
                b.Box(32,T(side*5.15f,3.09f,d),new(1.72f,6.3f,1.22f),Quaternion.Euler(0,0,side*5.5f));
                b.Tube(60,62,T(side*5.7f,6.26f,d),T(side*5.65f,7.67f,d),.59f,.048f,5);
                if(pier%2==0)glints.Gem(24,27,T(side*3.83f,3.16f,d),new(.102f,.16f,.126f),pier*.78f);
            }
            b.Tube(31,34,T(side*2.24f,2.45f,7.99f),T(side*1.79f,5.17f,7.99f),.61f,.49f,6);
            b.Tube(31,34,T(side*1.79f,5.17f,7.99f),T(0,7.68f,7.99f),.49f,.32f,6);
            b.Tube(60,62,T(side*3.85f,5.08f,7.35f),T(side*3.73f,8.67f,7.35f),.97f,.37f,7);
            b.Tube(31,34,T(side*3.73f,8.67f,7.35f),T(side*3.64f,12.4f,7.36f),.39f,.043f,6);
            b.Gem(61,68,T(side*3.04f,7.02f,7.27f),new(.39f,.95f,.41f),side*.61f);
        }
        Solid("choir backing wall",30,T(0,3.77f,-8.14f),new(9.72f,8.24f,1.07f));
        for(int i=0;i<3;i++){
            float sx=(i-1)*2.43f;
            b.Tube(60,62,T(sx-.79f,4.1f,-7.43f),T(sx,7.44f,-7.43f),.21f,.14f,6);
            b.Tube(60,62,T(sx+.79f,4.1f,-7.43f),T(sx,7.44f,-7.43f),.21f,.14f,6);
            for(int band=0;band<6;band++)
                glints.Gem(band%2==0?66:69,band%3==0?27:68,T(sx+(band%2)*.07f,4.20f+band*.43f,-7.50f),new(.42f-(band*.045f),.39f,.12f),band);
        }
        var at=VesperglassAt(VesperglassShrine.x,VesperglassShrine.y);
        Solid("tide almanac stone plinth",31,at+Vector3.up*.49f,new(1.44f,1.01f,.81f));
        b.Box(33,at+Vector3.up*1.02f,new(1.61f,.17f,.91f),Quaternion.Euler(-9,0,0));
        glints.Box(27,at+new Vector3(.06f,1.15f,.14f),new(.71f,.074f,.46f),Quaternion.Euler(-7,12,0));
        glints.Gem(24,26,at+new Vector3(-.34f,1.17f,-.29f),new(.14f,.31f,.13f));
        SolLight("Vesperglass / amber almanac candle",at+new Vector3(-.32f,1.62f,-.27f),new Color(1,.66f,.38f),3.2f,9.8f,decorative:true);
        SolLight("Vesperglass / pale glass in the choir",T(0,6.9f,-5.8f),new Color(.48f,.71f,1),3.9f,13.5f,decorative:true);
        SolRender("Vesperglass / pointed nave, shattered vault and glass choir",b).SetParent(vesperglassRoot,true);
        SolRender("Vesperglass / lamps, broken stained glass and open almanac",glints).SetParent(vesperglassRoot,true);
    }
    void DressVesperglassReach(){
        var grove=new SolvathMesh();var stones=new SolvathMesh();
        var random=new System.Random(61049);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        for(int i=0;i<110;i++){
            float z=R(256f,385f),half=VesperglassWidth(z);
            float x=VesperglassAxis(z)+R(-.89f,.88f)*half;
            var point=new Vector2(x,z);
            if(SolvathRoadDistanceSquared(point,VesperglassMainRoute)<11||
               SolvathRoadDistanceSquared(point,VesperglassReturnRoute)<10||
               SolvathRoadDistanceSquared(point,VesperglassVistaRoute)<9||
               SolvathRoadDistanceSquared(point,VesperglassShrineRoute)<8||
               Vector2.Distance(point,new Vector2(205.2f,334.0f))<13.2f||
               Vector2.Distance(point,VesperglassOverlook)<10.2f||
               Vector2.Distance(point,VesperglassPool)<9)continue;
            var p=VesperglassAt(x,z,-.032f);
            if(i%4==0||x>215&&z<320){
                stones.Gem(i%2==0?30:60,i%2==0?31:61,p,new(R(.48f,2.09f),R(.41f,1.45f),R(.49f,1.35f)),i);
                for(int k=0;k<4;k++)
                    grove.Tube(53,54,p+new Vector3(k*.09f,0,.19f),p+new Vector3(k*.16f,R(.12f,.32f),.28f),.045f,.008f,4);
                continue;
            }
            float h=R(3.29f,7.83f);
            var fork=new Vector3(R(-.38f,.59f),h*.67f,R(-.47f,.62f));
            var crown=p+fork+new Vector3(R(-1.05f,.72f),h*.33f,R(-.59f,.38f));
            grove.Tube(6,8,p-Vector3.up*.22f,p+fork,.26f+h*.041f,.17f,6);
            grove.Tube(7,49,p+fork,crown,.18f,.032f,6);
            for(int k=0;k<3;k++){
                float heading=i*.83f+k*2.41f;
                var branch=p+fork+new Vector3(Mathf.Sin(heading)*h*.24f,h*(.21f+k*.041f),Mathf.Cos(heading)*h*.24f);
                grove.Tube(8,49,p+fork*.80f,branch,.13f,.018f,5);
                for(int pack=0;pack<3;pack++){
                    var cloud=branch+new Vector3(R(-.78f,.78f),R(-.31f,.68f),R(-.71f,.71f));
                    int tone=(i%5)<2?35+(k%3):54+k%3;
                    grove.Gem(tone,tone+1,cloud,new(R(.78f,1.39f),R(.45f,.92f),R(.71f,1.44f)),heading+pack);
                }
            }
        }
        var pond=VesperglassAt(VesperglassPool.x,VesperglassPool.y,.27f);
        stones.Disc(67,pond,3.75f,2.62f,22);
        for(int j=0;j<19;j++){
            float turn=j*Mathf.PI*2/19;
            Vector3 baseStone=VesperglassAt(VesperglassPool.x+4.23f*Mathf.Cos(turn),VesperglassPool.y+2.8f*Mathf.Sin(turn),.015f);
            stones.Gem(54,60,baseStone,new(.39f,R(.20f,.49f),.47f),turn);
        }
        for(int i=0;i<7;i++){
            var spark=pond+new Vector3(R(-2.29f,2.29f),.022f,R(-1.52f,1.52f));
            stones.Box(i%4==0?68:66,spark,new(R(.48f,1.01f),.027f,.058f),Quaternion.Euler(0,i*12f,0));
        }
        var pointEdge=VesperglassAt(VesperglassOverlook.x,VesperglassOverlook.y);
        for(int i=0;i<6;i++){
            float d=(i-2.5f)*1.13f;
            var pier=VesperglassAt(pointEdge.x+1.9f+.4f*Mathf.Cos(i*.54f),pointEdge.z+d,-.054f);
            stones.Gem(31,61,pier,new(.44f,.58f+(i%3)*.21f,.49f),i*.57f);
            if(i==1||i==4)stones.Gem(24,27,pier+Vector3.up*.83f,new(.091f,.182f,.12f),i);
        }
        var cairn=VesperglassAt(149f,380.9f);
        for(int side=-1;side<=1;side+=2){
            var anchor=cairn+Vector3.right*(side*2.18f);
            stones.Box(60,anchor+Vector3.up*.48f,new(.85f,1.08f,.84f),Quaternion.identity);
            stones.Tube(30,32,anchor+Vector3.up*.94f,anchor+Vector3.up*3.41f,.39f,.26f,6);
            stones.Tube(30,33,anchor+Vector3.up*3.41f,cairn+new Vector3(side*.20f,4.76f,.12f),.27f,.184f,6);
            stones.Gem(26,27,anchor+Vector3.up*3.63f,new(.15f,.27f,.15f),side);
        }
        SolLight("Vesperglass / bridgehead lamplight",cairn+Vector3.up*3.74f,new Color(.94f,.61f,.37f),4.3f,12f,decorative:true);
        SolRender("Vesperglass / windswept duskwood and moss",grove).SetParent(vesperglassRoot,true);
        SolRender("Vesperglass / reflecting pool, cliff memorials and bridgehead",stones).SetParent(vesperglassRoot,true);
    }

    bool TryVesperglassContext(Vector3 p,bool pressed){
        if(!vesperglassRoot||!InVesperglassReachXZ(p.x,p.z)||Mathf.Abs(p.y-VesperglassFloor(p.x,p.z))>2.6f)return false;
        var near=new Vector2(p.x,p.z);
        if((near-VesperglassShrine).sqrMagnitude>=6.34f)return false;
        nearbyText=InteractHint("Read the cloud-tide almanac");
        if(pressed)AddMeridianRecord(RecordVesperglass,"The Low Tide",
            "At the thinnest hour, valley rivers shine through. The watchers marked their bends to guide the skiffs home.");
        return true;
    }
 }
}
