using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign : MonoBehaviour
 {
    static readonly Color32 walkerBlack=new Color32(19,18,30,255), walkerLeather=new Color32(42,33,47,255),
        walkerSteel=new Color32(52,66,86,255), walkerCold=new Color32(91,110,136,255),
        walkerWorn=new Color32(139,148,160,255), walkerHide=new Color32(97,73,70,255),
        walkerCloth=new Color32(63,21,40,255), walkerWine=new Color32(114,34,55,255),
        walkerThread=new Color32(161,57,66,255), walkerSilver=new Color32(145,196,206,255),
        walkerGold=new Color32(170,111,66,255);
    readonly List<Mesh> walkerMeshes=new List<Mesh>();
    Material walkerPigment;
    WalkerVisual walkerVisual;

    sealed class WalkerVisual
    {
        public Transform root,pelvis,chest,head,capeRoot,focus;
        public readonly Transform[] shoulder=new Transform[2], elbow=new Transform[2], hand=new Transform[2],
            thigh=new Transform[2], shin=new Transform[2], foot=new Transform[2];
        public Mesh cape,scarf;
        public Vector3[] capeVertices,scarfVertices;
        public float step,weight,surge;
    }

    sealed class WalkerFaces
    {
        public readonly List<Vector3> v=new List<Vector3>();
        public readonly List<Color32> c=new List<Color32>();
        public readonly List<int> tri=new List<int>();

        public void Face(Vector3 a,Vector3 b,Vector3 d,Color32 pigment)
        {
            int i=v.Count;v.Add(a);v.Add(b);v.Add(d);
            c.Add(pigment);c.Add(pigment);c.Add(pigment);tri.Add(i);tri.Add(i+1);tri.Add(i+2);
        }

        // Exposed, chamfered plates: narrow edges are real geometry, not a bright full outline.
        public void Plates(Vector3 center,Vector3 size,Color32 metal,Color32 edge,
            float shoulder=.90f,float hem=.86f,float slant=0f,int cuts=8)
        {
            var p=new Vector3[4,cuts];
            float[] y={-.5f,-.35f,.37f,.5f};
            float[] width={.40f*hem,.5f*hem,.5f,.44f*shoulder};
            float[] depth={.38f,.49f,.5f,.39f};
            for(int i=0;i<4;i++)for(int j=0;j<cuts;j++){
                float a=(j+.5f)*Mathf.PI*2f/cuts;
                p[i,j]=center+new Vector3((Mathf.Cos(a)*width[i]+slant*y[i])*size.x,
                    y[i]*size.y,Mathf.Sin(a)*depth[i]*size.z);
            }
            for(int j=0;j<cuts;j++){
                int k=(j+1)%cuts;
                for(int i=0;i<3;i++){
                    float ripple=(j%3==0?.12f:j%3==1?.055f:0f);
                    var shade=Tint(metal,i==1?.94f+ripple:i==2?.76f+ripple:.80f+ripple);
                    if(i==2&&(j==0||j==2||j==5||j==6))shade=(Color32)Color.Lerp(shade,edge,.62f);
                    Face(p[i,j],p[i+1,j],p[i,k],shade);Face(p[i,k],p[i+1,j],p[i+1,k],shade);
                }
                Face(center+Vector3.up*size.y*.5f,p[3,k],p[3,j],edge);
                Face(center-Vector3.up*size.y*.5f,p[0,j],p[0,k],Tint(metal,.77f));
            }
        }

        static Color32 Tint(Color32 p,float gain)
        {
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(p.r*gain),0,255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(p.g*gain),0,255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(p.b*gain),0,255),p.a);
        }

        public void Stitch(Vector3 a,Vector3 b,float width,Color32 ink)
        {
            Vector3 axis=Vector3.Cross((b-a).normalized,Vector3.forward)*width*.5f;
            if(axis.sqrMagnitude<1e-8f)axis=Vector3.right*width*.5f;
            Face(a-axis,b-axis,b+axis,ink);Face(a-axis,b+axis,a+axis,ink);
        }
    }

    Transform WalkerJoint(Transform parent,string title,Vector3 local)
    {
        var node=new GameObject(title);
        node.layer=parent.gameObject.layer;
        node.transform.SetParent(parent,false);
        node.transform.localPosition=local;
        return node.transform;
    }

    Mesh WalkerDraw(Transform joint,string title,WalkerFaces form)
    {
        var mesh=new Mesh {name=title};
        mesh.SetVertices(form.v);mesh.SetColors(form.c);mesh.SetTriangles(form.tri,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        WalkerMount(joint,mesh);
        return mesh;
    }

    void WalkerMount(Transform joint,Mesh mesh)
    {
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial=walkerPigment;
        walkerMeshes.Add(mesh);
    }

    void BuildAeloriaPlayer3D(Transform root)
    {
        var shader=Resources.Load<Shader>("AeloriaGothicPlayer");
        if(!shader||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader)shader=Shader.Find("Universal Render Pipeline/Lit");
        walkerPigment=new Material(shader){name="Tether-Walker / steel, velvet and tarnish"};
        if(walkerPigment.HasProperty("_Kind"))walkerPigment.SetFloat("_Kind",10f);
        if(walkerPigment.HasProperty("_BaseColor"))walkerPigment.SetColor("_BaseColor",walkerSteel);
        var v=walkerVisual=new WalkerVisual{root=root};
        v.pelvis=WalkerJoint(root,"Sash above the armored skirts",Vector3.up*.94f);
        v.chest=WalkerJoint(v.pelvis,"Articulated rib plates",new Vector3(0,.19f,0));
        v.head=WalkerJoint(v.chest,"Hood and iron half-visor",new Vector3(0,.48f,.008f));
        var f=new WalkerFaces();
        f.Plates(new Vector3(0,-.005f,.02f),new Vector3(.39f,.35f,.30f),walkerLeather,walkerBlack,.82f,1.02f);
        f.Plates(new Vector3(0,.063f,.016f),new Vector3(.433f,.112f,.329f),walkerCloth,walkerWine,1.04f,1.0f);
        f.Plates(new Vector3(.031f,.070f,.173f),new Vector3(.084f,.070f,.030f),walkerGold,walkerWorn);
        for(int i=-2;i<=2;i++){
            float a=Mathf.Abs(i);
            f.Plates(new Vector3(i*.078f,-.107f-a*.019f,.143f-a*.022f),new Vector3(.093f,.267f-a*.033f,.083f),
                i==1?walkerCloth:walkerSteel,i==1?walkerWine:walkerCold,.82f,1,i*.04f);
        }
        WalkerDraw(v.pelvis,"Sash and asymmetric tassets",f);
        f=new WalkerFaces();
        f.Plates(new Vector3(0,.146f,0),new Vector3(.48f,.49f,.346f),walkerBlack,walkerLeather,1,.78f);
        f.Plates(new Vector3(0,.25f,.067f),new Vector3(.548f,.326f,.30f),walkerSteel,walkerCold,1,.78f);
        f.Plates(new Vector3(0,.264f,.202f),new Vector3(.078f,.216f,.087f),walkerCold,walkerWorn,1,.64f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                f.Plates(new Vector3(s*(.101f+j*.023f),.040f+j*.058f,.180f),new Vector3(.223f,.056f,.063f),
                    j==2?walkerCold:walkerSteel,walkerWorn,.84f,.94f,s*.16f);
            }
            f.Stitch(new Vector3(s*.166f,.344f,.206f),new Vector3(s*.031f,.262f,.242f),.018f,walkerWorn);
        }
        f.Plates(new Vector3(-.009f,.403f,.003f),new Vector3(.447f,.146f,.39f),walkerCloth,walkerWine,1.04f,.85f,.19f);
        f.Plates(new Vector3(-.106f,.386f,.148f),new Vector3(.248f,.072f,.177f),walkerWine,walkerThread,1,.85f,.32f);
        f.Stitch(new Vector3(.166f,.36f,.209f),new Vector3(.033f,.155f,.212f),.032f,walkerLeather);
        WalkerDraw(v.chest,"Brushed blue-black breastplate",f);

        f=new WalkerFaces();
        f.Plates(new Vector3(0,.098f,0),new Vector3(.284f,.315f,.339f),walkerBlack,walkerSteel,.67f,.93f,-.10f);
        f.Plates(new Vector3(0,.096f,.114f),new Vector3(.188f,.193f,.116f),walkerHide,walkerLeather,.84f,.68f);
        f.Plates(new Vector3(0,.163f,.13f),new Vector3(.246f,.080f,.153f),walkerSteel,walkerCold,.88f,1.04f);
        f.Plates(new Vector3(-.005f,.025f,.126f),new Vector3(.238f,.100f,.161f),walkerCloth,walkerWine,.81f,.66f);
        for(int s=-1;s<=1;s+=2){
            f.Plates(new Vector3(s*.103f,.104f,.088f),new Vector3(.069f,.157f,.146f),walkerSteel,walkerCold,1,.54f,s*.35f);
            var a=new Vector3(s*.091f,.125f,.177f);var b=new Vector3(s*.031f,.118f,.183f);
            f.Stitch(a,b,.022f,walkerBlack);
            f.Stitch(Vector3.Lerp(a,b,.28f)+Vector3.forward*.003f,Vector3.Lerp(a,b,.56f)+Vector3.forward*.003f,.010f,walkerSilver);
        }
        // A single rear-swept spine gives the hood an unmistakable outline from the playing camera.
        Vector3 peak=new Vector3(-.049f,.392f,-.111f);
        Vector3 fore=new Vector3(-.018f,.219f,.103f),aft=new Vector3(-.075f,.217f,-.158f);
        Vector3 rib=new Vector3(.031f,.238f,-.038f),shadeRib=new Vector3(-.093f,.229f,-.044f);
        f.Face(fore,peak,rib,walkerSteel);f.Face(rib,peak,aft,walkerCold);
        f.Face(aft,peak,shadeRib,walkerBlack);f.Face(shadeRib,peak,fore,walkerSteel);
        var snag=new Vector3(-.051f,.362f,-.093f);
        f.Face(rib,snag,peak,walkerWorn);
        WalkerDraw(v.head,"Swept iron crest and narrow weathered face",f);
        BuildWalkerLimbs(v);
        BuildWalkerCloth(v);
        AnimateAeloriaPlayer3D(1f/60f,0f,true);
    }

    void BuildWalkerLimbs(WalkerVisual v)
    {
        for(int i=0;i<2;i++){
            int s=2*i-1;
            v.shoulder[i]=WalkerJoint(v.chest,i==0?"Left shoulder":"Casting shoulder",new Vector3(s*.279f,.268f,0));
            v.elbow[i]=WalkerJoint(v.shoulder[i],"Layered elbow cup",new Vector3(0,-.286f,.007f));
            v.hand[i]=WalkerJoint(v.elbow[i],"Articulated tether glove",new Vector3(0,-.265f,.022f));
            var f=new WalkerFaces();
            f.Plates(new Vector3(0,-.130f,0),new Vector3(.166f,.299f,.175f),walkerLeather,walkerSteel,.88f,.83f);
            float high=i==0?1.23f:1f;
            f.Plates(new Vector3(s*.019f,-.018f,0),new Vector3(.246f,.187f*high,.286f),walkerSteel,walkerCold,.88f,.77f,s*.24f);
            f.Plates(new Vector3(s*.028f,-.095f,.006f),new Vector3(.236f,.077f,.271f),walkerBlack,walkerCold,1,.90f,s*.12f);
            f.Plates(new Vector3(s*.040f,-.154f,.010f),new Vector3(.176f,.064f,.226f),walkerSteel,walkerWorn,.83f,.85f,s*.17f);
            WalkerDraw(v.shoulder[i],"Triple shoulder lamellae",f);
            f=new WalkerFaces();
            f.Plates(new Vector3(0,-.122f,0),new Vector3(.145f,.284f,.161f),walkerSteel,walkerCold,1,.70f);
            f.Plates(new Vector3(0,0,.003f),new Vector3(.159f,.102f,.154f),walkerCold,walkerWorn,1,.86f);
            f.Plates(new Vector3(0,-.179f,.013f),new Vector3(.156f,.065f,.167f),walkerLeather,walkerBlack,1,.88f,.24f*s);
            WalkerDraw(v.elbow[i],"Joint cup and cast vambrace",f);
            f=new WalkerFaces();
            f.Plates(new Vector3(0,-.042f,.008f),new Vector3(.127f,.144f,.133f),walkerLeather,walkerSteel,.85f,.73f);
            f.Plates(new Vector3(.013f*s,-.067f,.055f),new Vector3(.121f,.065f,.069f),walkerSteel,walkerCold,1,.87f);
            WalkerDraw(v.hand[i],"Knuckled half-glove",f);

            v.thigh[i]=WalkerJoint(v.root,"Thigh pivot",Vector3.zero);
            v.shin[i]=WalkerJoint(v.root,"Knee pivot",Vector3.zero);
            v.foot[i]=WalkerJoint(v.root,"Ankle pivot",Vector3.zero);
            f=new WalkerFaces();
            f.Plates(new Vector3(0,-.21f,0),new Vector3(.195f,.457f,.209f),walkerLeather,walkerSteel,1,.77f);
            f.Plates(new Vector3(s*.026f,-.185f,.081f),new Vector3(.174f,.361f,.104f),walkerSteel,walkerCold,1,.78f,s*.13f);
            WalkerDraw(v.thigh[i],"Thigh armor and quiet leather",f);
            f=new WalkerFaces();
            f.Plates(new Vector3(0,-.225f,0),new Vector3(.169f,.445f,.191f),walkerBlack,walkerSteel,.94f,.68f);
            f.Plates(new Vector3(0,-.217f,.087f),new Vector3(.151f,.398f,.104f),walkerSteel,walkerCold,.96f,.62f,s*.12f);
            f.Plates(new Vector3(0,-.031f,.074f),new Vector3(.201f,.137f,.142f),walkerCold,walkerWorn,.77f,.81f,s*.18f);
            WalkerDraw(v.shin[i],"Knee shell and tapered greave",f);
            f=new WalkerFaces();
            f.Plates(new Vector3(0,-.047f,.061f),new Vector3(.182f,.136f,.306f),walkerLeather,walkerSteel,.83f,1);
            f.Plates(new Vector3(0,-.034f,.147f),new Vector3(.171f,.103f,.124f),walkerSteel,walkerCold,1,.90f);
            f.Plates(new Vector3(0,-.102f,.061f),new Vector3(.188f,.037f,.308f),walkerBlack,walkerLeather);
            WalkerDraw(v.foot[i],"Scuffed pointed iron boot",f);
        }
        v.focus=WalkerJoint(v.hand[1],"The bronze and glass Tether",new Vector3(.010f,-.055f,.065f));
        var shaft=WalkerJoint(v.focus,"Scarred Tether staff",Vector3.zero);
        // The long instrument follows the hand, not the world-facing combat direction.
        shaft.localRotation=Quaternion.Euler(89f,0f,0f);
        var g=new WalkerFaces();
        g.Plates(new Vector3(0,.026f,0),new Vector3(.057f,.529f,.066f),walkerLeather,walkerSteel,1,.95f);
        for(int i=0;i<4;i++)g.Plates(new Vector3(0,-.117f+i*.05f,0),new Vector3(.070f,.023f,.065f),walkerBlack,walkerGold);
        g.Plates(new Vector3(0,.297f,0),new Vector3(.30f,.077f,.106f),walkerGold,walkerWorn,.88f,.74f);
        var h1=new Vector3(-.113f,.319f,.005f);var h2=new Vector3(.098f,.319f,.005f);
        var b1=new Vector3(-.083f,.908f,.004f);var b2=new Vector3(.149f,.822f,.004f);
        var tip=new Vector3(.041f,1.042f,.006f);
        var m1=new Vector3(-.013f,.319f,.049f);var m2=new Vector3(.026f,.895f,.038f);
        var r1=m1-new Vector3(0,0,.093f);var r2=m2-new Vector3(0,0,.073f);
        g.Face(h1,m1,b1,walkerCold);g.Face(b1,m1,m2,walkerSteel);g.Face(b1,m2,tip,walkerWorn);
        g.Face(m1,h2,b2,walkerCold);g.Face(m1,b2,m2,walkerSteel);g.Face(m2,b2,tip,walkerCold);
        g.Face(b1,r1,h1,walkerSteel);g.Face(r2,r1,b1,walkerCold);g.Face(tip,r2,b1,walkerCold);
        g.Face(b2,h2,r1,walkerSteel);g.Face(r2,b2,r1,walkerCold);g.Face(tip,b2,r2,walkerWorn);
        g.Stitch(Vector3.Lerp(h1,b1,.49f),Vector3.Lerp(h1,b1,.75f),.015f,walkerWorn);
        g.Plates(new Vector3(.013f,.383f,.052f),new Vector3(.058f,.077f,.021f),walkerSilver,walkerCold,.83f,.61f);
        WalkerDraw(shaft,"Worn broad blade with small Tether stone",g);
    }

    const int walkerClothRows=10,walkerClothCols=11,walkerScarfRows=10;
    Mesh WalkerTextile(Transform joint,string name,int rows,int cols,out Vector3[] verts,bool ribbon)
    {
        int num=rows*cols;verts=new Vector3[num];
        var colors=new Color32[num];var uv=new Vector2[num];var tris=new int[(rows-1)*(cols-1)*6];
        int index=0;
        for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
            int at=j*cols+i;
            uv[at]=new Vector2(i/(float)(cols-1),j/(float)(rows-1));
            float edge=i==0||i==cols-1?.52f:.14f;
            float band=ribbon?(i==0?.29f:.51f):.25f+.34f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(i*1.67f+.07f*j)),2);
            colors[at]=(Color32)Color.Lerp(Color.Lerp(walkerBlack,walkerWine,band),walkerThread,
                edge*(1f-uv[at].y*.22f));
            if(j==rows-1||i==cols-1)continue;
            tris[index++]=at;tris[index++]=at+1;tris[index++]=at+cols;
            tris[index++]=at+1;tris[index++]=at+cols+1;tris[index++]=at+cols;
        }
        var mesh=new Mesh{name=name};
        mesh.MarkDynamic();mesh.vertices=verts;mesh.colors32=colors;mesh.uv=uv;mesh.triangles=tris;
        WalkerMount(joint,mesh);
        return mesh;
    }

    void BuildWalkerCloth(WalkerVisual v)
    {
        v.capeRoot=WalkerJoint(v.chest,"Canted torn mantle",new Vector3(-.032f,.36f,-.14f));
        v.cape=WalkerTextile(v.capeRoot,"Pleated black-wine wool",walkerClothRows,walkerClothCols,out v.capeVertices,false);
        var scarf=WalkerJoint(v.chest,"Long frayed shoulder scarf",new Vector3(-.235f,.381f,-.043f));
        v.scarf=WalkerTextile(scarf,"Folded scarf strip",walkerScarfRows,3,out v.scarfVertices,true);
    }

    static readonly float[] walkerHem={.68f,.87f,1f,.85f,.95f,1.05f,.94f,.70f,.88f,.73f,.55f};
    static void PoseWalkerCloth(WalkerVisual v,float clock,float trail,float attackWhip)
    {
        for(int j=0;j<walkerClothRows;j++)for(int i=0;i<walkerClothCols;i++){
            float u=i/(walkerClothCols-1f),y=j/(walkerClothRows-1f),w=u-.50f;
            float fold=Mathf.Cos((u*3.40f+y*.24f)*Mathf.PI*2f);
            float lag=Mathf.Sin(clock*4.6f-y*5.7f+u*3.3f);
            v.capeVertices[j*walkerClothCols+i]=new Vector3(
                w*Mathf.Lerp(.61f,.88f,y)-y*y*(.115f+lag*.072f+attackWhip*.20f),
                -.013f-y*1.205f+(1-walkerHem[i])*Mathf.Pow(y,5)+trail*y*y*.37f,
                -.015f-y*.28f+(fold*.043f-lag*.035f)*(.24f+.76f*y)-trail*y*(.30f+y*.28f));
        }
        for(int j=0;j<walkerScarfRows;j++)for(int i=0;i<3;i++){
            float y=j/(walkerScarfRows-1f), w=(i-1)*(.055f-y*.027f);
            float lag=Mathf.Sin(clock*5f-y*6.2f);
            v.scarfVertices[j*3+i]=new Vector3(-.146f*y+w+.074f*lag*y-.13f*attackWhip*y,
                -.55f*y+trail*y*.31f+.055f*y*lag+((j>=8&&i==2)?.044f*y:0f),
                -.79f*y-trail*y*.29f-w*.40f+.064f*lag*y);
        }
        v.cape.vertices=v.capeVertices;v.cape.RecalculateNormals();v.cape.RecalculateBounds();
        v.scarf.vertices=v.scarfVertices;v.scarf.RecalculateNormals();v.scarf.RecalculateBounds();
    }

    static void PoseWalkerLeg(WalkerVisual v,int side,Vector3 hip,Vector3 ankle,float footPitch)
    {
        const float upper=.456f,lower=.445f;
        Vector3 delta=ankle-hip;
        Vector3 line=delta.normalized;
        float dist=Mathf.Clamp(delta.magnitude,.075f,upper+lower-.001f);
        ankle=hip+line*dist;
        float a=(upper*upper-lower*lower+dist*dist)/(2*dist);
        var knee=hip+line*a+Vector3.ProjectOnPlane(Vector3.forward,line).normalized*
            Mathf.Sqrt(Mathf.Max(0,upper*upper-a*a));
        v.thigh[side].localPosition=hip;v.thigh[side].localRotation=Quaternion.FromToRotation(Vector3.down,knee-hip);
        v.shin[side].localPosition=knee;v.shin[side].localRotation=Quaternion.FromToRotation(Vector3.down,ankle-knee);
        v.foot[side].localPosition=ankle;v.foot[side].localRotation=Quaternion.Euler(footPitch,(side*2-1)*5f,0);
    }

    void AnimateAeloriaPlayer3D(float dt,float speed,bool grounded)
    {
        var v=walkerVisual;if(v==null||!v.root)return;
        float skidding=Mathf.Clamp01(dodge/.34f),hurt=dodge>0?0:Mathf.Clamp01((blink-.27f)/.15f);
        float gait=Mathf.Clamp01(speed/3.8f)*(grounded?1f:.20f)*(1-skidding*.87f);
        v.weight=Mathf.Lerp(v.weight,gait,1-Mathf.Exp(-dt*13f));
        v.surge=Mathf.Lerp(v.surge,Mathf.Clamp01(speed/5.6f),1-Mathf.Exp(-dt*6.5f));
        v.step=Mathf.Repeat(v.step+dt*(.05f+Mathf.Min(speed,5.5f)*.47f),1f);
        float phase=v.step*Mathf.PI*2, cycle=Mathf.Sin(phase),coil=0,lash=0;
        bool channel=pendingMagic!=AeloriaEcho.Magic.Unmarked;
        if(attack>0){
            float u=Mathf.Clamp01(1-attack/(channel?.62f:MeleeSwingDuration));
            coil=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.30f,u))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.47f,u)));
            lash=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.55f,u))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,u)));
        }
        float low=.082f*skidding+.034f*coil+.034f*hurt;
        v.pelvis.localPosition=new Vector3(cycle*.022f*v.weight,.984f-v.weight*.051f-Mathf.Cos(phase*2f)*.029f*v.weight-low,-.045f*coil);
        v.pelvis.localRotation=Quaternion.Euler(3f+7f*v.surge+21f*skidding+5f*hurt,
            cycle*5f*v.weight+coil*14f-lash*16f,cycle*3f*v.weight);
        v.chest.localRotation=Quaternion.Euler(-2f+3f*v.surge+9f*lash-11f*hurt,cycle*-7f*v.weight+18f*coil-31f*lash,7f*coil-6f*lash);
        v.head.localRotation=Quaternion.Euler(-3f-11f*skidding-7f*lash,cycle*4f*v.weight-12f*coil+5f*lash,-2f*cycle*v.weight);
        for(int i=0;i<2;i++){
            int s=i*2-1;
            float u=Mathf.Repeat(v.step+i*.5f,1f),footZ,lift,shoe;
            if(u<=.59f){footZ=Mathf.Lerp(.40f,-.42f,u/.59f);lift=0f;shoe=Mathf.Lerp(-10f,14f,Mathf.InverseLerp(.37f,.59f,u));}
            else{
                float ease=Mathf.InverseLerp(.59f,1f,u);
                footZ=Mathf.SmoothStep(-.42f,.40f,ease);lift=Mathf.Sin(ease*Mathf.PI)*(.152f+.052f*v.surge);
                shoe=Mathf.Lerp(17f,-17f,ease);
            }
            var hip=v.pelvis.localPosition+v.pelvis.localRotation*new Vector3(s*.132f,0,0);
            var ankle=new Vector3(s*(.153f+skidding*.038f),.120f+lift*v.weight+(!grounded?.13f:0f),footZ*v.weight-.20f*skidding+s*.09f*coil);
            PoseWalkerLeg(v,i,hip,ankle,shoe*v.weight);
            float arm=cycle*s*25f*v.weight;
            v.shoulder[i].localRotation=Quaternion.Euler(arm-19f*skidding+(i==1?-58f*coil-77f*lash:-21f*lash),
                i==1?14f+52f*coil-64f*lash:-10f-33f*lash,s*(8f+13f*skidding+9f*lash));
            v.elbow[i].localRotation=Quaternion.Euler(-22f-17f*v.weight+(i==1?-57f*coil+17f*lash:-12f*lash),s*4f,0);
            v.hand[i].localRotation=Quaternion.Euler(i==1?-8f+22f*coil-30f*lash:3f,0,3f*s);
        }
        v.focus.localRotation=Quaternion.Euler(11f-21f*lash,65f*coil-39f*lash,11f);
        PoseWalkerCloth(v,combatClock,.72f*v.surge+.70f*skidding,lash-coil*.37f);
        PoseDashMotion3D(v);
        PoseSwordChoreography3D();
    }

    void DisposeAeloriaPlayerArt3D()
    {
        foreach(var mesh in walkerMeshes)if(mesh)Destroy(mesh);
        if(walkerPigment)Destroy(walkerPigment);
        walkerMeshes.Clear();walkerVisual=null;
    }
 }
}
