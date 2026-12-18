using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum BossInk { Root, Amber, Silk, Ember, Sorcery, Blood, Ichor }
    readonly struct BossChip {
        public readonly Vector3 origin,velocity;
        public readonly Color color;
        public readonly float born,life,size,spin;
        public BossChip(Vector3 p,Vector3 v,Color c,float time,float l,float s,float r){
            origin=p;velocity=v;color=c;born=time;life=l;size=s;spin=r;
        }
    }
    readonly struct BossShockwave {
        public readonly Vector3 origin,axis;
        public readonly BossInk ink;
        public readonly float born,radius,angle;
        public BossShockwave(Vector3 p,Vector3 a,BossInk i,float t,float r,float cone){
            origin=p;axis=a;ink=i;born=t;radius=r;angle=cone;
        }
    }
    const float WidowLoomRadius=4.25f;
    const float BossShakeSpan=.34f;
    static readonly Color[] bossDark={new(.25f,.18f,.16f),new(.44f,.22f,.10f),new(.26f,.18f,.40f),new(.52f,.16f,.075f),new(.32f,.19f,.53f),new(.23f,.026f,.048f),new(.24f,.049f,.245f)};
    static readonly Color[] bossColor={new(.69f,.48f,.92f),new(1f,.69f,.29f),new(.73f,.63f,1f),new(1f,.48f,.21f),new(.67f,.55f,1f),new(.67f,.075f,.14f),new(.64f,.19f,.62f)};
    static readonly Color[] bossLight={new(.91f,.82f,1f),new(1f,.94f,.68f),new(.96f,.90f,1f),new(1f,.88f,.42f),new(.91f,.83f,1f),new(.85f,.17f,.24f),new(.76f,.36f,.71f)};
    readonly List<BossChip> bossChips=new(160);
    readonly List<BossShockwave> bossShockwaves=new(12);
    readonly List<Vector3> bossArtVertices=new(2048);
    readonly List<Color> bossArtColors=new(2048);
    readonly List<int> bossArtTris=new(3072);
    readonly System.Random bossArtClockwork=new(113822);
    Mesh bossCombatArt;
    MeshRenderer bossCombatRenderer;
    Material bossCombatInk;
    float bossShakeLeft,bossShakeStrength;
    Quaternion bossShakePrior=Quaternion.identity;
    int bossShakeFrame=-20;

    void BossQuake(Vector3 at,float weight){
        if(!walker||screen!=Screen.Play)return;
        float gain=ActiveGraphicsPreset==GraphicsPreset.Low?0f:ActiveGraphicsPreset==GraphicsPreset.Medium?.45f:1f;
        float aimed=weight*gain*(1f-Mathf.InverseLerp(3f,19f,Vector3.Distance(walker.position,at)));
        if(aimed<=.015f)return;
        bossShakeStrength=Mathf.Max(bossShakeStrength*(bossShakeLeft/BossShakeSpan),aimed);
        bossShakeLeft=BossShakeSpan;
    }
    void RemoveBossShake(Transform cam){
        if(bossShakeFrame>=Time.frameCount-1)cam.rotation*=Quaternion.Inverse(bossShakePrior);
        bossShakeFrame=-20;
    }
    void ApplyBossShake(Transform cam){
        if(screen!=Screen.Play||bossShakeLeft<=0)return;
        float age=(BossShakeSpan-bossShakeLeft)*57f;
        float s=bossShakeStrength*Mathf.Pow(bossShakeLeft/BossShakeSpan,2f);
        bossShakePrior=Quaternion.Euler(Mathf.Sin(age)*s,Mathf.Sin(age*.83f+.5f)*s*.38f,Mathf.Sin(age*1.3f)*s*.27f);
        cam.rotation*=bossShakePrior;bossShakeFrame=Time.frameCount;
    }

    float BossArtRoll()=> (float)bossArtClockwork.NextDouble();
    void BossBurst(Vector3 at,float radius,BossInk ink,float shake,int density,Vector3 axis=default,float angle=180f){
        if(screen!=Screen.Play)return;
        if(axis.sqrMagnitude<.01f)axis=Vector3.forward;
        axis.y=0;axis.Normalize();
        float now=Time.unscaledTime;
        if(radius>0&&bossShockwaves.Count<12)bossShockwaves.Add(new BossShockwave(at,axis,ink,now,radius,angle));
        BossQuake(at,shake);
        if(ActiveGraphicsPreset==GraphicsPreset.Low)density=Mathf.Max(3,density/3);
        else if(ActiveGraphicsPreset==GraphicsPreset.Medium)density=Mathf.Max(5,density*2/3);
        for(int i=0;i<density&&bossChips.Count<160;i++){
            var direction=Quaternion.Euler(0,(BossArtRoll()*2f-1f)*angle,0)*axis;
            float scatter=.18f+BossArtRoll()*.82f;
            Color tint=Color.Lerp(bossDark[(int)ink],i%3==0?bossLight[(int)ink]:bossColor[(int)ink],.45f+scatter*.55f);
            var p=at+direction*(radius*.48f*scatter)+Vector3.up*.11f;
            var v=direction*(.8f+BossArtRoll()*Mathf.Max(1.1f,radius*1.55f))+Vector3.up*(2f+BossArtRoll()*Mathf.Min(6.1f,2.6f+radius));
            bossChips.Add(new BossChip(p,v,tint,now,.27f+BossArtRoll()*.45f,.095f+BossArtRoll()*.14f,BossArtRoll()*8f-4f));
        }
    }
    void BossBlood(Vector3 p,Vector3 away,bool ichor,bool final=false){
        BossBurst(p,0f,ichor?BossInk.Ichor:BossInk.Blood,0f,final?22:10,away,52f);
    }
    void PaintExecutionSpray(Vector3 contact,Vector3 away,BossInk ink){
        // Use the existing pixel-ink batch, but keep the impact visible while the fate scene owns the camera.
        away.y=0;
        if(away.sqrMagnitude<.01f)away=Vector3.forward;
        away.Normalize();
        int count=ActiveGraphicsPreset==GraphicsPreset.Low?8:ActiveGraphicsPreset==GraphicsPreset.Medium?16:28;
        float now=Time.unscaledTime;
        for(int i=0;i<count&&bossChips.Count<160;i++){
            float fan=(BossArtRoll()*2f-1f)*(i<6?41f:77f);
            Vector3 d=Quaternion.Euler(0,fan,0)*away;
            float speed=.75f+BossArtRoll()*(i<6?4.55f:2.5f);
            float lift=.95f+BossArtRoll()*2.8f;
            Color pigment=Color.Lerp(bossDark[(int)ink],i%4==0?bossLight[(int)ink]:bossColor[(int)ink],.32f+BossArtRoll()*.68f);
            Vector3 p=contact+d*(.06f+BossArtRoll()*.12f)+Vector3.up*((BossArtRoll()-.5f)*.24f);
            bossChips.Add(new BossChip(p,d*speed+Vector3.up*lift,pigment,now,
                .37f+BossArtRoll()*.40f,(i<6?.086f:.028f)+BossArtRoll()*.065f,BossArtRoll()*12f-6f));
        }
    }
    void PaintRootwardenImpact(){
        if(wardMove==RootwardenMove.RootEruption){
            for(int i=0;i<WardRoots;i++)BossBurst(wardSites[i],1f,BossInk.Root,i==0?1.1f:.24f,13);
        }else if(wardMove==RootwardenMove.StoneSweep){
            BossBurst(wardFrom,4.75f,BossInk.Amber,1.15f,29,wardAxis,73.14f);
        }else if(wardMove==RootwardenMove.Shackle){
            BossBurst(wardFrom+wardAxis*4.4f,.87f,BossInk.Root,.69f,19,wardAxis,26f);
        }else if(wardMove==RootwardenMove.CageBloom){
            for(int k=0;k<wardBloomA.Length;k++){
                Vector3 axis=wardBloomB[k]-wardBloomA[k];
                for(int i=0;i<4;i++)BossBurst(Vector3.Lerp(wardBloomA[k],wardBloomB[k],i/3f),WardBloomHalfWidth,BossInk.Root,i==2?1.15f:.2f,9,axis);
            }
        }else if(wardMove==RootwardenMove.BriarCharge){
            BossBurst(wardFrom+wardAxis*1.3f,1.1f,BossInk.Amber,.85f,19,wardAxis,43f);
        }
    }

    bool MakeBossCombatArt(){
        if(bossCombatArt)return true;
        var shader=Resources.Load<Shader>("AeloriaBladeInk");
        if(!shader||!shader.isSupported)return false;
        bossCombatInk=new Material(shader){name="Aeloria / boss impact pigments"};
        var go=new GameObject("Aeloria / boss impact art");
        go.transform.SetParent(transform,false);
        bossCombatArt=new Mesh{name="Boss shockwave and particle batches"};
        bossCombatArt.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh=bossCombatArt;
        bossCombatRenderer=go.AddComponent<MeshRenderer>();
        bossCombatRenderer.sharedMaterial=bossCombatInk;
        bossCombatRenderer.shadowCastingMode=ShadowCastingMode.Off;
        bossCombatRenderer.receiveShadows=false;
        return true;
    }
    void BossQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){
        int ix=bossArtVertices.Count;
        var tr=bossCombatRenderer.transform;
        bossArtVertices.Add(tr.InverseTransformPoint(a));bossArtVertices.Add(tr.InverseTransformPoint(b));
        bossArtVertices.Add(tr.InverseTransformPoint(c));bossArtVertices.Add(tr.InverseTransformPoint(d));
        bossArtColors.Add(tint);bossArtColors.Add(tint);bossArtColors.Add(tint);bossArtColors.Add(tint);
        bossArtTris.Add(ix);bossArtTris.Add(ix+1);bossArtTris.Add(ix+2);
        bossArtTris.Add(ix);bossArtTris.Add(ix+2);bossArtTris.Add(ix+3);
    }
    void BossFloorStroke(Vector3 a,Vector3 b,float width,Color tint){
        Vector3 side=Vector3.Cross(Vector3.up,b-a).normalized*width*.5f;
        BossQuad(a-side,a+side,b+side,b-side,tint);
    }
    void PaintBossEdge(Vector3 at,Vector3 axis,float radius,float angle,float strength,Color tint,int samples=0,bool terrain=false){
        int parts=samples>0?samples:angle>100?16:10;
        for(int i=0;i<parts;i++){
            float a=-angle+2f*angle*i/parts;
            var l=Quaternion.Euler(0,a,0)*axis;
            var m=Quaternion.Euler(0,a+(2f*angle/parts)*.48f,0)*axis;
            var r=Quaternion.Euler(0,a+(2f*angle/parts)*.82f,0)*axis;
            var l1=at+l*radius;var m1=at+m*(radius-.13f);var r1=at+r*radius;
            float width=.054f+.063f*strength;
            Vector3 inset=at+m*(radius-Mathf.Min(.46f,radius*.4f));
            if(terrain){l1=VaelenPlaceMark(l1);m1=VaelenPlaceMark(m1);r1=VaelenPlaceMark(r1);inset=VaelenPlaceMark(inset);}
            BossFloorStroke(l1,m1,width,tint);BossFloorStroke(m1,r1,width,tint);
            BossFloorStroke(m1,inset,width*.56f,tint);
        }
    }
    void UpdateBossCombatArt(float dt){
        bossShakeLeft=Mathf.Max(0,bossShakeLeft-dt);
        bool play=screen==Screen.Play;
        bool execution=enemyExecution!=null||screen==Screen.VaelenExecution;
        if(!play&&!execution){
            if(bossCombatRenderer)bossCombatRenderer.enabled=false;
            bossChips.Clear();bossShockwaves.Clear();bossShakeLeft=0;
            return;
        }
        float now=Time.unscaledTime;
        bool loom=play&&arcOneSpiderFighting&&!arcOneSpiderDefeated&&arcOneSpider!=null&&arcOneSpider.root&&
            arcOneSpiderMove==ThreadwidowAttack.Loomfall&&(arcOneSpiderWind>0||arcOneSpiderActive>0);
        bool rootTiles=play&&wardActive&&!wardWon&&wardMove==RootwardenMove.RootEruption&&wardWind>0;
        var knight=rival;
        VaelenSpecialState embers=null;
        bool vaelen=play&&knight!=null&&knight.root&&!knight.down&&!knight.ally&&knight.pending;
        bool mana=vaelen&&knight.manaWind;
        bool steps=vaelen&&vaelenSpecials.TryGetValue(knight,out embers)&&embers.pose==VaelenSpecial.EmberSteps;
        if(!loom&&!rootTiles&&!mana&&!steps&&bossChips.Count==0&&bossShockwaves.Count==0){
            if(bossCombatRenderer)bossCombatRenderer.enabled=false;return;
        }
        if(!MakeBossCombatArt())return;
        bossCombatRenderer.enabled=true;
        bossArtVertices.Clear();bossArtColors.Clear();bossArtTris.Clear();
        if(rootTiles){
            float t=1-Mathf.Clamp01(wardWind/Mathf.Max(.1f,wardWindMax));
            var color=Color.Lerp(bossColor[(int)BossInk.Root],bossLight[(int)BossInk.Root],t*.66f);color.a=.60f+t*.34f;
            foreach(Vector3 at in wardSites)
                PaintBossEdge(at+Vector3.up*.025f,wardAxis,1f,180,t,color,5);
        }
        if(mana||steps){
            float t=1-Mathf.Clamp01(knight.warm/Mathf.Max(.1f,knight.windMax));
            int ink=(int)(mana?BossInk.Sorcery:BossInk.Ember);
            var color=Color.Lerp(bossColor[ink],bossLight[ink],t*.64f);color.a=.56f+t*.38f;
            if(mana)PaintBossEdge(knight.manaTarget,Vector3.forward,1.72f,180,t,color,8,true);
            else for(int i=0;i<embers.count;i++)PaintBossEdge(embers.centers[i],embers.axis,.88f,180,t,color,4,true);
        }
        if(loom){
            var at=arcOneSpiderWind>0?ArcOneSpiderTravelGoal(arcOneSpider,ThreadwidowAttack.Loomfall):arcOneSpiderAttackGoal;
            if(arcOneSpider.tetherRootLeft>0)at=arcOneSpider.root.position;
            at.y=arcOneSpiderFloor.y+.058f;
            float wind=arcOneSpiderWind>0?1-arcOneSpiderWind/arcOneSpiderWindMax:1f;
            Color color=Color.Lerp(bossColor[(int)BossInk.Silk],bossLight[(int)BossInk.Silk],wind*.73f);
            color.a=.62f+wind*.34f;
            PaintBossEdge(at,Vector3.forward,WidowLoomRadius,180f,wind,color);
            var from=arcOneSpider.root.position+Vector3.up*2.45f;
            Vector3 tip=at+Vector3.up*(1.0f+wind*.85f);
            Vector3 side=storyCamera.transform.right*.039f;
            color.a*=.78f;
            BossQuad(from-side,from+side,tip+side*.46f,tip-side*.46f,color);
        }
        for(int i=bossShockwaves.Count-1;i>=0;i--){
            var wave=bossShockwaves[i];float phase=(now-wave.born)/.39f;
            if(phase>=1f){bossShockwaves.RemoveAt(i);continue;}
            var col=Color.Lerp(bossLight[(int)wave.ink],bossColor[(int)wave.ink],phase);col.a=(1-phase)*.89f;
            PaintBossEdge(wave.origin+Vector3.up*.047f,wave.axis,wave.radius*Mathf.Lerp(.22f,1f,Mathf.Sqrt(phase)),wave.angle,1-phase,col);
        }
        for(int i=bossChips.Count-1;i>=0;i--){
            var chip=bossChips[i];float age=now-chip.born;float phase=age/chip.life;
            if(phase>=1){bossChips.RemoveAt(i);continue;}
            // Small square chips, not large photo-real droplets. Gravity bends the spray down onto the stone.
            var p=chip.origin+chip.velocity*age+Vector3.down*(8.6f*age*age);
            if(p.y<chip.origin.y-1.3f)continue;
            Color c=chip.color;c.a=1-Mathf.InverseLerp(.47f,1f,phase);
            var rotate=Quaternion.AngleAxis(chip.spin*age*110f,storyCamera.transform.forward);
            float s=chip.size*Mathf.Lerp(1f,.27f,phase);
            var right=rotate*storyCamera.transform.right*s;
            var up=rotate*storyCamera.transform.up*s*(chip.spin>0?1f:.71f);
            BossQuad(p-right-up,p+right-up,p+right+up,p-right+up,c);
        }
        bossCombatArt.Clear(false);
        bossCombatArt.SetVertices(bossArtVertices);bossCombatArt.SetColors(bossArtColors);
        bossCombatArt.SetTriangles(bossArtTris,0,true);
    }
    void DisposeBossCombatArt(){
        if(bossCombatArt)Destroy(bossCombatArt);
        if(bossCombatInk)Destroy(bossCombatInk);
    }
 }
}
