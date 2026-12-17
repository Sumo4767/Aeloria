using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    struct GraveswordKey {
        public Vector3 grip,axis;
        public GraveswordKey(Vector3 grip,Vector3 axis){this.grip=grip;this.axis=axis.normalized;}
    }
    static GraveswordKey GraveKey(float x,float y,float z,float a,float b,float c)
        =>new(new Vector3(x,y,z),new Vector3(a,b,c));
    static readonly GraveswordKey graveRest=GraveKey(.32f,1.01f,.24f,.38f,-.56f,.70f),
        graveBrace=GraveKey(.29f,1.25f,.34f,.61f,.54f,.58f),
        graveLoad=GraveKey(.36f,1.58f,-.16f,.36f,.67f,-.68f),
        graveContact=GraveKey(.15f,1.24f,.46f,-.15f,.07f,.99f),
        graveFinish=GraveKey(-.07f,1.08f,.34f,-.91f,-.31f,.27f),
        graveGuard=GraveKey(.10f,1.31f,.37f,-.66f,.71f,.26f),
        graveThrustLoad=GraveKey(.35f,1.12f,.03f,.15f,.16f,.97f),
        graveThrustHit=GraveKey(.19f,1.29f,.49f,-.06f,.02f,1f),
        graveThrustFinish=GraveKey(.27f,1.20f,.31f,.10f,.08f,.99f),
        graveStumble=GraveKey(.43f,1.09f,.13f,.66f,-.31f,.53f);
    const float GraveswordTip=1.37f;
    readonly ConditionalWeakTable<Adversary,GraveswordArt> vaelenGraveswords=new();
    Mesh vaelenGraveFace,vaelenGraveRidge,vaelenGraveEdges,vaelenGraveMantle;
    Material vaelenGraveTrailPaint;

    sealed class GraveswordArt
    {
        public Transform sword,beltLight,rightGrip;
        public MeshRenderer trailRenderer;
        public Mesh trailMesh;
        public int strokeCount,frame=-1;
        public readonly Vector3[] rib=new Vector3[5],tip=new Vector3[5];
        public readonly List<Vector3> verts=new(56);
        public readonly List<Color32> pigment=new(56);
        public readonly List<int> faces=new(84);
    }

    static GraveswordKey GraveMix(GraveswordKey a,GraveswordKey b,float t)
        =>new(Vector3.Lerp(a.grip,b.grip,t),Vector3.Slerp(a.axis,b.axis,t));

    static GraveswordKey GraveswordMotionKey(bool thrust,bool pending,float wind,float release)
    {
        if(release>0){
            float t=Mathf.Clamp01(release);
            var hit=thrust?graveThrustHit:graveContact;
            var finish=thrust?graveThrustFinish:graveFinish;
            if(t<.09f)return hit;
            return t<.44f?GraveMix(hit,finish,VaelenEase((t-.09f)/.35f)):
                GraveMix(finish,graveRest,VaelenEase((t-.44f)/.56f));
        }
        if(!pending)return graveRest;
        float w=Mathf.Clamp01(wind),drive=thrust?.78f:.81f;
        var load=thrust?graveThrustLoad:graveLoad;
        if(w<.36f)return GraveMix(graveRest,thrust?load:graveBrace,VaelenEase(w/.36f));
        if(w<drive)return thrust?load:GraveMix(graveBrace,load,VaelenEase((w-.36f)/(drive-.36f)));
        return GraveMix(load,thrust?graveThrustHit:graveContact,VaelenEase((w-drive)/(1-drive)));
    }

    static bool UsesGravesword(Adversary e,VaelenSpecial move)
        =>!e.ally&&!e.down&&!e.manaWind&&move!=VaelenSpecial.EmberSteps;

    static void TuneGraveswordBody(Adversary e,VaelenMotionState m,VaelenPose idle,VaelenSpecial move,
                                   float wind,float release,ref VaelenPose pose,ref float advance)
    {
        if(!m.staff||!UsesGravesword(e,move)||e.guardStagger>0||(!e.pending&&release<=0))return;
        bool thrust=move==VaelenSpecial.StaffThrust;
        var brace=new VaelenPose(new Vector3(8,11,-6),Vector3.zero,Vector3.zero,
            new Vector3(6,-11,6),.084f,.056f,.13f,.02f);
        var loaded=new VaelenPose(new Vector3(thrust?8:-14,thrust?14:32,-13),Vector3.zero,Vector3.zero,
            new Vector3(thrust?6:22,-19,21),.117f,.071f,thrust?.18f:.20f,.046f);
        var strike=new VaelenPose(new Vector3(thrust?23:18,thrust?-8:-24,11),Vector3.zero,Vector3.zero,
            new Vector3(28,19,-16),.117f,.066f,thrust?.28f:.29f,-.047f);
        var finish=new VaelenPose(new Vector3(17,thrust?-9:-34,14),Vector3.zero,Vector3.zero,
            new Vector3(21,31,-12),.143f,.067f,.21f,-.051f);
        if(release>0){
            float t=Mathf.Clamp01(release);
            pose=t<.09f?strike:t<.44f?VaelenBlend(strike,finish,VaelenEase((t-.09f)/.35f)):
                VaelenBlend(finish,idle,VaelenEase((t-.44f)/.56f));
            advance=(thrust?.38f:.22f)*(1-VaelenEase((t-.09f)/.60f));
        }else{
            float w=Mathf.Clamp01(wind),drive=thrust?.78f:.81f;
            float push=VaelenEase((w-drive)/(1-drive));
            pose=w<.34f?VaelenBlend(idle,brace,VaelenEase(w/.34f)):
                w<drive?VaelenBlend(brace,loaded,VaelenEase((w-.34f)/(drive-.34f))):VaelenBlend(loaded,strike,push);
            advance=(thrust?.38f:.22f)*push;
        }
    }

    void BuildGraveswordMeshes()
    {
        if(vaelenGraveFace)return;
        // Broad ritual steel, a broken asymmetric point and an incised copper seam.
        // Profile, dimensions and palette are original; no sprites or frames are imported.
        float[] y={.085f,.23f,.51f,.90f,1.10f,1.24f,GraveswordTip};
        float[] half={.068f,.096f,.113f,.127f,.118f,.073f,.002f};
        float[] lean={0,0,-.014f,-.027f,-.044f,-.038f,-.016f};
        var body=new EchoArtTriangles();
        var line=new EchoArtTriangles();
        var bevel=new EchoArtTriangles();
        for(int face=-1;face<=1;face+=2)
        for(int i=0;i<y.Length-1;i++){
            float z=.031f*face;
            Vector3 low=new Vector3(lean[i],y[i],z),high=new Vector3(lean[i+1],y[i+1],z);
            for(int side=-1;side<=1;side+=2){
                var a=new Vector3(lean[i]+side*half[i]*.78f,y[i],z*.81f);
                var b=new Vector3(lean[i+1]+side*half[i+1]*.78f,y[i+1],z*.81f);
                var outerA=new Vector3(lean[i]+side*half[i],y[i],0);
                var outerB=new Vector3(lean[i+1]+side*half[i+1],y[i+1],0);
                Vector3 inside=new(0,(y[i]+y[i+1])*.5f,0);
                body.Face(low,a,b,inside);body.Face(low,b,high,inside);
                bevel.Face(a,outerA,outerB,inside);bevel.Face(a,outerB,b,inside);
            }
            if(i<y.Length-2){
                var a=low+new Vector3(-.013f,.016f,z*.10f);
                var b=low+new Vector3(.011f,.020f,z*.10f);
                var c=high+new Vector3(.007f,-.006f,z*.10f);
                var d=high+new Vector3(-.009f,-.008f,z*.10f);
                line.Face(a,b,c,Vector3.zero);line.Face(a,c,d,Vector3.zero);
            }
        }
        vaelenGraveFace=EchoArtMesh("Gravesword / forged red iron",body);
        vaelenGraveRidge=EchoArtMesh("Gravesword / incised copper seam",line);
        vaelenGraveEdges=EchoArtMesh("Gravesword / chipped silver edge",bevel);

        var cloth=new EchoArtTriangles();
        var front=new[]{
            new Vector3(-.27f,-.05f,-.07f),new Vector3(-.26f,-.39f,-.23f),
            new Vector3(-.41f,-.80f,-.36f),new Vector3(-.32f,-.75f,-.34f),
            new Vector3(-.29f,-1.17f,-.46f),new Vector3(-.16f,-.95f,-.50f),
            new Vector3(-.11f,-1.27f,-.45f),new Vector3(-.04f,-.88f,-.43f),
            new Vector3(.075f,-1.09f,-.40f),new Vector3(.088f,-.59f,-.34f),
            new Vector3(.17f,-.31f,-.21f),new Vector3(.15f,-.013f,-.089f)
        };
        var pleat=new Vector3(-.10f,-.43f,-.32f);
        for(int i=0;i<front.Length;i++)cloth.Sheet(pleat,front[i],front[(i+1)%front.Length]);
        vaelenGraveMantle=EchoArtMesh("Gravesword / ragged wine-red surcoat",cloth);
    }

    GraveswordArt BuildGravesword(Adversary e,VaelenMotionState m)
    {
        BuildGraveswordMeshes();
        var art=new GraveswordArt();
        var red=PilgrimPaint("Grave iron in oxblood",new Color32(145,65,70,255));
        var edge=PilgrimPaint("Gravesword pale broken edge",new Color32(189,154,146,255));
        var cord=PilgrimPaint("Gravesword ember inscription",new Color32(207,100,67,255));
        var brass=PilgrimPaint("Gravesword smoked bronze",new Color32(142,107,66,255));
        var iron=PilgrimPaint("Gravesword ash plate",new Color32(72,74,88,255));
        var darkness=PilgrimPaint("Gravesword deep collar",new Color32(27,25,35,255));
        var wine=PilgrimPaint("Gravesword ragged burgundy lining",new Color32(108,45,61,255));
        var gold=EchoArtMaterial("Gravesword belt lamp wick",new Color32(237,146,56,255),true);
        art.rightGrip=FindVaelenJoint(m.rightElbow,"Pilgrim / Grip");
        if(!art.rightGrip)return art;
        art.sword=EchoArtPivot(art.rightGrip,"Vaelen / original Gravesword",Vector3.zero);
        EchoArtAttach(art.sword,"Iron facets",Vector3.zero,vaelenGraveFace,red);
        EchoArtAttach(art.sword,"Raked cutting edge",Vector3.zero,vaelenGraveEdges,edge);
        EchoArtAttach(art.sword,"Oxidized copper inlay",Vector3.zero,vaelenGraveRidge,cord);
        EchoArtPiece(art.sword,"Wrapped two-hand grip",new Vector3(0,-.085f,0),new Vector3(.061f,.319f,.079f),darkness);
        EchoArtPiece(art.sword,"Dark closed sword gauntlet",new Vector3(.023f,-.006f,-.009f),new Vector3(.099f,.105f,.116f),iron);
        EchoArtPiece(art.sword,"Flattened bronze pommel",new Vector3(0,-.259f,0),new Vector3(.119f,.065f,.092f),brass);
        for(int side=-1;side<=1;side+=2){
            var arm=EchoArtPiece(art.sword,"Swept broken quillon",new Vector3(side*.09f,.087f,0),
                new Vector3(.123f,.054f,.113f),brass,true);
            arm.localRotation=Quaternion.Euler(0,side*8,side*26);
        }
        if(e.forelimb)EchoArtAttach(e.forelimb,"Burgundy mantle under the original cloak",Vector3.zero,vaelenGraveMantle,wine);
        // Vented gorget makes the ivory mask read like a hollow recess rather than a face.
        for(int side=-1;side<=1;side+=2){
            var collar=EchoArtPiece(e.rig,"Choir's split high collar",new Vector3(side*.106f,1.609f,-.014f),
                new Vector3(.075f,.164f,.214f),darkness,true);
            collar.localRotation=Quaternion.Euler(-8,side*9,side*-22);
            var rim=EchoArtPiece(e.rig,"Broken iron collar rim",new Vector3(side*.128f,1.664f,.026f),
                new Vector3(.037f,.093f,.084f),iron,true);
            rim.localRotation=collar.localRotation;
        }
        art.beltLight=EchoArtPivot(e.rig,"Vaelen / belt lantern for sword stance",new Vector3(-.245f,.979f,.195f));
        EchoArtPiece(art.beltLight,"Small amber glass",Vector3.up*.026f,new Vector3(.091f,.130f,.094f),gold);
        EchoArtPiece(art.beltLight,"Patinated lamp hood",Vector3.up*.087f,new Vector3(.135f,.052f,.129f),brass);
        EchoArtPiece(art.beltLight,"Patinated lamp foot",Vector3.down*.047f,new Vector3(.122f,.050f,.105f),brass);
        EchoArtPiece(art.beltLight,"Dark lantern cage",new Vector3(-.032f,.024f,.041f),new Vector3(.018f,.119f,.022f),iron);
        EchoArtPiece(art.beltLight,"Dark lantern cage",new Vector3(.032f,.024f,.041f),new Vector3(.018f,.119f,.022f),iron);
        if(!vaelenGraveTrailPaint){
            var shader=Resources.Load<Shader>("AeloriaBladeInk");
            if(shader&&shader.isSupported){
                vaelenGraveTrailPaint=new Material(shader){name="Vaelen amber-edged gravesword ink"};
                echoArtPigments["Vaelen / gravesword release ink"]=vaelenGraveTrailPaint;
            }
        }
        if(vaelenGraveTrailPaint){
            var handler=EchoArtPivot(e.root,"Vaelen / sword edge trace only",Vector3.zero);
            art.trailMesh=new Mesh{name="Vaelen / original sword edge trace"};art.trailMesh.MarkDynamic();
            handler.gameObject.AddComponent<MeshFilter>().sharedMesh=art.trailMesh;
            art.trailRenderer=handler.gameObject.AddComponent<MeshRenderer>();art.trailRenderer.enabled=false;
            art.trailRenderer.sharedMaterial=vaelenGraveTrailPaint;
            art.trailRenderer.receiveShadows=false;
            art.trailRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            echoArtMeshes.Add(art.trailMesh);
        }
        return art;
    }

    static Quaternion GraveswordBone(Vector3 direction,Vector3 front)
    {
        var up=-direction.normalized;
        var face=Vector3.ProjectOnPlane(front,up).normalized;
        if(face.sqrMagnitude<.01f)face=Vector3.ProjectOnPlane(Vector3.right,up).normalized;
        return Quaternion.LookRotation(face,up);
    }

    static void PlantGraveswordHand(Transform shoulder,Transform elbow,Transform grip,Vector3 desired,
                                    Vector3 outward,Vector3 front)
    {
        if(!shoulder||!elbow||!grip)return;
        var start=shoulder.position;var delta=desired-start;
        float top=Vector3.Distance(start,elbow.position),lower=Vector3.Distance(elbow.position,grip.position);
        if(top<.05f||lower<.05f||delta.sqrMagnitude<.001f)return;
        float length=Mathf.Clamp(delta.magnitude,.095f,top+lower-.005f);
        Vector3 axis=delta.normalized,curve=Vector3.ProjectOnPlane(outward,axis).normalized;
        if(curve.sqrMagnitude<.01f)curve=Vector3.ProjectOnPlane(front,axis).normalized;
        float along=(length*length+top*top-lower*lower)/(2*length);
        var hinge=start+axis*along+curve*Mathf.Sqrt(Mathf.Max(0,top*top-along*along));
        shoulder.rotation=GraveswordBone(hinge-start,front);
        elbow.rotation=GraveswordBone(start+axis*length-hinge,front);
    }

    void PoseGravesword(Adversary e,VaelenMotionState m,VaelenSpecial move,float wind,float release)
    {
        if(!m.staff||!m.rightElbow)return;
        if(!vaelenGraveswords.TryGetValue(e,out var art)){
            art=BuildGravesword(e,m);vaelenGraveswords.Add(e,art);
        }
        if(!art.sword||!art.rightGrip)return;
        bool uses=UsesGravesword(e,move);
        if(art.sword.gameObject.activeSelf!=uses)art.sword.gameObject.SetActive(uses);
        if(art.beltLight.gameObject.activeSelf!=uses)art.beltLight.gameObject.SetActive(uses);
        if(m.staff.gameObject.activeSelf==uses)m.staff.gameObject.SetActive(!uses);
        if(!uses){ClearGraveswordTrace(art);return;}
        bool thrust=move==VaelenSpecial.StaffThrust;
        var k=GraveswordMotionKey(thrust,e.pending,wind,release);
        if(e.guardStagger>0)
            k=GraveMix(graveRest,graveStumble,VaelenEase(e.guardStagger/.76f));
        else if(!e.pending&&release<=0)
            k=GraveMix(k,graveGuard,VaelenEase(m.guarded));
        var right=e.rig.right;var up=e.rig.up;var forward=e.rig.forward;
        var axis=e.rig.TransformDirection(k.axis).normalized;
        var grip=e.rig.TransformPoint(k.grip);
        PlantGraveswordHand(e.arm,m.rightElbow,art.rightGrip,grip,right-up*.48f,forward);
        var hilt=art.rightGrip.position;
        var plane=Vector3.ProjectOnPlane(forward,axis).normalized;
        if(plane.sqrMagnitude<.01f)plane=Vector3.ProjectOnPlane(right,axis).normalized;
        art.sword.SetPositionAndRotation(hilt,Quaternion.LookRotation(plane,axis));
        PlantGraveswordHand(m.left,m.leftElbow,m.leftPalm,hilt-axis*(.152f*e.rig.lossyScale.y)-right*.041f,
            -right-up*.56f,forward);
        ShadePilgrimWithLantern(art.beltLight.position,.53f+Mathf.Sin(Time.time*10f)*.029f);
        DrawGraveswordTrace(e,art,thrust,wind,release);
    }

    static void ClearGraveswordTrace(GraveswordArt art)
    {
        art.strokeCount=0;
        if(art.trailRenderer)art.trailRenderer.enabled=false;
    }
    static void DrawGraveswordTrace(Adversary e,GraveswordArt a,bool thrust,float wind,float release)
    {
        if(!a.trailRenderer)return;
        bool moving=e.guardStagger<=0&&((e.pending&&wind>=.83f)||(release>0&&release<.43f));
        if(!moving){ClearGraveswordTrace(a);return;}
        float fade=release>0?1-Mathf.InverseLerp(.18f,.43f,release):Mathf.InverseLerp(.81f,.95f,wind);
        if(a.frame!=Time.frameCount){
            a.frame=Time.frameCount;
            int cap=Mathf.Min(a.strokeCount,a.tip.Length-1);
            for(int i=cap;i>0;i--){a.tip[i]=a.tip[i-1];a.rib[i]=a.rib[i-1];}
            a.tip[0]=a.sword.TransformPoint(Vector3.up*GraveswordTip);
            a.rib[0]=a.sword.TransformPoint(Vector3.up*(thrust?1.29f:1.085f));
            a.strokeCount=Mathf.Min(a.strokeCount+1,a.tip.Length);
        }
        a.verts.Clear();a.pigment.Clear();a.faces.Clear();
        var local=a.trailRenderer.transform;
        for(int i=0;i<a.strokeCount-1;i++){
            float opacity=(1-i/4.5f)*fade;
            var p=local.InverseTransformPoint(a.rib[i]);var q=local.InverseTransformPoint(a.tip[i]);
            var r=local.InverseTransformPoint(a.rib[i+1]);var s=local.InverseTransformPoint(a.tip[i+1]);
            AddGraveInk(a,p,q,s,r,new Color32(194,65,57,(byte)(90*opacity)));
            AddGraveInk(a,Vector3.Lerp(p,q,.88f),q,s,Vector3.Lerp(r,s,.88f),
                new Color32(255,194,142,(byte)(183*opacity)));
        }
        a.trailRenderer.enabled=a.verts.Count>0;
        if(!a.trailRenderer.enabled)return;
        a.trailMesh.Clear();a.trailMesh.SetVertices(a.verts);a.trailMesh.SetColors(a.pigment);
        a.trailMesh.SetTriangles(a.faces,0);
    }
    static void AddGraveInk(GraveswordArt a,Vector3 p,Vector3 q,Vector3 r,Vector3 s,Color32 ink)
    {
        int n=a.verts.Count;
        a.verts.Add(p);a.verts.Add(q);a.verts.Add(r);a.verts.Add(s);
        for(int i=0;i<4;i++)a.pigment.Add(ink);
        a.faces.Add(n);a.faces.Add(n+1);a.faces.Add(n+2);a.faces.Add(n);a.faces.Add(n+2);a.faces.Add(n+3);
    }
 }
}
