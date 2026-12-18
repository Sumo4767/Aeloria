using System;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // Arc I owns optional quest rewards and the save bitmask. This scene component owns only
        // the walkable set, the encounter, and whether its local interaction has just resolved.
        public Action<int> MeridianOutpostReward;
        public Func<int, bool> MeridianOutpostResolved;
        public const int MeridianOutpostCount = 3;
        const int MeridianBandit = 4;
        const int outpostGuardsPerSite = 2;
        const int MeridianCombatTargetCount = 4 + MeridianOutpostCount * outpostGuardsPerSite;

        static readonly Vector2[] outpostSites = { new(39, 155), new(72, 194), new(-244, 477) };
        static readonly string[] outpostNames = { "Briar Toll", "Hollowglass Bell Camp", "Sable Ledger" };
        static readonly Vector2[] stageOneActions = { new(-4.9f, 4.7f), new(-6.9f, 3.1f), new(5.65f, 4.9f) };
        static readonly Vector2 secondBell = new(6.9f, -2.8f);
        readonly MeridianSite[] meridianSites = new MeridianSite[MeridianOutpostCount];
        readonly Adversary[] meridianGuards = new Adversary[MeridianOutpostCount * outpostGuardsPerSite];

        sealed class MeridianSite
        {
            public int steps;
            public bool completed, seen, quiet, released;
            public Transform tokenA, tokenB, courier;
            public readonly bool[] alerted = new bool[outpostGuardsPerSite];
            public readonly int[] patrol = new int[outpostGuardsPerSite];
        }

        public static string MeridianOutpostName(int id) => ValidMeridianOutpost(id) ? outpostNames[id] : "";
        public static Vector3 MeridianOutpostCheckpoint(int id) => ValidMeridianOutpost(id) ? MeridianPoint(id, new(0, -12), .12f) : Vector3.zero;
        public static Vector3 MeridianOutpostMarker(int id) => ValidMeridianOutpost(id) ? MeridianPoint(id, Vector2.zero, .12f) : Vector3.zero;
        static bool ValidMeridianOutpost(int id) => id >= 0 && id < MeridianOutpostCount;
        static Vector3 MeridianPoint(int id, Vector2 local, float lift = 0)
        {
            var p = outpostSites[id] + local;
            return new Vector3(p.x, SolHeight(p.x, p.y) + lift, p.y);
        }
        static Vector2 MeridianLocal(int id, Vector3 p) => new(p.x - outpostSites[id].x, p.z - outpostSites[id].y);
        bool MeridianSettled(int id, MeridianSite site) => site.completed || MeridianOutpostResolved?.Invoke(id) == true;
        Adversary MeridianCombatEnemy(int i) => i switch
        {
            0 => rival, 1 => scout, 2 => widow,
            MeridianCombatTargetCount - 1 => ironFoe,
            _ => i >= 3 && i < MeridianCombatTargetCount ? meridianGuards[i - 3] : null
        };

        static bool IsMeridianClearing(float x, float z)
        {
            for (int id = 0; id < MeridianOutpostCount; id++)
            {
                var local = MeridianLocal(id, new Vector3(x, 0, z));
                if (Mathf.Abs(local.x) < 10.5f && Mathf.Abs(local.y) < 9.5f) return true;
                if (Mathf.Abs(local.x) < 2.2f && local.y > -14.5f && local.y < -8.4f) return true;
                if (id == 1 && local.x > -16f && local.x < -9.4f && Mathf.Abs(local.y - 2.6f) < 2.3f) return true;
            }
            return false;
        }

        void BuildMeridianOutposts()
        {
            if (meridianSites[0] != null) return;
            // Only clear procedural vegetation on the yard and the narrow route into it. Keep
            // all authored props, terrain, signposts, collision shores and existing camp NPCs.
            foreach (var box in solvathRoot.GetComponentsInChildren<BoxCollider>())
            {
                var at = box.transform.position;
                if (IsMeridianClearing(at.x, at.z) && (box.name == "Copper wood trunk" ||
                    box.name == "Root collision below pixel tree" || box.name == "Wildlands / alder trunk" ||
                    box.name == "Wildlands / exposed rock")) box.enabled = false;
            }
            for (int i = solSprites.Count - 1; i >= 0; i--)
            {
                var s = solSprites[i];
                if ((s.art <= 4 || s.art == 16 || s.art == 17) && IsMeridianClearing(s.at.x, s.at.z)) solSprites.RemoveAt(i);
            }
            for (int id = 0; id < MeridianOutpostCount; id++) BuildMeridianSite(id);
        }

        void BuildMeridianSite(int id)
        {
            var site = meridianSites[id] = new MeridianSite();
            var art = new SolvathMesh();
            var routes = new SolvathMesh();
            var center = outpostSites[id];
            Vector3 P(float x, float z, float y = 0) => MeridianPoint(id, new(x,z), y);
            void Route(float width, params Vector2[] local)
            {
                for (int i = 0; i < local.Length; i++) local[i] += center;
                SolTrail(routes, SolvathDensifyPath(local, 1.35f), width);
            }
            Route(2.4f, new(0,-16), new(0,-8), new(-.6f,-4), new(0,0), stageOneActions[id]);
            if(id == 0)
            {
                Route(2.0f,new(-45,4),new(-28,-4),new(-15,-11),new(0,-16));
                CivicSign("BRIAR TOLL",P(-33,-1,1.45f),85,39,P(-33,-1).y);
            }
            else if(id == 2)
            {
                Route(2.0f,new(-6,-27),new(-4,-24),new(-1,-20),new(0,-16));
                CivicSign("SABLE LEDGER",P(-5,-24,1.42f),0,39,P(-5,-24).y);
            }
            Route(1.65f, new(id==1?-21:-15,id==1?4.0f:2.6f), new(-15,2.6f),
                new(-9,2.6f), new(-5.5f,2.8f), new(-2,0));
            if (id == 2) Route(1.65f, new(2,13), new(2,8), new(3.3f,6.4f), stageOneActions[id]);
            SolRender("Outpost / " + outpostNames[id] + " footpaths", routes);
            CivicSign(outpostNames[id].ToUpperInvariant(), P(2.5f,-12,1.85f), 0, 44, P(2.5f,-12).y);
            CivicSign(id == 0 ? "OLD TRAPPER TRACK" : id == 1 ? "LOW STONE WAY" : "ABBEY SERVICE CUT",
                P(-13,3.9f,1.35f), 90, 38, P(-13,3.9f).y);
            if (id == 2) CivicSign("SERVANT'S ENTRY", P(3.5f,12,1.55f), 180, 37, P(3.5f,12).y);

            void Wall(float x0, float z0, float x1, float z1)
            {
                bool alongX = Mathf.Abs(x1-x0) > .02f;
                float length = alongX ? Mathf.Abs(x1-x0) : Mathf.Abs(z1-z0);
                int spans = Mathf.CeilToInt(length/(id == 0 ? .61f : 1.34f));
                for (int j = 0; j < spans; j++)
                {
                    float t = (j+.5f)/spans;
                    var face = P(Mathf.Lerp(x0,x1,t), Mathf.Lerp(z0,z1,t));
                    float high = id == 0 ? 2.06f + Mathf.Sin(j*3.46f+length)*.23f :
                        id == 1 ? 1.45f + (j%5==1 ? .54f : .07f*Mathf.Cos(j*2.7f)) :
                        1.83f + (j%4==1 ? .44f : j%5==2 ? -.19f : .10f);
                    float span = length/spans;
                    var size = new Vector3(alongX?span+.035f:.65f,high,alongX?.65f:span+.035f);
                    int shade = id == 0 ? (j%4==0?29:7) : id == 1 ? (j%4==0?63:61) : (j%4==0?44:41);
                    art.Box(shade,face+Vector3.up*(high*.49f),size,Quaternion.identity);
                    if (id == 0)
                        art.Gem(j%3==0?32:8,30,face+Vector3.up*(high-.025f),new(.33f,.39f,.33f),j*.42f);
                    else
                    {
                        art.Box(id == 1?60:42,face+Vector3.up*(high+.028f),new(alongX?span+.08f:.79f,.095f,alongX?.79f:span+.08f),Quaternion.identity);
                        art.Box(id == 1?52:46,face+Vector3.up*(high*.32f),new(alongX?span*.78f:.66f,.084f,alongX?.66f:span*.78f),Quaternion.identity);
                    }
                }
                // Short colliders follow the terrain grade rather than spanning an inclined yard.
                int blocks = Mathf.CeilToInt(length/2.2f);
                for(int i=0;i<blocks;i++)
                {
                    float t=(i+.5f)/blocks;
                    var c=P(Mathf.Lerp(x0,x1,t),Mathf.Lerp(z0,z1,t));
                    float height=id==0?1.88f:id==1?1.50f:1.76f;
                    SolSolid("Outpost / " + outpostNames[id] + " wall",c+Vector3.up*(height*.43f),
                        new Vector3(alongX?length/blocks+.018f:.65f,height,alongX?.65f:length/blocks+.018f));
                }
            }
            Wall(-9,-8,-1.7f,-8); Wall(1.7f,-8,9,-8);
            Wall(-9,-8,-9,.9f); Wall(-9,4.2f,-9,8);
            if (id == 1){Wall(9,-8,9,-4.7f);Wall(9,-1.4f,9,8);}else Wall(9,-8,9,8);
            if (id == 2){Wall(-9,8,.35f,8);Wall(3.65f,8,9,8);}else Wall(-9,8,9,8);

            var lintel = P(0,-8,id==1?2.83f:3.10f);
            art.Box(id==0?30:61,lintel,new(3.7f,.26f,.71f),Quaternion.identity);
            foreach(float side in new[]{-1.95f,1.95f})
            {
                art.Box(id==0?7:42,P(side,-8,1.48f),new(.62f,3.13f,.68f),Quaternion.identity);
                art.Box(id==0?37:id==1?19:25,P(side,-8.37f,1.61f),new(.23f,.79f,.038f),Quaternion.identity);
            }

            void Supply(float x,float z,int pigment,bool solid)
            {
                var p=P(x,z);
                art.Box(pigment,p+Vector3.up*.39f,new(1.16f,.77f,.91f),Quaternion.Euler(0,(x+z)*7,0));
                art.Box(id==1?58:32,p+Vector3.up*.80f,new(1.25f,.10f,.99f),Quaternion.Euler(0,(x+z)*7,0));
                if(solid)SolSolid("Outpost supply cover",p+Vector3.up*.38f,new(1.03f,.78f,.84f));
            }
            Supply(3.5f,-3.7f,id==1?63:7,true);
            Supply(-2.85f,2.4f,id==2?43:29,true);
            Supply(4.55f,2.3f,id==0?29:41,true);
            Supply(5.55f,2.55f,id==1?60:43,false);
            Supply(-6,-5.5f,id==0?8:32,false);

            void Shelter(float x, float z, int cloth, int dim)
            {
                foreach(float dx in new[]{-1.25f,1.25f})foreach(float dz in new[]{-1.6f,1.6f})
                    art.Box(7,P(x+dx,z+dz,1.18f),new(.12f,2.42f,.12f),Quaternion.identity);
                Vector3 A(float dx,float dz,float y)=>P(x+dx,z+dz,y);
                art.Quad(cloth,A(-1.62f,-1.95f,2.28f), A(-1.62f,1.95f,2.28f),A(0,1.9f,3.40f),A(0,-1.9f,3.40f));
                art.Quad(dim,A(0,-1.9f,3.40f),A(0,1.9f,3.40f),A(1.62f,1.95f,2.28f),A(1.62f,-1.95f,2.28f));
                art.Quad(dim,A(1.62f,-1.95f,2.29f),A(1.62f,1.95f,2.29f),A(1.67f,1.76f,1.81f),A(1.67f,-1.72f,1.89f));
                art.Box(30,P(x,z+.52f,.71f),new(1.55f,.18f,.89f),Quaternion.identity);
            }

            if (id == 0)
            {
                Shelter(5.75f,4.6f,49,36);
                var gate=P(-4.9f,5.05f);
                for(int j=0;j<5;j++)
                {
                    var off=new Vector3((j-2)*.48f,1.02f,.72f);
                    art.Box(j%2==0?32:31,gate+off,new(.091f,2.06f,.095f),Quaternion.identity);
                }
                art.Box(30,gate+new Vector3(0,2.07f,.72f),new(2.28f,.15f,.17f),Quaternion.identity);
                site.tokenA = BuildMeridianToken(id,stageOneActions[id],25,false);
                var refugee = new GameObject("Captured courier / Briar Toll");
                refugee.transform.SetParent(solvathRoot.transform,false);
                site.courier=refugee.transform; site.courier.position=gate+new Vector3(0,.02f,.46f);
                BuildMeridianFigure(site.courier, id, false, out _, out _);
                site.courier.rotation=Quaternion.Euler(0,175,0);
            }
            else if (id == 1)
            {
                Shelter(2.7f,5.1f,19,17);
                site.tokenA = BuildMeridianToken(id,stageOneActions[id],26,true);
                site.tokenB = BuildMeridianToken(id,secondBell,26,true);
            }
            else
            {
                Shelter(5.65f,5.3f,43,40);
                art.Box(74,P(5.66f,4.96f,.80f),new(.42f,.052f,.54f),Quaternion.Euler(0,-13,0));
                art.Box(32,P(-5.2f,-5.4f,.72f),new(2.35f,.14f,1.24f),Quaternion.identity);
                site.tokenA = BuildMeridianToken(id,stageOneActions[id],73,false);
            }
            SolRender("Outpost / " + outpostNames[id] + " architectural pieces", art);
        }

        Transform BuildMeridianToken(int id, Vector2 where, int shade, bool bell)
        {
            var frame = new SolvathMesh();var token = new SolvathMesh();
            var p = MeridianPoint(id, where);
            if(bell)
            {
                foreach(float side in new[]{-.74f,.74f})
                    frame.Box(60,p+new Vector3(side,1.30f,0),new(.37f,2.62f,.37f),Quaternion.identity);
                frame.Box(63,p+Vector3.up*2.67f,new(1.93f,.38f,.54f),Quaternion.identity);
                frame.Box(32,p+Vector3.up*2.35f,new(.12f,.34f,.14f),Quaternion.identity);
                token.Tube(shade,28,p+Vector3.up*2.11f,p+Vector3.up*1.58f,.20f,.41f,9);
                token.Box(49,p+Vector3.up*.86f,new(.043f,1.29f,.047f),Quaternion.identity);
                SolRender("Outpost / bell frame",frame);
            }
            else
            {
                token.Box(id==0?26:65,p+Vector3.up*(id==0?.83f:.84f),new(.36f,.23f,.29f),Quaternion.Euler(0,22,0));
                token.Box(shade,p+Vector3.up*(id==0?.97f:.96f),new(.27f,.085f,.25f),Quaternion.Euler(0,22,0));
            }
            return SolRender("Outpost / " + (bell?"visible alarm bell":"objective marker"), token);
        }

        // Original light bandit silhouettes; existing adversary posing drives the armed arm
        // and shoulder cloth, so combat still uses the familiar physical wind-up and parry.
        void BuildMeridianFigure(Transform rig, int site, bool hostile, out Transform arm, out Transform mantle)
        {
            Color coal=new(.09f,.118f,.146f), hide=new(.212f,.151f,.136f), steel=new(.23f,.274f,.29f);
            Color scarf = !hostile ? new(.259f,.377f,.54f) : site==0 ? new(.49f,.187f,.135f) :
                site==1 ? new(.261f,.425f,.33f) : new(.327f,.24f,.48f);
            ActorPiece(rig,PrimitiveType.Capsule,new(0,1.02f,0),new(.45f,.34f,.31f),hide);
            ActorPiece(rig,PrimitiveType.Capsule,new(0,1.51f,0),new(.30f,.205f,.29f),coal);
            ActorPiece(rig,PrimitiveType.Cube,new(0,1.52f,.134f),new(.19f,.077f,.061f),new Color(.49f,.367f,.251f));
            ActorPiece(rig,PrimitiveType.Cube,new(0,1.36f,.084f),new(.27f,.145f,.192f),scarf);
            ActorPiece(rig,PrimitiveType.Cube,new(0,.82f,.045f),new(.45f,.115f,.34f),coal);
            ActorPiece(rig,PrimitiveType.Cube,new(.077f,.81f,.225f),new(.101f,.088f,.04f),steel);
            foreach(float side in new[]{-1f,1f})
            {
                ActorPiece(rig,PrimitiveType.Capsule,new(side*.117f,.54f,.012f),new(.164f,.25f,.17f),hide);
                ActorPiece(rig,PrimitiveType.Capsule,new(side*.125f,.233f,.009f),new(.148f,.20f,.135f),coal);
                ActorPiece(rig,PrimitiveType.Cube,new(side*.13f,.095f,.063f),new(.171f,.137f,.285f),coal);
            }
            arm=new GameObject("Bandit shoulder pivot").transform;arm.SetParent(rig,false);arm.localPosition=new(.283f,1.20f,.017f);
            ActorPiece(arm,PrimitiveType.Capsule,new(.009f,-.21f,.043f),new(.134f,.22f,.137f),coal);
            ActorPiece(arm,PrimitiveType.Cube,new(-.001f,-.061f,.051f),new(.183f,.11f,.23f),steel);
            if(hostile)
            {
                ActorPiece(arm,PrimitiveType.Cube,new(.052f,-.337f,.251f),new(.094f,.101f,.65f),steel);
                ActorPiece(arm,PrimitiveType.Cube,new(.057f,-.336f,.027f),new(.149f,.119f,.115f),hide);
            }
            ActorPiece(rig,PrimitiveType.Capsule,new(-.249f,1.013f,-.021f),new(.133f,.21f,.142f),coal);
            mantle=new GameObject("Outpost scarf tail").transform;mantle.SetParent(rig,false);mantle.localPosition=new(-.122f,1.31f,-.121f);
            var cloth=ActorPiece(mantle,PrimitiveType.Cube,new(-.01f,-.28f,-.058f),new(.239f,.61f,.043f),scarf);
            cloth.localRotation=Quaternion.Euler(18,0,-17);
        }

        void EnsureMeridianGuard(int id, int j)
        {
            int index=id*outpostGuardsPerSite+j;
            if(meridianGuards[index]!=null||EncounterFateCleared(FateFirstGuard+index))return;
            var holder=new GameObject(outpostNames[id]+(j==0?" / lookout":" / runner")).transform;
            holder.SetParent(solvathRoot.transform,false);
            holder.position=MeridianPoint(id, MeridianGuardPatrol(id,j,0), .05f);
            holder.rotation=Quaternion.Euler(0,j==0?190:54,0);
            var rig=new GameObject("Bandit cutout rig").transform;rig.SetParent(holder,false);
            BuildMeridianFigure(rig,id,true,out var arm,out var cloth);
            float health=36+id*4+j*3;
            meridianGuards[index]=new Adversary{root=holder,rig=rig,type=MeridianBandit,arm=arm,forelimb=cloth,
                health=health,max=health,recover=.26f+j*.38f};
        }
        static Vector2 MeridianGuardPatrol(int id, int j, int leg) => (j,leg) switch
        {
            (0,0)=>new(1.2f,-4.2f), (0,1)=>new(2.2f,-1.1f),
            (0,2)=>new(-1.1f,.7f), (0,_)=>new(-1.9f,-3.6f),
            (1,0)=>id==2?new(5,1.2f):new(3.15f,4.9f),
            (1,1)=>new(1.7f,3.6f), (1,2)=>new(-1.3f,4.4f), _=>new(.3f,5.75f)
        };

        void ResetMeridianOutposts()
        {
            for(int i=0;i<meridianGuards.Length;i++)
            {
                if(meridianGuards[i]?.root)
                {
                    meridianGuards[i].root.gameObject.SetActive(false);
                    Destroy(meridianGuards[i].root.gameObject);
                }
                meridianGuards[i]=null;
            }
            for(int id=0;id<meridianSites.Length;id++)
            {
                var site=meridianSites[id];
                if(site==null)continue;
                site.steps=0;site.completed=site.seen=site.quiet=site.released=false;
                Array.Clear(site.alerted,0,site.alerted.Length);
                Array.Clear(site.patrol,0,site.patrol.Length);
                if(site.courier)site.courier.position=MeridianPoint(id,new(-4.9f,5.51f),.02f);
            }
        }

        void TickMeridianOutposts(float dt)
        {
            if(screen!=Screen.Play||!walker)return;
            for(int id=0;id<meridianSites.Length;id++)
            {
                var site=meridianSites[id]; if(site==null)continue;
                var local=MeridianLocal(id,walker.position);
                if(local.sqrMagnitude>42f*42f)continue;
                bool done=MeridianSettled(id,site);
                site.tokenA.gameObject.SetActive(!done&&(site.steps&1)==0);
                if(site.tokenB)site.tokenB.gameObject.SetActive(!done&&(site.steps&2)==0);
                if(site.courier)
                {
                    site.courier.gameObject.SetActive(!done||site.released);
                    if(site.released)
                    {
                        var p=MeridianPoint(id,new(-7.7f,2.65f));
                        var exit=MeridianPoint(id,new(-12.3f,2.65f));
                        var dest=site.courier.position.x>p.x+.04f?p:exit;
                        var dir=dest-site.courier.position;dir.y=0;
                        if(dir.sqrMagnitude>.055f)
                        {
                            var at=Vector3.MoveTowards(site.courier.position,dest,dt*2.5f);
                            site.courier.position=new Vector3(at.x,SolHeight(at.x,at.z)+.03f,at.z);
                            site.courier.rotation=Quaternion.LookRotation(dir);
                        }
                        else if(dest==exit){site.released=false;site.courier.gameObject.SetActive(false);}
                    }
                }
                if(done&&!site.quiet)
                {
                    for(int j=0;j<outpostGuardsPerSite;j++)
                    {
                        var guard=meridianGuards[id*outpostGuardsPerSite+j];
                        if(guard?.root)guard.root.gameObject.SetActive(false);
                    }
                    continue;
                }
                if(local.sqrMagnitude>27f*27f)continue;
                if(!site.seen&&!done&&local.sqrMagnitude<16f*16f)
                {
                    site.seen=true;
                    StoryNote(id==0?"Briar Toll. A courier is trapped in the stockade. Use the west gap or challenge the guards.":
                        id==1?"Hollowglass Bell Camp. Untie both alarms. A low side gap avoids the lookout.":
                        "Sable Ledger. Retrieve the stolen seal rubbing beneath the canopy. The north service gap is open.");
                }
                for(int j=0;j<outpostGuardsPerSite;j++)
                {
                    if(!done)EnsureMeridianGuard(id,j);
                    var guard=meridianGuards[id*outpostGuardsPerSite+j];
                    if(!TetherTargetable(guard))continue;
                    var p=guard.root.position;
                    var d=walker.position-p;float vertical=Mathf.Abs(d.y);d.y=0;
                    float distance=d.magnitude;
                    bool within=vertical<2.45f&&Mathf.Abs(local.x)<11.25f&&Mathf.Abs(local.y)<10.5f;
                    bool sees=within&&distance<10f&&(distance<2.0f||Vector3.Dot(d.normalized,guard.root.forward)>(id==1?.65f:.57f))
                        &&TetherWorldClear(p+Vector3.up*1.37f,walker.position+Vector3.up*1.12f);
                    if(sees||guard.hit>0)site.alerted[j]=true;
                    if(!within&&distance>10f){site.alerted[j]=false;guard.pending=false;}
                    if(site.alerted[j]&&within)
                    {
                        TickAdversary(guard,dt);
                        // Death can replace this whole encounter during TickAdversary.
                        if(meridianGuards[id*outpostGuardsPerSite+j]!=guard||!guard.root)continue;
                        var step=guard.root.position;
                        var q=MeridianLocal(id,step);
                        if(Mathf.Abs(q.x)>8.65f||Mathf.Abs(q.y)>7.65f)step=p;
                        guard.root.position=new Vector3(step.x,SolHeight(step.x,step.z)+.05f,step.z);
                    }
                    else
                    {
                        TickTetherStatuses(guard,dt);
                        guard.hit=Mathf.Max(0,guard.hit-dt);
                        guard.recover=Mathf.Max(.17f,guard.recover-dt);
                        var dest=MeridianPoint(id,MeridianGuardPatrol(id,j,site.patrol[j]),.05f);
                        var dir=dest-p;dir.y=0;
                        if(dir.sqrMagnitude<.2f)site.patrol[j]=(site.patrol[j]+1)%4;
                        else if(guard.tetherRootLeft<=0)
                        {
                            guard.root.rotation=Quaternion.Slerp(guard.root.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*7));
                            float rate=guard.tetherChillLeft>0?.76f:1.32f;
                            var step=Vector3.MoveTowards(p,dest,rate*dt);
                            if(TetherWorldClear(p+Vector3.up*.80f,step+dir.normalized*.28f+Vector3.up*.80f))
                                guard.root.position=new Vector3(step.x,SolHeight(step.x,step.z)+.05f,step.z);
                            else site.patrol[j]=(site.patrol[j]+1)%4;
                        }
                        float swing=Mathf.Sin(combatClock*5+id+j*.98f);
                        guard.arm.localRotation=Quaternion.Euler(swing*13,0,7);
                        guard.forelimb.localRotation=Quaternion.Euler(-3+swing*5,0,-8+swing*5);
                    }
                }
            }
        }

        bool TryMeridianOutpostContext(Vector3 p, bool pressed)
        {
            if(screen!=Screen.Play||HorseMounted)return false;
            for(int id=0;id<meridianSites.Length;id++)
            {
                var site=meridianSites[id];
                if(site==null||MeridianSettled(id,site)||MeridianLocal(id,p).sqrMagnitude>172)continue;
                int bit=Near(stageOneActions[id],1)?1:id==1&&Near(secondBell,2)?2:0;

                bool Near(Vector2 point,int flag)
                {
                    if((site.steps&flag)!=0)return false;
                    var at=MeridianPoint(id,point);
                    return Mathf.Abs(p.y-at.y)<1.6f&&FlatDistance(p,at)<2.75f&&
                        TetherWorldClear(p+Vector3.up*1.15f,at+Vector3.up*1.05f);
                }
                if(bit==0)continue;
                nearbyText=InteractHint(id==0?"Free the captured courier":id==1?"Untie the bell rope":"Take the stolen seal rubbing");
                if(!pressed)return true;
                bool watched=false;
                for(int j=0;j<outpostGuardsPerSite;j++)
                {
                    var guard=meridianGuards[id*outpostGuardsPerSite+j];
                    if(!TetherTargetable(guard))continue;
                    var from=guard.root.position+Vector3.up*1.33f;
                    if(site.alerted[j]&&FlatDistance(from,p)<5.2f&&TetherWorldClear(from,p+Vector3.up*.95f))watched=true;
                }
                if(watched){StoryNote("A guard has eyes on you. Break line of sight or win the fight.");return true;}
                site.steps|=bit;
                if(bit==1)site.tokenA.gameObject.SetActive(false);else site.tokenB.gameObject.SetActive(false);
                AeloriaMenuSound(false);
                if(id==1&&site.steps!=3){StoryNote("One warning bell silenced. The other rope is still hooked.");return true;}
                site.completed=true;
                // Stealth leaves undisturbed guards naturally on their posts; no extra reward on their eventual defeat.
                site.quiet=true;
                if(id==0)site.released=true;
                MeridianOutpostReward?.Invoke(id);
                StoryNote((id==0?"The courier slipped out through the west gap. Briar Toll resolved.":
                    id==1?"Both bells are quiet. Hollowglass Bell Camp resolved.":
                    "You recovered the seal rubbing. Its courier marks point toward the Root-Spire. Sable Ledger resolved.")+(MeridianOutpostReward!=null?" +3 guild marks.":""));
                return true;
            }
            return false;
        }
    }
}
