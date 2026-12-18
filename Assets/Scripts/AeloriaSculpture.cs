using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    Material relicEnamel;
    // SolvathMesh stores unshared triangles. Weld the normal field at rounded
    // seams while retaining sharp material boundaries in the vertex colours.
    bool PolishRelic(SolvathMesh b,Mesh mesh,string key){
        if(key=="Black meridian"||key=="Green meridian"||key.StartsWith("Anvil /"))return false;
        if(!relicEnamel){
            var shader=Resources.Load<Shader>("AeloriaRelicEnamel");
            if(!shader||!shader.isSupported)return false;
            relicEnamel=new Material(shader);solvathResources.Add(relicEnamel);
        }
        int n=b.vertices.Count;
        if(n>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        var group=new Dictionary<Vector3Int,Vector3>(n/3);
        var normals=new Vector3[n];var colors=new Color32[n];var indices=new int[n];
        Vector3Int Key(int i)=>Vector3Int.RoundToInt(b.vertices[i]*4096);
        for(int j=0;j<n;j+=3){
            var normal=Vector3.Cross(b.vertices[j+1]-b.vertices[j],b.vertices[j+2]-b.vertices[j]).normalized;
            for(int k=j;k<j+3;k++){
                var p=Key(k);group.TryGetValue(p,out var old);
                group[p]=old+normal;normals[k]=normal;indices[k]=k;
            }
        }
        foreach(var entry in b.faces){
            int id=entry.Key,rgb=wardInk[id];
            byte shine=(byte)(id>=WAmber&&id<=WHalo?0:id==WCloth||id==WHem||id==WCoal?35:id==WMoss||id==WPatina?88:202);
            var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,shine);
            foreach(int i in entry.Value){
                colors[i]=color;
                var smooth=group[Key(i)].normalized;
                if(Vector3.Dot(smooth,normals[i])>.32f)normals[i]=Vector3.Lerp(normals[i],smooth,.94f).normalized;
            }
        }
        mesh.SetVertices(b.vertices);mesh.triangles=indices;mesh.colors32=colors;mesh.normals=normals;mesh.RecalculateBounds();
        return true;
    }
    // Curved profile with different girths along its length, used for bone,
    // cloth piping, claws, fluted gauntlets and shell ridges.
    static void Curve(SolvathMesh m,int color,Vector3 a,Vector3 through,Vector3 b,float baseR,float midR,float tipR,int sides=10,int steps=7){
        var axis=(b-a).normalized;
        var right=Vector3.Cross(axis,Mathf.Abs(axis.y)>.93f?Vector3.forward:Vector3.up).normalized;
        var up=Vector3.Cross(axis,right);
        var last=new Vector3[sides];
        for(int j=0;j<=steps;j++){
            float t=j/(float)steps,u=1-t;
            var p=u*u*a+2*u*t*through+t*t*b;
            var tangent=(u*(through-a)+t*(b-through)).normalized;
            right=Vector3.Cross(up,tangent).normalized;up=Vector3.Cross(tangent,right);
            float r=t<.5f?Mathf.Lerp(baseR,midR,Mathf.SmoothStep(0,1,t*2)):Mathf.Lerp(midR,tipR,Mathf.SmoothStep(0,1,t*2-1));
            Vector3 V(int i){
                float angle=i*6.283185f/sides;
                return p+r*(Mathf.Cos(angle)*right+Mathf.Sin(angle)*up);
            }
            if(j>0)for(int k=0;k<sides;k++)m.Quad(color,last[k],last[(k+1)%sides],V(k+1),V(k));
            for(int k=0;k<sides;k++)last[k]=V(k);
        }
    }
    static void Shroud(SolvathMesh m,Vector3 neck,float width,float length,float trail,int baseInk,int fold,int parts=30){
        Vector3 Cloth(float i,float t){
            float a=2*i/parts-1;
            float flare=Mathf.Sin(t*2.2f)*.55f+t*.65f;
            float split=Mathf.Pow(t,5);
            return neck+new Vector3(width*(a*(.47f+flare)+.06f*Mathf.Sin(7*t+i*.39f)*t),
                -length*(t+split*(.12f*Mathf.Sin(i*4.1f)-.24f*Mathf.Abs(a))),
                -trail*t*t+.14f*Mathf.Cos(i*2.61f+t*3)+.4f*a*a);
        }
        for(int i=0;i<parts;i++)for(int row=0;row<9;row++){
            float a=row/9f,b=(row+1)/9f;
            m.Quad(i%4==0?fold:baseInk,Cloth(i,a),Cloth(i+1,a),Cloth(i+1,b),Cloth(i,b));
        }
    }
    static void DeathMask(SolvathMesh m,Vector3 origin,float size){
        Vector3 At(float x,float y,float z)=>origin+new Vector3(x,y,z)*size;
        Plate(m,origin,new Vector3(.77f,1,.59f)*size,WMoss,WPatina);
        for(int s=-1;s<=1;s+=2){
            Plate(m,At(s*.32f,.01f,.53f),new Vector3(.23f,.26f,.121f)*size,WCoal,WCoal);
            Plate(m,At(s*.47f,-.32f,.42f),new Vector3(.23f,.165f,.16f)*size,WMoss,WPatina);
        }
        Plate(m,At(0,-.28f,.525f),new Vector3(.1f,.166f,.11f)*size,WCoal,WCoal);
        for(int k=-2;k<=2;k++)m.Tube(WPatina,WMoss,At(k*.14f,-.46f,.42f),At(k*.13f,-.78f,.32f),size*.07f,size*.055f);
    }
 }
}
