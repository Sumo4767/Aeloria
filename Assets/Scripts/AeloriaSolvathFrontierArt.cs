using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        sealed class FrontierInk
        {
            readonly List<Vector3> v=new();
            readonly List<Color32> c=new();
            readonly List<int> t=new();
            public int Count=>v.Count;
            public void Tri(Vector3 a,Vector3 b,Vector3 d,Color32 color)
            {
                int i=v.Count;v.Add(a);v.Add(b);v.Add(d);
                c.Add(color);c.Add(color);c.Add(color);t.Add(i);t.Add(i+1);t.Add(i+2);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color32 color)
            {
                int i=v.Count;v.Add(a);v.Add(b);v.Add(d);v.Add(e);
                c.Add(color);c.Add(color);c.Add(color);c.Add(color);
                t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
            }
            public void Box(Vector3 p,Vector3 size,Color32 color)
            {
                var d=size*.5f;
                Vector3 P(int x,int y,int z)=>p+new Vector3(x*d.x,y*d.y,z*d.z);
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),color);
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),color);
                Quad(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1),color);
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),color);
                Quad(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1),color);
                Quad(P(1,-1,-1),P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),color);
            }
            public void Spire(Vector3 p,float wide,float high,int sides,Color32 color,float spin=0)
            {
                var tip=p+new Vector3(wide*.12f,high,-wide*.065f);
                for(int j=0;j<sides;j++)
                {
                    float a=spin+j*Mathf.PI*2/sides,b=spin+(j+1)*Mathf.PI*2/sides;
                    var edge=p+new Vector3(Mathf.Cos(a)*wide,0,Mathf.Sin(a)*wide);
                    var next=p+new Vector3(Mathf.Cos(b)*wide,0,Mathf.Sin(b)*wide);
                    Tri(edge,tip,next,color);
                }
            }
            public Mesh Render(string title)
            {
                var m=new Mesh{name=title,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }

        static Color32 FrontInk(byte r,byte g,byte b)=>new(r,g,b,255);

        static void FrontierSkirts(FrontierInk ink,Vector3[] nodes,Color32[] colors,int n,Vector2Int cell)
        {
            int s=n+1;
            void Side(int a,int b)
            {
                var x=nodes[a];var y=nodes[b];
                ink.Quad(x,y,y-Vector3.up*38,x-Vector3.up*38,colors[a]);
            }
            for(int j=0;j<n;j++)
            {
                if(cell.y>0)Side(j,j+1);
                if(cell.y<frontierRows-1)Side(n*s+j+1,n*s+j);
                if(cell.x<frontierColumns-1)Side(j*s+n,(j+1)*s+n);
                if(cell.x>0)Side((j+1)*s,j*s);
            }
        }

        static bool FrontNearSite(float x,float z)
        {
            bool Close(Vector3 p,float radius) => (x-p.x)*(x-p.x)+(z-p.z)*(z-p.z)<radius*radius;
            foreach(var p in SolvathFrontierAnchors)if(Close(p,53))return true;
            foreach(var p in SolvathFrontierGrimoireSites)if(Close(p,46))return true;
            foreach(var p in frontierAdditionalSites)if(Close(p,37))return true;
            return false;
        }

        static void FrontierTileDress(FrontierInk ink,Vector2Int cell,float x0,float z0,int lod)
        {
            var rng=new System.Random(unchecked(2053+cell.x*73856093^cell.y*19349663));
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            int count=lod==0?108:44;
            for(int i=0;i<count;i++)
            {
                float x=x0+R(7,frontierChunk-7),z=z0+R(7,frontierChunk-7);
                if(FrontierStreet(x,z,out _)<=16||FrontNearSite(x,z))continue;
                var kind=FrontierClimate(x,z);
                float cluster=Mathf.PerlinNoise(x*.007f+10,z*.007f+62);
                float treeChance=kind==FrontierBiome.Cedar?.84f:kind==FrontierBiome.Heather?.41f:
                    kind==FrontierBiome.Mire?.48f:kind==FrontierBiome.Frost?.19f:.16f;
                var p=new Vector3(x-x0,SolvathFrontierGround(x,z),z-z0);
                if(cluster>.37&&R(0,1)<treeChance)
                {
                    float tall=R(4.5f,13.5f)*(kind==FrontierBiome.Frost?.82f:1);
                    float broad=tall*R(.17f,.27f);
                    var bark=FrontInk(61,60,62);
                    var canopy=kind==FrontierBiome.Frost?FrontInk(119,143,151):kind==FrontierBiome.Mire?FrontInk(65,100,82):
                        kind==FrontierBiome.Cedar?FrontInk(46,84,76):FrontInk(77,106,83);
                    ink.Box(p+Vector3.up*(tall*.32f),new Vector3(.47f,tall*.64f,.47f),bark);
                    ink.Spire(p+Vector3.up*(tall*.29f),broad,tall*.55f,5,canopy,R(0,6));
                    ink.Spire(p+Vector3.up*(tall*.54f),broad*.73f,tall*.49f,5,canopy,R(0,6));
                    if(lod==0)ink.Spire(p+Vector3.up*(tall*.70f),broad*.48f,tall*.35f,5,canopy);
                }
                else if(R(0,1)<.55f)
                {
                    float tall=R(.6f,3.7f),size=R(.65f,2.8f);
                    var rock=kind==FrontierBiome.Ochre?FrontInk(129,93,79):kind==FrontierBiome.Frost?FrontInk(116,133,153):
                        kind==FrontierBiome.Mire?FrontInk(78,108,94):FrontInk(90,103,108);
                    ink.Spire(p-Vector3.up*.05f,size,tall,5,rock,R(0,6));
                    if(kind==FrontierBiome.Mire&&lod==0)
                    for(int j=0;j<3;j++)ink.Spire(p+new Vector3(R(-2.2f,2.2f),0,R(-2.2f,2.2f)),.34f,R(.76f,1.7f),3,FrontInk(126,123,76));
                }
            }
        }

        static void FrontierRoadInk(FrontierInk art,float x0,float z0,int lod)
        {
            frontierSegments??=FrontierSegments();
            float step=lod==0?7:15, width=lod==0?4.7f:7.8f;
            var color=FrontInk(153,126,100);
            foreach(var road in frontierSegments)
            {
                if(road.xmax<x0||road.xmin>x0+frontierChunk||road.zmax<z0||road.zmin>z0+frontierChunk)continue;
                float length=road.Flat.magnitude;int slices=Mathf.CeilToInt(length/step);
                if(slices==0)continue;
                Vector2 side=new Vector2(-road.Flat.y,road.Flat.x)/length*width;
                Vector3 At(Vector3 p,float sign)
                {
                    float x=p.x+side.x*sign,z=p.z+side.y*sign;
                    return new Vector3(x-x0,SolvathFrontierGround(x,z)+(lod==0?.037f:.105f),z-z0);
                }
                for(int i=0;i<slices;i++)
                {
                    var a=Vector3.Lerp(road.A,road.B,(float)i/slices);
                    var b=Vector3.Lerp(road.A,road.B,(float)(i+1)/slices);
                    var p=(a+b)*.5f;
                    if(p.x<x0||p.x>=x0+frontierChunk||p.z<z0||p.z>=z0+frontierChunk)continue;
                    art.Quad(At(a,-1),At(a,1),At(b,1),At(b,-1),color);
                }
            }
        }

        void KeepFrontierArt(FrontierInk ink,string title,bool hasCollision=false)
        {
            var obj=FrontierObject(title,frontierLandings);
            var mesh=ink.Render(title);ShowFrontierMesh(obj,mesh);
            if(hasCollision)obj.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            frontierPropsMeshes.Add(mesh);
        }

        void BuildLegacyFrontierApproach(bool north)
        {
            Vector2[] path=north?
                new[]{new Vector2(-207,563),new Vector2(-226,573),new Vector2(-247,583),new Vector2(-268,587),new Vector2(-284,586),new Vector2(-304,585)}:
                new[]{new Vector2(-161,475),new Vector2(-190,462),new Vector2(-221,452),new Vector2(-250,450),new Vector2(-269,453),new Vector2(-284,454),new Vector2(-304,454)};
            var lane=new FrontierInk();var bridge=new FrontierInk();
            for(int seg=1;seg<path.Length;seg++)
            {
                var a=path[seg-1];var b=path[seg];var d=b-a;
                var side=new Vector2(-d.y,d.x).normalized*4.75f;
                int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/2.1f));
                Vector3 At(Vector2 p,float s)
                {
                    p+=side*s;
                    return new Vector3(p.x,SolvathFrontierGround(p.x,p.y)+.062f,p.y);
                }
                for(int i=0;i<n;i++)
                {
                    var m=Vector2.Lerp(a,b,(float)i/n);var q=Vector2.Lerp(a,b,(float)(i+1)/n);
                    // Only the seam needs bridge collision; historic terrain keeps all of its old collision.
                    var batch=(m.x+q.x)*.5f< -274?bridge:lane;
                    batch.Quad(At(m,-1),At(m,1),At(q,1),At(q,-1),FrontInk(163,139,109));
                }
            }
            KeepFrontierArt(lane,north?"Mere trail / bronze way":"Abbey trail / bronze way");
            KeepFrontierArt(bridge,north?"Reed Gate / physical crossing":"Thorn Gate / physical crossing",true);
            AddFrontierWaystone(new Vector2(north?-252:-238,north?581:446),north?"Reed Gate  /  Western frontier":"Thorn Gate  /  Western frontier",34);
            AddFrontierWaystone(new Vector2(-311,north?578:462),north?"Abbey and Alder Mere  /  East":"Historic Solvath  /  East",180);
        }

        void AddFrontierWaystone(Vector2 at,string words,float yaw)
        {
            var p=new Vector3(at.x,SolvathFrontierGround(at.x,at.y),at.y);
            var stage=FrontierObject("Frontier waystone / "+words,frontierLandings);stage.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            var ink=new FrontierInk();
            ink.Box(new Vector3(0,.18f,0),new Vector3(1.38f,.36f,1.04f),FrontInk(76,96,105));
            ink.Box(new Vector3(0,1.03f,0),new Vector3(.86f,1.61f,.61f),FrontInk(108,125,122));
            ink.Box(new Vector3(0,1.57f,.35f),new Vector3(.94f,.58f,.14f),FrontInk(91,77,67));
            ink.Spire(new Vector3(0,1.8f,0),.61f,.68f,4,FrontInk(157,117,70));
            var m=ink.Render("Hand-cut waystone");ShowFrontierMesh(stage,m);frontierPropsMeshes.Add(m);
            var collider=stage.gameObject.AddComponent<BoxCollider>();collider.center=Vector3.up*.91f;collider.size=new Vector3(.84f,1.81f,.6f);
            var plaque=FrontierObject(words,stage);plaque.localPosition=new Vector3(0,1.56f,.428f);
            plaque.localRotation=Quaternion.Euler(0,180,0);
            var text=plaque.gameObject.AddComponent<TextMesh>();text.text=words.Replace("  /  ","\n");
            text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.fontSize=54;
            text.characterSize=.099f;text.color=new Color(1f,.89f,.74f);
        }

        void BuildFrontierWaystones()
        {
            AddFrontierWaystone(new Vector2(-593,481),"Thorncross  /  Settlements and wild roads",80);
            AddFrontierWaystone(new Vector2(-727,527),"Ashen Archive  /  North Spur",15);
            AddFrontierWaystone(new Vector2(-893,532),"Threefold Shrine  /  Reedhaven",110);
            AddFrontierWaystone(new Vector2(-1148,598),"Watcher Stones  /  Cairnwatch",40);
            AddFrontierWaystone(new Vector2(-1382,150),"Reedhaven  /  Marsh Route",100);
            AddFrontierWaystone(new Vector2(-1801,926),"Cairnwatch  /  Ivory Pass",80);
            AddFrontierWaystone(new Vector2(-2461,649),"The Far Lantern  /  Western Road",80);
            AddFrontierWaystone(new Vector2(-3534,-1122),"The Drowned Bells  /  South Causeway",20);
        }

        void BuildFrontierMonument(Vector3 center,int n)
        {
            var obj=FrontierObject("Solvath monument / "+frontierNames[n+3],frontierLandings);
            obj.position=center;
            var ink=new FrontierInk();
            var stone=n%3==0?FrontInk(118,122,119):n%3==1?FrontInk(111,133,125):FrontInk(129,124,116);
            var dressed=FrontInk(151,142,122);
            var dirt=FrontInk(111,106,88);
            // The exact center and a 7m approach stay clear for a chest, study spot, or resident interaction.
            for(int j=0;j<12;j++)
            {
                float a=j*Mathf.PI*2/12,b=(j+1)*Mathf.PI*2/12;
                Vector3 P(float r,float t)=>new Vector3(Mathf.Cos(t)*r,.025f,Mathf.Sin(t)*r);
                ink.Quad(P(16,a),P(16,b),P(11,b),P(11,a),dirt);
            }
            for(int j=0;j<(n==0?7:5);j++)
            {
                float a=(j+1)*Mathf.PI*2/(n==0?8:6),radius=n==1?12f:15f;
                float h=n==0?5.7f+((j*3)%5)*.7f:n==1?4.4f+j%3*1.2f:6f+j%3*1.4f;
                if(n>=3)h+=4.8f;
                var p=new Vector3(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius);
                ink.Box(p+Vector3.up*(h*.46f),new Vector3(1.25f,h*.92f,1.25f),stone);
                ink.Box(p+Vector3.up*(h*.89f),new Vector3(1.57f,.43f,1.57f),dressed);
                ink.Spire(p+Vector3.up*(h*.94f),.79f,h*.24f,4,stone,a);
                if(j%2==0)ink.Box(p+Vector3.up*.21f,new Vector3(2.4f,.42f,2.25f),dressed);
                FrontierBarrier("Impassable standing stone",obj.position+p+Vector3.up*(h*.46f),new Vector3(1.2f,h*.92f,1.2f));
            }
            if(n==0||n==3)
            {
                // Tall fractured outline, with a true clear human-height gate under the lintel.
                ink.Box(new Vector3(-4,4,-14),new Vector3(2.4f,8,2),stone);
                ink.Box(new Vector3(4,4,-14),new Vector3(2.4f,8,2),stone);
                ink.Box(new Vector3(0,8,-14),new Vector3(10.4f,.95f,2.2f),dressed);
                ink.Spire(new Vector3(-4,8.45f,-14),1.3f,3.9f,4,stone);
                ink.Spire(new Vector3(4,8.2f,-14),1.45f,2.8f,4,stone,.3f);
                FrontierBarrier("Archive portal upright left",center+new Vector3(-4,4,-14),new Vector3(2.3f,8,1.9f));
                FrontierBarrier("Archive portal upright right",center+new Vector3(4,4,-14),new Vector3(2.3f,8,1.9f));
            }
            for(int j=0;j<9;j++)
            {
                float f=j*2.399f;
                ink.Spire(new Vector3(Mathf.Sin(f)*(19+j%3),0,Mathf.Cos(f)*(19+j%3)),1.4f+j%3*.52f,1.1f+j%4*.68f,5,stone,f);
            }
            var mesh=ink.Render(frontierNames[n+3]+" / stonework");ShowFrontierMesh(obj,mesh);frontierPropsMeshes.Add(mesh);
            AddFrontierWaystone(new Vector2(center.x-5,center.z+24),frontierNames[n+3]+"  /  Survey site",9);
        }
    }
}
