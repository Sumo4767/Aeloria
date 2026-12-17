using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum HorseGait { Idle,Walk,Trot,Canter }
    const int HorseIdleCels=6,HorseWalkCels=12,HorseTrotCels=14,HorseCanterCels=14;
    const int HorseMountedCels=HorseIdleCels+HorseWalkCels+HorseTrotCels+HorseCanterCels;
    HorseGait horseArtGait;
    float horseSettleAt,horseSettleTime;

    readonly struct HorseFootfall {
        public readonly float z,lift,flex;
        public readonly bool planted;
        public HorseFootfall(float z,float lift,float flex,bool planted){
            this.z=z;this.lift=lift;this.flex=flex;this.planted=planted;
        }
    }

    static int HorseGaitCels(HorseGait gait)=>gait==HorseGait.Walk?HorseWalkCels:
        gait==HorseGait.Trot?HorseTrotCels:gait==HorseGait.Canter?HorseCanterCels:HorseIdleCels;
    static int HorseGaitBase(HorseGait gait)=>gait==HorseGait.Walk?HorseIdleCels:
        gait==HorseGait.Trot?HorseIdleCels+HorseWalkCels:gait==HorseGait.Canter?HorseIdleCels+HorseWalkCels+HorseTrotCels:0;
    static float HorseStrideMetres(HorseGait gait)=>gait==HorseGait.Canter?3.05f:gait==HorseGait.Trot?2.50f:2.04f;

    static HorseFootfall BrackenFootfall(HorseGait gait, bool fore,int side,float phase){
        if(gait==HorseGait.Idle)return new(side*(fore?.037f:-.051f),0,0,true);
        float contact,duty,arc;
        if(gait==HorseGait.Walk){
            // Left hind, left fore, right hind, right fore.
            contact=(side<0?0f:.50f)+(fore?.25f:0);
            duty=fore?.67f:.65f;arc=fore?.186f:.154f;
        }else if(gait==HorseGait.Trot){
            // Two diagonals. Leaving the duty below 50% creates a real aerial beat.
            contact=(fore==(side<0))?0:.50f;
            duty=fore?.426f:.424f;arc=fore?.288f:.235f;
        }else{
            // Trailing hind, diagonal, leading fore, then suspension.
            contact=fore?(side<0?.155f:.332f):(side<0?0f:.155f);
            duty=fore?(side<0?.355f:.366f):.348f;arc=fore?.345f:.275f;
        }
        float t=HorseRepeat(phase-contact);
        float reach=HorseStrideMetres(gait)*duty*.5f;
        if(t<duty)return new(reach*(1f-2f*t/duty),0,0,true);
        float u=(t-duty)/(1-duty);
        // Linear one-to-one ground travel in stance, eased pickup and reach in swing.
        float eased=u*u*(3f-2f*u);
        float lift=Mathf.Sin(Mathf.PI*u);
        return new(HorseMix(-reach,reach,eased),arc*lift*(1.18f-.36f*u),
            Mathf.Sin(Mathf.PI*u)*(1.2f-u),false);
    }

    static float HorseBestPhase(HorseGait oldGait,float phase,HorseGait next){
        if(next==HorseGait.Idle)return 0;
        int count=HorseGaitCels(next);
        float best=float.MaxValue,result=0f;
        for(int i=0;i<count;i++){
            float at=(float)i/count,cost=0;
            for(int s=-1;s<=1;s+=2)for(int f=0;f<2;f++){
                var old=BrackenFootfall(oldGait,f==0,s,phase);
                var goal=BrackenFootfall(next,f==0,s,at);
                float dz=goal.z-old.z,dy=goal.lift-old.lift;
                cost+=(dz*dz+4*dy*dy)*(old.planted?1.55f:1f);
                if(old.planted!=goal.planted)cost+=.08f;
            }
            if(cost<best){best=cost;result=at;}
        }
        return result;
    }

    static float HorseRestPhase(HorseGait gait,float phase){
        float best=float.MaxValue,selected=phase;
        // Allow the next settling half-step only; never reverse the travelling feet.
        for(int i=0;i<=8;i++){
            float advance=i*.0625f,at=HorseRepeat(phase+advance),cost=advance*.36f;
            for(int s=-1;s<=1;s+=2)for(int f=0;f<2;f++){
                var foot=BrackenFootfall(gait,f==0,s,at);
                cost+=(!foot.planted?.08f:0)+foot.lift+foot.z*foot.z*.18f;
            }
            if(cost<best){best=cost;selected=at;}
        }
        return selected;
    }

    void ResetBrackenVisualGait(){
        horseArtGait=HorseGait.Idle;
        horseSettleTime=horseSettleAt=0;
    }

    void StepBrackenVisualGait(float speed,float dt,bool grounded){
        if(!grounded)return;
        if(speed<=.26f){
            if(horseArtGait==HorseGait.Idle){horseIdle+=dt;return;}
            if(horseSettleTime<=0){
                horseSettleTime=.14f;
                horseSettleAt=HorseRestPhase(horseArtGait,horseCycle);
            }
            float delta=horseSettleAt-horseCycle;
            float advance=Mathf.Abs(delta)<.0001f?0f:HorseRepeat(delta);
            horseCycle=HorseRepeat(horseCycle+advance*Mathf.Clamp01(dt/horseSettleTime));
            horseSettleTime-=dt;
            if(horseSettleTime<=.00001f){ResetBrackenVisualGait();horseCycle=horseIdle=0;}
            return;
        }
        horseSettleTime=0;
        bool canter=horseTrot&&speed>(horseArtGait==HorseGait.Canter?8.04f:8.62f);
        HorseGait next=canter?HorseGait.Canter:horseTrot?HorseGait.Trot:HorseGait.Walk;
        if(next!=horseArtGait){
            horseCycle=HorseBestPhase(horseArtGait,horseCycle,next);
            horseArtGait=next;
        }
        float cycle=horseCycle+speed*dt/HorseStrideMetres(next);
        int Event(float offset)=>Mathf.FloorToInt(cycle-offset)-Mathf.FloorToInt(horseCycle-offset);
        horseHoofBeat+=Event(0)+(next==HorseGait.Walk?Event(.25f)+Event(.50f)+Event(.75f):
            next==HorseGait.Canter?Event(.155f)+Event(.332f):Event(.50f));
        horseCycle=HorseRepeat(cycle);
    }

    static int BrackenIdleCel(float clock){
        int phase=Mathf.FloorToInt(Mathf.Repeat(clock*.95f,12f));
        return phase switch { 1 or 4 or 10=>1, 2 or 3=>2, 6 or 9=>3, 7=>4, 8=>5, _=>0 };
    }

    static int BrackenSpriteIndex(int direction,bool mounted,int cel){
        if(mounted)return HorseIdleCels*5+direction*HorseMountedCels+cel;
        return direction*HorseIdleCels+cel;
    }

    static HorsePoint BrackenHinge(HorsePoint upper,HorsePoint ankle,float longBone,float shortBone,float bend){
        // A stable two-bone solve in the Hock/knee plane, with opposite flex
        // on front and hind legs. The sole is authoritative, never the knee.
        float y=ankle.y-upper.y,z=ankle.z-upper.z;
        float distance=Mathf.Max(.001f,Mathf.Sqrt(y*y+z*z)),solve=Mathf.Min(distance,longBone+shortBone-.003f);
        float nearest=(longBone*longBone-shortBone*shortBone+solve*solve)/(2f*solve);
        float offset=Mathf.Sqrt(Mathf.Max(0,longBone*longBone-nearest*nearest))*bend;
        return Hp(upper.x,upper.y+(y*nearest+z*offset)/distance,upper.z+(z*nearest-y*offset)/distance);
    }
 }
}
