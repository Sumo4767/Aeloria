using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign : MonoBehaviour
    {
        readonly Dictionary<string, Material> echoArtPigments = new Dictionary<string, Material>();
        readonly List<Mesh> echoArtMeshes = new List<Mesh>();
        Mesh echoArtPlate, echoArtNeedle, echoArtPulse;
        readonly Dictionary<Transform, EchoArtWidow> echoArtWidows = new Dictionary<Transform, EchoArtWidow>();
        static readonly Color32 echoArtIron = new Color32(35, 36, 49, 255);
        static readonly Color32 echoArtSlate = new Color32(59, 62, 79, 255);
        static readonly Color32 echoArtBrass = new Color32(181, 126, 66, 255);
        static readonly Color32 echoArtBlood = new Color32(111, 22, 43, 255);
        static readonly Color32 echoArtThread = new Color32(199, 56, 72, 255);
        static readonly Color32 echoArtGold = new Color32(255, 168, 46, 255);
        static readonly Color32 echoArtMoss = new Color32(27, 84, 79, 255);
        static readonly Color32 echoArtAqua = new Color32(75, 227, 192, 255);

        sealed class EchoArtWidow
        {
            public Transform body, eye, ring;
            public readonly Transform[] knees = new Transform[8];
            public readonly Transform[] femurs = new Transform[8];
            public readonly Transform[] stilts = new Transform[8];
            public readonly Transform[] talons = new Transform[8];
            public readonly Transform[] veins = new Transform[8];
        }

        sealed class EchoArtTriangles
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(a, b, c); Tri(a, c, d);
            }

            // Thin cloth and symbols must also render when a fallback material culls.
            public void Sheet(Vector3 a, Vector3 b, Vector3 c)
            {
                Tri(a, b, c); Tri(a, c, b);
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) >= 0f) Tri(a, b, c);
                else Tri(a, c, b);
            }
        }

        Mesh EchoArtMesh(string label, EchoArtTriangles data)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(data.vertices);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            echoArtMeshes.Add(mesh);
            return mesh;
        }

        static Transform EchoArtPivot(Transform parent, string label, Vector3 position)
        {
            var go = new GameObject(label);
            if (parent) go.layer = parent.gameObject.layer;
            var part = go.transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            return part;
        }

        Material EchoArtMaterial(string label, Color32 shade, bool glow = false)
        {
            Material result;
            if (echoArtPigments.TryGetValue(label, out result)) return result;
            var shader = Shader.Find(glow ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Color");
            result = new Material(shader) { name = "Aeloria / " + label };
            if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor", shade);
            else if (result.HasProperty("_Color")) result.SetColor("_Color", shade);
            if (!glow && result.HasProperty("_Smoothness")) result.SetFloat("_Smoothness", .22f);
            echoArtPigments.Add(label, result);
            return result;
        }

        static Transform EchoArtAttach(Transform parent, string label, Vector3 position, Mesh mesh, Material material)
        {
            var part = EchoArtPivot(parent, label, position);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        Mesh EchoArtPrism(bool narrow)
        {
            Mesh cached = narrow ? echoArtNeedle : echoArtPlate;
            if (cached) return cached;
            var data = new EchoArtTriangles();
            const int sides = 8;
            float[] y = { -.5f, -.32f, .25f, .5f };
            float[] width = narrow ? new[] { .065f, .25f, .5f, .34f } : new[] { .34f, .48f, .5f, .32f };
            var ring = new Vector3[4, sides];
            for (int j = 0; j < 4; j++)
                for (int k = 0; k < sides; k++)
                {
                    float a = (k + .5f) * Mathf.PI * 2 / sides;
                    ring[j, k] = new Vector3(Mathf.Cos(a) * width[j], y[j], Mathf.Sin(a) * width[j]);
                }
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                data.Face(Vector3.up * y[0], ring[0, k], ring[0, n], Vector3.zero);
                data.Face(Vector3.up * y[3], ring[3, k], ring[3, n], Vector3.zero);
                for (int j = 0; j < 3; j++)
                {
                    data.Face(ring[j, k], ring[j + 1, k], ring[j, n], Vector3.zero);
                    data.Face(ring[j, n], ring[j + 1, k], ring[j + 1, n], Vector3.zero);
                }
            }
            Mesh mesh = EchoArtMesh(narrow ? "Tapered thorn" : "Beveled eight-sided plate", data);
            if (narrow) echoArtNeedle = mesh;
            else echoArtPlate = mesh;
            return mesh;
        }

        Transform EchoArtPiece(Transform parent, string label, Vector3 p, Vector3 size, Material material, bool narrow = false)
        {
            var part = EchoArtAttach(parent, label, p, EchoArtPrism(narrow), material);
            part.localScale = size;
            return part;
        }

        static void EchoArtLink(Transform part, Vector3 a, Vector3 b, float width, float depth, bool taper = false)
        {
            Vector3 delta = b - a;
            part.localPosition = (a + b) * .5f;
            if (delta.sqrMagnitude > 1e-8f)
                part.localRotation = Quaternion.FromToRotation(Vector3.up, taper ? -delta : delta);
            part.localScale = new Vector3(width, delta.magnitude, depth);
        }

        void EchoArtHorn(Transform helm, int side, Material brass, Material iron)
        {
            var path = new[]
            {
                new Vector3(.148f * side, .058f, .025f),
                new Vector3(.266f * side, .165f, -.035f),
                new Vector3(.281f * side, .323f, -.057f),
                new Vector3(.229f * side, .444f, .017f)
            };
            float[] radius = { .075f, .062f, .029f, .002f };
            var rings = new Vector3[4, 6];
            for (int j = 0; j < 4; j++)
            {
                Vector3 tangent = (path[Mathf.Min(j + 1, 3)] - path[Mathf.Max(0, j - 1)]).normalized;
                Vector3 across = Vector3.Cross(tangent, Vector3.forward).normalized;
                Vector3 forward = Vector3.Cross(across, tangent);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3;
                    rings[j, k] = path[j] + (across * Mathf.Cos(a) + forward * Mathf.Sin(a)) * radius[j];
                }
            }
            var dark = new EchoArtTriangles();
            var rim = new EchoArtTriangles();
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 6; k++)
                {
                    int n = (k + 1) % 6;
                    var inside = (path[j] + path[j + 1]) * .5f;
                    var b = k == 1 || (j == 0 && k == 2) ? rim : dark;
                    b.Face(rings[j, k], rings[j + 1, k], rings[j, n], inside);
                    b.Face(rings[j, n], rings[j + 1, k], rings[j + 1, n], inside);
                }
            EchoArtAttach(helm, "Swept obsidian crest", Vector3.zero, EchoArtMesh("Curved six-face crest", dark), iron);
            EchoArtAttach(helm, "Tarnished crest bevel", Vector3.zero, EchoArtMesh("Brass crest bevel", rim), brass);
        }

        void EchoArtMantle(Transform outfit, Material fold, Material bright)
        {
            var silhouette = new[] {
                new Vector3(-.66f, 1.38f, -.23f), new Vector3(-.68f, .88f, -.39f),
                new Vector3(-.93f, .43f, -.51f), new Vector3(-.51f, .66f, -.43f),
                new Vector3(-.35f, .30f, -.61f), new Vector3(-.18f, .45f, -.53f),
                new Vector3(-.06f, .26f, -.67f), new Vector3(.15f, .48f, -.54f),
                new Vector3(.34f, .37f, -.61f), new Vector3(.53f, .68f, -.50f),
                new Vector3(.88f, .47f, -.53f), new Vector3(.68f, 1.05f, -.40f),
                new Vector3(.63f, 1.38f, -.23f), new Vector3(.22f, 1.51f, -.17f),
                new Vector3(-.23f, 1.51f, -.17f)
            };
            Vector3 crease = new Vector3(.025f, 1.12f, -.47f);
            var shadow = new EchoArtTriangles();
            var tint = new EchoArtTriangles();
            for (int i = 0; i < silhouette.Length; i++)
                (i % 3 == 1 ? tint : shadow).Sheet(crease, silhouette[i], silhouette[(i + 1) % silhouette.Length]);
            EchoArtAttach(outfit, "Ragged crimson mantle", Vector3.zero, EchoArtMesh("Scalloped cloth shadow", shadow), fold);
            EchoArtAttach(outfit, "Mantle pleats", Vector3.zero, EchoArtMesh("Scalloped red cloth", tint), bright);
        }

        void DecorateVaelen(Transform rig, bool returned)
        {
            if (!rig) return;
            var previous = rig.Find("Vaelen / Brass and Briar");
            if (previous)
            {
                bool wasReturned = previous.Find("Returned moss");
                if (wasReturned == returned) return;
                previous.name = "Retired silhouette";
                previous.gameObject.SetActive(false);
                Destroy(previous.gameObject);
            }
            float top = 0f;
            foreach (var filter in rig.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = b.center + Vector3.Scale(b.extents, new Vector3(
                        (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    top = Mathf.Max(top, rig.InverseTransformPoint(filter.transform.TransformPoint(p)).y);
                }
            }
            var outfit = EchoArtPivot(rig, "Vaelen / Brass and Briar", Vector3.zero);
            outfit.localScale = Vector3.one * (top <= 0f ? 1f : Mathf.Clamp(top / 1.84f, .78f, 1.65f));
            var iron = EchoArtMaterial("Blackened armor", echoArtIron);
            var slate = EchoArtMaterial("Cast armor planes", echoArtSlate);
            var brass = EchoArtMaterial("Worn brass", echoArtBrass);
            var blood = EchoArtMaterial("Carmine cloth", echoArtBlood);
            var pleat = EchoArtMaterial("Cloth in amber light", new Color32(151, 34, 54, 255));
            var gold = EchoArtMaterial("Captured ember", echoArtGold, true);
            var aqua = EchoArtMaterial("Rootlight", echoArtAqua, true);
            EchoArtMantle(outfit, blood, pleat);
            EchoArtPiece(outfit, "Beveled breastplate", new Vector3(0, 1.22f, .015f), new Vector3(.62f, .47f, .49f), iron);
            var centerRidge = EchoArtPiece(outfit, "Brass reliquary clasp", new Vector3(0, 1.245f, .265f), new Vector3(.12f, .23f, .057f), brass, true);
            centerRidge.localRotation = Quaternion.Euler(0, 0, 180);
            var helm = EchoArtPivot(outfit, "Choir crown", new Vector3(0, 1.706f, 0));
            EchoArtPiece(helm, "Crown shell", new Vector3(0, .005f, 0), new Vector3(.395f, .376f, .413f), iron);
            EchoArtPiece(helm, "Brass brow", new Vector3(0, .066f, .163f), new Vector3(.38f, .068f, .112f), brass);
            EchoArtPiece(helm, "Long cast faceplate", new Vector3(0, -.073f, .167f), new Vector3(.264f, .215f, .105f), slate, true);
            for (int side = -1; side <= 1; side += 2)
            {
                EchoArtHorn(helm, side, brass, iron);
                var visor = EchoArtPiece(helm, "Fissure behind the brow", new Vector3(side * .080f, .022f, .216f),
                    new Vector3(.126f, .021f, .043f), returned && side == 1 ? aqua : gold);
                visor.localRotation = Quaternion.Euler(0, 0, side * 11);
                var shoulder = EchoArtPiece(outfit, "Cast shoulder scallop", new Vector3(side * .357f, 1.401f, 0),
                    new Vector3(.319f, .193f, .403f), slate);
                shoulder.localRotation = Quaternion.Euler(0, 0, side * -19);
                var edge = EchoArtPiece(outfit, "Brass shoulder edge", new Vector3(side * .401f, 1.371f, .19f),
                    new Vector3(.233f, .038f, .054f), brass);
                edge.localRotation = shoulder.localRotation;
                for (int i = 0; i < 3; i++)
                {
                    var strap = EchoArtPiece(outfit, "Overlapping waist plate", new Vector3(side * (.098f + i * .077f), .997f - i * .024f, .14f),
                        new Vector3(.116f, .18f, .153f), i == 2 ? brass : iron, true);
                    strap.localRotation = Quaternion.Euler(0, side * 11, side * 19);
                }
            }
            if (!returned) return;
            var adapted = EchoArtPivot(outfit, "Returned moss", Vector3.zero);
            var moss = EchoArtMaterial("Moss over old scars", echoArtMoss);
            for (int i = 0; i < 12; i++)
            {
                float f = i / 11f;
                var p = new Vector3(.075f + f * .348f, 1.18f + f * .323f, .265f - .084f * f);
                p += new Vector3(Mathf.Sin(i * 2.4f) * .043f, Mathf.Cos(i * 2.4f) * .032f, 0);
                EchoArtPiece(adapted, "Jungle moss nodule", p, new Vector3(.104f, .086f, .108f), moss, true)
                    .localRotation = Quaternion.Euler(17 * i, 41 * i, 33 * i);
                var crack = EchoArtPiece(adapted, "Light stitched into iron", p + Vector3.forward * .050f,
                    new Vector3(.061f, .013f, .029f), aqua);
                crack.localRotation = Quaternion.Euler(0, 0, 20 + i % 4 * 23);
            }
        }

        Mesh EchoArtRing()
        {
            if (echoArtPulse) return echoArtPulse;
            var data = new EchoArtTriangles();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16, b = (i + (i % 4 == 0 ? .47f : .83f)) * Mathf.PI / 16;
                Vector3 r0 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 r1 = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                data.Sheet(r0, r1, r1 * .955f);
                data.Sheet(r0, r1 * .955f, r0 * .955f);
                if (i % 4 == 0) data.Sheet(r0 * .93f, r0 * .86f, Vector3.Lerp(r0, r1, .41f) * .93f);
            }
            echoArtPulse = EchoArtMesh("Broken amber pulse circle", data);
            return echoArtPulse;
        }

        Transform CreateThreadwidow(Transform parent)
        {
            if (echoArtWidows.Count > 0)
            {
                var expired = new List<Transform>();
                foreach (var widow in echoArtWidows.Keys) if (!widow) expired.Add(widow);
                foreach (var widow in expired) echoArtWidows.Remove(widow);
            }
            var root = EchoArtPivot(parent, "The Threadwidow", Vector3.zero);
            var art = new EchoArtWidow();
            echoArtWidows.Add(root, art);
            var iron = EchoArtMaterial("Blackened armor", echoArtIron);
            var slate = EchoArtMaterial("Cast armor planes", echoArtSlate);
            var brass = EchoArtMaterial("Worn brass", echoArtBrass);
            var red = EchoArtMaterial("Carapace wine glaze", new Color32(91, 27, 48, 255));
            var vein = EchoArtMaterial("Dusky red veins", echoArtThread, true);
            var gold = EchoArtMaterial("Captured ember", echoArtGold, true);
            art.body = EchoArtPivot(root, "Suspended body", Vector3.up * 4f);
            EchoArtPiece(art.body, "Hanging obsidian abdomen", new Vector3(0, .047f, -.87f), new Vector3(2.35f, 1.68f, 2.68f), iron);
            EchoArtPiece(art.body, "Angular brow", new Vector3(0, 0, .60f), new Vector3(1.8f, 1.08f, 1.69f), slate);
            art.eye = EchoArtPivot(art.body, "Single amber eye", new Vector3(0, -.075f, 1.35f));
            EchoArtPiece(art.eye, "Lidded gold surround", Vector3.zero, new Vector3(.89f, .52f, .39f), brass, true);
            EchoArtPiece(art.eye, "Obsidian iris setting", Vector3.forward * .125f, new Vector3(.78f, .37f, .27f), iron, true);
            EchoArtPiece(art.eye, "One waking eye", Vector3.forward * .242f, new Vector3(.44f, .23f, .13f), gold);
            EchoArtPiece(art.eye, "Vertical coal pupil", Vector3.forward * .294f, new Vector3(.054f, .19f, .03f), iron, true);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int j = 0; j < 4; j++)
                {
                    var carapace = EchoArtPiece(art.body, "Overlapping carapace plates", new Vector3(s * (.60f + .063f * j), .34f - .122f * j, -.62f - .25f * j),
                        new Vector3(.99f, .33f, .81f), red, true);
                    carapace.localRotation = Quaternion.Euler(15 + j * 9, -s * 24, -s * 23);
                    var inlay = EchoArtPiece(art.body, "Red filament between plates", carapace.localPosition + new Vector3(s * .32f, .105f, .022f),
                        new Vector3(.34f, .027f, .36f), vein, true);
                    inlay.localRotation = carapace.localRotation;
                }
            }
            for (int i = 0; i < 8; i++)
            {
                art.knees[i] = EchoArtPiece(root, "Joint of the silk walker", Vector3.zero, new Vector3(.38f, .41f, .41f), red);
                art.femurs[i] = EchoArtPiece(root, "Tapered radial upper leg", Vector3.zero, Vector3.one, slate, true);
                art.stilts[i] = EchoArtPiece(root, "Obsidian strut", Vector3.zero, Vector3.one, iron, true);
                art.talons[i] = EchoArtPiece(root, "Tapered foot", Vector3.zero, Vector3.one, red, true);
                art.veins[i] = EchoArtPiece(root, "Scarlet edge filament", Vector3.zero, Vector3.one, vein, true);
            }
            art.ring = EchoArtAttach(root, "Amber ground pulse warning", new Vector3(0, .09f, 0), EchoArtRing(), gold);
            var ringRenderer = art.ring.GetComponent<MeshRenderer>();
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AnimateThreadwidow(root, 0f, 0f, 0f);
            return root;
        }

        void AnimateThreadwidow(Transform root, float t, float stride, float cue)
        {
            EchoArtWidow art;
            if (!root || !echoArtWidows.TryGetValue(root, out art)) return;
            stride = Mathf.Clamp01(stride);
            cue = Mathf.Clamp01(cue);
            float breathing = Mathf.Sin(t * 2.1f) * .10f;
            float bodyY = 4f + breathing - cue * .49f;
            art.body.localPosition = new Vector3(Mathf.Sin(t * 3.7f) * stride * .095f, bodyY, 0);
            art.body.localRotation = Quaternion.Euler(cue * 7f, 0f, Mathf.Sin(t * 5.8f) * stride * 2f);
            art.eye.localScale = Vector3.one * (1f + cue * (.26f + .075f * Mathf.Sin(t * 22f)));
            for (int i = 0; i < 8; i++)
            {
                float side = i < 4 ? -1f : 1f;
                int j = i % 4;
                float lane = 1.5f - j;
                float phase = t * 6.8f + ((i + i / 4) % 2) * Mathf.PI + j * .20f;
                float swing = Mathf.Cos(phase) * stride;
                float lift = Mathf.Max(0f, Mathf.Sin(phase)) * stride;
                var hip = art.body.localPosition + new Vector3(side * .72f, -.14f, lane * .62f - .31f);
                var knee = new Vector3(side * (2.64f + .39f * (1.5f - Mathf.Abs(lane))),
                    5.06f + .43f * lift + breathing * .51f - cue * .24f,
                    lane * 1.08f + swing * .18f);
                var heel = new Vector3(side * (4.08f + .83f * (1.5f - Mathf.Abs(lane))),
                    .25f + lift * .64f, lane * 1.57f + swing * .64f);
                var tip = heel + new Vector3(side * .28f, -.203f, .15f);
                art.knees[i].localPosition = knee;
                EchoArtLink(art.femurs[i], hip, knee, .31f, .32f, true);
                EchoArtLink(art.stilts[i], knee, heel, .24f, .26f, true);
                EchoArtLink(art.talons[i], heel, tip, .20f, .225f, true);
                var offset = new Vector3(-side * .079f, 0, .114f);
                EchoArtLink(art.veins[i], Vector3.Lerp(knee, heel, .06f) + offset,
                    Vector3.Lerp(knee, heel, .66f) + offset * .55f, .063f, .069f, true);
            }
            art.ring.gameObject.SetActive(cue > .02f);
            float radius = Mathf.Lerp(2.75f, 4.20f, cue);
            art.ring.localScale = new Vector3(radius, 1, radius);
        }

        // Call from campaign teardown after despawning actors. No scene assets are owned here.
        void DisposeAeloriaBossArt()
        {
            foreach (var mesh in echoArtMeshes) if (mesh) Destroy(mesh);
            foreach (var material in echoArtPigments.Values) if (material) Destroy(material);
            echoArtMeshes.Clear();
            echoArtPigments.Clear();
            echoArtWidows.Clear();
            echoArtPlate = echoArtNeedle = echoArtPulse = null;
        }
    }
}
