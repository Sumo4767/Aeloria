using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        public static readonly Rect SolvathFrontierBounds = new(-12284,-3400,12000,8000);
        public static readonly Vector3[] SolvathFrontierAnchors = {new(-612,7,470),new(-1370,4,140),new(-1810,19,940),new(-6990,49,3720),new(-6290,12,-2590),new(-9490,63,1078)};
        public static readonly Vector3[] SolvathFrontierGrimoireSites = {new(-837,12,668),new(-1128,5,247),new(-1544,16,632)};
        public static readonly Vector3[] SolvathFrontierGates = {new(-284,0,454),new(-284,0,586)};
        static readonly string[] frontierNames={"Thorncross","Reedhaven","Cairnwatch","Ashen Archive","Threefold Shrine","Watcher Stones",
            "Ivory Pass","The Drowned Bells","Sable Stair","The Far Lantern"};
        const int frontierChunk=400, frontierColumns=30, frontierRows=20, frontierHigh=32, frontierRadius=6;
        const float frontierFine=frontierChunk/(float)frontierHigh;
        const float frontierVisible=2400;

        // The middle component is the graded roadbed elevation; runtime contours come from the same samples.
        public static readonly Vector3[][] SolvathFrontierRoutes = {
            new Vector3[]{new(-284,8,454),new(-367,8,446),new(-450,8,458),new(-521,7.5f,468),new(-612,7,470)},
            new Vector3[]{new(-284,8,586),new(-368,8,579),new(-445,8,548),new(-522,7.5f,515),new(-612,7,470)},
            new Vector3[]{new(-612,7,470),new(-741,9,506),new(-885,11,545),new(-1020,13,568),
                new(-1170,15,581),new(-1318,16,599),new(-1544,16,632),new(-1710,18,721),new(-1810,19,940)},
            new Vector3[]{new(-741,9,506),new(-766,10,578),new(-837,12,668),new(-1002,17,789),new(-1190,23,1010),new(-1475,24,1120),new(-1810,19,940)},
            new Vector3[]{new(-885,11,545),new(-963,8,414),new(-1031,6,330),new(-1128,5,247),new(-1228,4,174),new(-1370,4,140)},
            new Vector3[]{new(-1370,4,140),new(-1534,6,305),new(-1628,12,477),new(-1544,16,632)},
            new Vector3[]{new(-1810,19,940),new(-2180,35,1270),new(-2800,55,1620),new(-3800,68,2320),new(-4900,81,2950),
                new(-5550,68,3330),new(-6990,49,3720),new(-8420,51,3990),new(-10980,37,3650),new(-11900,21,3310)},
            new Vector3[]{new(-1810,19,940),new(-2060,28,753),new(-2470,48,640),new(-3280,61,515),new(-4040,62,415),
                new(-4920,64,460),new(-6080,55,690),new(-7010,51,377),new(-8170,40,644),new(-9070,62,1068),new(-9490,63,1078),new(-11370,65,1120)},
            new Vector3[]{new(-1370,4,140),new(-1960,7,-250),new(-2685,9,-585),new(-3524,15,-1130),new(-4220,9,-1670),
                new(-5070,14,-2080),new(-6290,12,-2590),new(-7730,18,-2140),new(-8860,26,-2580),new(-10640,41,-2880),new(-11940,29,-2430)},
            new Vector3[]{new(-2470,48,640),new(-2900,31,-106),new(-3190,23,-581),new(-3524,15,-1130)},
            new Vector3[]{new(-4920,64,460),new(-5500,61,1450),new(-6050,56,2520),new(-6990,49,3720)},
            new Vector3[]{new(-7730,18,-2140),new(-7960,23,-1270),new(-8130,42,-380),new(-8170,40,644),new(-8500,43,1950),new(-8420,51,3990)}
        };
        static readonly Vector3[] frontierAdditionalSites={new(-2800,55,1620),new(-4220,9,-1670),new(-8170,40,644),new(-11370,65,1120)};

        enum FrontierBiome { Heather, Cedar, Mire, Slate, Frost, Ochre }
        readonly struct FrontierSegment
        {
            public readonly Vector3 A,B;
            public readonly Vector2 Flat;
            public readonly float Inverse, xmin,xmax,zmin,zmax;
            public FrontierSegment(Vector3 a,Vector3 b)
            {
                A=a;B=b;Flat=new Vector2(b.x-a.x,b.z-a.z);Inverse=1/Mathf.Max(.1f,Flat.sqrMagnitude);
                xmin=Mathf.Min(a.x,b.x)-54;xmax=Mathf.Max(a.x,b.x)+54;
                zmin=Mathf.Min(a.z,b.z)-54;zmax=Mathf.Max(a.z,b.z)+54;
            }
        }
        static FrontierSegment[] FrontierSegments()
        {
            var result=new List<FrontierSegment>();
            foreach(var route in SolvathFrontierRoutes)
                for(int i=1;i<route.Length;i++)result.Add(new FrontierSegment(route[i-1],route[i]));
            return result.ToArray();
        }
        static FrontierSegment[] frontierSegments;
        static float FrontierStreet(float x,float z,out float elevation)
        {
            frontierSegments??=FrontierSegments();
            float nearest=54*54;elevation=0;
            foreach(var r in frontierSegments)
            {
                if(x<r.xmin||x>r.xmax||z<r.zmin||z>r.zmax)continue;
                var p=new Vector2(x-r.A.x,z-r.A.z);
                float t=Mathf.Clamp01(Vector2.Dot(p,r.Flat)*r.Inverse);
                float d=(p-r.Flat*t).sqrMagnitude;
                if(d<nearest){nearest=d;elevation=Mathf.Lerp(r.A.y,r.B.y,t);}
            }
            return Mathf.Sqrt(nearest);
        }

        public static bool InSolvathFrontierXZ(float x,float z) => x>=SolvathFrontierBounds.xMin&&x<=SolvathFrontierBounds.xMax
            &&z>=SolvathFrontierBounds.yMin&&z<=SolvathFrontierBounds.yMax;

        static bool InFrontierLegacyGate(float x,float z) => x>-305&&x<-262&&
            (Mathf.Abs(z-454)<14||Mathf.Abs(z-586)<14);

        static FrontierBiome FrontierClimate(float x,float z)
        {
            float warp=(Mathf.PerlinNoise(x*.00042f+17,z*.00048f+79)-.5f)*740;
            if(z>2290+warp&&x<-1550)return FrontierBiome.Frost;
            if(z<-1570+warp)return FrontierBiome.Mire;
            if(x<-8700+warp&&z<2200)return FrontierBiome.Ochre;
            if(z>980+warp||x<-3100+warp&&z>160)return FrontierBiome.Slate;
            if(z<240+warp&&x<-660||Mathf.PerlinNoise(x*.0012f+12,z*.0017f+71)>.555f)return FrontierBiome.Cedar;
            return FrontierBiome.Heather;
        }

        static float FrontierSmooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float FrontierGradePad(float h,float x,float z,Vector3 pad,float radius)
        {
            float dx=x-pad.x,dz=z-pad.z;
            if(Mathf.Abs(dx)>radius+49||Mathf.Abs(dz)>radius+49)return h;
            return Mathf.Lerp(pad.y,h,FrontierSmooth(radius,radius+43,Mathf.Sqrt(dx*dx+dz*dz)));
        }

        static float FrontierRawGround(float x,float z)
        {
            float journey=FrontierSmooth(0,2700,-284-x);
            float shelf=Mathf.PerlinNoise(x*.00054f+132,z*.00061f+71);
            float ridges=1-Mathf.Abs(2*Mathf.PerlinNoise(x*.00110f+48,z*.00145f+88)-1);
            float small=(Mathf.PerlinNoise(x*.0062f+93,z*.0082f+49)-.5f)*6.6f;
            // Continuous low frequencies model rolling relief; regional color rather than a height discontinuity at a border.
            float slowNorth=FrontierSmooth(350,2700,z)*(26+13*ridges);
            float slowSouth=FrontierSmooth(-650,-2800,z);
            float h=7+journey*(shelf*32+ridges*ridges*(22+22*FrontierSmooth(120,3000,z))+slowNorth);
            h=Mathf.Lerp(h,3.8f+shelf*5+small*.18f,slowSouth*.92f)+small*(.55f+journey*.50f);
            float peak=FrontierSmooth(370,2600,z)*ridges;
            h+=peak*journey*Mathf.PerlinNoise(x*.00091f+43,z*.0012f+173)*22;
            float distance=FrontierStreet(x,z,out var grade);
            if(distance<54)h=Mathf.Lerp(grade,h,FrontierSmooth(8,54,distance));
            foreach(var p in SolvathFrontierAnchors)h=FrontierGradePad(h,x,z,p,39);
            foreach(var p in SolvathFrontierGrimoireSites)h=FrontierGradePad(h,x,z,p,34);
            foreach(var p in frontierAdditionalSites)h=FrontierGradePad(h,x,z,p,30);
            if(x>-434&&z>WildSouth-26&&z<WildNorth+26)
            {
                float old=WildlandsTerrain(WildWest,Mathf.Clamp(z,WildSouth,WildNorth));
                float blend=1-FrontierSmooth(0,150,WildWest-x);
                blend*=FrontierSmooth(WildSouth-26,WildSouth,z)*(1-FrontierSmooth(WildNorth,WildNorth+26,z));
                h=Mathf.Lerp(h,old,blend);
            }
            return Mathf.Clamp(h,-.2f,139);
        }

        // Exact interpolation of the 12.5 metre collision triangulation, not a different analytic surface.
        public static float SolvathFrontierGround(float x,float z)
        {
            if(x>WildWest&&z>=WildSouth&&z<=WildNorth&&x<WildSeam)return WildlandsTerrain(x,z);
            float fx=Mathf.Clamp((x-SolvathFrontierBounds.xMin)/frontierFine,0,frontierColumns*frontierHigh);
            float fz=Mathf.Clamp((z-SolvathFrontierBounds.yMin)/frontierFine,0,frontierRows*frontierHigh);
            int ix=Mathf.Min((int)fx,frontierColumns*frontierHigh-1),iz=Mathf.Min((int)fz,frontierRows*frontierHigh-1);
            float u=fx-ix,v=fz-iz;
            float px=SolvathFrontierBounds.xMin+ix*frontierFine,pz=SolvathFrontierBounds.yMin+iz*frontierFine;
            float a=FrontierRawGround(px,pz),c=FrontierRawGround(px+frontierFine,pz+frontierFine);
            return u<=v?a+(c-a)*u+(FrontierRawGround(px,pz+frontierFine)-a)*(v-u):
                a+(c-a)*v+(FrontierRawGround(px+frontierFine,pz)-a)*(u-v);
        }

        public static bool CanRestoreSolvathFrontier(Vector3 p)=>(InSolvathFrontierXZ(p.x,p.z)||InFrontierLegacyGate(p.x,p.z))
            &&!float.IsNaN(p.y)&&!float.IsInfinity(p.y)&&p.y>-10.3f&&p.y<175f;

        static Vector3 RestoreSolvathFrontierPosition(Vector3 p)
        {
            p.x=Mathf.Clamp(p.x,SolvathFrontierBounds.xMin+1.2f,SolvathFrontierBounds.xMax-.08f);
            p.z=Mathf.Clamp(p.z,SolvathFrontierBounds.yMin+1.2f,SolvathFrontierBounds.yMax-1.2f);
            p.y=SolvathFrontierGround(p.x,p.z)+.13f;
            return p;
        }

        sealed class FrontierTile
        {
            public GameObject Object;
            public Mesh Ground, Dressing; public MeshCollider Collider;
            public int LOD;
        }

        struct FrontierRequest
        {
            public Vector2Int Cell;
            public int Lod;
            public FrontierRequest(Vector2Int cell,int lod){Cell=cell;Lod=lod;}
        }

        readonly Dictionary<Vector2Int,FrontierTile> frontierTiles = new();
        readonly Dictionary<Vector2Int,int> frontierDesired = new();
        readonly List<Vector2Int> frontierRemoval = new();
        readonly Queue<FrontierRequest> frontierWork = new();
        readonly List<Mesh> frontierPropsMeshes = new();
        Transform frontierRoot,frontierLandings;
        Material frontierPigment;
        Vector2Int frontierCenter = new(int.MinValue,int.MinValue);
        bool frontierAtmosphere;
        float preFrontierFar,preFrontierFogStart,preFrontierFogEnd;
        Color preFrontierFog;
        public int SolvathFrontierLiveChunks=>frontierTiles.Count;
        public int SolvathFrontierCollisionChunks
        {
            get{int n=0;foreach(var tile in frontierTiles.Values)if(tile.Collider&&tile.Collider.enabled)n++;return n;}
        }

        Transform FrontierObject(string name,Transform parent)
        {
            var x=new GameObject(name).transform;x.SetParent(parent,false);return x;
        }

        void BuildSolvathFrontier()
        {
            if(frontierRoot||!solvathRoot)return;
            frontierRoot=FrontierObject("Solvath / 96 square kilometre western frontier",solvathRoot.transform);
            frontierLandings=FrontierObject("Frontier passes and monuments",frontierRoot);
            var shader=Resources.Load<Shader>("AeloriaFrontier");
            if(!shader||!shader.isSupported)shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader)frontierPigment=new Material(shader){name="Solvath frontier vertex pigments"};
            foreach(var box in solvathRoot.GetComponentsInChildren<BoxCollider>())
                if(box.name.StartsWith("Wildlands / behind the western ridge",StringComparison.Ordinal))box.enabled=false;
            // Closed perimeter except the two physically joined gates on the eastern line.
            float w=SolvathFrontierBounds.width,h=SolvathFrontierBounds.height;
            float west=SolvathFrontierBounds.xMin,east=SolvathFrontierBounds.xMax;
            float south=SolvathFrontierBounds.yMin,north=SolvathFrontierBounds.yMax;
            FrontierBarrier("West scarp",new Vector3(west+.35f,65,(south+north)*.5f),new Vector3(.7f,190,h));
            FrontierBarrier("North ice scarp",new Vector3((west+east)*.5f,65,north-.35f),new Vector3(w,190,.7f));
            FrontierBarrier("South flooded scarp",new Vector3((west+east)*.5f,65,south+.35f),new Vector3(w,190,.7f));
            GateWall(south,441);GateWall(467,573);GateWall(599,north);
            void GateWall(float a,float b) => FrontierBarrier("Eastern scarp / outside marked passes",
                new Vector3(east+.26f,65,(a+b)*.5f),new Vector3(.74f,190,b-a));
            BuildLegacyFrontierApproach(false);BuildLegacyFrontierApproach(true);
            for(int i=0;i<SolvathFrontierGrimoireSites.Length;i++)BuildFrontierMonument(SolvathFrontierGrimoireSites[i],i);
            for(int i=0;i<frontierAdditionalSites.Length;i++)BuildFrontierMonument(frontierAdditionalSites[i],i+3);
            BuildFrontierWaystones();
            BuildFloatingEscarpments();
        }

        void FrontierBarrier(string title,Vector3 at,Vector3 size)
        {
            var t=FrontierObject(title,frontierLandings);t.position=at;
            t.gameObject.AddComponent<BoxCollider>().size=size;
        }

        void DropFrontierTile(Vector2Int cell)
        {
            var tile=frontierTiles[cell];
            if(tile.Object){tile.Object.SetActive(false);Destroy(tile.Object);}
            if(tile.Ground)Destroy(tile.Ground);if(tile.Dressing)Destroy(tile.Dressing);
            frontierTiles.Remove(cell);
        }

        void FlushFrontierTiles()
        {
            frontierRemoval.Clear();foreach(var k in frontierTiles.Keys)frontierRemoval.Add(k);
            foreach(var cell in frontierRemoval)DropFrontierTile(cell);
            frontierWork.Clear();frontierDesired.Clear();
            frontierCenter=new Vector2Int(int.MinValue,int.MinValue);
        }

        static Vector2Int FrontierIndex(Vector3 p) => new(
            Mathf.Clamp(Mathf.FloorToInt((p.x-SolvathFrontierBounds.xMin)/frontierChunk),0,frontierColumns-1),
            Mathf.Clamp(Mathf.FloorToInt((p.z-SolvathFrontierBounds.yMin)/frontierChunk),0,frontierRows-1));

        // Motor/horse never encounter an unbuilt collision cell: the complete inner ring is built before motion.
        void PrewarmSolvathFrontier(Vector3 p)
        {
            if(!frontierRoot)BuildSolvathFrontier();
            if(!frontierRoot)return;
            bool near=InSolvathFrontierXZ(p.x,p.z)||p.x< -229&&p.x>WildWest&&p.z>=401&&p.z<=631;
            if(!near)return;
            var center=FrontierIndex(p);
            if(center==frontierCenter)return;
            frontierCenter=center;
            frontierDesired.Clear();frontierWork.Clear();frontierRemoval.Clear();
            for(int z=-frontierRadius;z<=frontierRadius;z++)
            for(int x=-frontierRadius;x<=frontierRadius;x++)
            {
                if(x*x+z*z>frontierRadius*frontierRadius)continue;
                var cell=center+new Vector2Int(x,z);
                if(cell.x<0||cell.y<0||cell.x>=frontierColumns||cell.y>=frontierRows)continue;
                int ring=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
                frontierDesired[cell]=ring<=1?0:ring<=3?1:2;
            }
            foreach(var pair in frontierTiles)if(!frontierDesired.ContainsKey(pair.Key))frontierRemoval.Add(pair.Key);
            foreach(var k in frontierRemoval)DropFrontierTile(k);
            bool newPhysics=false;
            for(int ring=0;ring<=frontierRadius;ring++)
            for(int z=-ring;z<=ring;z++)
            for(int x=-ring;x<=ring;x++)
            {
                if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=ring)continue;
                var cell=center+new Vector2Int(x,z);
                if(!frontierDesired.TryGetValue(cell,out var lod))continue;
                if(frontierTiles.TryGetValue(cell,out var old))
                {
                    if(lod!=0&&old.Collider)old.Collider.enabled=false;
                    if(old.LOD==lod)
                    {
                        if(lod==0&&old.Collider&&!old.Collider.enabled){old.Collider.enabled=true;newPhysics=true;}
                        continue;
                    }
                }
                if(lod==0){EnsureFrontierTile(cell,0);newPhysics=true;}else frontierWork.Enqueue(new FrontierRequest(cell,lod));
            }
            if(newPhysics)Physics.SyncTransforms();
        }

        void TickSolvathFrontier()
        {
            if(!walker||!frontierRoot||screen==Screen.Title||screen==Screen.Intro)return;
            var p=walker.position;
            if(!InSolvathFrontierXZ(p.x,p.z)&&!(p.x< -229&&p.x>WildWest&&p.z>=401&&p.z<=631))
            {
                if(frontierTiles.Count>0)FlushFrontierTiles();
                return;
            }
            PrewarmSolvathFrontier(p);
            // Limit secondary LOD work to keep movement responsive; colliders above are synchronous.
            int max=frontierWork.Count>52?3:2;
            for(int j=0;j<max&&frontierWork.Count>0;j++)
            {
                var next=frontierWork.Dequeue();
                if(frontierDesired.TryGetValue(next.Cell,out var lod)&&lod==next.Lod)EnsureFrontierTile(next.Cell,lod);
            }
        }

        void TickSolvathFrontierLight()
        {
            if(!storyCamera||!walker)return;
            bool inside=screen!=Screen.Title&&screen!=Screen.Intro&&InSolvathFrontierXZ(walker.position.x,walker.position.z);
            if(inside)
            {
                if(!frontierAtmosphere)
                {
                    frontierAtmosphere=true;preFrontierFar=storyCamera.farClipPlane;
                    preFrontierFog=RenderSettings.fogColor;preFrontierFogStart=RenderSettings.fogStartDistance;preFrontierFogEnd=RenderSettings.fogEndDistance;
                }
                storyCamera.farClipPlane=frontierVisible;
                RenderSettings.fogColor=FrontierFog(FrontierClimate(walker.position.x,walker.position.z));
                RenderSettings.fogStartDistance=190;RenderSettings.fogEndDistance=frontierVisible*.92f;
            }
            else if(frontierAtmosphere)
            {
                frontierAtmosphere=false;storyCamera.farClipPlane=preFrontierFar;
                if(Mathf.Abs(RenderSettings.fogEndDistance-frontierVisible*.92f)<1)
                {
                    RenderSettings.fogColor=preFrontierFog;RenderSettings.fogStartDistance=preFrontierFogStart;
                    RenderSettings.fogEndDistance=preFrontierFogEnd;
                }
            }
        }

        static Color FrontierFog(FrontierBiome biome)=>biome switch
        {
            FrontierBiome.Frost=>new Color(.37f,.43f,.55f),FrontierBiome.Mire=>new Color(.25f,.33f,.32f),
            FrontierBiome.Cedar=>new Color(.25f,.32f,.36f),FrontierBiome.Ochre=>new Color(.37f,.32f,.35f),
            FrontierBiome.Slate=>new Color(.32f,.35f,.47f),_=>new Color(.30f,.36f,.40f)
        };

        void DisposeSolvathFrontier()
        {
            FlushFrontierTiles();
            foreach(var m in frontierPropsMeshes)if(m)Destroy(m);
            frontierPropsMeshes.Clear();
            if(frontierRoot){frontierRoot.gameObject.SetActive(false);Destroy(frontierRoot.gameObject);}
            if(frontierPigment)Destroy(frontierPigment);
            frontierRoot=null;frontierLandings=null;frontierPigment=null;
        }

        void EnsureFrontierTile(Vector2Int cell,int lod)
        {
            if(frontierTiles.TryGetValue(cell,out var old))
            {
                if(old.LOD==lod)return;
                DropFrontierTile(cell);
            }
            float x0=SolvathFrontierBounds.xMin+cell.x*frontierChunk,z0=SolvathFrontierBounds.yMin+cell.y*frontierChunk;
            int n=lod==0?frontierHigh:lod==1?16:8, side=n+1;
            float step=frontierChunk/(float)n;
            var points=new Vector3[side*side];var pigment=new Color32[points.Length];
            var indices=new int[n*n*6];
            for(int z=0;z<=n;z++)
            for(int x=0;x<=n;x++)
            {
                int i=x+z*side;float px=x0+x*step,pz=z0+z*step, y=FrontierRawGround(px,pz);
                points[i]=new Vector3(x*step,y,z*step);
                pigment[i]=FrontierTint(px,pz,y);
            }
            int j=0;
            for(int z=0;z<n;z++)
            for(int x=0;x<n;x++)
            {
                int a=x+z*side,b=a+1,d=a+side,c=d+1;
                indices[j++]=a;indices[j++]=d;indices[j++]=c;
                indices[j++]=a;indices[j++]=c;indices[j++]=b;
            }
            var mesh=new Mesh{name=$"Frontier land / {cell.x},{cell.y} LOD{lod}"};
            mesh.vertices=points;mesh.colors32=pigment;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();
            var tile=FrontierObject(mesh.name,frontierRoot);tile.position=new Vector3(x0,0,z0);
            ShowFrontierMesh(tile,mesh);
            MeshCollider collider=null;
            if(lod==0){collider=tile.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;}
            var dressing=new FrontierInk();
            if(lod>0)FrontierSkirts(dressing,points,pigment,n,cell);
            DrawFrontierEscarpment(dressing,cell,points,pigment,n);
            if(lod<2){FrontierTileDress(dressing,cell,x0,z0,lod);FrontierRoadInk(dressing,x0,z0,lod);}
            Mesh extra=null;
            if(dressing.Count>0){extra=dressing.Render("Roads, trees and rock faces");ShowFrontierMesh(FrontierObject(extra.name,tile),extra);}
            frontierTiles.Add(cell,new FrontierTile{Object=tile.gameObject,Ground=mesh,Dressing=extra,LOD=lod,Collider=collider});
        }

        void ShowFrontierMesh(Transform parent,Mesh mesh)
        {
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=parent.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=frontierPigment;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        static Color32 FrontierTint(float x,float z,float y)
        {
            var b=FrontierClimate(x,z);
            float n=Mathf.PerlinNoise(x*.022f+19,z*.021f+37);
            Color lo,hi;
            switch(b)
            {
                case FrontierBiome.Cedar:lo=new Color(.19f,.29f,.25f);hi=new Color(.40f,.46f,.36f);break;
                case FrontierBiome.Mire:lo=new Color(.17f,.29f,.27f);hi=new Color(.37f,.45f,.33f);break;
                case FrontierBiome.Slate:lo=new Color(.29f,.32f,.40f);hi=new Color(.56f,.54f,.57f);break;
                case FrontierBiome.Frost:lo=new Color(.43f,.53f,.63f);hi=new Color(.82f,.87f,.88f);break;
                case FrontierBiome.Ochre:lo=new Color(.38f,.29f,.33f);hi=new Color(.63f,.53f,.43f);break;
                default:lo=new Color(.29f,.37f,.34f);hi=new Color(.57f,.54f,.43f);break;
            }
            var tint=Color.Lerp(lo,hi,n);
            float road=FrontierStreet(x,z,out _);
            if(road<18)tint=Color.Lerp(new Color(.59f,.497f,.396f),tint,FrontierSmooth(5,18,road));
            if(b==FrontierBiome.Frost&&y>86)tint=Color.Lerp(tint,new Color(.82f,.85f,.87f),FrontierSmooth(86,120,y));
            tint.a=1;return tint;
        }

    }
}
