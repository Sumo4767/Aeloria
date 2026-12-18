using System.Runtime.CompilerServices;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    internal enum VaelenSpecial { None, StaffThrust, EmberSteps, Gravehook, PaleVespers, Guillotine, AshenToll }
    const int VaelenMaxEmbers=7;
    readonly ConditionalWeakTable<Adversary,VaelenSpecialState> vaelenSpecials=new();

    sealed class VaelenSpecialState
    {
        public VaelenSpecial pose;
        public Vector3 origin,axis;
        public float thrustGap=1.05f,emberGap=3.25f,reach,waveAge=-1f,waveSpan;
        public bool waveHit;
        public bool secondPhase,phaseChime;
        public float shiftLeft,guillotineGap,tollGap;
        public Vector3 phaseTarget;
        public readonly LineRenderer[] phaseMarks=new LineRenderer[4];
        public float hookGap=2.15f,chorusGap=3.2f,hookAge=-1f,chorusAge=-1f;
        public bool chorusHit,chorusChime;
        public Vector3 chorusTarget;
        public LineRenderer hook;
        public AudioSource voice;
        public readonly MaterialPropertyBlock attackInk=new();
        public readonly Vector3[] needleAt=new Vector3[VaelenChorusSize],needleHeading=new Vector3[VaelenChorusSize];
        public readonly LineRenderer[] needles=new LineRenderer[VaelenChorusSize];
        public readonly bool[] needleLive=new bool[VaelenChorusSize];
        public LineRenderer lane,manaMark;
        public LineRenderer manaCross;
        public readonly LineRenderer[] pools=new LineRenderer[VaelenMaxEmbers];
        public readonly Vector3[] centers=new Vector3[VaelenMaxEmbers];
        public int count;
    }

    VaelenSpecialState VaelenSpecials(Adversary e)
    {
        if(!vaelenSpecials.TryGetValue(e,out var state)){
            state=new VaelenSpecialState();
            vaelenSpecials.Add(e,state);
        }
        return state;
    }

    // Existing purple mana keeps priority and the original close melee gets its own range.
    // These attacks occupy only the middle and outer weapon bands.
    internal static VaelenSpecial ChooseVaelenSpecial(float distance,bool returned,
                                                     float thrustGap,float emberGap,bool waveActive)
    {
        if(distance>=4.50f&&distance<=(returned?8.35f:6.95f)&&emberGap<=0f&&!waveActive)
            return VaelenSpecial.EmberSteps;
        if(distance>=2.36f&&distance<=(returned?3.95f:3.38f)&&thrustGap<=0f)
            return VaelenSpecial.StaffThrust;
        return VaelenSpecial.None;
    }

    internal static bool VaelenInThrustLane(Vector3 origin,Vector3 axis,Vector3 target,float range,float halfWidth)
    {
        Vector3 d=target-origin;float height=Mathf.Abs(d.y);
        axis.y=0;d.y=0;
        float len=axis.magnitude;
        if(len<.001f||height>1.22f)return false;
        axis/=len;
        float along=Vector3.Dot(axis,d);
        return along>=.22f&&along<=range+.075f&&
            (d-axis*along).sqrMagnitude<=halfWidth*halfWidth;
    }

    internal static int VaelenEmberCellCount(float reach,bool returned)
    {
        float start=.91f, spacing=returned?1.16f:1.15f;
        return Mathf.Clamp(Mathf.FloorToInt((reach-start)/spacing)+1,0,returned?VaelenMaxEmbers:6);
    }

    internal static bool VaelenEmberCellLit(float age,int cell,float spacing)
    {
        float local=age-cell*spacing;
        return local>=0f&&local<=.175f;
    }

    // Pure verification entry: the impact point never follows subsequent movement.
    internal static bool VaelenManaHitsLockedPoint(Vector3 lockedTarget,Vector3 player)
    {
        float x=lockedTarget.x-player.x,z=lockedTarget.z-player.z;
        return x*x+z*z<=1.72f*1.72f;
    }

    LineRenderer MakeVaelenOpenStroke(Adversary e,string name,int points,bool worldSpace)
    {
        var line=MakeRing(e.root,name);
        line.loop=false;line.useWorldSpace=worldSpace;line.positionCount=points;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    void ShowVaelenManaMark(Adversary e)
    {
        var s=VaelenSpecials(e);
        if(!s.manaMark)s.manaMark=MakeVaelenOpenStroke(e,"Vaelen mana / locked diagonal",2,true);
        if(!s.manaCross)s.manaCross=MakeVaelenOpenStroke(e,"Vaelen mana / locked crossbar",2,true);
        var at=e.manaTarget;
        var a=new Vector3(.71f,0,.71f);
        var b=new Vector3(.71f,0,-.71f);
        s.manaMark.SetPosition(0,VaelenPlaceMark(at-a*1.22f));
        s.manaMark.SetPosition(1,VaelenPlaceMark(at+a*1.22f));
        s.manaCross.SetPosition(0,VaelenPlaceMark(at-b*1.22f));
        s.manaCross.SetPosition(1,VaelenPlaceMark(at+b*1.22f));
        TickVaelenManaMark(e);
        s.manaMark.gameObject.SetActive(true);s.manaCross.gameObject.SetActive(true);
    }

    void TickVaelenManaMark(Adversary e)
    {
        if(!vaelenSpecials.TryGetValue(e,out var s)||!s.manaMark||!s.manaCross)return;
        float t=Mathf.Clamp01(1f-e.warm/Mathf.Max(.1f,e.windMax));
        var color=Color.Lerp(new Color(.38f,.29f,.60f),new Color(.74f,.63f,.98f),t);
        s.manaMark.widthMultiplier=s.manaCross.widthMultiplier=Mathf.Lerp(.032f,.074f,t);
        SetRing(s.manaMark,color);SetRing(s.manaCross,color);
    }

    static void HideVaelenManaMark(VaelenSpecialState s)
    {
        if(s.manaMark)s.manaMark.gameObject.SetActive(false);
        if(s.manaCross)s.manaCross.gameObject.SetActive(false);
    }

    void HideVaelenManaMark(Adversary e)
    {
        if(e!=null&&vaelenSpecials.TryGetValue(e,out var s))HideVaelenManaMark(s);
    }

    VaelenSpecial VaelenMotionSpecial(Adversary e)
    {
        if(e.ally||e.down||!vaelenSpecials.TryGetValue(e,out var state))return VaelenSpecial.None;
        return (e.pending||e.poseRelease>0)?state.pose:VaelenSpecial.None;
    }

    bool TryBeginVaelenSpecial(Adversary e,float distance,Vector3 delta)
    {
        var s=VaelenSpecials(e);
        if(delta.sqrMagnitude<.001f)return false;
        Vector3 axis=delta.normalized;
        Vector3 origin=e.root.position;
        var fresh=PickVaelenAttack(distance,e.returning,s.hookGap,s.chorusGap,s.chorusAge>=0f);
        if(BeginVaelenNewAttack(e,s,fresh,origin,axis))return true;
        var special=ChooseVaelenSpecial(distance,e.returning,s.thrustGap,s.emberGap,s.waveAge>=0f);
        if(special==VaelenSpecial.None)return false;
        float range=special==VaelenSpecial.StaffThrust?(e.returning?4.04f:3.48f):(e.returning?8.28f:6.80f);
        if(Physics.Raycast(origin+Vector3.up*.73f,axis,out var wall,range,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            range=Mathf.Min(range,Mathf.Max(0f,wall.distance-.13f));
        if(distance>range+.28f)return false;
        int count=special==VaelenSpecial.EmberSteps?VaelenEmberCellCount(range,e.returning):0;
        if(special==VaelenSpecial.EmberSteps&&count<4)return false;
        s.pose=special;s.origin=origin;s.axis=axis;s.reach=range;
        e.root.rotation=Quaternion.LookRotation(axis,Vector3.up);
        e.pending=true;e.manaWind=false;
        e.warm=e.windMax=special==VaelenSpecial.StaffThrust?(e.returning?.74f:.94f):(e.returning?.91f:1.08f);
        if(special==VaelenSpecial.StaffThrust){
            s.thrustGap=e.returning?3.0f:3.65f;
            LayVaelenThrustWarning(e,s);
        }else{
            s.emberGap=e.returning?5.4f:6.45f;
            s.count=count;s.waveAge=-1;s.waveSpan=e.returning?.127f:.162f;s.waveHit=false;
            LayVaelenEmberMarks(e,s);
        }
        return true;
    }

    static Vector3 VaelenPlaceMark(Vector3 p)
    {
        // Respect nearby stone/path slopes; never put a telegraph on a distant ground level.
        if(Physics.Raycast(p+Vector3.up*1.43f,Vector3.down,out var floor,2.35f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&Mathf.Abs(p.y-floor.point.y)<.83f)
            return floor.point+Vector3.up*.078f;
        return p+Vector3.up*.081f;
    }

    void LayVaelenThrustWarning(Adversary e,VaelenSpecialState s)
    {
        if(!s.lane)s.lane=MakeVaelenOpenStroke(e,"Vaelen amber staff stroke",5,true);
        Vector3 side=Vector3.Cross(Vector3.up,s.axis),from=s.origin+s.axis*.31f,to=s.origin+s.axis*s.reach;
        s.lane.SetPosition(0,VaelenPlaceMark(from));
        s.lane.SetPosition(1,VaelenPlaceMark(Vector3.Lerp(from,to,.78f)));
        s.lane.SetPosition(2,VaelenPlaceMark(to-side*.56f-s.axis*.32f));
        s.lane.SetPosition(3,VaelenPlaceMark(to));
        s.lane.SetPosition(4,VaelenPlaceMark(to+side*.56f-s.axis*.32f));
        s.lane.gameObject.SetActive(true);
        SetRing(s.lane,new Color(.73f,.54f,.22f));
    }

    void LayVaelenEmberMarks(Adversary e,VaelenSpecialState s)
    {
        if(s.lane)s.lane.gameObject.SetActive(false);
        for(int i=0;i<s.count;i++){
            if(!s.pools[i]){
                s.pools[i]=MakeVaelenOpenStroke(e,"Vaelen ember crack "+(i+1),5,false);
                var crack=s.pools[i];
                crack.SetPosition(0,new Vector3(-.63f,0,-.22f));
                crack.SetPosition(1,new Vector3(-.22f,0,.13f));
                crack.SetPosition(2,new Vector3(.017f,0,-.044f));
                crack.SetPosition(3,new Vector3(.22f,0,.19f));
                crack.SetPosition(4,new Vector3(.65f,0,.37f));
            }
            float step=.91f+i*(e.returning?1.16f:1.15f);
            s.centers[i]=VaelenPlaceMark(s.origin+s.axis*step);
            var crackLine=s.pools[i];crackLine.transform.SetPositionAndRotation(s.centers[i],
                Quaternion.LookRotation(s.axis,Vector3.up)*Quaternion.Euler(0,((i%3)-1)*16,0));
            crackLine.transform.localScale=Vector3.one*(.42f+i*.035f);
            crackLine.widthMultiplier=.033f;
            SetRing(crackLine,new Color(.51f,.24f,.083f));
            crackLine.gameObject.SetActive(true);
        }
        for(int i=s.count;i<s.pools.Length;i++)if(s.pools[i])s.pools[i].gameObject.SetActive(false);
    }

    void VaelenSpecialWarningTick(Adversary e,VaelenSpecialState s)
    {
        float t=Mathf.Clamp01(1f-e.warm/Mathf.Max(.1f,e.windMax));
        if(PaintVaelenPhaseWarning(e,s,t))return;
        if(s.pose==VaelenSpecial.Gravehook||s.pose==VaelenSpecial.PaleVespers){
            PaintVaelenNewWarning(e,s,t);return;
        }
        if(s.pose==VaelenSpecial.StaffThrust&&s.lane){
            s.lane.widthMultiplier=Mathf.Lerp(.029f,.082f,t*t);
            SetRing(s.lane,Color.Lerp(new Color(.61f,.43f,.153f),new Color(.99f,.82f,.44f),t));
        }else if(s.pose==VaelenSpecial.EmberSteps){
            for(int i=0;i<s.count;i++){
                float near=i/(float)Mathf.Max(1,s.count-1);
                float glow=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(near*.55f,.45f+near*.48f,t));
                var pool=s.pools[i];
                pool.widthMultiplier=Mathf.Lerp(.028f,.068f,glow);
                pool.transform.localScale=Vector3.one*Mathf.Lerp(.32f+near*.10f,.60f,glow);
                SetRing(pool,Color.Lerp(new Color(.53f,.25f,.093f),new Color(1f,.47f,.149f),glow));
            }
        }
    }

    bool CompleteVaelenSpecial(Adversary e,bool clear)
    {
        if(!vaelenSpecials.TryGetValue(e,out var s)||s.pose==VaelenSpecial.None)return false;
        if(CompleteVaelenPhaseAttack(e,s,clear)||CompleteVaelenNewAttack(e,s,clear))return true;
        e.pending=false;
        e.poseRelease=e.poseReleaseMax=s.pose==VaelenSpecial.StaffThrust?.54f:.67f;
        e.recover=s.pose==VaelenSpecial.StaffThrust?(e.returning?.95f:1.15f):1.39f;
        if(s.pose==VaelenSpecial.StaffThrust){
            if(s.lane)s.lane.gameObject.SetActive(false);
            if(clear&&VaelenInThrustLane(s.origin,s.axis,walker.position,s.reach,.66f))
                HurtWalker(e,e.returning?22f:17f);
        }else{
            s.waveAge=0f;s.waveHit=false;
            for(int i=0;i<s.count;i++){
                var pool=s.pools[i];pool.widthMultiplier=.042f;
                SetRing(pool,new Color(.68f,.28f,.066f));
            }
        }
        return true;
    }

    static void HideVaelenSpecialMarks(VaelenSpecialState s)
    {
        if(s.lane)s.lane.gameObject.SetActive(false);
        for(int i=0;i<s.pools.Length;i++)if(s.pools[i])s.pools[i].gameObject.SetActive(false);
    }

    void ClearVaelenSpecial(Adversary e)
    {
        if(e==null||!vaelenSpecials.TryGetValue(e,out var s))return;
        HideVaelenSpecialMarks(s);HideVaelenManaMark(s);HideVaelenPhaseMarks(s);ClearVaelenNewEffects(s);s.waveAge=-1;s.pose=VaelenSpecial.None;
    }

    void TickVaelenEmberEffects(float dt)
    {
        var e=rival;
        if(e==null||!e.root||!vaelenSpecials.TryGetValue(e,out var s)||s.waveAge<0)return;
        if(e.down||e.ally||!e.root.gameObject.activeInHierarchy){
            ClearVaelenSpecial(e);return;
        }
        float previousWaveAge=s.waveAge;
        s.waveAge+=dt;
        if(s.waveAge>(s.count-1)*s.waveSpan+.24f){
            HideVaelenSpecialMarks(s);s.waveAge=-1;return;
        }
        for(int i=0;i<s.count;i++){
            float age=s.waveAge-i*s.waveSpan;
            if(previousWaveAge<=i*s.waveSpan&&age>0f)
                BossBurst(s.centers[i],.88f,BossInk.Ember,i==0?.91f:.52f,14);
            var pool=s.pools[i];
            if(age<0f){
                pool.transform.localScale=Vector3.one*.49f;
                SetRing(pool,new Color(.59f,.23f,.077f));continue;
            }
            if(age>.24f){pool.gameObject.SetActive(false);continue;}
            float burst=1f-Mathf.Clamp01(age/.24f);
            pool.transform.localScale=Vector3.one*Mathf.Lerp(.64f,1.01f,1f-burst);
            pool.widthMultiplier=Mathf.Lerp(.025f,.12f,burst);
            SetRing(pool,Color.Lerp(new Color(.67f,.20f,.068f),new Color(1f,.73f,.27f),burst));
            Vector3 p=walker.position-s.centers[i];
            if(s.waveHit||!VaelenEmberCellLit(s.waveAge,i,s.waveSpan)||Mathf.Abs(p.y)>1.25f||p.x*p.x+p.z*p.z>.88f*.88f)continue;
            if(Physics.Linecast(s.origin+Vector3.up*.7f,walker.position+Vector3.up*.68f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            s.waveHit=true;
            ApplyWalkerHarm(e,e.returning?17f:13f,false);
            if(rival!=e)return;
        }
    }
 }
}
