using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum TutorialLesson { MoveLook, Sprint, Dash, Blade, Guard, Exit }
    static readonly Vector3 TutorialOrigin=new(0,1180,0);
    static readonly Vector3 TutorialSpawn=new(0,.13f,-6.1f);
    static readonly Vector3 TutorialGate=new(0,1.45f,7.8f);
    readonly List<Material> tutorialMats=new();
    readonly List<Transform> tutorialIsles=new();
    GameObject tutorialStage;
    Transform tutorialWarden,tutorialHalo,tutorialBlade,tutorialGateRing,tutorialSignal;
    Adversary tutorialTarget;
    TutorialLesson tutorialLesson;
    bool tutorialSkip,tutorialFog;
    float tutorialWalk,tutorialLook,tutorialSprint,tutorialSwing;
    CameraClearFlags tutorialPriorClear;
    Color tutorialPriorBackground;

    void EnterControlTutorial(){
        BuildControlTutorial();
        tutorialLesson=TutorialLesson.MoveLook;
        tutorialSkip=false;
        tutorialWalk=tutorialLook=tutorialSprint=tutorialSwing=0;
        tutorialFog=RenderSettings.fog;RenderSettings.fog=false;
        tutorialPriorClear=storyCamera.clearFlags;tutorialPriorBackground=storyCamera.backgroundColor;
        storyCamera.clearFlags=CameraClearFlags.SolidColor;storyCamera.backgroundColor=new Color(.032f,.021f,.089f);
        SetStoryScreen(Screen.Tutorial);
        RecoverTutorialFooting();UpdateControlTutorialCamera(true);
    }
    void RecoverTutorialFooting(){
        fall=attack=0;CancelBladeFeedback();ResetDefense(true);
        yaw=0;pitch=17;
        body.enabled=false;walker.position=TutorialOrigin+TutorialSpawn;body.enabled=true;
        walkerArt.rotation=Quaternion.identity;
    }
    void LeaveControlTutorial(bool enterWorld){
        if(screen!=Screen.Tutorial)return;
        tutorialSkip=false;attack=0;CancelBladeFeedback();ResetDefense(true);fall=0;
        DisposeControlTutorial();
        yaw=0;pitch=13;SetWalker(Home);
        if(enterWorld){
            SetStoryScreen(Screen.Play);UpdateStoryCamera(true);
            StoryNote("Ashward Basin. Follow the lanterns or explore on your own.");
        }else sessionStarted=false;
    }
    void DisposeControlTutorial(){
        if(!tutorialStage)return;
        RenderSettings.fog=tutorialFog;
        if(storyCamera){
            storyCamera.clearFlags=tutorialPriorClear;storyCamera.backgroundColor=tutorialPriorBackground;
        }
        tutorialStage.SetActive(false);Destroy(tutorialStage);tutorialStage=null;tutorialTarget=null;
        tutorialIsles.Clear();
        foreach(var mat in tutorialMats)if(mat)Destroy(mat);
        tutorialMats.Clear();
    }
    void AdvanceTutorial(TutorialLesson next){
        tutorialLesson=next;
        tutorialSwing=0;
        AeloriaMenuSound(false);
    }
    void OpenTutorialSkip(bool open){
        tutorialSkip=open;
        Cursor.lockState=open?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=open;
        heldToRelease=true;
        ResetDefense(false);attack=0;CancelBladeFeedback();
    }
    Vector3 TutorialLocal=>walker.position-TutorialOrigin;
    static float TutorialPlanarDistance(Vector3 from,Vector3 to){
        var delta=from-to;delta.y=0;return delta.magnitude;
    }
    static bool TutorialEnteredGate(Vector3 from)=>TutorialPlanarDistance(from,TutorialGate)<2.25f;
    bool TickControlTutorial(Keyboard keys,Mouse mouse){
        if(screen!=Screen.Tutorial)return false;
        if(escapePressed){OpenTutorialSkip(!tutorialSkip);return true;}
        if(tutorialSkip){
            if(keys?.enterKey.wasPressedThisFrame==true||keys?.numpadEnterKey.wasPressedThisFrame==true)
                LeaveControlTutorial(true);
            return true;
        }
        if(!BoundHeld(Binding.Blade,keys))heldToRelease=false;
        float dt=Mathf.Min(.045f,Time.unscaledDeltaTime);
        if(dt<=0)return true;
        combatClock+=dt;TickDefense(dt);
        var view=mouse!=null&&Cursor.lockState==CursorLockMode.Locked?mouse.delta.ReadValue():Vector2.zero;
        float turn=view.x*.118f*lookSensitivity, tilt=view.y*.10f*lookSensitivity;
        yaw+=turn;pitch=Mathf.Clamp(pitch-tilt*(invertLook?-1:1),4,58);
        if(tutorialLesson==TutorialLesson.MoveLook)tutorialLook+=Mathf.Abs(turn)+Mathf.Abs(tilt)*.6f;
        var walk=CameraRelativeMove(keys);
        bool dashTap=BoundDown(Binding.Dash,keys);
        if(dashTap)BeginTetherDash(walk);
        SetGuardInput(!dashTap&&BoundDown(Binding.Guard,keys),BoundHeld(Binding.Guard,keys));
        if(!dashTap&&!heldToRelease&&BoundDown(Binding.Blade,keys)&&Cursor.lockState==CursorLockMode.Locked)
            QueuePlayerBlade(walk);
        bool dashing=dodge>0;
        bool sprinting=BoundHeld(Binding.Sprint,keys)&&!dashing&&!guardHeld&&attack<=0;
        fall=body.isGrounded?-2f:Mathf.Max(-25f,fall-22f*dt);
        if(!dashing){
            float pace=guardHeld||guardParryLeft>0?2.07f:attack>0?2.48f:sprinting?5.45f:4f;
            moveVelocity=Vector3.MoveTowards(moveVelocity,walk*pace,dt*29f);
        }else{
            moveVelocity=dashDirection*DashSpeed(Mathf.Clamp01(1-(dodge-dt*.5f)/DashDuration));
            dodge=Mathf.Max(0,dodge-dt);
            if(dodge<=0)moveVelocity=Vector3.ClampMagnitude(moveVelocity,2.8f);
        }
        var before=walker.position;
        body.Move((moveVelocity+Vector3.up*fall)*dt);
        if(!dashing&&!guardHeld&&guardParryLeft<=0&&attack<=0&&walk.sqrMagnitude>.001f)
            walkerArt.rotation=Quaternion.Slerp(walkerArt.rotation,Quaternion.LookRotation(walk),1-Mathf.Exp(-dt*14));
        if(TutorialLocal.y< -8f||TutorialPlanarDistance(TutorialLocal,Vector3.zero)>18f){
            RecoverTutorialFooting();TickTutorialScenery(dt);return true;
        }
        float travel=TutorialPlanarDistance(before,walker.position);
        if(tutorialLesson==TutorialLesson.MoveLook){
            if(walk.sqrMagnitude>.001f&&!dashing)tutorialWalk+=travel;
            if(tutorialWalk>=1.75f&&tutorialLook>=10f)AdvanceTutorial(TutorialLesson.Sprint);
        }else if(tutorialLesson==TutorialLesson.Sprint){
            if(sprinting&&body.isGrounded&&walk.sqrMagnitude>.001f&&travel/dt>=4.7f)tutorialSprint+=travel;
            if(tutorialSprint>=2.55f)AdvanceTutorial(TutorialLesson.Dash);
        }else if(tutorialLesson==TutorialLesson.Dash&&dashing&&dodge>0&&dodge<DashDuration*.61f)
            AdvanceTutorial(TutorialLesson.Blade);
        TickStrike(dt);TickBladeFeedback(dt);TickTutorialWarden(dt);
        TickDefenseVisuals(dt);AnimateAeloriaPlayer(dt,travel/dt,body.isGrounded);
        TickTutorialScenery(dt);
        if(tutorialLesson==TutorialLesson.Exit&&TutorialEnteredGate(TutorialLocal)&&BoundDown(Binding.Interact,keys))
            LeaveControlTutorial(true);
        return true;
    }
    void ResolveTutorialBlade(){
        if(tutorialLesson!=TutorialLesson.Blade||!InBladeArc(tutorialTarget,out _))return;
        ConfirmBladeImpact(tutorialTarget,false);
        AdvanceTutorial(TutorialLesson.Guard);
    }
    void TickTutorialWarden(float dt){
        if(!tutorialWarden)return;
        Vector3 direction=walker.position-tutorialWarden.position;direction.y=0;
        float distance=direction.magnitude;
        if(distance>.001f)
            tutorialWarden.rotation=Quaternion.Slerp(tutorialWarden.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*8f));
        if(tutorialLesson!=TutorialLesson.Guard||distance>3.15f||distance<.42f){
            tutorialSwing=0;tutorialBlade.localRotation=Quaternion.Euler(0,0,-31);
            tutorialSignal.gameObject.SetActive(false);return;
        }
        float prior=tutorialSwing;tutorialSwing+=dt;
        if(tutorialSwing>1.94f)tutorialSwing=0;
        float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.92f,tutorialSwing));
        float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.96f,1.12f,tutorialSwing));
        tutorialBlade.localRotation=Quaternion.Euler(Mathf.Lerp(0,75,down),0,-31f+lift*108f-down*174f);
        tutorialSignal.gameObject.SetActive(tutorialSwing>.26f&&tutorialSwing<1.05f);
        tutorialSignal.localScale=Vector3.one*(.16f+lift*.34f);
        if(prior<1.02f&&tutorialSwing>=1.02f){
            ResolveGuardStrike(tutorialTarget,15f,out bool blocked);
            if(blocked)AdvanceTutorial(TutorialLesson.Exit);
        }
    }

    void UpdateControlTutorialCamera(bool snap){
        var look=walker.position+Vector3.up*1.55f;
        var eye=look+Quaternion.Euler(pitch,yaw,0)*Vector3.back*6.4f;
        var t=storyCamera.transform;float a=snap?1:1-Mathf.Exp(-Time.unscaledDeltaTime*18);
        t.position=Vector3.Lerp(t.position,eye,a);
        t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(look+Vector3.up*.5f-t.position),a);
        storyCamera.fieldOfView=59;
    }
    void TickTutorialScenery(float dt){
        float seconds=Time.unscaledTime;
        for(int i=0;i<tutorialIsles.Count;i++){
            var piece=tutorialIsles[i];
            piece.Rotate(new Vector3(3f+i%5,4f+i%7,2f+i%3)*dt,Space.Self);
        }
        tutorialHalo.Rotate(Vector3.forward,dt*28,Space.Self);
        tutorialGateRing.Rotate(Vector3.forward,dt*(tutorialLesson==TutorialLesson.Exit?23:4),Space.Self);
    }

    Material TutorialPaint(int rgb){
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader||!shader.isSupported)shader=Shader.Find("Unlit/Color");
        if(!shader||!shader.isSupported)shader=Resources.Load<Shader>("AeloriaWeatheredWorld");
        var mat=new Material(shader){name="Hush Between / "+rgb.ToString("X6")};
        var c=(Color)new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
        if(mat.HasProperty("_Color"))mat.SetColor("_Color",c);
        tutorialMats.Add(mat);return mat;
    }
    Transform TutorialGroup(string label,Transform parent,Vector3 local){
        var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=local;return t;
    }
    Transform TutorialCube(string label,Transform parent,Vector3 local,Vector3 scale,Material pigment,bool solid=false){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=label;var t=g.transform;t.SetParent(parent,false);t.localPosition=local;t.localScale=scale;
        if(!solid){
            var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);
        }
        var mr=g.GetComponent<Renderer>();mr.sharedMaterial=pigment;
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
        return t;
    }
    void BuildControlTutorial(){
        var stage=TutorialGroup("Tutorial / The Hush Between",transform,TutorialOrigin);tutorialStage=stage.gameObject;
        var dark=TutorialPaint(0x221e3e);var purple=TutorialPaint(0x3e325b);var stone=TutorialPaint(0x575076);
        var edge=TutorialPaint(0x776b96);var cyan=TutorialPaint(0x7fd4ce);var gold=TutorialPaint(0xe2ad65);
        var voidPink=TutorialPaint(0x9c5b95);var bright=TutorialPaint(0xd3b4e9);
        TutorialCube("Floating platform / collision",stage,new Vector3(0,-.39f,0),new Vector3(17,.78f,21),dark,true);
        var rng=new System.Random(837442);
        for(int x=0;x<6;x++)for(int z=0;z<8;z++){
            Material pigment=rng.Next(5)==0?purple:rng.Next(3)==0?edge:stone;
            Vector3 at=new(-7.06f+x*2.82f,.016f,-9.10f+z*2.60f);
            TutorialCube("Stepped floor tile",stage,at,new Vector3(2.73f,.035f,2.48f),pigment);
            if(rng.Next(3)==0)TutorialCube("Stone scoring",stage,at+new Vector3(.36f,.024f,0),new Vector3(.07f,.012f,.55f),dark);
        }
        for(int i=0;i<14;i++){
            float x=((float)rng.NextDouble()-.5f)*14,z=((float)rng.NextDouble()-.5f)*19;
            var root=TutorialCube("Hanging foundation shard",stage,new Vector3(x,-1.5f-i%3*.48f,z),new Vector3(1.5f+i%3,.9f+i%5*.4f,1.4f+i%3*.25f),i%3==0?dark:purple);
            root.localRotation=Quaternion.Euler(i*7%27,45+i*17,i*13%29);
        }
        for(int i=0;i<6;i++){
            float x=i%2==0?-7.7f:7.7f,z=-8f+(i/2)*5.8f;
            TutorialCube("Obelisk base",stage,new Vector3(x,.29f,z),new Vector3(.8f,.58f,.8f),dark);
            TutorialCube("Obelisk",stage,new Vector3(x,1.15f,z),new Vector3(.42f,1.68f,.42f),purple);
            var gem=TutorialCube("Levitation gem",stage,new Vector3(x,2.18f,z),Vector3.one*.26f,i%3==0?voidPink:cyan);
            tutorialIsles.Add(gem);
        }
        for(int i=0;i<92;i++){
            float angle=(float)rng.NextDouble()*2f*Mathf.PI,distance=21+(float)rng.NextDouble()*53;
            float height=-12+(float)rng.NextDouble()*36;
            Vector3 at=new(Mathf.Sin(angle)*distance,height,Mathf.Cos(angle)*distance);
            float size=i%10==0?.34f:.08f+(float)rng.NextDouble()*.16f;
            TutorialCube("Distant fragment of light",stage,at,new Vector3(size,size,i%10==0?size*.68f:size),i%4==0?voidPink:i%3==0?cyan:bright);
            if(i%5==0){
                var island=TutorialCube("Floating slate shard",stage,at-Vector3.up*(2f+i%4),new Vector3(3f+i%4,1.75f+i%4*.65f,2.2f+i%2),i%3==0?dark:purple);
                island.localRotation=Quaternion.Euler(i*19,i*27,i*13);
                tutorialIsles.Add(island);
            }
        }
        for(int i=0;i<72;i++){
            float ang=i*(Mathf.PI*2f/72f);
            var ring=TutorialCube("Broken celestial arc",stage,new Vector3(Mathf.Cos(ang)*13,7f+Mathf.Sin(ang)*13,31f),
                new Vector3(.8f,.10f,.17f),i%7==0?cyan:purple);
            ring.localRotation=Quaternion.Euler(0,0,i*5+90);
        }
        tutorialWarden=TutorialGroup("Slate Warden",stage,new Vector3(0,0,2.15f));
        TutorialCube("Apron",tutorialWarden,new Vector3(0,.25f,0),new Vector3(.92f,.49f,.74f),dark);
        TutorialCube("Chest",tutorialWarden,new Vector3(0,.93f,0),new Vector3(.81f,.83f,.52f),purple);
        TutorialCube("Copper inset",tutorialWarden,new Vector3(0,1.02f,.275f),new Vector3(.39f,.24f,.05f),gold);
        TutorialCube("Helm",tutorialWarden,new Vector3(0,1.62f,0),new Vector3(.47f,.48f,.49f),stone);
        TutorialCube("Sight slit",tutorialWarden,new Vector3(0,1.66f,.25f),new Vector3(.33f,.08f,.07f),cyan);
        tutorialHalo=TutorialGroup("Orbiting halo",tutorialWarden,new Vector3(0,2.14f,.03f));
        TutorialCircle(tutorialHalo,14,.34f,.105f,.07f,cyan);
        tutorialBlade=TutorialGroup("Warden swing pivot",tutorialWarden,new Vector3(.54f,1.19f,.10f));
        TutorialCube("Copper guard",tutorialBlade,new Vector3(0,.31f,0),new Vector3(.39f,.10f,.14f),gold);
        TutorialCube("Training blade",tutorialBlade,new Vector3(0,.85f,0),new Vector3(.14f,1.02f,.12f),bright);
        tutorialSignal=TutorialGroup("Amber tell",tutorialWarden,new Vector3(0,2.62f,0));
        TutorialCube("Tell crystal",tutorialSignal,Vector3.zero,Vector3.one,gold).localRotation=Quaternion.Euler(0,0,45);
        tutorialSignal.gameObject.SetActive(false);
        tutorialTarget=new Adversary{root=tutorialWarden,max=100,health=100,type=Scout};
        var gate=TutorialGroup("Ashward crossing",stage,TutorialGate);
        TutorialCube("Crossing plinth",gate,Vector3.down*1.38f,new Vector3(3.45f,.13f,1.34f),edge);
        TutorialCircle(gate,24,1.38f,.32f,.18f,gold);
        tutorialGateRing=TutorialGroup("Crossing / turning inner ring",gate,Vector3.zero);
        TutorialCircle(tutorialGateRing,16,1.04f,.31f,.05f,cyan);
        for(int i=0;i<11;i++){
            var piece=TutorialCube("Fractured mirror",tutorialGateRing,new Vector3(0,(i-5)*.116f,.03f),
                new Vector3(1.7f-Mathf.Abs(i-5)*.16f,.035f,.02f),i%3==0?voidPink:purple);
            piece.localRotation=Quaternion.Euler(0,0,(i-5)*3f);
        }
    }
    void TutorialCircle(Transform group,int count,float radius,float length,float weight,Material paint){
        for(int i=0;i<count;i++){
            float angle=i*(360f/count),radians=angle*Mathf.Deg2Rad;
            var q=TutorialCube("Ring segment",group,new Vector3(Mathf.Cos(radians)*radius,Mathf.Sin(radians)*radius,0),
                 new Vector3(length,weight,weight),paint);
            q.localRotation=Quaternion.Euler(0,0,angle+90);
        }
    }

    void DrawControlTutorial(){
        const float width=664, height=100;
        float x=(aelW-width)*.5f,y=aelH-132;
        int step=(int)tutorialLesson+1;
        string title="",bodyText="";
        switch(tutorialLesson){
            case TutorialLesson.MoveLook:
                title="Find your footing";
                bodyText="Walk with "+BoundName(Binding.Forward)+" / "+BoundName(Binding.Left)+" / "+BoundName(Binding.Backward)+" / "+BoundName(Binding.Right)+" and move the mouse to look around.";
                if(tutorialWalk>=1.75f)bodyText="Move the mouse to look around.";
                else if(tutorialLook>=10f)bodyText="Take a few steps with your movement keys.";
                break;
            case TutorialLesson.Sprint:
                title="Pick up the pace";bodyText="Hold "+BoundName(Binding.Sprint)+" and move to sprint.";break;
            case TutorialLesson.Dash:
                title="Slip past danger";bodyText="Press "+BoundName(Binding.Dash)+" to dash. A direction steers the dash.";break;
            case TutorialLesson.Blade:
                title="Strike the Slate Warden";bodyText="Get near the copper automaton, face it, then press "+BoundName(Binding.Blade)+".";break;
            case TutorialLesson.Guard:
                title="Meet the practice blade";bodyText="Face the Warden. Hold "+BoundName(Binding.Guard)+" to block, or tap it just as the blade falls to parry.";break;
            case TutorialLesson.Exit:
                title="Cross into Ashward";bodyText=TutorialEnteredGate(TutorialLocal)?InteractHint("Enter Ashward Basin"):"Walk to the gold and teal crossing behind the Warden.";break;
        }
        AelFrame(x,y,width,height,aelPlate);
        AelLabel(x+18,y+9,width-36,24,"THE HUSH BETWEEN    /    CONTROL TRIAL  "+step+" / 6",13,aelGold,true);
        AelLabel(x+18,y+33,width-36,28,title,21,aelBone,true);
        AelLabel(x+18,y+61,width-36,32,bodyText,16,aelDull);
        AelLabel(x,y+102,width,20,"Esc   /   Tutorial options",13,aelDull,false,TextAnchor.MiddleCenter);
        AelFill(aelW*.5f-2,aelH*.5f-2,4,4,new Color(.78f,.89f,.83f,.62f));
        if(!tutorialSkip)return;
        AelFill(0,0,aelW,aelH,aelVeil);
        AelDialog(472,214,out float panel,out float top);
        AelLabel(panel+20,top+15,432,30,"Leave the control trial?",24,aelBone,true);
        AelLabel(panel+20,top+59,432,40,"Skip to Ashward now, or go back to the title without writing this chronicle.",16,aelDull);
        if(AelAction(panel+20,top+115,207,35,"Resume tutorial [Esc]"))OpenTutorialSkip(false);
        if(AelAction(panel+245,top+115,207,35,"Skip to Ashward [Enter]",true))LeaveControlTutorial(true);
        if(AelAction(panel+20,top+161,432,35,"Return to title without saving"))ReturnTitle();
    }
 }
}
