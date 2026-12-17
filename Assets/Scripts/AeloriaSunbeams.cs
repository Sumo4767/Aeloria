using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    sealed class AeloriaSunbeam {
        public string Name;
        public Vector3 Origin,Direction,Center;
        public float Length;
        public bool Secondary,Civic;
        public float LastSun=-1;
        public MeshRenderer Air,Dust;
        public MeshFilter AirMesh;
        public Mesh[] Slices;
        public Color Tint;
        public Vector4 Aperture;
        public float Strength;
        public readonly MaterialPropertyBlock AirBlock=new();
    }
    readonly List<AeloriaSunbeam> aelSunbeams=new();
    Material aelSunAir,aelSunDust;
    GraphicsPreset aelSunPreset=(GraphicsPreset)(-1);

    void BuildAeloriaSunbeams(){
        var shader=Resources.Load<Shader>("AeloriaSunbeam");
        if(!shader||!shader.isSupported||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;

        aelSunAir=new Material(shader){name="Aeloria / local sunlit air"};
        aelSunDust=new Material(shader){name="Aeloria / sunbeam dust"};
        aelSunDust.EnableKeyword("AELORIA_SHAFT_DUST");
        aelSunDust.renderQueue=(int)RenderQueue.Transparent-39;
        solvathResources.Add(aelSunAir);solvathResources.Add(aelSunDust);

        var upland=new Vector3(.62f,-.51f,-.63f).normalized; // upper Solvath's existing daylight key
        var abbeyTurn=WildTurn(new Vector3(-123,0,453),new Vector3(-176,0,484));
        Vector3 Abbey(float x,float z,float rise){
            var p=AbbeyCourt+abbeyTurn*new Vector3(x,0,z);
            p.y=WildGround(p.x,p.z)+rise;
            return p;
        }
        BuildAeloriaShaft("Hollowbark / open vault",Abbey(-.37f,10.25f,5.6f),upland,11.65f,WildGround,
            new Vector4(.51f,.38f,1.10f,.72f),new Color(1f,.72f,.40f),.060f,false,173);
        BuildAeloriaShaft("Hollowbark / broken west tracery",Abbey(1.02f,10.9f,6.37f),upland,12.7f,WildGround,
            new Vector4(.25f,.27f,.73f,.55f),new Color(1f,.80f,.51f),.047f,true,181);

        var civic=new Vector3(.43f,-.40f,-.55f).normalized; // across the gate from Civic Sky's break in the clouds
        float CrownFloor(float x,float z)=>SolvathKingdomFloor(x-CivicOrigin.x,z-CivicOrigin.z);
        Vector3 Crown(float x,float z,float rise)=>CivicAt(x,z,SolvathKingdomFloor(x,z)+rise);
        BuildAeloriaShaft("Crown Keep / court opening",Crown(-2.07f,212.75f,4.88f),civic,10.3f,CrownFloor,
            new Vector4(.55f,.42f,1.22f,.79f),new Color(1f,.82f,.58f),.057f,false,217,true);
        BuildAeloriaShaft("Crown Keep / edge of the vault",Crown(-3.1f,213.2f,5.60f),civic,11.4f,CrownFloor,
            new Vector4(.23f,.24f,.72f,.55f),new Color(1f,.84f,.62f),.042f,true,241,true);

        if(FindReedwaterCanopyOpening(upland,out var gap,out var gapWidth)){
            BuildAeloriaShaft("Reedwater / copper canopy gap",gap,upland,12.6f,SolvathDescentTerrain,
                new Vector4(gapWidth,.28f,.90f,.66f),new Color(1f,.75f,.39f),.059f,false,313);
            BuildAeloriaShaft("Reedwater / split crown opening",gap+new Vector3(-.73f,.52f,-.07f),upland,13.6f,SolvathDescentTerrain,
                new Vector4(gapWidth*.59f,.22f,.65f,.50f),new Color(1f,.80f,.47f),.041f,true,337);
        }
    }

    bool FindReedwaterCanopyOpening(Vector3 direction,out Vector3 opening,out float width){
        // Use the actual deterministic copper trees, rather than pretending a wide-open path has a roof.
        var trees=new List<SolSprite>();
        foreach(var art in solSprites)
            if((art.art==16||art.art==17)&&art.height>5f&&art.at.x>48.5f&&art.at.x<120f&&art.at.z>479f&&art.at.z<539f)
                trees.Add(art);
        float best=float.PositiveInfinity;
        opening=Vector3.zero;width=.35f;
        for(int i=0;i<trees.Count;i++)for(int j=i+1;j<trees.Count;j++){
            var a=trees[i];var b=trees[j];
            float treeGap=FlatDistance(a.at,b.at);
            float freeWidth=treeGap-(a.width+b.width)*.375f;
            if(treeGap>16.0f||freeWidth<.33f||freeWidth>7.2f)continue;
            float along=a.width/(a.width+b.width);
            var pos=Vector3.Lerp(a.at,b.at,along);
            pos.y=Mathf.Min(a.at.y+a.height*.76f,b.at.y+b.height*.76f);
            if(pos.y-SolvathDescentTerrain(pos.x,pos.z)<3.65f)continue;
            bool broken=false;
            foreach(var c in trees){
                if(c.at==a.at||c.at==b.at||pos.y>c.at.y+c.height*.93f||pos.y<c.at.y+c.height*.33f)continue;
                if(FlatDistance(c.at,pos)<c.width*.30f+.35f){broken=true;break;}
            }
            if(broken)continue;
            float run=AeloriaShaftLength(pos,direction,12.6f,SolvathDescentTerrain);
            if(run<4.25f)continue;
            Vector3 tail=pos+direction*run;
            if(tail.z>545f||tail.y<ReedwaterLevel+.45f)continue;
            float nearRoad=DescentRoadSample(tail.x,tail.z,out _);
            float score=nearRoad*2.5f+FlatDistance(tail,new Vector3(75,0,527))*.58f+Mathf.Abs(freeWidth-1.40f)*1.45f;
            if(score>=best)continue;
            best=score;opening=pos;width=Mathf.Clamp(freeWidth*.29f,.28f,.55f);
        }
        if(best<float.PositiveInfinity)return true;
        // Sparse stands can expose only a single crown's edge. Anchor the slit to the actual
        // foliage and require enough descending air over a dry ledge, not an arbitrary fog cone.
        var side=new Vector3(direction.z,0,-direction.x).normalized;
        foreach(var tree in trees)for(int bank=-1;bank<=1;bank+=2){
            var pos=tree.at+Vector3.up*(tree.height*.67f)+side*(tree.width*.32f*bank);
            float run=AeloriaShaftLength(pos,direction,12.6f,SolvathDescentTerrain);
            if(run<4.25f)continue;
            var tail=pos+direction*run;
            if(tail.z>545f||tail.y<ReedwaterLevel+.45f)continue;
            float score=DescentRoadSample(tail.x,tail.z,out _)*2.5f+FlatDistance(tail,new Vector3(75,0,527))*.58f;
            if(score>=best)continue;
            best=score;opening=pos;width=Mathf.Clamp(tree.width*.073f,.28f,.49f);
        }
        return best<float.PositiveInfinity;
    }

    static float AeloriaShaftLength(Vector3 start,Vector3 direction,float extent,Func<float,float,float> floor){
        for(float march=.42f;march<extent;march+=.36f){
            var p=start+direction*march;
            if(p.y<floor(p.x,p.z)+.25f)return Mathf.Max(0,march-.24f);
        }
        return extent;
    }
    void BuildAeloriaShaft(string label,Vector3 start,Vector3 direction,float extent,Func<float,float,float> floor,
        Vector4 aperture,Color tint,float density,bool secondary,int seed,bool civic=false){
        float length=AeloriaShaftLength(start,direction,extent,floor);
        if(length<3f)return;
        var beam=new AeloriaSunbeam{
            Name=label,Origin=start,Direction=direction,Length=length,Center=start+direction*(length*.5f),
            Secondary=secondary,Civic=civic,Tint=tint,Aperture=aperture,Strength=density
        };
        var frame=SolObject("Sunbeam / "+label);
        frame.transform.SetPositionAndRotation(start,Quaternion.LookRotation(direction,Vector3.up));
        beam.Slices=new[]{AeloriaShaftSlices(aperture,length,4),AeloriaShaftSlices(aperture,length,7),AeloriaShaftSlices(aperture,length,10)};
        beam.Air=AeloriaBeamRenderer(frame.transform,"Depth-tested light slices",beam.Slices[0],aelSunAir);
        beam.AirMesh=beam.Air.GetComponent<MeshFilter>();
        solvathResources.Add(beam.Slices[1]);solvathResources.Add(beam.Slices[2]);
        beam.Air.enabled=false;
        beam.Dust=AeloriaBeamRenderer(frame.transform,"Pixel dust",AeloriaShaftDust(aperture,length,seed,secondary?11:19),aelSunDust);
        beam.Dust.enabled=false;
        var dustBlock=new MaterialPropertyBlock();
        dustBlock.SetColor("_BeamTint",tint);
        beam.Dust.SetPropertyBlock(dustBlock);
        aelSunbeams.Add(beam);
    }

    MeshRenderer AeloriaBeamRenderer(Transform frame,string label,Mesh mesh,Material material){
        var part=new GameObject(label);
        part.transform.SetParent(frame,false);
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        solvathResources.Add(mesh);
        return renderer;
    }

    static Mesh AeloriaShaftSlices(Vector4 aperture,float length,int count){
        float x=Mathf.Max(aperture.x,aperture.z),y=Mathf.Max(aperture.y,aperture.w);
        var vertices=new Vector3[4*count];var triangles=new int[6*count];
        for(int i=0;i<count;i++){
            int v=i*4,k=i*6;
            float plane=(i+.5f)*2/count-1;
            vertices[v]=new(-1,-1,plane);vertices[v+1]=new(1,-1,plane);
            vertices[v+2]=new(1,1,plane);vertices[v+3]=new(-1,1,plane);
            triangles[k]=v;triangles[k+1]=v+2;triangles[k+2]=v+1;
            triangles[k+3]=v;triangles[k+4]=v+3;triangles[k+5]=v+2;
        }
        // Vertex shader expands these template planes in view space; cull by the real local beam.
        return new Mesh{name="Localized sunbeam density slices",vertices=vertices,triangles=triangles,
            bounds=new Bounds(new Vector3(0,0,length*.5f),new Vector3(x*2,y*2,length))};
    }

    static Mesh AeloriaShaftDust(Vector4 aperture,float length,int seed,int count){
        var rng=new System.Random(seed);
        float R(float lo,float hi)=>(float)(lo+rng.NextDouble()*(hi-lo));
        var vertices=new Vector3[4*count];var uv=new Vector2[4*count];var data=new Vector2[4*count];var tris=new int[6*count];
        for(int i=0;i<count;i++){
            float t=R(.13f,.79f),ang=R(0,Mathf.PI*2);
            float r=R(.19f,.68f),phase=R(0,1),size=R(.48f,1.12f);
            var at=new Vector3(Mathf.Cos(ang)*r*Mathf.Lerp(aperture.x,aperture.z,t),
                Mathf.Sin(ang)*r*Mathf.Lerp(aperture.y,aperture.w,t),t*length);
            int v=i*4,k=i*6;
            for(int n=0;n<4;n++){vertices[v+n]=at;data[v+n]=new Vector2(phase,size);}
            uv[v]=new(0,0);uv[v+1]=new(1,0);uv[v+2]=new(1,1);uv[v+3]=new(0,1);
            tris[k]=v;tris[k+1]=v+2;tris[k+2]=v+1;tris[k+3]=v;tris[k+4]=v+3;tris[k+5]=v+2;
        }
        float x=Mathf.Max(aperture.x,aperture.z)+.25f,y=Mathf.Max(aperture.y,aperture.w)+.25f;
        return new Mesh{
            name="Deterministic pixel dust centres",vertices=vertices,uv=uv,uv2=data,triangles=tris,
            bounds=new Bounds(new Vector3(0,0,length*.5f),new Vector3(x*2,y*2,length+.4f))
        };
    }

    void TickAeloriaSunbeams(){
        if(aelSunbeams.Count==0||!storyCamera)return;
        GraphicsPreset preset=ActiveGraphicsPreset;
        bool canDraw=preset!=GraphicsPreset.Low;
        bool changed=aelSunPreset!=preset;
        aelSunPreset=preset;
        Vector3 eye=storyCamera.transform.position;
        foreach(var shaft in aelSunbeams){
            if(changed)shaft.AirMesh.sharedMesh=shaft.Slices[preset==GraphicsPreset.Ultra?2:preset==GraphicsPreset.High?1:0];
            bool near=(shaft.Center-eye).sqrMagnitude<54f*54f;
            float sun=shaft.Civic?CivicShaftDayFactor(shaft.Direction):1;
            bool show=canDraw&&near&&sun>.035f&&(!shaft.Secondary||preset>=GraphicsPreset.High);
            if(changed||Mathf.Abs(shaft.LastSun-sun)>.011f){
                shaft.LastSun=sun;
                var block=shaft.AirBlock;
                block.SetColor("_BeamTint",shaft.Tint);
                block.SetVector("_Aperture",shaft.Aperture);
                block.SetFloat("_Length",shaft.Length);
                block.SetFloat("_Density",shaft.Strength*sun*(preset==GraphicsPreset.Medium?.80f:1f));
                block.SetFloat("_Steps",preset==GraphicsPreset.Ultra?10:preset==GraphicsPreset.High?7:4);
                shaft.Air.SetPropertyBlock(block);
            }
            if(shaft.Air.enabled!=show)shaft.Air.enabled=show;
            bool dust=show&&sun>.29f&&preset>=GraphicsPreset.High&&(shaft.Center-eye).sqrMagnitude<34f*34f;
            if(shaft.Dust.enabled!=dust)shaft.Dust.enabled=dust;
        }
    }
 }
}
