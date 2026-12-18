using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float ApexDeckY = 28, ApexWest = 150, ApexEast = 240, ApexSouth = 54, ApexNorth = 132;
        bool veridiaApexBuilt;

        public static Rect ApexBounds => Rect.MinMaxRect(IronDockFloor.x+ApexWest,IronDockFloor.z+ApexSouth,
            IronDockFloor.x+ApexEast,IronDockFloor.z+ApexNorth);
        public static Vector3 ApexEntry => GildedApexWorld(155,82);
        public static Vector3 GildedApexWorld(float x,float z) => IronDockFloor+new Vector3(x,ApexDeckY+.13f,z);
        public static float ApexFloor(float x,float z) => IronDockFloor.y+ApexDeckY;
        static Vector3 ApexLocal(float x,float z) => new Vector3(x,ApexDeckY,z);

        static bool InVeridiaApex(Vector3 p)
        {
            var v=p-IronDockFloor;
            return v.x>=ApexWest-3&&v.x<=ApexEast+3&&v.z>=ApexSouth-3&&v.z<=ApexNorth+3&&v.y>7&&v.y<58;
        }

        public static bool TryApexSurface(Vector3 p,out Vector3 grounded)
        {
            grounded=p;
            var v=p-IronDockFloor;
            if(v.x<ApexWest||v.x>ApexEast||v.z<ApexSouth||v.z>ApexNorth||
                v.y<ApexDeckY-.75f||v.y>ApexDeckY+4.0f)return false;
            grounded=GildedApexWorld(Mathf.Clamp(v.x,ApexWest+.45f,ApexEast-.45f),
                Mathf.Clamp(v.z,ApexSouth+.45f,ApexNorth-.45f));
            return true;
        }

        void BuildVeridiaApex()
        {
            if(veridiaApexBuilt||!veridiaIronDockRoot)return;
            veridiaApexBuilt=true;
            BuildApexDeck();
            BuildApexObservatory();
            BuildApexBoardroom();
            BuildApexAirshipDock();
            BuildApexStreetDetail();
        }

        void BuildApexStreetDetail()
        {
            var b=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>ApexLocal(x,z)+Vector3.up*y;
            // Thin gilded filigree above the lane; the paired feet sit beyond the walking line.
            foreach(float x in new[]{160f,185f,199f}){
                foreach(int side in new[]{-1,1}){
                    float z=82+side*5.15f;
                    VeridiaPier(b,P(x,0,z),4.25f,.38f);
                    VeridiaTubeBrace(b,P(x,3.04f,z),P(x,5.42f,82+side*3.38f),.15f);
                    b.Tube(ViCopper,ViRim,P(x,4.25f,z),P(x,6.28f,82+side*2.68f),.19f,.13f,6);
                    b.Tube(ViRim,ViCopper,P(x,6.28f,82+side*2.68f),P(x,7.21f,82),.13f,.19f,6);
                    b.Gem(ViRim,ViCopper,P(x,6.05f,82+side*2.72f),new Vector3(.29f,.30f,.24f));
                }
                b.Gem(ViCopper,ViAmber,P(x,7.14f,82),new Vector3(.28f,.50f,.28f));
                b.Tube(ViIron,ViCopper,P(x,7.00f,82),P(x,6.14f,82),.045f,.055f,5);
                b.Gem(ViAmber,ViHeat,P(x,5.98f,82),new Vector3(.28f,.33f,.28f));
            }

            // Keep the main approaches clear: all street dressing sits on the side bays.
            foreach(float x in new[]{168f,176f}){
                var a=P(x,0,73.3f);
                b.Box(ViRim,a+Vector3.up*.39f,new Vector3(3.1f,.78f,1.44f),Quaternion.identity);
                b.Box(ViCopper,a+Vector3.up*.79f,new Vector3(3.21f,.13f,1.57f),Quaternion.identity);
                for(int i=0;i<7;i++){
                    var plant=a+new Vector3(-1.26f+i*.42f,.87f,.09f*Mathf.Cos(i*2.12f));
                    var end=plant+new Vector3(.19f*Mathf.Sin(i*1.62f),.63f+(i%3)*.18f,.27f*Mathf.Cos(i*1.34f));
                    b.Tube(ViRim,ViVerdigris,plant,end,.056f,.023f,4);
                    b.Gem(i%2==0?ViVerdigris:ViTeal,ViVerdigris,end,new Vector3(.31f,.15f,.28f));
                }
            }
            // Freight bay: split stacks, rope drums and a brass scale left of the dock approach.
            foreach(int i in new[]{0,1,2,3,4}){
                float x=159.6f+(i%3)*1.05f,z=117.6f+(i/3)*1.18f,h=(i%3==1?.51f:.36f);
                b.Box(ViCloth,P(x,h,z),new Vector3(.94f,h*2,.89f),Quaternion.Euler(0,i*11,0));
                b.Box(ViCopper,P(x,h*2+.04f,z),new Vector3(.87f,.1f,.20f),Quaternion.Euler(0,i*11,0));
            }
            for(int i=0;i<3;i++)b.Tube(ViIron,ViRim,P(163.7f+i*.96f,.52f,117.1f),P(163.7f+i*.96f,.52f,118.06f),.45f,.45f,9);
            // Glass-cleaners' bench with hung tools and spare lenses, placed off the east branch.
            b.Box(ViRim,P(212.7f,.89f,79.2f),new Vector3(2.64f,.19f,.83f),Quaternion.identity);
            foreach(float x in new[]{211.7f,213.7f})b.Box(ViIron,P(x,.48f,79.2f),new Vector3(.25f,.96f,.71f),Quaternion.identity);
            b.Tube(ViCopper,ViTeal,P(211.98f,1.22f,79.13f),P(211.98f,1.22f,79.25f),.35f,.35f,11);
            b.Gem(ViCopper,ViAmber,P(213.45f,1.18f,79.12f),new Vector3(.20f,.28f,.20f));
            // Founders' memorial and lamp variation on the south terrace, away from its entrance.
            for(int i=0;i<3;i++){
                var v=P(223.7f+i*4.0f,0,72.3f);
                b.Box(ViSkyIron,v+Vector3.up*.28f,new Vector3(1.6f,.56f,1.37f),Quaternion.identity);
                b.Tube(ViRim,ViCopper,v+Vector3.up*.56f,v+Vector3.up*(2.25f+i*.25f),.36f,.23f,6);
                b.Gem(ViCopper,ViAmber,v+Vector3.up*(2.46f+i*.25f),new Vector3(.50f,.60f,.47f));
            }
            VeridiaYardLight(b,P(166,0,74.9f),3.09f);
            VeridiaYardLight(b,P(177,0,88.7f),4.94f);
            VeridiaYardLight(b,P(187,0,74.9f),3.42f);
            VeridiaYardLight(b,P(196.3f,0,88.8f),5.13f);

            // Observatory orrery above the open metal roof. Three intersecting instrument rings stay in silhouette.
            Vector3 center=P(204,16.3f,64.4f);
            b.Tube(ViIron,ViCopper,P(204,11.8f,64.4f),center,.35f,.23f,7);
            b.Gem(ViCopper,ViHeat,center,new Vector3(.93f,.91f,.90f));
            for(int ring=0;ring<3;ring++){
                Quaternion tilt=Quaternion.Euler(22f+ring*28f,ring*61f,16f+ring*21f);
                float radius=2.69f+ring*.83f;
                for(int j=0;j<24;j++){
                    float a=j*Mathf.PI/12,c=(j+1)*Mathf.PI/12;
                    var l=center+tilt*new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0);
                    var r=center+tilt*new Vector3(Mathf.Cos(c)*radius,Mathf.Sin(c)*radius,0);
                    b.Tube(j%5==0?ViRim:ViCopper,ViCopper,l,r,ring==2?.098f:.137f,ring==2?.098f:.137f,5);
                    if(j%8==1)b.Gem(ViCopper,ring==1?ViTeal:ViAmber,l,new Vector3(.26f,.26f,.26f));
                }
            }
            // Tall copper lancets decorate the street-facing boardroom entry wings.
            foreach(float x in new[]{210f,212.45f,230.0f,232.45f}){
                Vector3 a=P(x-.51f,1.30f,87.58f),c=P(x+.51f,1.30f,87.58f);
                Vector3 lt=P(x-.51f,4.64f,87.58f),rt=P(x+.51f,4.64f,87.58f),peak=P(x,5.36f,87.57f);
                b.Quad(ViVerdigris,a,c,rt,lt);b.Face(ViVerdigris,lt,rt,peak);
                foreach(var pair in new[]{(a,lt),(lt,peak),(peak,rt),(rt,c),(a,c)})
                    b.Tube(ViCopper,ViRim,pair.Item1,pair.Item2,.055f,.055f,4);
                b.Tube(ViRim,ViAmber,(a+c)*.5f,peak,.035f,.035f,4);
            }
            VeridiaRender("Gilded Apex / gilded arches, street trades, planters and orrery",b);
        }
        void BuildApexDeck()
        {
            for(int bay=0;bay<5;bay++){
                float left=ApexWest+bay*18,right=left+18;
                var tiles=new SolvathMesh();
                for(int row=0;row<3;row++){
                    float bottom=ApexSouth+row*26,top=bottom+26;
                    var c=new Vector3((left+right)*.5f,ApexDeckY-.80f,(bottom+top)*.5f);
                    var dims=new Vector3(18,1.6f,26);
                    tiles.Box(ViIron,c,dims,Quaternion.identity);
                    VeridiaCollider("Gilded Apex / load-bearing terrace",c,dims);
                }
                for(int u=0;u<8;u++)for(int v=0;v<35;v++){
                    float x=left+(u+.5f)*2.25f,z=ApexSouth+(v+.5f)*(78f/35f);
                    int noise=((bay*3163+u*521+v*199)^(v*u*117))&15;
                    bool avenue=Mathf.Abs(z-82)<4.5f||Mathf.Abs(x-190)<4.6f;
                    int ink=avenue?(noise<6?ViRim:ViSteel):(noise<3?ViCinder:ViSkyIron);
                    tiles.Box(ink,ApexLocal(x,z)+Vector3.up*.025f,new Vector3(2.21f,.05f,2.18f),Quaternion.identity);
                    if(avenue&&noise<5)tiles.Box(ViCopper,ApexLocal(x+.62f,z-.42f)+Vector3.up*.052f,
                        new Vector3(.21f,.020f,.11f),Quaternion.identity);
                }
                VeridiaRender("Gilded Apex / slate terrace bay "+bay,tiles);
            }
            var b=new SolvathMesh();
            FoundryRails(b,"Apex west edge",ApexLocal(ApexWest,ApexSouth),ApexLocal(ApexWest,ApexNorth));
            FoundryRails(b,"Apex east edge",ApexLocal(ApexEast,ApexSouth),ApexLocal(ApexEast,ApexNorth));
            FoundryRails(b,"Apex south edge",ApexLocal(ApexWest,ApexSouth),ApexLocal(ApexEast,ApexSouth));
            FoundryRails(b,"Apex mooring edge",ApexLocal(ApexWest,ApexNorth),ApexLocal(ApexEast,ApexNorth));
            foreach(float x in new[]{152f,178f,204f,232f}){
                foreach(float z in new[]{58f,84f,108f,129f}){
                    VeridiaPier(b,new Vector3(x,-3,z),30.3f,1.17f);
                    VeridiaTubeBrace(b,new Vector3(x,16,z),new Vector3(x+7,ApexDeckY-.8f,z),.28f);
                }
            }
            foreach(float x in new[]{162f,182f,194f,210f,231f})foreach(float z in new[]{76.5f,88.2f})
                VeridiaYardLight(b,ApexLocal(x,z),4.1f);
            foreach(float z in new[]{67f,98f,118f})VeridiaYardLight(b,ApexLocal(190,z),4.6f);
            // The lift has an open entrance to the boulevard, with separate call points at each deck.
            var lift=ApexLocal(153,82);
            for(int side=-1;side<=1;side+=2){
                var p=lift+new Vector3(-1.3f,0,side*2.85f);
                VeridiaPier(b,p,6.7f,.37f);
                VeridiaCollider("Service lift guide",p+Vector3.up*3,new Vector3(.72f,6,.72f));
                b.Tube(ViCopper,ViRim,p-Vector3.up*12,p+Vector3.up*7.4f,.16f,.16f,6);
            }
            b.Box(ViRim,lift+new Vector3(-1.3f,6.45f,0),new Vector3(1.3f,.34f,6.6f),Quaternion.identity);
            b.Box(ViRim,new Vector3(114,ringUpperY+.48f,80.28f),new Vector3(.74f,.96f,.60f),Quaternion.identity);
            b.Box(ViAmber,new Vector3(114,ringUpperY+1.03f,80.28f),new Vector3(.48f,.18f,.33f),Quaternion.identity);
            FoundrySign("APEX SERVICE LIFT",new Vector3(112.1f,ringUpperY+1.63f,82.8f),180,.068f,ringUpperY);
            FoundrySign("SERVICE LIFT / FOUNDRY",ApexLocal(152,78.8f)+Vector3.up*1.83f,90,.071f,ApexDeckY);
            FoundrySign("GILDED APEX",ApexLocal(160.5f,85.4f)+Vector3.up*1.92f,90,.082f,ApexDeckY);
            FoundrySign("LIFT CLERK SELLA",ApexLocal(173,84.1f)+Vector3.up*1.73f,180,.064f,ApexDeckY);
            VeridiaRender("Gilded Apex / riveted supports, lift and brass promenades",b);
        }

        void ApexHallWall(SolvathMesh b,Vector3 at,Vector3 size,int ink,string name)
        {
            b.Box(ink,at,size,Quaternion.identity);
            VeridiaCollider(name,at,size);
        }

        void BuildApexObservatory()
        {
            var b=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>new Vector3(x,ApexDeckY+y,z);
            // The gallery is open off the promenade through an 8 m archway.
            ApexHallWall(b,P(204,2.7f,58.6f),new Vector3(25,5.4f,.75f),ViSkyIron,"Observatory south masonry");
            foreach(float x in new[]{191.8f,216.2f}){
                ApexHallWall(b,P(x,2.65f,67.7f),new Vector3(.72f,5.3f,17.9f),ViSkyIron,"Observatory flank wall");
                for(int i=0;i<5;i++){
                    float z=60+i*3.65f;
                    VeridiaPier(b,P(x,0,z),7.25f,.65f);
                    b.Quad(ViVerdigris,P(x-.38f,1.3f,z+.5f),P(x-.38f,3.45f,z+.5f),
                        P(x-.38f,4.05f,z+1.7f),P(x-.38f,1.3f,z+2.22f));
                }
            }
            foreach(float x in new[]{196.2f,211.8f})
                ApexHallWall(b,P(x,2.5f,76.3f),new Vector3(8.25f,5,.65f),ViSkyIron,"Observatory entry wing");
            for(int i=0;i<7;i++){
                float z=60+i*2.6f;
                var a=P(192,5,z);var peak=P(204,12.2f,z);var end=P(216,5,z);
                VeridiaTubeBrace(b,a,peak,.26f);VeridiaTubeBrace(b,peak,end,.26f);
                if(i<6){
                    b.Quad(i%2==0?ViVerdigris:ViSteel,a,peak,peak+Vector3.forward*2.51f,a+Vector3.forward*2.51f);
                    if(i<2||i>3)b.Quad(ViSkyIron,peak,end,end+Vector3.forward*2.52f,peak+Vector3.forward*2.52f);
                }
            }
            b.Tube(ViIron,ViRim,P(204,5.7f,63.7f),P(204,11.7f,60.5f),1.07f,1.12f,12);
            b.Tube(ViCopper,ViTeal,P(204,11.66f,60.51f),P(204,12.25f,60.20f),1.1f,1.25f,12);
            b.Box(ViRim,P(204,.47f,68.5f),new Vector3(2.45f,.94f,1.04f),Quaternion.identity);
            b.Box(ViTeal,P(204,.97f,68.5f),new Vector3(2.09f,.10f,.8f),Quaternion.identity);
            VeridiaCollider("Feed register table",P(204,.5f,68.5f),new Vector3(2.45f,1,1.08f));
            VeridiaYardLight(b,P(196,0,73),3.48f);VeridiaYardLight(b,P(212,0,73),3.48f);
            FoundrySign("OBSERVATORY / FEED REGISTER",P(204,5.40f,76.43f),180,.084f);
            VeridiaRender("Gilded Apex / copper observatory and illuminated feed register",b);
        }

        void BuildApexBoardroom()
        {
            var b=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>new Vector3(x,ApexDeckY+y,z);
            // The chamber opens south. Keep the centre and its return route clear for encounter movement.
            foreach(float x in new[]{207f,235f}){
                ApexHallWall(b,P(x,3.5f,102),new Vector3(.85f,7f,28f),ViSkyIron,"Conclave boardroom flank");
                for(int i=0;i<5;i++){
                    float z=90+i*5.6f;
                    var lower=P(x,0,z);var high=P(x,8.25f,z);
                    VeridiaPier(b,lower,8.4f,.52f);
                    VeridiaTubeBrace(b,high,P(221,13.1f,z),.24f);
                    float inside=x<221?x+.47f:x-.47f;
                    b.Quad(ViCopper,P(inside,1.6f,z+.55f),P(inside,5.2f,z+.55f),
                        P(inside,6.1f,z+1.8f),P(inside,1.6f,z+3f));
                }
            }
            ApexHallWall(b,P(221,3.65f,116),new Vector3(28,7.3f,.85f),ViSkyIron,"Conclave boardroom rear wall");
            foreach(float x in new[]{210.7f,231.3f})
                ApexHallWall(b,P(x,2.8f,88),new Vector3(7.3f,5.6f,.75f),ViSkyIron,"Conclave boardroom entry pier");
            b.Box(ViRim,P(221,6.28f,88),new Vector3(14.6f,.47f,.9f),Quaternion.identity);
            foreach(float x in new[]{212f,230f}){
                VeridiaYardLight(b,P(x,0,93.4f),4.6f);VeridiaYardLight(b,P(x,0,111.8f),4.6f);
                b.Box(ViRim,P(x,.43f,106),new Vector3(.72f,.87f,3.5f),Quaternion.identity);
                VeridiaCollider("Conclave bench",P(x,.43f,106),new Vector3(.73f,.87f,3.5f));
            }
            // A wall-side switch block draws the eye without obstructing the room's open centre.
            ApexHallWall(b,P(224,.66f,104.25f),new Vector3(2.36f,1.32f,.96f),ViIron,"Apex routing switchboard");
            for(int i=0;i<5;i++){
                b.Box(i%2==0?ViAmber:ViTeal,P(223.18f+i*.38f,1.40f,104.24f),new Vector3(.19f,.23f,.31f),Quaternion.identity);
                b.Tube(ViRim,ViCopper,P(223.18f+i*.38f,.08f,104.70f),P(223.18f+i*.38f,.72f,105.94f),.071f,.071f,5);
            }
            FoundrySign("CONCLAVE BOARDROOM",P(221,6.08f,87.49f),0,.084f);
            FoundrySign("ROUTING DESK",P(224,2.04f,104.1f),0,.066f,1.32f+ApexDeckY);
            VeridiaRender("Gilded Apex / Conclave boardroom vault and routing desk",b);
        }

        void BuildApexAirshipDock()
        {
            var b=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>new Vector3(x,ApexDeckY+y,z);
            for(int i=0;i<5;i++){
                float x=154+i*7;
                VeridiaPier(b,P(x,0,129.1f),2.68f,.41f);
                b.Gem(ViCopper,ViAmber,P(x,2.72f,129.1f),new Vector3(.46f,.33f,.46f));
                VeridiaCollider("Mooring post",P(x,1.32f,129.1f),new Vector3(.85f,2.64f,.85f));
                VeridiaYardLight(b,P(x,0,125.8f),3.8f);
            }
            var crane=P(155,0,127.7f);var boom=P(168,12.6f,137.6f);
            VeridiaPier(b,crane,11.2f,.63f);
            VeridiaTubeBrace(b,crane+Vector3.up*10.8f,boom,.38f);
            VeridiaTubeBrace(b,crane+Vector3.up*6.2f,boom,.23f);
            b.Tube(ViRim,ViCopper,boom,boom-Vector3.up*6.5f,.058f,.058f,5);
            b.Gem(ViSteel,ViCopper,boom-Vector3.up*6.72f,new Vector3(.4f,.52f,.42f));
            b.Tube(ViSkyIron,ViIron,P(153,-.15f,139),P(186,-.15f,139),1.88f,1.73f,10);
            b.Gem(ViIron,ViCopper,P(187,.06f,139),new Vector3(5.8f,1.37f,1.75f),.43f);
            b.Box(ViCopper,P(169,1.43f,139),new Vector3(33,.35f,3.36f),Quaternion.identity);
            foreach(float x in new[]{159f,170f,181f}){
                b.Tube(ViCopper,ViIron,P(x,1.5f,139),P(x,11.2f,139),.15f,.095f,6);
                b.Quad(ViCloth,P(x,10.7f,139),P(x+7,9.7f,139.3f),P(x+4.8f,3.5f,139.18f),P(x,4.55f,139));
                VeridiaTubeBrace(b,P(x,1.70f,137.3f),P(x-3,1.82f,129.2f),.066f);
            }
            ApexHallWall(b,P(181,.57f,119.4f),new Vector3(2.35f,1.14f,1.1f),ViRim,"Dock dispatch counter");
            b.Box(ViTeal,P(181,1.16f,119.4f),new Vector3(1.86f,.07f,.82f),Quaternion.identity);
            FoundrySign("APEX DOCKS / DISPATCH",P(175.7f,1.88f,120.2f),0,.072f,ApexDeckY);
            VeridiaRender("Gilded Apex / working quay, crane and moored cutter",b);
        }
    }
}
