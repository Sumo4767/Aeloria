using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int ArcOneRootwardenType=3;
    const float RootwardenMaxHp=640;
    enum RootwardenMove { None, StoneSweep, Shackle, RootEruption, BriarCharge, CageBloom, AmberVolley, KeystoneDrop, AmberFault }
    static readonly Color WardGold=new(.95f,.66f,.24f),WardWhite=new(1f,.88f,.57f);
    static readonly Color WardPurple=new(.51f,.34f,.81f),WardBlue=new(.59f,.77f,.86f);
    static readonly Vector3 WardBox=new(32,1,42);
    const int WardRoots=6;
    readonly LineRenderer[] wardStakes=new LineRenderer[WardRoots];
    readonly Vector3[] wardSites=new Vector3[WardRoots];
    readonly Transform[] wardLegs=new Transform[2],wardShoulders=new Transform[2];
    Transform wardCourt,wardChest,wardJaw,wardGateCore,wardFracture;
    MaterialPropertyBlock wardBrush;
    Adversary wardBoss;
    LineRenderer wardSweep,wardChain;
    Vector3 wardCenter,wardAxis,wardFrom;
    RootwardenMove wardMove;
    float wardWind,wardWindMax,wardRecover,wardRelease,wardGait,wardShiftLeft;
    bool wardWon,wardActive,wardSecond,wardRootHit,wardRiposte;
    System.Action ArcOneRootwardenReward { get; set; }

    // The entrance is at local z=-17. Its walkway and its exit remain safe in both phases.
    static bool WardPocket(Vector3 p,Vector3 c) {
        var d=p-c;
        return Mathf.Abs(d.x)<16.8f&&d.z>-23.7f&&d.z<19.9f&&d.y>-3f&&d.y<11f;
    }
    static bool WardCombatZone(Vector3 p,Vector3 c) {
        var d=p-c;
        return Mathf.Abs(d.x)<14.8f&&d.z> -12.25f&&d.z<17.9f&&Mathf.Abs(d.y)<2.7f;
    }
    static Transform WardPivot(Transform parent,string name,Vector3 here){
        var child=new GameObject(name).transform;
        child.SetParent(parent,false);child.localPosition=here;return child;
    }
    static Quaternion WardR(float yaw,float tilt=0)=>Quaternion.Euler(0,yaw,tilt);

    void BuildArcOneRootwarden(Vector3 center){
        if(wardCourt)return;
        wardCenter=center;
        wardCourt=SolObject("Rootward Crypt / original Arc I arena").transform;
        wardCourt.position=center;
        var masonry=new SolvathMesh();
        var carved=new SolvathMesh();
        var rng=new System.Random(123697);
        float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        // Thick flagstones, concentric channels, and a deliberately uninterrupted southern walk.
        masonry.Box(40,Vector3.down*.71f+Vector3.back*2,new(32,1.35f,42),Quaternion.identity);
        for(int row=-11;row<=9;row++)
        for(int col=-8;col<=7;col++){
            float x=col*2+.98f+.19f*(row%2),z=row*2;
            bool processional=Mathf.Abs(x)<3.3f&&z<6.0f;
            var at=new Vector3(x,-.053f+R(-.012f,.02f),z+R(-.14f,.14f));
            masonry.Box(processional?42+rng.Next(3):40+rng.Next(5),at,new(R(1.80f,1.96f),.138f,R(1.7f,1.92f)),WardR(R(-2,2)));
            if(rng.NextDouble()<.33)carved.Box(45,at+new Vector3(R(-.72f,.72f),.071f,R(-.7f,.7f)),new(R(.033f,.084f),.006f,R(.38f,.72f)),WardR(R(0,360)));
        }

        // Side buttresses frame a guardian silhouette instead of filling the floor with obstacles.
        for(int side=-1;side<=1;side+=2){
            float x=side*15.65f;
            for(int z=-21;z<=17;z+=2){
                masonry.Box(30,new(x,.33f,z),new(.83f,.66f,1.98f),WardR(side*R(-3,3)));
                masonry.Box(z%4==1?31:32,new(x,.70f,z),new(.93f,.14f,1.87f),Quaternion.identity);
            }
            for(int i=0;i<4;i++){
                float z=-12.8f+i*8.7f;
                var p=new Vector3(side*(14.5f+(i%2)*.45f),0,z);
                float height=R(4.9f,8.6f);
                masonry.Box(30,p+Vector3.up*.21f,new(2.5f,.42f,1.97f),Quaternion.identity);
                masonry.Box(31,p+Vector3.up*.53f,new(1.76f,.29f,1.64f),Quaternion.identity);
                for(int lift=0;lift<Mathf.FloorToInt(height/.55f);lift++)
                    masonry.Box(lift%3==0?30:31,p+new Vector3(R(-.071f,.071f),.86f+lift*.53f,0),
                        new(R(.85f,1.22f),.54f,R(.86f,1.28f)),WardR(R(-7,7),R(-5,5)));
                carved.Tube(46,57,p+new Vector3(side*1.17f,.18f,.61f),p+new Vector3(side*.6f,height*.55f,-.35f),.28f,.18f);
                carved.Tube(46,57,p+new Vector3(side*.6f,height*.55f,-.35f),p+new Vector3(side*.39f,height*.78f,.38f),.18f,.012f);
                carved.Gem(24,26,p+new Vector3(-side*.58f,2.28f,0),new(.18f,.34f,.18f),i);
                WardWall("Crypt lamp",(p+new Vector3(-side*.53f,2.31f,0)),new Color(1,.65f,.34f),3.9f,3.7f);
            }
            SolSolid("Rootward Crypt side / low wall",center+new Vector3(x,.65f,-2),new(.67f,1.36f,42));
            // Side piers stay outside the movement/damage space.
        }
        SolSolid("Rootward Crypt flagstone collision",center+new Vector3(0,-.5f,-2),WardBox);
        SolSolid("Rootward Crypt far seal collision",center+new Vector3(0,2.2f,18.7f),new(32,5.1f,.6f));
        SolSolid("Rootward Crypt returning wall behind the exit",center+new Vector3(0,.8f,-23.2f),new(32,1.7f,.7f));
        for(int x=-16;x<16;x+=2)for(int h=0;h<10;h++){
            float off=h%2==0?0:.24f;
            if(h>7&&Mathf.Abs(x)>(12-h))continue;
            masonry.Box(h%3==0?30:31,new(x+1+off,.40f+h*.79f,17.99f+R(-.19f,.21f)),new(1.93f,.77f,1.18f),WardR(R(-4,4),R(-3,3)));
        }
        foreach(int side in new[]{-1,1}){
            for(int lift=0;lift<7;lift++){
                float t=lift/6f;var at=new Vector3(side*(2.72f-2.15f*Mathf.Pow(t,2.0f)),.68f+5.31f*t,17.28f);
                masonry.Box(lift%2==0?32:33,at,new(.91f,.88f,1.43f),WardR(0,side*-t*59));
                carved.Gem(46,57,at+new Vector3(side*.33f,R(-.2f,.26f),-.78f),new(.14f,.52f,.14f),lift);
            }
        }
        wardGateCore=WardPivot(wardCourt,"Sealed upper amber",new(0,3.4f,17.21f));
        ActorPiece(wardGateCore,PrimitiveType.Cube,Vector3.zero,new(.19f,2.25f,.10f),WardGold,true).localRotation=WardR(0,17);
        ActorPiece(wardGateCore,PrimitiveType.Cube,new(.44f,.39f,0),new(.11f,1.27f,.10f),WardWhite,true).localRotation=WardR(0,-28);
        WardWall("Amber behind the seal",new Vector3(0,4.4f,13.6f),new Color(.96f,.54f,.26f),9.9f,8.8f);
        WardWall("Pale inlet across the safe walk",new Vector3(1,7.8f,-14f),new Color(.44f,.67f,.85f),9.7f,26f);
        WardWall("Cool outer vault fill",new Vector3(-9,8.1f,0),new Color(.48f,.66f,.82f),8.9f,20f);
        WardWall("Amber against the fractured right shoulder",new Vector3(10,6.2f,5f),new Color(.84f,.52f,.35f),7.1f,18f);
        SolRender("Rootward Crypt / deep mortar and fractured archivolts",masonry).SetParent(wardCourt,false);
        SolRender("Rootward Crypt / veins and traces",carved).SetParent(wardCourt,false);
        wardSweep=WardStroke("Rootwarden / raised weapon arc",18);
        wardChain=WardStroke("Rootwarden / taut shackle",14);
        for(int i=0;i<WardRoots;i++)wardStakes[i]=WardStroke("Rootwarden / raised warning root "+i,7);
        wardCourt.gameObject.SetActive(false);
    }

    void WardWall(string name,Vector3 p,Color color,float strength,float radius){
        var source=WardPivot(wardCourt,name,p).gameObject.AddComponent<Light>();
        source.type=LightType.Point;source.range=radius;source.intensity=strength;source.color=color;source.shadows=LightShadows.None;
    }
    LineRenderer WardStroke(string name,int points){
        var line=MakeRing(wardCourt,name);
        line.useWorldSpace=true;line.loop=false;line.positionCount=points;
        line.enabled=false;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }
    void InkWard(LineRenderer stroke,Color tint){
        wardBrush??=new MaterialPropertyBlock();
        wardBrush.SetColor("_BaseColor",tint);
        stroke.SetPropertyBlock(wardBrush);
        stroke.startColor=stroke.endColor=tint;
    }
    void WardSpawn(){
        if(widow!=null&&widow.type!=ArcOneRootwardenType)return;
        var shell=WardPivot(wardCourt,"Rootwarden, the First Key",new(0,.06f,6.9f));
        shell.localRotation=Quaternion.Euler(0,180,0);
        wardBoss=new Adversary{root=shell,type=ArcOneRootwardenType,health=RootwardenMaxHp,max=RootwardenMaxHp};
        widow=wardBoss;
        // The material-form rig is bigger; wardFrom, movement, spell origins and playable reach still use the unscaled shell.
        var monument=WardPivot(shell,"Rootwarden / enlarged material form",Vector3.zero);
        monument.localScale=new Vector3(1.07f,1.17f,1f);
        BuildWardRelicRig(monument);
    }

    void ResetArcOneRootwarden(bool defeated){
        wardWon=defeated;wardActive=wardSecond=wardRiposte=false;
        wardMove=RootwardenMove.None;wardWind=wardRelease=wardGait=wardShiftLeft=0f;wardRecover=1.16f;wardLastMove=RootwardenMove.None;wardReleaseSpan=.33f;
        ClearWardStrokes();
        if(widow==wardBoss)widow=null;
        if(wardBoss?.root){
            wardBoss.root.gameObject.SetActive(false);
            Destroy(wardBoss.root.gameObject);
        }
        wardBoss=null;
    }
    void ClearWardStrokes(){
        ClearExtraWard();ClearWardFractureStrokes();
        if(wardSweep)wardSweep.enabled=false;
        if(wardChain)wardChain.enabled=false;
        foreach(var line in wardStakes)if(line)line.enabled=false;
    }
    bool TryHitArcOneRootwarden(Adversary foe,AeloriaEcho.Magic magic,float strength){
        if(foe==null||foe.type!=ArcOneRootwardenType)return false;
        // Swallow stale hits from a previously destroyed proxy, allies, or weapons at the safe lip.
        if(foe!=wardBoss||screen!=Screen.Play||wardWon||!wardActive||!WardCombatZone(walker.position,wardCenter)||!foe.root)return true;
        float factor=wardMove==RootwardenMove.Shackle&&wardWind>0&&magic==AeloriaEcho.Magic.Unmarked?.80f:1f;
        float threshold=foe.max*WardFractureThreshold;
        float floor=!wardSecond||wardShiftLeft>0f?threshold:0f;
        foe.health=Mathf.Max(Mathf.Min(foe.health,floor),foe.health-Mathf.Max(0,strength)*factor);foe.hit=.22f;
        if(foe.health<=0){
            if(wardMove==RootwardenMove.KeystoneDrop&&foe.root)
                foe.root.position=new Vector3(foe.root.position.x,wardFrom.y,foe.root.position.z);
            wardWon=true;wardActive=false;wardMove=RootwardenMove.None;
            foe.down=true;foe.pending=false;
            ClearWardStrokes();
            if(widow==foe)widow=null;
            PoseWardRuin();
            if(wardFracture)wardFracture.gameObject.SetActive(false);
            if(wardGateCore)wardGateCore.gameObject.SetActive(false);
            AeloriaCoreSound(true);
            StoryNote("The amber goes dark. On the wall: Keep the lock. Do not answer what is below.");
            QueueEncounterFate(FateRootwarden);
            ArcOneRootwardenReward?.Invoke();
        }
        return true;
    }
    void TickArcOneRootwarden(float dt){
        if(!wardCourt||!walker)return;
        bool nearby=WardPocket(walker.position,wardCenter);
        if(wardCourt.gameObject.activeSelf!=nearby)wardCourt.gameObject.SetActive(nearby);
        if(!nearby){
            if(wardBoss!=null||wardActive)ResetArcOneRootwarden(wardWon);
            return;
        }
        if(wardGateCore)wardGateCore.gameObject.SetActive(!wardWon);
        if(wardWon||screen!=Screen.Play)return;
        if(wardBoss==null||!wardBoss.root){
            ResetArcOneRootwarden(false);
            WardSpawn();
        }
        if(wardBoss==null)return;
        var foe=wardBoss;
        bool entered=WardCombatZone(walker.position,wardCenter);
        if(!entered&&wardActive){
            // Crossing back over the lit approach restarts the encounter. No ranged chip from safety.
            ResetArcOneRootwarden(false);WardSpawn();return;
        }
        if(!entered)return;
        if(!wardActive){
            wardActive=true;wardRecover=1.05f;
            StoryNote("Rootwarden, the First Key. The chamber was built to keep something in.");
        }
        if(!wardSecond&&foe.health<=foe.max*WardFractureThreshold){
            wardSecond=true;AbortWardMove(foe);
            if(wardFracture)wardFracture.gameObject.SetActive(true);
            wardShiftLeft=.86f;wardRecover=1.24f;
            BossBurst(foe.root.position+Vector3.up*2.04f,0,BossInk.Root,.79f,26,foe.root.forward);
            AeloriaCoreSound(true);
            StoryNote("The Rootwarden fractures. Phase II: watch the landing mark and follow the gap between the seams.");
        }
        foe.hit=Mathf.Max(0,foe.hit-dt);
        wardRelease=Mathf.Max(0,wardRelease-dt);
        wardRecover=Mathf.Max(0,wardRecover-dt);
        if(wardShiftLeft>0){
            wardShiftLeft=Mathf.Max(0,wardShiftLeft-dt);
            PoseWard(foe,0,0);
            return;
        }
        if(foe.guardStagger>0){
            foe.guardStagger=Mathf.Max(0,foe.guardStagger-dt);
            if(!wardRiposte){
                wardRiposte=true;
                AbortWardMove(foe);
            }
            PoseWard(foe,0,0);
            return;
        }
        wardRiposte=false;TickTetherStatuses(foe,dt);
        var toward=walker.position-foe.root.position;toward.y=0;
        float dist=toward.magnitude;
        var forward=dist>.01f?toward/dist:foe.root.forward;
        if(wardWind>0){
            wardWind=Mathf.Max(0,wardWind-dt);
            float amount=1-wardWind/wardWindMax;
            PaintWardWarning(amount,false);
            if(wardWind<=0)ReleaseWard(foe);
            if(wardBoss==foe&&foe.root)PoseWard(foe,0,amount);
            return;
        }
        if(wardRelease>0){
            float elapsed=wardReleaseSpan-wardRelease;
            if(!TickWardFractureMove(foe,elapsed)&&!TickExtraWard(foe,elapsed,dt)){
                PaintWardWarning(elapsed/wardReleaseSpan,true);
                if(wardMove==RootwardenMove.RootEruption)TryWardRootHit(foe,elapsed/wardReleaseSpan);
            }
            if(wardBoss==foe&&foe.root)PoseWard(foe,0,1);
            return;
        }
        ClearWardStrokes();wardMove=RootwardenMove.None;
        if(dist>.04f)foe.root.rotation=Quaternion.Slerp(foe.root.rotation,Quaternion.LookRotation(forward),1-Mathf.Exp(-dt*4.85f));
        bool clear=WardLine(foe.root.position,walker.position);
        if(wardRecover<=0&&clear){
            float runway=dist>=3.6f&&dist<=10.05f?WardRunway(foe.root.position,forward):0;
            var next=ChooseWardMove(dist,wardSecond,wardLastMove,(float)wardTactics.NextDouble(),runway);
            if(next!=RootwardenMove.None){StartWard(foe,next,forward);return;}
        }
        float gait=0;
        if(wardRecover<.45f&&foe.tetherRootLeft<=0){
            float stride=(wardSecond?2.95f:2.40f)*(foe.tetherChillLeft>0?.56f:1f);
            // If no alternate attack is legal, reposition rather than looping one attack.
            Vector3 travel=dist>.95f&&dist<2.6f&&wardRecover<=0?-forward:dist>2.65f?forward:Vector3.zero;
            if(dist<=.95f&&wardRecover<=0&&wardLastMove==RootwardenMove.StoneSweep)travel=-forward;
            var q=ClampWardFoot(foe.root.position+travel*stride*dt);
            if(travel.sqrMagnitude>.05f&&FlatDistance(q,foe.root.position)<.004f&&dist<2.6f)
                q=ClampWardFoot(foe.root.position+foe.root.right*stride*dt);
            gait=FlatDistance(q,foe.root.position)>.002f?1:0;
            foe.root.position=q;wardGait+=gait*dt*(wardSecond?6.2f:5.1f);
        }
        PoseWard(foe,gait,0);
    }
    static bool WardLine(Vector3 from,Vector3 to)=>!Physics.Linecast(from+Vector3.up*.86f,to+Vector3.up*.78f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);

    void StartWard(Adversary foe,RootwardenMove move,Vector3 heading){
        wardLastMove=move;
        wardFrom=foe.root.position;wardAxis=heading;
        foe.root.rotation=Quaternion.LookRotation(heading,Vector3.up);
        foe.pending=true;
        wardMove=move;wardRootHit=false;wardRelease=0f;wardReleaseSpan=.33f;
        if(StartWardFractureMove(move,heading)||StartExtraWard(move,heading))return;
        wardWind=wardWindMax=move==RootwardenMove.RootEruption?1.23f:move==RootwardenMove.Shackle?1.02f:wardSecond?.71f:.94f;
        if(move==RootwardenMove.RootEruption){
            Vector3 aim=walker.position;
            var side=Vector3.Cross(Vector3.up,heading);
            for(int i=0;i<WardRoots;i++){
                // Checkerboard spacing makes obvious gaps and never covers the entire arena width.
                var p=aim+side*((i%3-1)*2.58f)+heading*((i/3)*2.84f-.35f+(i%3==1?.59f:0));
                p.x=Mathf.Clamp(p.x,wardCenter.x-12.6f,wardCenter.x+12.6f);
                p.z=Mathf.Clamp(p.z,wardCenter.z-10.85f,wardCenter.z+15.5f);
                p.y=wardCenter.y+.044f;
                wardSites[i]=p;
            }
            AeloriaCastSound(2);
        }else PlayDefenseSound(move==RootwardenMove.StoneSweep?0:1,wardFrom+Vector3.up*1.5f);
        PaintWardWarning(0,false);
    }
    void AbortWardMove(Adversary foe){
        if(wardMove==RootwardenMove.KeystoneDrop&&foe.root)
            foe.root.position=new Vector3(foe.root.position.x,wardFrom.y,foe.root.position.z);
        foe.pending=false;wardWind=wardRelease=0;wardRecover=Mathf.Max(wardRecover,.67f);wardMove=RootwardenMove.None;
        ClearWardStrokes();
    }
    static bool WardArc(Vector3 at,Vector3 axis,Vector3 target,float reach,float cone){
        var q=target-at;if(Mathf.Abs(q.y)>1.5f)return false;
        q.y=0;
        return q.magnitude<=reach&&(q.sqrMagnitude<.05f||Vector3.Dot(axis,q.normalized)>=cone);
    }
    static bool WardLane(Vector3 at,Vector3 axis,Vector3 target){
        var q=target-at;if(Mathf.Abs(q.y)>1.25f)return false;
        q.y=0;float along=Vector3.Dot(q,axis);
        return along>.25f&&along<8.85f&&(q-axis*along).sqrMagnitude<.91f*.91f;
    }
    void ReleaseWard(Adversary foe){
        foe.pending=false;
        PaintRootwardenImpact();
        if(ReleaseWardFractureMove()||ReleaseExtraWard())return;
        wardRelease=wardReleaseSpan=.33f;
        wardRecover=wardMove==RootwardenMove.RootEruption?1.46f:1.2f;
        if(wardMove==RootwardenMove.RootEruption){AeloriaCastSound(0);return;}
        if(wardMove==RootwardenMove.StoneSweep){
            PlayDefenseSound(3,wardFrom+Vector3.up*1.44f);
            if(WardArc(wardFrom,wardAxis,walker.position,4.75f,.29f)&&WardLine(wardFrom,walker.position))
                HurtWalker(foe,wardSecond?24f:20f);
        }else if(wardMove==RootwardenMove.Shackle){
            PlayDefenseSound(1,wardFrom+Vector3.up*1.30f);
            if(WardLane(wardFrom,wardAxis,walker.position)&&WardLine(wardFrom,walker.position)){
                float before=hp;
                int blocks=landedBlocks;
                HurtWalker(foe,15f);
                if(wardBoss==foe&&foe.root&&hp<before&&landedBlocks==blocks&&body.enabled){
                    // A missed guard briefly draws you toward the warden; remains collision-aware.
                    Vector3 draw=wardFrom-walker.position;draw.y=0;
                    body.Move(draw.normalized*Mathf.Min(1.26f,Mathf.Max(0,draw.magnitude-2.6f)));
                }
            }
        }
        if(wardBoss==foe&&foe.root&&foe.guardStagger>0){
            wardRiposte=true;AbortWardMove(foe);
        }
    }
    void TryWardRootHit(Adversary foe,float phase){
        if(wardRootHit||phase<.23f||phase>.78f)return;
        for(int i=0;i<WardRoots;i++){
            var offset=walker.position-wardSites[i];
            if(Mathf.Abs(offset.y)>1.2f||offset.x*offset.x+offset.z*offset.z>1.0f)continue;
            if(!WardLine(wardSites[i],walker.position))continue;
            wardRootHit=true;ApplyWalkerHarm(foe,19f,false);break;
        }
    }

    void PaintWardWarning(float amount,bool release){
        if(wardMove==RootwardenMove.None||PaintWardFractureMove(amount,release)||PaintExtraWard(amount,release))return;
        float t=Mathf.Clamp01(amount);
        Vector3 side=Vector3.Cross(Vector3.up,wardAxis);
        if(wardMove==RootwardenMove.StoneSweep){
            var arc=wardSweep;arc.enabled=true;
            for(int i=0;i<arc.positionCount;i++){
                float u=i/(arc.positionCount-1f);
                float angle=Mathf.Lerp(-1.273f,1.273f,u);
                var reach=wardAxis*Mathf.Cos(angle)+side*Mathf.Sin(angle);
                // Higher toward the shoulder and broken at each edge like the weapon itself,
                // rather than a floor sector or a complete ring.
                var lift=1.36f+.52f*Mathf.Sin(u*Mathf.PI)-.32f*u;
                var reachScale=Mathf.Lerp(.72f,1,Mathf.Sin(u*Mathf.PI)*.82f+.18f);
                arc.SetPosition(i,wardFrom+reach*reachScale*(release?Mathf.Lerp(4.11f,4.75f,t):4.6f)+Vector3.up*lift);
            }
            arc.startWidth=release?Mathf.Lerp(.17f,0,t):Mathf.Lerp(.023f,.092f,t);arc.endWidth=arc.startWidth*.39f;
            InkWard(arc,Color.Lerp(WardGold,WardWhite,release?1-t:t*.6f));
        }else if(wardMove==RootwardenMove.Shackle){
            var line=wardChain;line.enabled=true;
            for(int i=0;i<line.positionCount;i++){
                float u=i/(line.positionCount-1f);
                float lift=release?1.05f:Mathf.Lerp(1.72f,.40f,u);
                line.SetPosition(i,wardFrom+wardAxis*(.7f+u*(release?8.1f:7.9f))+Vector3.up*lift+side*(i%2==0?.095f:-.095f)*Mathf.Sin(u*Mathf.PI));
            }
            line.startWidth=release?.14f*(1-t):Mathf.Lerp(.019f,.076f,t);line.endWidth=line.startWidth*.70f;
            InkWard(line,Color.Lerp(WardBlue,WardWhite,release?1-t:t*.39f));
        }else{
            for(int i=0;i<WardRoots;i++){
                var line=wardStakes[i];line.enabled=true;
                var p=wardSites[i];
                float height=release?Mathf.Sin(t*Mathf.PI)*2.02f:Mathf.Lerp(.22f,.88f,t);
                for(int j=0;j<line.positionCount;j++){
                    float u=j/(line.positionCount-1f);
                    float shift=(j%2==0?.125f:-.113f)*(1-u);
                    line.SetPosition(j,p+Vector3.up*(height*u)+side*(shift+.48f*(u*(1-u)))*((i%2)*2-1)+wardAxis*.25f*u);
                }
                line.startWidth=release?.19f*(1-t):Mathf.Lerp(.029f,.105f,t);
                line.endWidth=line.startWidth*.21f;
                InkWard(line,Color.Lerp(WardPurple,WardWhite,release?1-t:t*.45f));
            }
        }
    }
    void DrawArcOneRootwardenHud(){
        if(!wardActive||wardWon||wardBoss==null||screen!=Screen.Play||Event.current.type!=EventType.Repaint)return;
        float w=422,x=(aelW-w)*.5f;
        AelHudPlate(x,22,w,63,aelHudEdge);
        AelLabel(x+15,24,w-30,23,wardSecond?"ROOTWARDEN  /  FRACTURED KEY":"ROOTWARDEN  /  THE FIRST KEY",16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+15,49,w-30,7,wardBoss.health/wardBoss.max,wardSecond?WardPurple:WardGold,true);
        string tell=wardShiftLeft>0?"PHASE II  /  THE KEYSTONE BREAKS":
            wardMove==RootwardenMove.KeystoneDrop?"KEYSTONE DROP  /  CLEAR THE LANDING":
            wardMove==RootwardenMove.AmberFault?"AMBER FAULT  /  FIND THE GAP":
            wardBoss.guardStagger>0?"OFF BALANCE  /  STRIKE":
            wardMove==RootwardenMove.BriarCharge?"BRIAR CHARGE  /  STEP ASIDE OR PARRY":
            wardMove==RootwardenMove.CageBloom?"CAGE BLOOM  /  MOVE BETWEEN THE ROOTS":
            wardMove==RootwardenMove.AmberVolley?"AMBER VOLLEY  /  KEEP MOVING ACROSS THE SHOTS":
            wardMove==RootwardenMove.RootEruption?"RAISED ROOTS  /  MOVE BETWEEN THE LIGHTS":
            wardMove==RootwardenMove.Shackle?"SHACKLE  /  SIDESTEP OR PARRY":
            wardMove==RootwardenMove.StoneSweep?"STONE SWEEP  /  DASH BACK OR PARRY":
            wardSecond?"THE AMBER HAS CRACKED":"KEEPER OF THE ROOT-SPIRE";
        AelLabel(x+7,58,w-14,20,tell,10,WardWhite,true,TextAnchor.MiddleCenter);
    }
 }
}
