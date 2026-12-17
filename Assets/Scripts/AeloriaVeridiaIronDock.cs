using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int ViCinder=0,ViStone=1,ViRim=2,ViIron=3,ViSteel=4,ViCopper=5,ViVerdigris=6,
        ViAmber=7,ViHeat=8,ViTeal=9,ViCloth=10,ViSkyIron=11,ViSmog=12;
    static readonly int[] veridiaIronInks={0x30292C,0x51413A,0x8B6B50,0x302C2D,0x68676A,0xAC622D,
        0x547978,0xFFAC4E,0xFFDE8B,0x83DAC3,0x795045,0x51414B,0xC17958};
    Transform veridiaIronDockRoot;
    Material[] veridiaIronDockPaint;

    // All geometry is local to the entry pad. Scripted encounters and cutscenes
    // can independently place their anchors without having to find scene objects.
    void BuildVeridiaIronDock(Vector3 center){
        if(veridiaIronDockRoot||!solvathRoot)return;
        veridiaIronDockRoot=SolObject("Veridia / Ash-Trenches impound and Crown skyline").transform;
        veridiaIronDockRoot.position=center;
        veridiaIronDockPaint=new Material[veridiaIronInks.Length];
        var decks=new SolvathMesh();
        VeridiaDeck(decks,-8.6f,-59,8.6f,-11,"Impound landing and inspector causeway");
        VeridiaDeck(decks,-49,-59,-17.75f,-11,"West slag shoulder");
        VeridiaDeck(decks,17.75f,-59,49,-11,"East ore shoulder");
        VeridiaDeck(decks,-49,-11,49,54,"Foundry fork, inspection lane and scrapper quarter");
        VeridiaRender("Bolted walking decks and cast-iron pavers",decks);
        BuildCrownLiftworks();
        BuildVeridiaAshMine();
        BuildVeridiaImpoundYard();
        BuildVeridiaYardMachinery();
        BuildVeridiaInspection();
        BuildVeridiaScrappers();
        BuildVeridiaFoundryGalleries();
        BuildFoundryRing();
        BuildVeridiaApexDocks();
        BuildVeridiaCinderVeil();
    }

    void VeridiaDeck(SolvathMesh b,float x0,float z0,float x1,float z1,string name){
        float w=x1-x0,d=z1-z0;Vector3 at=new((x0+x1)*.5f,-.53f,(z0+z1)*.5f);
        b.Box(ViCinder,at,new Vector3(w,1.06f,d),Quaternion.identity);
        VeridiaCollider(name,at,new Vector3(w,1.06f,d));
        int nx=Mathf.CeilToInt(w/3),nz=Mathf.CeilToInt(d/3);
        for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
            float x=x0+(i+.5f)*w/nx,z=z0+(j+.5f)*d/nz;
            int color=(i*23+j*11)%13==2?ViIron:((i*7+j*11+i*j)%19)<4?ViStone:ViCinder;
            b.Box(color,new Vector3(x,.012f,z),new Vector3(w/nx-.045f,.035f,d/nz-.048f),Quaternion.identity);
            if((i*5+j*19)%8==0)
                b.Box(ViSteel,new Vector3(x+w/nx*.38f,.034f,z-d/nz*.39f),new Vector3(.12f,.025f,.115f),Quaternion.identity);
        }
    }

    void BuildVeridiaAshMine(){
        var b=new SolvathMesh();
        foreach(int side in new[]{-1,1}){
            float x=side*13.15f;
            b.Box(ViStone,new Vector3(x,-5.84f,-35),new Vector3(9.4f,1f,48),Quaternion.identity);
            VeridiaCollider("Walkable emergency floor of ore trench",new Vector3(x,-5.84f,-35),new Vector3(9.4f,1f,48));
            foreach(float lip in new[]{-4.42f,4.42f}){
                var rock=new Vector3(x+lip,-2.81f,-35.0f);
                b.Box(ViStone,rock,new Vector3(.45f,5.08f,48.0f),Quaternion.identity);
                VeridiaCollider("Visible masonry ore-trench lining",rock,new Vector3(.43f,5.08f,48.0f));
                for(int course=1;course<5;course++)b.Box(course%2==0?ViCinder:ViRim,
                    rock+new Vector3(-Mathf.Sign(lip)*.24f,course*.74f-1.61f,0),
                    new Vector3(.062f,.095f,48.0f),Quaternion.identity);
            }
            for(int j=0;j<24;j++){
                float z=-58.6f+2*j;
                b.Box(j%4==0?ViIron:ViStone,new Vector3(x,-5.23f,z),new Vector3(2.6f,.19f,.32f),Quaternion.identity);
                if(j%4==2){
                    b.Box(ViCopper,new Vector3(x+side*2.86f,-4.8f,z),new Vector3(.55f,.8f,.75f),Quaternion.identity);
                    b.Box(ViAmber,new Vector3(x+side*2.86f,-4.43f,z),new Vector3(.32f,.16f,.4f),Quaternion.identity);
                }
            }
            foreach(float dx in new[]{-.84f,.84f})b.Box(ViSteel,new Vector3(x+dx,-5.09f,-35),new Vector3(.20f,.16f,47),Quaternion.identity);
            float wagonZ=side<0?-26.8f:-42.2f;
            b.Box(ViIron,new Vector3(x,-4.63f,wagonZ),new Vector3(2.44f,.71f,3.5f),Quaternion.identity);
            for(int j=0;j<5;j++){
                b.Box(j%3==0?ViCopper:ViIron,new Vector3(x,-4.22f,wagonZ-1.65f+j*.81f),new Vector3(2.46f,.21f,.19f),Quaternion.identity);
                b.Gem(ViStone,ViRim,new Vector3(x+(j%3-1)*.54f,-4.2f,wagonZ-1.4f+j*.65f),new Vector3(.52f,.50f,.48f),j*.33f);
            }
            foreach(float rail in new[]{8.68f,17.66f})foreach(var run in new[]{new Vector2(-57,-49.6f),new Vector2(-46.2f,-12)}){
                VeridiaFence(b,side*rail,run.x,run.y);
            }
            // A visible cross catwalk between the stamped pedestrian deck and both ore shoulders.
            b.Box(ViIron,new Vector3(x,-.27f,-47.9f),new Vector3(9.6f,.54f,3.4f),Quaternion.identity);
            VeridiaCollider("Mine tram crossing",new Vector3(x,-.27f,-47.9f),new Vector3(9.6f,.54f,3.4f));
            for(int j=0;j<13;j++)b.Box(ViSteel,new Vector3(x-4.51f+j*.75f,.028f,-47.9f),new Vector3(.35f,.035f,3.36f),Quaternion.identity);
            VeridiaMineEscape(b,x,side);
            for(int k=0;k<9;k++){
                float z=-56+k*5.4f;
                b.Box(ViStone,new Vector3(x+side*4.28f,-2.75f,z),new Vector3(.62f,5.5f,1.02f),Quaternion.identity);
            }
        }
        VeridiaRender("I / Ash mine galleries: ore wagons, copper safety lamps, emergency ramps",b);
    }
    void VeridiaMineEscape(SolvathMesh b,float x,int side){
        // Escape ramps run in the pit, then clear the shaped deck seam at the fork.
        Vector3 a=new(x,-5.29f,-27.15f),c=new(x,0,-10.68f);
        Vector3 delta=c-a;
        var q=Quaternion.LookRotation(delta.normalized,Vector3.up);
        var mid=(a+c)*.5f-q*Vector3.up*.18f;
        b.Box(ViIron,mid,new Vector3(2.7f,.36f,delta.magnitude+.16f),q);
        VeridiaCollider("Mine escape ramp",mid,new Vector3(2.7f,.36f,delta.magnitude+.16f),q);
        for(int i=1;i<14;i++){
            var p=Vector3.Lerp(a,c,i/14f);b.Box(i%4==0?ViCopper:ViSteel,p,new Vector3(2.60f,.04f,.092f),q);
        }
        VeridiaSign("ORE TRAM · RAMP TO YARD",new Vector3(x+side*1.62f,-.64f,-11.6f),0,.064f);
    }
    void VeridiaFence(SolvathMesh b,float x,float z0,float z1){
        float d=z1-z0,z=(z0+z1)*.5f;
        b.Box(ViIron,new Vector3(x,.96f,z),new Vector3(.18f,.14f,d),Quaternion.identity);
        b.Box(ViCopper,new Vector3(x,.52f,z),new Vector3(.12f,.11f,d),Quaternion.identity);
        int n=Mathf.CeilToInt(d/3.3f);
        for(int i=0;i<=n;i++)b.Box(ViSteel,new Vector3(x,.52f,Mathf.Lerp(z0,z1,i/(float)n)),new Vector3(.20f,1.05f,.19f),Quaternion.identity);
        VeridiaCollider("Visible ore-trench guard rail",new Vector3(x,.52f,z),new Vector3(.18f,1.05f,d));
    }

    void BuildVeridiaImpoundYard(){
        var b=new SolvathMesh();
        // Dock stripes are laid flat: the hall is walkable end to end, including
        // the landing, desk, fork, and enough clearance for player/NPC sidesteps.
        for(int i=0;i<14;i++){
            float z=-52.8f+i*3.05f;
            foreach(int side in new[]{-1,1})
                b.Box(i%3==0?ViRim:ViCopper,new Vector3(side*7.1f,.061f,z),new Vector3(.20f,.031f,1.51f),Quaternion.identity);
        }
        for(int j=0;j<24;j++){
            float a=j*Mathf.PI*2/24;
            var p=new Vector3(4.9f*Mathf.Sin(a),.058f,-44+4.9f*Mathf.Cos(a));
            b.Box(j%6==0?ViSteel:ViCopper,p,new Vector3(.115f,.032f,.91f),Quaternion.Euler(0,a*Mathf.Rad2Deg+90,0));
        }
        foreach(int s in new[]{-1,1}){
            VeridiaYardLight(b,new Vector3(s*6.4f,0,-52f),3.3f);
            VeridiaYardLight(b,new Vector3(s*6.4f,0,-32f),3.3f);
            VeridiaYardLight(b,new Vector3(s*6.1f,0,-9.6f),3.3f);
            for(int n=0;n<5;n++){
                float z=-52+n*8.5f,x=s*(25+(n%2)*5.6f);
                b.Box(ViIron,new Vector3(x,.70f,z),new Vector3(3.1f,1.39f,2.62f),Quaternion.identity);
                b.Box(ViCopper,new Vector3(x,.81f,z-1.33f),new Vector3(.29f,1.13f,.11f),Quaternion.identity);
                if(n%2==0)b.Box(ViStone,new Vector3(x+.38f,1.63f,z-.13f),new Vector3(2.11f,.47f,1.83f),Quaternion.identity);
            }
        }
        b.Box(ViIron,new Vector3(3.55f,.53f,-22),new Vector3(2.03f,1.06f,1.40f),Quaternion.identity);
        b.Box(ViCopper,new Vector3(3.55f,1.092f,-22),new Vector3(2.20f,.123f,1.58f),Quaternion.identity);
        VeridiaCollider("Inspector's iron desk",new Vector3(3.55f,.57f,-22),new Vector3(2.04f,1.14f,1.41f));
        for(int i=0;i<5;i++)b.Box(i%2==0?ViRim:ViStone,new Vector3(3.1f,1.17f+i*.024f,-22.22f),
            new Vector3(.59f,.032f,.44f),Quaternion.Euler(0,7*i,0));
        b.Box(ViIron,new Vector3(4.08f,1.26f,-21.6f),new Vector3(.49f,.25f,.46f),Quaternion.identity);
        b.Box(ViAmber,new Vector3(4.08f,1.37f,-21.72f),new Vector3(.21f,.105f,.23f),Quaternion.identity);
        VeridiaSign("ASH-TRENCHES  ·  CROWN IMPOUND",new Vector3(0,5.5f,-19.2f),0,.11f);
        b.Box(ViIron,new Vector3(0,5.0f,-19.0f),new Vector3(15,1.6f,.73f),Quaternion.identity);
        foreach(int s in new[]{-1,1})VeridiaPier(b,new Vector3(s*7.4f,0,-19),5.4f,.62f);
        VeridiaSign("FOUNDRY  →",new Vector3(7.1f,2.35f,-.8f),0,.083f);
        VeridiaSign("←  SCRAP LANES",new Vector3(-7.1f,2.35f,-.8f),0,.083f);
        b.Box(ViIron,new Vector3(7.1f,2.36f,-.73f),new Vector3(5.8f,.88f,.22f),Quaternion.identity);
        b.Box(ViIron,new Vector3(-7.1f,2.36f,-.73f),new Vector3(5.8f,.88f,.22f),Quaternion.identity);
        foreach(int s in new[]{-1,1})b.Box(ViSteel,new Vector3(s*7.1f,1.01f,-.6f),new Vector3(.20f,2.12f,.19f),Quaternion.identity);
        VeridiaRender("Impound: landing bands, labor ledger, cargo and signed branching lanes",b);
    }

    void BuildVeridiaYardMachinery(){
        var b=new SolvathMesh();
        foreach(int side in new[]{-1,1}){
            float x=side*(side<0?34.5f:35.4f),z=side<0?-29.3f:-18.4f;
            var plant=new Vector3(x,0,z);
            // Independent machinery islands on the ore shoulders. The marked
            // causeway and the two routes around the fork stay clear.
            b.Box(ViStone,plant+Vector3.up*.41f,new Vector3(9.9f,.81f,10.25f),Quaternion.identity);
            VeridiaCollider("Visible machinery plinth",plant+Vector3.up*.41f,new Vector3(9.9f,.81f,10.25f));
            var kiln=plant+new Vector3(side*1.54f,.84f,1.58f);
            VeridiaFurnace(b,kiln,side<0?11.8f:8.75f,2.26f);
            VeridiaCollider("Visible shoulder smelter",kiln+Vector3.up*4.0f,new Vector3(4.15f,8,4.15f));
            var pump=plant+new Vector3(-side*2.53f,.84f,-1.95f);
            b.Box(ViIron,pump+Vector3.up*.93f,new Vector3(2.8f,1.86f,2.4f),Quaternion.identity);
            b.Box(ViSteel,pump+Vector3.up*1.91f,new Vector3(3.05f,.29f,2.65f),Quaternion.identity);
            b.Tube(ViCopper,ViRim,pump+new Vector3(0,.98f,-1.38f),pump+new Vector3(0,.98f,-1.08f),.86f,.86f,10);
            b.Tube(ViIron,ViSteel,pump+new Vector3(0,.98f,-1.56f),pump+new Vector3(0,.98f,-1.36f),.64f,.64f,10);
            for(int n=0;n<8;n++){
                float a=n*Mathf.PI/4;
                b.Tube(ViCopper,ViRim,pump+new Vector3(0,.98f,-1.59f),
                    pump+new Vector3(Mathf.Sin(a)*.69f,.98f+Mathf.Cos(a)*.69f,-1.59f),.036f,.036f,4);
            }
            var pipeA=pump+new Vector3(0,2.07f,0);
            var pipeB=pipeA+new Vector3(0,3.45f,0);
            var pipeC=new Vector3(kiln.x,pipeB.y,kiln.z-1.51f);
            b.Tube(ViCopper,ViRim,pipeA,pipeB,.29f,.29f,8);
            b.Tube(ViCopper,ViRim,pipeB,pipeC,.31f,.31f,8);
            b.Gem(ViCopper,ViRim,pipeB,new Vector3(.36f,.45f,.36f));
            b.Tube(ViCopper,ViRim,pipeC,kiln+Vector3.up*(pipeC.y-kiln.y),.34f,.34f,8);
            for(int n=1;n<8;n++){float f=n/8f;b.Tube(ViIron,ViCopper,Vector3.Lerp(pipeB,pipeC,f-.016f),
                Vector3.Lerp(pipeB,pipeC,f+.016f),.365f,.365f,7);}
            VeridiaYardLight(b,plant+new Vector3(-side*5.39f,0,-3.66f),3.65f);
        }
        // Scrapyard crane, deliberately asymmetrical with the heat pumps.
        var crane=new Vector3(-44,0,12.7f);
        VeridiaPier(b,crane,11.4f,.55f);
        VeridiaCollider("Visible reclamation crane footing",crane+Vector3.up*.31f,new Vector3(1.56f,.62f,1.75f));
        var reach=crane+new Vector3(11.4f,13.3f,-1.7f);
        VeridiaTubeBrace(b,crane+Vector3.up*11.4f,reach,.21f);
        VeridiaTubeBrace(b,crane+Vector3.up*7.4f,reach,.19f);
        b.Tube(ViCopper,ViSteel,reach,reach-Vector3.up*7.1f,.042f,.042f,4);
        b.Gem(ViIron,ViCopper,reach-Vector3.up*7.34f,new Vector3(.23f,.45f,.23f));
        for(int i=0;i<5;i++){
            float yaw=i*27-36;
            var p=new Vector3(-41.7f+i*.79f,.22f,10.8f+i%2*.89f);
            b.Tube(ViIron,ViCopper,p,p+Quaternion.Euler(0,yaw,0)*new Vector3(1.25f,0,0),.29f,.24f,7);
            b.Tube(ViIron,ViCopper,p+new Vector3(0,.54f,0),p+Quaternion.Euler(0,yaw,0)*new Vector3(1.25f,.54f,0),.23f,.21f,7);
        }
        VeridiaRender("Ore shoulders / shoulder smelters, cast flywheels and reclamation crane",b);
    }

    void BuildVeridiaInspection(){
        var b=new SolvathMesh();
        VeridiaPortal(b,new Vector3(25,0,24),4.25f,7.45f,true);
        VeridiaSign("FOUNDRY RING  ·  INSPECTION",new Vector3(25,6.77f,23.34f),0,.084f);
        for(int n=0;n<7;n++){
            float z=2+n*3.17f,x=Mathf.Lerp(5,25,n/6f);
            b.Box(ViCopper,new Vector3(x,.058f,z),new Vector3(1.68f,.031f,.105f),Quaternion.Euler(0,-32,0));
        }
        // Keep the working aisle along x25 empty. The soul-feed reservoirs are
        // deliberately behind the west machinery railing, not across the gate.
        foreach(int side in new[]{-1,1}){
            float x=25+side*9.4f;Vector3 p=new(x,0,34.9f);
            VeridiaFurnace(b,p,7.85f,2.85f);
            VeridiaCollider("Foundry furnace stone and riveted casing",p+Vector3.up*3.2f,new Vector3(5.15f,6.4f,4.85f));
            VeridiaYardLight(b,new Vector3(25+side*5.45f,0,26.25f),2.95f);
        }
        for(int i=0;i<3;i++){
            float z=28.2f+i*4.5f;var p=new Vector3(18.1f,.04f,z);
            b.Tube(ViIron,ViSteel,p,p+Vector3.up*.36f,.72f,.72f,8);
            b.Tube(ViVerdigris,ViTeal,p+Vector3.up*.38f,p+Vector3.up*2.17f,.42f,.38f,8);
            b.Tube(ViCopper,ViRim,p+Vector3.up*2.08f,p+Vector3.up*2.38f,.52f,.38f,8);
            b.Tube(ViCopper,ViAmber,p+Vector3.up*2.35f,p+Vector3.up*3.45f,.115f,.115f,6);
            for(int n=0;n<4;n++)b.Box(ViIron,p+Quaternion.Euler(0,n*90,0)*new Vector3(.46f,1.28f,0),
                new Vector3(.12f,1.86f,.13f),Quaternion.identity);
        }
        VeridiaSign("TETHER FEED · SOUL STOKING",new Vector3(15.6f,3.04f,27.6f),0,.067f);
        VeridiaRender("Foundry lane: furnace mouths, inspection vault, three tether-feed reservoirs",b);
    }
    void BuildVeridiaScrappers(){
        var b=new SolvathMesh();
        VeridiaPortal(b,new Vector3(-27,0,19),3.72f,5.05f,false);
        VeridiaSign("SCRAP  ·  NIGHT TRADE",new Vector3(-27,4.59f,18.39f),0,.073f);
        VeridiaYardLight(b,new Vector3(-22.2f,0,16.75f),2.72f);
        // Marrow's room: the foreground is an actual open door, with visible walls
        // and a low interior ceiling but no interactive or scripted quest objects.
        float x=-36,z=37;var at=new Vector3(x,0,z);
        void RoomWall(float dx,float dz,float w,float d){
            Vector3 p=at+new Vector3(dx,2.38f,dz);var size=new Vector3(w,4.76f,d);
            b.Box(ViStone,p,size,Quaternion.identity);VeridiaCollider("Marrow room masonry",p,size);
            for(int row=1;row<=5;row++)
                b.Box(row%2==0?ViCinder:ViRim,p+new Vector3(0,row*.79f-2.38f,0),new Vector3(w+.045f,.045f,d+.045f),Quaternion.identity);
        }
        RoomWall(-7,0,.68f,13.7f);RoomWall(7,0,.68f,13.7f);RoomWall(0,6.58f,14.2f,.68f);
        RoomWall(-4.61f,-6.58f,4.9f,.68f);RoomWall(4.61f,-6.58f,4.9f,.68f);
        b.Box(ViIron,at+new Vector3(0,4.94f,0),new Vector3(15.0f,.51f,14.4f),Quaternion.Euler(0,0,0));
        b.Box(ViCopper,at+new Vector3(0,3.72f,-6.99f),new Vector3(4.6f,.26f,.41f),Quaternion.identity);
        b.Box(ViIron,at+new Vector3(-3.58f,.61f,2.72f),new Vector3(2.77f,1.20f,1.38f),Quaternion.identity);
        b.Box(ViCopper,at+new Vector3(-3.58f,1.25f,2.72f),new Vector3(2.94f,.16f,1.51f),Quaternion.identity);
        b.Box(ViAmber,at+new Vector3(-3.30f,1.42f,2.64f),new Vector3(.26f,.28f,.25f),Quaternion.identity);
        for(int n=0;n<7;n++){
            float a=n*Mathf.PI*2/7;
            b.Gem(ViRim,ViCopper,at+new Vector3(4.65f+.8f*Mathf.Sin(a),.35f,4.83f+.72f*Mathf.Cos(a)),new Vector3(.48f,.59f,.44f),a);
        }
        VeridiaYardLight(b,at+new Vector3(3.31f,0,-7.67f),2.85f);
        VeridiaSign("MARROW  ·  RECLAIMED PARTS",at+new Vector3(0,4.1f,-7.13f),0,.066f);
        VeridiaRender("Scrap lane: gantry and furnished, walkable reclamation shop",b);
    }

    void VeridiaPortal(SolvathMesh b,Vector3 at,float half,float h,bool brass){
        foreach(int side in new[]{-1,1}){
            Vector3 p=at+Vector3.right*(side*(half+.48f));float width=brass?1.32f:.96f;
            VeridiaPier(b,p,h,width*.5f);
            VeridiaCollider(brass?"Solid inspection gate pier":"Solid scrapyard gantry support",
                p+Vector3.up*h*.5f,new Vector3(width,h,width*1.7f));
        }
        b.Box(ViIron,at+Vector3.up*(h-.55f),new Vector3(half*2+2.1f,1.23f,1.20f),Quaternion.identity);
        b.Box(brass?ViCopper:ViRim,at+Vector3.up*(h+.19f),new Vector3(half*2+2.5f,.25f,1.38f),Quaternion.identity);
        for(int i=-3;i<=3;i++)b.Box(i==0?ViAmber:ViSteel,at+new Vector3(i*half*.29f,h-.25f,-.628f),
            new Vector3(.17f,.23f,.12f),Quaternion.identity);
    }
    void VeridiaPier(SolvathMesh b,Vector3 p,float h,float half){
        b.Box(ViIron,p+Vector3.up*h*.5f,new Vector3(half*2,h,half*2.2f),Quaternion.identity);
        b.Box(ViStone,p+Vector3.up*.25f,new Vector3(half*2.55f,.5f,half*2.73f),Quaternion.identity);
        int rows=Mathf.CeilToInt(h/2.1f);
        for(int i=1;i<rows;i++)b.Box(ViSteel,p+Vector3.up*i*h/rows,new Vector3(half*2.19f,.105f,half*2.4f),Quaternion.identity);
    }
    void VeridiaYardLight(SolvathMesh b,Vector3 p,float h){
        b.Box(ViStone,p+Vector3.up*.095f,new Vector3(.50f,.19f,.50f),Quaternion.identity);
        b.Tube(ViIron,ViSteel,p+Vector3.up*.17f,p+Vector3.up*(h-.43f),.12f,.088f,5);
        b.Tube(ViCopper,ViSteel,p+Vector3.up*(h-.52f),p+Vector3.up*h,.26f,.21f,6);
        b.Box(ViAmber,p+new Vector3(0,h-.28f,-.192f),new Vector3(.28f,.22f,.087f),Quaternion.identity);
        b.Box(ViHeat,p+new Vector3(0,h-.27f,-.241f),new Vector3(.12f,.13f,.022f),Quaternion.identity);
    }
    void VeridiaFurnace(SolvathMesh b,Vector3 p,float h,float r){
        b.Tube(ViIron,ViStone,p,p+Vector3.up*h,r,r*.92f,9);
        for(int i=1;i<=5;i++){
            float y=h*i/6;
            b.Tube(ViCopper,ViRim,p+Vector3.up*y,p+Vector3.up*(y+.19f),r*1.015f,r,9);
        }
        b.Box(ViIron,p+new Vector3(0,1.3f,-r*.94f),new Vector3(r*1.15f,1.61f,.68f),Quaternion.identity);
        b.Box(ViAmber,p+new Vector3(0,1.34f,-r*1.07f),new Vector3(r*.82f,.81f,.17f),Quaternion.identity);
        for(int i=-2;i<=2;i++)b.Box(ViCopper,p+new Vector3(i*r*.14f,1.33f,-r*1.11f),new Vector3(.12f,.93f,.16f),Quaternion.identity);
        b.Tube(ViCopper,ViSteel,p+Vector3.up*h,p+Vector3.up*(h+4.92f),r*.44f,r*.33f,8);
        b.Tube(ViCopper,ViRim,p+Vector3.up*(h+4.9f),p+Vector3.up*(h+5.15f),r*.43f,r*.43f,8);
    }

    void BuildVeridiaFoundryGalleries(){
        var b=new SolvathMesh();
        // Stratum II: the first populated Ring lookouts, above the trench level.
        for(int i=-3;i<=3;i++){
            float x=i*13f,z=63+Mathf.Abs(i)*3.6f;
            VeridiaPier(b,new Vector3(x,-6.2f,z),25+Mathf.Abs(i)*1.4f,1.42f);
            b.Box(i%3==0?ViSteel:ViIron,new Vector3(x,15.25f,z),new Vector3(14,1.3f,11.42f),Quaternion.identity);
            VeridiaTubeBrace(b,new Vector3(x-5.7f,14.75f,z-4.95f),new Vector3(x+5.7f,5.8f,z-4.95f),.235f);
            VeridiaTubeBrace(b,new Vector3(x+5.7f,14.75f,z-4.95f),new Vector3(x-5.7f,5.8f,z-4.95f),.235f);
            b.Box(i%2==0?ViStone:ViIron,new Vector3(x,19.7f,z),new Vector3(11.2f,7.8f,8.95f),Quaternion.identity);
            for(int s=-2;s<=2;s++){
                var p=new Vector3(x+s*1.76f,19.84f,z-4.54f);
                b.Box(ViIron,p,new Vector3(.96f,2.76f,.14f),Quaternion.identity);
                b.Box(i%2==0?ViAmber:ViVerdigris,p+Vector3.back*.085f,new Vector3(.54f,2.20f,.071f),Quaternion.identity);
                b.Box(ViIron,p+Vector3.back*.13f,new Vector3(.104f,2.35f,.078f),Quaternion.identity);
            }
            for(int k=0;k<11;k++){
                var p=new Vector3(x-5.98f+k*1.2f,16.24f,z-5.55f);
                b.Box(ViSteel,p,new Vector3(.11f,1.10f,.11f),Quaternion.identity);
            }
            b.Box(ViIron,new Vector3(x,16.86f,z-5.55f),new Vector3(12.1f,.17f,.15f),Quaternion.identity);
            if(i%2!=0)VeridiaFurnace(b,new Vector3(x+4.1f,23.58f,z+1.1f),7.7f,2.95f);
        }
        for(int p=0;p<3;p++){
            float y=7.2f+p*2.18f,z=58.8f+p*.62f;
            b.Tube(ViCopper,ViRim,new Vector3(-41,y,z),new Vector3(42,y,z),.54f-p*.115f,.54f-p*.115f,7);
            for(int n=-6;n<=6;n++)b.Tube(ViIron,ViCopper,new Vector3(n*6.1f-.32f,y,z),new Vector3(n*6.1f+.32f,y,z),.64f-p*.115f,.64f-p*.115f,7);
        }
        foreach(int s in new[]{-1,1}){
            var p=new Vector3(s*47.3f,-2,50.4f);
            VeridiaFurnace(b,p,28.7f,4.58f);
            b.Tube(ViCopper,ViRim,p+new Vector3(-s*4.5f,4.63f,0),p+new Vector3(-s*6.4f,8.1f,4.95f),.47f,.47f,7);
        }
        VeridiaRender("II / Ring galleries: furnace stacks, copper manifolds and worklights",b);
    }
    static void VeridiaTubeBrace(SolvathMesh b,Vector3 a,Vector3 c,float radius){
        b.Tube(ViIron,ViSteel,a,c,radius,radius,4);
    }
    void BuildVeridiaApexDocks(){
        var b=new SolvathMesh();
        // Stratum III reads as cranes, mooring pylons and an upper sea of haze,
        // not as a fourth playable neighborhood or an exposed stair to nowhere.
        foreach(int s in new[]{-1,1}){
            float x=s*(s>0?27:22),z=87+4*s, y=40+s*4.1f;
            for(int p=-1;p<=1;p++)VeridiaPier(b,new Vector3(x+p*7.35f,13,z+3),y-12,1.45f);
            b.Box(ViSkyIron,new Vector3(x,y,z),new Vector3(25.3f,1.4f,11.2f),Quaternion.identity);
            for(int p=-2;p<=2;p++){
                b.Box(ViIron,new Vector3(x+p*4.8f,y+.72f,z-4.8f),new Vector3(.42f,2.15f,.52f),Quaternion.identity);
                b.Box(ViAmber,new Vector3(x+p*4.8f,y+1.8f,z-4.92f),new Vector3(.49f,.33f,.47f),Quaternion.identity);
            }
            var baseAt=new Vector3(x+s*8.5f,y,z-3);
            var tip=baseAt+new Vector3(-s*15,17.2f,0);
            VeridiaTubeBrace(b,baseAt,baseAt+Vector3.up*13,.36f);
            VeridiaTubeBrace(b,baseAt+Vector3.up*13,tip,.32f);
            VeridiaTubeBrace(b,baseAt+Vector3.up*6.8f,tip,.24f);
            b.Tube(ViCopper,ViSteel,tip,tip-Vector3.up*6.2f,.044f,.044f,4);
            b.Gem(ViIron,ViCopper,tip-Vector3.up*6.55f,new Vector3(.35f,.56f,.35f));
            var scow=new Vector3(x-s*7.8f,y+3.85f,z-7.6f);
            b.Tube(ViIron,ViSkyIron,scow+new Vector3(-10.3f,0,0),scow+new Vector3(9.75f,0,0),1.39f,1.59f,6);
            b.Gem(ViIron,ViSkyIron,scow+new Vector3(-10.2f,-.48f,0),new Vector3(4.16f,1.4f,1.23f),.4f);
            b.Box(ViCopper,scow+new Vector3(0,1.19f,0),new Vector3(18.1f,.29f,2.84f),Quaternion.identity);
            for(int p=-1;p<=1;p++){
                var knot=scow+new Vector3(4.75f*p,0,0);
                b.Tube(ViSteel,ViIron,knot+Vector3.up*1.34f,knot+Vector3.up*7.5f,.13f,.09f,5);
                b.Quad(ViCloth,knot+new Vector3(0,7,-.14f),knot+new Vector3(4.2f,6,-.14f),
                    knot+new Vector3(3.05f,2,-.14f),knot+new Vector3(0,2.8f,-.14f));
            }
        }
        VeridiaRender("III / Apex docks: moored silhouettes and high cranes over the furnace haze",b);
    }
    void BuildVeridiaCinderVeil(){
        var b=new SolvathMesh();
        // A curved, depth-tested painted sky behind the upper docks. Its haze
        // stays local to Veridia and never changes Solvath or the flight camera.
        for(int i=0;i<12;i++){
            float a=Mathf.Lerp(-1.05f,1.05f,i/12f);
            float c=Mathf.Lerp(-1.05f,1.05f,(i+1)/12f);
            Vector3 At(float t,float y){
                // The east half bends behind the actual Foundry Ring so no veil
                // intersects a room as the camera moves. Keep the west sky intact.
                float beyond=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.89f,t));
                return new(165f*Mathf.Sin(t)+38f*beyond,y,27+111f*Mathf.Cos(t)+40f*beyond);
            }
            b.Quad(ViSmog,At(a,-25),At(c,-25),At(c,101),At(a,101));
        }
        VeridiaRender("Cinder veil / distant amber smog behind the Apex",b);
    }

    void VeridiaCollider(string name,Vector3 at,Vector3 size,Quaternion? rotation=null){
        var t=new GameObject(name).transform;t.SetParent(veridiaIronDockRoot,false);
        t.localPosition=at;t.localRotation=rotation??Quaternion.identity;
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }
    void VeridiaSign(string label,Vector3 at,float yaw,float size){
        var t=new GameObject("Painted iron lettering / "+label).transform;t.SetParent(veridiaIronDockRoot,false);
        t.localPosition=at;t.localRotation=Quaternion.Euler(0,yaw,0);
        var text=t.gameObject.AddComponent<TextMesh>();text.text=label;text.characterSize=size;text.fontSize=43;
        text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
        text.color=new Color(.98f,.77f,.50f);text.fontStyle=FontStyle.Bold;
    }
    void VeridiaRender(string label,SolvathMesh batch){
        if(batch.vertices.Count==0)return;
        var t=new GameObject(label).transform;t.SetParent(veridiaIronDockRoot,false);
        var mesh=new Mesh{name=label,indexFormat=batch.vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(batch.vertices);mesh.subMeshCount=batch.faces.Count;
        var materials=new Material[batch.faces.Count];
        int i=0;
        foreach(var entry in batch.faces){mesh.SetTriangles(entry.Value,i,false);materials[i++]=VeridiaPigment(entry.Key);}
        mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.UploadMeshData(true);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        solvathResources.Add(mesh);
    }
    Material VeridiaPigment(int ink){
        if(veridiaIronDockPaint[ink])return veridiaIronDockPaint[ink];
        var shader=Resources.Load<Shader>("AeloriaVeridiaIron");
        if(!shader||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader)return SolPigment(ink==ViHeat?28:ink==ViAmber?26:ink==ViCopper?25:31);
        int rgb=veridiaIronInks[ink];
        var mat=new Material(shader){name="Veridia / local metal and ash "+ink};
        mat.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
        if(mat.HasProperty("_DockMode"))
            mat.SetFloat("_DockMode",ink==ViSmog?4:ink is ViAmber or ViHeat or ViTeal?3:ink is ViCopper or ViVerdigris?2:ink is ViIron or ViSteel?1:0);
        if(ink==ViSmog&&mat.HasProperty("_DockSrc")){
            mat.SetFloat("_DockSrc",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DockDst",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_DockWrite",0);
            mat.renderQueue=(int)RenderQueue.Transparent-8;
        }
        solvathResources.Add(mat);return veridiaIronDockPaint[ink]=mat;
    }
 }
}
