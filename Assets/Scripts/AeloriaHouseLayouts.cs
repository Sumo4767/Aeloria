using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly int[] houseBookLeather={19,24,31,36,52,59,75,15};
    static int RoomVariation(int seed,int count)=>(int)((uint)seed%(uint)count);

    // Floor finish and work/bedding zones are derived from the room's occupied use,
    // not from the number of props. Meetings, storage and cookery get different plans.
    void LayHouseFloor(SolvathMesh b,HouseDoor d,float x,float z){
        bool paving=d.Use is HouseUse.Workshop or HouseUse.Hall or HouseUse.Archive;
        int columns=Mathf.CeilToInt(x*2/(paving?1.15f:.33f)),rows=Mathf.CeilToInt(z*2/(paving?1.17f:2.53f));
        float board=x*2/columns,course=z*2/rows;
        for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
            int pattern=RoomVariation(d.Seed+(i+5)*37+(j+3)*29+i*j*3,13);
            float stagger=paving?0:(i%2==0?-.25f:.25f)*course;
            float top=Mathf.Min(z,-z+(j+1)*course+stagger);
            float bottom=Mathf.Max(-z,-z+j*course+stagger);
            if(top-bottom<.045f)continue;
            int ink=paving?(pattern<2?54:pattern<5?62:HouseSwatchBase+4):
                pattern<2?69:pattern<4?HouseSwatchBase+7:HouseSwatchBase+6;
            HouseBox(b,ink,-x+(i+.5f)*board,.023f,(top+bottom)*.5f,board-.018f,.012f,top-bottom-.025f);
        }
        if(!paving){
            // Finish the narrow board ends at the walls rather than leaving them to float.
            for(int i=0;i<columns;i++){
                int end=i%2==0?1:-1;
                HouseBox(b,HouseSwatchBase+6,-x+(i+.5f)*board,.023f,end*(z-course*.125f),board-.018f,.012f,course*.25f-.025f);
            }
        }
    }

    void FurnishHousePlan(SolvathMesh b,HouseDoor d,float x,float z,int cloth){
        int side=RoomVariation(d.Seed,2)==0?1:-1;
        bool broad=x>=4.4f, longRoom=z>=4.6f;
        float aisle=Mathf.Max(.88f,Mathf.Min(1.48f,x*.26f));
        float sideBench=Mathf.Lerp(x-.84f,(x+aisle)*.50f,broad?.28f:.10f);
        int timber=RoomVariation(d.Seed>>2,3)==0?HouseSwatchBase+7:HouseSwatchBase+6;
        Vector3 B(float u,float h,float v)=>HouseAt(u,h,v);
        void Box(int ink,float u,float y,float v,float w,float h,float depth)=>HouseBox(b,ink,u,y,v,w,h,depth);
        void Solid(string name,float u,float y,float v,float w,float h,float depth)=>SolidRoomPiece(name,B(u,y,v),new Vector3(w,h,depth));
        void Case(float u,float v,int type){
            HouseShelf(b,u,v,type==1||type==3,d.Seed+(int)(v*13));
            if(type==2){
                Box(24,u,.61f,v,.21f,.15f,.9f);
                Box(69,u,.30f,v,.53f,.61f,1.53f);
                Box(26,u+.15f,.40f,v-.26f,.18f,.038f,.054f);
            }
            Solid("Furniture / shelving",u,1.32f,v,.47f,2.64f,1.65f);
        }
        void Bed(float u,float v,int extra=0){
            HouseBed(b,u,v,d.Seed+extra);
            Solid("Furniture / bedstead",u,.50f,v,1.45f,1f,2.67f);
            if(broad){
                float c=u+((u>0)?-.99f:.99f);
                Box(timber,c,.23f,v-1.10f,.49f,.47f,.54f);
                Box(26,c,.49f,v-1.13f,.21f,.12f,.17f);
                Solid("Furniture / bedside chest",c,.23f,v-1.10f,.47f,.46f,.53f);
            }
        }
        void Table(float u,float v,float w,float depth,int type){
            HouseTable(b,u,v,w,depth,type);
            Solid("Furniture / table",u,.48f,v,w,.96f,depth);
            if(depth<2){
                Solid("Furniture / stool",u,.27f,v+depth*.5f+.33f,.41f,.53f,.43f);
            }else{
                Solid("Furniture / benches",u+w*.5f+.25f,.29f,v,.29f,.51f,depth*.91f);
                Solid("Furniture / benches",u-w*.5f-.25f,.29f,v,.29f,.51f,depth*.91f);
            }
        }
        void Worktop(float u,float v,float w,float depth,int type){
            float top=type==1?.85f:1.01f;
            Box(timber,u,top,v,w,.15f,depth);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                Box(69,u+i*(w*.5f-.10f),top*.5f,v+j*(depth*.5f-.13f),.14f,top,.14f);
            Box(69,u,top*.55f,v,w-.13f,.09f,depth*.86f);
            for(int j=0;j<3;j++){
                float r=(j-1)*depth*.24f;
                if(type==1){
                    Box(8,u,top+.16f,v+r,w*.67f,.055f,.108f);
                    Box(25,u-.13f,top+.20f,v+r+.11f,.23f,.046f,.084f);
                }else if(type==2){
                    Box(26,u,top+.21f,v+r,.236f,.267f,.224f);
                    Box(24,u,top+.358f,v+r,.16f,.050f,.153f);
                }else{
                    Box(houseBookLeather[RoomVariation(d.Seed+j,8)],u,top+.155f,v+r,.40f,.095f,.28f);
                    Box(24,u,top+.16f,v+r+.11f,.34f,.06f,.024f);
                }
            }
            Solid("Furniture / work counter",u,top*.52f,v,w,top*1.04f,depth);
        }
        void Chest(float u,float v,int a){
            float w=.76f+a*.08f;
            Box(69,u,.30f,v,w,.58f,.66f);
            Box(timber,u,.63f,v,w+.11f,.15f,.76f);
            for(int i=-1;i<=1;i+=2){
                Box(8,u+i*.21f,.38f,v-.336f,.041f,.51f,.042f);
                Box(8,u+i*.21f,.712f,v,.041f,.042f,.72f);
            }
            Box(26,u,.50f,v-.36f,.13f,.14f,.06f);
            Solid("Furniture / storage chest",u,.34f,v,w+.10f,.70f,.75f);
        }
        void Barrel(float u,float v,bool small=false){
            float h=small?.67f:.98f,r=small?.24f:.34f;
            b.Tube(timber,69,B(u,0,v),B(u,h,v),r*.90f,r,8);
            b.Tube(8,8,B(u,h*.20f,v),B(u,h*.27f,v),r*1.03f,r*1.03f,8);
            b.Tube(8,8,B(u,h*.77f,v),B(u,h*.84f,v),r*1.04f,r*1.04f,8);
            Solid("Furniture / barrel",u,h*.50f,v,r*1.85f,h,r*1.85f);
        }
        void Forge(float u,float v){
            Box(54,u,.36f,v,1.28f,.72f,1.17f);
            Box(6,u,.727f,v,1.11f,.03f,.98f);
            Box(8,u,.78f,v,1.18f,.075f,.14f);
            for(int i=-1;i<=1;i++){
                b.Gem(47,25,B(u+i*.21f,.88f,v-.18f),new Vector3(.13f,.23f,.12f),.12f+i*.15f);
                Box(69,u+i*.29f,.19f,v-.82f,.23f,.17f,.34f);
            }
            Box(8,u,.73f,v-.98f,.71f,.18f,.45f);
            Box(timber,u,.34f,v-.98f,.40f,.61f,.41f);
            Solid("Furniture / forge",u,.45f,v,1.28f,.90f,1.17f);
            Solid("Furniture / anvil",u,.40f,v-.98f,.70f,.80f,.45f);
        }
        void Textile(float u,float v,float w,float depth){
            Box(29,u,.038f,v,w+.11f,.014f,depth+.14f);
            Box(cloth,u,.048f,v,w,.015f,depth);
            Box(24,u,.057f,v,w*.73f,.010f,depth*.82f);
            Box(cloth,u,.063f,v,w*.67f,.010f,depth*.74f);
        }
        void Screen(float u,float v){
            Box(69,u,1f,v,.09f,1.93f,1.13f);
            for(int i=-1;i<=1;i++)Box(cloth,u+.057f,1.01f,v+i*.31f,.05f,1.67f,.25f);
            Solid("Furniture / privacy screen",u,1.0f,v,.24f,1.94f,1.13f);
        }

        // A central lane connects threshold and hearth in every room. Side bays
        // partition by purpose. No bed, counter, crate, or bench is placed on the lane.
        float left=-sideBench*side,right=sideBench*side;
        float near=-z+1.16f,rear=z-1.48f;
        float middle=.12f+(RoomVariation(d.Seed>>3,4)-1.5f)*.26f;
        switch(d.Use){
          case HouseUse.Shop:
            Worktop(left,middle,1.08f,Mathf.Min(2.62f,z*.70f),2);
            Case(-side*(x-.56f),rear,2);
            Chest(right,near,0);
            Table(right,rear-.12f,1.09f,1.12f,1);
            if(longRoom)Barrel(right,middle-.95f,true);
            Textile(right,-.20f,1.20f,1.75f);
            break;
          case HouseUse.Workshop:
            Forge(left,rear+.09f);
            Worktop(right,middle,.93f,Mathf.Min(2.54f,z*.68f),1);
            Chest(left,near+.09f,1);
            Case(side*(x-.57f),rear,2);
            if(longRoom)Barrel(left,middle-.93f);
            break;
          case HouseUse.Inn:
            Worktop(left,middle,1.07f,Mathf.Min(2.95f,z*.71f),2);
            Barrel(left,near+.21f);
            Case(-side*(x-.54f),rear,0);
            Table(right,-z*.34f,1.15f,1.22f,0);
            Table(right,z*.48f,1.16f,1.12f,2);
            if(longRoom)Chest(right,near-.13f,0);
            Textile(right,0,1.51f,z*1.18f);
            break;
          case HouseUse.Archive:
            Case(left,rear,1);Case(right,rear,3);
            Case(left,near+.64f,3);
            if(longRoom)Case(-side*(x-.54f),middle,1);
            Table(right,-z*.33f,1.12f,1.26f,1);
            if(broad)Worktop(right,.56f,.75f,1.15f,0);
            Textile(0,0,1.54f,z*1.13f);
            break;
          case HouseUse.Hall:
            Table(left,middle,1.02f,Mathf.Min(3.87f,z*.95f),3);
            Table(right,middle,1.02f,Mathf.Min(3.87f,z*.95f),0);
            Chest(left,near,1);Case(right,rear,0);
            if(longRoom)Chest(right,near,0);
            Textile(0,0,1.47f,z*1.39f);
            break;
          default:
            Bed(left,z-1.64f);
            Table(right,middle,1.17f,1.13f,d.Seed%5);
            Case(right,rear+.26f,0);
            Chest(left,near,0);Barrel(right,near+.14f,true);
            if(broad&&longRoom)Screen(left+side*.45f,z-3.85f);
            Textile(right,middle,1.61f,2.0f);
            break;
        }
        Solid("Furniture / hearth",0,.51f,z-.69f,1.76f,1.02f,1.11f);
    }
 }
}
