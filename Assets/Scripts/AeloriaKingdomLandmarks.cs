using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    void BuildKingdomStreets(){
        for(int way=0;way<kingdomRoads.Length;way++){
            var road=kingdomRoads[way];
            var mesh=new SolvathMesh();
            var rng=new System.Random(91907+way*163);
            float R(float min,float max)=>(float)(min+(max-min)*rng.NextDouble());
            Vector3[] prior=null;
            for(int i=0;i<road.Path.Length;i++){
                var v=road.Path[i];
                var along=(road.Path[Mathf.Min(i+1,road.Path.Length-1)]-road.Path[Mathf.Max(0,i-1)]).normalized;
                var lateral=new Vector2(along.y,-along.x);
                var row=new Vector3[7];
                if(KingdomOldWard(v.x,v.y)){prior=null;continue;}
                for(int k=0;k<7;k++){
                    float trim=k==0||k==6?.16f*Mathf.Sin(i*1.48f+k):0;
                    var p=v+lateral*(road.Width*(k/6f-.5f)+trim);
                    row[k]=KingdomWorld(p,SolvathKingdomFloor(p.x,p.y)+.073f);
                }
                if(prior!=null){
                    for(int side=0;side<6;side++){
                        int swatch=side==0||side==5?55:(i*5+side*3+way)%12==0?73:(i+side+way)%4==0?60:61;
                        mesh.Quad(swatch,prior[side],row[side],row[side+1],prior[side+1]);
                    }
                    int count=i%4==0?7:i%3==1?5:3;
                    for(int f=0;f<count;f++){
                        var k=v+lateral*R(-road.Width*.395f,road.Width*.395f)+along*R(-1.14f,.69f);
                        if(KingdomOldWard(k.x,k.y))continue;
                        var at=KingdomWorld(k,SolvathKingdomFloor(k.x,k.y)+.092f);
                        SolFlagstone(mesh,at,R(.23f,.72f),R(.22f,.76f),Mathf.Atan2(along.x,along.y)*Mathf.Rad2Deg+R(-18,19),i+f+way);
                    }
                }
                if(i%7==3&&way%4!=3){
                    var verge=v+lateral*(road.Width*.5f+.19f)*(i%2==0?1:-1);
                    if(!KingdomOldWard(verge.x,verge.y)&&KingdomRoadMargin(verge)>-.02f){
                        var at=KingdomWorld(verge,SolvathKingdomFloor(verge.x,verge.y)+.05f);
                        SolAddSprite(at,R(.57f,1.06f),R(.31f,.79f),i%4==0?18:7);
                        if(i%14==3&&way%2==0)SolLanternOnFooting(mesh,at);
                    }
                }
                if(i%12==7&&way<10){
                    var a=v+lateral*(road.Width*.5f+1.03f);
                    var c=v-lateral*(road.Width*.5f+1.15f)+along*1.53f;
                    float y=SolvathKingdomFloor(v.x,v.y)+5.36f;
                    Vector3 left=KingdomWorld(a,y),right=KingdomWorld(c,y+.57f);
                    var dip=Vector3.Lerp(left,right,.52f)-Vector3.up*.34f;
                    mesh.Tube(6,41,left,dip,.035f,.029f,4);
                    mesh.Tube(6,41,dip,right,.028f,.028f,4);
                    for(int flag=1;flag<=4;flag++){
                        var top=flag<3?Vector3.Lerp(left,dip,flag*.33f):Vector3.Lerp(dip,right,(flag-2)*.34f);
                        mesh.Quad((way+flag)%4==0?35:(way+flag)%3==0?50:48,top,top+Vector3.down*.49f,
                            top+Vector3.down*.51f+Vector3.right*.37f,top+Vector3.right*.38f);
                    }
                }
                prior=row;
            }
            if(mesh.vertices.Count>0)SolRender(road.Name+" / irregular pavers, gutters and guild cloth",mesh);
        }
        BuildKingdomStairFlight("Vesper's nine rises",kingdomRoads[11].Path,8.4f,3.7f,-1.55f);
        BuildKingdomStairFlight("Stair of Bells shortcut",kingdomRoads[15].Path,4.4f,4.2f,-1.55f);
        var b=new SolvathMesh();
        KingdomApproachGate(b,new Vector2(-36,18),Quaternion.Euler(0,-90,0),4.66f,7.6f);
        KingdomApproachGate(b,new Vector2(36,18),Quaternion.Euler(0,90,0),4.66f,7.4f);
        KingdomApproachGate(b,new Vector2(11,42),Quaternion.identity,4.6f,8.6f);
        KingdomApproachGate(b,new Vector2(-12,-34),Quaternion.Euler(0,180,0),4.63f,7.1f);
        KingdomApproachGate(b,new Vector2(17,-34),Quaternion.Euler(0,180,0),4.68f,7.32f);
        KingdomStreetMarker(b,new Vector2(-44.8f,14.6f),"VESPER STEPS",-54);
        KingdomStreetMarker(b,new Vector2(47.9f,14.5f),"CANDLEWICK",65);
        KingdomStreetMarker(b,new Vector2(14.8f,52.3f),"LANTERN TERRACE",0);
        KingdomStreetMarker(b,new Vector2(14.8f,114.65f),"BELLMANTLE",14);
        KingdomStreetMarker(b,new Vector2(-39.2f,-65.8f),"WEAVERS",-16);
        KingdomStreetMarker(b,new Vector2(5.45f,202.3f),"CROWN COURT",0);
        KingdomPocket(b,new Vector2(-89.2f,33.0f),0);
        KingdomPocket(b,new Vector2(80.5f,54.6f),1);
        KingdomPocket(b,new Vector2(-40.9f,111.5f),2);
        KingdomPocket(b,new Vector2(32.5f,164.5f),3);
        SolRender("Solvath / worn stone gates, named squares and district signs",b);
    }
    void KingdomPocket(SolvathMesh b,Vector2 p,int n){
        if(KingdomRoadMargin(p)<1.7f)return;
        float y=SolvathKingdomFloor(p.x,p.y);
        var at=KingdomWorld(p,y);
        Quaternion q=Quaternion.Euler(0,n*54,0);
        if(n%3==0){
            b.Tube(61,63,at,at+Vector3.up*.57f,1.09f,1.18f,11);
            b.Disc(13,at+Vector3.up*.59f,.91f,.91f,12);
            b.Tube(60,64,at+Vector3.up*.6f,at+Vector3.up*1.88f,.24f,.27f,8);
            b.Gem(64,74,at+Vector3.up*1.85f,new Vector3(.29f,.43f,.28f),n);
        }else{
            b.Box(60,at+Vector3.up*.33f,new Vector3(2.51f,.65f,1.1f),q);
            b.Box(19,at+Vector3.up*.65f,new Vector3(2.23f,.12f,.91f),q);
            SolAddSprite(at+Vector3.up*.71f,2.27f,1.06f,18);
        }
        var lampOffset=q*new Vector3(1.87f,0,1.04f);
        var lamp=p+new Vector2(lampOffset.x,lampOffset.z);
        SolLanternOnFooting(b,KingdomWorld(lamp,SolvathKingdomFloor(lamp.x,lamp.y)));
        if(n==0||n==3)SolLight("Warm low window at the Solvath climb",at+Vector3.up*1.9f,new Color(.96f,.56f,.29f),2.05f,6.7f,decorative:true);
    }
    void KingdomStreetMarker(SolvathMesh b,Vector2 p,string text,float yaw){
        var turn=Quaternion.Euler(0,yaw,0);
        var pose=KingdomWorld(p,SolvathKingdomFloor(p.x,p.y));
        b.Tube(60,62,pose-Vector3.up*.08f,pose+Vector3.up*1.71f,.112f,.091f,5);
        b.Tube(61,64,pose+Vector3.up*1.57f,pose+Vector3.up*1.69f,.14f,.116f,5);
        b.Gem(63,74,pose+Vector3.up*1.79f,new Vector3(.16f,.25f,.14f));
        BuildWildlandsPlate(b,pose+Vector3.up*1.43f,turn,text);
    }
    void BuildKingdomStairFlight(string label,Vector2[] path,float trimStart,float trimEnd,float offset){
        var art=new SolvathMesh();
        float total=0;
        for(int i=1;i<path.Length;i++)total+=Vector2.Distance(path[i-1],path[i]);
        Vector2 Along(float distance){
            for(int i=1;i<path.Length;i++){
                float segment=Vector2.Distance(path[i-1],path[i]);
                if(distance<segment)return Vector2.Lerp(path[i-1],path[i],distance/Mathf.Max(.001f,segment));
                distance-=segment;
            }
            return path[path.Length-1];
        }
        float length=total-trimStart-trimEnd;
        if(length<1f)return;
        int steps=Mathf.CeilToInt(length/.60f);
        const float width=1.46f;
        float dd=length/steps;
        for(int i=0;i<steps;i++){
            var near=Along(trimStart+i*dd);var far=Along(trimStart+(i+1)*dd);
            var axis=(far-near).normalized;
            var side=new Vector2(axis.y,-axis.x)*offset;
            near+=side;far+=side;
            var p=(near+far)*.5f;
            var turn=Quaternion.LookRotation(new Vector3(axis.x,0,axis.y));
            float top=Mathf.Max(SolvathKingdomFloor(near.x,near.y),SolvathKingdomFloor(far.x,far.y))+.093f;
            var c=KingdomWorld(p,top-.22f);
            art.Box(i%4==0?73:62,c,new Vector3(width,.44f,dd+.026f),turn);
            art.Box(63,KingdomWorld(near,top-.012f),new Vector3(width+.07f,.057f,.076f),turn);
            SolidKingdom(label+" / stair riser",c,new Vector3(width,.44f,dd+.018f),turn);
        }
        SolRender(label+" / separate steps and neighboring smooth ramp",art);
    }
    void KingdomApproachGate(SolvathMesh b,Vector2 p,Quaternion rot,float half,float rise){
        var at=KingdomWorld(p,SolvathKingdomFloor(p.x,p.y));
        Vector3 M(float x,float y,float z=0)=>at+rot*new Vector3(x,y,z);
        for(int side=-1;side<=1;side+=2){
            float x=side*(half+.14f);
            for(int brick=0;brick<10;brick++)
                b.Box(brick%4==1?64:61,M(x,brick*.535f+.26f),new Vector3(1.05f-(brick%2)*.065f,.515f,1.37f),rot);
            var prev=M(x,4.84f);
            for(int i=1;i<=8;i++){
                float t=i/8f;
                var next=M(x*(1-t*t),Mathf.Lerp(4.84f,rise,t));
                b.Tube(i%2==0?61:62,63,prev,next,.41f,.35f,5);
                b.Tube(60,63,prev+rot*Vector3.forward*.38f,next+rot*Vector3.forward*.38f,.14f,.124f,5);
                prev=next;
            }
            var p0=M(side*(half-1.31f),.04f,.15f);
            p0.y=SolvathKingdomFloor(p0.x-CivicOrigin.x,p0.z-CivicOrigin.z);
            SolLanternOnFooting(b,p0);
        }
        b.Gem(63,67,M(0,rise+.14f,.28f),new Vector3(.36f,.58f,.27f));
    }

    void BuildKingdomCastle(){
        var b=new SolvathMesh();
        float z=215;
        float crown=SolvathKingdomFloor(0,z);
        var center=CivicAt(0,z,crown);
        Vector3 M(float x,float y,float a)=>center+new Vector3(x,y,a);
        // Cold, heavily stepped, original silhouette. Offset the keep and bell crowns so the
        // view remains asymmetrical even before climbing into the open forecourt.
        KingdomTower(b,M(-17.3f,0,1.7f),7.6f,30.4f,13.1f,4,62);
        KingdomTower(b,M(16.1f,0,4.0f),6.85f,26.8f,11.3f,8,61);
        KingdomTower(b,M(-25.6f,0,17.4f),6.2f,33.5f,12.7f,-4,60);
        KingdomTower(b,M(9.0f,0,20.5f),7.78f,38.2f,17.1f,1,61);
        KingdomTower(b,M(-5.2f,0,21.4f),5.31f,44.4f,15.9f,6,63);
        KingdomTower(b,M(25.9f,0,16.0f),5.6f,29.0f,10.6f,13,60);
        KingdomTower(b,M(35.9f,-4,8.5f),4.7f,21.5f,9.7f,-4,62);
        KingdomTower(b,M(-38.9f,-3,10.9f),5.4f,23.2f,11.8f,1,60);
        b.Box(61,M(3.96f,12.5f,17.7f),new Vector3(19.6f,25.2f,12.7f),Quaternion.identity);
        b.Box(62,M(3.81f,25.4f,17.75f),new Vector3(20.4f,.54f,13.04f),Quaternion.identity);
        KingdomRoof(b,Quaternion.Euler(0,90,0),M(3.6f,25.7f,18.16f),6.62f,10.58f,9.4f,-.55f,.38f,75,61,1);
        for(int j=-2;j<=2;j++)
            KingdomWindow(b,M(j*3.17f+3.4f,14.6f,11.18f),Quaternion.Euler(0,180,0),1.14f,3.7f,62,41,4,true,j%2==0);
        // Gate structures, never spanning the route below the pointed arch's spring line.
        float fz=-5.1f;
        var gate=new Vector2(-.37f,z+fz);
        KingdomApproachGate(b,gate,Quaternion.identity,4.8f,13.1f);
        for(int side=-1;side<=1;side+=2){
            float x=side*11.05f;
            b.Box(62,M(x,3.37f,fz),new Vector3(12.4f,6.68f,3.24f),Quaternion.identity);
            b.Box(64,M(x,6.89f,fz),new Vector3(12.72f,.53f,3.59f),Quaternion.identity);
            SolidKingdom("Crown gate / open beside the forecourt opening",M(x,3.32f,fz),new Vector3(12.39f,6.75f,3.22f),Quaternion.identity);
            for(int j=0;j<4;j++)
                b.Box(j%2==0?60:61,M(side*(6.21f+j*3.27f),7.47f,fz+.1f),new Vector3(1.11f,1.27f,2.86f),Quaternion.identity);
            var lamp=CivicAt(side*3.79f,z+fz-2.39f,SolvathKingdomFloor(side*3.79f,z+fz-2.39f));
            SolLanternOnFooting(b,lamp);
            SolLight("Crown gate / lamplight under the vault",lamp+Vector3.up*2.8f,new Color(1,.56f,.32f),2.7f,8.1f,decorative:true);
            RegisterCivicPractical(lamp+Vector3.up*1.83f,Vector3.zero,new Color(1,.61f,.29f),5.05f,1.55f);
        }
        float rear=233.1f;
        SolidKingdom("Crown court / closed rear building",CivicAt(0,rear,crown+4.6f),new Vector3(19.4f,9.18f,2.37f),Quaternion.identity);
        b.Box(61,CivicAt(0,rear,crown+4.58f),new Vector3(19.6f,9.16f,2.38f),Quaternion.identity);
        KingdomPortal(b,CivicAt(.62f,rear-1.25f,crown+.081f),Quaternion.Euler(0,180,0),3.61f,5.4f,63,6,4);
        foreach(int side in new[]{-1,1}){
            var court=new Vector2(side*6.02f,224);
            var at=KingdomWorld(court,SolvathKingdomFloor(court.x,court.y));
            b.Box(63,at+Vector3.up*.39f,new Vector3(2.8f,.69f,1.36f),Quaternion.identity);
            SolAddSprite(at+Vector3.up*.65f,2.03f,1.17f,18);
            b.Box(62,M(side*28.4f,3.03f,14.47f),new Vector3(13.2f,6.83f,26.54f),Quaternion.Euler(0,side*13,0));
            b.Box(60,M(side*32.1f,5.77f,17.5f),new Vector3(7.1f,.52f,19.4f),Quaternion.Euler(0,side*16,0));
        }
        SolRender("Crown Keep / open forecourt and distant Gothic silhouette",b);
    }
    static void KingdomTower(SolvathMesh b,Vector3 at,float radius,float h,float spire,int tilt,int ink){
        Vector3 a=at+Vector3.up*.12f;
        Vector3 shoulder=at+new Vector3(tilt*.035f,h*.53f,tilt*-.029f);
        Vector3 crown=at+new Vector3(tilt*.050f,h,tilt*-.037f);
        b.Tube(60,ink,a,shoulder,radius,radius*.827f,8);
        b.Tube(ink,63,shoulder,crown,radius*.827f,radius*.70f,8);
        foreach(float y in new[]{.18f,.55f,.79f,.97f}){
            var deck=Vector3.LerpUnclamped(a,crown,y);
            float r=Mathf.Lerp(radius,radius*.70f,y)*1.022f;
            b.Tube(60,64,deck,deck+Vector3.up*.37f,r,r*.985f,8);
        }
        b.Tube(75,76,crown,crown+new Vector3(tilt*.095f,spire,.11f),radius*.755f,.088f,8);
        var point=crown+new Vector3(tilt*.095f,spire,.11f);
        b.Tube(41,63,point,point+Vector3.up*2.26f,.105f,.055f,5);
        b.Gem(60,67,point+Vector3.up*2.29f,new Vector3(.15f,.33f,.14f),.32f);
        for(int floor=1;floor<5;floor++){
            float y=h*floor*.182f,rr=Mathf.Lerp(radius,radius*.70f,y/h);
            for(int wall=0;wall<8;wall++){
                if((wall+floor+tilt)%3==0)continue;
                float t=(wall+.5f)*Mathf.PI*.25f;
                Vector3 dir=new(Mathf.Cos(t),0,Mathf.Sin(t));
                var v=at+new Vector3(tilt*.045f*y/h,y,0)+dir*(rr*.951f);
                Quaternion turn=Quaternion.LookRotation(dir);
                KingdomWindow(b,v,turn,1.02f,2.08f,61,41,4,false,(wall+floor)%6==1);
            }
        }
    }
 }
}
