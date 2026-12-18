using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int WChar=0,WBasalt=1,WSlate=2,WEdge=3,WAsh=4,WMortar=5,WRoot=6,WBark=7,
        WBrass=8,WCloth=9,WHem=10,WAmber=11,WHot=12,WViolet=13,WStarlight=14,WHalo=15,WMoss=16,WPatina=17,WMarrow=18,WCoal=19;
    static readonly int[] wardInk={
        0x171923,0x2c2e3e,0x45475a,0x66667b,0x8f8a97,0x212133,0x3c303a,0x655052,
        0x97724e,0x522438,0x893c4d,0xffa542,0xffdd8a,0x9672fb,0xe3c7ff,0xbf9058,0x25332d,0x748753,0xf0daa3,0x0a0a12
    };
    sealed class WardVisualPart {
        public Mesh mesh;
        public Material[] paint;
    }
    readonly Dictionary<string,WardVisualPart> wardVisualMeshes=new();
    readonly Material[] wardPaint=new Material[wardInk.Length];
    readonly Transform[] wardElbows=new Transform[2],wardAnkles=new Transform[2];
    Transform wardAmberKeystone,wardWarmEyes,wardVioletEyes,wardReliquaryHalo,wardAshMantle;

    Material WardRelicPigment(int id){
        if(wardPaint[id])return wardPaint[id];
        int hex=wardInk[id];
        var color=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        if(id>=WAmber&&id<=WHalo)return wardPaint[id]=ActorPaint(color,true);
        var shader=Resources.Load<Shader>("AeloriaWeatheredWorld");
        if(!shader||!shader.isSupported)return wardPaint[id]=ActorPaint(color,false);
        var m=new Material(shader){name="Rootwarden engraved basalt / "+id};
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Surface",id==WRoot||id==WBark?1:4);
        m.SetFloat("_Cull",(float)CullMode.Off);
        solvathResources.Add(m);
        return wardPaint[id]=m;
    }

    void WardRelicPiece(Transform anchor,string name,Action<SolvathMesh> shape){
        if(!wardVisualMeshes.TryGetValue(name,out var part)||!part.mesh){
            var batch=new SolvathMesh();
            shape(batch);
            var mesh=new Mesh{name=name};
            Material[] paint;
            if(PolishRelic(batch,mesh,name))paint=new[]{relicEnamel};
            else{
                mesh.SetVertices(batch.vertices);mesh.subMeshCount=batch.faces.Count;
                paint=new Material[batch.faces.Count];int i=0;
                foreach(var group in batch.faces){
                    mesh.SetTriangles(group.Value,i,false);
                    paint[i++]=WardRelicPigment(group.Key);
                }
                mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            solvathResources.Add(mesh);
            part=new WardVisualPart{mesh=mesh,paint=paint};wardVisualMeshes[name]=part;
        }
        var piece=WardPivot(anchor,name,Vector3.zero).gameObject;
        piece.AddComponent<MeshFilter>().sharedMesh=part.mesh;
        var renderer=piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=part.paint;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    static void WardMasonry(SolvathMesh m,int face,int rim,int dark,Vector3 at,Vector3 sz,float yaw=0,float tilt=0){
        int first=m.vertices.Count;
        Plate(m,Vector3.zero,sz*.58f,dark,face);
        var q=WardR(yaw,tilt);
        for(int k=first;k<m.vertices.Count;k++)m.vertices[k]=at+q*m.vertices[k];
    }

    static void WardFace(SolvathMesh m,int ink,float z,params Vector2[] outline){
        for(int i=1;i<outline.Length-1;i++){
            var a=new Vector3(outline[0].x,outline[0].y,z);
            var b=new Vector3(outline[i].x,outline[i].y,z);
            var c=new Vector3(outline[i+1].x,outline[i+1].y,z);
            m.Face(ink,a,b,c);m.Face(ink,a,c,b);
        }
    }

    static void WardJoined(SolvathMesh m,int shadow,int shine,float large,float small,params Vector3[] xyz){
        int last=xyz.Length-1;
        for(int i=0;i<last;i++){
            // Gradient through overlapping short forms makes every curve touch at the joints.
            float a=Mathf.Lerp(large,small,(float)i/last),b=Mathf.Lerp(large,small,(float)(i+1)/last);
            var join=(xyz[i+1]-xyz[i]).normalized*.018f;
            m.Tube(shadow,shine,xyz[i]-Join(i),xyz[i+1]+Join(last-1-i),a,b,7);
            Vector3 Join(int n)=>n!=0?join:Vector3.zero;
        }
    }

    void BuildWardRelicRig(Transform shell){
        wardChest=WardPivot(shell,"Rootwarden / vault torso",new(0,2.05f,0));
        wardBoss.rig=wardChest;
        shell.localScale=Vector3.Scale(shell.localScale,new Vector3(.49f,.78f,.55f));
        WardRelicPiece(wardChest,"Rootwarden / funeral wraps",m=>{
            Shroud(m,new Vector3(0,.92f,-.51f),1.44f,2.77f,.72f,WChar,WMortar);
            Shroud(m,new Vector3(0,-.12f,.69f),.79f,1.86f,-.19f,WChar,WBasalt);
        });
        WardRelicPiece(shell,"Rootwarden / cryptstone pelvis",m=>{
            WardMasonry(m,WBasalt,WSlate,WChar,new(0,1.57f,-.07f),new(1.54f,.79f,1.19f));
            WardMasonry(m,WSlate,WEdge,WMortar,new(0,1.37f,.43f),new(.74f,.49f,.32f),0,-1);
        });
        WardRelicPiece(wardChest,"Rootwarden / chiseled rib vault",m=>{
            WardMasonry(m,WBasalt,WSlate,WChar,new(0,.06f,-.04f),new(2.07f,1.91f,1.57f));
            WardMasonry(m,WSlate,WEdge,WBasalt,new(0,.65f,.04f),new(2.39f,.53f,1.68f));
            WardMasonry(m,WMortar,WBasalt,WChar,new(0,.16f,.72f),new(1.19f,1.21f,.38f));
            WardMasonry(m,WSlate,WEdge,WChar,new(0,-.55f,.48f),new(1.50f,.53f,.86f));
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<3;i++){
                    float y=.50f-i*.30f,reach=1.07f-i*.10f;
                    WardMasonry(m,i==1?WSlate:WBasalt,WEdge,WMortar,new(s*reach,y+.11f,.68f),new(.40f,.35f,.53f),s*8,-s*8);
                    WardJoined(m,WSlate,WEdge,.161f,.119f,new(s*reach,y+.08f,.79f),new(s*(reach-.14f),y-.04f,.95f),
                        new(s*.57f,y-.11f,1.01f),new(s*.38f,y-.20f,.98f));
                    m.Box(WAsh,new(s*.66f,y-.017f,1.021f),new(.17f,.023f,.012f),WardR(0,s*6));
                }
                WardJoined(m,WRoot,WBark,.23f,.046f,new(s*.90f,.94f,-.52f),new(s*.88f,.57f,.44f),
                    new(s*1.19f,.17f,.67f),new(s*.78f,-.33f,.88f),new(s*.4f,-.68f,.84f),new(s*.13f,-.91f,.56f));
                WardJoined(m,WMortar,WBark,.075f,.014f,new(s*.95f,.37f,.90f),
                    new(s*.76f,.26f,1.015f),new(s*.90f,.09f,.945f),new(s*.59f,-.11f,1.01f));
            }
            WardMasonry(m,WBrass,WAsh,WRoot,new(0,.21f,.904f),new(.64f,.82f,.26f),0,45);
            WardMasonry(m,WChar,WBrass,WMortar,new(0,.21f,1.046f),new(.50f,.65f,.14f),0,45);
            WardJoined(m,WRoot,WBark,.19f,.032f,new(0,-.19f,-.80f),new(-.39f,.33f,-.85f),new(.14f,.94f,-.83f),new(.42f,1.25f,-.40f));
        });
        wardAmberKeystone=WardPivot(wardChest,"Rootwarden / banked amber",Vector3.zero);
        WardRelicPiece(wardAmberKeystone,"Rootwarden / translucent amber stitches",m=>{
            WardJoined(m,WAmber,WHot,.033f,.014f,new(-.14f,.57f,1.12f),new(.01f,.35f,1.147f),new(-.08f,.26f,1.147f),
                new(.10f,.15f,1.147f),new(.026f,-.10f,1.13f));
            for(int s=-1;s<=1;s+=2)WardJoined(m,WBrass,WAmber,.024f,.009f,new(s*.30f,.19f,1.076f),
                new(s*.49f,.22f,1.027f),new(s*.66f,.12f,1.031f),new(s*.83f,.11f,.978f));
        });
        wardFracture=WardPivot(wardChest,"Rootwarden / violet fissure under the keystone",new(0,.21f,1.115f));
        WardRelicPiece(wardFracture,"Rootwarden / split key and exposed violet lattice",m=>{
            WardFace(m,WMortar,.016f,new(-.19f,.37f),new(-.04f,.16f),new(.17f,.12f),new(.12f,-.05f),
                new(.21f,-.33f),new(-.03f,-.24f),new(-.14f,-.07f),new(-.10f,.04f));
            WardJoined(m,WViolet,WStarlight,.054f,.023f,new(-.14f,.36f,.029f),new(-.027f,.16f,.046f),
                new(.12f,.10f,.05f),new(.027f,-.09f,.069f),new(.13f,-.32f,.047f));
            for(int s=-1;s<=1;s+=2)for(int k=0;k<2;k++){
                float h=k==0?.25f:-.36f;
                WardJoined(m,WViolet,WStarlight,k==0?.045f:.028f,.009f,new(0,0,.042f),new(s*.26f,h*.33f,.025f),
                    new(s*.39f,h*.62f,-.013f),new(s*.62f,h,-.073f),new(s*.91f,h-.06f,-.29f));
            }
        });
        wardFracture.gameObject.SetActive(false);
        wardJaw=WardPivot(wardChest,"Rootwarden / carved reliquary visor",new(0,1.01f,.055f));
        WardRelicPiece(wardJaw,"Rootwarden / chained surveyor",m=>{
            var peak=new Vector3(0,2.44f,-.06f);
            for(int side=0;side<4;side++){
                var q=Quaternion.Euler(0,side*90,0);
                var x=q*new Vector3(-1.05f,-.19f,1.05f);
                var y=q*new Vector3(1.05f,-.19f,1.05f);
                m.Face(side%2==0?WSlate:WChar,x,y,peak);
                m.Tube(WChar,WBrass,x,y,.066f,.066f);
                m.Tube(WChar,WEdge,x,peak,.05f,.018f);
                for(int j=1;j<=5;j++){
                    var a=Vector3.Lerp(x,y,j/6f);
                    m.Tube(WBasalt,WEdge,a,Vector3.Lerp(a,peak,.72f),.014f,.008f,4);
                }
            }
            Plate(m,new(0,.53f,.79f),new(.414f,.414f,.31f),WCoal,WChar);
            Filigree(m,WBrass,new Vector3(0,.53f,.91f),.435f,.044f);
        });
        wardWarmEyes=WardPivot(wardJaw,"Rootwarden / ember eyes",Vector3.zero);
        wardVioletEyes=WardPivot(wardJaw,"Rootwarden / violet eyes",Vector3.zero);
        void Eyes(Transform parent,string key,int edge,int light)=>WardRelicPiece(parent,key,m=>{
            Plate(m,new(0,.53f,1.065f),new(.227f,.235f,.084f),edge,light);
            Plate(m,new(0,.53f,1.145f),new(.045f,.17f,.018f),WCoal,WCoal);
        });
        Eyes(wardWarmEyes,"Rootwarden / lit amber eye slits",WAmber,WHot);
        Eyes(wardVioletEyes,"Rootwarden / lit violet eye slits",WViolet,WStarlight);
        wardVioletEyes.gameObject.SetActive(false);
        wardReliquaryHalo=WardPivot(wardJaw,"Rootwarden / broken brass aureole",new(0,.63f,-.55f));
        WardRelicPiece(wardReliquaryHalo,"Rootwarden / quartered funerary aureole",m=>{
            const int segments=40;
            for(int i=0;i<segments;i++){
                if(i%10 is 0 or 1||i==27)continue;
                float a=i*360f/segments,b=(i+1)*360f/segments;
                Vector3 On(float angle,float radius,float z)=>new(Mathf.Sin(angle*Mathf.Deg2Rad)*radius,Mathf.Cos(angle*Mathf.Deg2Rad)*radius,z);
                Vector3 A=On(a,1.01f,0),B=On(b,1.01f,0),C=On(b,1.12f,0),D=On(a,1.12f,0);
                m.Quad(WBrass,A,B,C,D);m.Quad(WBrass,D,C,B,A);
                m.Tube(i%8==3?WHot:WHalo,WHalo,On(a,1.115f,.024f),On(b,1.115f,.024f),.017f,.017f,5);
                if(i%4==1||i%4==3)m.Tube(WBrass,WHalo,On(a,1.10f,0),On(a,1.245f,0),.025f,.009f,5);
            }
        });
        wardAshMantle=WardPivot(wardChest,"Rootwarden / ruined crimson votive cloth",new(0,.72f,-.61f));
        WardRelicPiece(wardAshMantle,"Rootwarden / stone-snagged oxblood mantle",m=>{
            for(int i=0;i<5;i++){
                float x=(i-2)*.255f,slip=.12f+i*.025f,rag=-1.29f-(i%3)*.14f;
                Vector3 a=new(x,.018f,-.056f),b=new(x+.255f,.018f,-.043f),c=new(x+.27f,rag*.43f,-.17f-slip),
                    d=new(x-.07f,rag*.45f,-.19f-slip),e=new(x+.028f,rag,-.235f-slip),f=new(x-.087f,rag*.83f,-.25f-slip);
                m.Quad(i%2==0?WHem:WCloth,a,b,c,d);m.Quad(WHem,d,c,e,f);
                m.Quad(i%2==0?WHem:WCloth,d,c,b,a);m.Quad(WHem,f,e,c,d);
            }
        });
        for(int i=0;i<2;i++)BuildWardRelicLimb(shell,i);
    }

    void BuildWardRelicLimb(Transform shell,int i){
        float s=i==0?-1:1;
        wardLegs[i]=WardPivot(shell,"Rootwarden / buttress hip "+i,new(s*.63f,1.54f,-.12f));
        WardRelicPiece(wardLegs[i],"Rootwarden / keyed greave "+i,m=>{
            WardMasonry(m,WBasalt,WSlate,WChar,new(0,-.31f,.018f),new(.88f,.89f,.86f),s*4,s*3);
            WardMasonry(m,WSlate,WEdge,WBasalt,new(s*.07f,-.62f,.29f),new(.88f,.49f,.70f),s*5,s*4);
            WardMasonry(m,WBasalt,WEdge,WMortar,new(s*.10f,-.95f,.06f),new(.72f,.73f,.73f),s*4,-s*3);
            WardJoined(m,WRoot,WBark,.135f,.05f,new(-s*.31f,.12f,-.30f),new(-s*.22f,-.34f,.31f),
                new(s*.12f,-.80f,.46f),new(s*.10f,-1.37f,.19f));
            WardJoined(m,WBrass,WAmber,.023f,.01f,new(s*.20f,-.40f,.633f),new(s*.29f,-.56f,.641f),new(s*.12f,-.77f,.523f));
        });
        wardLegs[i].localScale=new Vector3(.58f,.94f,.68f);
        wardAnkles[i]=WardPivot(wardLegs[i],"Rootwarden / grounded ankle "+i,new(s*.10f,-1.29f,.10f));
        WardRelicPiece(wardAnkles[i],"Rootwarden / broad plinth foot "+i,m=>{
            WardMasonry(m,WBasalt,WEdge,WChar,new(0,-.108f,.21f),new(.93f,.37f,1.38f),s*7);
            WardMasonry(m,WSlate,WAsh,WBasalt,new(0,-.015f,.49f),new(.86f,.29f,.68f),s*7);
            for(int k=-1;k<=1;k++)WardMasonry(m,WBasalt,WEdge,WChar,new(k*.23f,-.097f,.785f),new(.215f,.24f,.38f),s*7);
        });
        wardShoulders[i]=WardPivot(wardChest,"Rootwarden / column shoulder "+i,new(s*1.065f,.53f,.01f));
        WardRelicPiece(wardShoulders[i],"Rootwarden / armored flying buttress "+i,m=>{
            WardMasonry(m,WBasalt,WEdge,WChar,new(s*.26f,.048f,-.06f),new(1.15f,1.06f,1.34f),s*6,s*9);
            WardMasonry(m,WSlate,WAsh,WBasalt,new(s*.19f,.32f,.07f),new(1.21f,.43f,1.36f),s*4,s*11);
            WardMasonry(m,WBasalt,WEdge,WMortar,new(s*.54f,.43f,-.15f),new(.52f,.68f,.82f),s*5,-s*17);
            WardMasonry(m,WSlate,WEdge,WBasalt,new(s*.22f,-.48f,.012f),new(.80f,.94f,.84f),s*4,-s*8);
            WardJoined(m,WRoot,WBark,.19f,.083f,new(s*.07f,.32f,-.67f),new(s*.67f,.17f,-.47f),new(s*.69f,-.29f,.03f),
                new(s*.45f,-.68f,.37f),new(s*.21f,-1.02f,.12f));
            WardJoined(m,WBrass,WAmber,.025f,.009f,new(s*.13f,.30f,.77f),new(s*.31f,.18f,.713f),new(s*.41f,.032f,.595f));
        });
        wardShoulders[i].localScale=new Vector3(.59f,1.11f,.62f);
        wardElbows[i]=WardPivot(wardShoulders[i],"Rootwarden / buried hinge "+i,new(s*.31f,-.87f,.115f));
        WardRelicPiece(wardElbows[i],"Rootwarden / rooted crushing hand "+i,m=>{
            for(int j=0;j<11;j++){
                var c=new Vector3(s*(.26f+.13f*j),-1.25f-.245f*j+.008f*j*j,.75f-.12f*j);
                if(j%2==0)Filigree(m,WEdge,c,.175f,.043f,10);
                else m.Tube(WChar,WBrass,c+Vector3.up*.21f,c-Vector3.up*.21f,.061f,.061f);
            }
            WardMasonry(m,WRoot,WBark,WChar,new(s*.054f,.012f,.038f),new(.71f,.54f,.79f),s*8);
            WardMasonry(m,WSlate,WEdge,WChar,new(s*.11f,-.46f,.115f),new(i==1?.95f:.83f,.95f,.94f),s*8,s*6);
            WardMasonry(m,WBasalt,WAsh,WMortar,new(s*.13f,-.81f,.20f),new(.99f,.65f,1.13f),s*9,s*2);
            WardMasonry(m,WBasalt,WEdge,WChar,new(s*.12f,-1.02f,.40f),new(.88f,.44f,.94f),s*5,s*4);
            for(int k=0;k<3;k++)WardMasonry(m,k==1?WSlate:WBasalt,WEdge,WChar,
                new(s*(.13f+(k-1)*.25f),-1.236f-k*.016f,.51f),new(.233f,.43f,.52f),s*4,s*4);
            WardMasonry(m,WBasalt,WEdge,WChar,new(-s*.38f,-.97f,.34f),new(.32f,.55f,.47f),s*11,-s*22);
            WardJoined(m,WRoot,WBark,.09f,.027f,new(s*.38f,-.31f,.52f),new(s*.42f,-.57f,.65f),new(s*.28f,-.85f,.73f),new(s*.37f,-1.22f,.74f));
        });
    }
 }
}
