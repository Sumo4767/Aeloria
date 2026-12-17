using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    const string CharterCrownLabel="Charterlight / crowned bell hall and moon-glass";
    const string CharterGardensLabel="Charterlight / Moon Court cedar gardens and seating";

    // Roof additions are meshes only. Existing wall, door, terrace and lesson footprints
    // remain the sole gameplay geometry.
    void BuildCharterlightRoofline(int index,Vector3 court,float hx,float hz,float eave,float ridge)
    {
        var b=new SolvathMesh();
        Vector3 P(float x,float y,float z)=>court+new Vector3(x,y,z);
        float Roof(float x)=>Mathf.Lerp(ridge,eave,Mathf.Clamp01(Mathf.Abs(x)/(hx+.6f)));
        float facade=-hz-.16f;
        if(index==3){
            // The crown is centred on the approach, opposite the rear observatory. Its
            // corner spires step down in groups so this is a distinct building, not five copies.
            var crown=P(0,ridge-2.35f,-hz+5.5f);
            CharterBellTower(b,crown,7.25f,7.1f,12.9f,9.35f,62,74,true);
            foreach(int s in new[]{-1,1}){
                float x=s*8.9f;
                var pier=P(x,Roof(x)-1.06f,-hz+2.4f);
                CharterBellTower(b,pier,3.25f,3.1f,7.65f,6.8f,72,69,false);
                CharterSpirelet(b,P(s*4.13f,ridge+8.6f,-hz+2.1f),.77f,5.1f,72,74);
                CharterSpirelet(b,P(s*4.13f,ridge+8.6f,-hz+8.95f),.77f,5.1f,72,74);
                foreach(float z in new[]{-hz+3.8f,-hz+12.1f,hz-3.4f}){
                    float side=s*(hx-.32f);
                    CharterSpirelet(b,P(side,Roof(side)-.34f,z),.72f,3.85f,72,74);
                }
                // Open stone branches lift the front silhouette to the outboard pin towers.
                Vector3 a=P(s*11.05f,eave+3.6f,-hz-.31f),c=P(s*8.15f,ridge+2.7f,-hz-.23f);
                CharterBar(b,63,a,c,.68f,.60f);
                CharterBar(b,65,a+Vector3.up*.39f,c+Vector3.up*.39f,.23f,.47f);
            }
            CharterRose(b,P(0,eave+4.25f,facade-.01f),3.28f,true);
        }else if(index==1){
            var seat=P(-hx*.28f,Roof(-hx*.28f)-.92f,-hz*.28f);
            CharterBellTower(b,seat,3.50f,3.10f,5.85f,6.15f,72,69,false);
            CharterSpirelet(b,P(hx*.60f,Roof(hx*.60f)-.50f,-hz+2.3f),.91f,5.36f,72,74);
            CharterSpirelet(b,P(-hx*.77f,Roof(hx*.77f)-.55f,-hz+2.2f),.65f,4.12f,73,74);
            CharterRose(b,P(0,eave+2.90f,facade),1.86f,false);
        }else if(index==2){
            float x=hx*.40f,z=-hz+5.8f;
            // The archive has a solid watch-cap and four short turrets rather than the
            // main hall's needle, paired glass and symmetrical forks.
            var top=P(x,Roof(x)-1.35f,z);
            CharterBellTower(b,top,5.42f,4.86f,8.65f,2.48f,62,69,false);
            foreach(int s in new[]{-1,1})foreach(int q in new[]{-1,1})
                CharterSpirelet(b,top+new Vector3(s*2.16f,7.52f,q*1.94f),.59f,3.35f,72,74);
            CharterSpirelet(b,P(-hx*.78f,Roof(hx*.78f)-.52f,-hz+2.7f),.68f,4.07f,72,74);
            CharterRose(b,P(-hx*.10f,eave+2.80f,facade),1.86f,false);
        }else if(index==4){
            foreach(int s in new[]{-1,1}){
                float x=s*hx*.65f;
                CharterBellTower(b,P(x,Roof(x)-.81f,-hz+3.1f),2.72f,2.62f,4.35f,4.60f,72,74,false);
            }
            CharterSpirelet(b,P(0,ridge-.32f,hz-4f),.71f,3.5f,72,74);
        }else{
            // Conservatory's low ridge lantern retains the silhouette of a greenhouse.
            float span=hz*.96f;
            b.Box(72,P(0,ridge+.32f,0),new Vector3(3.6f,.67f,span),Quaternion.identity);
            for(int s=-1;s<=1;s+=2){
                b.Quad(69,P(s*1.83f,ridge+.65f,-span*.5f),P(s*1.83f,ridge+.65f,span*.5f),
                    P(s*1.83f,ridge+1.93f,span*.5f),P(s*1.83f,ridge+1.93f,-span*.5f));
                b.Quad(73,P(s*2.0f,ridge+1.88f,-span*.51f),P(0,ridge+3.20f,-span*.51f),
                    P(0,ridge+3.20f,span*.51f),P(s*2.0f,ridge+1.88f,span*.51f));
                for(int n=0;n<8;n++){
                    float z=Mathf.Lerp(-span*.5f,span*.5f,n/7f);
                    CharterBar(b,74,P(s*1.84f,ridge+.70f,z),P(s*1.84f,ridge+1.96f,z),.15f,.15f);
                }
            }
            CharterSpirelet(b,P(0,ridge+.10f,-hz+1.1f),.56f,2.4f,73,74);
            CharterSpirelet(b,P(0,ridge+.10f,hz-1.1f),.56f,2.4f,73,74);
        }
        CharterRender(index==3?CharterCrownLabel:"Charterlight / "+charterlightFootprints[index].Name+" roof detail",b);
    }

    void CharterBellTower(SolvathMesh b,Vector3 baseAt,float width,float depth,float rise,float peak,int dark,int tint,bool crown)
    {
        var up=Vector3.up;
        float w=width*.50f,d=depth*.50f;
        Vector3 P(float x,float y,float z)=>baseAt+new Vector3(x,y,z);
        b.Box(dark,P(0,rise*.47f,0),new Vector3(width,rise*.94f,depth),Quaternion.identity);
        b.Box(63,P(0,rise*.26f,0),new Vector3(width+.16f,.19f,depth+.16f),Quaternion.identity);
        b.Box(65,P(0,rise*.84f,0),new Vector3(width+.28f,.22f,depth+.30f),Quaternion.identity);
        b.Box(72,P(0,rise*.97f,0),new Vector3(width+.49f,.59f,depth+.47f),Quaternion.identity);
        foreach(int s in new[]{-1,1}){
            foreach(int q in new[]{-1,1})
                b.Box(63,P(s*(w-.13f),rise*.52f,q*(d-.13f)),new Vector3(.42f,rise*.87f,.42f),Quaternion.identity);
            if(crown){
                var front=P(s*w*.46f,rise*.38f,-d-.014f);
                CharterLancet(b,front,Quaternion.identity,width*.127f,rise*.40f,69);
                CharterLancet(b,P(s*(w+.024f),rise*.40f,d*.10f),Quaternion.Euler(0,s*90,0),
                    depth*.13f,rise*.36f,69);
            }
        }
        if(!crown)CharterLancet(b,P(0,rise*.32f,-d-.019f),Quaternion.identity,width*.205f,rise*.48f,tint);
        if(crown)CharterRose(b,P(0,rise*.68f,-d-.09f),.64f,false);
        CharterNeedleRoof(b,baseAt+up*(rise+.12f),w+.28f,d+.26f,peak,dark,tint);
    }

    static void CharterSpirelet(SolvathMesh b,Vector3 p,float width,float peak,int stone,int tint)
    {
        b.Box(63,p+Vector3.up*.37f,new Vector3(width*1.76f,.74f,width*1.76f),Quaternion.identity);
        b.Box(65,p+Vector3.up*.74f,new Vector3(width*1.89f,.15f,width*1.89f),Quaternion.identity);
        CharterNeedleRoof(b,p+Vector3.up*.81f,width*.91f,width*.91f,peak,stone,tint);
    }

    static void CharterNeedleRoof(SolvathMesh b,Vector3 p,float halfW,float halfD,float rise,int shade,int trim)
    {
        Vector3 Tip(float y)=>p+Vector3.up*y;
        Vector3 At(int s,float y,float r)
        {
            float a=(s+.5f)*Mathf.PI*.5f;
            return p+new Vector3(Mathf.Sign(Mathf.Cos(a))*halfW*r,y,Mathf.Sign(Mathf.Sin(a))*halfD*r);
        }
        for(int n=0;n<4;n++){
            Vector3 a=At(n,0,1),c=At(n+1,0,1),d=At(n+1,rise*.37f,.56f),e=At(n,rise*.37f,.56f);
            b.Quad(n%2==0?shade:73,a,c,d,e);
            b.Face(n%2==0?72:shade,e,d,Tip(rise));
            CharterBar(b,73,a,e,Mathf.Max(.065f,halfW*.062f),Mathf.Max(.07f,halfW*.063f));
            CharterBar(b,73,e,Tip(rise),Mathf.Max(.045f,halfW*.043f),Mathf.Max(.048f,halfW*.042f));
        }
        var gild=Mathf.Clamp(halfW*.115f,.073f,.29f);
        b.Gem(trim,74,Tip(rise+gild*1.16f),new Vector3(gild,gild*1.48f,gild));
    }

    static void CharterRose(SolvathMesh b,Vector3 at,float radius,bool triple)
    {
        Vector3 Ray(int n,int total,float reach,float depth=0)
        {
            float a=n*Mathf.PI*2/total;
            return at+new Vector3(Mathf.Sin(a)*radius*reach,Mathf.Cos(a)*radius*reach,-depth);
        }
        int petals=triple?12:8;
        for(int i=0;i<petals;i++){
            b.Quad(i%3==0?69:72,Ray(i,petals,1.01f),Ray(i+1,petals,1.01f),Ray(i+1,petals,.89f,.061f),Ray(i,petals,.89f,.061f));
            b.Face(i%3==0?71:69,at+Vector3.back*.075f,Ray(i+1,petals,.89f,.075f),Ray(i,petals,.89f,.075f));
            CharterBar(b,65,Ray(i,petals,.88f,.092f),Ray(i,petals,.24f,.112f),radius*.038f,.11f);
            CharterBar(b,i%3==0?74:63,Ray(i,petals,.89f,.091f),Ray(i+1,petals,.89f,.091f),radius*.037f,.10f);
        }
        if(triple){
            for(int i=0;i<6;i++){
                var p=Ray(i,6,.38f,.104f);
                b.Gem(70,74,p,new Vector3(radius*.071f,radius*.13f,.09f),i*.61f);
            }
        }
        b.Gem(74,71,at+Vector3.back*.148f,new Vector3(radius*.104f,radius*.133f,.13f));
    }

    void BuildCharterlightCourtFurniture()
    {
        var b=new SolvathMesh();
        Vector3 F(float x,float z,float h=0)=>new(x,CharterlightCampusFloor(x,z)+h,z);
        // All objects are outside the central path and the fitted approaches to the five doors.
        foreach(int s in new[]{-1,1})
        for(int row=0;row<2;row++){
            float x=592+s*(row==0?17.9f:25.0f),z=row==0?1077.2f:1098.8f;
            var bed=F(x,z,.04f);
            var rotation=Quaternion.Euler(0,row==0?s*13f:-s*14f,0);
            Vector3 At(float a,float h,float c)=>bed+rotation*new Vector3(a,h,c);
            b.Box(60,At(0,.14f,0),new Vector3(7.8f,.36f,3.54f),rotation);
            b.Box(52,At(0,.32f,0),new Vector3(7.35f,.21f,3.12f),rotation);
            for(int q=-1;q<=1;q+=2){
                b.Box(65,At(0,.43f,q*1.63f),new Vector3(7.73f,.13f,.265f),rotation);
                b.Box(61,At(q*3.77f,.43f,0),new Vector3(.26f,.13f,3.19f),rotation);
                b.Gem(53,55,At(q*2.91f,.67f,-.39f),new Vector3(.60f,.32f,.49f),q*.34f);
                b.Gem(52,54,At(q*2.30f,.73f,.54f),new Vector3(.54f,.36f,.45f),q*.8f);
            }
            for(int j=-1;j<=1;j++){
                float offset=j*1.76f;
                var plant=At(offset,.48f,j%2==0?.16f:-.38f);
                float rise=j==0?(row==0?1.63f:1.38f):.99f;
                b.Tube(7,24,plant,plant+Vector3.up*(rise*.92f),.12f,.04f,5);
                b.Tube(52,53,plant+Vector3.up*.39f,plant+Vector3.up*(rise+.26f),.61f,.075f,6);
                b.Tube(52,54,plant+Vector3.up*(rise*.66f),plant+Vector3.up*(rise+.55f),.44f,.04f,5);
                if(j!=0)b.Gem(19,20,At(offset+j*.52f,.54f,.80f),new Vector3(.31f,.36f,.35f),2.9f*j);
            }
            // Bench faces the central court; supports sit visually in the side pocket.
            var seat=F(x+s*1.05f,z+(row==0?3.56f:-3.76f),.02f);
            var turn=Quaternion.Euler(0,90-s*(row==0?4f:-13f),0);
            Vector3 Seat(float a,float h,float c)=>seat+turn*new Vector3(a,h,c);
            for(int j=-1;j<=1;j+=2){
                b.Box(61,Seat(j*1.39f,.24f,0),new Vector3(.37f,.46f,.62f),turn);
                b.Box(72,Seat(j*1.46f,.62f,.29f),new Vector3(.15f,.64f,.16f),turn);
            }
            for(int j=0;j<3;j++){
                b.Box(j%2==0?24:29,Seat(0,.51f,(j-1)*.21f),new Vector3(3.68f,.109f,.18f),turn);
                b.Box(j%2==0?24:29,Seat(0,.77f+j*.16f,.34f),new Vector3(3.64f,.117f,.094f),turn);
            }
            var lamp=F(x-s*4.92f,z+(row==0?-2.8f:2.4f));
            b.Box(61,lamp+Vector3.up*.19f,new Vector3(.88f,.38f,.88f),Quaternion.identity);
            b.Box(72,lamp+Vector3.up*.72f,new Vector3(.33f,1.11f,.33f),Quaternion.identity);
            b.Tube(72,63,lamp+Vector3.up*1.21f,lamp+Vector3.up*2.55f,.20f,.126f,5);
            var jewel=lamp+Vector3.up*2.29f;
            b.Tube(65,74,jewel+Vector3.up*.49f,jewel+Vector3.up*.89f,.38f,.06f,6);
            b.Gem(26,27,jewel+Vector3.up*.27f,new Vector3(.236f,.29f,.236f),.36f);
            foreach(int q in new[]{-1,1})
               b.Box(72,jewel+new Vector3(q*.245f,.26f,0),new Vector3(.07f,.58f,.40f),Quaternion.identity);
            SolLight("Charterlight / clipped bronze garden lantern",jewel+Vector3.up*.23f,new Color(1f,.65f,.35f),1.45f,8.1f,true);
        }
        // Diagonal moon-brass waymarks hug the existing basin, rather than filling the aisle.
        for(int j=0;j<12;j++){
            float a=(j+.5f)*Mathf.PI*2/12;
            var p=F(592+Mathf.Cos(a)*7.96f,1090+Mathf.Sin(a)*6.2f,.067f);
            var r=Quaternion.Euler(0,-a*Mathf.Rad2Deg+45,0);
            b.Box(j%3==0?74:66,p,new Vector3(j%3==0?.56f:.32f,.034f,j%3==0?.56f:.32f),r);
        }
        CharterRender(CharterGardensLabel,b);
    }
 }
}
