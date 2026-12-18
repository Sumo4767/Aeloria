using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // Keep this order: the index is the on-disk discovery bit for a chronicle.
        readonly struct WaystoneSite
        {
            public readonly string Name;
            public readonly Vector3 Anchor;
            public readonly int Gate;
            public WaystoneSite(string name, Vector3 anchor, int gate=0)
            { Name=name; Anchor=anchor; Gate=gate; }
        }
        static WaystoneSite[] waystoneSites;
        static WaystoneSite[] WaystoneSites => waystoneSites ??= GetWaystoneSites();
        static WaystoneSite[] GetWaystoneSites()
        {
            Vector3 Surface(float x,float z)=>new(x,SolHeight(x,z),z);
            Vector3 City(float x,float z)=>KingdomWorld(new Vector2(x,z),SolvathKingdomFloor(x,z));
            Vector3 Frontier(int index)
            {
                var a=SolvathFrontierAnchors[index];
                return Surface(a.x-2.3f,a.z+5.2f);
            }
            return new WaystoneSite[]{
                new("Ashward Road",Surface(-3.2f,-36)),
                new("Cedarfell",Surface(-35.5f,123)),
                new("Lantern Refuge",Surface(-21,310)),
                new("High Lantern",Surface(42,435)),
                new("Vesper Steps",City(-68,31)),
                new("Bellmantle Climb",City(16.7f,153)),
                new("Candlewick East",City(103,58)),
                new("Charterlight Approach",Surface(587,1047)),
                new("Thorncross",Frontier(0)),
                new("Reedhaven",Frontier(1)),
                new("Cairnwatch",Frontier(2)),
                new("Icefall Reach",Frontier(3)),
                new("Marlwater",Frontier(4)),
                new("Emberwake",Frontier(5)),
                new("Impound Pier",BrassSite(2.9f,-34)-Vector3.up*.13f,1),
                new("Ash-Trenches",BrassSite(-22,15)-Vector3.up*.13f,2),
                new("Foundry Ring",FoundryRingWorld(96,110)-Vector3.up*.12f,3),
                new("Gilded Apex",GildedApexWorld(165,88)-Vector3.up*.13f,4),
                new("Upper Crown",UpperApexWorld(289,108)-Vector3.up*.13f,4),
            };
        }
        sealed class WaystoneArt
        {
            public Transform Root,Ember;
            public LineRenderer Ring;
            public Vector3 Point;
        }
        WaystoneArt[] waystoneArt;
        float[] waystoneNextBuild;
        static readonly Color WaystoneLight=new(.53f,.91f,.84f);
        static readonly Color WaystoneDark=new(.36f,.46f,.52f);
        int waystones;
        float waystoneCombatUntil;
        int WaystoneCount=>WaystoneSites.Length;
        Vector3 WaystonePosition(int id)=>waystoneArt!=null&&waystoneArt[id]?.Root?waystoneArt[id].Point:WaystoneSites[id].Anchor;
        string WaystoneName(int id)=>WaystoneSites[id].Name;
        bool WaystoneValid(int id)=>id>=0&&id<WaystoneCount;
        bool WaystoneUnlocked(int id)=>WaystoneValid(id)&&(waystones&(1<<id))!=0;
        void LoadWaystones(int mask)
        {
            waystones=mask&((1<<WaystoneCount)-1);
            waystoneCombatUntil=0;
            if(waystoneArt==null)return;
            for(int i=0;i<waystoneArt.Length;i++)RefreshWaystoneArt(i);
        }
        bool WaystoneGateOpen(WaystoneSite site)=>site.Gate switch
        {
            0=>true,
            1=>arcOne.veridiaUnlocked,
            2=>arcOne.veridiaUnlocked&&arcOne.brassRoute>=2,
            3=>FoundryRingAdmitted,
            4=>ApexAdmitted,
            _=>false
        };
        void DelayWaystoneTravel()=>waystoneCombatUntil=Time.unscaledTime+6f;
        bool WaystoneThreatNearby()
        {
            Vector3 p=walker.position;
            bool Threat(Adversary enemy)=>enemy!=null&&!enemy.down&&!enemy.ally&&enemy.root&&
                enemy.root.gameObject.activeInHierarchy&&Mathf.Abs(p.y-enemy.root.position.y)<5&&
                FlatDistance(p,enemy.root.position)<13;
            if(ironFoe!=null||Threat(rival)||Threat(scout)||Threat(widow))return true;
            foreach(var guard in meridianGuards)if(Threat(guard))return true;
            return false;
        }
        string WaystoneTravelBlock(int id)
        {
            if(!WaystoneValid(id)||!WaystoneUnlocked(id))return "Visit this waystone to attune it.";
            if(!sessionStarted||!walker||!body||screen!=Screen.Map||arcOneFlight||InBossPractice)
                return "Open the chart during regular exploration to travel.";
            if(meridianArena==4||InAeloriaHouseInterior(walker.position)||meridianArena==1||meridianArena==2)
                return "Return outdoors before fast travel.";
            if(!WaystoneGateOpen(WaystoneSites[id]))return "The route to this waystone is still closed.";
            if((WaystoneSites[id].Gate!=0)!=InVeridiaApproach(walker.position))
                return "Use the wind-skiff to travel between Solvath and Veridia.";
            if(HorseMounted)return "Dismount before fast travel. Bracken stays where you leave him.";
            if(aeloriaSwimming||fall<-6.5f)return "Find dry footing before fast travel.";
            if(Time.unscaledTime<waystoneCombatUntil||attack>0||dodge>0||WaystoneThreatNearby())
                return "Fast travel is unavailable during combat.";
            if(FlatDistance(walker.position,WaystonePosition(id))<3.8f)return "You are already at this waystone.";
            return null;
        }
        bool TryTravelWaystone(int id,out string reason)
        {
            reason=WaystoneTravelBlock(id);
            if(reason!=null)return false;
            Vector3 old=walker.position, marker=WaystonePosition(id);
            PrewarmSolvathFrontier(marker);
            Physics.SyncTransforms();
            bool safe=false;
            Vector3 target=default;
            // Use a surrounding landing pad, never the rock itself or a neighboring roof.
            for(int ring=0;ring<3&&!safe;ring++)
                for(int i=0;i<8&&!safe;i++)
                {
                    float angle=i*Mathf.PI*.25f;
                    var p=marker+(1.72f+ring*.42f)*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    if(TryWaystoneGround(p,out target)&&Mathf.Abs(target.y-marker.y)<.70f)
                    {safe=true;break;}
                }
            if(!safe)
            {
                PrewarmSolvathFrontier(old);
                Physics.SyncTransforms();
                reason="There is no safe landing at this waystone.";
                return false;
            }
            CancelBladeForDodge();ClearSchoolEffects();ClearTetherArts();ResetDefense(false);
            attack=dodge=blink=0;moveVelocity=Vector3.zero;
            SetWalker(target);
            SetStoryScreen(Screen.Play);
            UpdateStoryCamera(true);
            SaveWorld();
            StoryNote("Arrived at "+WaystoneName(id)+".");
            return true;
        }
        static bool TryWaystoneGround(Vector3 expected,out Vector3 point)
        {
            point=default;
            if(!Physics.Raycast(expected+Vector3.up*1.25f,Vector3.down,out var hit,2.85f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||hit.normal.y<.74f||
                Mathf.Abs(hit.point.y-expected.y)>1.1f)return false;
            var foot=hit.point+Vector3.up*.105f;
            if(TryAeloriaSwimSurface(foot.x,foot.z,out float water)&&foot.y<=water+.055f)return false;
            if(!SolvathCanRestore(foot)||Physics.CheckCapsule(foot+Vector3.up*.34f,foot+Vector3.up*1.52f,.31f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            point=foot;
            return true;
        }
        bool TryWaystoneContext(Vector3 p,bool pressed)
        {
            if(!sessionStarted||screen!=Screen.Play||!walker||arcOneFlight||InBossPractice||
                meridianArena==1||meridianArena==2||InAeloriaHouseInterior(p))return false;
            waystoneArt??=new WaystoneArt[WaystoneCount];
            waystoneNextBuild??=new float[WaystoneCount];
            for(int i=0;i<WaystoneCount;i++)
            {
                var site=WaystoneSites[i];
                if(!WaystoneGateOpen(site)||FlatDistance(p,site.Anchor)>76||Mathf.Abs(p.y-site.Anchor.y)>18)continue;
                if(waystoneArt[i]==null&&Time.unscaledTime>=waystoneNextBuild[i])
                {
                    waystoneNextBuild[i]=Time.unscaledTime+.55f;
                    if(FlatDistance(p,site.Anchor)<9f)Physics.SyncTransforms();
                    TryBuildWaystone(i);
                }
                var art=waystoneArt[i];
                if(art==null||!art.Root||FlatDistance(p,art.Point)>2.6f||Mathf.Abs(p.y-art.Point.y)>2f)continue;
                bool known=WaystoneUnlocked(i);
                nearbyText=InteractHint((known?"Read ":"Attune ")+site.Name+" waystone");
                if(!pressed)return true;
                if(HorseMounted||aeloriaSwimming){StoryNote("Stand beside the waystone on foot.");return true;}
                if(known){StoryNote("Waystone attuned. Open the chart to choose a destination.");return true;}
                waystones|=1<<i;
                RefreshWaystoneArt(i);
                AeloriaCoreSound(false);
                SaveWorld();
                StoryNote("Waystone attuned: "+site.Name+". Find more to fast travel between them.");
                return true;
            }
            return false;
        }
        void TryBuildWaystone(int id)
        {
            var site=WaystoneSites[id];
            // Static ground may be disabled until a streamed cell near the player is loaded.
            Vector3 point=default;
            bool found=false;
            for(int ring=0;ring<3&&!found;ring++)
                for(int i=0;i<(ring==0?1:8)&&!found;i++)
                {
                    float angle=i*Mathf.PI*.25f;
                    var p=site.Anchor+ring*.9f*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    found=TryWaystoneGround(p,out point);
                }
            if(!found)return;
            point-=Vector3.up*.10f;
            var mesh=new SolvathMesh();
            mesh.Tube(42,45,Vector3.up*.015f,Vector3.up*.18f,.74f,.63f,8);
            mesh.Tube(30,31,Vector3.up*.16f,Vector3.up*.31f,.46f,.41f,6);
            mesh.Tube(31,32,Vector3.up*.31f,Vector3.up*1.43f,.33f,.24f,6);
            mesh.Tube(56,55,Vector3.up*1.42f,Vector3.up*1.58f,.32f,.25f,6);
            mesh.Gem(45,32,Vector3.up*1.71f,new Vector3(.27f,.26f,.27f),.5f);
            var root=SolRender("Waystone / "+site.Name,mesh);
            root.position=point;
            var block=root.gameObject.AddComponent<BoxCollider>();
            block.size=new Vector3(.56f,1.42f,.54f);block.center=Vector3.up*.78f;
            var gem=new SolvathMesh();
            gem.Gem(20,22,Vector3.zero,new Vector3(.23f,.32f,.23f),.5f);
            var ember=SolRender("Waystone / attuned ember",gem);
            ember.SetParent(root,false);ember.localPosition=Vector3.up*2.02f;
            var ringGlyph=MakeRing(root,"Waystone / carved ground seal");
            ringGlyph.transform.localPosition=Vector3.up*.188f;
            ringGlyph.transform.localScale=new Vector3(.62f,1,.62f);
            ringGlyph.widthMultiplier=.036f;
            waystoneArt[id]=new WaystoneArt{Root=root,Ember=ember,Ring=ringGlyph,Point=point};
            RefreshWaystoneArt(id);
        }
        void RefreshWaystoneArt(int id)
        {
            var art=waystoneArt[id];
            if(art==null||!art.Root)return;
            art.Root.gameObject.SetActive(WaystoneGateOpen(WaystoneSites[id]));
            bool known=WaystoneUnlocked(id);
            art.Ember.gameObject.SetActive(known);
            SetRing(art.Ring,known?WaystoneLight:WaystoneDark);
        }
    }
}
