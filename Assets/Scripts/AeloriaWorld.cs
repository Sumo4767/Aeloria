using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    // Original, deterministic hand-shaped Solvath set. The campaign owns characters, targets, weather and camera.
    public sealed partial class AeloriaCampaign : MonoBehaviour
    {
        GameObject solvathRoot;
        readonly List<UnityEngine.Object> solvathResources = new();
        readonly List<Transform> solvathSwarms = new();
        readonly List<Vector3> solvathSwarmBases = new();
        Dictionary<int, Material> solvathPaint;
        System.Random solvathRng;

        // Each swatch makes a submesh, so the authored colors also work on stock URP Unlit.
        static readonly int[] SolvathPalette = {
            0x28283B, 0x323044, 0x3B3B50, 0x4D495E, 0x666078, 0x7D7486, // ground
            0x191B29, 0x27283A, 0x393A50, 0x4B495E, 0x58536B, 0x2A3345, // bark / wood / leaves
            0x253448, 0x314659, 0x3B5263, 0x536276, 0x626983, 0x72738D, // distance / water
            0x213C41, 0x35675C, 0x588D70, 0x80BD8D, 0xB2E9AA, 0xD7F5C5, // biolum
            0x755740, 0xAA7750, 0xD79C5B, 0xF1CA83, 0xF7E2AB, 0x463643, // amber / sail shadow
            0x39374B, 0x4D485C, 0x645E72, 0x776F80, 0x978A93, 0x574A59, // stone
            0x522B41, 0x773750, 0xA34D60, 0xC77579, 0x1C2334, 0x303C52, // garnet leaves / shade
            0x202032, 0x353041, 0x464154, 0x514858, 0x615460, 0x2C2A38, // cracked flagstones
            0x563D4A, 0x471D34, 0x67223A, 0x514353,                            // rubble, faded red cloth
            0x37493C, 0x59604A, 0x727452, 0x414D51, 0x527278, 0x85705B, 0xB18D6B, 0x9E886C, // descent peat, paths
            0x39454A, 0x525B5A, 0x687273, 0x858483, 0xA38F74, 0xBBA079, 0x747052, 0x9A7850, // valley stone, sandstone
            0x33596C, 0x54777C, 0x89AFA9, 0xADC2B3, 0x344350, 0x58616A, 0xE5B777, 0x333638, // river, roofs, windows
            0x31414A, 0x615B4F, 0x788478 // inner gate timbers and bronze
        };

        sealed class SolvathMesh
        {
            public readonly List<Vector3> vertices = new();
            public readonly SortedDictionary<int, List<int>> faces = new();
            public void Face(int swatch, Vector3 a, Vector3 b, Vector3 c)
            {
                if (!faces.TryGetValue(swatch, out var list)) faces[swatch] = list = new List<int>();
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                list.Add(i); list.Add(i + 1); list.Add(i + 2);
            }
            public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Face(s, a, b, c); Face(s, a, c, d);
            }
            public void Box(int s, Vector3 p, Vector3 size, Quaternion r)
            {
                Vector3 h = size * .5f;
                Vector3 At(int x, int y, int z) => p + r * Vector3.Scale(h, new Vector3(x, y, z));
                Vector3 a = At(-1,-1,-1), b = At(1,-1,-1), c = At(1,-1,1), d = At(-1,-1,1);
                Vector3 A = At(-1,1,-1), B = At(1,1,-1), C = At(1,1,1), D = At(-1,1,1);
                Quad(s, a, b, B, A); Quad(s, b, c, C, B); Quad(s, c, d, D, C); Quad(s, d, a, A, D);
                Quad(s, A, B, C, D); Quad(s, a, d, c, b);
            }
            public void Tube(int shade, int light, Vector3 a, Vector3 b, float r0, float r1, int sides = 6)
            {
                var dir = b - a;
                if (dir.sqrMagnitude < .00001f) return;
                Quaternion tilt = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                Vector3 R(float angle) => tilt * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int k = 0; k < sides; k++)
                {
                    var x = R(k * Mathf.PI * 2 / sides);
                    var y = R((k + 1) * Mathf.PI * 2 / sides);
                    int s = k < (sides + 1) / 2 ? shade : light;
                    Quad(s, a + x * r0, b + x * r1, b + y * r1, a + y * r0);
                    if (r1 > .025f) Face(light, b, b + y * r1, b + x * r1);
                    if (r0 > .025f) Face(shade, a, a + x * r0, a + y * r0);
                }
            }
            public void Gem(int shade, int light, Vector3 p, Vector3 size, float turn = 0f)
            {
                int n = 6;
                var top = p + new Vector3(size.x * .12f, size.y, -size.z * .11f);
                var low = p - new Vector3(0, size.y * .52f, 0);
                for (int i = 0; i < n; i++)
                {
                    float a = turn + i * Mathf.PI * 2 / n, b = turn + (i + 1) * Mathf.PI * 2 / n;
                    var x = p + new Vector3(size.x * Mathf.Cos(a), (i % 2) * size.y * .12f, size.z * Mathf.Sin(a));
                    var y = p + new Vector3(size.x * Mathf.Cos(b), ((i + 1) % 2) * size.y * .12f, size.z * Mathf.Sin(b));
                    Face(i % 3 == 0 ? shade : light, x, top, y);
                    Face(i % 3 == 0 ? light : shade, y, low, x);
                }
            }
            public void Disc(int swatch, Vector3 p, float rx, float rz, int n = 18)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                    Face(swatch, p, p + new Vector3(rx * Mathf.Cos(a), 0, rz * Mathf.Sin(a)),
                        p + new Vector3(rx * Mathf.Cos(b), 0, rz * Mathf.Sin(b)));
                }
            }
        }

        void BuildAeloriaWorld()
        {
            if (solvathRoot) return;
            solvathRoot = new GameObject("Solvath • Ashward Basin");
            solvathRng = new System.Random(2044);
            solvathPaint = new Dictionary<int, Material>();
            ResetAeloriaHouseRegistry();
            BuildSolvathGround();
            BuildSolvathSettlement();
            BuildSolvathForest();
            BuildSolvathRuins();
            BuildSolvathSpire(false);
            BuildSolvathSpire(true);
            BuildSolvathDock();
            BuildSolvathSwarms();
            BuildSolvathWeathering();
            BuildSolvathJourney();
            BuildUpperSolvathFinish();
            BuildSolvathValleyDescent();
            BuildSolvathWildlands();
            BuildSolvathCivicWorld();BuildCharterlightCampus();
            BuildSolvathFrontier();
            BuildSolvathFrontierSettlements(SolvathFrontierAnchors,SolvathFrontierGround);
            BuildSolSpriteArt();
            BuildAeloriaGrimoireChests();
            AddAeloriaOverworldGrimoireChests();
            BuildAeloriaSunbeams();
        }

        void DisposeAeloriaWorld()
        {
            ResetAeloriaHouseRegistry();
            DisposeSolvathFrontier();
            if (solvathRoot) { solvathRoot.SetActive(false); Destroy(solvathRoot); solvathRoot = null; }
            foreach (var r in solvathResources) if (r) Destroy(r);
            solvathResources.Clear(); ClearAeloriaPixelWaterState(); solvathSwarms.Clear(); solvathSwarmBases.Clear(); aelAmbientGraphicsLights.Clear(); aelSunbeams.Clear();
            solvathPaint?.Clear();
            solSprites.Clear(); solCampSprite=null; solAtlasUv=null;
        }

        // Unscaled presentation clocks for ripples, sunlit dust, and fireflies.
        void TickAeloriaWorld(float seconds)
        {
            TickAeloriaPixelWater(seconds);
            TickSolSpriteArt(seconds);
            TickAeloriaSunbeams();
            for (int i = 0; i < solvathSwarms.Count; i++)
            {
                var swarm=solvathSwarms[i];
                if(!swarm||!swarm.gameObject.activeSelf)continue;
                float a = seconds * (.28f + .04f * (i % 5)) + i * 1.71f;
                swarm.position = solvathSwarmBases[i] + new Vector3(Mathf.Sin(a) * .74f, Mathf.Cos(a * 1.33f) * .48f, Mathf.Cos(a) * .64f);
                swarm.rotation = Quaternion.Euler(0, seconds * 4f + i * 31f, 0);
            }
        }

        float SolR(float min = 0, float max = 1) => Mathf.Lerp(min, max, (float)solvathRng.NextDouble());
        GameObject SolObject(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(solvathRoot.transform, false);
            return go;
        }
        Material SolPigment(int swatch)
        {
            if (solvathPaint.TryGetValue(swatch, out var stored)) return stored;
            if(swatch>=HouseSwatchBase&&swatch<HouseSwatchBase+HouseSwatchCount){
                var surface=CreateHousingMaterial(swatch);
                solvathResources.Add(surface);solvathPaint.Add(swatch,surface);
                return surface;
            }
            Shader shader = Resources.Load<Shader>("AeloriaWeatheredWorld");
            if (!shader || !shader.isSupported) shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
            int rgb = SolvathPalette[swatch];
            var color = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            var material = new Material(shader) { name = "Solvath pigment / " + swatch };
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Surface"))
            {
                float surface = swatch <= 5 ? 0 : swatch <= 11 || swatch == 25 || swatch == 29 || swatch >= 49 ? 1 :
                    swatch <= 17 ? 2 : (swatch is 22 or 23 or 26 or 27 or 28) ? 3 : 4;
                if (swatch >= 52) surface = swatch <= 59 ? 0 : swatch is 68 or 69 ? 5 :
                    swatch is 70 or 71 ? 6 : swatch == 74 ? 3 : swatch is 76 or 77 ? 1 : 4;
                material.SetFloat("_Surface",surface);
            }
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            solvathResources.Add(material);
            return solvathPaint[swatch] = material;
        }
        Transform SolRender(string label, SolvathMesh batch, bool collision = false)
        {
            var go = SolObject(label);
            var mesh = new Mesh { name = label, indexFormat = batch.vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(batch.vertices);
            mesh.subMeshCount = batch.faces.Count;
            var materials = new Material[batch.faces.Count];
            int i = 0;
            foreach (var pair in batch.faces)
            {
                mesh.SetTriangles(pair.Value, i, false);
                materials[i++] = SolPigment(pair.Key);
            }
            mesh.RecalculateBounds(); mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (collision) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            solvathResources.Add(mesh);
            return go.transform;
        }
        void SolSolid(string label, Vector3 center, Vector3 size)
        {
            var item = SolObject(label);
            item.transform.position = center;
            item.AddComponent<BoxCollider>().size = size;
        }
        static float SolHeight(float x,float z)=>InCharterlightCampusXZ(x,z)?CharterlightCampusFloor(x,z):InSolvathFrontierXZ(x,z)?SolvathFrontierGround(x,z):SolvathWildlandsSurface(x,z,SolvathJourneyHeight(x,z));

        void BuildSolvathGround()
        {
            const int n=4, tile=48;
            for(int strip=(int)SolvathSouth;strip<SolvathNorth;strip+=tile)
            {
                int end=Mathf.Min(strip+tile,(int)SolvathNorth);
                var land=new SolvathMesh();
                for(int z=strip;z<end;z+=n)
                for(int x=-(int)SolvathHalfWidth;x<SolvathHalfWidth;x+=n)
                {
                    Vector3 a=new(x,SolHeight(x,z),z),b=new(x+n,SolHeight(x+n,z),z);
                    Vector3 c=new(x+n,SolHeight(x+n,z+n),z+n),d=new(x,SolHeight(x,z+n),z+n);
                    float noise=Mathf.PerlinNoise(x*.057f+4.4f,z*.061f+9.1f);
                    land.Quad(noise>.63f?3:noise>.46f?2:noise>.31f?1:0,a,d,c,b);
                }
                SolRender("Solvath terrain / "+strip+" to "+end,land,true);
            }
            float length=SolvathNorth-SolvathSouth, middle=(SolvathNorth+SolvathSouth)*.5f;
            BuildWildlandsWestBoundary(SolvathSouth,SolvathNorth,false);
            SolSolid("East watershed limit",new Vector3(SolvathHalfWidth-1,2,middle),new Vector3(1,25,length));

            SolSolid("South ridge limit",new Vector3(0,2,SolvathSouth+1),new Vector3(2*SolvathHalfWidth,25,1));
            var roads=new SolvathMesh();
            SolTrail(roads,SolvathDensifyPath(SolvathNorthRoad),5.6f);
            SolTrail(roads,SolvathDensifyPath(SolvathBellTrail),3.2f);
            SolTrail(roads,SolvathDensifyPath(SolvathRefugeTrail),3.4f);
            SolTrail(roads,SolvathDensifyPath(SolvathRimTrail),2.9f);
            SolTrail(roads,SolvathDensifyPath(SolvathOverlookTrail),3.1f);
            SolTrail(roads,new[]{new Vector2(1,SolTravelOldZ(96)),new Vector2(7,SolTravelOldZ(97)),new Vector2(11,SolTravelOldZ(101)),
                new Vector2(17,SolTravelOldZ(104)),new Vector2(22,SolTravelOldZ(106))},3.7f);
            SolTrail(roads,new[]{new Vector2(-1,-7),new Vector2(-6.5f,-11),new Vector2(-12,-11)},3);
            SolTrail(roads,new[]{new Vector2(0,-8),new Vector2(7,-6.8f),new Vector2(12,-8)},3);
            SolTrail(roads,new[]{new Vector2(0,SolTravelOldZ(62)),new Vector2(7,SolTravelOldZ(64)),new Vector2(12,SolTravelOldZ(65)),
                new Vector2(17,SolTravelOldZ(66)),new Vector2(21,SolTravelOldZ(67)),new Vector2(27,SolTravelOldZ(68))},3.7f);
            SolRender("Ashward silt, pilgrims' road and side trails",roads);
            var water=new SolvathMesh();
            foreach(var spot in new[]{new Vector2(-14,44),new Vector2(35,52),new Vector2(-18,78),new Vector2(23,112),new Vector2(-12,-29)})
            {
                float z=SolTravelOldZ(spot.y);
                var p=new Vector3(spot.x,SolHeight(spot.x,z)+.076f,z);
                float x=Mathf.Abs(spot.x)>19?8:5.2f;
                water.Disc(12,p,x,6.6f);
                water.Disc(13,p+Vector3.up*.01f,x*.8f,5);
                for(int i=0;i<12;i++)
                {
                    var streak=p+new Vector3(SolR(-x*.68f,x*.68f),.021f,SolR(-3.2f,3.2f));
                    water.Disc(i%5==0?15:14,streak,SolR(.4f,1.4f),SolR(.013f,.05f),6);
                }
            }
            SolRender("Seep pools / still reflections",water);
        }
        static void SolTrail(SolvathMesh b, Vector2[] path, float width)
        {
            Vector3[] previous = null;
            for (int s = 0; s < path.Length; s++)
            {
                var direction = (path[Mathf.Min(s + 1, path.Length - 1)] - path[Mathf.Max(0, s - 1)]).normalized;
                var side = new Vector2(direction.y, -direction.x);
                Vector3[] row = new Vector3[5];
                for (int j = 0; j < row.Length; j++)
                {
                    var p = path[s] + side * (width * (j - 2) / 4f + (j is 0 or 4 ? .27f * Mathf.Sin(s * 3.12f) : 0));
                    row[j] = new Vector3(p.x, SolHeight(p.x, p.y) + .028f, p.y);
                }
                if (previous != null)
                    for (int j = 0; j < 4; j++) b.Quad((j is 0 or 3) ? 3 : (s + j) % 5 == 0 ? 5 : 4, previous[j], row[j], row[j + 1], previous[j + 1]);
                previous = row;
            }
        }
        void BuildSolvathSettlement()
        {
            var hamlet = new SolvathMesh();
            SolCabin(hamlet, new Vector3(-11, 0, -11), -14, false);
            SolCabin(hamlet, new Vector3(12.5f, 0, -9), 21, true);
            SolCabin(hamlet, new Vector3(-14.5f, 0, 1.5f), -23, true);
            SolCabin(hamlet, new Vector3(14.5f, 0, 3), 24, false);
            SolCabin(hamlet, new Vector3(-19.5f, 0, -24), 13, false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    var p = new Vector3(side * (7.6f + .65f * j), .06f, -18 - 2.8f * j);
                    hamlet.Tube(24, 35, p, p + Vector3.up * (1.14f + j * .1f), .161f, .096f);
                    hamlet.Gem(26, 28, p + Vector3.up * 1.33f, new Vector3(.14f, .18f, .14f), j);
                }
                SolLantern(hamlet, new Vector3(side * 5.2f, 0, -5.6f), true);
                SolLantern(hamlet, new Vector3(side * 6.4f, 0, 7.5f), true);
            }
            var stove = new Vector3(-8.2f, 0, -5.1f);
            SolRing(hamlet, stove, 1.16f, 11, 32, 33);
            hamlet.Disc(24, stove + Vector3.up * .021f, 1.02f, 1.02f);
            SolAddSprite(stove + Vector3.up*.025f,2.35f,2.6f,10);
            SolLight("Ashward brazier warm bounce", stove + Vector3.up * .8f, new Color(1f, .52f, .24f), 2.3f, 8f, decorative:true);
            SolRender("Ashward • patched bark huts and market stoops", hamlet);
        }
        void SolCabin(SolvathMesh b, Vector3 p, float yaw, bool shelter)
        {
            p.y = SolHeight(p.x, p.z);
            var rotate = Quaternion.Euler(0, yaw, 0);
            Vector3 At(float x, float y, float z) => p + rotate * new Vector3(x, y, z);
            b.Box(30, At(0,.16f,0), new Vector3(6.8f,.32f,5.7f), rotate);
            b.Box(7, At(0,1.42f,1.43f), new Vector3(5.7f,2.45f,2.9f), rotate);
            b.Box(8, At(-2.18f,1.38f,-1), new Vector3(1.32f,2.48f,2.4f), rotate);
            b.Box(8, At(2.18f,1.38f,-1), new Vector3(1.32f,2.48f,2.4f), rotate);
            b.Box(26, At(0,1.33f,-.079f), new Vector3(1.35f,1.6f,.16f), rotate);
            b.Box(28, At(0,1.54f,-.17f), new Vector3(.24f,.84f,.07f), rotate);
            for (int k = -3; k <= 3; k++)
            {
                float x = k * .9f;
                float top = 4.22f - Mathf.Abs(x) * .08f;
                float lip = 2.24f + .17f * Mathf.Sin(k * 2.7f);
                b.Quad(k % 3 == 0 ? 9 : 8, At(x-.48f,lip,-3.28f), At(x+.48f,lip,-3.22f), At(x+.48f,top,.33f), At(x-.48f,top,.33f));
                b.Quad(k % 3 == 0 ? 10 : 9, At(x-.48f,top,.33f), At(x+.48f,top,.33f), At(x+.48f,lip,3.22f), At(x-.48f,lip,3.28f));
                b.Tube(6, 7, At(x-.41f,lip-.06f,-3.29f), At(x-.41f,top-.06f,.34f), .038f, .045f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(6, 8, At(side * 2.98f,.12f,-2.73f), At(side * 2.74f,2.61f,-2.75f), .144f,.103f);
                b.Box(25, At(side * 2.18f,1.62f,-2.26f), new Vector3(.57f,.57f,.19f), rotate);
                b.Box(27, At(side * 2.18f,1.64f,-2.38f), new Vector3(.38f,.32f,.05f), rotate);
                b.Gem(31, 33, At(side * 3.26f,.34f,-1.55f), new Vector3(.43f,.48f,.39f), side);
            }
            if (shelter)
            {
                b.Quad(29, At(-3.23f,2.4f,-2.7f), At(3.13f,2.37f,-2.7f), At(3.24f,1.82f,-5.22f), At(-3.03f,1.82f,-5.22f));
                for (int i = -3; i < 3; i++)
                    b.Quad(i % 3 == 0 ? 26 : 24, At(i,2.42f,-2.78f), At(i+1,2.4f,-2.78f), At(i+1,1.86f,-5.28f), At(i,1.86f,-5.28f));
                b.Tube(24, 25, At(-2.91f,.1f,-5.22f), At(-3.03f,1.82f,-5.22f),.065f,.059f);
                b.Tube(24, 25, At(3.09f,.1f,-5.22f), At(3.24f,1.82f,-5.22f),.065f,.059f);
            }
            b.Box(24, At(-.24f,.52f,-3.55f), new Vector3(1.17f,.64f,.65f), rotate);
            b.Box(25, At(-.24f,.87f,-3.55f), new Vector3(1.24f,.105f,.72f), rotate);
            SolSolid("Bark house side walls", At(0,1.29f,.45f), new Vector3(5.3f,2.46f,4.1f));
        }
        void SolLantern(SolvathMesh b, Vector3 p, bool amber)
        {
            p.y=SolHeight(p.x,p.z);
            SolAddSprite(p,.94f,2.55f,5);
            b.Disc(amber?4:19,p+Vector3.up*.043f,.82f,.7f,9);
        }
        // These footings sit the pole on the surface chosen by its builder. The
        // generic valley height cannot see Solvath's city terrain or bridge caps.
        void SolLanternOnFooting(SolvathMesh b, Vector3 support)
        {
            b.Box(61,support+Vector3.up*.005f,new Vector3(.49f,.27f,.46f),Quaternion.identity);
            b.Box(64,support+Vector3.up*.139f,new Vector3(.54f,.053f,.51f),Quaternion.identity);
            SolAddSprite(support+Vector3.up*.155f,.94f,2.55f,5);
        }
        void SolLight(string label, Vector3 where, Color hue, float power, float reach, bool decorative=false)
        {
            var item = SolObject(label);
            item.transform.position = where;
            var light = item.AddComponent<Light>();
            light.type = LightType.Point; light.color = hue; light.intensity = power; light.range = reach; light.shadows = LightShadows.None;
            if(decorative)TrackAeloriaAmbientFill(light);
        }
        static void SolRing(SolvathMesh b, Vector3 p, float r, int pieces, int dark, int light)
        {
            for (int k = 0; k < pieces; k++)
            {
                float a = k * Mathf.PI * 2 / pieces;
                float z = Mathf.Sin(a), x = Mathf.Cos(a);
                if ((k + pieces) % 7 == 0) continue;
                var q = p + new Vector3(r * x, .039f, r * z);
                b.Box(k % 4 == 0 ? light : dark, q, new Vector3(.23f + r * .02f,.047f, r / pieces * 4.3f), Quaternion.Euler(0,-a * Mathf.Rad2Deg,0));
            }
        }

        static bool SolWidowClear(float x,float z,float radius)
        {
            if ((x-27)*(x-27)+(z-68)*(z-68) < radius*radius) return true;
            return x >= 5f && x <= 30 && Mathf.Abs(z-(64f+(x-6f)*.182f)) < 4.5f;
        }
        void BuildSolvathForest()
        {
            for (int band = 0; band < 5; band++)
            {
                var woods = new SolvathMesh();
                float baseZ = -51 + 41 * band;
                for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 3; row++)
                for (int tree = 0; tree < 5; tree++)
                {
                    float z = baseZ + tree * 8f + SolR(-2, 3);
                    float x = side * (19f + row * 16f + SolR(-2, 4));
                    if (SolWidowClear(x,z,17) || (z > 91 && z < 118 && x > 0 && x < 34) ||
                        (z > -30 && z < 11 && Mathf.Abs(x) < 22)) continue;
                    float h = row == 0 ? SolR(9,19) : SolR(14,29);
                    z=SolTravelOldZ(z);
                    if(SolvathVistaClear(x,z))continue;
                    SolTree(woods, new Vector3(x, SolHeight(x,z), z), h, row == 0 && tree % 3 == band % 3, row == 2);
                }
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 11; i++)
                {
                    float z = baseZ + SolR(2,39), x = side * SolR(6.7f,15.8f);
                    if (SolWidowClear(x,z,13.5f) || (Mathf.Abs(z - 17) < 10 && Mathf.Abs(x) < 11.5f)
                        || (Mathf.Abs(z - 88) < 12 && Mathf.Abs(x) < 12.5f)
                        || (x > 0 && z > 94 && z < 118)) continue;
                    z=SolTravelOldZ(z);
                    if(SolvathVistaClear(x,z))continue;
                    var p = new Vector3(x, SolHeight(x,z), z);
                    float radius = SolR(.25f,1.13f);
                    SolAddSprite(p,radius*2.75f,SolR(.42f,1.34f),i%4==0?9:i%3==0?15:7);
                    SolAddSprite(p + new Vector3(.41f,.01f,-.23f),1.15f,1.02f,8);
                    if (i % 2 == 0)
                    {
                        for (int j = 0; j < 6; j++)
                        {
                            var t = p + new Vector3(SolR(-1.7f,1.7f), .027f, SolR(-1.7f,1.7f));
                            woods.Disc(j % 5 == 0 ? 39 : 37, t, SolR(.04f,.18f), SolR(.03f,.105f), 5);
                        }
                    }
                }
                SolRender("Forest belt " + (band + 1) + " • pines and nettle-light", woods);
            }
            var rear = new SolvathMesh();
            for (int side = -1; side <= 1; side += 2)
            for (int j = 0; j < 7; j++)
            {
                float x = side * (30 + 7.4f * j), z = SolTravelOldZ(127 + SolR(3,15));
                if(SolvathVistaClear(x,z))continue;
                var p = new Vector3(x, SolHeight(x, z), z);
                rear.Gem(41,15,p,new Vector3(SolR(6,12),SolR(14,31),SolR(5,13)), SolR(0,6));
                SolTree(rear, p, SolR(18,35), j % 5 == 0, true);
            }
            SolRender("Distant ragged ridgeline", rear);
        }
        void SolTree(SolvathMesh b, Vector3 p, float h, bool garnet, bool faint)
        {
            float trunk = h*(garnet?.077f:.044f);
            // Maintain the original trunk collision envelope underneath the camera-facing 2D silhouette.
            if(!faint) SolSolid("Root collision below pixel tree",p+Vector3.up*1.35f,new Vector3(trunk*1.92f,3,trunk*1.92f));
            int art=garnet?3:!faint&&SolR()<.19f?4:(int)SolR(0,2.99f);
            int canopySeed=(Mathf.RoundToInt(p.x*59f)^Mathf.RoundToInt(p.z*73f))&7;
            if(p.z>=305 && (garnet||canopySeed<3)) art=p.x<0?16:17;
            float width=h*(art<3?.65f:art>=16?.87f:.77f);
            SolAddSprite(p,width,h,art);
            if(!faint && p.z>5 && p.z<SolTravelOldZ(109) && !SolWidowClear(p.x,p.z>371?p.z-SolvathJourneyInsert:p.z,15)) {
                SolAddSprite(p+new Vector3(Mathf.Sign(-p.x)*1.24f,.075f,-.31f),1.6f,.78f,7);
                SolAddSprite(p+new Vector3(.72f,.08f,-.49f),.93f,.71f,8);
            }
        }
        void BuildSolvathRuins()
        {
            var ruins = new SolvathMesh();
            SolRing(ruins, new Vector3(0,0,17), 8.6f, 42,31,34);
            SolRing(ruins, new Vector3(0,0,SolvathReturnArena.z), 10.2f, 45,31,33);
            SolArch(ruins, new Vector3(0,0,33), 6.8f, 11.5f, 1.24f, 1.9f, 0f, false);
            SolArch(ruins, new Vector3(0,0,SolTravelOldZ(74)), 7.1f, 15.3f, 1.20f, 2.02f, 0f, true);
            SolArch(ruins, new Vector3(-15.8f,0,51), 5.2f, 11.2f, .98f, 1.35f, 26f, true);
            SolArch(ruins, new Vector3(44.8f,0,SolTravelOldZ(63)), 4.2f, 8.8f, .84f, 1.02f,-14f,false);
            for (int side = -1; side <= 1; side += 2)
            {
                SolLantern(ruins,new Vector3(side * 5.3f,0,33),true);
                SolLantern(ruins,new Vector3(side * 7.7f,0,SolTravelOldZ(72)),true);
                for (int j = 0; j < 4; j++)
                {
                    float x = side * (13.6f + j * 2.26f), z = 73 + j * .83f;
                    if (SolWidowClear(x,z,13.5f)) continue;
                    z=SolTravelOldZ(z);
                    var foot = new Vector3(x,SolHeight(x,z),z);
                    ruins.Box(31,foot + Vector3.up * SolR(.5f,1.2f),
                        new Vector3(2.4f,SolR(1.4f,2.4f),1.29f),Quaternion.Euler(0,side * -16f,SolR(-13f,13f)));
                    ruins.Gem(30,33,foot + new Vector3(.64f,.12f,1.27f),new Vector3(.97f,.75f,.78f),j);
                    var candle = foot + new Vector3(.1f,.48f,-1.54f);
                    ruins.Tube(25,27,candle - Vector3.up * .19f,candle,.069f,.058f);
                    ruins.Gem(26,28,candle + Vector3.up * .104f,new Vector3(.048f,.101f,.047f));
                }
            }
            // Keep the clearing and its navigation for old saves, but remove the boss arena markings.
            for(int j=0;j<11;j++){SolR(6.5f,11.3f);SolR(.71f,2.2f);SolR(.25f,.72f);}
            SolRender("Ruin gates • ribbed vault fragments and stone rings",ruins);
        }
        void SolArch(SolvathMesh b, Vector3 center, float half, float high, float radius, float depth, float yaw, bool broken)
        {
            var rotate = Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z) => center + rotate * new Vector3(x,y,z);
            float shoulder = high * .58f;
            for (int side = -1; side <= 1; side += 2)
            {
                var floor = At(half*side,0,0);
                b.Box(30,floor + Vector3.up * .22f,new Vector3(radius*2.75f,.44f,depth * 1.75f),rotate);
                for (float y = .6f; y < shoulder; y += .59f)
                {
                    float n = SolR(-.061f,.061f);
                    b.Box((int)(31 + SolR(0,2.99f)),At(half*side+n,y,0),new Vector3(radius*(1.66f-y*.041f),.561f,depth + n),rotate);
                }
                for (int rib = -1; rib <= 1; rib++)
                {
                    var arr = new Vector3[9];
                    int last = broken && side > 0 ? 5 : 8;
                    for (int i = 0; i <= last; i++)
                    {
                        float t = i / 8f;
                        arr[i] = At(side * half * (1-t*t) + rib * .09f,Mathf.Lerp(shoulder,high,t),rib * depth * .34f);
                        if (i > 0) b.Tube(rib == 0 ? 30 : 32,rib == 0 ? 31 : 33,arr[i-1],arr[i],radius * .47f,radius * .45f,5);
                    }
                }
                SolSolid("Ancient gate pier", floor + Vector3.up * 1.25f,new Vector3(radius*1.65f,2.5f,depth*1.3f));
            }
            if (!broken)
            {
                b.Gem(24, 27, At(0,high-.16f,-depth*.28f),new Vector3(.38f,.76f,.29f),.3f);
                b.Tube(26,27,At(0,high-.5f,-depth*.38f),At(0,high-1.92f,-depth*.38f),.039f,.014f,4);
            }
        }
        void BuildSolvathSpire(bool monumental)
        {
            var spire = new SolvathMesh();
            // The larger root starts behind the arena/interaction point; the walk-through arch stays clear.
            float z = monumental ? RootCourt.z : 0f;
            var center = new Vector3(0,0,z);
            float rx = monumental ? 10.2f : 4.98f;
            float top = monumental ? 46f : 9.5f;
            float glyphZ = z + (monumental ? 4.7f : .45f);
            SolRing(spire,center,monumental ? 8.8f : 3.4f,monumental ? 48 : 26,32,26);
            SolRing(spire,center,monumental ? 6.7f : 2.75f,monumental ? 38 : 22,24,25);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    float size = monumental ? 1 : .51f;
                    var foot = center + new Vector3(side * (rx + .93f * j), .1f, (j-.8f) * 2.1f * size);
                    var trunk = center + new Vector3(side * (rx*.8f - .13f*j), top*.31f, 4.8f*size + j*.9f*size);
                    var inner = center + new Vector3(side * (rx*.47f - .26f*j), top*.64f + j*.46f*size, 6.2f*size + j*size);
                    var tip = center + new Vector3(side * (rx*.27f - .42f*j), top*.87f - 3f*j*size, 4.2f*size + .84f*j*size);
                    var pinnacle = center + new Vector3(side * (2.11f - j*.67f)*size, top - j*6.8f*size, 6f*size);
                    float r = (monumental ? 2.48f : .62f) * (1-.24f*j);
                    spire.Tube(j == 0 ? 7 : 30,32, foot,trunk,r,r*.81f);
                    spire.Tube(7,j == 0 ? 9 : 31,trunk,inner,r*.81f,r*.56f);
                    spire.Tube(6,32,inner,tip,r*.56f,r*.31f);
                    spire.Tube(7,33,tip,pinnacle,r*.31f,.037f);
                    var rootTip = foot + new Vector3(side * 5.78f * size,.18f,-4.5f * size);
                    var joint = rootTip + new Vector3(-side * 1.5f * size,.94f*size,-.24f*size);
                    spire.Tube(6,31,Vector3.Lerp(foot,trunk,.12f),joint,r*.65f,r*.36f);
                    spire.Tube(7,8,joint,rootTip,r*.36f,.09f);
                    var ribbonA = Vector3.Lerp(foot,trunk,.13f) - Vector3.forward * r*.68f;
                    var ribbonB = trunk - Vector3.forward * r*.67f;
                    var ribbonC = inner - Vector3.forward * r*.43f;
                    var ribbonD = tip - Vector3.forward * r*.24f;
                    spire.Tube(24,26,ribbonA,ribbonB,.12f*size,.15f*size,5);
                    spire.Tube(25,27,ribbonB,ribbonC,.15f*size,.087f*size,5);
                    spire.Tube(25,26,ribbonC,ribbonD,.086f*size,.038f*size,5);
                    if(j==0) SolSolid("Root-Spire anchor",foot + Vector3.up * 1.65f,
                        new Vector3(r*1.6f,3.2f,r*1.65f));
                }
                float y = monumental ? 21f : 5.85f;
                spire.Tube(31,33,new Vector3(side*rx*.59f,y*.57f,glyphZ),new Vector3(side*rx*.27f,y*1.24f,glyphZ),.18f,.085f,5);
                spire.Tube(26,28,new Vector3(side*rx*.36f,y*.95f,glyphZ-.12f),new Vector3(side*rx*.2f,y*1.36f,glyphZ-.12f),.079f,.043f,5);
            }
            Vector3 core = new(0,monumental ? 20.4f : 4.48f,glyphZ);
            spire.Gem(26,28,core,monumental ? new Vector3(2.8f,6.2f,1.94f) : new Vector3(.66f,1.27f,.45f),.3f);
            float gr = monumental ? 8.5f : 2.44f;
            for (int i = 0; i < 12; i++)
            {
                float a = i*Mathf.PI*2/12, b = (i+1)*Mathf.PI*2/12;
                var A = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                var B = new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                var plane = core - new Vector3(0,0,monumental ? 2.35f : .71f);
                spire.Tube(25,i%3==0 ? 28 : 27,plane+A*gr,plane+B*gr,(monumental?.100f:.065f),(monumental?.100f:.065f),5);
                if (i % 2 == 0)
                {
                    var C = new Vector3(Mathf.Cos(a + Mathf.PI * 2 / 3),Mathf.Sin(a + Mathf.PI * 2 / 3),0);
                    spire.Tube(24,26,plane+A*gr*.76f,plane+C*gr*.76f,monumental?.058f:.036f,monumental?.058f:.036f,4);
                    spire.Gem(26,28,plane+A*gr*1.095f,new Vector3(gr*.022f,gr*.035f,gr*.019f),a);
                }
            }
            SolLight(monumental ? "Root-Spire relic glow" : "Ashward amber relay glow", new Vector3(0,3.05f,z+.65f), new Color(1f,.68f,.32f),monumental ? 4.8f : 2.7f,monumental ? 14f : 8f);
            SolRender(monumental ? "Root-Spire • colossal amber seal" : "Ashward relay • saplight arch",spire);
        }
        void BuildSolvathDock()
        {
            var port = new SolvathMesh();
            var land = new Vector3(Dock.x,.13f,Dock.z);
            for (int j = -5; j <= 6; j++)
            {
                var p = land + new Vector3(j * .82f, .005f * j, .11f * Mathf.Cos(j));
                port.Box(j%4==0 ? 24 : 35,p,new Vector3(.788f,.19f,4.45f),Quaternion.Euler(0,j%3==0 ? -1.4f : .7f,0));
            }
            for (int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                var p=land+new Vector3(i*4.45f,-.37f,j*2.13f);
                port.Tube(6,24,p,p+Vector3.up*1.73f,.178f,.102f);
                port.Gem(25,27,p+Vector3.up*1.48f,new Vector3(.12f,.178f,.11f));
            }
            SolSolid("Wind-skiff landing • walkable",land + new Vector3(0,-.03f,0),new Vector3(10,.22f,4.32f));
            var skiff = new Vector3(26.1f,.88f,SolTravelOldZ(111.5f));
            Vector3 A = skiff + new Vector3(-2.7f,.75f,0), B = skiff + new Vector3(0,0,-1.17f),
                    C = skiff + new Vector3(4.3f,1.3f,.05f), D = skiff + new Vector3(0,.07f,1.37f),
                    keel = skiff - Vector3.up * .77f;
            port.Face(24, A, B, keel); port.Face(25,B,C,keel); port.Face(6,C,D,keel); port.Face(35,D,A,keel);
            port.Quad(7,A,D,C,B);
            port.Tube(25,27,A,B,.073f,.081f);port.Tube(25,27,B,C,.081f,.052f);port.Tube(25,26,C,D,.052f,.085f);port.Tube(24,25,D,A,.085f,.073f);
            var foot = skiff + new Vector3(.74f,.16f,.04f);
            var peak = skiff + new Vector3(1.31f,7.3f,.35f);
            port.Tube(24,26,foot,peak,.134f,.051f);
            var tail = skiff + new Vector3(-3.47f,2.45f,-.47f);
            var sail = skiff + new Vector3(-1.18f,3.94f,-1.56f);
            port.Face(26,peak,sail,tail);
            port.Face(25,peak,skiff+new Vector3(1.05f,2.12f,-.09f),sail);
            port.Face(27,tail,sail,skiff+new Vector3(1.05f,2.12f,-.09f));
            port.Tube(24,26,peak,tail,.054f,.036f);
            port.Tube(29,25,A,land+new Vector3(.38f,1.05f,1.89f),.040f,.045f,5);
            SolLight("Dock guiding light",land+new Vector3(-2.1f,1.3f,1.72f),new Color(1f,.61f,.32f),2.7f,7f);
            SolRender("Wind-skiff berth • boardwalk, sail and mooring",port);
        }

        void BuildSolvathWeathering()
        {
            var stones = new SolvathMesh();
            for (int row = 0; row < 142; row++)
            {
                float z = -38 + row * 1.08f;
                float line = z < -26 ? .44f : z < -15 ? -.55f : z < 32 ? -.08f : Mathf.Sin(z * .055f) * .87f;
                if ((row > 50 && row < 104 && row % 12 > 6) || (row % 17 == 8)) continue;
                for (int j = -2; j <= 2; j++)
                {
                    float x = line + j * .975f + SolR(-.18f,.19f);
                    if (j*j==4 && (row + j + 1) % 4 < 2) continue;
                    if (Mathf.Abs(z-17)<6 || Mathf.Abs(z-88)<8 || Mathf.Abs(z-106)<5) continue;
                    if (j*j==4 && SolR()>.63f) continue;
                    var p = new Vector3(x,.038f,SolTravelOldZ(z)+SolR(-.12f,.12f));
                    SolFlagstone(stones, p, SolR(.75f,1.08f),SolR(.78f,1.04f),SolR(-8,8),row+j);
                    if ((row+j)%4==0)
                    {
                        var q = p + new Vector3(.18f,.013f,.39f);
                        stones.Face(47,q,q+new Vector3(.24f,0,-.081f),q+new Vector3(-.13f,0,-.28f));
                    }
                }
            }
            // White-lime traces and pitted red masonry under the marks left in the old yard.
            foreach (float z in new[]{17f, 88f, 106f})
            {
                float radius = z == 106 ? 6f : 8f;
                for (int j=0;j<42;j++)
                {
                    float r = SolR(radius*.49f,radius*.96f);
                    float a = SolR(0,Mathf.PI*2);
                    var p = new Vector3(Mathf.Cos(a)*r,.035f,SolTravelOldZ(z)+Mathf.Sin(a)*r);
                    SolFlagstone(stones,p,SolR(.42f,.92f),SolR(.54f,1.45f),a*Mathf.Rad2Deg,j);
                }
            }
            SolRender("Ashward ash chippings, tessellated cobbles and puddled mortar",stones);

            var transept = new SolvathMesh();
            // Staggered ruin units intentionally frame the main north lane instead of closing it.
            SolBelfry(transept,new Vector3(-15.6f,0,28),18.1f,6f,-8f);
            SolBelfry(transept,new Vector3(18.4f,0,37),24.7f,6.4f,8f);
            SolBelfry(transept,new Vector3(-19.7f,0,SolTravelOldZ(67)),21.2f,6.2f,18f);
            SolBelfry(transept,new Vector3(29.6f,0,SolTravelOldZ(121)),23.8f,5.6f,-6f);

            for(int side=-1;side<=1;side+=2)
            {
                SolPilaster(transept,new Vector3(side*7.7f,0,-18.8f),7.3f,.71f,side,false);
                SolPilaster(transept,new Vector3(side*10.1f,0,13),9f,.89f,-side,true);
                SolPilaster(transept,new Vector3(side*8.9f,0,42.7f),9.8f,.85f,side,true);
                SolPilaster(transept,new Vector3(side*12.9f,0,SolTravelOldZ(86.2f)),8.4f,.77f,side,true);
                SolRuinSkirt(transept,new Vector3(side*9.5f,0,-11),7.4f,3.2f,side*77);
                SolRuinSkirt(transept,new Vector3(side*13.2f,0,41),9.1f,4.9f,side*69);
                SolRuinSkirt(transept,new Vector3(side*11.5f,0,SolTravelOldZ(95)),7.4f,3.1f,side*39);
                SolHangingBanner(transept,new Vector3(side*6.85f,6.08f,-18.8f),3.05f,1.22f,-side);
                SolHangingBanner(transept,new Vector3(side*8.05f,7.65f,42.7f),3.85f,1.5f,-side);
                SolCandleReliquary(transept,new Vector3(side*4.9f,0,side<0?-20.3f:-17.5f),side);
                SolCandleReliquary(transept,new Vector3(side*6.98f,0,side<0?29.7f:34.8f),-side);
                SolCandleReliquary(transept,new Vector3(side*8.15f,0,SolTravelOldZ(73.9f)),side);
                for(int q=0;q<47;q++)
                {
                    float z=SolR(-32,121),x=side*SolR(4.51f,15.3f);
                    if (SolWidowClear(x,z,14) || Mathf.Abs(z-17)<7.5f || Mathf.Abs(z-88)<8 || (side>0 && z>95 && z<118)) continue;
                    z=SolTravelOldZ(z);
                    var p=new Vector3(x,SolHeight(x,z),z);
                    float r=SolR(.21f,1.00f);
                    SolAddSprite(p+Vector3.up*.014f,r*2.18f,r*SolR(.69f,1.17f),q%6==0?15:9);
                    if(q%4==0)
                    {
                        var start=p+new Vector3(SolR(-.37f,.36f),.12f,SolR(-.19f,.21f));
                        transept.Tube(6,8,start,start+new Vector3(side*SolR(-.41f,.31f),SolR(.25f,.83f),SolR(.1f,.53f)),.047f,.013f,4);
                    }
                }
            }
            // Hanging moss silhouette cards on visible abbey and Ashward gate faces, plus brush below.
            SolAddSprite(new Vector3(-15.5f,4.4f,25.7f),7.8f,8.3f,6,false);
            SolAddSprite(new Vector3(18.35f,5.2f,34.63f),8.35f,9.2f,6,false);
            SolAddSprite(new Vector3(-19.76f,4.5f,SolTravelOldZ(64.64f)),6.8f,6.7f,6,false);
            SolAddSprite(new Vector3(-9.7f,.88f,-9.42f),4.9f,4.8f,6,false);
            SolAddSprite(new Vector3(9.8f,.65f,40.77f),4.6f,4.3f,6,false);
            SolRender("Shattered abbey, ragged banners and pilgrim reliquaries",transept);
        }
        void SolFlagstone(SolvathMesh b,Vector3 p,float sx,float sz,float yaw,int variant)
        {
            var q=Quaternion.Euler(0,yaw,0);
            var rim = new Vector3[]{
                new(-.49f,0,-.32f),new(-.32f,0,-.5f),new(.28f,0,-.47f),new(.49f,0,-.28f),
                new(.45f,0,.34f),new(.25f,0,.46f),new(-.37f,0,.45f),new(-.5f,0,.13f)};
            float raise = SolR(.009f,.025f);
            int fill = variant % 7 == 0 ? 46 : variant % 5 == 0 ? 44 : variant % 3 == 0 ? 45 : 43;
            for(int k=0;k<rim.Length;k++)
            {
                var a=p+q*Vector3.Scale(rim[k],new Vector3(sx,1,sz));
                var c=p+q*Vector3.Scale(rim[(k+1)%rim.Length],new Vector3(sx,1,sz));
                float y=raise+((k==1||k==2)? .004f:0);
                b.Quad(k==2||k==3?42:47,a,c,c+Vector3.up*y,a+Vector3.up*y);
                b.Face(k==4&&variant%7==0?45:fill,p+Vector3.up*raise,a+Vector3.up*y,c+Vector3.up*y);
            }
        }
        void SolRuinSkirt(SolvathMesh b,Vector3 p,float width,float high,float yaw)
        {
            var r=Quaternion.Euler(0,yaw,0);
            for(int col=0;col<8;col++)
            {
                float x=(col/7f-.5f)*width;
                float yHigh=high*(.27f+.66f*Mathf.Abs(Mathf.Sin((col-1.2f)*.62f)))+SolR(-.4f,.65f);
                for(float y=.27f;y<yHigh-.13f;y+=.48f)
                {
                    float k=SolR(.035f,.17f);
                    var s = p + r*new Vector3(x+k,y+SolR(-.035f,.035f),SolR(-.07f,.07f));
                    b.Box((int)SolR(42,45),s,new Vector3(width*.13f+SolR(-.17f,.10f),SolR(.335f,.45f),SolR(.58f,1.16f)),r*Quaternion.Euler(SolR(-2,2),0,SolR(-4,4)));
                }
                var top=p+r*new Vector3(x,Mathf.Max(.3f,yHigh-.36f),.04f);
                b.Gem(42,43,top,new Vector3(width*.068f,SolR(.21f,.46f),.52f),SolR(0,6));
            }
        }
        void SolBelfry(SolvathMesh b,Vector3 p,float high,float width,float yaw)
        {
            p.y=SolHeight(p.x,p.z);
            var r=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>p+r*new Vector3(x,y,z);
            float foot=width*.51f;
            for(int side=-1;side<=1;side+=2)
            {
                // Architectural profile at three offsets: stair-foot -> inset walls -> rib -> jagged spire.
                b.Box(42,At(side*foot,.4f,0),new Vector3(2.41f,.79f,4.77f),r);
                b.Box(43,At(side*foot,1.13f,0),new Vector3(1.97f,.66f,3.87f),r);
                b.Box(43,At(side*foot,high*.32f,.92f),new Vector3(1.78f,high*.58f,1.63f),r);
                b.Box(47,At(side*(foot+.49f),high*.30f,0),new Vector3(1.13f,high*.49f,4.12f),r);
                b.Box(44,At(side*foot,high*.61f,.89f),new Vector3(2.02f,.42f,1.88f),r);
                b.Tube(42,46,At(side*(foot+.78f),.58f,-1.36f),At(side*(foot+.46f),high*.56f,-1.36f),.30f,.164f,5);
                b.Tube(43,44,At(side*foot,high*.55f,.72f),At(side*(foot+.1f),high*.79f,.43f),1.13f,.78f,5);
                var cap=At(side*(foot+.1f),high*.78f,.44f);
                float tip=side>0 ? high*.14f : high*.28f;
                b.Gem(42,44,cap,new Vector3(.89f,tip,.88f),side*.4f);
                for(int j=0;j<6;j++)
                {
                    float y=(.22f+j*.064f)*high;
                    b.Box(j%3==0?46:47,At(side*(foot+.19f),y,-.02f),new Vector3(1.1f,.137f,2.80f),r);
                }
                var last=At(side*foot,high*.39f,-.27f);
                for(int j=1;j<=7;j++)
                {
                    var next=At(side*foot*(1-Mathf.Pow(j/7f,1.85f)),Mathf.Lerp(high*.39f,high*.70f,j/7f),-.27f);
                    if (j<6 || side==-1)
                    {
                        b.Tube(42,45,last,next,.48f,.46f,5);
                        b.Tube(43,46,last-r*Vector3.forward*.63f,next-r*Vector3.forward*.63f,.127f,.104f,5);
                    }
                    last=next;
                }
            }
            b.Tube(42,43,At(-foot,high*.27f,1.24f),At(foot,high*.27f,1.27f),.35f,.37f,5);
            b.Tube(47,45,At(-.65f,high*.27f,-.12f),At(-.4f,high*.59f,-.06f),.13f,.065f,4);
            b.Tube(42,44,At(.61f,high*.28f,-.18f),At(.44f,high*.47f,-.10f),.13f,.062f,4);
            SolRuinSkirt(b,At(0,0,1.82f),width*1.26f,high*.29f,yaw+2f);
            SolSolid("Abbey belfry footing",p+Vector3.up*1.2f,new Vector3(width+2.2f,2.4f,4.6f));
        }
        void SolPilaster(SolvathMesh b,Vector3 center,float high,float width,int lean,bool split)
        {
            center.y=SolHeight(center.x,center.z);
            var turn=Quaternion.Euler(0,SolR(-9,11),lean*3f);
            for(int j=0;j<3;j++)
            {
                float r=width*(1.72f-j*.22f);
                b.Box(j%2==0?42:44,center+Vector3.up*(.16f+.27f*j),new Vector3(r,.31f,1.05f*r),turn);
            }
            for (int j=0;j<11;j++)
            {
                float t=j/10f;
                float y=(.12f+.72f*t)*high;
                b.Box(j%4==0?44:43,center+new Vector3(lean*y*.038f,y,.05f*t),new Vector3(width*(1-.27f*t),high*.074f,.83f*width),turn);
            }
            var foot=center+new Vector3(lean*.23f,high*.82f,.07f);
            b.Gem(42,44,foot,new Vector3(width*.63f,split?high*.17f:high*.21f,width*.6f),2.34f);
            if(split) b.Gem(42,43,foot+new Vector3(-.39f,0,.16f),new Vector3(width*.3f,high*.24f,width*.32f),.45f);
            else b.Tube(42,44,foot,foot+new Vector3(lean*.2f,high*.19f,0),.167f,.017f,5);
        }
        void SolHangingBanner(SolvathMesh b,Vector3 top,float length,float width,int side)
        {
            var anchor=top+new Vector3(-side*width*.4f,.15f,.11f);
            b.Tube(42,46,anchor,top+new Vector3(side*width*.61f,.055f,.03f),.066f,.034f,5);
            SolAddSprite(top-new Vector3(0,length,-.14f),width,length,13,false);
        }
        void SolCandleReliquary(SolvathMesh b,Vector3 p,int side)
        {
            p.y=SolHeight(p.x,p.z);
            SolAddSprite(p,1.32f,1.4f,14);
        }
        void BuildSolvathSwarms()
        {
            Vector3[] positions = { new(-6.7f, 1.7f,-19),new(5.9f,2.12f,-4),new(-6.5f,2.01f,2.8f),
                new(9.7f,1.9f,13.2f),new(-10.5f,2.2f,29.7f),new(-9.8f,1.12f,43.7f),new(8.2f,2.5f,69),
                new(-8.4f,1.8f,83.6f),new(-7.6f,2.35f,99.6f),new(7.7f,1.7f,108.5f),new(21.1f,2.12f,106.8f) };
            for (int j = 0; j < positions.Length; j++)
            {
                var swarm = new SolvathMesh();
                for (int i = 0; i < 11; i++)
                {
                    var xy = new Vector3(SolR(-1.42f,1.42f),SolR(-.74f,.84f),SolR(-1.6f,1.6f));
                    var r = SolR(.016f,.049f);
                    swarm.Gem(j%3==0 ? 21 : 26,j%3==0 ? 23 : 28,xy,new Vector3(r,r,r*.8f),j);
                }
                var o = SolRender("Motes / " + (j+1),swarm);
                o.position=SolTravelOldPoint(positions[j]);
                o.gameObject.SetActive(ShowsAeloriaAmbientFx(ActiveGraphicsPreset,j));
                solvathSwarms.Add(o);
                solvathSwarmBases.Add(o.position);
            }
        }
    }
}
