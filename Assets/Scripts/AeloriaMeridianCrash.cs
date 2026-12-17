using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float MeridianCrashImpact=10.85f,MeridianCrashFinish=15.3f;
    bool meridianStrikePlayed,meridianPeacefulFlight;
    float meridianWakeAt=-100;
    Transform meridianWreck;
    LineRenderer meridianShot,meridianWake;
    static float FlightResponse(float age,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,age));
    static float MeridianFlightCover(float time)=>FlightResponse(time,MeridianCrashFinish-1.13f,MeridianCrashFinish);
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
    void HideMeridianAmbushInk(){
        if(meridianShot)meridianShot.enabled=false;
        if(meridianWake)meridianWake.enabled=false;
    }
    void TickMeridianAmbush(){
        if(!meridianSkiff||meridianPeacefulFlight)return;
        BuildMeridianAmbushInk();
        float t=arcOneFlightTime;
        var hull=meridianSkiff.position;
        bool isMain=t>=10.39f;
        float from=isMain?10.39f:9.52f;
        float to=isMain?MeridianCrashImpact:10.06f;
        meridianShot.enabled=t>=from&&t<=to+.13f;
        if(meridianShot.enabled){
            var tower=IronDockFloor+new Vector3(isMain?26:-33,isMain?23:15,19);
            Vector3 end=hull+(isMain?Vector3.up*1.12f:new Vector3(-11,7,-8));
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
        if(MeridianFlightIsHit&&!meridianStrikePlayed){
            meridianStrikePlayed=true;
            PlayDefenseSound(2,hull);
        }
        meridianWake.enabled=MeridianFlightIsHit&&t<MeridianCrashFinish;
        if(meridianWake.enabled){
            for(int i=0;i<9;i++){
                float k=i/8f;
                var sparks=new Vector3(Mathf.Sin(i*1.91f+t*12)*(.25f+k*.63f),.97f+k*2.2f,-k*5.6f);
                meridianWake.SetPosition(i,hull+sparks);
            }
        }
    }
    void ShowMeridianWreck(){
        BuildMeridianSkiff();
        if(!meridianWreck){
            var obj=Instantiate(meridianSkiff.gameObject,solvathRoot.transform,false);
            obj.name="Shot-down wind-skiff / burned and impounded at Veridia";
            meridianWreck=obj.transform;
            meridianWreck.SetPositionAndRotation(IronDockFloor+new Vector3(6.35f,.12f,-43.1f),Quaternion.Euler(-11,26,-27));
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
