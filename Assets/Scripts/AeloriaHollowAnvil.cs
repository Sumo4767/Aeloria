using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly Vector3 AnvilCenter=new(17400,92,-16200);
    static Vector3 AnvilGate=>AnvilCenter+new Vector3(0,.13f,-19);
    static Vector3 AnvilReturn=>UpperApexWorld(319,49);
    static bool InAnvil(Vector3 p)=>MeridianWithin(p,AnvilCenter,48,48,18,55);
    Transform anvilRoot;
    static Vector3 Wheel(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
    static void Filigree(SolvathMesh m,int ink,Vector3 at,float radius,float width,int n=36,float arc=1){
        Vector3 Point(int i)=>at+new Vector3(Mathf.Cos(i*6.283185f/n),Mathf.Sin(i*6.283185f/n),0)*radius;
        for(int i=0;i<n*arc;i++)m.Tube(ink,ink,Point(i),Point(i+1),width,width,5);
    }
    // Cross-section built in strips around a real opening. Both faces are visible on approach.
    void AncientSpire(Vector3 at,float scale,bool ironSite){
        var pivot=WardPivot(solvathRoot.transform,ironSite?"Iron-Spire / furnace obelisk":"Root-Spire / stone of seasons",at);
        pivot.localScale=Vector3.one*scale;
        int vein=ironSite?WAmber:WPatina;
        WardRelicPiece(pivot,ironSite?"Black meridian":"Green meridian",m=>{
            void Block(int ink,float x,float lo,float hi,float width,float depth,float z=0){
                if(hi>lo)m.Box(ink,new Vector3(x,(lo+hi)*.5f,z),new Vector3(width,hi-lo,depth),Quaternion.identity);
            }
            for(int i=0;i<56;i++){
                float x=(i-27.5f)*.2f;
                float hole=Mathf.Sqrt(Mathf.Max(0,2.8f*2.8f-x*x));
                float notch=Mathf.Sqrt(Mathf.Max(0,3.75f*3.75f-x*x));
                int stone=i%11==1?WSlate:i%4==2?WChar:WBasalt;
                float top=64+Mathf.Sign(x)*.32f-notch*1.3f-.14f*(i%3);
                float thick=4+.09f*Mathf.Sin(i*4.13f);
                Block(stone,x,0,38-hole,.205f,thick);
                Block(stone,x,38+hole,top,.205f,thick);
            }
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<5;i++){
                    float x=side*(5.6f-i*.31f);
                    Block(i%2==0?WEdge:WChar,x,1,63.7f-i*.67f,.17f,4.35f);
                    Block(WChar,x+side*.54f,0,12+i*3,.77f,5);
                }
                for(int i=0;i<9;i++){
                    Vector3 p=Wheel(i*.69f)*6.2f;
                    m.Tube(WChar,WSlate,p*1.13f,new Vector3(p.x*.68f,7+i*1.37f,p.z*.24f),1.15f,.06f,5);
                }
                for(int j=0;j<2;j++){
                    var eye=new Vector3(0,j==0?38:52,side*2.19f);
                    Filigree(m,WEdge,eye,3.52f,.12f);Filigree(m,vein,eye,3.15f,.052f);
                    Filigree(m,WChar,eye,3.88f,.092f,36,.72f);
                }
                for(int k=-2;k<=2;k++)Block(k==0?vein:WSlate,k*.52f,5+Mathf.Abs(k)*3,34-.8f*Mathf.Abs(k),.1f,.12f,side*2.07f);
            }
            m.Gem(WEdge,WChar,new Vector3(0,64,0),new Vector3(1.8f,2.5f,1.8f));
            Filigree(m,vein,Vector3.up*64,2.32f,.075f);
        });
    }
    void BuildAnvil(){
        if(anvilRoot)return;
        anvilRoot=WardPivot(solvathRoot.transform,"The Hollow Anvil",AnvilCenter);
        var floor=WardPivot(anvilRoot,"Battlefield",Vector3.down*.5f).gameObject.AddComponent<BoxCollider>();
        floor.size=new Vector3(72,1,72);
        WardRelicPiece(anvilRoot,"Anvil / black salt and broken causeways",m=>{
            var rng=new System.Random(401);
            for(int j=0;j<12;j++)for(int i=0;i<96;i++){
                float a=i*Mathf.PI/48,b=(i+1)*Mathf.PI/48;
                float r=3*j,t=r+3;
                m.Quad(rng.Next(6)==0?WSlate:((i+j)%3==0?WBasalt:WMortar),Wheel(a)*r,Wheel(b)*r,Wheel(b)*t,Wheel(a)*t);
                if(j%3==0||j==11)m.Tube(j==11?WAmber:WBrass,WBrass,Wheel(a)*t,Wheel(b)*t,.044f,.044f,4);
                if(i%8==0)m.Tube(WEdge,WChar,Wheel(a)*r,Wheel(a)*t,.032f,.032f);
            }
            for(int i=0;i<48;i++){
                float a=i*Mathf.PI/24;
                var r=Wheel(a);var p=r*37;
                var wall=WardPivot(anvilRoot,"Rim",p+Vector3.up*2);
                wall.rotation=Quaternion.LookRotation(r);
                wall.gameObject.AddComponent<BoxCollider>().size=new Vector3(5.4f,6,2);
                m.Gem(WChar,WEdge,p,new Vector3(2,1.7f,2));
                if(i%4==0){
                    var high=r*46+Vector3.up*(17+rng.Next(15));
                    m.Tube(WChar,WBasalt,p-Vector3.up*3,high,2.6f,1.2f,5);
                    m.Tube(WBrass,WAmber,high,high+Vector3.up*4,1.23f,0,5);
                    for(int k=0;k<8;k++)m.Gem(WChar,WSlate,high+Vector3.up*(6+k*.9f)+Wheel(k)*1.8f,Vector3.one*.46f);
                }
                var mountain=r*(68+rng.Next(33))-Vector3.up*11;
                m.Tube(WCoal,WChar,mountain,mountain+Vector3.up*(17+rng.Next(20))-Vector3.right*6,14,0,5);
            }
            for(int j=0;j<20;j++){
                var a=Wheel(j*Mathf.PI*.1f);var b=Wheel((j+1)*Mathf.PI*.1f);
                m.Tube(WHot,WAmber,Vector3.back*19+a*2,Vector3.back*19+b*2,.08f,.08f);
            }
        });
    }
    void TryAnvilExit(Vector3 p,bool pressed){
        if(FlatDistance(p,AnvilGate)>2.25f)return;
        nearbyText=InteractHint("Leave the Anvil and restart this duel later");
        if(!pressed)return;
        if(InBossPractice)FinishBossPractice("Echo released.");
        else{EnterMeridian(AnvilReturn,180);StoryNote("The Spire releases you. Touch it to retry.");}
    }
 }
}
