using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // Local to the Crown deck; retain the existing south entrance and routing anchor.
        void BuildConclaveCouncilChamber()
        {
            var structure=new SolvathMesh();
            var furnishings=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>new(x,ApexDeckY+y,z);
            void Box(SolvathMesh b,int ink,float x,float y,float z,float w,float h,float d)=>
                b.Box(ink,P(x,y,z),new Vector3(w,h,d),Quaternion.identity);
            void Solid(SolvathMesh b,string n,int ink,float x,float y,float z,float w,float h,float d)=>
                ApexHallWall(b,P(x,y,z),new Vector3(w,h,d),ink,"Conclave / "+n);
            void Rod(SolvathMesh b,int ink,Vector3 a,Vector3 c,float radius)=>
                b.Tube(ink,ink,a,c,radius,radius,6);
            void PanelBoth(SolvathMesh m,int ink,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                m.Quad(ink,a,b,c,d);m.Quad(ink,d,c,b,a);
            }
            // Continuous wall base, individual columns, and actual apertures above the dado.
            for(int side=-1;side<=1;side+=2){
                float x=221+14*side,inside=x-.52f*side;
                Solid(structure,"panelled side-wall base",ViStone,x,1.16f,102,.9f,2.32f,28);
                Box(structure,ViRim,inside,2.28f,102,.22f,.15f,27.65f);
                Box(structure,ViIron,x,7.91f,102,.92f,1.98f,28);
                for(int k=0;k<6;k++){
                    float z=88+k*5.6f;
                    Solid(structure,"vault pier",ViSkyIron,x,3.32f,z,1.10f,6.64f,.86f);
                    VeridiaPier(structure,P(inside,0,z),7.62f,.34f);
                    Box(structure,ViCopper,inside,6.51f,z,.47f,.14f,1.14f);
                    if(k==5)continue;
                    // Copper mullions and crimson/amber panes. Recess panes in wall plane.
                    float center=z+2.8f;
                    var lowA=P(x,2.41f,center-2.24f);var lowB=P(x,2.41f,center+2.24f);
                    var eaveA=P(x,5.85f,center-2.24f);var eaveB=P(x,5.85f,center+2.24f);
                    var tip=P(x,7.15f,center);
                    PanelBoth(structure,ViCloth,lowA,lowB,eaveB,eaveA);
                    structure.Face(ViCloth,eaveA,tip,eaveB);structure.Face(ViCloth,eaveB,tip,eaveA);
                    Rod(structure,ViCopper,lowA,eaveA,.095f);Rod(structure,ViCopper,lowB,eaveB,.095f);
                    Rod(structure,ViCopper,eaveA,tip,.105f);Rod(structure,ViCopper,eaveB,tip,.105f);
                    Rod(structure,ViRim,P(x,2.45f,center),tip,.073f);
                    for(int i=-1;i<=1;i+=2) {
                        float z1=center+i*.94f,xf=inside+.38f*side;
                        Box(structure,k+i>2?ViCopper:ViSmog,xf,3.38f,z1,.031f,1.48f,1.36f);
                        Box(structure,ViSmog,xf,4.96f,z1,.031f,1.49f,1.36f);
                    }
                    Rod(structure,ViIron,P(x,4.14f,center-2.22f),P(x,4.14f,center+2.22f),.081f);
                    structure.Gem(ViCopper,ViAmber,P(inside,5.77f,center),new Vector3(.15f,.36f,.34f));
                }
            }
            Solid(structure,"council rear wall",ViSkyIron,221,4.14f,116,28.4f,8.28f,.89f);
            foreach(float x in new[]{211.25f,230.75f})
                Solid(structure,"south entrance wing",ViStone,x,2.78f,88,8.5f,5.56f,.90f);
            foreach(int side in new[]{-1,1}){
                float x=221+5.37f*side;
                VeridiaPier(structure,P(x,0,88),5.67f,.55f);
                Rod(structure,ViRim,P(x,4.43f,88),P(221+3.14f*side,6.08f,88),.32f);
                Rod(structure,ViCopper,P(221+3.14f*side,6.08f,88),P(221,7.45f,88),.28f);
            }
            Box(structure,ViIron,221,8.20f,88,27.8f,1.17f,.75f);
            // Roof pitches meet at a continuous copper ridge; the ribbed vault is visible from inside.
            for(int i=0;i<7;i++){
                float z=88+i*4.66f;
                for(int side=-1;side<=1;side+=2){
                    var spring=P(221+side*13.61f,7.43f,z);
                    var knee=P(221+side*7.7f,10.05f,z);
                    var ridge=P(221,12.15f,z);
                    Rod(structure,ViRim,spring,knee,.24f);Rod(structure,ViCopper,knee,ridge,.20f);
                    Rod(structure,ViIron,P(221+side*13.2f,8.0f,z),P(221,12.46f,z),.20f);
                    if(i<6)
                        PanelBoth(structure,ViIron,P(221+side*14,7.72f,z),P(221,12.54f,z),
                            P(221,12.54f,z+4.66f),P(221+side*14,7.72f,z+4.66f));
                }
            }
            Rod(structure,ViCopper,P(221,12.62f,87.6f),P(221,12.62f,116.55f),.19f);
            var rear=P(221,8.23f,116);
            structure.Face(ViIron,rear+Vector3.left*14,P(221,12.5f,116),rear+Vector3.right*14);
            structure.Face(ViIron,rear+Vector3.right*14,P(221,12.5f,116),rear+Vector3.left*14);
            // Dark slate and a narrow carpet leave 4m of unobstructed circulation at the story point.
            for(int x=0;x<14;x++)for(int z=0;z<14;z++){
                int ink=Mathf.Abs(x-6.5f)<1.55f?((z&1)==0?ViCloth:ViSkyIron):
                    (x*19+z*13)%9<2?ViStone:ViIron;
                Box(furnishings,ink,208+x*2,.065f,89+z*2,1.95f,.03f,1.95f);
            }
            foreach(float x in new[]{218.43f,223.56f})
                Box(furnishings,ViCopper,x,.089f,100.6f,.082f,.018f,23.8f);
            // Deliberation table is offset west: rear aisle and seats each have walkable space.
            VeridiaCollider("Conclave / deliberation table",P(213.75f,.61f,101.65f),new Vector3(3.55f,1.22f,10.92f));
            foreach(float z in new[]{97f,100.2f,103.4f,106.2f}){
                for(int side=-1;side<=1;side+=2){
                    float x=213.75f+1.20f*side;
                    Box(furnishings,ViIron,x,.53f,z,.29f,1.08f,.43f);
                    Box(furnishings,ViCopper,x,.12f,z,.41f,.22f,.54f);
                    Rod(furnishings,ViRim,P(x,.24f,z),P(213.75f,.99f,z),.071f);
                }
            }
            foreach(float x in new[]{212.10f,215.40f})
                Box(furnishings,ViSkyIron,x,1.109f,101.65f,.17f,.21f,10.70f);
            Box(furnishings,ViStone,213.75f,1.235f,101.65f,3.69f,.12f,11.08f);
            foreach(float offset in new[]{-1.62f,1.62f})
                Box(furnishings,ViCopper,213.75f+offset,1.308f,101.65f,.08f,.035f,10.84f);
            for(int row=0;row<5;row++){
                float z=97.45f+row*2.08f;
                for(int side=-1;side<=1;side+=2){
                    float x=213.75f+2.42f*side;
                    VeridiaCollider("Conclave / individual council chair",P(x,.27f,z),new Vector3(.80f,.54f,.93f));
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                        Box(furnishings,ViIron,x+sx*.29f,.24f,z+sz*.35f,.132f,.48f,.14f);
                    Box(furnishings,ViRim,x,.471f,z,.80f,.13f,.93f);
                    Box(furnishings,ViCloth,x,.595f,z,.78f,.18f,.86f);
                    Box(furnishings,ViRim,x+.39f*side,.91f,z,.14f,.84f,.94f);
                    Box(furnishings,ViCloth,x+.45f*side,1.04f,z,.13f,.72f,.67f);
                    Solid(furnishings,"chair back",ViIron,x+.43f*side,1.25f,z,.13f,.47f,.69f);
                    Box(furnishings,ViCopper,x+.26f*side,.81f,z-.37f,.42f,.09f,.10f);
                    float stack=213.75f+side*(.87f-(row%2)*.15f);
                    Box(furnishings,row%2==0?ViRim:ViCopper,stack,1.33f,z,.53f,.044f,.42f);
                    Box(furnishings,ViIron,stack,1.36f,z+.06f,.39f,.025f,.06f);
                }
            }
            // An adjacent bank of clerk workstations, neatly sided to keep doors and desk clear.
            foreach(float z in new[]{94.4f,100.0f,107.1f}){
                Solid(furnishings,"clerks' ledger counter",ViStone,231.58f,.57f,z,1.26f,1.14f,2.46f);
                Box(furnishings,ViCopper,231.58f,1.16f,z,1.37f,.12f,2.62f);
                Box(furnishings,ViRim,231.55f,1.24f,z+.44f,.72f,.07f,.83f);
                Box(furnishings,ViTeal,231.86f,1.27f,z-.78f,.28f,.14f,.29f);
                VeridiaCollider("Conclave / clerk stool",P(230.17f,.27f,z),new Vector3(.57f,.54f,.61f));
                foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
                    Box(furnishings,ViIron,230.17f+sx*.20f,.25f,z+sz*.21f,.115f,.48f,.115f);
                Box(furnishings,ViRim,230.17f,.5f,z,.59f,.11f,.64f);
                Box(furnishings,ViCloth,230.17f,.58f,z,.62f,.14f,.64f);
            }
            // Routing controls face the original quest interaction point at x222 z101.
            Solid(furnishings,"brass routing desk",ViIron,224.25f,.68f,104.67f,2.60f,1.36f,.94f);
            Box(furnishings,ViCopper,224.25f,1.40f,104.67f,2.77f,.14f,1.04f);
            for(int i=0;i<5;i++){
                float x=223.27f+i*.46f;
                Box(furnishings,i%2==0?ViTeal:ViAmber,x,1.527f,104.44f,.25f,.13f,.22f);
                Rod(furnishings,ViCopper,P(x,.12f,105.07f),P(x,.52f,106.15f),.066f);
            }
            // Rear dais has shallow steps rather than a wall: tall chair and two advisers' benches.
            for(int i=0;i<3;i++)
                Solid(furnishings,"director dais stair",ViStone,221,.10f+i*.20f,109.85f+i*.56f,10.15f,.20f,.63f);
            Solid(furnishings,"raised director dais",ViSkyIron,221,.30f,113.35f,11.1f,.60f,4.2f);
            Solid(furnishings,"director seat",ViRim,221,.98f,114.22f,1.28f,.77f,1.04f);
            Box(furnishings,ViCloth,221,1.39f,114.22f,1.34f,.18f,1.02f);
            Box(furnishings,ViCopper,221,1.95f,114.68f,1.40f,1.13f,.21f);
            foreach(float x in new[]{217.82f,224.18f})
                Solid(furnishings,"advisers' writing bench",ViRim,x,.99f,114.35f,1.12f,.78f,.85f);
            // Feed charts, heraldic wall plaques, and pendant lamps are set into the architecture.
            foreach(float x in new[]{212.2f,221f,229.8f}){
                Box(furnishings,ViRim,x,3.47f,115.41f,4.46f,2.72f,.14f);
                Box(furnishings,ViIron,x,3.47f,115.31f,4.22f,2.48f,.08f);
                for(int i=0;i<5;i++){
                    float yy=2.65f+i*.39f;
                    Rod(furnishings,ViVerdigris,P(x-1.83f,yy,115.25f),P(x+1.83f,yy,115.25f),.019f);
                    Box(furnishings,i%2==0?ViAmber:ViCopper,x-1.1f+i*.55f,yy+.1f,115.22f,.49f,.15f,.036f);
                }
            }
            for(int i=0;i<3;i++){
                float z=93.75f+i*7.24f;
                var at=P(221,5.78f,z);
                Rod(furnishings,ViCopper,at+Vector3.up*.25f,P(221,11.42f,z),.070f);
                furnishings.Tube(ViIron,ViCopper,at-Vector3.up*.11f,at+Vector3.up*.18f,.96f,.77f,8);
                for(int v=0;v<6;v++){
                    float a=v*Mathf.PI/3;
                    var spark=at+new Vector3(Mathf.Cos(a)*.76f,.32f,Mathf.Sin(a)*.76f);
                    furnishings.Gem(ViHeat,ViAmber,spark,new Vector3(.14f,.24f,.14f));
                }
                var lamp=new GameObject("Conclave / pendant lamp "+i).transform;
                lamp.SetParent(veridiaIronDockRoot,false);lamp.localPosition=at-Vector3.up*.38f;
                var light=lamp.gameObject.AddComponent<Light>();light.type=LightType.Point;
                light.color=new Color(1f,.54f,.28f);light.intensity=3.2f;light.range=10.1f;light.shadows=LightShadows.None;
            }
            FoundrySign("CONCLAVE BOARDROOM",P(221,7.83f,87.37f),0,.084f);
            FoundrySign("ROUTING DESK",P(224.25f,1.93f,104.53f),0,.057f,1.47f+ApexDeckY);
            FoundrySign("DIRECTORATE / FEED ACCOUNTS",P(221,5.39f,115.23f),0,.058f);
            VeridiaRender("Conclave Boardroom / Gothic council vault, windows and ribs",structure);
            VeridiaRender("Conclave Boardroom / staffed-space furnishings and chartwork",furnishings);
        }
    }
}
