using UnityEngine;
using UnityEngine.InputSystem;
using Skill=Aeloria.AeloriaSwordSkills.Skill;
using SkillEffect=Aeloria.AeloriaSwordSkills.HitEffect;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // A cooldown is keyed by the skill, not the loadout slot. Re-equipping cannot clear it.
    readonly float[] swordSkillReadyAt=new float[AeloriaSwordSkills.SkillsPerPath*4];
    Skill queuedSwordSkill,bladeSwordSkill,bladeSkillImpact;
    float bladeSkillImpactTier;
    int queuedSwordPath,bladeSwordPath,bladeImpactPath;
    float queuedSwordTier,bladeSwordTier,bladeSkillStepApplied;
    bool bladeSkillMended,bladeMasteryAwarded;
    static readonly Color32[] SwordSkillInks={
        new Color32(255,140,59,255),new Color32(105,205,255,255),
        new Color32(197,106,254,255),new Color32(109,254,186,255)
    };

    float SwordSkillCooldownLeft(int id)=>id>=0&&id<swordSkillReadyAt.Length?
        Mathf.Max(0,swordSkillReadyAt[id]-combatClock):0;

    void ResetSwordSkillCombat(){
        System.Array.Clear(swordSkillReadyAt,0,swordSkillReadyAt.Length);
        queuedSwordSkill=bladeSwordSkill=bladeSkillImpact=null;
        bladeSkillStepApplied=bladeSkillImpactTier=0;bladeSkillMended=false;
    }

    // The loadout owner validates the character knows/equipped this ID before calling.
    bool TryActivateSwordSkill(int slot,int id){
        if(slot<0||slot>=4||id<0||id>=AeloriaSwordSkills.All.Length||id>=swordSkillReadyAt.Length||
           screen!=Screen.Play||Cursor.lockState!=CursorLockMode.Locked||HorseMounted||aeloriaSwimming||
           attack>0||dodge>0||guardHeld||guardParryLeft>0||guardBrokenLeft>0||schoolCastLock>0)return false;
        var skill=AeloriaSwordSkills.All[id];
        if(skill==null)return false;
        if(SwordSkillCooldownLeft(id)>0){
            StoryNote(skill.Name+" is recovering.");return false;
        }
        if(energy<skill.StaminaCost){
            StoryNote(skill.Name+" needs "+skill.StaminaCost+" Tether energy.");return false;
        }
        var keys=Keyboard.current;
        Vector3 heading=keys==null?Vector3.zero:CameraRelativeMove(keys);
        if(heading.sqrMagnitude<.01f&&!TryTargetLockHeading(out heading))
            heading=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        queuedSwordSkill=skill;
        queuedSwordPath=id/AeloriaSwordSkills.SkillsPerPath;
        queuedSwordTier=(id%AeloriaSwordSkills.SkillsPerPath)/(float)(AeloriaSwordSkills.SkillsPerPath-1);
        bladeSteer=heading;
        bool began=QueueStrike(AeloriaEcho.Magic.Unmarked);
        queuedSwordSkill=null;bladeSteer=Vector3.zero;
        if(!began)return false;
        energy=Mathf.Max(0,energy-skill.StaminaCost);
        swordSkillReadyAt[id]=combatClock+Mathf.Max(.1f,skill.Cooldown);
        StoryNote(skill.Name);
        return true;
    }

    void ArmSwordSkillCombat(){
        bladeSwordSkill=queuedSwordSkill;
        bladeSwordPath=queuedSwordPath;bladeSwordTier=queuedSwordTier;
        bladeSkillMended=bladeMasteryAwarded=false;bladeSkillStepApplied=0;
    }

    float BladeReach()=>bladeSwordSkill!=null?Mathf.Clamp(bladeSwordSkill.Reach,1.5f,8f):bladePattern==2?3.05f:2.75f;
    float BladeAngleLow()=>bladeSwordSkill!=null?-Mathf.Clamp(bladeSwordSkill.Arc,15f,150f):bladePattern==1?-88f:bladePattern==2?-32f:-74f;
    float BladeAngleHigh()=>bladeSwordSkill!=null?Mathf.Clamp(bladeSwordSkill.Arc,15f,150f):bladePattern==1?72f:bladePattern==2?32f:84f;

    void StepSwordSkill(float progress){
        if(bladeSwordSkill==null||!body||!body.isGrounded)return;
        float step=Mathf.Clamp(bladeSwordSkill.Step,0,4);
        float target=step*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.46f,progress));
        float gap=target-bladeSkillStepApplied;
        if(gap<=.002f)return;
        bladeSkillStepApplied=target;
        // Use the controller/movement collisions; never teleport or climb a wall.
        body.Move((bladeFacing*Vector3.forward)*gap+Vector3.down*.04f);
    }

    void BreakSwordGuard(Adversary foe){
        if(bladeSwordSkill?.Effect!=SkillEffect.GuardBreak)return;
        foe.guardLeft=0;
        foe.guardGap=Mathf.Max(foe.guardGap,Mathf.Clamp(bladeSwordSkill.EffectPower,.18f,2.6f));
    }

    void ApplySwordSkillContact(Adversary foe,float healthBefore){
        var skill=bladeSwordSkill;
        if(skill==null||foe.health>=healthBefore)return;
        float power=skill.EffectPower;
        if(skill.Effect==SkillEffect.Mend){
            if(!bladeSkillMended){hp=Mathf.Min(100,hp+Mathf.Clamp(power,0,28));bladeSkillMended=true;}
            return;
        }
        if(foe.down)return;
        bool boss=foe==wardBoss||foe==arcOneSpider||foe.type==Vaelen;
        switch(skill.Effect){
         case SkillEffect.Stagger:
            // Boss-specific moves keep their telegraphs: interrupt ordinary foes only.
            if(!boss){
                float stagger=Mathf.Clamp(power,.10f,1.4f);
                foe.guardStagger=Mathf.Max(foe.guardStagger,stagger);
                foe.recover=Mathf.Max(foe.recover,stagger);
                foe.pending=false;foe.warm=0;
            }
            break;
         case SkillEffect.Chill:
            if(foe.tetherChillGap<=0){
                foe.tetherChillLeft=Mathf.Max(foe.tetherChillLeft,Mathf.Clamp(power,.10f,boss?1.25f:3f));
                foe.tetherChillGap=foe.tetherChillLeft+1.1f;
            }
            break;
         case SkillEffect.Root:
            if(!boss&&foe.tetherRootGap<=0){
                foe.tetherRootLeft=Mathf.Max(foe.tetherRootLeft,Mathf.Clamp(power,.10f,2.25f));
                foe.tetherRootGap=foe.tetherRootLeft+1.3f;
            }
            break;
        }
    }

    void ResolveBladeContact(Adversary foe,float force){
        float healthBefore=foe.health;
        BreakSwordGuard(foe);
        float strength=force+ConsumeParryRiposte(foe);
        if(foe==arcOneSpider)strength=AdjustThreadwidowBladeDamage(foe,strength);
        if(strength<=0){
            if(foe==arcOneSpider)arcOneSpiderBladePart=ThreadwidowMiss;
            return;
        }
        HitAdversary(foe,AeloriaEcho.Magic.Unmarked,strength);
        if(foe==arcOneSpider)arcOneSpiderBladePart=ThreadwidowMiss;
        if(!bladeMasteryAwarded&&foe.health<healthBefore){
            bladeMasteryAwarded=true;AwardSwordMasteryContact();
        }
        ApplySwordSkillContact(foe,healthBefore);
    }

    static Color32 SkillInkAlpha(int path,float alpha){
        Color32 ink=SwordSkillInks[path];
        ink.a=(byte)Mathf.Clamp(Mathf.RoundToInt(alpha*255f),0,255);
        return ink;
    }

    // Pixel clusters and a moving world-space stroke, not a fullscreen flash.
    void DrawSwordSkillFlare(){
        if(bladeSwordSkill==null)return;
        float tier=bladeSwordTier;
        float charge=Mathf.InverseLerp(.08f,BladeTrailStart+.02f,bladeAge);
        float release=Mathf.InverseLerp(BladeTrailStart,BladeTrailEnd+.12f,bladeAge);
        float opacity=Mathf.Clamp01((1-release)*1.4f);
        float spread=Mathf.Lerp(.72f,1.32f,tier);
        var normal=bladeFacing*Vector3.forward;
        var side=bladeFacing*Vector3.right;
        var center=walker.position+Vector3.up*1.19f+normal*.44f;
        int sparks=7+Mathf.RoundToInt(tier*15);
        for(int i=0;i<sparks;i++){
            float phase=i*2.39996f+bladeAge*7;
            float outward=(.34f+Mathf.Repeat(i*.618f,1)*.57f)*spread*(1.21f-charge*.47f+release*.77f);
            float uplift=(Mathf.Repeat(i*.327f,1)-.48f)*.86f+release*.39f;
            var pos=center+side*Mathf.Cos(phase)*outward+Vector3.up*uplift+
                normal*(Mathf.Sin(phase)*outward+release*.42f);
            AddBladeSquare(pos,Mathf.Lerp(.027f,.061f,tier)*(.64f+.36f*Mathf.Sin(phase)*Mathf.Sin(phase)),
                SkillInkAlpha(bladeSwordPath,opacity*(.47f+.45f*charge)));
        }
        if(release<=0||release>=1)return;
        float limit=Mathf.Min(.98f,release+.24f),start=Mathf.Max(0,limit-.47f);
        float radius=Mathf.Min(5.1f,BladeReach()*.81f);
        int layers=tier>=.72f?3:tier>=.41f?2:1;
        for(int layer=0;layer<layers;layer++){
            int count=14+layer*3;
            for(int i=0;i<count;i++){
                float a=Mathf.Lerp(start,limit,i/(float)count),b=Mathf.Lerp(start,limit,(i+1f)/count);
                float taper=(.052f+.20f*tier)*Mathf.Sin(Mathf.PI*(i+.5f)/count);
                float r=radius*(1-layer*.13f);
                float rise=layer*.19f;
                Vector3 oa=SwordArtStroke(a,r,rise),ob=SwordArtStroke(b,r,rise);
                AddBladeQuad(oa,ob,SwordArtStroke(b,r-taper,rise-.049f),SwordArtStroke(a,r-taper,rise-.049f),
                    SkillInkAlpha(bladeSwordPath,opacity*(layer==0?.92f:.59f)));
                if(layer==0)AddBladeQuad(oa,ob,SwordArtStroke(b,r-.035f,rise),SwordArtStroke(a,r-.035f,rise),
                    new Color32(255,252,222,(byte)(opacity*232)));
            }
        }
    }

    Vector3 SwordArtStroke(float t,float radius,float rise){
        if(bladePattern==2){
            return BladeTrailPoint(t,radius*.85f,rise);
        }
        float radians=Mathf.Lerp(BladeAngleHigh(),BladeAngleLow(),t)*Mathf.Deg2Rad;
        if(bladePattern==1)radians=-radians;
        var local=new Vector3(Mathf.Sin(radians)*radius,
            1.03f+rise+.47f*Mathf.Sin(Mathf.PI*t)+.35f*(.5f-t)*(bladePattern==1?-1:1),Mathf.Cos(radians)*radius);
        return walker.position+bladeFacing*local;
    }

    void DrawSwordSkillImpact(){
        if(bladeSkillImpact==null||bladeSparksLeft<=0)return;
        float left=bladeSparksLeft/.23f,t=1-left,tier=bladeSkillImpactTier;
        Vector3 side=Vector3.Cross(Vector3.up,bladeHitNormal);
        for(int i=0;i<9+Mathf.RoundToInt(tier*19);i++){
            float f=Mathf.Repeat(i*.618f,1),g=Mathf.Repeat(i*.431f+.19f,1);
            var pos=bladeImpact+(side*(f-.5f)*2.35f+Vector3.up*g*2.2f+bladeHitNormal*(.15f+f))*
                (t*Mathf.Lerp(.61f,1.53f,tier))-Vector3.up*(t*t*.65f);
            AddBladeSquare(pos,Mathf.Lerp(.035f,.105f,tier)*(.48f+.52f*left),
                SkillInkAlpha(bladeImpactPath,left*(.61f+g*.39f)));
        }
    }
 }
}
