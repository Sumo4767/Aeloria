using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    [System.Serializable]
    sealed class HorseChronicle {
        public bool owned,mounted;
        public Vector3 parked;
        public float yaw;
    }

    // Clear pocket reserved by the Lantern Refuge dressing, outside the hearth's interact radius.
    static readonly Vector2 AeloriaHorseHitch=new(-23.5f,306.8f);
    const float AelHorseApproach=2.42f,AelHorseMountRange=3.05f;
    const float AelHorseWalk=6.35f,AelHorseTrot=9.35f;
    const float AelHorseHeight=2.58f,AelHorseRadius=.48f;
    bool horseOwned,horseRiding,horseTrot;
    float horseYaw,horseParkYaw,horsePace,horseCycle,horseIdle;
    int horseHoofBeat;
    Vector3 horsePark;
    float horseFootHeight,horseFootRadius,horseFootStep;
    Vector3 horseFootCenter;
    SpriteRenderer horseRenderer;
    Texture2D horseTexture;
    Material horseMaterial;
    Sprite[] horseCels;
    int horseLastCel=-1;

    bool HorseMounted=>horseRiding;
    float HorseCameraLift=>horseRiding?.69f:0;
    bool AeloriaHorseTrotting=>horseRiding&&horseTrot;
    int AeloriaHorseHoofBeat=>horseHoofBeat;
    Vector3 AeloriaHorseFacing=>Quaternion.Euler(0,horseYaw,0)*Vector3.forward;
    Vector3 AelHorseHome=>new(AeloriaHorseHitch.x,SolHeight(AeloriaHorseHitch.x,AeloriaHorseHitch.y)+.06f,AeloriaHorseHitch.y);

    void InitAeloriaHorse(){
        if(!body||horseRenderer)return;
        horseFootHeight=body.height;horseFootRadius=body.radius;horseFootCenter=body.center;horseFootStep=body.stepOffset;
        horsePark=AelHorseHome;horseParkYaw=23;
        var shader=Resources.Load<Shader>("AeloriaPixelPlayer");
        if(!shader||!shader.isSupported)shader=Shader.Find("Sprites/Default");
        if(!shader||!shader.isSupported)return;
        BuildAeloriaHorseCels();
        horseMaterial=new Material(shader){name="Lantern Refuge horse ink"};
        var visual=new GameObject("Lantern Refuge / Bracken and rider");
        visual.transform.SetParent(transform,false);
        horseRenderer=visual.AddComponent<SpriteRenderer>();
        horseRenderer.sharedMaterial=horseMaterial;horseRenderer.enabled=false;
        horseRenderer.sprite=horseCels[0];
    }

    HorseChronicle CaptureAeloriaHorse(){
        // Old worlds need no migration. A mounted save stores both the rider's current place
        // and a sensible park position if that place becomes blocked in a later world art pass.
        if(!horseOwned)return null;
        return new HorseChronicle{owned=true,mounted=horseRiding,
            parked=horseRiding?walker.position:horsePark,yaw=horseRiding?horseYaw:horseParkYaw};
    }
    void RestoreAeloriaHorse(HorseChronicle saved){
        if(horseRiding)SetAeloriaHorseBody(false);
        horseOwned=saved!=null&&saved.owned;horseRiding=horseTrot=false;
        horsePace=horseIdle=horseCycle=0;horseHoofBeat=0;horseLastCel=-1;
        horsePark=AelHorseHome;horseParkYaw=23;
        if(!horseOwned)return;
        if(AelHorseSafeHeading(saved.yaw))horseParkYaw=Mathf.Repeat(saved.yaw,360);
        if(AelHorseFindGround(saved.parked,1.48f,out var point)&&AelHorseClearance(point,1.79f,.44f))
            horsePark=point;
        if(saved.mounted&&horseRenderer&&AelHorseFindGround(walker.position,1.1f,out var below)&&
           Mathf.Abs(below.y-walker.position.y)<.84f&&AelHorseClearance(walker.position,AelHorseHeight,AelHorseRadius)){
            horseYaw=horseParkYaw;horseRiding=true;SetAeloriaHorseBody(true);
            walkerArt.rotation=Quaternion.Euler(0,horseYaw,0);
        }else if(saved.mounted&&AelHorseFindNearbyPark(walker.position,horseParkYaw,out var safe)){
            horsePark=safe;
        }
    }

    static bool AelHorseSafeHeading(float angle)=>!float.IsNaN(angle)&&!float.IsInfinity(angle);
    bool AelHorseFindGround(Vector3 p,float reach,out Vector3 floor){
        floor=default;
        if(!SolvathCanRestore(p))return false;
        var raised=p+Vector3.up*.85f;
        if(!Physics.Raycast(raised,Vector3.down,out var hit,.85f+reach,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||hit.normal.y<.62f)return false;
        floor=hit.point+Vector3.up*.045f;
        return SolvathCanRestore(floor);
    }
    bool AelHorseClearance(Vector3 point,float height,float width){
        float r=width*.86f;
        var lower=point+Vector3.up*(r+.075f);
        var upper=point+Vector3.up*(height-r-.027f);
        return !Physics.CheckCapsule(lower,upper,r,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    bool AelHorseFindNearbyPark(Vector3 origin,float heading,out Vector3 point){
        var q=Quaternion.Euler(0,heading,0);
        // Side pockets first, then the way just traveled. Don't move the rider on dismount.
        for(int i=0;i<6;i++){
            Vector3 local=i switch{
                0=>new Vector3(1.69f,0,-.43f),1=>new Vector3(-1.69f,0,-.43f),
                2=>new Vector3(.71f,0,-2.26f),3=>new Vector3(-.71f,0,-2.26f),
                4=>new Vector3(0,0,2.15f),_=>new Vector3(0,0,-2.55f)};
            var p=origin+q*local;
            if(AelHorseFindGround(p,1.0f,out point)&&Mathf.Abs(point.y-origin.y)<.79f&&
               AelHorseClearance(point,1.82f,.53f)&&
               !Physics.Linecast(origin+Vector3.up*.94f,point+Vector3.up*.84f,Physics.DefaultRaycastLayers,
                   QueryTriggerInteraction.Ignore))return true;
        }
        point=default;return false;
    }
    bool AelHorseThreatNear(float radius){
        bool Threat(Adversary a)=>a!=null&&!a.ally&&!a.down&&a.root&&a.root.gameObject.activeSelf&&
            (a.root.position-walker.position).sqrMagnitude<radius*radius;
        return Threat(rival)||Threat(scout);
    }
    void SetAeloriaHorseBody(bool mounted){
        if(!body||!walkerArt)return;
        bool was=body.enabled;body.enabled=false;
        body.radius=mounted?AelHorseRadius:horseFootRadius;
        body.height=mounted?AelHorseHeight:horseFootHeight;
        body.center=mounted?Vector3.up*(AelHorseHeight*.5f):horseFootCenter;
        body.stepOffset=mounted?Mathf.Min(horseFootStep,.27f):horseFootStep;
        body.enabled=was;
        moveVelocity=Vector3.zero;
        // In particular, never hide the standing avatar if the optional shader failed.
        walkerArt.gameObject.SetActive(!mounted||!horseRenderer);
    }
    bool MountAeloriaHorse(){
        if(!horseOwned||horseRiding||!horseRenderer||screen!=Screen.Play||attack>0||dodge>0)return false;
        if(AeloriaCanSwim(walker.position,false,out _)){StoryNote("Return to shore to mount Bracken.");return false;}
        if(AelHorseThreatNear(6.8f)){
            StoryNote("Bracken shies from the fighting.");return false;
        }
        if(!AelHorseFindGround(walker.position,1.0f,out var floor)||Mathf.Abs(floor.y-walker.position.y)>.72f||
           !AelHorseClearance(walker.position,AelHorseHeight,AelHorseRadius)){
            StoryNote("Move into the open to mount Bracken.");return false;
        }
        horseRiding=true;horseTrot=false;horsePace=horseIdle=horseCycle=0;horseYaw=horseParkYaw;
        SetAeloriaHorseBody(true);walkerArt.rotation=Quaternion.Euler(0,horseYaw,0);
        StoryNote("You mount Bracken. Hold sprint to trot.");return true;
    }
    bool DismountAeloriaHorse(){
        if(!horseRiding)return true;
        if(!AelHorseFindGround(walker.position,.90f,out var floor)||Mathf.Abs(walker.position.y-floor.y)>.70f||
           !AelHorseFindNearbyPark(walker.position,horseYaw,out var safe)){
            if(notice!="Find level ground to dismount.")StoryNote("Find level ground to dismount.");
            return false;
        }
        horsePark=safe;horseParkYaw=horseYaw;horseRiding=horseTrot=false;horsePace=horseIdle=0;
        SetAeloriaHorseBody(false);
        return true;
    }
    void ResetAeloriaHorseAfterFall(){
        if(!horseOwned||!horseRiding)return;
        horseRiding=horseTrot=false;horsePace=horseCycle=horseIdle=0;horsePark=AelHorseHome;horseParkYaw=23;
        SetAeloriaHorseBody(false);
    }

    bool TryContextAeloriaHorse(Vector3 p,bool pressed){
        if(!horseRenderer||horseRiding||screen!=Screen.Play)return false;
        Vector3 target=horseOwned?horsePark:AelHorseHome;
        if(Mathf.Abs(p.y-target.y)>2.0f||FlatDistance(p,target)>AelHorseApproach)return false;
        nearbyText=InteractHint(horseOwned?"Mount Bracken":"Take Bracken's reins");
        if(pressed){
            if(horseOwned)MountAeloriaHorse();
            else{
                horseOwned=true;horsePark=AelHorseHome;horseParkYaw=23;
                StoryNote("Bracken is yours. Approach to mount, or use the horse binding to call him.");
            }
        }
        return true;
    }
    void ToggleAeloriaHorse(){
        if(screen!=Screen.Play||!horseRenderer)return;
        if(horseRiding){if(DismountAeloriaHorse())StoryNote("Bracken waits where you left him.");return;}
        if(!horseOwned){StoryNote("Find a horse at Lantern Refuge.");return;}
        if(AeloriaCanSwim(walker.position,false,out _)){StoryNote("Return to shore to call Bracken.");return;}
        if(FlatDistance(walker.position,horsePark)<=AelHorseMountRange&&Mathf.Abs(walker.position.y-horsePark.y)<2.0f){
            MountAeloriaHorse();return;
        }
        if(AelHorseThreatNear(11)||attack>0||dodge>0){
            StoryNote("Wait until the fighting passes to call Bracken.");return;
        }
        if(!AelHorseFindGround(walker.position,.95f,out _)||!AelHorseFindNearbyPark(walker.position,yaw,out var near)){
            StoryNote("Find a clear stretch of road to call Bracken.");return;
        }
        // Recall never mounts or teleports the player, and leaves the horse in a real clear space.
        horsePark=near;horseParkYaw=yaw;horseIdle=0;
        StoryNote("Bracken comes when called. Press the horse binding again to mount.");
    }

    bool TryMoveAeloriaHorse(Vector3 wish,bool trot,float dt,out float speed){
        speed=0;
        if(!horseRiding)return false;
        if(!body||!walker||dt<=0)return true;
        if(walker.position.y<-10.5f||!SolvathCanRestore(walker.position)){
            ResetAeloriaHorseAfterFall();ResetDefense(false);SetWalker(SolvathRespawnPosition());return true;
        }

        bool request=wish.sqrMagnitude>.012f;
        var facing=AeloriaHorseFacing;
        if(request){
            float desired=Mathf.Atan2(wish.x,wish.z)*Mathf.Rad2Deg;
            float turn=Mathf.Lerp(188f,103f,Mathf.Clamp01(horsePace/AelHorseTrot));
            horseYaw=Mathf.MoveTowardsAngle(horseYaw,desired,turn*dt);
            facing=AeloriaHorseFacing;
        }
        float guided=request?Mathf.Lerp(.22f,1f,Mathf.InverseLerp(-.4f,.83f,Vector3.Dot(facing,wish))):0f;
        float requested=(trot?AelHorseTrot:AelHorseWalk)*guided;
        float accel=requested>horsePace?(trot?7.7f:9.5f):(!request?19f:15f);
        horsePace=Mathf.MoveTowards(horsePace,requested,accel*dt);

        // The controller remains authoritative. Look a short distance ahead, not an entire tile:
        // do not drive off a steep ledge, into the river, or down the side of a bridge deck.
        if(horsePace>.08f){
            Vector3 next=walker.position+facing*Mathf.Max(.50f,horsePace*dt+.22f);
            if(!AelHorseFindGround(next,1.3f,out var ahead)||walker.position.y-ahead.y>.72f||
               ahead.y-walker.position.y>.68f)
                horsePace=0;
        }
        fall=body.isGrounded?-2f:Mathf.Max(-25f,fall-22f*dt);
        var flags=body.Move((facing*horsePace+Vector3.up*fall)*dt);
        if((flags&CollisionFlags.Sides)!=0)horsePace=Mathf.Min(horsePace,2.0f);
        if(walker.position.y<-10.5f||!SolvathCanRestore(walker.position)){
            ResetAeloriaHorseAfterFall();ResetDefense(false);SetWalker(SolvathRespawnPosition());return true;
        }

        walkerArt.rotation=Quaternion.Euler(0,horseYaw,0);
        Vector3 velocity=body.velocity;
        speed=new Vector2(velocity.x,velocity.z).magnitude;
        if(speed<.16f&&request)horsePace=Mathf.Min(horsePace,1.1f);
        horseTrot=horseTrot?speed>6.35f:trot&&speed>6.8f;
        if(speed>.25f&&body.isGrounded){
            float old=horseCycle;
            float next=old+speed*dt*(horseTrot?.37f:.29f);
            horseHoofBeat+=Mathf.FloorToInt(next*2f)-Mathf.FloorToInt(old*2f);
            horseCycle=Mathf.Repeat(next,1f);
        }else if(speed<.25f) horseIdle+=dt;
        return true;
    }

    void TickAeloriaHorsePresentation(){
        if(!horseRenderer||!storyCamera||!walker)return;
        bool present=sessionStarted&&screen!=Screen.Title&&screen!=Screen.Intro&&
            !(screen==Screen.Settings&&settingsReturn==Screen.Title);
        horseRenderer.enabled=present;
        if(!present)return;
        Vector3 world=horseRiding?walker.position:horseOwned?horsePark:AelHorseHome;
        float heading=horseRiding?horseYaw:horseOwned?horseParkYaw:23f;
        var cam=storyCamera.transform;
        Vector3 view=Vector3.ProjectOnPlane(cam.position-world,Vector3.up);
        if(view.sqrMagnitude<.001f)view=-cam.forward;
        float angle=Vector3.SignedAngle(Quaternion.Euler(0,heading,0)*Vector3.forward,view,Vector3.up);
        int direction=Mathf.Clamp(Mathf.FloorToInt((Mathf.Abs(angle)+22.5f)/45f),0,4);
        bool frozen=screen!=Screen.Play;
        bool moving=horseRiding&&!frozen&&horsePace>.55f&&body.isGrounded;
        float clock=horseRiding?horseIdle:Time.unscaledTime;
        int cel=moving?3+(horseTrot?8:0)+Mathf.Clamp(Mathf.FloorToInt(horseCycle*8),0,7):
            frozen?0:Mathf.FloorToInt(Mathf.Repeat(clock*1.1f,3f));
        int frame=(direction+(horseRiding?5:0))*HorseFrameCount+cel;
        if(horseLastCel!=frame){horseRenderer.sprite=horseCels[frame];horseLastCel=frame;}
        horseRenderer.flipX=angle<0f&&direction>0&&direction<4;
        horseRenderer.transform.SetPositionAndRotation(world,cam.rotation);
    }

    void DisposeAeloriaHorse(){
        if(horseRenderer)Destroy(horseRenderer.gameObject);
        if(horseCels!=null)foreach(var sprite in horseCels)if(sprite)Destroy(sprite);
        if(horseTexture)Destroy(horseTexture);
        if(horseMaterial)Destroy(horseMaterial);
    }
 }
}
