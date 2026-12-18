using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float MeleeContactProgress=.52f;
    float MeleeSwingDuration=>BladeDuration(bladePattern)*(bladeSwordSkill==null?1f:Mathf.Clamp(bladeSwordSkill.Windup,.65f,1.50f));
    static float BladeDuration(int pattern)=>pattern==2?.59f:pattern==1?.44f:.37f;
    int UpcomingBladePattern=>bladeChainUntil>0&&combatClock<=bladeChainUntil?(bladePattern+1)%3:0;
    const float BladeTrailStart=.37f, BladeTrailEnd=.66f;
    const int BladeSegments=22, BladeSparkCount=14;
    const float BladeFollowWindow=.24f, BladeChainGrace=.34f;
    Mesh bladeMesh;
    MeshRenderer bladeRenderer;
    Material bladeMaterial;
    AudioSource bladeAir,bladeClash;
    AudioClip[,] bladeClips;
    Quaternion bladeFacing;
    Vector3 bladePivot,bladeImpact,bladeHitNormal;
    float bladeAge,bladeSparksLeft,bladeJolt;
    int bladeVariation,bladeSwishes,bladeImpacts;
    bool bladeTrailArmed,bladeFollowBuffered,bladeDeflected;
    float bladeImpactWeight=1;
    Vector3 bladeSteer,bladeFollowHeading;
    int bladePattern;
    float bladeChainUntil;
    readonly List<Vector3> bladeVert=new List<Vector3>(320);
    readonly List<Color32> bladeTint=new List<Color32>(320);
    readonly List<int> bladeIndices=new List<int>(520);

    void InitBladeFeedback(){
        var anchor=new GameObject("Blade feedback / original cels and audio").transform;
        anchor.SetParent(transform,false);
        bladeAir=AddBladeVoice(anchor,"Blade air at player",.52f);
        bladeClash=AddBladeVoice(anchor,"Blade contact at target",.72f);
        bladeClips=new AudioClip[2,3];
        for(int i=0;i<3;i++){
            bladeClips[0,i]=CreateBladeClip(i,false);
            bladeClips[1,i]=CreateBladeClip(i,true);
        }
        var shader=Resources.Load<Shader>("AeloriaBladeInk");
        if(!shader||!shader.isSupported)return;
        var inkObject=new GameObject("Pixel blade sweep / impact cinders");
        inkObject.transform.SetParent(anchor,false);
        bladeRenderer=inkObject.AddComponent<MeshRenderer>();
        bladeRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        bladeRenderer.receiveShadows=false;
        bladeMaterial=new Material(shader){name="Amber blade ink / depth-tested"};
        bladeRenderer.sharedMaterial=bladeMaterial;
        bladeMesh=new Mesh{name="Blade sweep and cinders"};bladeMesh.MarkDynamic();
        inkObject.AddComponent<MeshFilter>().sharedMesh=bladeMesh;
        bladeRenderer.enabled=false;
    }
    AudioSource AddBladeVoice(Transform root,string label,float blend){
        var t=new GameObject(label).transform;t.SetParent(root,false);
        var s=t.gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.spatialBlend=blend;s.minDistance=3.6f;s.maxDistance=33;
        s.dopplerLevel=0;s.rolloffMode=AudioRolloffMode.Logarithmic;
        return s;
    }
    static AudioClip CreateBladeClip(int variant,bool impact){
        const int rate=44100;
        float duration=impact?.30f:.19f;
        int count=Mathf.RoundToInt(rate*duration);
        var pcm=new float[count];var rng=new System.Random(19037+variant*327+ (impact?10000:0));
        float low=0,slow=0,phase=0,last=0;
        float color=1f+(variant-1)*.090f;
        for(int i=0;i<count;i++){
            float t=i/(float)rate,u=t/duration;
            float white=(float)(rng.NextDouble()*2-1);
            low+=(white-low)*.16f;slow+=(white-slow)*.023f;
            float band=low-slow;
            if(impact){
                float strike=Mathf.Min(1, t/.0023f);
                phase+=Mathf.PI*2*(102+50*Mathf.Exp(-25*t))*color/rate;
                float weight=Mathf.Sin(phase)*Mathf.Exp(-41*t)*.50f;
                float ring=(Mathf.Sin(2*Mathf.PI*489*color*t)*.17f+Mathf.Sin(2*Mathf.PI*831*color*t)*.12f+
                    Mathf.Sin(2*Mathf.PI*1299*color*t)*.072f+Mathf.Sin(2*Mathf.PI*2109*color*t)*.045f)*Mathf.Exp(-16*t);
                float grit=(band*.75f+(white-last)*.16f)*Mathf.Exp(-69*t);
                pcm[i]=strike*(weight+ring+grit)*Mathf.Clamp01((1-u)*8)*.76f;
            }else{
                float env=Mathf.Pow(Mathf.Sin(Mathf.PI*u),2.8f)*Mathf.Lerp(.63f,1.15f,u);
                phase+=Mathf.PI*2*Mathf.Lerp(1550,360,u)*color/rate;
                float ribbon=Mathf.Sin(phase)*.070f+Mathf.Sin(phase*.52f)*.055f;
                pcm[i]=(band*.94f+(white-low)*(.063f+.10f*u)+ribbon)*env*.86f;
            }
            last=white;
        }
        var clip=AudioClip.Create((impact?"Aeloria blade contact ":"Aeloria blade air ")+(variant+1),count,1,rate,false);
        clip.SetData(pcm,0);return clip;
    }

    void QueuePlayerBlade(Vector3 heading){
        bool neutral=heading.sqrMagnitude<.01f,tracking=false;
        if(neutral){
            tracking=TryTargetLockHeading(out heading);
            if(!tracking)heading=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        }
        if(attack>0){
            if(bladeSwordSkill==null&&pendingMagic==AeloriaEcho.Magic.Unmarked&&attack<=BladeFollowWindow&&attack<MeleeSwingDuration*.76f){
                bladeFollowBuffered=true;bladeFollowHeading=tracking?Vector3.zero:heading;
            }
            return;
        }
        bladeSteer=heading;
        QueueStrike(AeloriaEcho.Magic.Unmarked);
        bladeSteer=Vector3.zero;
    }
    void ArmBladeFeedback(){
        var direction=Vector3.ProjectOnPlane(bladeSteer.sqrMagnitude>.01f?bladeSteer:walkerArt.forward,Vector3.up);
        bladeFacing=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):Quaternion.Euler(0,yaw,0);
        walkerArt.rotation=bladeFacing;
        bladePivot=walker.position;
        bladeTrailArmed=true;bladeAge=0;
        ArmSwordSkillCombat();
        bladePattern=bladeSwordSkill==null?UpcomingBladePattern:Mathf.Clamp((int)bladeSwordSkill.Form,0,2);
        bladeChainUntil=bladeSwordSkill==null?combatClock+MeleeSwingDuration+BladeChainGrace:0;
        bladeVariation=bladePattern;
    }
    bool InBladeArc(Adversary foe,out float distance){
        if(foe!=null&&foe==arcOneSpider)return TryArcOneSpiderBlade(foe,out distance);
        distance=0;
        if(foe==null||foe.down||foe.ally||!foe.root||!foe.root.gameObject.activeInHierarchy)return false;
        Vector3 delta=foe.root.position-walker.position;
        if(Mathf.Abs(delta.y)>1.65f)return false;
        delta.y=0;distance=delta.magnitude;
        if(foe==ironFoe&&foe.rig.position.y-foe.root.position.y>2.3f)return false;
        float reach=BladeReach()+(foe==ironFoe&&form==1?1.35f:0);
        if(distance>reach||distance<.04f)return false;
        float angle=Vector3.SignedAngle(bladeFacing*Vector3.forward,delta,Vector3.up);
        float low=BladeAngleLow();
        float high=BladeAngleHigh();
        if(angle<low||angle>high)return false;
        return !Physics.Linecast(walker.position+Vector3.up*1.2f,foe.root.position+Vector3.up*1.05f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
    void ResolveBladeSweep(){
        int first=-1;float nearest=float.PositiveInfinity;
        for(int i=0;i<MeridianCombatTargetCount;i++)
            if(InBladeArc(TetherEnemy(i),out float range)&&range<nearest){first=i;nearest=range;}
        if(first<0)return;
        var focus=TetherEnemy(first);
        BreakSwordGuard(focus);
        ConfirmBladeImpact(focus,VaelenGuardFactor(focus,AeloriaEcho.Magic.Unmarked)<1f);
        float force=GearMelee(bladeSwordSkill!=null?bladeSwordSkill.Damage:bladePattern==2?31f:bladePattern==1?23f:20f);
        ResolveBladeContact(focus,force);
        for(int i=0;i<MeridianCombatTargetCount&&screen==Screen.Play;i++)
        {
            if(i==first)continue;
            var foe=TetherEnemy(i);
            if(!InBladeArc(foe,out _))continue;
            ResolveBladeContact(foe,force);
        }
    }
    void TickBladeAudio(float progress){
        StepSwordSkill(progress);
        if(bladeAge<BladeTrailStart&&progress>=BladeTrailStart&&bladeAir&&bladeClips[0,bladeVariation]){
            bladeAir.transform.position=walker.position+Vector3.up*1.18f+(bladeFacing*Vector3.forward)*.6f;
            bladeAir.pitch=bladeSwordSkill==null?1f:Mathf.Lerp(1.08f,.75f,bladeSwordTier);
            bladeAir.PlayOneShot(bladeClips[0,bladeVariation],.89f*aelEffectsGain);bladeSwishes++;
        }
        bladeAge=progress;
    }
    void ConfirmBladeImpact(Adversary foe,bool deflected){
        if(foe==null||!foe.root)return;
        var heading=foe.root.position-walker.position;heading.y=0;
        float distance=heading.magnitude;
        bladeHitNormal=distance>.01f?heading/distance:bladeFacing*Vector3.forward;
        float height=foe.type==Thread?1.43f:foe.type==Vaelen&&foe.returning?1.31f:1.11f;
        bladeImpact=foe.root.position-bladeHitNormal*Mathf.Min(.33f,distance*.48f)+Vector3.up*height;
        bladeDeflected=deflected;
        bladeImpactWeight=deflected?.57f:bladePattern==2?1.22f:bladePattern==1?.91f:.78f;
        if(foe==arcOneSpider)bladeImpact=arcOneSpiderBladeContact;
        bladeSkillImpact=bladeSwordSkill;bladeSkillImpactTier=bladeSwordTier;bladeImpactPath=bladeSwordPath;
        if(bladeSwordSkill!=null)bladeImpactWeight*=Mathf.Lerp(1.13f,1.68f,bladeSwordTier);
        bladeSparksLeft=.23f;
        bladeJolt=.115f;
        if(bladeClash&&bladeClips[1,bladeVariation]){
            bladeClash.transform.position=bladeImpact;
            bladeClash.pitch=deflected?1.24f:bladePattern==2?.82f:1f;
            bladeClash.PlayOneShot(bladeClips[1,bladeVariation],(deflected?.57f:bladePattern==2?1f:.85f)*aelEffectsGain);
            bladeImpacts++;
        }
    }
    void CancelBladeFeedback(){
        bladeTrailArmed=false;bladeFollowBuffered=false;bladeChainUntil=0;bladeAge=1;bladeSparksLeft=0;bladeJolt=0;
        queuedSwordSkill=bladeSwordSkill=bladeSkillImpact=null;
        if(bladeRenderer)bladeRenderer.enabled=false;
        if(bladeAir)bladeAir.Stop();
        if(bladeClash)bladeClash.Stop();
    }
    void TickBladeFeedback(float dt){
        bladeSparksLeft=Mathf.Max(0,bladeSparksLeft-dt);bladeJolt=Mathf.Max(0,bladeJolt-dt);
        if(bladeTrailArmed&&bladeAge<BladeTrailStart)bladePivot=walker.position;
        if(!bladeRenderer)return;
        bool trail=bladeTrailArmed&&bladeAge>=BladeTrailStart&&bladeAge<BladeTrailEnd+.13f;
        bool skillInk=bladeTrailArmed&&bladeSwordSkill!=null&&bladeAge>=.08f&&bladeAge<BladeTrailEnd+.12f;
        if(!trail&&!skillInk&&bladeSparksLeft<=0){bladeRenderer.enabled=false;return;}
        bladeVert.Clear();bladeTint.Clear();bladeIndices.Clear();
        if(trail&&bladeSwordSkill==null)DrawBladeSweep();
        if(skillInk)DrawSwordSkillFlare();
        if(bladeSparksLeft>0){DrawBladeCinders();DrawSwordSkillImpact();}
        bladeRenderer.enabled=bladeVert.Count>0;
        if(!bladeRenderer.enabled)return;
        bladeMesh.Clear();bladeMesh.SetVertices(bladeVert);bladeMesh.SetColors(bladeTint);
        bladeMesh.SetTriangles(bladeIndices,0,true);
    }
    Vector3 BladeTrailPoint(float portion,float reach,float rise){
        float contour=Mathf.Sin(Mathf.PI*portion);
        if(bladePattern==2){
            float chop=Mathf.Lerp(-.46f,1.45f,Mathf.Pow(portion,.55f));
            return bladePivot+bladeFacing*new Vector3(.29f-.47f*portion,
                1.16f+Mathf.Cos(chop)*reach*.69f-portion*.94f+rise,Mathf.Sin(chop)*reach*1.29f);
        }
        bool backhand=bladePattern==1;
        float theta=(backhand?Mathf.Lerp(-88,72,portion):Mathf.Lerp(84,-74,portion))*Mathf.Deg2Rad;
        float y=backhand?.79f+.64f*portion+.19f*contour:1.37f-.45f*portion+.25f*contour;
        return bladePivot+bladeFacing*new Vector3(Mathf.Sin(theta)*reach,y+rise,Mathf.Cos(theta)*reach);
    }
    void DrawBladeSweep(){
        float travel=Mathf.Clamp01((bladeAge-BladeTrailStart)/(BladeTrailEnd-BladeTrailStart));
        float rear=Mathf.Max(0,travel-.53f);
        float fade=1-Mathf.InverseLerp(BladeTrailEnd,BladeTrailEnd+.13f,bladeAge);
        int from=Mathf.FloorToInt(rear*BladeSegments);
        int to=Mathf.CeilToInt(travel*BladeSegments);
        for(int i=from;i<to;i++){
            float a=Mathf.Max(rear,i/(float)BladeSegments),b=Mathf.Min(travel,(i+1)/(float)BladeSegments);
            if(b<=a)continue;
            float gain=Mathf.Clamp01((a-rear+.09f)*4.4f)*fade;
            float taper=.03f+(bladePattern==2?.26f:.19f)*Mathf.Sin(a*Mathf.PI);
            var silk=new Color32(236,86,56,(byte)(150*gain));
            var thread=new Color32(255,215,169,(byte)(235*gain));
            Vector3 oa=BladeTrailPoint(a,2.12f,0),ob=BladeTrailPoint(b,2.12f,0);
            AddBladeQuad(oa,ob,BladeTrailPoint(b,2.03f,-taper),BladeTrailPoint(a,2.03f,-taper),silk);
            AddBladeQuad(oa,ob,BladeTrailPoint(b,2.10f,-.047f),BladeTrailPoint(a,2.10f,-.047f),thread);
            if((i%3)==0&&gain>.14f){
                Vector3 fleck=BladeTrailPoint(b,2.25f,-.105f)+(bladeFacing*Vector3.up)*(.028f*(i%4));
                AddBladeSquare(fleck,.025f+(i%4)*.009f,new Color32(244,137,87,(byte)(172*gain)));
            }
        }
    }
    void DrawBladeCinders(){
        float life=bladeSparksLeft/.23f,elapsed=.23f-bladeSparksLeft;
        Vector3 side=Vector3.Cross(Vector3.up,bladeHitNormal);
        for(int i=0;i<BladeSparkCount;i++){
            float seed=Mathf.Repeat(i*.6180339f+.145f,1f),warp=Mathf.Repeat(i*.4142135f,1f);
            Vector3 outward=bladeHitNormal*(.5f+seed*1.15f)+side*(warp-.5f)*3.2f+Vector3.up*(.52f+warp*2.35f);
            var center=bladeImpact+outward*(elapsed*bladeImpactWeight)+Vector3.down*(4.9f*elapsed*elapsed);
            var color=bladeDeflected?new Color32(172,211,238,(byte)(220*life)):
                warp>.60f?new Color32(255,222,163,(byte)(255*life)):new Color32(253,95,53,(byte)(222*life));
            AddBladeSquare(center,(.035f+seed*.055f)*Mathf.Lerp(.5f,1,life)*bladeImpactWeight,color);
        }
        if(life>.60f){
            AddBladeSquare(bladeImpact,.18f*life*bladeImpactWeight,bladeDeflected?new Color32(129,173,209,211):new Color32(255,179,106,211));
            AddBladeSquare(bladeImpact,.092f*life*bladeImpactWeight,new Color32(255,242,212,255));
        }
    }
    void AddBladeSquare(Vector3 pt,float half,Color32 tint){
        var lens=storyCamera.transform;
        Vector3 r=lens.right*half,u=lens.up*half;
        AddBladeQuad(pt-r-u,pt+r-u,pt+r+u,pt-r+u,tint);
    }
    void AddBladeQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint){
        int start=bladeVert.Count;
        bladeVert.Add(a);bladeVert.Add(b);bladeVert.Add(c);bladeVert.Add(d);
        for(int i=0;i<4;i++)bladeTint.Add(tint);
        bladeIndices.Add(start);bladeIndices.Add(start+1);bladeIndices.Add(start+2);
        bladeIndices.Add(start);bladeIndices.Add(start+2);bladeIndices.Add(start+3);
    }
    void DisposeBladeFeedback(){
        if(bladeClips!=null)foreach(var clip in bladeClips)if(clip)Destroy(clip);
        if(bladeMesh)Destroy(bladeMesh);
        if(bladeMaterial)Destroy(bladeMaterial);
    }
 }
}