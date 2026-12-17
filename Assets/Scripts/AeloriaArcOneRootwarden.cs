using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int ArcOneRootwardenType=3;
    const float RootwardenMaxHp=468;
    enum RootwardenMove { None, StoneSweep, Shackle, RootEruption, BriarCharge, CageBloom, AmberVolley }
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
    float wardWind,wardWindMax,wardRecover,wardRelease,wardGait;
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
    void WardAttach(Transform anchor,SolvathMesh pieces,string name)=>SolRender(name,pieces).SetParent(anchor,false);
    void WardSpawn(){
        if(widow!=null&&widow.type!=ArcOneRootwardenType)return;
        var shell=WardPivot(wardCourt,"Rootwarden, the First Key",new(0,.06f,6.9f));
        shell.localRotation=Quaternion.Euler(0,180,0);
        wardBoss=new Adversary{root=shell,type=ArcOneRootwardenType,health=RootwardenMaxHp,max=RootwardenMaxHp};
        widow=wardBoss;
        wardChest=WardPivot(shell,"Rootwarden / articulated mantle",new(0,2.0f,0));
        wardBoss.rig=wardChest;
        var bodyStone=new SolvathMesh();
        bodyStone.Tube(30,31,new(0,-.73f,0),new(.2f,.96f,0),.63f,.84f,7);
        bodyStone.Box(41,new(.04f,.15f,.31f),new(1.76f,.72f,.52f),WardR(9,-8));
        bodyStone.Gem(30,33,new(-.37f,.48f,.55f),new(.74f,.54f,.31f),.3f);
        bodyStone.Gem(31,32,new(.38f,.76f,.54f),new(.51f,.67f,.21f),-.1f);
        bodyStone.Gem(32,33,new(-.34f,-.22f,.58f),new(.55f,.31f,.22f),.3f);
        bodyStone.Gem(31,33,new(.49f,-.14f,.61f),new(.42f,.49f,.21f),.11f);
        bodyStone.Tube(46,57,new(-.87f,.90f,.17f),new(-.42f,.39f,.82f),.22f,.20f);
        bodyStone.Tube(47,57,new(-.42f,.39f,.82f),new(.31f,-.34f,.82f),.20f,.12f);
        bodyStone.Tube(46,57,new(.31f,-.34f,.82f),new(.53f,-.98f,.17f),.12f,.028f);
        bodyStone.Tube(47,33,new(.81f,.94f,-.42f),new(.98f,1.87f,-.48f),.42f,.23f);
        bodyStone.Tube(47,43,new(.98f,1.87f,-.48f),new(1.04f,2.39f,-.36f),.23f,.014f);
        bodyStone.Tube(31,33,new(-.77f,1.1f,-.5f),new(-.79f,2.05f,-.48f),.23f,.036f);
        WardAttach(wardChest,bodyStone,"Rootwarden / cracked armor and crossing roots");
        var exposed=ActorPiece(wardChest,PrimitiveType.Cube,new(.014f,.16f,.748f),new(.10f,.85f,.081f),WardGold,true);
        exposed.localRotation=WardR(8,34);
        ActorPiece(wardChest,PrimitiveType.Cube,new(.15f,.16f,.76f),new(.061f,.50f,.072f),WardWhite,true).localRotation=WardR(0,-48);
        wardFracture=WardPivot(wardChest,"Rootwarden / cracked amber erupts",new(0,.12f,.89f));
        foreach(int side in new[]{-1,1}){
            for(int i=0;i<3;i++){
                var vein=MakeRing(wardFracture,i<2?"Opened lattice / ascending root":"Opened lattice / descending root");
                vein.useWorldSpace=false;vein.loop=false;vein.positionCount=5;
                vein.startWidth=.063f-i*.009f;vein.endWidth=.012f;
                float bend=i==2?-.66f:.30f+i*.39f;
                vein.SetPosition(0,new Vector3(0,0,0));
                vein.SetPosition(1,new Vector3(side*.14f,bend*.23f,.043f));
                vein.SetPosition(2,new Vector3(side*.34f,bend*.48f,-.024f));
                vein.SetPosition(3,new Vector3(side*.54f,bend*.70f,.019f));
                vein.SetPosition(4,new Vector3(side*.79f,bend,-.17f));
                InkWard(vein,Color.Lerp(WardPurple,WardWhite,i*.16f));
            }
        }
        var flare=ActorPiece(wardFracture,PrimitiveType.Cube,Vector3.zero,new(.31f,.54f,.14f),new Color(.79f,.59f,1f),true);
        flare.localRotation=WardR(11,45);
        wardFracture.gameObject.SetActive(false);
        wardJaw=WardPivot(wardChest,"Rootwarden / vaulted head",new(0,1.13f,.04f));
        var head=new SolvathMesh();
        head.Gem(30,32,new(-.08f,.32f,.02f),new(.57f,.53f,.44f),.36f);
        head.Box(40,new(-.01f,.26f,.30f),new(.7f,.39f,.46f),WardR(0,-9));
        head.Gem(31,33,new(.27f,.49f,.25f),new(.37f,.32f,.21f),.2f);
        head.Gem(30,32,new(-.31f,.54f,.23f),new(.36f,.35f,.19f),.13f);
        head.Tube(31,32,new(.52f,.52f,-.11f),new(.93f,1.23f,-.19f),.15f,.019f);
        head.Tube(46,54,new(-.44f,.54f,-.08f),new(-.86f,1.01f,-.14f),.15f,.052f);
        head.Tube(46,55,new(-.86f,1.01f,-.14f),new(-.9f,1.28f,.00f),.052f,.012f);
        WardAttach(wardJaw,head,"Rootwarden / split arch face");
        foreach(int side in new[]{-1,1}){
            ActorPiece(wardJaw,PrimitiveType.Cube,new(side*.23f,.42f,.516f),new(.25f,.101f,.037f),WardGold,true).localRotation=WardR(0,side*-17);
            ActorPiece(wardJaw,PrimitiveType.Cube,new(side*.20f,.425f,.542f),new(.09f,.060f,.018f),WardWhite,true);
        }
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            wardLegs[i]=WardPivot(shell,"Rootwarden / lower stone leg "+i,new(side*.50f,1.62f,-.11f));
            var leg=new SolvathMesh();
            leg.Gem(30,32,new(side*.04f,-.38f,.01f),new(.43f,.76f,.34f),.56f*i);
            leg.Tube(46,57,new(-side*.19f,-.19f,-.16f),new(side*.08f,-1.36f,.28f),.175f,.077f);
            leg.Box(40,new(side*.13f,-1.42f,.24f),new(.76f,.30f,.94f),WardR(side*12));
            leg.Gem(30,33,new(side*.03f,-1.11f,.23f),new(.41f,.51f,.32f),i);
            WardAttach(wardLegs[i],leg,"Rootwarden / masonry greave "+i);
            wardShoulders[i]=WardPivot(wardChest,"Rootwarden / shoulder pivot "+i,new(side*.89f,.82f,.04f));
            var arm=new SolvathMesh();
            arm.Gem(30,33,new(side*.32f,.03f,-.07f),new(.68f,.56f,.56f),i+.46f);
            arm.Tube(46,57,new(side*.41f,-.21f,-.19f),new(side*.58f,-1.05f,.11f),.34f,.31f);
            arm.Gem(30,32,new(side*.53f,-1.00f,.17f),new(.47f,.62f,.48f),i+.31f);
            arm.Tube(47,54,new(side*.35f,-.71f,.35f),new(side*.77f,-1.70f,.41f),.22f,.15f);
            arm.Gem(30,33,new(side*.62f,-1.52f,.23f),new(.53f,.46f,.51f),i);
            if(i==1){
                for(int j=0;j<3;j++){
                    float h=(j-1)*.32f;
                    arm.Box(j==1?30:32,new(side*(.71f+j*.076f),-1.62f+h,.38f),new(.53f,.23f,1.07f),WardR(j*8-4,j*9-8));
                }
            }else{
                for(int j=0;j<3;j++){
                    float x=side*(.31f+j*.20f);
                    arm.Tube(46,54,new(x,-1.54f,.43f),new(x+side*.12f,-1.91f,.67f),.13f,.031f);
                }
            }
            WardAttach(wardShoulders[i],arm,"Rootwarden / shattered gauntlet "+i);
        }
    }

    void ResetArcOneRootwarden(bool defeated){
        wardWon=defeated;wardActive=wardSecond=wardRiposte=false;
        wardMove=RootwardenMove.None;wardWind=wardRelease=wardGait=0f;wardRecover=1.16f;wardLastMove=RootwardenMove.None;wardReleaseSpan=.33f;
        ClearWardStrokes();
        if(widow==wardBoss)widow=null;
        if(wardBoss?.root){
            wardBoss.root.gameObject.SetActive(false);
            Destroy(wardBoss.root.gameObject);
        }
        wardBoss=null;
    }
    void ClearWardStrokes(){
        ClearExtraWard();
        if(wardSweep)wardSweep.enabled=false;
        if(wardChain)wardChain.enabled=false;
        foreach(var line in wardStakes)if(line)line.enabled=false;
    }
    bool TryHitArcOneRootwarden(Adversary foe,AeloriaEcho.Magic magic,float strength){
        if(foe==null||foe.type!=ArcOneRootwardenType)return false;
        // Swallow stale hits from a previously destroyed proxy, allies, or weapons at the safe lip.
        if(foe!=wardBoss||screen!=Screen.Play||wardWon||!wardActive||!WardCombatZone(walker.position,wardCenter)||!foe.root)return true;
        float factor=wardMove==RootwardenMove.Shackle&&wardWind>0&&magic==AeloriaEcho.Magic.Unmarked?.80f:1f;
        foe.health=Mathf.Max(0,foe.health-Mathf.Max(0,strength)*factor);foe.hit=.22f;
        if(foe.health<=0){
            wardWon=true;wardActive=false;wardMove=RootwardenMove.None;
            foe.down=true;foe.pending=false;
            ClearWardStrokes();
            if(widow==foe)widow=null;
            wardChest.localRotation=Quaternion.Euler(36,0,-8);
            if(wardFracture)wardFracture.gameObject.SetActive(false);
            if(wardGateCore)wardGateCore.gameObject.SetActive(false);
            AeloriaCoreSound(true);
            StoryNote("The amber goes dark. On the wall: Keep the lock. Do not answer what is below.");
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
        if(!wardSecond&&foe.health<=foe.max*.50f){
            wardSecond=true;AbortWardMove(foe);
            if(wardFracture)wardFracture.gameObject.SetActive(true);
            wardRecover=.93f;
            AeloriaCoreSound(true);
            StoryNote("Amber splits the keystone. Watch the roots rise and move into the gaps.");
        }
        foe.hit=Mathf.Max(0,foe.hit-dt);
        wardRelease=Mathf.Max(0,wardRelease-dt);
        wardRecover=Mathf.Max(0,wardRecover-dt);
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
            if(!TickExtraWard(foe,elapsed,dt)){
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
        if(StartExtraWard(move,heading))return;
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
        if(ReleaseExtraWard())return;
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
        if(wardMove==RootwardenMove.None||PaintExtraWard(amount,release))return;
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
    void PoseWard(Adversary foe,float gait,float amount){
        if(!wardChest||!wardJaw)return;
        float ease=Mathf.SmoothStep(0,1,amount),arc=Mathf.Sin(wardGait);
        float stagger=Mathf.Clamp01(foe.guardStagger/.6f);
        float panic=wardSecond?Mathf.Sin(combatClock*3.8f)*3.1f:0;
        wardChest.localPosition=new(0,2.0f+gait*Mathf.Abs(arc)*.105f,0);
        wardChest.localRotation=Quaternion.Euler(-stagger*22+gait*4+panic,
            wardMove==RootwardenMove.StoneSweep?(wardWind>0?44*ease:-32*wardRelease/.33f):gait*arc*9,stagger*10+foe.hit*14);
        wardJaw.localRotation=Quaternion.Euler(wardMove==RootwardenMove.RootEruption?-23*ease:stagger*-17,0,gait*arc*4);
        if(wardSecond&&wardFracture)wardFracture.localScale=Vector3.one*(1+Mathf.Sin(combatClock*7.1f)*.07f+.17f*(wardMove==RootwardenMove.RootEruption?ease:0));
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            wardLegs[i].localRotation=Quaternion.Euler(arc*gait*side*15,side*7,side*3);
            float pitch=-arc*gait*side*15;
            float around=side*-8;
            float roll=side*12;
            if(wardMove==RootwardenMove.RootEruption){pitch=-118*ease;roll=side*Mathf.Lerp(12,34,ease);}
            else if(wardMove==RootwardenMove.StoneSweep&&i==1){pitch=wardWind>0?-65*ease:Mathf.Lerp(-86,-17,1-wardRelease/.33f);roll=39*ease;around=wardWind>0?35*ease:-52*wardRelease/.33f;}
            else if(wardMove==RootwardenMove.Shackle&&i==0){pitch=-100*ease;roll=-29*ease;}
            wardShoulders[i].localRotation=Quaternion.Euler(pitch-stagger*18,around,roll);
        }
    }

    void DrawArcOneRootwardenHud(){
        if(!wardActive||wardWon||wardBoss==null||screen!=Screen.Play||Event.current.type!=EventType.Repaint)return;
        float w=422,x=(aelW-w)*.5f;
        AelHudPlate(x,22,w,63,aelHudEdge);
        AelLabel(x+15,24,w-30,23,"ROOTWARDEN  /  THE FIRST KEY",16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+15,49,w-30,7,wardBoss.health/wardBoss.max,wardSecond?WardPurple:WardGold,true);
        string tell=wardBoss.guardStagger>0?"OFF BALANCE  /  STRIKE":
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
