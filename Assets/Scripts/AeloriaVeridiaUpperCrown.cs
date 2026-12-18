using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float UpperApexWest=270,UpperApexEast=345,UpperApexSouth=44,UpperApexNorth=145,UpperApexY=40;
        const float UpperBridgeHalf=3.45f,UpperBridgeSouth=71,UpperBridgeNorth=122;
        public static Rect UpperApexBounds=>Rect.MinMaxRect(IronDockFloor.x+UpperApexWest,IronDockFloor.z+UpperApexSouth,
            IronDockFloor.x+UpperApexEast,IronDockFloor.z+UpperApexNorth);
        public static Vector3 UpperApexWorld(float x,float z)=>IronDockFloor+new Vector3(x,UpperApexY+.13f,z);
        static Vector3 UpperLocal(float x,float z,float rise=0)=>new Vector3(x,UpperApexY+rise,z);
        static float UpperBridgeAt(float z)=>Mathf.Abs(z-UpperBridgeSouth)<Mathf.Abs(z-UpperBridgeNorth)?UpperBridgeSouth:UpperBridgeNorth;
        static bool TryUpperApexLocal(Vector3 local,out Vector3 floor)
        {
            floor=local;
            if(local.x>=UpperApexWest&&local.x<=UpperApexEast&&local.z>=UpperApexSouth&&local.z<=UpperApexNorth){
                floor.y=UpperApexY;
                return true;
            }
            float lane=UpperBridgeAt(local.z);
            if(local.x<ApexEast||local.x>UpperApexWest||Mathf.Abs(local.z-lane)>UpperBridgeHalf)return false;
            floor.y=Mathf.Lerp(ApexDeckY,UpperApexY,Mathf.InverseLerp(ApexEast,UpperApexWest,local.x));
            return true;
        }

        public static bool TryUpperApexDeck(float x,float z,out float y)
        {
            if(TryUpperApexLocal(new Vector3(x-IronDockFloor.x,0,z-IronDockFloor.z),out var local)){
                y=IronDockFloor.y+local.y;
                return true;
            }
            y=0;
            return false;
        }

        void BuildUpperApex()
        {
            var joins=new SolvathMesh();
            foreach(float z in new[]{UpperBridgeSouth,UpperBridgeNorth}){
                var from=ApexLocal(ApexEast,z);var to=UpperLocal(UpperApexWest,z);
                FoundrySpan(joins,z==UpperBridgeSouth?"Rivetwork Causeway":"Signal Causeway",from,to,UpperBridgeHalf*2,true);
                foreach(float k in new[]{.25f,.73f}){
                    var p=Vector3.Lerp(from,to,k);
                    foreach(float side in new[]{-1f,1f}){
                        var foot=p+new Vector3(0,-16.8f,side*2.75f);
                        VeridiaPier(joins,foot,16.48f,.85f);
                        VeridiaTubeBrace(joins,foot+Vector3.up*7.4f,p+new Vector3(4.6f,-.52f,side*2.75f),.14f);
                    }
                }
                FoundrySign(z==UpperBridgeSouth?"RIVETWORK CAUSEWAY":"SIGNAL CAUSEWAY",
                    from+new Vector3(-2,1.93f,-4.38f),90,.075f,ApexDeckY);
                FoundrySign("GILDED APEX",to+new Vector3(2,1.93f,-4.38f),270,.062f,UpperApexY);
            }
            VeridiaRender("Upper Crown / ascending trade bridges",joins);

            for(int bx=0;bx<5;bx++){
                var b=new SolvathMesh();
                float x0=UpperApexWest+bx*15;
                for(int bz=0;bz<5;bz++){
                    float z0=Mathf.Lerp(UpperApexSouth,UpperApexNorth,bz/5f),z1=Mathf.Lerp(UpperApexSouth,UpperApexNorth,(bz+1)/5f);
                    var center=UpperLocal(x0+7.5f,(z0+z1)*.5f,-.86f);
                    var slab=new Vector3(15,1.72f,z1-z0);
                    b.Box(ViIron,center,slab,Quaternion.identity);
                    VeridiaCollider("Upper Crown / load-bearing deck",center,slab);
                    for(int i=0;i<7;i++)for(int j=0;j<9;j++){
                        float x=x0+(i+.5f)*15/7,z=Mathf.Lerp(z0,z1,(j+.5f)/9);
                        bool road=Mathf.Abs(x-298)<3.85f||Mathf.Abs(z-UpperBridgeSouth)<4.6f||Mathf.Abs(z-UpperBridgeNorth)<4.6f;
                        int n=(i*7^j*11^bx*13^bz*21)&15;
                        b.Box(road?(n<4?ViRim:ViSteel):(n<6?ViSkyIron:n==11?ViStone:ViCinder),
                            UpperLocal(x,z,.023f),new Vector3(15/7f-.058f,.046f,(z1-z0)/9-.058f),Quaternion.identity);
                        if(road&&n<4)b.Box(ViCopper,UpperLocal(x-.56f,z+.73f,.05f),new Vector3(.20f,.036f,.13f),Quaternion.identity);
                    }
                }
                VeridiaRender("Upper Crown / cobbled deck bay "+bx,b);
            }
            var edge=new SolvathMesh();
            void Edge(string label,float x1,float z1,float x2,float z2)=>FoundryRails(edge,label,UpperLocal(x1,z1),UpperLocal(x2,z2));
            Edge("Upper Crown east guard",UpperApexEast,UpperApexSouth,UpperApexEast,UpperApexNorth);
            Edge("Upper Crown south guard",UpperApexWest,UpperApexSouth,UpperApexEast,UpperApexSouth);
            Edge("Upper Crown north guard",UpperApexWest,UpperApexNorth,UpperApexEast,UpperApexNorth);
            Edge("Upper Crown west guard",UpperApexWest,UpperApexSouth,UpperApexWest,UpperBridgeSouth-UpperBridgeHalf);
            Edge("Upper Crown west guard",UpperApexWest,UpperBridgeSouth+UpperBridgeHalf,UpperApexWest,UpperBridgeNorth-UpperBridgeHalf);
            Edge("Upper Crown west guard",UpperApexWest,UpperBridgeNorth+UpperBridgeHalf,UpperApexWest,UpperApexNorth);
            BuildUpperCrownKeel(edge);
            for(int i=0;i<6;i++){
                float z=49+i*17.4f;
                VeridiaYardLight(edge,UpperLocal(292.7f,z),i%2==0?4.8f:3.24f);
                VeridiaYardLight(edge,UpperLocal(303.15f,z+3.75f),i%2==0?3.5f:4.65f);
            }
            VeridiaRender("Upper Crown / braced keel, pumps and perimeter rails",edge);
            BuildUpperCrownRooms();
            BuildUpperApexStaff();
            BuildIronCourt();
        }

        void BuildUpperCrownKeel(SolvathMesh b)
        {
            // A stepped, curved keel ties the elevated district into the Crown instead of dangling disconnected slabs.
            float[] length={265,276,290,310,328,344,351};
            float[] width={14,32,44,50,46,32,6};
            float[] belly={21,17.5f,15,12.7f,14.4f,19,26};
            Vector3 Point(int ring,int band)
            {
                float angle=band*Mathf.PI/10;
                float z=95+Mathf.Cos(angle)*width[ring];
                return new Vector3(length[ring],33-Mathf.Sin(angle)*(33-belly[ring]),z);
            }
            for(int ring=0;ring<length.Length-1;ring++)for(int band=0;band<10;band++){
                var a=Point(ring,band);var c=Point(ring+1,band);
                b.Quad(band%3==0?ViRim:band%2==0?ViSkyIron:ViIron,a,Point(ring,band+1),Point(ring+1,band+1),c);
                if(band%4==1)VeridiaTubeBrace(b,a,c,.25f);
            }
            for(int ring=1;ring<length.Length-1;ring++)for(int band=0;band<10;band++){
                b.Tube(ViRim,ViCopper,Point(ring,band),Point(ring,band+1),.245f,.245f,6);
                if(band%3==1)b.Gem(ViAmber,ViCopper,Point(ring,band),new Vector3(.50f,.32f,.42f));
            }
            foreach(float x in new[]{274f,296f,319f,339f})foreach(float z in new[]{51f,67f,95f,122f,139f}){
                VeridiaPier(b,new Vector3(x,26,z),13.27f,.88f);
                VeridiaTubeBrace(b,new Vector3(x,30,z),UpperLocal(x+4.6f,z,-1),.20f);
                if(z==51f||z==139f){
                    b.Tube(ViIron,ViCopper,new Vector3(x,26,z),new Vector3(x,19,z),2.23f,1.46f,10);
                    b.Tube(ViCopper,ViTeal,new Vector3(x,20,z),new Vector3(x,18.57f,z),1.54f,1.34f,10);
                    b.Gem(ViAmber,ViHeat,new Vector3(x,18.66f,z),new Vector3(1.27f,.68f,1.27f));
                }
            }
        }

        void BuildUpperCrownRooms()
        {
            var b=new SolvathMesh();
            // Two open masonry workrooms with opposing routes, plus a glass-front observation hall.
            FoundryWorkshop(b,"AIRFRAME WORKS",UpperLocal(316,89),23,21,8.2f,ViSkyIron,true,true);
            FoundryWorkshop(b,"SIGNAL EXCHANGE",UpperLocal(331,129),20,20,7.3f,ViVerdigris,true,true);
            FoundryWorkshop(b,"PRESSURE GUILD",UpperLocal(282,132),17,16,6.25f,ViRim,false,true);
            // Warm shopfronts are open-sided: a counter, rear shelves and hanging equipment.
            for(int bay=0;bay<3;bay++){
                float x=277.7f+bay*4.85f,z=92.6f+bay*.87f;
                b.Box(ViCopper,UpperLocal(x,z,.45f),new Vector3(2.92f,.9f,1.16f),Quaternion.identity);
                VeridiaCollider("Rivetwright trade counter",UpperLocal(x,z,.45f),new Vector3(2.89f,.9f,1.14f));
                foreach(float side in new[]{-1,1})VeridiaPier(b,UpperLocal(x+side*1.47f,z+.35f),3.9f,.12f);
                b.Quad(bay==1?ViVerdigris:ViCloth,UpperLocal(x-1.66f,z+.95f,3.74f),UpperLocal(x+1.66f,z+.95f,3.74f),
                    UpperLocal(x+1.66f,z-1.26f,3.14f),UpperLocal(x-1.66f,z-1.26f,3.14f));
                for(int basket=0;basket<3;basket++)
                    b.Tube(ViRim,ViIron,UpperLocal(x+(.79f*(basket-1)),z,.88f),UpperLocal(x+(.79f*(basket-1)),z,1.22f),
                        .29f,.36f,6);
                for(int shelf=0;shelf<2;shelf++)
                    b.Box(ViRim,UpperLocal(x,z+2.2f,1+shelf*.76f),new Vector3(2.75f,.12f,.49f),Quaternion.identity);
            }
            FoundrySign("RIVETWRIGHT ROW",UpperLocal(280.3f,86.6f,1.86f),0,.084f,UpperApexY);
            // A walk-through works hall displays two engines torn down for repair.
            foreach(float x in new[]{308.4f,323.7f}){
                b.Tube(ViIron,ViCopper,UpperLocal(x,88,.68f),UpperLocal(x,92.7f,.68f),1.0f,.86f,12);
                b.Tube(ViRim,ViTeal,UpperLocal(x,92.68f,.68f),UpperLocal(x,93.14f,.68f),.86f,.91f,12);
                VeridiaCollider("Airframe repair fixture",UpperLocal(x,90.36f,.84f),new Vector3(1.9f,1.73f,5.34f));
                VeridiaYardLight(b,UpperLocal(x,85.4f),4.02f);
                for(int i=0;i<3;i++)b.Box(ViCopper,UpperLocal(x+1.68f,89+i*.72f,.37f),new Vector3(.70f,.64f,.51f),Quaternion.identity);
            }
            // A signal mast over the exchange and a public telescope at the east look-out.
            var mast=UpperLocal(331,134);
            b.Tube(ViIron,ViRim,mast,mast+Vector3.up*17.8f,.27f,.13f,8);
            b.Gem(ViCopper,ViAmber,mast+Vector3.up*18.1f,new Vector3(.32f,.56f,.32f));
            for(int side=-1;side<=1;side+=2){
                b.Tube(ViRim,ViSteel,mast+Vector3.up*12.3f,mast+new Vector3(side*4.1f,15.55f,0),.19f,.09f,6);
                b.Quad(ViCloth,mast+new Vector3(side*1.18f,14.14f,0),mast+new Vector3(side*4.10f,15.55f,0),
                    mast+new Vector3(side*3.56f,11.34f,.14f),mast+new Vector3(side*1.18f,11.89f,0));
            }
            b.Tube(ViIron,ViCopper,UpperLocal(340,106),UpperLocal(340,106,2.15f),.60f,.27f,8);
            b.Tube(ViRim,ViCopper,UpperLocal(338.5f,106,1.84f),UpperLocal(342.1f,106,3.1f),.27f,.42f,9);
            FoundrySign("EAST LOOKOUT",UpperLocal(336,103.8f,1.84f),0,.070f,UpperApexY);
            VeridiaRender("Upper Crown / staffed market, airframe workshops and signal house",b);
        }

        readonly struct CrownWorker
        {
            public readonly float x,z;
            public readonly int portrait;
            public readonly string name,line;
            public CrownWorker(float x,float z,int portrait,string name,string line)
            {this.x=x;this.z=z;this.portrait=portrait;this.name=name;this.line=line;}
        }

        static readonly CrownWorker[] upperCrownWorkers={
            new(277.7f,94.07f,6,"Riveter Cala","These wing plates are thinner than the foundry's. We bend them cold so they don't split when a ship turns."),
            new(282.55f,94.94f,13,"Canvas merchant Ves","The wind tears finer cloth to ribbons up here. This is the same weave sailors use in their hammocks."),
            new(287.4f,95.81f,10,"Broker Rhun","The lower crews bring up scrap; the instrument guild pays by weight. That keeps a few families free of the Conclave."),
            new(318.5f,90.55f,11,"Airframe fitter Omri","I test the engine mounts before they go back on a cutter. One loose brass seal can shake the whole deck."),
            new(332.2f,124.8f,15,"Signal keeper Nia","One flag for a cleared berth, two when the air turns rough. Some nights the mist climbs high enough to swallow both."),
            new(282.7f,130.8f,16,"Pressure clerk Iri","It's windward today. Check the needle again at dusk; the lower cranes will stop before we feel the change.")
        };

        void BuildUpperApexStaff()
        {
            foreach(var worker in upperCrownWorkers){
                var actor=new GameObject("Upper Crown / "+worker.name).AddComponent<SpriteRenderer>();
                actor.transform.SetParent(veridiaIronDockRoot,false);
                actor.transform.localPosition=UpperLocal(worker.x,worker.z,.032f);
                actor.transform.localScale=Vector3.one*1.08f;
                actor.sprite=FrontierSprite(worker.portrait,0,0);
                actor.color=new Color(.88f,.91f,.93f);
                brassCast.Add(actor);
            }
        }

        bool TryUpperApexContext(Vector3 p,bool pressed)
        {
            if(!ApexAdmitted||!UpperApexBounds.Contains(new Vector2(p.x,p.z)))return false;
            if(TryIronContext(p,pressed))return true;
            foreach(var worker in upperCrownWorkers){
                var at=UpperApexWorld(worker.x,worker.z);
                if(Mathf.Abs(p.y-at.y)>1.45f||FlatDistance(p,at)>2.72f||
                    !TetherWorldClear(p+Vector3.up*1.10f,at+Vector3.up*1.10f))continue;
                nearbyText=InteractHint("Speak with "+worker.name);
                if(pressed&&!IronWorker(worker))StoryNote(worker.name+": "+worker.line);
                return true;
            }
            return false;
        }
    }
}
