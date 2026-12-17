using System;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // These ribbons are render meshes only. The existing terrain triangles, gate colliders,
        // safe restore bounds and fall/reset logic remain the source of truth for gameplay.
        static readonly Color32 cragAsh = new(103, 102, 122, 255);
        static readonly Color32 cragMere = new(104, 118, 117, 255);
        static readonly Color32 cragCrown = new(126, 125, 125, 255);
        const int cragBands = 6;

        readonly struct CragTap
        {
            public readonly Vector3 lip;
            public readonly Vector2 outward;
            public readonly float broad, split, chip, height, scale;
            public CragTap(Vector3 lip, Vector2 at, Vector2 outward, float depth, float runout)
            {
                this.lip = lip;
                this.outward = outward;
                broad = Mathf.PerlinNoise(at.x * .58f / depth + 17f, at.y * .58f / depth + 51f);
                split = Mathf.PerlinNoise(at.x * 3.4f / depth + 91f, at.y * 3.4f / depth + 18f);
                chip = Mathf.PerlinNoise(at.x * 21f / depth + 47f, at.y * 21f / depth + 12f);
                height = depth * Mathf.Lerp(.63f, 1.25f, broad);
                scale = runout;
            }

            public Vector3 At(int band)
            {
                if (band == 0) return lip;
                float drop = band switch
                {
                    1 => Mathf.Lerp(.010f, .028f, chip),
                    2 => Mathf.Lerp(.14f, .24f, broad),
                    3 => Mathf.Lerp(.31f, .48f, split),
                    4 => Mathf.Lerp(.54f, .69f, broad),
                    5 => Mathf.Lerp(.78f, .94f, split),
                    _ => Mathf.Lerp(1.0f, 1.24f, split)
                };
                float reach = band switch
                {
                    1 => Mathf.Lerp(.021f, .089f, chip * chip),
                    2 => Mathf.Lerp(-.038f, .094f, broad),
                    3 => Mathf.Lerp(-.018f, .155f, split),
                    4 => Mathf.Lerp(-.19f, -.035f, broad),
                    5 => Mathf.Lerp(-.25f, -.095f, split),
                    _ => Mathf.Lerp(-.48f, -.23f, broad) - split * .11f
                };
                return lip + new Vector3(outward.x * reach, -drop, outward.y * reach) * (height * scale);
            }
        }

        static void DrawCragSpan(FrontierInk ink, CragTap a, CragTap b, Color32 stone)
        {
            // Split each step into differently tinted stone faces. Wider shelves catch the light;
            // near-black fractures and receding roots break up the artificial straight cut.
            Vector3 p = a.lip, q = b.lip;
            for (int band = 1; band <= cragBands; band++)
            {
                var r = a.At(band);
                var s = b.At(band);
                float light = band switch { 1 => .88f, 2 => .74f, 3 => .91f, 4 => .62f, 5 => .74f, _ => .54f };
                float glint = (a.split - b.split) * .50f + (band == 1 ? (a.chip - b.chip) * .23f : 0);
                ink.Tri(p, q, s, CragTint(stone, light + glint));
                ink.Tri(p, s, r, CragTint(stone, light - glint - .075f));
                p = r;
                q = s;
            }
        }

        static Color32 CragTint(Color32 source, float light) => new(
            (byte)Mathf.Clamp(source.r * light, 0, 255),
            (byte)Mathf.Clamp(source.g * light, 0, 255),
            (byte)Mathf.Clamp(source.b * light + (1 - light) * 15f, 0, 255), 0); // Alpha selects carved-rock projection, not transparency.

        void BuildFloatingEscarpments()
        {
            if (!frontierPigment) return;
            const float coreDepth = 105f;
            var east = Vector2.right; var west = Vector2.left;
            var north = Vector2.up; var south = Vector2.down;
            float half = SolvathHalfWidth, seam = SolvathDescentSeam;
            float DescentLip(float x, float z) => SolvathWildlandsGrade(x, z, SolvathDescentTerrain(x, z));
            void Cut(string name, Vector2 from, Vector2 to, Vector2 outA, Vector2 outB,
                float spacing, Func<float, float, float> ground, Color32 ink, float depth = coreDepth,
                bool taperStart = false, bool taperEnd = false)
            {
                float length = Vector2.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.RoundToInt(length / spacing));
                Vector2 outSide = new Vector2(to.y - from.y, from.x - to.x).normalized;
                CragTap Tap(int i)
                {
                    var at = Vector2.Lerp(from, to, i / (float)steps);
                    var outward = i == 0 ? outA : i == steps ? outB : outSide;
                    float runout = 1;
                    if (taperStart) runout = Mathf.Min(runout, Mathf.SmoothStep(0, 1, i / (float)Mathf.Min(8, steps)));
                    if (taperEnd) runout = Mathf.Min(runout, Mathf.SmoothStep(0, 1, (steps - i) / (float)Mathf.Min(8, steps)));
                    return new CragTap(new Vector3(at.x, ground(at.x, at.y) - .012f, at.y), at, outward, depth, runout);
                }
                // Keep static faces in cullable groups, not one renderer spanning the entire kingdom.
                int perChunk = Mathf.Max(1, Mathf.RoundToInt(108 / spacing));
                for (int first = 0; first < steps; first += perChunk)
                {
                    var group = new FrontierInk();
                    var a = Tap(first);
                    for (int i = first + 1; i <= Mathf.Min(first + perChunk, steps); i++)
                    {
                        var b = Tap(i);
                        DrawCragSpan(group, a, b, ink);
                        a = b;
                    }
                    KeepFrontierArt(group, "Floating crags / " + name + " " + first);
                }
            }

            Cut("Ashward south", new(-half, SolvathSouth), new(half, SolvathSouth), west + south, east + south, 4, SolHeight, cragAsh);
            Cut("Ashward east", new(half, SolvathSouth), new(half, seam), east + south, east + south, 4, SolHeight, cragAsh);
            Cut("Reedwater shoulder", new(half, seam), new(SolvathDescentEast, seam), east + south, east + south, 2, DescentLip, cragMere);
            Cut("Reedwater east", new(SolvathDescentEast, seam), new(SolvathDescentEast, SolvathDescentNorth), east + south, east + north, 2, DescentLip, cragMere);
            Cut("Reedwater north", new(SolvathDescentEast, SolvathDescentNorth), new(-half, SolvathDescentNorth), east + north, west + north, 2, DescentLip, cragMere);
            Cut("Reedwater west shoulder", new(-half, SolvathDescentNorth), new(-half, WildNorth), west + north, west + north, 2, DescentLip, cragMere);
            Cut("Mere north", new(-half, WildNorth), new(WildWest, WildNorth), west + north, north, 2, WildlandsTerrain, cragMere, taperEnd: true);
            Cut("Mere south", new(WildWest, WildSouth), new(-half, WildSouth), south, west + south, 2, WildlandsTerrain, cragMere, taperStart: true);
            Cut("Ashward west", new(-half, WildSouth), new(-half, SolvathSouth), west + south, west + south, 4, SolHeight, cragAsh);

            float xW = CivicOrigin.x + KingdomWest, xE = CivicOrigin.x + KingdomEast;
            float zS = CivicOrigin.z + KingdomSouth, zN = CivicOrigin.z + KingdomNorth;
            float KingdomLip(float x, float z) => SolvathKingdomFloor(x - CivicOrigin.x, z - CivicOrigin.z);
            var academy = CharterlightCampusBounds;
            Cut("Crown south", new(xW, zS), new(xE, zS), west + south, east + south, 4, KingdomLip, cragCrown);
            Cut("Crown east", new(xE, zS), new(xE, academy.yMin), east + south, east + south, 4, KingdomLip, cragCrown);
            Cut("Crown west", new(xW, zN), new(xW, zS), west + north, west + south, 4, KingdomLip, cragCrown);
            Cut("Crown north shoulder", new(academy.xMin, zN), new(xW, zN), west + north, west + north, 4, KingdomLip, cragCrown);
            Cut("Charterlight south shoulder", new(xE, academy.yMin), new(academy.xMax, academy.yMin), east + south, east + south, 4, CharterlightCampusFloor, cragCrown);
            Cut("Charterlight east", new(academy.xMax, academy.yMin), new(academy.xMax, academy.yMax), east + south, east + north, academy.height / campusN, CharterlightCampusFloor, cragCrown);
            Cut("Charterlight north", new(academy.xMax, academy.yMax), new(academy.xMin, academy.yMax), east + north, west + north, 4, CharterlightCampusFloor, cragCrown);
            Cut("Charterlight west", new(academy.xMin, academy.yMax), new(academy.xMin, academy.yMin), west + north, west + north, academy.height / campusN, CharterlightCampusFloor, cragCrown);
        }

        static void DrawFrontierEscarpment(FrontierInk ink, Vector2Int cell,
            Vector3[] nodes, Color32[] colors, int n)
        {
            int side = n + 1;
            bool west = cell.x == 0, east = cell.x == frontierColumns - 1;
            bool south = cell.y == 0, north = cell.y == frontierRows - 1;
            if (!(west || east || north || south)) return;

            var origin = new Vector2(SolvathFrontierBounds.xMin + cell.x * frontierChunk,
                SolvathFrontierBounds.yMin + cell.y * frontierChunk);
            void Strip(int a, int b, Vector2 outSide, bool eastSide)
            {
                var p = nodes[a]; var q = nodes[b];
                var pa = origin + new Vector2(p.x, p.z); var qa = origin + new Vector2(q.x, q.z);
                if (!eastSide)
                {
                    Add(p, q, pa, qa, 1, 1);
                    return;
                }
                // Skip the full common land seam, including both physically bridged gates.
                void Part(float lo, float hi, bool top)
                {
                    if (hi <= lo) return;
                    var u = Vector3.Lerp(p, q, Mathf.InverseLerp(pa.y, qa.y, lo));
                    var v = Vector3.Lerp(p, q, Mathf.InverseLerp(pa.y, qa.y, hi));
                    float T(float z) => Mathf.SmoothStep(0, 1, Mathf.Clamp01((top ? z - WildNorth : WildSouth - z) / 70f));
                    Add(u, v, new Vector2(pa.x, lo), new Vector2(pa.x, hi), T(lo), T(hi));
                }
                if (pa.y < WildSouth) Part(pa.y, Mathf.Min(qa.y, WildSouth), false);
                if (qa.y > WildNorth) Part(Mathf.Max(pa.y, WildNorth), qa.y, true);

                void Add(Vector3 m, Vector3 r, Vector2 at, Vector2 to, float fatA, float fatB)
                {
                    Vector2 Out(Vector2 pos)
                    {
                        var dir = outSide;
                        // Adjacent side ribbons share corner taps, including recessed bands.
                        if (outSide.x == 0)
                        {
                            if (pos.x == SolvathFrontierBounds.xMin) dir.x = -1;
                            else if (pos.x == SolvathFrontierBounds.xMax) dir.x = 1;
                        }
                        else
                        {
                            if (pos.y == SolvathFrontierBounds.yMin) dir.y = -1;
                            else if (pos.y == SolvathFrontierBounds.yMax) dir.y = 1;
                        }
                        return dir;
                    }
                    const float depth = 240f;
                    var first = new CragTap(m, at, Out(at), depth, fatA);
                    var last = new CragTap(r, to, Out(to), depth, fatB);
                    var soil = (Color32)Color.Lerp(colors[a], colors[b], .5f);
                    DrawCragSpan(ink, first, last, (Color32)Color.Lerp(cragAsh, soil, .53f));
                }
            }

            for (int j = 0; j < n; j++)
            {
                if (south) Strip(j, j + 1, Vector2.down, false);
                if (north) Strip(n * side + j + 1, n * side + j, Vector2.up, false);
                if (east) Strip(j * side + n, (j + 1) * side + n, Vector2.right, true);
                if (west) Strip((j + 1) * side, j * side, Vector2.left, false);
            }
        }
    }
}
