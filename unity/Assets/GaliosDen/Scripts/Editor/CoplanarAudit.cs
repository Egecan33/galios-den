using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using GaliosDen.Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GaliosDen.Editor
{
    /// <summary>
    /// Finds faces that share a plane and overlap: two surfaces drawn at the same depth
    /// fight in the depth buffer and show as a crawling speckle when the camera moves
    /// (worse with a coarse depth buffer, as on many phones). Builds every place the
    /// way the game does (each biome at a few depths, the bosses, every event room,
    /// the Hall with each ornament, the cast) and lists the overlapping pairs.
    /// <c>-executeMethod GaliosDen.Editor.CoplanarAudit.Run -auditOut &lt;file&gt;</c>;
    /// <see cref="Scan"/> is also used by the EditMode guard test.
    /// </summary>
    public static class CoplanarAudit
    {
        private const string ArtPath = "Assets/GaliosDen/Resources/GameArt.asset";

        /// <summary>
        /// Two planes closer than this (metres) along their shared normal count as one: about what a
        /// 24-bit depth buffer with the game's 0.1 m near plane cannot tell apart at 20 m.
        /// <c>-auditGap &lt;mm&gt;</c> changes it.
        /// </summary>
        public static float Gap = 0.0003f;

        /// <summary>Overlaps smaller than this (square metres) are ignored: slivers along shared edges.</summary>
        public const float MinArea = 0.0004f;

        /// <summary>One fighting pair of renderers in one place.</summary>
        public sealed class Finding
        {
            public string Place;
            public string A;
            public string B;
            public float Area;
            public float MaxGap;
            public Vector3 At;
            public int Pairs;

            public override string ToString() =>
                $"{Place}: {A}  <>  {B}  overlap {Area * 10000f:0} cm2 in {Pairs} triangle pairs, gap {MaxGap * 1000f:0.0} mm, at {At.x:0.00},{At.y:0.00},{At.z:0.00}";
        }

        private struct Tri
        {
            public int Owner;
            public Vector3 A, B, C, N;
            public float D;
        }

        public static void Run()
        {
            string output = null;
            var args = GalleryArgs.All;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-auditOut") output = args[i + 1];
                if (args[i] == "-auditGap") Gap = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture) / 1000f;
            }

            // -auditOldGfx: the parts as they were baked before faces were kept apart.
            bool old = Array.IndexOf(args, "-auditOldGfx") >= 0;
            FaceSeparation.Enabled = !old;
            var report = new StringBuilder();
            var parts = new StringBuilder();
            int total = 0;
            string current = "start";
            // The parts of each baked root, while they still carry their own names.
            WorldBaker.BeforeBake = root =>
            {
                var found = Scan(root);
                if (found.Count == 0) return;
                parts.AppendLine($"== parts of {current} / {root.name}: {found.Count} fighting pairs");
                foreach (var f in found) parts.AppendLine("  " + f);
            };
            try
            {
                foreach (var (place, findings) in AllPlaces())
                {
                    report.AppendLine($"== {place}: {findings.Count} fighting pairs");
                    foreach (var f in findings) report.AppendLine("  " + f);
                    total += findings.Count;
                    current = place;
                }
            }
            finally
            {
                WorldBaker.BeforeBake = null;
                FaceSeparation.Enabled = true;
            }

            report.AppendLine().AppendLine("######## Parts before baking").Append(parts);

            report.Insert(0, $"Coplanar audit{(old ? " (old graphics)" : string.Empty)}: {total} fighting pairs (gap < {Gap * 1000f:0.0} mm, overlap > {MinArea * 10000f:0} cm2)\n");
            if (output != null) File.WriteAllText(output, report.ToString());
            Debug.Log(report.ToString());
        }

        /// <summary>Builds every place in turn and scans it.</summary>
        public static IEnumerable<(string, List<Finding>)> AllPlaces()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null) throw new FileNotFoundException("GameArt asset missing", ArtPath);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldGallery.CreateCamera();
            WorldGallery.CreateKeyLight();
            var world = new GameObject("World").transform;
            var fxRoot = new GameObject("Fx").transform;
            fxRoot.SetParent(world, false);
            var fx = new FxFactory(art, fxRoot);
            var kit = new ModelKit(art);
            var cast = new CastBuilder(kit);
            var dungeon = new GameObject("Dungeon").AddComponent<DungeonView>();
            dungeon.transform.SetParent(world, false);
            dungeon.Initialise(kit, fx);

            foreach (BiomeId biome in Enum.GetValues(typeof(BiomeId)))
            {
                int floor = BiomeThemes.For(biome).Floor;
                foreach (float z in new[] { 40f, 95f, 150f })
                {
                    dungeon.Hall.Hide();
                    dungeon.Rooms.Hide();
                    dungeon.SetBiome(biome, floor, true);
                    dungeon.Follow(z);
                    yield return ($"{biome} floor {floor} at z {z}", Scan(dungeon.transform));
                }
            }

            foreach (MinigameId id in Enum.GetValues(typeof(MinigameId)))
            {
                dungeon.Hall.Hide();
                dungeon.Rooms.Hide();
                dungeon.SetBiome(BiomeId.Crypt, 1, true);
                dungeon.Follow(40f);
                dungeon.Rooms.Show(id, 40f + EventRoomView.RoomAhead);
                yield return ($"room {id}", Scan(dungeon.Rooms.transform));
            }

            dungeon.Rooms.Hide();
            dungeon.Hall.Show();
            for (int decor = 0; decor <= 4; decor++)
            {
                dungeon.Hall.SetDecor(decor);
                yield return ($"Hall decor {decor}", Scan(dungeon.Hall.transform));
            }

            dungeon.Hall.Sides.Show(true);
            yield return ("Hall in a wide window", Scan(dungeon.Hall.transform));
            dungeon.Hall.Sides.Show(false);

            dungeon.Hall.Hide();
            var stage = new GameObject("Cast").transform;
            var hero = new GameObject("Hero").transform;
            hero.SetParent(stage, false);
            cast.Knight(hero, CastBuilder.KnightColors.Hero, 1f);
            yield return ("hero knight", Scan(hero));
            Object.DestroyImmediate(hero.gameObject);
            foreach (var enemy in EnemyCatalog.All())
            {
                var holder = new GameObject(enemy.Name).transform;
                holder.SetParent(stage, false);
                cast.Enemy(holder, enemy);
                yield return ($"enemy {enemy.Name}", Scan(holder));
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        /// <summary>Every overlapping, same-facing coplanar pair of faces under <paramref name="root"/> (active renderers only).</summary>
        public static List<Finding> Scan(Transform root)
        {
            var owners = new List<string>();
            var tris = new List<Tri>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Mesh mesh = null;
                Matrix4x4 m = renderer.localToWorldMatrix;
                if (renderer is MeshRenderer)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    mesh = filter != null ? filter.sharedMesh : null;
                }
                else if (renderer is SkinnedMeshRenderer skinned)
                {
                    mesh = new Mesh();
                    skinned.BakeMesh(mesh, true);
                }

                if (mesh == null || !mesh.isReadable) continue;
                var material = renderer.sharedMaterial;
                bool culled = material == null || material.shader == null || !material.shader.name.Contains("SoftGlow");
                int owner = owners.Count;
                owners.Add(Path(renderer.transform, root) + (material != null && material.renderQueue >= 3000 ? " [transparent]" : string.Empty));
                var v = mesh.vertices;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var idx = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var a = m.MultiplyPoint3x4(v[idx[i]]);
                        var b = m.MultiplyPoint3x4(v[idx[i + 1]]);
                        var c = m.MultiplyPoint3x4(v[idx[i + 2]]);
                        var cross = Vector3.Cross(b - a, c - a);
                        if (cross.sqrMagnitude < 1e-12f) continue;
                        var n = cross.normalized;
                        tris.Add(new Tri { Owner = owner, A = a, B = b, C = c, N = n, D = Vector3.Dot(n, a) });
                        if (!culled) tris.Add(new Tri { Owner = owner, A = a, B = c, C = b, N = -n, D = -Vector3.Dot(n, a) });
                    }
                }
            }

            // Bucket by plane: normal to about two degrees, offset to the gap.
            var buckets = new Dictionary<(int, int, int, int), List<int>>();
            for (int i = 0; i < tris.Count; i++)
            {
                var key = Key(tris[i].N, tris[i].D);
                if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<int>();
                list.Add(i);
            }

            var found = new Dictionary<(int, int), Finding>();
            foreach (var pair in buckets)
            {
                var (nx, ny, nz, d) = pair.Key;
                // Compare with this bucket and the neighbouring offset bucket (the gap may straddle a boundary).
                foreach (int dd in new[] { 0, 1 })
                {
                    if (!buckets.TryGetValue((nx, ny, nz, d + dd), out var other)) continue;
                    var first = pair.Value;
                    for (int x = 0; x < first.Count; x++)
                    {
                        for (int y = dd == 0 ? x + 1 : 0; y < other.Count; y++)
                        {
                            var p = tris[first[x]];
                            var q = tris[other[y]];
                            if (Vector3.Dot(p.N, q.N) < 0.9995f) continue;
                            float gap = Mathf.Abs(p.D - q.D);
                            if (gap > Gap) continue;
                            if (!BoxesMeet(p, q)) continue;
                            float area = Overlap(p, q);
                            if (area < MinArea * 0.05f) continue;
                            int lo = Mathf.Min(p.Owner, q.Owner), hi = Mathf.Max(p.Owner, q.Owner);
                            if (lo == hi && SharesEdgeOnly(p, q)) continue;
                            if (!found.TryGetValue((lo, hi), out var f))
                            {
                                found[(lo, hi)] = f = new Finding { A = owners[lo], B = owners[hi], At = (p.A + p.B + p.C) / 3f };
                            }

                            f.Area += area;
                            f.MaxGap = Mathf.Max(f.MaxGap, gap);
                            f.Pairs++;
                        }
                    }
                }
            }

            var result = new List<Finding>();
            foreach (var f in found.Values)
            {
                if (f.Area >= MinArea) result.Add(f);
            }

            result.Sort((a, b) => b.Area.CompareTo(a.Area));
            return result;
        }

        private static (int, int, int, int) Key(Vector3 n, float d) =>
            (Mathf.RoundToInt(n.x * 30f), Mathf.RoundToInt(n.y * 30f), Mathf.RoundToInt(n.z * 30f), Mathf.FloorToInt(d / Gap));

        private static bool BoxesMeet(Tri p, Tri q)
        {
            const float shrink = 0.002f;
            for (int k = 0; k < 3; k++)
            {
                float pMin = Mathf.Min(p.A[k], Mathf.Min(p.B[k], p.C[k])), pMax = Mathf.Max(p.A[k], Mathf.Max(p.B[k], p.C[k]));
                float qMin = Mathf.Min(q.A[k], Mathf.Min(q.B[k], q.C[k])), qMax = Mathf.Max(q.A[k], Mathf.Max(q.B[k], q.C[k]));
                // Along the shared normal the boxes are flat; only demand real overlap across the plane.
                if (Mathf.Abs(p.N[k]) > 0.9f) continue;
                if (pMax - shrink < qMin || qMax - shrink < pMin) return false;
            }

            return true;
        }

        private static bool SharesEdgeOnly(Tri p, Tri q) => Overlap(p, q) < MinArea * 0.05f;

        /// <summary>Area of the overlap of two near-coplanar triangles, by clipping one against the other in p's plane.</summary>
        private static float Overlap(Tri p, Tri q)
        {
            var u = (p.B - p.A).normalized;
            var w = Vector3.Cross(p.N, u);
            Vector2 To2(Vector3 x) => new Vector2(Vector3.Dot(x - p.A, u), Vector3.Dot(x - p.A, w));
            var subject = new List<Vector2> { To2(q.A), To2(q.B), To2(q.C) };
            var clip = new[] { To2(p.A), To2(p.B), To2(p.C) };
            if (Signed(clip) < 0) Array.Reverse(clip);
            if (Signed(subject.ToArray()) < 0) subject.Reverse();
            for (int i = 0; i < 3 && subject.Count > 0; i++)
            {
                var e0 = clip[i];
                var e1 = clip[(i + 1) % 3];
                var input = subject;
                subject = new List<Vector2>();
                for (int j = 0; j < input.Count; j++)
                {
                    var s = input[j];
                    var e = input[(j + 1) % input.Count];
                    bool sIn = Side(e0, e1, s) >= 0f, eIn = Side(e0, e1, e) >= 0f;
                    if (sIn) subject.Add(s);
                    if (sIn != eIn) subject.Add(Cross(e0, e1, s, e));
                }
            }

            return subject.Count < 3 ? 0f : Mathf.Abs(Signed(subject.ToArray()));
        }

        private static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        private static Vector2 Cross(Vector2 a, Vector2 b, Vector2 s, Vector2 e)
        {
            float da = Side(a, b, s), db = Side(a, b, e);
            float t = da / (da - db);
            return s + (e - s) * t;
        }

        private static float Signed(Vector2[] poly)
        {
            float area = 0f;
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Length];
                area += a.x * b.y - b.x * a.y;
            }

            return area * 0.5f;
        }

        private static string Path(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (var x = t; x != null && x != root.parent; x = x.parent) parts.Insert(0, x.name);
            return string.Join("/", parts);
        }
    }
}
