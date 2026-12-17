using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly int[] kingdomMasonry={15,30,31,32,60,61,62,72,73,76,78};
    static readonly int[] kingdomRoof={40,45,72,73,75,76,77};
    static readonly int[] kingdomTimber={6,7,24,29,41,75};
    void SolidKingdom(string label,Vector3 center,Vector3 extents,Quaternion turn){
        var item=SolObject(label);
        item.transform.SetPositionAndRotation(center,turn);
        item.AddComponent<BoxCollider>().size=extents;
    }
    void BuildKingdomHouses(){
        var batches=new Dictionary<Vector2Int,SolvathMesh>();
        foreach(var lot in kingdomLots){
            var sector=new Vector2Int(Mathf.FloorToInt(lot.p.x/33),Mathf.FloorToInt(lot.p.y/33));
            if(!batches.TryGetValue(sector,out var mesh))batches.Add(sector,mesh=new SolvathMesh());
            DrawKingdomHouse(mesh,lot,true);
        }
        foreach(var area in batches)SolRender("Solvath town frontage / carved masonry, oak and tile "+area.Key,area.Value);
    }
    void BuildKingdomOldWardDetails(){
        var b=new SolvathMesh();
        int id=0;
        foreach(var row in new (float x,float z,float w,float d,float h,int style)[]{
            (-19,-19,12,8,4.8f,2),(17,-20,11,8,5.2f,1),(27,-11,9,8,4.6f,2),(26,4,11,8,5.9f,5),
            (-27,-8,9,8,5.1f,0),(-26,6,9,8,5.6f,6),(-26,25,11,10,6.3f,4),
            (-10,32,11,9,5.6f,3),(4,34,10,9,6.4f,6)
        }){
            float up=row.h+((id%3)*.61f+2.14f);
            var lot=new KingdomLot{p=new(row.x,row.z),r=Vector2.right,f=Vector2.up,size=new(row.w,row.d),
                y=0,high=up,style=row.style,seed=9062+id*371,ward=id%5};
            DrawKingdomHouse(b,lot,false);
            id++;
        }
        SolRender("Gate Square / individual old masonry fronts and pitched rooflines",b);
    }
    void DrawKingdomHouse(SolvathMesh b,KingdomLot lot,bool collider){
        var rng=new System.Random(lot.seed);
        float R(float a,float c)=>(float)(a+(c-a)*rng.NextDouble());
        int Pick(int[] table)=>table[rng.Next(table.Length)];
        float w=lot.size.x,d=lot.size.y,h=lot.high,hw=w*.5f,hd=d*.5f;
        int style=lot.style;
        var heading=Quaternion.LookRotation(new Vector3(lot.f.x,0,lot.f.y));
        Vector3 P(float x,float y,float z)=>KingdomWorld(lot.p+lot.r*x+lot.f*z,lot.y+y);
        void Block(int ink,float x,float y,float z,float sx,float sy,float sz,float roll=0,float yaw=0)=>
            b.Box(ink,P(x,y,z),new Vector3(sx,sy,sz),heading*Quaternion.Euler(0,yaw,roll));
        int rock=Pick(kingdomMasonry),rock2=Pick(kingdomMasonry),slate=Pick(kingdomRoof),wood=Pick(kingdomTimber);
        rock=HouseSurface(lot.seed,style);
        float ridge=R(2.1f,4.9f),roofShift=R(-.65f,.72f),jolt=R(-.18f,.22f);
        float peak=h+ridge,dormer=R(-w*.27f,w*.27f);
        float ledge=h*.64f+R(-.42f,.55f);
        float front=hd+.062f;
        if(collider){
            Block(rock,0,(h-1.55f)*.5f,0,w,h+1.55f,d);
            SolidKingdom("Solvath house / masonry footprint",P(0,(h-1.55f)*.5f,0),new Vector3(w,h+1.55f,d),heading);
            // Only an initial building footprint gets collision; all projecting detail clears the walking line.
            float ex=Mathf.Abs(lot.r.x)*hw+Mathf.Abs(lot.f.x)*hd,ez=Mathf.Abs(lot.r.y)*hw+Mathf.Abs(lot.f.y)*hd;
            civicObstacles.Add(new Rect(lot.p.x-ex,lot.p.y-ez,ex*2,ez*2));
        }else{
            // Cover the repetitive starter gables while keeping the authored box and exact entrances.
            float oldBase=h-2.15f;
            Block(rock2,0,h-.77f,0,w+.08f,2.55f,d+.11f);
            Block(rock,0,oldBase*.49f,front,w+.11f,oldBase-.18f,.060f);
            Block(rock,0,oldBase*.49f,-front,w+.11f,oldBase-.18f,.060f);
        }
        if(style==1||style==3||style==6){
            float over=.149f+R(.14f,.47f);
            Block(style==6?rock2:31,0,(ledge+h)*.5f,front+over*.4f,w+over*.67f,h-ledge,over);
            Block(wood,0,ledge-.17f,front+over*.61f,w+.32f,.29f,.39f);
        }
        float roofWidth=hw+R(.23f,.61f),roofDepth=hd+R(.38f,.75f);
        if(style==4){
            // A square stair tower with an asymmetric belfry instead of a repeated gable.
            Block(61,0,h+.21f,0,w+.38f,.42f,d+.31f);
            for(int i=0;i<4;i++){
                float x=(i/3f-.5f)*(w-.45f);
                Block(rock2,x,h+.64f,hd+.035f,.50f,.76f,.58f);
                Block(rock,x,h+.61f,-hd-.04f,.52f,.71f,.54f);
            }
            float loft=w*.51f;
            Block(rock2,-hw*.48f,h+ridge*.28f,-hd*.28f,loft,ridge*.58f,d*.48f);
            KingdomRoof(b,heading,P(-hw*.48f,h+ridge*.57f,-hd*.28f),loft*.58f,d*.29f,ridge*.74f,
                -.13f,0,slate,rock,style);
        }else if(style==2){
            // Lopsided ridge plus a lower side addition gives opposing streets different silhouettes.
            KingdomRoof(b,heading,P(0,h,0),roofWidth,roofDepth,ridge,roofShift,jolt,slate,rock2,style);
            Block(rock2,hw*.72f,h+ridge*.23f,-hd*.40f,w*.21f,ridge*.52f,d*.25f);
            Block(slate,hw*.72f,h+ridge*.52f,-hd*.4f,w*.25f,.19f,d*.31f,11);
        }else if(style==5){
            KingdomRoof(b,heading*Quaternion.Euler(0,90,0),P(0,h,0),roofDepth,roofWidth,ridge*.83f,roofShift,jolt,slate,rock,style);
            float bay=w*.37f;
            Block(rock2,dormer,h+ridge*.29f,hd*.63f,bay,ridge*.57f,1.28f);
            KingdomRoof(b,heading,P(dormer,h+ridge*.57f,hd*.63f),bay*.60f,.83f,1.22f,jolt,0,slate,rock2,style);
        }else{
            KingdomRoof(b,heading,P(0,h,0),roofWidth,roofDepth,ridge,roofShift,jolt,slate,rock2,style);
            if(style==0||style==3){
                float x=style==3?hw*.53f:-hw*.57f;
                Block(rock2,x,h+ridge*.64f,-hd*.43f,.81f,ridge*1.3f,.93f);
                Block(60,x,h+ridge*1.31f,-hd*.43f,1.03f,.24f,1.04f);
            }
            if(style==6){
                float loft=w*.41f;
                Block(rock2,dormer,h+ridge*.29f,hd*.71f,loft,ridge*.56f,1.69f);
                KingdomRoof(b,heading,P(dormer,h+ridge*.57f,hd*.71f),loft*.57f,1.0f,1.23f,0,jolt,slate,rock2,style);
            }
        }
        // Weathered blocks are actual small relief faces; not repeated window rectangles drawn in a texture.
        int orders=Mathf.Clamp(Mathf.RoundToInt(h/2.95f),2,6);
        float doorX=R(-w*.26f,w*.24f);
        for(int face=-1;face<=1;face+=2){
            float z=face*front;
            if(face<0&&style%2==1)z-=.02f;
            for(int level=1;level<orders;level++){
                float y=2.5f+(level-.41f)*(h-2.85f)/orders+R(-.23f,.13f);
                bool timber=level>1&&(style==0||style==1||style==3||style==6);
                if(timber){
                    Block(wood,0,y+.91f,z+face*.085f,w*.968f,.17f,.23f);
                    for(int i=-1;i<=1;i++)
                        Block(wood,i*w*.29f,y,z+face*.083f,.122f,1.65f,.21f);
                    if(level%3!=0){
                        float tilt=face*(style%2==0?37:-33);
                        Block(wood,-w*.29f,y,z+face*.11f,.155f,2.11f,.21f,tilt);
                        Block(wood,w*.29f,y,z+face*.11f,.151f,1.82f,.19f,-tilt);
                    }
                }
                float winW=R(.61f,1.01f),winH=R(1.14f,1.61f);
                if(style==4||level%3==2)winW*=.75f;
                int sets=w>6.7f&&level%3!=0?3:2;
                for(int j=0;j<sets;j++){
                    float x=(j-(sets-1)*.5f)*w*(sets==2?.39f:.265f)+R(-.24f,.19f);
                    bool amber=(lot.seed+level*3+j*5+face)%12<2;
                    if(face<0&&j%2==1&&lot.style==1)continue;
                    KingdomWindow(b,P(x,y,z+face*.232f),heading*Quaternion.Euler(0,face==1?0:180,0),winW,winH,rock2,wood,style,
                        switchOpen:(lot.seed+level+j+face)%3!=0,lit:amber);
                }
            }
            for(int course=0;course<Mathf.Min(20,(int)(h*1.1f));course++){
                float y=.31f+course*.77f;
                if(y>h-.35f)break;
                float x=(course%2==0?-1:1)*(hw-.28f);
                Block(rock2,x,y,z+face*.051f,.42f+(course%3)*.11f,.375f,.16f,course%2==1?-1.8f:1.8f);
                if(course%3!=1){
                    float dx=R(-hw*.84f,hw*.84f);
                    if(y>2.26f||Mathf.Abs(dx-doorX)>1.02f)Block(course%2==0?60:rock,dx,y+.19f,z+face*.105f,R(.32f,.93f),R(.13f,.24f),.098f,R(-3.7f,3.7f));
                }
            }
        }
        float streetY=SolvathKingdomFloor((lot.p+lot.f*hd).x,(lot.p+lot.f*hd).y)-lot.y;
        if(!collider)streetY=0;
        KingdomPortal(b,P(doorX,streetY+.015f,front+.106f),heading,R(1.31f,1.78f),R(1.95f,2.52f),rock2,wood,style);
        if(collider){
            var use=HouseUsage(lot.seed,lot.ward,style);
            RegisterAeloriaHouse(P(doorX,streetY,front+.11f),heading*Vector3.forward,lot.size,HouseStreetName(lot.seed,lot.ward,use),use,lot.seed);
        }
        if(style==1||style==2||style==5){
            float edge=hd+.66f;
            Block(wood,doorX,streetY+3.18f,edge,2.18f,.145f,1.37f);
            Block(slate,doorX,streetY+3.31f,edge+.04f,2.38f,.16f,1.46f,0);
            foreach(int i in new[]{-1,1}){
                var f0=P(doorX+i*.83f,streetY+2.94f,hd+.95f);
                var back=P(doorX+i*.83f,streetY+2.37f,hd+.106f);
                b.Tube(wood,41,back,f0,.075f,.057f,5);
            }
        }
        if((style==0||style==3||style==6)&&w>6.3f){
            float x=style==0?-hw*.28f:hw*.37f;
            float y=h*.51f+.38f;
            Block(wood,x,y,hd+.87f,2.13f,.153f,1.65f);
            Block(wood,x,y+.81f,hd+1.55f,2.16f,.083f,.097f);
            for(int j=-2;j<=2;j++)Block(wood,x+j*.40f,y+.42f,hd+1.53f,.075f,.78f,.078f);
            for(int j=-1;j<=1;j+=2)b.Tube(wood,41,P(x+j*.68f,y-.89f,hd+.08f),P(x+j*.68f,y-.070f,hd+1.31f),.061f,.047f,5);
        }
        if((lot.seed%4==0||style==3)&&w>5.2f)
            PaintKingdomVines(b,P(hw*.77f,streetY,hd+.13f),heading,R(1.55f,3.33f),lot.seed);
        if(lot.seed%8==1){
            float x=hw*.65f;
            Block(24,x,streetY+.18f,hd+.16f,.86f,.39f,.45f);
            Block(21,x,streetY+.41f,hd+.17f,.80f,.15f,.44f);
        }
        if(lot.seed%5==1||style==4){
            float x=doorX+.91f,y=streetY+2.7f;
            var lamp=P(x,y,hd+.35f);
            // Bolt through both the newer masonry and the old ward's face veneer.
            // The two iron arms tie the casing to the plate, not just to a point beside the wall.
            Block(6,x,y-.05f,hd+.041f,.205f,.29f,.15f);
            Block(41,x,y+.043f,hd+.122f,.047f,.05f,.024f);
            b.Tube(6,41,P(x,y+.035f,hd+.02f),lamp+Vector3.up*.09f,.051f,.037f,5);
            b.Tube(6,41,P(x,y-.155f,hd+.035f),lamp-Vector3.up*.012f,.038f,.032f,5);
            b.Gem(24,74,lamp-Vector3.up*.16f,new Vector3(.14f,.29f,.09f));
            RegisterCivicPractical(lamp-Vector3.up*.16f,heading*Vector3.forward,new Color(1,.58f,.24f),4.12f,1.34f);
        }
    }
    static void KingdomRoof(SolvathMesh b,Quaternion rot,Vector3 baseAt,float w,float d,float raise,float skew,float step,int slate,int gable,int style){
        Vector3 P(float x,float y,float z)=>baseAt+rot*new Vector3(x,y,z);
        var a=P(-w,.06f,-d);var f=P(-w,step,d);var bend=P(skew,raise,d);var tail=P(skew,raise+step,-d);
        var r=P(w,.15f,d);var s=P(w,-step,-d);
        b.Quad(slate,a,f,bend,tail);
        b.Quad(slate,tail,bend,r,s);
        b.Face(gable,a,tail,s);b.Face(gable,f,r,bend);
        b.Tube(41,60,tail-rot*Vector3.forward*.21f,bend+rot*Vector3.forward*.23f,.093f,.074f,5);
        b.Tube(6,62,a,f,.10f,.085f,5);
        b.Tube(6,60,s,r,.09f,.078f,5);
        int bands=style%2==0?6:4;
        for(int row=1;row<bands;row++){
            float t=row/(float)bands;
            b.Tube(75,61,Vector3.Lerp(a,tail,t)+Vector3.up*.033f,Vector3.Lerp(f,bend,t)+Vector3.up*.033f,.033f,.025f,4);
            b.Tube(75,61,Vector3.Lerp(s,tail,t)+Vector3.up*.032f,Vector3.Lerp(r,bend,t)+Vector3.up*.032f,.033f,.025f,4);
        }
    }
    static void KingdomWindow(SolvathMesh b,Vector3 at,Quaternion rot,float width,float height,int rock,int wood,int style,bool switchOpen,bool lit){
        Vector3 P(float x,float y,float z)=>at+rot*new Vector3(x,y,z);
        float h=height*.5f,w=width*.5f;
        b.Box(72,at,new Vector3(width*1.13f,height*.81f,.12f),rot);
        b.Face(72,P(-w,h*.79f,.063f),P(0,h*(style==4?1.65f:1.32f),.065f),P(w,h*.79f,.063f));
        b.Box(lit?67:12,P(0,-.043f,.079f),new Vector3(width*.69f,height*.65f,.046f),rot);
        if(lit)b.Box(74,P(-width*.12f,-height*.21f,.109f),new Vector3(width*.19f,height*.23f,.045f),rot);
        b.Box(wood,P(0,0,.115f),new Vector3(.073f,height*.72f,.063f),rot);
        b.Box(rock,P(0,-h*.83f,.098f),new Vector3(width*1.28f,.136f,.37f),rot);
        b.Tube(rock,61,P(-w-.05f,-h*.81f,.09f),P(-w-.04f,h*.82f,.09f),.071f,.063f,4);
        b.Tube(rock,61,P(w+.05f,-h*.81f,.09f),P(w+.04f,h*.82f,.09f),.071f,.063f,4);
        b.Tube(rock,63,P(-w,h*.80f,.10f),P(0,h*(style==4?1.65f:1.32f),.10f),.071f,.071f,4);
        b.Tube(rock,63,P(w,h*.80f,.10f),P(0,h*(style==4?1.65f:1.32f),.10f),.071f,.071f,4);
        if(style!=4&&style!=2){
            float sh=w*(switchOpen?.82f:.53f);
            for(int side=-1;side<=1;side+=2){
                Quaternion yaw=rot*Quaternion.Euler(0,switchOpen?side*29:side*12,side*1.6f);
                var cover=P(side*(w+sh*.67f),-.01f,.16f);
                b.Box(wood,cover,new Vector3(sh,height*.79f,.075f),yaw);
                b.Box(61,cover+rot*new Vector3(0,-height*.21f,.044f),new Vector3(sh*.91f,.073f,.054f),yaw);
                b.Box(75,cover+rot*new Vector3(0,height*.20f,.047f),new Vector3(sh*.94f,.055f,.042f),yaw);
            }
        }
    }
    static void KingdomPortal(SolvathMesh b,Vector3 at,Quaternion rot,float width,float height,int rock,int wood,int style){
        Vector3 P(float x,float y,float z)=>at+rot*new Vector3(x,y,z);
        float hw=width*.5f;
        b.Box(75,P(0,height*.43f,.03f),new Vector3(width,height*.86f,.124f),rot);
        b.Face(72,P(-hw,height*.84f,.11f),P(0,height,.11f),P(hw,height*.84f,.11f));
        b.Box(wood,P(0,height*.403f,.105f),new Vector3(width*.83f,height*.804f,.068f),rot);
        for(int i=-2;i<=2;i++)b.Box(41,P(i*width*.142f,height*.403f,.151f),new Vector3(.056f,height*.80f,.046f),rot);
        foreach(int side in new[]{-1,1}){
            b.Box(rock,P(side*(hw+.047f),height*.50f,.13f),new Vector3(.16f,height*.96f,.27f),rot);
            b.Tube(rock,63,P(side*(hw+.056f),height*.85f,.15f),P(0,height*1.08f,.17f),.105f,.088f,5);
        }
        b.Box(61,P(0,.081f,.16f),new Vector3(width*1.14f,.16f,.35f),rot);
        b.Box(67,P(width*.24f,height*.42f,.193f),new Vector3(.092f,.084f,.056f),rot);
        if(style==3)b.Box(75,P(-width*.12f,height*.69f,.159f),new Vector3(width*.37f,.29f,.075f),rot);
    }
    static void PaintKingdomVines(SolvathMesh b,Vector3 at,Quaternion turn,float grow,int seed){
        var rng=new System.Random(seed^5426);
        var old=at;
        for(int i=1;i<=10;i++){
            float t=i/10f,x=.29f*Mathf.Sin(i*.71f)+(float)(rng.NextDouble()-.5)*.39f;
            var q=at+turn*new Vector3(x,t*grow,.047f+Mathf.Abs(Mathf.Sin(t*7))*.075f);
            b.Tube(11,19,old,q,.039f,.026f,4);
            if(i%2==0||i%3==0){
                int side=i%3==0?-1:1;
                b.Gem(18,i%4==0?20:19,q+turn*new Vector3(side*.14f,-.068f,.034f),
                    new Vector3(.173f+.047f*t,.18f,.102f),i*.37f);
            }
            old=q;
        }
    }
 }
}
