using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float EmberFlight=19f,EmberVelocity=32f,EmberRadius=.22f,EmberSplash=3.30f;
        const float EmberDirect=46f;
        const float TetherDirect=32f,StormReach=11.8f,StormChainReach=6.1f;
        static readonly Color TetherCoal=new(1,.28f,.105f),TetherHot=new(1,.79f,.41f);
        static readonly Color TetherRime=new(.43f,.88f,1),TetherIvy=new(.46f,.88f,.55f),TetherFlash=new(.68f,.81f,1);
        LineRenderer tetherTail,tetherEmberRing,tetherEmberCore,tetherImpact;
        LineRenderer[] tetherArcs,tetherStatus;
        Vector3 tetherFirePos,tetherFireDir,tetherBurstPos,tetherBurstNormal;
        float tetherFireLeft,tetherTravel,tetherImpactLife,tetherArcLife;
        Color tetherBurstColor;
        MaterialPropertyBlock tetherInk;

        Adversary TetherEnemy(int index)=>MeridianCombatEnemy(index);
        static bool TetherTargetable(Adversary e)=>e!=null&&!e.ally&&!e.down&&e.root&&e.root.gameObject.activeInHierarchy;
        static Vector3 TetherCenter(Adversary e)=>e.hurtAnchor?e.hurtAnchor.position:e.root.position+Vector3.up*(e.type==Thread?.76f:e.type==ArcOneRootwardenType?1.51f:1.16f);
        static bool TetherWorldClear(Vector3 a,Vector3 b)=>
            !Physics.Linecast(a,b,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Vector3 TetherDirection()=> Quaternion.Euler((pitch-13f)*.79f,yaw,0)*Vector3.forward;

        // Cinematic third-person camera has a down-tilted rest angle. Aim neutral at shoulder height,
        // offset by user pitch, with a small assist cone. World LOS vetoes assistance through cover.
        Adversary PickTetherVictim(Vector3 from,Vector3 heading,float reach,float cone)
        {
            Adversary found=null; float best=cone;
            for(int i=0;i<MeridianCombatTargetCount;i++){
                var e=TetherEnemy(i);
                if(!TetherTargetable(e))continue;
                Vector3 to=TetherCenter(e)-from;float d=to.magnitude;
                if(d>.08f&&d<=reach&&TetherWorldClear(from,from+to)){
                    float rating=Vector3.Dot(heading,to/d)-d*.0007f;
                    if(rating>best){found=e;best=rating;}
                }
            }
            return found;
        }

        // The enemy crowds have no damage colliders, so sweep a small mathematical hurt sphere
        // and compare its *entry* distance to Unity's earliest terrain/world sphere cast.
        static bool TetherSphereEntry(Vector3 from,Vector3 direction,float max,Vector3 center,float radius,out float entry)
        {
            var to=center-from;float project=Vector3.Dot(to,direction);
            float inside=radius*radius-(to.sqrMagnitude-project*project);
            entry=0;
            if(inside<0||project< -radius)return false;
            float near=project-Mathf.Sqrt(inside),far=project+Mathf.Sqrt(inside);
            if(far<0||near>max)return false;
            entry=Mathf.Max(0,near);return true;
        }

        void BeginTetherArt(AeloriaEcho.Magic magic)
        {
            // A cancelled wind-up never spends mana; once the art releases it is paid exactly once.
            float cost=GearMana(19f);
            if(energy<cost){StoryNote("Not enough Tether energy.");return;}
            energy-=cost;
            Vector3 origin=walker.position+Vector3.up*1.17f,aim=TetherDirection();
            var locked=TargetLockForSpell(origin,false);
            if(locked!=null)aim=(TetherCenter(locked)-origin).normalized;
            if(magic==AeloriaEcho.Magic.Ember){
                var assisted=hostileTargetLock==null?PickTetherVictim(origin,aim,EmberFlight,.978f):locked;
                if(assisted!=null)aim=(TetherCenter(assisted)-origin).normalized;
                tetherFireDir=aim;tetherFirePos=origin;tetherFireLeft=EmberFlight;tetherTravel=0;
                EnsureTetherArt();
                DrawTetherBall();
                return;
            }
            float reach=magic==AeloriaEcho.Magic.Storm?StormReach:10f;
            var target=hostileTargetLock==null?PickTetherVictim(origin,aim,reach,.79f):
                locked!=null&&(TetherCenter(locked)-origin).sqrMagnitude<=reach*reach?locked:null;
            if(target==null){
                var miss=origin+aim*5.1f;
                if(Physics.Raycast(origin,aim,out var wall,5.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    miss=wall.point+wall.normal*.036f;
                if(magic==AeloriaEcho.Magic.Storm)StartTetherArc(origin,miss,false,Vector3.zero);
                else StartTetherBurst(miss,Vector3.up,magic==AeloriaEcho.Magic.Root?TetherIvy:TetherRime,.19f);
                return;
            }
            Vector3 at=TetherCenter(target);
            if(magic==AeloriaEcho.Magic.Storm){
                Adversary second=PickStormFork(target,null),third=PickStormFork(target,second);
                Vector3 a=second==null?Vector3.zero:TetherCenter(second),b=third==null?Vector3.zero:TetherCenter(third);
                StartTetherArc(origin,at,second!=null,a,third!=null,b);
                SpawnCombatBloom(BloomKind.Storm,at,1.72f);
                if(second!=null)SpawnCombatBloom(BloomKind.Storm,a,1.18f);
                if(third!=null)SpawnCombatBloom(BloomKind.Storm,b,1.04f);
                HitAdversary(target,magic,40f);
                if(second!=null&&screen==Screen.Play)HitAdversary(second,magic,24f);
                if(third!=null&&screen==Screen.Play)HitAdversary(third,magic,18f);
                return;
            }
            bool frost=magic==AeloriaEcho.Magic.Frost;
            SpawnCombatBloom(frost?BloomKind.Frost:BloomKind.Root,target.root.position+Vector3.up*.20f,1.48f);
            HitAdversary(target,magic,TetherDirect);
            StartTetherBurst(target.root.position+Vector3.up*.16f,Vector3.up,frost?TetherRime:TetherIvy,.29f);
            // Vaelen keeps attack reads, poise and counter-resistances. Lesser foes gain a short
            // movement-only debuff; an existing strike is never cancelled, and nothing stacks.
            if(!TetherTargetable(target)||target.type==Vaelen)return;
            if(frost&&target.tetherChillGap<=0){
                target.tetherChillLeft=1.72f;target.tetherChillGap=2.80f;
            }else if(!frost&&target.tetherRootGap<=0){
                target.tetherRootLeft=.86f;target.tetherRootGap=2.70f;
            }
        }

        Adversary PickStormFork(Adversary primary,Adversary skip)
        {
            Adversary chosen=null;
            Vector3 origin=TetherCenter(primary);
            float best=StormChainReach*StormChainReach;
            for(int i=0;i<MeridianCombatTargetCount;i++)
            {
                var foe=TetherEnemy(i);
                if(foe==primary||foe==skip||!TetherTargetable(foe))continue;
                var point=TetherCenter(foe);
                float sq=(point-origin).sqrMagnitude;
                if(sq>=best||!TetherWorldClear(origin,point))continue;
                best=sq;chosen=foe;
            }
            return chosen;
        }

        void TickTetherStatuses(Adversary e,float dt)
        {
            e.tetherChillLeft=Mathf.Max(0,e.tetherChillLeft-dt);
            e.tetherChillGap=Mathf.Max(0,e.tetherChillGap-dt);
            e.tetherRootLeft=Mathf.Max(0,e.tetherRootLeft-dt);
            e.tetherRootGap=Mathf.Max(0,e.tetherRootGap-dt);
        }

        void TickTetherArts(float dt)
        {
            if(tetherFireLeft>0&&dt>0){
                float step=Mathf.Min(tetherFireLeft,Mathf.Max(0,dt)*EmberVelocity);
                bool wall=Physics.SphereCast(tetherFirePos,EmberRadius,tetherFireDir,out var hit,step,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float best=step;Adversary direct=null;
                for(int i=0;i<MeridianCombatTargetCount;i++){
                    var candidate=TetherEnemy(i);
                    if(!TetherTargetable(candidate))continue;
                    if(TetherSphereEntry(tetherFirePos,tetherFireDir,best,TetherCenter(candidate),candidate.hurtAnchor?1.28f:candidate.type==Thread?.98f:candidate.type==ArcOneRootwardenType?1.01f:.76f,out float entry)
                        &&(!wall||entry+.005f<hit.distance)&&(direct==null||entry<best)){
                        best=entry;direct=candidate;
                    }
                }
                if(direct!=null||wall){
                    if(wall&&direct==null)ImpactTetherFire(hit.point+hit.normal*.07f,hit.normal,null,true);
                    else ImpactTetherFire(tetherFirePos+tetherFireDir*best,-tetherFireDir,direct,false);
                }else{
                    tetherFirePos+=tetherFireDir*step;tetherTravel+=step;tetherFireLeft-=step;
                    if(tetherFireLeft<=.0001f){
                        ImpactTetherFire(tetherFirePos,-tetherFireDir,null,false);
                    }else DrawTetherBall();
                }
            }
            if(tetherImpactLife>0){tetherImpactLife=Mathf.Max(0,tetherImpactLife-dt);DrawTetherBurst();}
            if(tetherArcLife>0){
                tetherArcLife=Mathf.Max(0,tetherArcLife-dt);
                foreach(var line in tetherArcs)if(line.enabled){
                    line.enabled=tetherArcLife>0;
                    TintTetherLine(line,TetherFlash,Mathf.Clamp01(tetherArcLife*8));
                }
            }
            if(screen==Screen.Play){DrawTetherStatus();TickCombatBlooms(dt);}
        }

        void ImpactTetherFire(Vector3 point,Vector3 normal,Adversary direct,bool wall)
        {
            tetherFireLeft=0;SetTetherBallVisible(false);
            StartTetherBurst(point,normal,TetherCoal,.26f);
            SpawnCombatBloom(BloomKind.Ember,point,EmberSplash);
            PlaySchoolCue(0,point,.75f);
            if(TetherTargetable(direct))HitAdversary(direct,AeloriaEcho.Magic.Ember,EmberDirect);
            if(screen!=Screen.Play)return;
            // The heat rings linger as art only. The projectile consumed its one impact above.
            for(int i=0;i<MeridianCombatTargetCount;i++){
                var nearby=TetherEnemy(i);
                if(nearby==direct||!TetherTargetable(nearby))continue;
                Vector3 at=TetherCenter(nearby);float d=Vector3.Distance(point,at);
                if(d>=EmberSplash||(wall&&Vector3.Dot(at-point,normal)<.015f)||!TetherWorldClear(point,at))continue;
                HitAdversary(nearby,AeloriaEcho.Magic.Ember,Mathf.Lerp(32f,12f,d/EmberSplash));
                if(screen!=Screen.Play)return;
            }
        }

        LineRenderer MakeTetherLine(string kind,int points,bool loop=false)
        {
            var line=MakeRing(transform,"Tether / "+kind);
            line.useWorldSpace=true;line.positionCount=points;line.loop=loop;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            line.alignment=LineAlignment.View;line.sortingOrder=11;
            line.numCapVertices=2;line.enabled=false;
            return line;
        }

        void EnsureTetherArt()
        {
            if(tetherTail)return;
            tetherTail=MakeTetherLine("Ember luminous trail",10);
            tetherEmberRing=MakeTetherLine("Ember spinning mantle",10,true);
            tetherEmberCore=MakeTetherLine("Ember bright coal",8,true);
            tetherImpact=MakeTetherLine("runic impact petals",24,true);
            tetherArcs=new[]{MakeTetherLine("Storm / first arc",16),MakeTetherLine("Storm / nearer fork",13),
                MakeTetherLine("Storm / outer fork",13)};
            tetherStatus=new LineRenderer[MeridianCombatTargetCount];
            for(int i=0;i<tetherStatus.Length;i++)tetherStatus[i]=MakeTetherLine("affliction "+(i+1),22,true);
        }

        void TintTetherLine(LineRenderer line,Color c,float glow=1f)
        {
            Color color=Color.Lerp(Color.white*.63f,c,Mathf.Clamp01(glow));
            color.a=1;line.startColor=Color.white;line.endColor=Color.white;
            tetherInk??=new MaterialPropertyBlock();tetherInk.SetColor("_BaseColor",color);tetherInk.SetColor("_Color",color);line.SetPropertyBlock(tetherInk);
        }

        void SetTetherBallVisible(bool visible)
        {
            if(tetherTail)tetherTail.enabled=visible;
            if(tetherEmberRing)tetherEmberRing.enabled=visible;
            if(tetherEmberCore)tetherEmberCore.enabled=visible;
        }

        void DrawTetherBall()
        {
            SetTetherBallVisible(true);
            Vector3 side=Vector3.Cross(tetherFireDir,Vector3.up).normalized;
            if(side.sqrMagnitude<.1f)side=Vector3.right;
            Vector3 rise=Vector3.Cross(tetherFireDir,side).normalized;
            float spin=combatClock*17,tail=Mathf.Min(2.18f,tetherTravel);
            tint(tetherTail,TetherCoal,.145f,.019f);tint(tetherEmberRing,TetherCoal,.091f,.091f);tint(tetherEmberCore,TetherHot,.113f,.113f);
            for(int i=0;i<10;i++){
                float f=i/9f;
                Vector3 sway=i==0?Vector3.zero:(side*Mathf.Cos(spin+f*8)+rise*Mathf.Sin(spin+f*8))*(.095f*f);
                tetherTail.SetPosition(i,tetherFirePos-tetherFireDir*(tail*f)+sway);
            }
            var face=storyCamera?storyCamera.transform.forward:tetherFireDir;
            var right=Vector3.Cross(face,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;
            var up=Vector3.Cross(face,right).normalized;
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI*.2f+spin,sz=.239f+(i%2==0?.067f:0);
                tetherEmberRing.SetPosition(i,tetherFirePos+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*sz);
            }
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI*.25f-spin;
                tetherEmberCore.SetPosition(i,tetherFirePos+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*.104f);
            }
            void tint(LineRenderer line,Color color,float start,float end){
                TintTetherLine(line,color);line.startWidth=start;line.endWidth=end;
            }
        }

        void StartTetherBurst(Vector3 at,Vector3 normal,Color c,float time)
        {
            EnsureTetherArt();tetherBurstPos=at;tetherBurstNormal=normal;tetherImpactLife=time;
            tetherBurstColor=c;DrawTetherBurst();
        }

        void DrawTetherBurst()
        {
            if(!tetherImpact)return;
            tetherImpact.enabled=tetherImpactLife>0;if(!tetherImpact.enabled)return;
            var normal=tetherBurstNormal.normalized;
            var right=Vector3.Cross(normal,Mathf.Abs(normal.y)>.77f?Vector3.forward:Vector3.up).normalized;
            var up=Vector3.Cross(normal,right).normalized;
            float f=Mathf.Clamp01(tetherImpactLife/.38f),r=.38f+(1-f)*1.15f;
            tetherImpact.widthMultiplier=.075f*f;TintTetherLine(tetherImpact,tetherBurstColor,Mathf.Clamp01(f*2.2f));
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12f,sz=i%3==0?r:r*.61f;
                tetherImpact.SetPosition(i,tetherBurstPos+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*sz+normal*.052f);
            }
        }

        void StartTetherArc(Vector3 from,Vector3 first,bool chain,Vector3 second,bool fork=false,Vector3 third=default)
        {
            EnsureTetherArt();tetherArcLife=.29f;
            Arc(tetherArcs[0],from,first,.115f);
            tetherArcs[1].enabled=chain;tetherArcs[2].enabled=fork;
            if(chain)Arc(tetherArcs[1],first,second,.078f);
            if(fork)Arc(tetherArcs[2],first,third,.067f);

            void Arc(LineRenderer line,Vector3 a,Vector3 b,float width){
                line.enabled=true;line.startWidth=width;line.endWidth=width*.57f;
                TintTetherLine(line,TetherFlash);
                var to=b-a;var side=Vector3.Cross(to.normalized,Vector3.up);
                for(int i=0;i<line.positionCount;i++){
                    float f=i/(float)(line.positionCount-1),curve=Mathf.Sin(f*Mathf.PI);
                    var jag=side*Mathf.Sin(i*2.4f+combatClock*15)*.23f*curve+Vector3.up*Mathf.Cos(i*3.2f)*.13f*curve;
                    line.SetPosition(i,Vector3.Lerp(a,b,f)+jag);
                }
            }
        }

        void DrawTetherStatus()
        {
            if(tetherStatus==null)return;
            for(int i=0;i<MeridianCombatTargetCount;i++){
                var line=tetherStatus[i];var foe=TetherEnemy(i);
                line.enabled=TetherTargetable(foe)&&(foe.tetherRootLeft>0||foe.tetherChillLeft>0);
                if(!line.enabled)continue;
                bool rooted=foe.tetherRootLeft>0;
                TintTetherLine(line,rooted?TetherIvy:TetherRime);
                line.widthMultiplier=rooted?.063f:.040f;
                for(int j=0;j<22;j++){
                    float a=j*Mathf.PI/11f+(rooted?0:combatClock*1.8f),rad=rooted?.75f:.6f;
                    line.SetPosition(j,foe.root.position+new Vector3(Mathf.Cos(a)*rad,.15f+(j%2==0?.12f:0),Mathf.Sin(a)*rad));
                }
            }
        }

        void HideTetherArt()
        {
            SetTetherBallVisible(false);HideCombatBlooms();
            if(tetherImpact)tetherImpact.enabled=false;
            if(tetherArcs!=null)foreach(var line in tetherArcs)line.enabled=false;
            if(tetherStatus!=null)foreach(var line in tetherStatus)line.enabled=false;
            tetherArcLife=0;
        }

        void ClearTetherArts()
        {
            tetherFireLeft=tetherImpactLife=0;HideTetherArt();ClearCombatBlooms();
            for(int i=0;i<MeridianCombatTargetCount;i++){
                var e=TetherEnemy(i);if(e==null)continue;
                e.tetherChillGap=e.tetherChillLeft=e.tetherRootGap=e.tetherRootLeft=0;
            }
        }
    }
}
