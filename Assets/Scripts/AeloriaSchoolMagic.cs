using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        static readonly Vector3 SolvathLessonDesk=new(486f,.12f,730f);
        const int SchoolCount=12,SchoolAll=(1<<SchoolCount)-1,SchoolLearningCue=SchoolCount;
        static readonly string[] SchoolSpellNames={
            "Cinder Dart","Bark Ward","Mend Thread","Frost Seal","Lantern Step","Iron Veil",
            "Storm Link","Hush Sigil","Echo Lantern","Briar Fan","Moonwell","Sunfall"
        };
        static readonly string[] SchoolSpellPurpose={
            "Ranged flame","Absorb damage","Healing thread","Ensnaring field","Short blink","Restore guard",
            "Chain lightning","Interrupting cone","Following light","Three thorns","Mana sanctuary","Delayed sun strike"
        };
        static readonly int[][] SchoolLessonSpells={new[]{0,1,2},new[]{3,5},new[]{6,11}};
        static readonly string[] SchoolLessons={"Attend the first rune lesson","Attend the shaping lesson","Attend the master rune lesson"};
        static readonly string[] SchoolLessonResult={
            "Learned Cinder Dart, Bark Ward and Mend Thread.",
            "Learned Frost Seal and Iron Veil.",
            "Learned Storm Link and Sunfall."
        };
        static readonly float[] SchoolSpellCosts={26,24,38,30,19,32,34,26,14,30,19,46};
        static readonly float[] SchoolSpellCooldowns={1.05f,7.2f,13f,9.5f,5.2f,11f,5.1f,7.6f,22f,2.3f,16f,12f};
        static readonly Color[] SchoolSpellPigments={
            new(1f,.49f,.21f),new(.62f,.96f,.75f),new(.79f,.71f,1f),new(.55f,.86f,1f),
            new(.92f,.72f,1f),new(.91f,.78f,.54f),new(.59f,.72f,1f),new(.69f,.89f,1f),
            new(1f,.83f,.47f),new(.85f,.55f,.50f),new(.42f,.82f,1f),new(1f,.67f,.28f)
        };
        const float SchoolWardDuration=2.85f,SchoolWardCapacity=34f,SchoolMendDuration=3f,SchoolMendAmount=27f;
        const float SchoolDartSpeed=23f,SchoolDartRange=21f,SchoolDartRadius=.115f;
        bool schoolMagicKnown;
        int schoolKnownMask,schoolSpell;
        float schoolBookPeek;
        readonly float[] schoolCooldown=new float[TotalRuneCount];
        float schoolWardLeft,schoolWardBarrier,schoolWardPulse,schoolMendLeft,schoolMendPending;
        float schoolDartLeft,schoolBurstLeft,schoolCastLock;
        int schoolBurstTone;
        Vector3 schoolDartPosition,schoolDartPath,schoolBurstOrigin;

        bool SchoolSpellKnown(int spell)=>spell>=0&&spell<SchoolCount&&(schoolKnownMask&(1<<spell))!=0;

        bool LearnSchoolSpell(int spell)
        {
            if(screen!=Screen.Play||spell<0||spell>=SchoolCount||SchoolSpellKnown(spell))return false;
            bool keep=RuneAvailable(schoolSpell);
            schoolKnownMask|=1<<spell;
            schoolMagicKnown=true;
            if(!keep)schoolSpell=spell;
            schoolBookPeek=3.25f;
            if(walker)SchoolSignal(SchoolLearningCue,walker.position+Vector3.up*.95f);
            return true;
        }
        int NextSchoolLesson()
        {
            for(int lesson=0;lesson<SchoolLessonSpells.Length;lesson++)
                foreach(int spell in SchoolLessonSpells[lesson])
                    if(!SchoolSpellKnown(spell))return lesson;
            return -1;
        }
        bool TrySchoolMagicContext(Vector3 p,bool pressed)
        {
            if(FlatDistance(p,SolvathLessonDesk)>2.9f||Mathf.Abs(p.y-SolvathLessonDesk.y)>2.4f)return false;
            int lesson=NextSchoolLesson();
            nearbyText=InteractHint(lesson<0?"Review practice and grimoire notes":SchoolLessons[lesson]);
            if(pressed)
            {
                if(lesson<0)
                {
                    schoolBookPeek=4f;
                    StoryNote("Academy lessons complete. Other runes are hidden in field grimoires.");
                }
                else TeachSolvathMagic();
            }
            return true;
        }
        bool TeachSolvathMagic()
        {
            if(screen!=Screen.Play)return false;
            int lesson=NextSchoolLesson();
            if(lesson<0)return false;
            bool keep=RuneAvailable(schoolSpell);
            foreach(int spell in SchoolLessonSpells[lesson])schoolKnownMask|=1<<spell;
            schoolMagicKnown=true;
            if(!keep)schoolSpell=SchoolLessonSpells[lesson][0];
            schoolBookPeek=4f;
            SchoolSignal(SchoolLearningCue,walker.position+Vector3.up*.95f);
            StoryNote(SchoolLessonResult[lesson]);
            return true;
        }

        int StepSchoolSelection(int chosen,int direction)
        {
            for(int i=1;i<=TotalRuneCount;i++)
            {
                int next=(chosen+i*direction+TotalRuneCount)%TotalRuneCount;
                if(RuneAvailable(next))return next;
            }
            return 0;
        }
        void LoadSchoolMagic(StorySave save)
        {
            ClearSchoolEffects();
            int learned=save?.schoolKnownSpells??0;
            schoolKnownMask=learned>0?learned&SchoolAll:save?.schoolMagic==true?7:0;
            schoolMagicKnown=schoolKnownMask!=0;
            int choice=save?.schoolSpell??0;
            schoolSpell=choice>=0&&choice<TotalRuneCount?choice:0;
            var stored=save?.schoolCooldown;
            schoolBookPeek=0;
            for(int i=0;i<TotalRuneCount;i++)
            {
                float t=stored!=null&&i<stored.Length?stored[i]:0;
                schoolCooldown[i]=float.IsNaN(t)?0:Mathf.Clamp(t,0,RuneCooldown(i));
            }
        }
        void SaveSchoolMagic(StorySave save)
        {
            save.schoolMagic=schoolMagicKnown;save.schoolSpell=schoolSpell;save.schoolKnownSpells=schoolKnownMask;
            save.schoolCooldown=(float[])schoolCooldown.Clone();
        }

        bool SchoolCastDown(Keyboard k)=>HasAvailableRunes&&BoundDown(Binding.SchoolCast,k);
        void UpdateSchoolMagicInput(Keyboard k,bool onFoot,bool dashTap,bool castPressed)
        {
            bool next=BoundDown(Binding.SchoolSelect,k),previous=BoundDown(Binding.SchoolPrevious,k);
            if(next!=previous)
            {
                if(!HasAvailableRunes)StoryNote("Visit Charterlight Academy or equip a found grimoire.");
                else{schoolSpell=StepSchoolSelection(AvailableRune(),next?1:-1);schoolBookPeek=3.2f;}
            }
            if(castPressed&&!dashTap&&onFoot)TryCastSchoolMagic();
            else if(BoundDown(Binding.SchoolCast,k)&&!HasAvailableRunes)
                StoryNote("Visit Charterlight Academy or equip a found grimoire.");
        }

        bool TryCastSchoolMagic()
        {
            if(!HasAvailableRunes||screen!=Screen.Play||HorseMounted||attack>0||dodge>0||schoolCastLock>0||guardHeld||guardParryLeft>0)
                return false;
            int spell=AvailableRune();
            if(!RuneAvailable(spell))return false;
            schoolSpell=spell;
            if(schoolCooldown[spell]>0){StoryNote(RuneName(spell)+" is still recovering.");return false;}
            if(spell==2&&hp>=MaxHealth-.01f){StoryNote("Your vitality is already full.");return false;}
            if(spell==5&&guardValue>=GuardCapacity-.01f&&guardBrokenLeft<=0){StoryNote("Your guard is already full.");return false;}
            float manaCost=GearMana(RuneCost(spell));
            if(energy<manaCost){StoryNote("Not enough mana for "+RuneName(spell)+".");return false;}
            Vector3 landing=walker.position;
            if(spell==4&&!FindSchoolBlink(out landing)){StoryNote("Lantern Step needs a clear, solid path.");return false;}
            if((spell==3||spell==11)&&!TrySchoolGround(spell==3?8.5f:16.5f,out landing))
            {StoryNote("That rune needs visible, level ground.");return false;}
            if(spell==10&&!TrySchoolGround(0,out landing)){StoryNote("Moonwell needs solid ground beneath you.");return false;}
            if(spell>=SchoolCount&&!TryBookSpellLanding(spell,out landing)){StoryNote("This spell needs a clear, solid path.");return false;}
            energy-=manaCost;schoolCooldown[spell]=RuneCooldown(spell);
            schoolCastLock=spell==0?.20f:.25f;
            var center=walker.position;
            SchoolSignal(spell<SchoolCount?spell:grimoireSpells[spell-SchoolCount].tone,center+Vector3.up*.92f);
            if(spell>=SchoolCount){CastGrimoireSpell(spell,center,landing);return true;}
            if(spell==0)
            {
                var from=center+Vector3.up*1.16f;
                schoolDartPath=SchoolDartAim(from);
                schoolDartPosition=from;
                schoolDartLeft=SchoolDartRange;
            }
            else if(spell==1){schoolWardLeft=SchoolWardDuration;schoolWardBarrier=SchoolWardCapacity;schoolWardPulse=.15f;}
            else if(spell==2){schoolMendLeft=SchoolMendDuration;schoolMendPending=SchoolMendAmount;}
            else CastSchoolAdvanced(spell,center,landing);
            return true;
        }

        Vector3 SchoolDartAim(Vector3 from)
        {
            var candidate=FindSchoolEnemy(from,SchoolForward,SchoolDartRange,.978f);
            return candidate!=null?(SchoolDartCenter(candidate)-from).normalized:SchoolForward;
        }
        static bool SchoolDartTarget(Adversary e)=>e!=null&&e.root&&e.root.gameObject.activeInHierarchy&&!e.down&&!e.ally;
        static Vector3 SchoolDartCenter(Adversary e)=>e.hurtAnchor?e.hurtAnchor.position:e.root.position+Vector3.up*(e.type==Thread?1.38f:e.type==ArcOneRootwardenType?1.49f:1.03f);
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
        Adversary SweepSchoolDart(Vector3 p,Vector3 dir,float radius,float distance,out float hitDistance)
        {
            float terrain=Physics.SphereCast(p,radius,dir,out var hit,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ?hit.distance:float.PositiveInfinity;
            Adversary best=null;
            hitDistance=terrain;
            float limit=Mathf.Min(distance,terrain);
            for(int i=0;i<MeridianCombatTargetCount;i++)
            {
                var e=SchoolAdversary(i);
                if(!SchoolDartTarget(e))continue;
                float d=SchoolDartEntry(p,dir,SchoolDartCenter(e),e.hurtAnchor?1.28f:e.type==Thread?1.02f:e.type==ArcOneRootwardenType?1.01f:.74f);
                if(d>=limit)continue;
                best=e;limit=d;hitDistance=d;
            }
            return best;
        }
        void TickSchoolDart(float dt)
        {
            if(schoolDartLeft<=0||dt<=0)return;
            float step=Mathf.Min(schoolDartLeft,SchoolDartSpeed*dt);
            var dir=schoolDartPath;var p=schoolDartPosition;
            var best=SweepSchoolDart(p,dir,SchoolDartRadius,step,out float distance);
            if(best!=null)
            {
                schoolDartLeft=0;SchoolImpact(0,p+dir*distance,true);
                HitAdversary(best,AeloriaEcho.Magic.Ember,29f);
                StaggerSchoolEnemy(best,.34f,false);
                return;
            }
            if(!float.IsPositiveInfinity(distance))
            {
                schoolDartLeft=0;SchoolImpact(0,p+dir*distance,false);return;
            }
            schoolDartPosition=p+dir*step;schoolDartLeft-=step;
            if(schoolDartLeft<=0)SchoolImpact(0,schoolDartPosition,false);
        }

        float ApplySchoolWard(float amount)
        {
            if(amount<=0||schoolWardLeft<=0||schoolWardBarrier<=0)return amount;
            float held=Mathf.Min(schoolWardBarrier,amount*.64f);
            schoolWardBarrier-=held;schoolWardPulse=.28f;
            SchoolImpact(1,walker.position+Vector3.up*.88f,schoolWardBarrier<=.015f);
            if(schoolWardBarrier<=.015f)schoolWardLeft=schoolWardBarrier=0;
            return amount-held;
        }
        void InterruptSchoolMend()
        {
            if(schoolMendLeft<=0)return;
            schoolMendLeft=schoolMendPending=0;
            SchoolImpact(2,walker.position+Vector3.up*.72f,false);
            StoryNote("The blow broke Mend Thread.");
        }
        void TickSchoolMagic(float dt)
        {
            for(int i=0;i<TotalRuneCount;i++)schoolCooldown[i]=Mathf.Max(0,schoolCooldown[i]-dt);
            schoolWardPulse=Mathf.Max(0,schoolWardPulse-dt);
            schoolWardLeft=Mathf.Max(0,schoolWardLeft-dt);
            if(schoolWardLeft<=0)schoolWardBarrier=0;
            schoolCastLock=Mathf.Max(0,schoolCastLock-dt);
            schoolBookPeek=Mathf.Max(0,schoolBookPeek-dt);
            schoolBurstLeft=Mathf.Max(0,schoolBurstLeft-dt);
            if(schoolMendLeft>0)
            {
                float seconds=Mathf.Min(dt,schoolMendLeft);
                float amount=Mathf.Min(schoolMendPending,seconds*SchoolMendAmount/SchoolMendDuration);
                schoolMendLeft-=seconds;schoolMendPending-=amount;
                hp=Mathf.Min(MaxHealth,hp+amount);
                if(hp>=MaxHealth-.001f)schoolMendLeft=schoolMendPending=0;
            }
            TickSchoolDart(dt);
            if(screen==Screen.Play)TickSchoolAdvanced(dt);
            TickSchoolInkBursts(dt);
            UpdateSchoolMagicDrawing();
        }
        void ClearSchoolEffects()
        {
            schoolWardLeft=schoolWardBarrier=schoolWardPulse=schoolMendLeft=schoolMendPending=0;
            schoolDartLeft=schoolBurstLeft=schoolCastLock=0;
            ResetSchoolAdvanced();
            ResetSchoolInkBursts();
            UpdateSchoolMagicDrawing();
        }
    }
}
