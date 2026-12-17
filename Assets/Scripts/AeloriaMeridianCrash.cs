using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float MeridianMainShot=10.39f,MeridianCrashImpact=10.85f,MeridianRupture=11.40f,
        MeridianTouchdown=14.04f,MeridianCrashFinish=15.3f;
    const int MeridianDebrisCount=19;
    static readonly Vector3 MeridianImpactPier=new(6.18f,.65f,-43.1f);
    readonly Transform[] meridianDebris=new Transform[MeridianDebrisCount];
    Transform meridianBrokenBow,meridianBrokenStern,meridianBrokenSail,meridianImpactCinders;
    bool meridianLaunchCue,meridianRuptureCue,meridianLandingCue;
    SpriteRenderer meridianCrashRider;
    static Vector3 MeridianBowAt=>IronDockFloor+new Vector3(6.20f,.57f,-40.35f);
    static Vector3 MeridianSternAt=>IronDockFloor+new Vector3(5.27f,.48f,-45.06f);
    static Vector3 MeridianSailAt=>IronDockFloor+new Vector3(7.58f,.44f,-43.93f);
    static Quaternion MeridianBowRest=>Quaternion.Euler(13,28,-29);
    static Quaternion MeridianSternRest=>Quaternion.Euler(-12,8,29);
    static Quaternion MeridianSailRest=>Quaternion.Euler(69,-23,48);
    bool meridianStrikePlayed,meridianPeacefulFlight;
    float meridianWakeAt=-100;
    Transform meridianWreck;
    LineRenderer meridianShot,meridianWake;
    static float FlightResponse(float age,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,age));
    static float MeridianFlightCover(float time)=>FlightResponse(time,MeridianCrashFinish-.67f,MeridianCrashFinish);
    static float MeridianRecoveryCover(float age)=>1-FlightResponse(age,0,1.06f);
    bool MeridianFlightUnderFire=>!meridianPeacefulFlight&&arcOneFlightTime>=9.4f;
    bool MeridianFlightIsHit=>!meridianPeacefulFlight&&arcOneFlightTime>=MeridianCrashImpact;

    void BuildMeridianAmbushInk(){
        if(meridianShot)return;
        LineRenderer Make(string label,Color ink,int count,float width){
            var line=SolObject(label).AddComponent<LineRenderer>();
            line.useWorldSpace=true;line.positionCount=count;line.widthMultiplier=width;
            line.sharedMaterial=ActorPaint(ink,true);
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled=false;
            return line;
        }
        meridianShot=Make("Iron Conclave / arc lamps fire at the skiff",new Color(1,.66f,.30f),8,.19f);
        meridianWake=Make("Wind-skiff / damaged sail sparks",new Color(.82f,.49f,.29f),9,.14f);
    }
    void ResetMeridianCrashCues(){
        meridianLaunchCue=meridianRuptureCue=meridianLandingCue=false;
        HideMeridianAmbushInk();
    }
    void HideMeridianAmbushInk(){
        SetMeridianBreakupVisible(false);
        if(meridianShot)meridianShot.enabled=false;
        if(meridianWake)meridianWake.enabled=false;
    }
    void TickMeridianAmbush(){
        if(!meridianSkiff||meridianPeacefulFlight)return;
        BuildMeridianAmbushInk();
        float t=arcOneFlightTime;
        var hull=meridianSkiff.position;
        bool isMain=t>=MeridianMainShot;
        float from=isMain?MeridianMainShot:9.52f;
        float to=isMain?MeridianCrashImpact:10.06f;
        meridianShot.enabled=t>=from&&t<=to+.13f;
        if(meridianShot.enabled){
            var tower=IronDockFloor+new Vector3(isMain?26:-33,isMain?23:15,19);
            Vector3 end=hull+(isMain?meridianSkiff.up*1.32f:new Vector3(-11,7,-8));
            Vector3 axis=(end-tower).normalized;
            float a=Mathf.Clamp01((t-from)/(to-from));
            Vector3 tip=Vector3.Lerp(tower,end,a);
            for(int i=0;i<8;i++){
                float k=i/7f;
                Vector3 stray=Vector3.up*Mathf.Sin(i*2.41f+a*14)*.19f;
                meridianShot.SetPosition(i,tip-axis*(k*(isMain?9.5f:6.1f))+stray);
            }
            meridianShot.widthMultiplier=isMain?.31f:.11f;
        }
        if(t>=MeridianMainShot&&!meridianLaunchCue){
            meridianLaunchCue=true;PlaySkiffMagicCue(SkiffMagicCue.Launch);
        }
        if(MeridianFlightIsHit&&!meridianStrikePlayed){
            meridianStrikePlayed=true;PlaySkiffMagicCue(SkiffMagicCue.Strike);
        }
        if(t>=MeridianRupture&&!meridianRuptureCue){
            meridianRuptureCue=true;PlaySkiffMagicCue(SkiffMagicCue.Rupture);
        }
        if(t>=MeridianTouchdown&&!meridianLandingCue){
            meridianLandingCue=true;PlaySkiffMagicCue(SkiffMagicCue.Landing);
        }
        if(t>=MeridianCrashImpact)TickMeridianBreakup(t);
        meridianWake.enabled=MeridianFlightIsHit&&t<MeridianCrashFinish;
        if(meridianWake.enabled){
            for(int i=0;i<9;i++){
                float k=i/8f;
                var sparks=new Vector3(Mathf.Sin(i*1.91f+t*12)*(.25f+k*.63f),.97f+k*2.2f,-k*5.6f);
                meridianWake.SetPosition(i,hull+sparks);
            }
        }
    }
    void SetMeridianBreakupVisible(bool visible){
        if(meridianBrokenBow)meridianBrokenBow.gameObject.SetActive(visible);
        if(meridianBrokenStern)meridianBrokenStern.gameObject.SetActive(visible);
        if(meridianBrokenSail)meridianBrokenSail.gameObject.SetActive(visible);
        if(!visible){
            if(meridianImpactCinders)meridianImpactCinders.gameObject.SetActive(false);
            if(meridianCrashRider)meridianCrashRider.gameObject.SetActive(false);
            foreach(var part in meridianDebris)if(part)part.gameObject.SetActive(false);
        }
    }
    SolvathMesh MeridianHalfHull(bool bow){
        var b=new SolvathMesh();
        float dir=bow?1:-1;
        var rim=new[]{new Vector3(-1.31f,0,0),new Vector3(-1.22f,.02f,.77f*dir),
            new Vector3(-.83f,.12f,1.47f*dir),new Vector3(0,.23f,1.94f*dir),
            new Vector3(.82f,.12f,1.47f*dir),new Vector3(1.22f,.02f,.77f*dir),new Vector3(1.31f,0,0)};
        Vector3 Keel(Vector3 a)=>new(a.x*.58f,a.y*.4f-.67f,a.z*.81f);
        for(int i=0;i<rim.Length-1;i++){
            Vector3 a=rim[i],c=rim[i+1];
            b.Quad(69,a,c,Keel(c),Keel(a));
            b.Face(76,Vector3.up*.045f,c,a);
            b.Tube(69,24,a+Vector3.up*.03f,c+Vector3.up*.03f,.04f,.039f,4);
        }
        // Jagged split edge: straw-colored exposed ribs and a charcoal fracture face.
        var last=rim[rim.Length-1];
        b.Quad(68,rim[0],last,Keel(last),Keel(rim[0]));
        for(int i=0;i<9;i++){
            float x=-1.20f+i*.30f,z=-(.15f+(i*13%9)*.085f)*dir;
            Vector3 start=new(x,.015f,.13f*dir),end=new(x*.92f,.05f+(i*7%5)*.05f,z);
            b.Face(i%3==1?69:24,start+Vector3.right*.11f,end,start-Vector3.right*.09f);
            if(i%2==0)b.Tube(69,24,start,end,.047f,.018f,4);
        }
        if(bow)b.Gem(24,74,new Vector3(.04f,.35f,1.14f),new Vector3(.15f,.27f,.14f));
        else{
            b.Tube(69,24,new Vector3(0,0,-.18f),new Vector3(-.09f,1.19f,-.12f),.068f,.040f,5);
            b.Tube(69,24,new Vector3(0,.02f,-1.03f),new Vector3(.46f,.51f,-1.26f),.05f,.035f,5);
        }
        return b;
    }
    SolvathMesh MeridianTornRig(){
        var b=new SolvathMesh();
        b.Tube(69,24,new Vector3(-.02f,-.66f,0),new Vector3(.01f,1.28f,.08f),.072f,.043f,5);
        b.Tube(69,24,new Vector3(-1.45f,1.02f,.04f),new Vector3(1.43f,1.02f,.04f),.047f,.037f,5);
        Vector3[] r={new(-1.42f,1.0f,.035f),new(-.92f,.94f,.067f),new(-.50f,1.01f,.009f),
            new(-.15f,.98f,.04f),new(.28f,.98f,.031f),new(.68f,.94f,.073f),new(1.37f,.98f,.038f)};
        Vector3[] s={new(-1.09f,-.34f,-.43f),new(-.98f,.15f,-.28f),new(-.53f,-.17f,-.45f),
            new(-.08f,.54f,-.24f),new(.30f,.74f,-.12f),new(.84f,.22f,-.36f),new(1.13f,-.22f,-.47f)};
        for(int i=0;i<r.Length-1;i++)b.Quad(i==2||i==4?37:36,r[i],r[i+1],s[i+1],s[i]);
        return b;
    }
    SolvathMesh MeridianShard(int i){
        var b=new SolvathMesh();
        var span=.13f+(i*7%14)*.034f;
        if(i<4)b.Gem(74,i%2==0?24:37,Vector3.zero,new Vector3(span*.4f,span,span*.70f),i);
        else if(i%3==0){
            b.Face(36,new Vector3(-span,.24f,0),new Vector3(span,.15f,0),new Vector3(-span*.17f,-span,.07f));
            b.Face(37,new Vector3(-span,.24f,0),new Vector3(-span*.17f,-span,.07f),new Vector3(span,.15f,0));
        }else b.Tube(69,i%4==0?24:76,new Vector3(-span,-.06f,0),new Vector3(span,.07f,.08f),.08f,.022f,4);
        return b;
    }
    void BuildMeridianBreakup(){
        if(meridianBrokenBow)return;
        meridianBrokenBow=SolRender("Sundered wind-skiff / split forward hull",MeridianHalfHull(true));
        meridianBrokenStern=SolRender("Sundered wind-skiff / split aft hull",MeridianHalfHull(false));
        meridianBrokenSail=SolRender("Sundered wind-skiff / ripped lift-sail and broken mast",MeridianTornRig());
        for(int i=0;i<meridianDebris.Length;i++)meridianDebris[i]=SolRender("Wind-skiff breakup fragment "+i,MeridianShard(i));
        var bed=new SolvathMesh();
        for(int i=0;i<19;i++){
            var x=((i*101%17)-8)*.17f;
            var z=((i*19%23)-11)*.22f;
            bed.Box(i%5==2?74:i%3==0?69:24,new Vector3(x,.062f+(i%3)*.017f,z),
                new Vector3(.09f+(i%4)*.048f,.065f,.12f+(i%3)*.085f),Quaternion.Euler(0,i*113,0));
        }
        meridianImpactCinders=SolRender("Skiff touchdown / hot fragments across the pier",bed);
        meridianCrashRider=SolObject("Wind-skiff crash / the Tether-Walker thrown clear").AddComponent<SpriteRenderer>();
        SetMeridianBreakupVisible(false);
    }
    void TickMeridianCrashRider(float age,Vector3 hull,Quaternion q){
        if(!meridianCrashRider||!storyCamera||walkerPixelFrames==null)return;
        const float throwAt=13.20f,riderGroundAt=14.24f;
        bool visible=age>=throwAt;
        meridianCrashRider.gameObject.SetActive(visible);
        if(!visible)return;
        var rider=meridianCrashRider.transform;
        float a=Mathf.InverseLerp(throwAt,riderGroundAt,age);
        float slide=FlightResponse(age,riderGroundAt,riderGroundAt+.26f);
        Vector3 before=hull+q*new Vector3(-.62f,1.16f,-.38f);
        var pier=VeridiaArrival+Vector3.right*(1-slide)*.44f;
        var p=Vector3.Lerp(before,pier,a)+Vector3.up*(Mathf.Sin(a*Mathf.PI)*1.12f);
        var towards=storyCamera.transform.position-p;towards.y=0;
        var face=towards.sqrMagnitude>.01f?Quaternion.LookRotation(towards):Quaternion.identity;
        rider.SetPositionAndRotation(p,face*Quaternion.Euler(0,0,Mathf.Lerp(51,-74,a)+(slide*11)));
        int frame=a>.82f?pxHurt:pxDodgeStart+Mathf.Clamp(Mathf.FloorToInt(a*7),0,6);
        meridianCrashRider.sharedMaterial=walkerPixelMaterial;
        meridianCrashRider.sprite=walkerPixelFrames[2*pixelFrames+frame];
    }
    void TickMeridianBreakup(float age){
        BuildMeridianBreakup();
        bool ripped=age>=MeridianRupture;
        float d=FlightResponse(age,MeridianRupture,MeridianTouchdown);
        float seat=FlightResponse(age,MeridianTouchdown-.42f,MeridianTouchdown);
        float slide=FlightResponse(age,MeridianTouchdown,MeridianTouchdown+.55f);
        var hull=meridianSkiff.position;
        var q=meridianSkiff.rotation;
        if(ripped){
            meridianSkiff.gameObject.SetActive(false);
            SetMeridianBreakupVisible(true);
            var bow=hull+q*new Vector3(.36f+d*.72f,-d*.44f,1.28f+d*1.78f);
            var stern=hull+q*new Vector3(-.28f-d*.81f,.02f-d*.40f,-1.30f-d*1.8f);
            var sail=hull+q*new Vector3(d*3.65f,1.59f+d*1.35f,-d*3.75f);
            // Reach the metal at visible speed, then short independent slides into the permanent pose.
            meridianBrokenBow.SetPositionAndRotation(Vector3.Lerp(bow,MeridianBowAt-Vector3.forward*(1-slide)*.48f,seat),
                Quaternion.Slerp(q*Quaternion.Euler(15*d,11*d,-76*d),MeridianBowRest,seat));
            meridianBrokenStern.SetPositionAndRotation(Vector3.Lerp(stern,MeridianSternAt+Vector3.forward*(1-slide)*.36f,seat),
                Quaternion.Slerp(q*Quaternion.Euler(-41*d,-28*d,72*d),MeridianSternRest,seat));
            meridianBrokenSail.SetPositionAndRotation(Vector3.Lerp(sail,MeridianSailAt+Vector3.left*(1-slide)*.32f,seat),
                Quaternion.Slerp(q*Quaternion.Euler(139*d,-87*d,124*d),MeridianSailRest,seat));
        }
        for(int i=0;i<meridianDebris.Length;i++){
            // Energized flecks precede the main rip; then splinters tumble with gravity and drift.
            float start=i<4?MeridianCrashImpact+(i%3)*.045f:MeridianRupture+(i%5)*.042f;
            float t=age-start;
            float life=i<4?.57f:1.27f+(i%5)*.25f;
            bool touchdown=i<4&&age>=MeridianTouchdown;
            if(touchdown){t=age-MeridianTouchdown;life=.46f;}
            var part=meridianDebris[i];
            bool alive=t>=0&&t<life;
            part.gameObject.SetActive(alive);
            if(!alive)continue;
            float dir=i%2==0?-1:1;
            var at=touchdown?
                IronDockFloor+MeridianImpactPier+new Vector3(dir*t*(3.15f+i*.9f),t*4.5f-t*t*9,t*(1+i*.6f)):
                hull+q*new Vector3(dir*(.25f+t*(1.20f+(i%6)*.48f)),1.18f+t*(.9f+(i%3)*.62f)-t*t*1.8f,-.2f-t*(.42f+(i%7)*.56f));
            part.SetPositionAndRotation(at,Quaternion.Euler(t*(180+i*31),i*79+t*185,t*(90-i*18)));
            part.localScale=Vector3.one*(1-.51f*Mathf.Clamp01(t/life));
        }
        TickMeridianCrashRider(age,hull,q);
        meridianImpactCinders.gameObject.SetActive(age>=MeridianTouchdown);
        if(age>=MeridianTouchdown)meridianImpactCinders.position=IronDockFloor+MeridianImpactPier-Vector3.up*.60f;
    }
    void ShowMeridianWreck(){
        if(!meridianWreck){
            meridianWreck=SolObject("Shot-down wind-skiff / broken pieces impounded at Veridia").transform;
            void WreckPiece(string label,SolvathMesh geometry,Vector3 at,Quaternion q){
                var piece=SolRender(label,geometry);
                piece.SetParent(meridianWreck,true);
                piece.SetPositionAndRotation(at,q);
            }
            WreckPiece("Impounded broken bow",MeridianHalfHull(true),MeridianBowAt,MeridianBowRest);
            WreckPiece("Impounded broken stern",MeridianHalfHull(false),MeridianSternAt,MeridianSternRest);
            WreckPiece("Impounded shredded lift sail",MeridianTornRig(),MeridianSailAt,MeridianSailRest);
            for(int i=5;i<14;i++){
                float s=(i*13%17)/17f;
                WreckPiece("Smashed skiff plank "+i,MeridianShard(i),
                    IronDockFloor+new Vector3(4.05f+s*3.8f,.105f+(i%3)*.02f,-45.69f+(i*17%23)*.21f),
                    Quaternion.Euler(8,i*43,13+(i%3)*14));
            }
        }
        meridianWreck.gameObject.SetActive(true);
    }
    void DrawMeridianWakeAfterCrash(){
        float age=Time.unscaledTime-meridianWakeAt;
        if(age>=1.10f||age<0)return;
        float cover=MeridianRecoveryCover(age);
        if(cover>.004f)AelFill(0,0,aelW,aelH,new Color(.014f,.014f,.021f,cover));
    }
 }
}
