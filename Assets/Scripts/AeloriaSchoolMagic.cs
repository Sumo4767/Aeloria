using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // The world/school partial may call TeachSolvathMagic directly after an explicit lesson.
        // This address is the outdoor lesson station, not a second school or a new quest.
        static readonly Vector3 SolvathLessonDesk=new(486f,.12f,730f);
        static readonly string[] SchoolSpellNames={"Cinder Dart","Bark Ward","Mend Thread"};
        static readonly float[] SchoolSpellCosts={26,24,38};
        static readonly float[] SchoolSpellCooldowns={1.05f,7.2f,13f};
        static readonly Color[] SchoolSpellPigments={new(1f,.49f,.21f),new(.62f,.96f,.75f),new(.79f,.71f,1f)};
        const float SchoolWardDuration=2.85f,SchoolWardCapacity=34f,SchoolMendDuration=3f,SchoolMendAmount=27f;
        const float SchoolDartSpeed=23f,SchoolDartRange=21f,SchoolDartRadius=.115f;
        bool schoolMagicKnown;
        int schoolSpell;
        readonly float[] schoolCooldown=new float[3];
        float schoolWardLeft,schoolWardBarrier,schoolWardPulse,schoolMendLeft,schoolMendPending;
        float schoolDartLeft,schoolBurstLeft,schoolCastLock;
        int schoolBurstTone;
        Vector3 schoolDartPosition,schoolDartPath,schoolBurstOrigin;

        bool TrySchoolMagicContext(Vector3 p,bool pressed)
        {
            if(FlatDistance(p,SolvathLessonDesk)>2.9f||Mathf.Abs(p.y-SolvathLessonDesk.y)>2.4f)
                return false;
            nearbyText=InteractHint(schoolMagicKnown?"Review the first magic lesson":"Attend Solvath's first magic lesson");
            if(pressed)
            {
                if(schoolMagicKnown)StoryNote("Cinder Dart strikes from afar. Bark Ward softens blows. Mend Thread fades if you take damage.");
                else TeachSolvathMagic();
            }
            return true;
        }
        bool TeachSolvathMagic()
        {
            if(screen!=Screen.Play||schoolMagicKnown)return false;
            schoolMagicKnown=true;schoolSpell=0;
            SchoolSignal(3,walker.position+Vector3.up*.95f);
            StoryNote("Three runes learned. ["+BoundName(Binding.SchoolSelect)+"] Change rune   ["+BoundName(Binding.SchoolCast)+"] Cast");
            return true;
        }

        void LoadSchoolMagic(StorySave save)
        {
            ClearSchoolEffects();
            schoolMagicKnown=save?.schoolMagic??false;
            schoolSpell=schoolMagicKnown?Mathf.Clamp(save?.schoolSpell??0,0,2):0;
            var stored=save?.schoolCooldown;
            for(int i=0;i<3;i++)
            {
                float t=schoolMagicKnown&&stored!=null&&i<stored.Length?stored[i]:0;
                schoolCooldown[i]=float.IsNaN(t)?0:Mathf.Clamp(t,0,SchoolSpellCooldowns[i]);
            }
        }
        void SaveSchoolMagic(StorySave save)
        {
            save.schoolMagic=schoolMagicKnown;save.schoolSpell=schoolSpell;
            if(schoolMagicKnown)save.schoolCooldown=(float[])schoolCooldown.Clone();
        }

        bool SchoolCastDown(Keyboard k)=>schoolMagicKnown&&BoundDown(Binding.SchoolCast,k);

        void UpdateSchoolMagicInput(Keyboard k,bool onFoot,bool dashTap,bool castPressed)
        {
            if(BoundDown(Binding.SchoolSelect,k))
            {
                if(!schoolMagicKnown)StoryNote("Find the optional first magic lesson in Solvath.");
                else schoolSpell=(schoolSpell+1)%3;
            }
            if(castPressed&&!dashTap&&onFoot)TryCastSchoolMagic();
            else if(BoundDown(Binding.SchoolCast,k)&&!schoolMagicKnown)
                StoryNote("Find the optional first magic lesson in Solvath.");
        }

        bool TryCastSchoolMagic()
        {
            if(!schoolMagicKnown||screen!=Screen.Play||HorseMounted||attack>0||dodge>0||schoolCastLock>0||guardHeld||guardParryLeft>0)
                return false;
            int spell=Mathf.Clamp(schoolSpell,0,2);
            if(schoolCooldown[spell]>0)
            {
                StoryNote(SchoolSpellNames[spell]+" is still recovering.");
                return false;
            }
            if(spell==2&&hp>=99.99f)
            {
                StoryNote("Your vitality is already full.");
                return false;
            }
            if(energy<SchoolSpellCosts[spell])
            {
                StoryNote("Not enough mana for "+SchoolSpellNames[spell]+".");
                return false;
            }
            energy-=SchoolSpellCosts[spell];
            schoolCooldown[spell]=SchoolSpellCooldowns[spell];
            schoolCastLock=spell==0?.20f:.25f;
            var center=walker.position;
            SchoolSignal(spell,center+Vector3.up*.92f);
            if(spell==0)
            {
                var from=center+Vector3.up*1.16f;
                schoolDartPath=SchoolDartAim(from);
                schoolDartPosition=from;
                schoolDartLeft=SchoolDartRange;
            }
            else if(spell==1)
            {
                schoolWardLeft=SchoolWardDuration;
                schoolWardBarrier=SchoolWardCapacity;
                schoolWardPulse=.15f;
            }
            else
            {
                schoolMendLeft=SchoolMendDuration;
                schoolMendPending=SchoolMendAmount;
            }
            return true;
        }

        Vector3 SchoolDartAim(Vector3 from)
        {
            // Camera-relative heading, with a small cone so gamepad-style orbit and ground height
            // do not turn the centre of the 3rd-person view into a permanent aim at the floor.
            Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            Vector3 best=forward;float weight=0;
            foreach(var e in new[]{rival,scout,widow})
            {
                if(!SchoolDartTarget(e))continue;
                Vector3 toward=SchoolDartCenter(e)-from;
                float range=toward.magnitude;
                if(range<.15f||range>SchoolDartRange)continue;
                var flat=new Vector3(toward.x,0,toward.z).normalized;
                float dot=Vector3.Dot(flat,forward);
                if(dot<.978f)continue;
                float score=(dot-.978f)*30-range*.0074f+.19f;
                if(score<=weight||Physics.Linecast(from,from+toward,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                best=toward/range;weight=score;
            }
            return best;
        }

        static bool SchoolDartTarget(Adversary e)=>e!=null&&e.root&&e.root.gameObject.activeInHierarchy&&!e.down&&!e.ally;
        static Vector3 SchoolDartCenter(Adversary e)=>e.root.position+Vector3.up*(e.type==Thread?1.38f:1.03f);

        static float SchoolDartEntry(Vector3 start,Vector3 dir,Vector3 target,float radius)
        {
            Vector3 d=target-start;
            float projection=Vector3.Dot(d,dir);
            float height=d.sqrMagnitude-projection*projection;
            float r2=radius*radius;
            if(height>r2)return float.PositiveInfinity;
            float q=Mathf.Sqrt(Mathf.Max(0,r2-height));
            if(projection+q<0)return float.PositiveInfinity;
            return Mathf.Max(0,projection-q);
        }

        void TickSchoolDart(float dt)
        {
            if(schoolDartLeft<=0)return;
            float step=Mathf.Min(schoolDartLeft,SchoolDartSpeed*dt);
            var dir=schoolDartPath;var p=schoolDartPosition;
            float terrain=Physics.SphereCast(p,SchoolDartRadius,dir,out var hit,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ?hit.distance:float.PositiveInfinity;
            Adversary best=null;float limit=Mathf.Min(step,terrain);
            foreach(var e in new[]{rival,scout,widow})
            {
                if(!SchoolDartTarget(e))continue;
                float d=SchoolDartEntry(p,dir,SchoolDartCenter(e),e.type==Thread?1.02f:.74f);
                if(d>=limit)continue;
                best=e;limit=d;
            }
            if(best!=null)
            {
                schoolDartLeft=0;
                SchoolSignal(0,p+dir*limit,false);
                HitAdversary(best,AeloriaEcho.Magic.Ember,29f);
                // Small creatures lose the attack they were winding up. Vaelen keeps his
                // committed mana cast and arena behaviour; ordinary clips merely flinch.
                if(!best.down&&best.type!=Vaelen)
                {
                    best.guardStagger=Mathf.Max(best.guardStagger,.34f);best.pending=false;best.warm=0;
                }
                return;
            }
            if(!float.IsPositiveInfinity(terrain))
            {
                schoolDartLeft=0;SchoolSignal(0,p+dir*terrain,false);return;
            }
            schoolDartPosition=p+dir*step;schoolDartLeft-=step;
            if(schoolDartLeft<=0)SchoolSignal(0,schoolDartPosition,false);
        }

        float ApplySchoolWard(float amount)
        {
            if(amount<=0||schoolWardLeft<=0||schoolWardBarrier<=0)return amount;
            float held=Mathf.Min(schoolWardBarrier,amount*.64f);
            schoolWardBarrier-=held;schoolWardPulse=.28f;
            if(schoolWardBarrier<=.015f)
            {
                schoolWardLeft=schoolWardBarrier=0;
                SchoolSignal(1,walker.position+Vector3.up*.88f);
            }
            return amount-held;
        }
        void InterruptSchoolMend()
        {
            if(schoolMendLeft<=0)return;
            schoolMendLeft=schoolMendPending=0;
            StoryNote("The blow broke Mend Thread.");
        }
        void TickSchoolMagic(float dt)
        {
            for(int i=0;i<3;i++)schoolCooldown[i]=Mathf.Max(0,schoolCooldown[i]-dt);
            schoolWardPulse=Mathf.Max(0,schoolWardPulse-dt);
            schoolWardLeft=Mathf.Max(0,schoolWardLeft-dt);
            if(schoolWardLeft<=0)schoolWardBarrier=0;
            schoolCastLock=Mathf.Max(0,schoolCastLock-dt);
            schoolBurstLeft=Mathf.Max(0,schoolBurstLeft-dt);
            if(schoolMendLeft>0)
            {
                float seconds=Mathf.Min(dt,schoolMendLeft);
                float amount=Mathf.Min(schoolMendPending,seconds*SchoolMendAmount/SchoolMendDuration);
                schoolMendLeft-=seconds;schoolMendPending-=amount;
                hp=Mathf.Min(100,hp+amount);
                if(hp>=99.999f)schoolMendLeft=schoolMendPending=0;
            }
            TickSchoolDart(dt);
            UpdateSchoolMagicDrawing();
        }
        void ClearSchoolEffects()
        {
            schoolWardLeft=schoolWardBarrier=schoolWardPulse=schoolMendLeft=schoolMendPending=0;
            schoolDartLeft=schoolBurstLeft=schoolCastLock=0;
            UpdateSchoolMagicDrawing();
        }
    }
}
