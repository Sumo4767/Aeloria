using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int GrimoireSpellCount=12,TotalRuneCount=SchoolCount+GrimoireSpellCount;
        // The permanent learned-rune indices and bit mask are unchanged. These appended
        // indices just select a page of the worn book and cache its cooldown.
        readonly struct GrimoireSpell
        {
            public readonly int book,tone;
            public readonly string name,purpose;
            public readonly float mana,cooldown,groundRange;
            public readonly Color ink;
            public GrimoireSpell(int book,string name,string purpose,float mana,float cd,int tone,Color ink,float groundRange=-1)
            {this.book=book;this.name=name;this.purpose=purpose;this.mana=mana;cooldown=cd;this.tone=tone;this.ink=ink;this.groundRange=groundRange;}
        }
        static readonly GrimoireSpell[] grimoireSpells={
            new(LampBook,"Wickflare","Close fire burst and stagger",24,5.4f,0,new Color(1,.63f,.24f)),
            new(LampBook,"Hearthglass","Brief strong protective ward",30,10.4f,1,new Color(1,.76f,.38f)),
            new(MereBook,"Undertow","Freezing pool at an aimed point",31,8.6f,3,new Color(.33f,.76f,1),9.8f),
            new(MereBook,"Drowned Crescent","A wide slowing wave",25,6.5f,7,new Color(.30f,.58f,.94f)),
            new(WayfarerBook,"Milestone Lash","Long, narrow interrupting strike",22,5.3f,8,new Color(.96f,.74f,.50f)),
            new(WayfarerBook,"Roadwarden's Step","Blink, then repel nearby foes",28,9f,4,new Color(.91f,.63f,1)),
            new(StillBook,"Breathless Bell","Silence nearby enemy windups",26,8.1f,7,new Color(.74f,.86f,1)),
            new(StillBook,"Still Bastion","Restore guard and absorb a hit",32,11.2f,5,new Color(.86f,.86f,.74f)),
            new(BriarBook,"Thorn Prison","Roots a cluster on target ground",34,9.1f,9,new Color(.57f,.87f,.39f),8.8f),
            new(BriarBook,"Bramble Lance","Piercing thorns in a narrow line",26,6.2f,9,new Color(.73f,.86f,.39f)),
            new(NightweftBook,"Widow's Loom","Wide web field that snares",39,10.2f,3,new Color(.83f,.61f,1),12f),
            new(NightweftBook,"Threadcutter","Shadow arc; stronger vs wounded",39,8.8f,11,new Color(1,.47f,.70f))
        };
        bool WornGrimoireSpell(int spell)=>spell>=SchoolCount&&spell<TotalRuneCount&&gear!=null
            &&grimoireSpells[spell-SchoolCount].book==gear.book;
        bool RuneAvailable(int spell)=>SchoolSpellKnown(spell)||WornGrimoireSpell(spell);
        bool HasAvailableRunes=>schoolMagicKnown||(gear!=null&&BookSpellIndex(gear.book)>=0);
        int AvailableRune()=>RuneAvailable(schoolSpell)?schoolSpell:StepSchoolSelection(TotalRuneCount-1,1);
        static string RuneName(int id)=>id<SchoolCount?SchoolSpellNames[id]:grimoireSpells[id-SchoolCount].name;
        static string RunePurpose(int id)=>id<SchoolCount?SchoolSpellPurpose[id]:grimoireSpells[id-SchoolCount].purpose;
        static Color RuneInk(int id)=>id<SchoolCount?SchoolSpellPigments[id]:grimoireSpells[id-SchoolCount].ink;
        static float RuneCost(int id)=>id<SchoolCount?SchoolSpellCosts[id]:grimoireSpells[id-SchoolCount].mana;
        static float RuneCooldown(int id)=>id<SchoolCount?SchoolSpellCooldowns[id]:grimoireSpells[id-SchoolCount].cooldown;
        static int BookSpellIndex(int book)
        {
            for(int i=0;i<grimoireSpells.Length;i+=2)if(grimoireSpells[i].book==book)return i;
            return -1;
        }
        static string EquippedGrimoireSpellList(int book)
        {
            int i=BookSpellIndex(book);
            return i>=0?grimoireSpells[i].name+"  /  "+grimoireSpells[i+1].name:"";
        }

        bool TryBookSpellLanding(int spell,out Vector3 point)
        {
            var page=grimoireSpells[spell-SchoolCount];
            if(spell-SchoolCount==5)return FindSchoolBlink(out point);
            if(page.groundRange>=0)return TrySchoolGround(page.groundRange,out point);
            point=walker.position;
            return true;
        }

        void CastGrimoireSpell(int spell,Vector3 center,Vector3 landing)
        {
            int art=spell-SchoolCount;
            int tone=grimoireSpells[art].tone;
            Vector3 f=SchoolForward;
            switch(art)
            {
                case 0: GrimoireArea(center,f,3.5f,-1,30,AeloriaEcho.Magic.Ember,tone,.48f);break;
                case 1:
                    schoolWardLeft=3.45f;schoolWardBarrier=Mathf.Max(schoolWardBarrier,48f);schoolWardPulse=.23f;
                    SchoolImpact(tone,center+Vector3.up*.84f,true);break;
                case 2: GrimoireArea(landing,f,3.1f,-1,36,AeloriaEcho.Magic.Frost,tone,0,1.85f);break;
                case 3: GrimoireArea(center,f,6.25f,.40f,26,AeloriaEcho.Magic.Frost,tone,.16f,2.35f);break;
                case 4: GrimoireLine(center,f,12f,.84f,33,AeloriaEcho.Magic.Storm,tone,.54f);break;
                case 5:
                    SchoolTrace(center+Vector3.up*.92f,landing+Vector3.up*.92f,tone);
                    moveVelocity=Vector3.zero;SetWalker(landing);
                    GrimoireArea(landing,f,2.6f,-1,18,AeloriaEcho.Magic.Root,tone,.76f);break;
                case 6: GrimoireArea(center,f,4.95f,-1,13,AeloriaEcho.Magic.Storm,tone,1f);break;
                case 7:
                    guardValue=Mathf.Min(GuardCapacity,guardValue+40f);
                    guardBrokenLeft=Mathf.Min(guardBrokenLeft,.20f);guardRegenDelay=0;
                    schoolWardLeft=Mathf.Max(schoolWardLeft,1.85f);
                    schoolWardBarrier=Mathf.Max(schoolWardBarrier,22f);schoolWardPulse=.25f;
                    schoolIronLeft=.87f;SchoolImpact(tone,center+Vector3.up*.79f,true);break;
                case 8: GrimoireArea(landing,f,2.55f,-1,31,AeloriaEcho.Magic.Root,tone,0,0,1.8f);break;
                case 9: GrimoireLine(center,f,8.7f,1.08f,39,AeloriaEcho.Magic.Root,tone,.18f,.65f);break;
                case 10: GrimoireArea(landing,f,4.15f,-1,32,AeloriaEcho.Magic.Root,tone,.22f,.95f,1.35f);break;
                case 11: GrimoireArea(center,f,5.1f,.22f,36,AeloriaEcho.Magic.Ember,tone,.36f,0,0,true);break;
            }
        }

        void GrimoireArea(Vector3 center,Vector3 forward,float radius,float cone,float damage,AeloriaEcho.Magic magic,
            int tone,float stagger,float chill=0,float root=0,bool wounded=false)
        {
            Vector3 origin=center+Vector3.up*.68f;
            SchoolImpact(tone,origin,true);
            if(cone>-1)SchoolTrace(origin,origin+forward*radius,tone);
            for(int i=0;i<MeridianCombatTargetCount&&screen==Screen.Play;i++){
                var foe=SchoolAdversary(i);
                if(!SchoolDartTarget(foe)||Mathf.Abs(foe.root.position.y-center.y)>2.05f)continue;
                var at=SchoolDartCenter(foe);
                var d=at-origin;d.y=0;
                if(d.sqrMagnitude>radius*radius||(cone>-1&&Vector3.Dot(d.normalized,forward)<cone)||!SchoolVisible(origin,at))continue;
                GrimoireHit(foe,at,wounded&&foe.health<=foe.max*.33f?damage*1.55f:damage,magic,tone,stagger,chill,root);
            }
        }

        void GrimoireLine(Vector3 center,Vector3 dir,float length,float halfWidth,float damage,AeloriaEcho.Magic magic,
            int tone,float stagger,float root=0)
        {
            Vector3 origin=center+Vector3.up*.95f;
            if(Physics.SphereCast(origin,.095f,dir,out var wall,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                length=Mathf.Max(.06f,wall.distance);
            SchoolTrace(origin,origin+dir*length,tone);
            SchoolImpact(tone,origin+dir*length,false);
            for(int i=0;i<MeridianCombatTargetCount&&screen==Screen.Play;i++){
                var foe=SchoolAdversary(i);
                if(!SchoolDartTarget(foe)||Mathf.Abs(foe.root.position.y-center.y)>2.05f)continue;
                var at=SchoolDartCenter(foe);
                var offset=at-origin;offset.y=0;
                float along=Vector3.Dot(offset,dir);
                if(along<0||along>length||(offset-dir*along).sqrMagnitude>halfWidth*halfWidth||!SchoolVisible(origin,at))continue;
                GrimoireHit(foe,at,damage,magic,tone,stagger,0,root);
            }
        }

        void GrimoireHit(Adversary foe,Vector3 at,float damage,AeloriaEcho.Magic magic,int tone,float stagger,float chill,float root)
        {
            HitAdversary(foe,magic,damage);
            if(stagger>0)StaggerSchoolEnemy(foe,stagger,true);
            if(foe.down)return;
            bool boss=foe==wardBoss||foe==arcOneSpider||foe.type==Vaelen;
            if(chill>0&&foe.tetherChillGap<=0){
                foe.tetherChillLeft=Mathf.Max(foe.tetherChillLeft,boss?Mathf.Min(chill,.95f):chill);
                foe.tetherChillGap=foe.tetherChillLeft+1.15f;
            }
            if(root>0&&!boss&&foe.tetherRootGap<=0){
                foe.tetherRootLeft=Mathf.Max(foe.tetherRootLeft,root);
                foe.tetherRootGap=foe.tetherRootLeft+1.6f;
            }
            SchoolImpact(tone,at,false);
        }
    }
}
