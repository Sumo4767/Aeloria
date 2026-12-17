using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum HouseUse { Residence, Shop, Workshop, Inn, Archive, Hall }
    sealed class HouseDoor {
        public string Name; public Vector3 Entry; public Vector3 Outward; public Vector2 Size;
        public HouseUse Use; public int Seed;
    }
    const int HouseSwatchBase=100, HouseSwatchCount=8;
    static readonly int[] HousePigments={0x596779,0x9C927C,0x83584E,0x566A58,0x988468,0x675C75,0x755743,0xA48D74};
    static readonly Vector3 HousePocket=new(16000,12,-15500);
    readonly Dictionary<Vector2Int,List<HouseDoor>> houseStreetIndex=new();
    int houseDoorCount;
    HouseDoor activeHouseDoor;
    Transform houseRoom;
    Mesh houseRoomMesh;
    public int AeloriaEnterableBuildings=>houseDoorCount;
    static Vector2Int HouseCell(Vector3 p)=>new(Mathf.FloorToInt(p.x/16),Mathf.FloorToInt(p.z/16));
    static int HouseSurface(int seed,int style)=>HouseSwatchBase+((seed%5+style%6)%6);
    static bool InAeloriaHouseInteriorXZ(float x,float z)=>Mathf.Abs(x-HousePocket.x)<19&&Mathf.Abs(z-HousePocket.z)<19;
    static bool InAeloriaHouseInterior(Vector3 p)=>InAeloriaHouseInteriorXZ(p.x,p.z)&&p.y>8&&p.y<24;

    Material CreateHousingMaterial(int swatch){
        var shader=Resources.Load<Shader>("AeloriaHouseSurface");
        if(!shader||!shader.isSupported)shader=Resources.Load<Shader>("AeloriaWeatheredWorld");
        if(!shader||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Unlit");
        int kind=swatch-HouseSwatchBase,rgb=HousePigments[kind];
        var mat=new Material(shader){name="House surface / "+kind};
        mat.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
        if(mat.HasProperty("_Grain"))mat.SetFloat("_Grain",kind);
        return mat;
    }
    HouseUse HouseUsage(int seed,int ward,int style){
        if(style==4&&seed%3==0)return HouseUse.Archive;
        if(ward==1&&seed%3==1)return HouseUse.Shop;
        if(ward==4&&seed%4<2)return HouseUse.Workshop;
        if(seed%11==0)return HouseUse.Inn;
        if(seed%13==0)return HouseUse.Shop;
        return HouseUse.Residence;
    }
    static readonly string[] HouseLaneNames={"Vesper", "Candlewick", "Lantern", "Bellmantle", "Weavers"};
    string HouseStreetName(int seed,int ward,HouseUse use){
        var street=HouseLaneNames[Mathf.Clamp(ward,0,HouseLaneNames.Length-1)];
        string tag=use switch{HouseUse.Shop=>"shop",HouseUse.Workshop=>"workshop",HouseUse.Inn=>"inn",
            HouseUse.Archive=>"archive",HouseUse.Hall=>"hall",_=>"house"};
        return street+" "+tag+" "+(1+seed%899);
    }
    void RegisterAeloriaHouse(Vector3 door,Vector3 outward,Vector2 size,string title,HouseUse use,int seed){
        outward.y=0;if(outward.sqrMagnitude<.1f)outward=Vector3.back;outward.Normalize();
        // Lookup is kept to nearby street cells, not all of Solvath's houses on every Update.
        var entry=door+outward*.82f;
        var item=new HouseDoor{Name=title,Entry=entry,Outward=outward,Size=size,Use=use,Seed=seed};
        var key=HouseCell(entry);
        if(!houseStreetIndex.TryGetValue(key,out var rows))houseStreetIndex.Add(key,rows=new List<HouseDoor>());
        rows.Add(item);houseDoorCount++;
    }
    void ResetAeloriaHouseRegistry(){ResetAeloriaHouseRoom();houseStreetIndex.Clear();houseDoorCount=0;}
    void ResetAeloriaHouseRoom(){
        activeHouseDoor=null;
        Shader.SetGlobalVector("_AelHouseHearth",Vector4.zero);
        if(houseRoom){houseRoom.gameObject.SetActive(false);Destroy(houseRoom.gameObject);}
        if(houseRoomMesh){solvathResources.Remove(houseRoomMesh);Destroy(houseRoomMesh);}
        houseRoom=null;houseRoomMesh=null;
    }
    Vector3 AeloriaHouseSavePosition(Vector3 p)=>activeHouseDoor!=null&&InAeloriaHouseInterior(p)?activeHouseDoor.Entry:p;
    void CaptureAeloriaHouseTransition(Vector3 p){
        // Handles admin travel and death/return paths as well as using the front door again.
        if(activeHouseDoor!=null&&!InAeloriaHouseInterior(p))ResetAeloriaHouseRoom();
    }
    static Vector3 HouseAt(float x,float y,float z)=>HousePocket+new Vector3(x,y,z);
    static float HouseWidth(HouseDoor d)=>Mathf.Clamp(d.Size.x+1.3f,6.4f,15.5f);
    static float HouseDepth(HouseDoor d)=>Mathf.Clamp(d.Size.y+2.9f,7.2f,15.8f);
    bool TryAeloriaHouseContext(Vector3 point,bool pressed){
        if(screen!=Screen.Play)return false;
        if(activeHouseDoor!=null&&InAeloriaHouseInterior(point)){
            var threshold=HouseAt(0,0,-HouseDepth(activeHouseDoor)*.5f+.93f);
            if((point-threshold).sqrMagnitude>5.1f)return false;
            nearbyText=InteractHint("Return outside");
            if(pressed)LeaveAeloriaHouse();
            return true;
        }
        var cell=HouseCell(point);HouseDoor best=null;float distance=2.22f*2.22f;
        for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
            if(!houseStreetIndex.TryGetValue(cell+new Vector2Int(dx,dz),out var list))continue;
            foreach(var candidate in list){
                Vector3 delta=point-candidate.Entry;
                if(Mathf.Abs(delta.y)>1.4f||Vector3.Dot(delta,candidate.Outward)<-.48f)continue;
                float flat=delta.x*delta.x+delta.z*delta.z;
                if(flat>=distance)continue;
                best=candidate;distance=flat;
            }
        }
        if(best==null)return false;
        nearbyText=InteractHint("Enter "+best.Name);
        if(pressed)EnterAeloriaHouse(best);
        return true;
    }
    void EnterAeloriaHouse(HouseDoor door){
        if(HorseMounted&&!DismountAeloriaHorse()){StoryNote("Find level ground to park Bracken.");return;}
        ResetAeloriaHouseRoom();activeHouseDoor=door;BuildAeloriaHouseRoom(door);
        attack=dodge=0;moveVelocity=Vector3.zero;ResetDefense(false);ClearTetherArts();
        yaw=0;pitch=17;
        SetWalker(HouseAt(0,.11f,-HouseDepth(door)*.5f+1.75f));
        UpdateStoryCamera(true);
        StoryNote(door.Name);
    }
    void LeaveAeloriaHouse(){
        if(activeHouseDoor==null)return;
        var door=activeHouseDoor;var exit=door.Entry;
        // Use the real exterior floor at the threshold. The fallback is also on the authored porch.
        if(Physics.Raycast(exit+Vector3.up*1.15f,Vector3.down,out var hit,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.normal.y>.6f)
            exit=hit.point+Vector3.up*.11f;
        else exit+=Vector3.up*.11f;
        yaw=Quaternion.LookRotation(door.Outward).eulerAngles.y;pitch=13;moveVelocity=Vector3.zero;
        SetWalker(exit);UpdateStoryCamera(true);
    }
    void HouseBox(SolvathMesh b,int color,float x,float y,float z,float sx,float sy,float sz)=>
        b.Box(color,HouseAt(x,y,z),new Vector3(sx,sy,sz),Quaternion.identity);
    void SolidRoomPiece(string name,Vector3 p,Vector3 size){
        var stub=new GameObject(name);stub.transform.SetParent(houseRoom,false);stub.transform.position=p;
        stub.AddComponent<BoxCollider>().size=size;
    }
    void BuildAeloriaHouseRoom(HouseDoor d){
        var b=new SolvathMesh();houseRoom=SolObject("Furnished interior / "+d.Name).transform;
        float w=HouseWidth(d),l=HouseDepth(d),x=w*.5f,z=l*.5f;
        float h=d.Use==HouseUse.Hall||d.Use==HouseUse.Archive?6.1f:4.5f;
        int wall=HouseSurface(d.Seed,(int)d.Use),floor=HouseSwatchBase+6,beam=69,stone=54;
        HouseBox(b,floor,0,-.13f,0,w+.24f,.30f,l+.24f);
        HouseBox(b,wall,0,h*.5f,z,w+.22f,h,.27f);
        HouseBox(b,wall,0,h*.5f,-z,w+.22f,h,.27f);
        HouseBox(b,wall,-x,h*.5f,0,.27f,h,l+.24f);
        HouseBox(b,wall,x,h*.5f,0,.27f,h,l+.24f);
        HouseBox(b,HouseSwatchBase+7,0,h+.04f,0,w+.24f,.26f,l+.24f);
        SolidRoomPiece("Interior floor",HouseAt(0,-.135f,0),new Vector3(w+.18f,.30f,l+.18f));
        SolidRoomPiece("Interior north wall",HouseAt(0,h*.5f,z),new Vector3(w+.3f,h,.34f));
        SolidRoomPiece("Interior south wall",HouseAt(0,h*.5f,-z),new Vector3(w+.3f,h,.34f));
        SolidRoomPiece("Interior west wall",HouseAt(-x,h*.5f,0),new Vector3(.34f,h,l+.35f));
        SolidRoomPiece("Interior east wall",HouseAt(x,h*.5f,0),new Vector3(.34f,h,l+.35f));
        for(int side=-1;side<=1;side+=2){
            HouseBox(b,beam,side*(x-.155f),.20f,0,.10f,.30f,l-.19f);
            HouseBox(b,beam,side*(x-.22f),h-1.3f,0,.25f,.22f,l-.18f);
            for(int j=0;j<3;j++){
                HouseBox(b,beam,side*(x-.19f),1.7f,-z+.80f+j*(l-1.6f)*.5f,.23f,3.21f,.24f);
                HouseBox(b,beam,0,h-1.05f,-z+.8f+j*(l-1.6f)*.5f,w-.13f,.25f,.265f);
            }
        }
        int threads=d.Seed%2==0?37:21;
        if(d.Use==HouseUse.Workshop)threads=59;
        HouseBox(b,threads,0,.030f,.3f,1.82f,.025f,l*.56f);
        HouseBox(b,29,0,.047f,.3f,1.59f,.013f,l*.51f);
        HouseBox(b,threads,0,.054f,.3f,1.43f,.012f,l*.49f);
        for(int i=-2;i<=2;i++)HouseBox(b,26,0,.061f,.3f+i*l*.072f,1.21f,.013f,.026f);

        // Visible inner door, jamb and latch; it is also the physical return interactable.
        HouseBox(b,69,0,1.12f,-z+.18f,1.49f,2.23f,.18f);
        HouseBox(b,24,0,1.11f,-z+.29f,1.20f,2.01f,.072f);
        for(int k=-1;k<=1;k++)HouseBox(b,29,k*.31f,1.1f,-z+.333f,.048f,1.98f,.026f);
        HouseBox(b,26,.39f,1.16f,-z+.362f,.091f,.09f,.11f);

        // Deep casements and a hearth: all visible light sources read as candles or fire, not modern bulbs.
        for(int i=-1;i<=1;i+=2){
            float wx=i*x*.54f;
            HouseBox(b,stone,wx,2.06f,z-.18f,1.35f,1.72f,.25f);
            HouseBox(b,13,wx,2.13f,z-.318f,1.08f,1.35f,.058f);
            for(int j=-1;j<=1;j+=2)HouseBox(b,11,wx+j*.26f,2.13f,z-.362f,.043f,1.36f,.042f);
            HouseBox(b,beam,wx,1.47f,z-.41f,1.46f,.19f,.46f);
            HouseBox(b,67,wx,2.47f,z-.362f,1.04f,.039f,.04f);
            float glass=z-.35f;
            for(int v=0;v<7;v++){
                float t=v/6f, wing=Mathf.Lerp(.61f,.07f,t), y=2.88f+t*.48f;
                HouseBox(b,62,wx-wing,y,glass,.16f,.103f,.16f);
                HouseBox(b,62,wx+wing,y,glass,.16f,.103f,.16f);
                HouseBox(b,13,wx,y-.015f,glass-.02f,wing*1.59f,.095f,.072f);
            }
            HouseBox(b,69,wx,1.33f,z-.30f,1.12f,.10f,.26f);
            HouseBox(b,26,wx+.42f,1.64f,z-.48f,.15f,.20f,.18f);
        }
        HouseBox(b,54,0,.82f,z-.42f,1.75f,1.63f,.75f);
        HouseBox(b,6,0,.53f,z-.826f,1.22f,.89f,.09f);
        HouseBox(b,62,0,1.28f,z-.79f,1.87f,.23f,.51f);
        HouseBox(b,HouseSwatchBase+4,0,2.73f,z-.25f,1.31f,2.58f,.30f);
        for(int i=0;i<5;i++){
            float width=1.31f-i*.16f,y=3.55f+i*.157f;
            HouseBox(b,54,0,y,z-.41f,width,.135f,.18f);
            HouseBox(b,62,0,y+.072f,z-.43f,width,.031f,.21f);
        }
        for(int side=-1;side<=1;side+=2){
            HouseBox(b,62,side*.78f,.75f,z-.91f,.22f,1.23f,.27f);
            HouseBox(b,HouseSwatchBase+6,side*.26f,.24f,z-1.03f,.45f,.12f,.19f);
            HouseBox(b,69,side*.195f,.18f,z-1.04f,.62f,.105f,.14f);
            HouseBox(b,54,side*.75f,.11f,z-1.16f,.53f,.17f,.51f);
            b.Gem(26,74,HouseAt(side*.64f,1.59f,z-.89f),new Vector3(.041f,.093f,.041f),.1f);
        }
        HouseBox(b,69,0,2.82f,z-.475f,.92f,.13f,.14f);
        HouseBox(b,threads,0,2.28f,z-.56f,.70f,1.07f,.061f);
        HouseBox(b,24,0,2.25f,z-.599f,.055f,.51f,.027f);
        HouseBox(b,24,0,2.38f,z-.604f,.31f,.055f,.022f);
        for(int i=-2;i<=2;i++)HouseBox(b,24,i*.14f,1.75f,z-.60f,.046f,.096f,.030f);
        b.Gem(47,25,HouseAt(-.26f,.36f,z-.90f),new Vector3(.148f,.45f,.113f),.4f);
        b.Gem(23,74,HouseAt(.17f,.37f,z-.89f),new Vector3(.194f,.41f,.145f),.7f);

        // Wall hangings and storage stay away from the door and center aisle.
        float hang=z*.10f;
        for(int side=-1;side<=1;side+=2){
            float u=side*(x-.235f);
            HouseBox(b,69,u,2.91f,hang,.14f,.12f,1.84f);
            HouseBox(b,side<0?threads:36,u-side*.055f,2.04f,hang,.09f,1.76f,1.58f);
            HouseBox(b,24,u-side*.111f,1.26f,hang,.035f,.075f,1.42f);
            for(int k=-3;k<=3;k++){
                HouseBox(b,24,u-side*.115f,2.22f-Mathf.Abs(k)*.135f,hang+k*.165f,.035f,.072f,.109f);
                HouseBox(b,24,u-side*.115f,1.76f+Mathf.Abs(k)*.135f,hang+k*.165f,.035f,.072f,.109f);
            }
            HouseBox(b,69,u-side*.44f,.32f,-z+.95f,.69f,.62f,.67f);
            HouseBox(b,HouseSwatchBase+6,u-side*.44f,.635f,-z+.95f,.78f,.13f,.76f);
        }
        float lx=-x+1.02f,rx=x-1.04f,fz=z-1.54f;
        switch(d.Use){
            case HouseUse.Shop:
                HouseCounter(b,lx+.45f,.57f,1.03f,1.4f,2.85f);
                HouseShelf(b,lx-.43f,fz,true,d.Seed);
                HouseTable(b,rx-.33f,-z+2.1f,1.18f,.97f,1);
                break;
            case HouseUse.Workshop:
                HouseCounter(b,lx+.36f,.65f,1.45f,1.28f,2.66f);
                HouseShelf(b,lx-.45f,fz,false,d.Seed);
                HouseBox(b,8,rx-.2f,.60f,z*.31f,1.13f,.24f,.62f);
                HouseBox(b,69,rx-.2f,.25f,z*.31f,.59f,.62f,.55f);
                HouseBed(b,rx,-z*.24f,d.Seed);
                break;
            case HouseUse.Inn:
                HouseCounter(b,lx+.41f,.56f,z*.43f,1.1f,2.67f);
                HouseShelf(b,lx-.45f,fz,false,d.Seed);
                HouseTable(b,rx-.31f,-z*.39f,1.32f,1.41f,2);
                HouseTable(b,rx-.31f,z*.42f,1.34f,1.39f,3);
                break;
            case HouseUse.Archive:
                HouseShelf(b,lx-.43f,fz,true,d.Seed);
                HouseShelf(b,rx+.44f,fz,true,d.Seed+13);
                HouseTable(b,rx-.31f,-z*.3f,1.34f,1.68f,1);
                HouseTable(b,lx+.28f,0,.92f,1.35f,4);
                break;
            case HouseUse.Hall:
                HouseTable(b,lx+.43f,0,1.26f,4.18f,3);
                HouseTable(b,rx-.43f,0,1.26f,4.18f,3);
                HouseShelf(b,rx+.3f,fz,false,d.Seed);
                break;
            default:
                HouseBed(b,lx,fz-1.2f,d.Seed);
                HouseShelf(b,lx-.39f,-z*.46f,false,d.Seed);
                HouseTable(b,rx-.23f,z*.31f,1.39f,1.49f,d.Seed%5);
                HouseBox(b,75,rx,-.00f,-z*.51f,.91f,.54f,.56f);
                HouseBox(b,24,rx,.285f,-z*.51f,.99f,.11f,.66f);
                break;
        }
        var mesh=SolRender("House furniture, hearth and surface detail",b);
        mesh.SetParent(houseRoom,true);houseRoomMesh=mesh.GetComponent<MeshFilter>().sharedMesh;
        var light=new GameObject("Hearth fire / amber practical").AddComponent<Light>();
        light.transform.SetParent(houseRoom,false);light.transform.position=HouseAt(0,.8f,z-1.18f);
        var hearth=light.transform.position;
        Shader.SetGlobalVector("_AelHouseHearth",new Vector4(hearth.x,hearth.y,hearth.z,1));
        light.type=LightType.Point;light.shadows=LightShadows.None;light.range=5.8f;light.color=new Color(1f,.59f,.30f);light.intensity=2.35f;
        Physics.SyncTransforms();
    }
    void HouseBed(SolvathMesh b,float x,float z,int seed){
        HouseBox(b,69,x,.31f,z,1.46f,.35f,2.67f);
        HouseBox(b,26,x,.55f,z,1.34f,.23f,2.52f);
        int cloth=seed%2==0?36:19;
        HouseBox(b,cloth,x,.71f,z+.08f,1.41f,.12f,1.62f);
        HouseBox(b,24,x,.781f,z+.62f,1.35f,.041f,.114f);
        HouseBox(b,27,x,.73f,z-.91f,.99f,.16f,.53f);
        HouseBox(b,69,x,.77f,z-1.26f,1.54f,1.05f,.17f);
    }
    void HouseCounter(SolvathMesh b,float x,float table,float z,float sx,float sz){
        HouseBox(b,69,x,table*.54f,z,sx-.20f,table,sz-.19f);
        HouseBox(b,HouseSwatchBase+6,x,table+.13f,z,sx,.185f,sz);
        for(int i=-2;i<=2;i++){
            HouseBox(b,i%2==0?25:26,x+.24f,table+.306f,z+i*sz*.158f,.192f,.15f,.23f);
            HouseBox(b,29,x-.16f,table+.295f,z+i*sz*.17f,.144f,.14f,.155f);
        }
    }
    void HouseShelf(SolvathMesh b,float x,float z,bool books,int seed){
        for(int a=-1;a<=1;a+=2)HouseBox(b,69,x,1.38f,z+a*.79f,.34f,2.63f,.11f);
        for(int i=0;i<4;i++){
            float y=.36f+i*.53f;
            HouseBox(b,69,x,y,z,.47f,.092f,1.63f);
            for(int j=0;j<7;j++)if((seed+j*7+i*3)%5!=1){
                float h=.14f+((seed+j+i)%4)*.063f;
                int ink=new[]{36,19,31,75,24,59,52,15}[(seed+i*2+j)%8];
                HouseBox(b,ink,x,y+.056f+h*.5f,z+(j-3)*.174f,books?.16f:.23f,h,books?.115f:.154f);
            }
        }
    }
    void HouseTable(SolvathMesh b,float x,float z,float w,float l,int variant){
        HouseBox(b,HouseSwatchBase+6,x,.85f,z,w,.139f,l);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
            HouseBox(b,69,x+i*w*.39f,.41f,z+j*l*.42f,.106f,.79f,.102f);
        if(variant%2==0){
            HouseBox(b,24,x+.16f,.969f,z+.11f,.34f,.11f,.31f);
            HouseBox(b,26,x+.16f,1.025f,z+.11f,.23f,.023f,.20f);
        }else {
            HouseBox(b,59,x+.21f,.952f,z+.13f,.31f,.046f,.43f);
            HouseBox(b,32,x+.21f,.979f,z+.13f,.277f,.017f,.348f);
        }
        HouseBox(b,26,x-.2f,.977f,z-.24f,.13f,.13f,.12f);
        b.Gem(24,74,HouseAt(x-.2f,1.18f,z-.24f),new Vector3(.034f,.078f,.033f),.1f);
        if(l>2){
            for(int i=-1;i<=1;i+=2)HouseBox(b,69,x+i*(w*.5f+.25f),.39f,z,.28f,.16f,l*.91f);
        }else HouseBox(b,69,x,.33f,z+l*.5f+.33f,.41f,.19f,.43f);
    }
 }
}
