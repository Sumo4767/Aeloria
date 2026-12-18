using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float ApexLiftDuration=5.35f;
    const string ApexLiftCabinLabel="Gilded Apex - service lift carriage";
    Transform apexLiftCabin;
    bool apexLiftRiding,apexLiftAscending;
    float apexLiftStarted,apexLiftProgress;

    static Vector3 ApexLiftRailPoint(float t){
        t=Mathf.Clamp01(t);
        var p=Vector3.Lerp(ApexFoundryLift,ApexEntry,t);
        // The tram crests the edge rail, then lowers to the flush Apex landing.
        float overhead=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.7f);
        return p+Vector3.up*(6.7f*overhead);
    }

    static Vector3 ApexLiftRiderFoot(float t)=>ApexLiftRailPoint(t);
    static float ApexLiftEase(float t){
        t=Mathf.Clamp01(t);
        return t*t*t*(10f+t*(-15f+6f*t));
    }

    void BuildApexLiftVisual(){
        if(apexLiftCabin||!veridiaIronDockRoot)return;
        var rail=new SolvathMesh();
        void Rail(Vector3 a,Vector3 b,float radius){
            VeridiaTubeBrace(rail,a,b,radius);
        }
        const int spans=17;
        foreach(float side in new[]{-1f,1f}){
            Vector3 Offset(float t)=>ApexLiftRailPoint(t)-IronDockFloor+new Vector3(0,3.05f,side*1.58f);
            for(int i=0;i<spans;i++)Rail(Offset(i/(float)spans),Offset((i+1)/(float)spans),.078f);
            for(int i=0;i<=spans;i+=4){
                var p=Offset(i/(float)spans);
                // Periodic cross ties keep the lift suspended even against a bright sky.
                Rail(p,p-new Vector3(0,0,3.16f)*side,.061f);
                rail.Box(ViCopper,p,new Vector3(.21f,.22f,.22f),Quaternion.identity);
            }
        }
        var begin=ApexFoundryLift-IronDockFloor;
        foreach(float side in new[]{-1f,1f}){
            var p=begin+new Vector3(-1.9f,0,side*1.62f);
            Rail(p-Vector3.up*.26f,p+Vector3.up*3.15f,.15f);
            rail.Box(ViRim,p+Vector3.up*3.07f,new Vector3(.58f,.26f,.45f),Quaternion.identity);
        }
        VeridiaRender("Gilded Apex / suspended lift rails and drive",rail);
        var car=new SolvathMesh();
        void Box(int ink,float x,float y,float z,float a,float b,float c)=>
            car.Box(ink,new Vector3(x,y,z),new Vector3(a,b,c),Quaternion.identity);
        void Brace(Vector3 a,Vector3 b,float r)=>VeridiaTubeBrace(car,a,b,r);
        // Walker feet are on the visible floor, not a floating platform above them.
        Box(ViIron,0,-.16f,0,3.50f,.26f,2.88f);
        Box(ViRim,0,-.042f,0,3.58f,.078f,2.95f);
        for(int i=-6;i<=6;i++)Box(i%3==0?ViCopper:ViSteel,i*.255f,.001f,0,.09f,.027f,2.75f);
        foreach(float side in new[]{-1f,1f}){
            Box(ViRim,0,.77f,side*1.39f,3.54f,.080f,.098f);
            Box(ViIron,0,.25f,side*1.39f,3.52f,.060f,.074f);
            for(int i=-3;i<=3;i++)Box(i%3==0?ViCopper:ViIron,i*.53f,.42f,side*1.39f,.065f,.75f,.086f);
            // Thin frame at the rear; the sides stay open for the moving-deck view.
            Box(ViCopper,-1.39f,1.61f,side*1.37f,.11f,2.20f,.11f);
            Box(ViSteel,-1.42f,2.72f,side*1.35f,.22f,.13f,.21f);
            Box(ViIron,-.79f,2.86f,side*1.55f,1.61f,.15f,.15f);
            Box(ViCopper,-.78f,3.03f,side*1.58f,.66f,.24f,.31f);
            Box(ViAmber,-.50f,2.58f,side*1.34f,.26f,.25f,.24f);
            Brace(new Vector3(-1.40f,.28f,side*1.36f),new Vector3(-.53f,.76f,side*1.36f),.042f);
        }
        Box(ViRim,-1.42f,2.71f,0,.18f,.10f,2.82f);
        Box(ViCopper,-1.42f,2.71f,0,.25f,.15f,.50f);
        VeridiaRender(ApexLiftCabinLabel,car);
        apexLiftCabin=veridiaIronDockRoot.Find(ApexLiftCabinLabel);
        if(apexLiftCabin)apexLiftCabin.position=ApexFoundryLift;
    }

    bool BeginApexLiftRide(bool ascending){
        if(apexLiftRiding||screen!=Screen.Play||!ApexAdmitted||InBossPractice||!walker||!body)return false;
        var departure=ascending?ApexFoundryLift:ApexEntry;
        if(!NearMeridian(walker.position,departure,ascending?3.25f:2.55f))return false;
        if(HorseMounted&&!DismountAeloriaHorse()){StoryNote("Leave Bracken safely on the deck first.");return false;}
        BuildApexLiftVisual();
        CancelBladeForDodge();ClearSchoolEffects();ClearTetherArts();ResetDefense(false);
        fall=attack=dodge=0;moveVelocity=Vector3.zero;
        apexLiftRiding=true;apexLiftAscending=ascending;apexLiftStarted=Time.unscaledTime;apexLiftProgress=0f;
        body.enabled=false;
        walker.position=departure;
        walkerArt.rotation=Quaternion.Euler(0,ascending?90:270,0);
        if(apexLiftCabin)apexLiftCabin.position=departure;
        SetStoryScreen(Screen.ApexLiftRide);
        UpdateStoryCamera(true);
        return true;
    }

    void TickApexLiftRide(bool skip){
        if(!apexLiftRiding||screen!=Screen.ApexLiftRide)return;
        float phase=(Time.unscaledTime-apexLiftStarted)/ApexLiftDuration;
        AdvanceApexLiftRide(skip?1f:phase);
    }

    void AdvanceApexLiftRide(float phase){
        if(!apexLiftRiding||screen!=Screen.ApexLiftRide)return;
        apexLiftProgress=Mathf.Max(apexLiftProgress,Mathf.Clamp01(phase));
        float position=ApexLiftEase(apexLiftProgress);
        float t=apexLiftAscending?position:1-position;
        walker.position=ApexLiftRiderFoot(t);
        if(apexLiftCabin)apexLiftCabin.position=walker.position;
        if(apexLiftProgress<1f)return;
        bool ascending=apexLiftAscending;
        apexLiftRiding=false;
        SetStoryScreen(Screen.Play);
        EnterMeridian(ascending?ApexEntry:ApexFoundryLift,90);
        SaveWorld();
        StoryNote(ascending?"Gilded Apex.":"Maintenance Vista.");
    }

    Vector3 ApexLiftSafeSave(Vector3 ordinary)=>apexLiftRiding?
        (apexLiftAscending?ApexFoundryLift:ApexEntry):ordinary;

    void ResetApexLiftRide(){
        if(apexLiftRiding&&body)body.enabled=true;
        apexLiftRiding=false;apexLiftProgress=0;
    }

    void ApexLiftCamera(out Vector3 eye,out Vector3 look,out float fov){
        var from=walker.position;
        // Keep the carriage and rider readable while the two decks slide through the background.
        float drift=Mathf.Sin(apexLiftProgress*Mathf.PI)*1.3f;
        look=from+new Vector3(apexLiftAscending?.96f:-.82f,1.26f,.12f);
        var offset=new Vector3(apexLiftAscending?-5.25f:5.20f,2.85f+drift,-4.75f);
        var probe=look+offset;
        if(Physics.Linecast(look,probe,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            // Near the balcony rail, pull into the carriage rather than clipping through the deck.
            var dir=offset.normalized;
            probe=look+dir*Mathf.Max(1.2f,hit.distance-.28f);
        }
        eye=probe;fov=62f+Mathf.Clamp01(drift)*3f;
    }

    void DrawApexLiftRide(){
        AelFill(0,0,aelW,32,aelBlack);
        AelFill(0,aelH-68,aelW,68,aelBlack);
        AelLabel(27,aelH-55,380,27,apexLiftAscending?"CROWN OF BRASS / ASCENDING":"CROWN OF BRASS / DESCENDING",13,aelGold,true);
        AelFill(27,aelH-21,203,2,aelDull);
        AelFill(27,aelH-21,203*apexLiftProgress,2,aelGold);
        if(AelAction(aelW-184,aelH-53,158,39,"Skip ride [Esc]"))TickApexLiftRide(true);
    }
 }
}
