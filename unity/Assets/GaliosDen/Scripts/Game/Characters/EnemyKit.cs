using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds an enemy from shapes without a GameObject per shape. Shapes are
    /// recorded against their pivot; <see cref="Bake"/> merges every shape
    /// that moves with the same animated pivot into one vertex-coloured mesh
    /// for the baked toon material (colour in RGB, emission / 3 in alpha).
    /// An enemy of a few hundred shapes ends up as one renderer per moving
    /// part. The same approach as the heroes' kit, kept separate so the two
    /// casts can change on their own.
    /// </summary>
    public sealed class EnemyKit
    {
        private struct Part
        {
            public Transform Pivot;
            public FigureShape Shape;
            public Mesh Mesh;
            public Matrix4x4 Local;
            public Color Color;

            /// <summary>Metres taken off the edges of a box; 0 for every other shape.</summary>
            public float Bevel;

            /// <summary>The colour at the top of the mesh when the part fades from one to another; clear when it does not.</summary>
            public Color Tip;
            public bool Fades;
        }

        private sealed class Bucket
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>Metal gloss for the toon shader, one per vertex; written to the mesh only when some of it is metal.</summary>
            public readonly List<Vector2> Gloss = new List<Vector2>();
            public bool Metal;

            /// <summary>The first vertex of every shape: each is painted from its foot to its top on its own.</summary>
            public readonly List<int> Shapes = new List<int>();
        }

        /// <summary>The edge of an ordinary box, in metres, and the thinnest box that gets one.</summary>
        private const float MaxBevel = 0.016f;
        private const float ThinBox = 0.035f;

        /// <summary>
        /// The paints of the cast that are metal: polished steel and gold, then worn, black or rusted iron. A shape in one of
        /// them carries that much gloss in the same mesh channel as the heroes' armour, so steel, bone and cloth answer the
        /// lamps differently. A new metal colour for an enemy belongs in this list.
        /// </summary>
        private static readonly (float Gloss, uint[] Paints)[] Metals =
        {
            (1f, new uint[] { 0xD9DEE8, 0x8A93A6, 0xA9AFC4, 0x8C98AE, 0x9EA4B8, 0xA9B5C9, 0xB9C2D2, 0xF2F6FF, 0xB9C6DA, 0xDDE4F0, 0x8E88AC, 0xC4BECA, 0xB9BECC }),
            (0.8f, new uint[]
            {
                0xFFD23F, 0xC9941A, 0xE2A03A, 0xF0B93A, 0xD9A93A, 0xF6B546, 0xA06820, 0xDFA63A, 0x9C6A22, 0xD9A23A, 0xE8AA43, 0xE8B23C, 0xFFC94A, 0xFFE27A, 0xB9781A,
                0xBC8132, 0xDBA23F, 0xE0A53C, 0xC98A3E, 0xD9A441, 0x5A647A, 0x5F6078, 0x68748C, 0x3A3150, 0x282238, 0x2B2540, 0x544C78, 0x8279AE, 0x737A8E,
            }),
            (0.55f, new uint[] { 0x493D50, 0x6E5E74, 0x8E8A94, 0x4A4456, 0x3A3A42, 0x222026, 0x5C5A62, 0x7C7480, 0x575060, 0x2C2434, 0x2E2A34, 0x3A3440, 0x4A4258, 0x4C4654, 0xBE7A44, 0xE0A060, 0x7A4A30, 0x5A3324, 0xC24A58 }),
            (0.3f, new uint[] { 0x8A5038, 0x9A5430, 0xC98250, 0x4E2A20, 0x5E8C7C }),
        };

        private static readonly Dictionary<int, float> Shines = Shine();

        private static Dictionary<int, float> Shine()
        {
            var shines = new Dictionary<int, float>();
            foreach (var metal in Metals)
            {
                foreach (uint paint in metal.Paints) shines[(int)paint] = metal.Gloss;
            }

            return shines;
        }

        private static float GlossOf(Color c)
        {
            Color32 b = c;
            return Shines.TryGetValue(b.r << 16 | b.g << 8 | b.b, out float gloss) ? gloss : 0f;
        }

        private readonly List<Part> _parts = new List<Part>();

        /// <summary>Shapes recorded since the last bake.</summary>
        public int ShapeCount => _parts.Count;

        public Transform Pivot(Transform parent, string name, Vector3 position, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            return t;
        }

        /// <summary>
        /// A box with its edges taken off, each edge a shade lighter than the faces, as worn stone,
        /// planed wood and hammered plate have it. Small and thin boxes keep a finer edge or none.
        /// </summary>
        public void Box(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Block(pivot, position, scale, color, euler, emission, MaxBevel);

        /// <summary>A box with a chosen edge: <paramref name="bevel"/> metres, never more than a third of its thinnest side.</summary>
        public void Block(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0, float bevel = 0.04f)
        {
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cube), position, scale, euler, color, emission);
            float thin = Mathf.Min(Mathf.Abs(scale.x), Mathf.Min(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            if (thin < ThinBox) return;
            var part = _parts[_parts.Count - 1];
            part.Bevel = Mathf.Min(bevel, thin * (bevel > MaxBevel ? 0.33f : 0.2f));
            _parts[_parts.Count - 1] = part;
        }

        public void Ball(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Round(Max(scale)), null, position, scale, euler, color, emission);

        public void Pill(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Round(Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)), true), null, position, scale, euler, color, emission);

        public void Can(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cylinder), position, scale, euler, color, emission);

        public void Cone(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Cone(Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z))), null, position, scale, euler, color, emission);

        public void Ring(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Torus, position, scale, euler, color, emission);

        /// <summary>Any CPU-readable mesh, e.g. from <see cref="ShapeMeshes"/>: slabs, lathes, shards.</summary>
        public void Custom(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, mesh, position, scale, euler, color, emission);

        /// <summary>A mesh whose colour runs from <paramref name="root"/> at its foot to <paramref name="tip"/> at its top: crystals, horns, flames.</summary>
        public void Fade(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Color root, Color tip, Vector3 euler = default, float emission = 0, float tipEmission = 0)
        {
            Add(pivot, mesh, position, scale, euler, root, emission);
            var part = _parts[_parts.Count - 1];
            part.Fades = true;
            tip.a = Mathf.Clamp01(tipEmission / 3f);
            part.Tip = tip;
            _parts[_parts.Count - 1] = part;
        }

        /// <summary>
        /// A band along an elliptical arc in the pivot's XY plane, turned by
        /// <paramref name="euler"/>: ribs, hooks, bows, rings; a thin one tapers like a brush stroke.
        /// Angles are degrees from +X towards +Y.
        /// </summary>
        public void Arc(Transform pivot, Vector3 centre, Vector2 radius, float fromDeg, float toDeg, int segments,
            Vector2 thickness, Color color, Vector3 euler = default, float emission = 0)
        {
            Add(pivot, FigureShape.Band(radius, fromDeg, toDeg, segments, thickness), null, centre, Vector3.one, euler, color, emission);
        }

        /// <summary>
        /// A rounded stroke through <paramref name="keys"/> (xyz, and w its width there), as thick as
        /// <paramref name="depth"/> of its width along <paramref name="facing"/>, ending in <paramref name="tip"/>:
        /// horns, tentacles, folds, straps, brows.
        /// </summary>
        public void Stroke(Transform pivot, Vector4[] keys, float depth, Vector3 facing, Color color, Color? tip = null, float emission = 0, int steps = 3, int sides = 6, float square = 2f)
        {
            Add(pivot, FigureShape.Stroke(keys, depth, facing, steps, sides, square), null, Vector3.zero, Vector3.one, default, color, emission);
            if (!tip.HasValue) return;
            var part = _parts[_parts.Count - 1];
            part.Fades = true;
            part.Tip = tip.Value;
            part.Tip.a = part.Color.a;
            _parts[_parts.Count - 1] = part;
        }

        /// <summary>
        /// Merges the recorded shapes into one mesh per group: each shape joins
        /// the nearest pivot above it that is in <paramref name="groups"/>, or
        /// the root. Returns the renderers it made.
        /// </summary>
        public List<Renderer> Bake(Transform root, HashSet<Transform> groups, Material material, string keep = null)
        {
            if (keep != null && Wear(keep, root, groups, material, out var worn)) return worn;
            var buckets = new Dictionary<Transform, Bucket>();
            var order = new List<Transform>();
            int partIndex = 0;
            foreach (var part in _parts)
            {
                var group = part.Pivot;
                while (group != root && group != null && !groups.Contains(group)) group = group.parent;
                if (group == null) group = root;
                if (!buckets.TryGetValue(group, out var bucket))
                {
                    bucket = new Bucket();
                    buckets[group] = bucket;
                    order.Add(group);
                }

                var matrix = FaceSeparation.Apply(part.Mesh, group.worldToLocalMatrix * part.Pivot.localToWorldMatrix * part.Local, FaceSeparation.CharacterReach, partIndex++);
                bucket.Shapes.Add(bucket.Vertices.Count);
                if (part.Bevel > 0f) AppendBevelled(bucket, matrix, part.Color, part.Bevel);
                else Append(bucket, part.Shape, matrix, part.Color, part.Fades ? part.Tip : part.Color);
                float gloss = GlossOf(part.Color);
                bucket.Metal |= gloss > 0f;
                while (bucket.Gloss.Count < bucket.Vertices.Count) bucket.Gloss.Add(new Vector2(gloss, 0f));
            }

            _parts.Clear();
            var paint = new FigurePaint();
            foreach (var group in order)
            {
                var bucket = buckets[group];
                paint.Add(bucket.Vertices, bucket.Normals, bucket.Colors, bucket.Triangles, bucket.Shapes, root.worldToLocalMatrix * group.localToWorldMatrix);
            }

            paint.Apply();
            var renderers = new List<Renderer>(order.Count);
            foreach (var group in order) renderers.Add(Emit(group, buckets[group], material));
            FigureCache.Keep(keep, renderers);
            return renderers;
        }

        private void Add(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission) =>
            Add(pivot, FigureShape.Of(mesh), mesh, position, scale, euler, color, emission);

        private void Add(Transform pivot, FigureShape shape, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission)
        {
            color.a = Mathf.Clamp01(emission / 3f);
            _parts.Add(new Part
            {
                Pivot = pivot,
                Shape = shape,
                Mesh = mesh,
                Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale),
                Color = color,
            });
        }

        private static void Append(Bucket bucket, FigureShape shape, Matrix4x4 matrix, Color color, Color tip)
        {
            var normalMatrix = matrix.inverse.transpose;
            bool flip = matrix.determinant < 0f;
            int start = bucket.Vertices.Count;
            var vertices = shape.Vertices;
            var normals = shape.Normals;
            bool fades = color != tip && shape.Top > shape.Foot;
            for (int i = 0; i < vertices.Length; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(vertices[i]));
                bucket.Normals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                var paint = fades ? Color.Lerp(color, tip, shape.Along != null ? shape.Along[i] : Mathf.InverseLerp(shape.Foot, shape.Top, vertices[i].y)) : color;
                bucket.Colors.Add(shape.Tints != null ? FigureShape.Tinted(paint, shape.Tints[i]) : paint);
            }

            var triangles = shape.Triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                // A mirrored shape (negative scale) turns inside out unless its winding flips too.
                bucket.Triangles.Add(start + triangles[i]);
                bucket.Triangles.Add(start + triangles[flip ? i + 2 : i + 1]);
                bucket.Triangles.Add(start + triangles[flip ? i + 1 : i + 2]);
            }
        }

        /// <summary>The unit cube under <paramref name="matrix"/> with its edges cut back by <paramref name="bevel"/> metres.</summary>
        private static void AppendBevelled(Bucket bucket, Matrix4x4 matrix, Color color, float bevel)
        {
            var inset = Vector3.zero;
            for (int axis = 0; axis < 3; axis++) inset[axis] = Mathf.Min(0.4f, bevel / Mathf.Max(1e-4f, matrix.GetColumn(axis).magnitude));
            var edge = new Color(Mathf.Min(1f, color.r * 1.16f + 0.03f), Mathf.Min(1f, color.g * 1.16f + 0.03f), Mathf.Min(1f, color.b * 1.16f + 0.03f), color.a);
            var centre = matrix.MultiplyPoint3x4(Vector3.zero);

            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3;
                int v = (axis + 2) % 3;
                for (int s = -1; s <= 1; s += 2)
                {
                    // The face.
                    Polygon(bucket, centre, color,
                        Corner(matrix, inset, axis, s, u, -1, v, -1, axis), Corner(matrix, inset, axis, s, u, 1, v, -1, axis),
                        Corner(matrix, inset, axis, s, u, 1, v, 1, axis), Corner(matrix, inset, axis, s, u, -1, v, 1, axis));
                    // The four edges that run along this axis: two here, two on the other pass.
                    for (int t = -1; t <= 1; t += 2)
                    {
                        Polygon(bucket, centre, edge,
                            Corner(matrix, inset, axis, -1, u, s, v, t, u), Corner(matrix, inset, axis, 1, u, s, v, t, u),
                            Corner(matrix, inset, axis, 1, u, s, v, t, v), Corner(matrix, inset, axis, -1, u, s, v, t, v));
                    }
                }
            }

            for (int corner = 0; corner < 8; corner++)
            {
                int x = (corner & 1) == 0 ? -1 : 1;
                int y = (corner & 2) == 0 ? -1 : 1;
                int z = (corner & 4) == 0 ? -1 : 1;
                Polygon(bucket, centre, edge,
                    Corner(matrix, inset, 0, x, 1, y, 2, z, 0), Corner(matrix, inset, 0, x, 1, y, 2, z, 1), Corner(matrix, inset, 0, x, 1, y, 2, z, 2));
            }
        }

        /// <summary>Dresses the recorded figure in the meshes kept from the last one of its name (<see cref="FigureCache"/>); false when there are none.</summary>
        private bool Wear(string name, Transform root, HashSet<Transform> groups, Material material, out List<Renderer> worn)
        {
            worn = null;
            var order = new List<Transform>();
            foreach (var part in _parts)
            {
                var group = part.Pivot;
                while (group != root && group != null && !groups.Contains(group)) group = group.parent;
                if (group == null) group = root;
                if (!order.Contains(group)) order.Add(group);
            }

            var kept = FigureCache.Find(name, order.Count);
            if (kept == null) return false;
            _parts.Clear();
            worn = new List<Renderer>(order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                var renderer = Emit(order[i], kept.Meshes[i], material);
                renderer.gameObject.AddComponent<SharedFigure>().Wear(kept);
                worn.Add(renderer);
            }

            return true;
        }

        /// <summary>A corner of the unit cube on the face <paramref name="flush"/>, pulled in along the other two axes.</summary>
        private static Vector3 Corner(Matrix4x4 matrix, Vector3 inset, int a, int signA, int b, int signB, int c, int signC, int flush)
        {
            var p = Vector3.zero;
            p[a] = signA * (flush == a ? 0.5f : 0.5f - inset[a]);
            p[b] = signB * (flush == b ? 0.5f : 0.5f - inset[b]);
            p[c] = signC * (flush == c ? 0.5f : 0.5f - inset[c]);
            return matrix.MultiplyPoint3x4(p);
        }

        private static void Polygon(Bucket bucket, Vector3 centre, Color color, Vector3 a, Vector3 b, Vector3 c, Vector3? d = null)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            bool flip = Vector3.Dot(normal, a - centre) < 0f;
            if (flip) normal = -normal;
            int start = bucket.Vertices.Count;
            bucket.Vertices.Add(a);
            bucket.Vertices.Add(b);
            bucket.Vertices.Add(c);
            if (d.HasValue) bucket.Vertices.Add(d.Value);
            for (int i = start; i < bucket.Vertices.Count; i++)
            {
                bucket.Normals.Add(normal);
                bucket.Colors.Add(color);
            }

            bucket.Triangles.Add(start);
            bucket.Triangles.Add(start + (flip ? 2 : 1));
            bucket.Triangles.Add(start + (flip ? 1 : 2));
            if (!d.HasValue) return;
            bucket.Triangles.Add(start);
            bucket.Triangles.Add(start + (flip ? 3 : 2));
            bucket.Triangles.Add(start + (flip ? 2 : 3));
        }

        private static Renderer Emit(Transform parent, Bucket bucket, Material material)
        {
            var mesh = new Mesh { name = parent.name + " (enemy)" };
            if (bucket.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(bucket.Vertices);
            mesh.SetNormals(bucket.Normals);
            mesh.SetColors(FigurePaint.Pack(bucket.Colors));
            if (bucket.Metal) mesh.SetUVs(HeroKit.GlossChannel, bucket.Gloss);
            mesh.SetTriangles(bucket.Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            var renderer = Emit(parent, mesh, material);
            renderer.gameObject.AddComponent<OwnedMesh>().Mesh = mesh;
            return renderer;
        }

        private static Renderer Emit(Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject("Baked");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        private static float Max(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));
    }

    /// <summary>
    /// Frees a mesh built at run time together with the object that draws it:
    /// when the enemy is destroyed, or once a shattered piece stops flying.
    /// </summary>
    public sealed class OwnedMesh : MonoBehaviour
    {
        public Mesh Mesh;

        private void OnDestroy()
        {
            if (Mesh == null) return;
            if (Application.isPlaying) Destroy(Mesh);
            else DestroyImmediate(Mesh);
        }
    }
}
