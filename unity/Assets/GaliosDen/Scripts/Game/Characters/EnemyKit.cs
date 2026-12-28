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
        }

        /// <summary>Balls and pills smaller than this use a coarse mesh: nobody counts the facets on a rivet.</summary>
        private const float SmallShape = 0.13f;

        /// <summary>The edge of an ordinary box, in metres, and the thinnest box that gets one.</summary>
        private const float MaxBevel = 0.016f;
        private const float ThinBox = 0.035f;

        private static Mesh _smallBall;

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
            Add(pivot, Max(scale) < SmallShape ? SmallBall : MeshFactory.Primitive(PrimitiveType.Sphere), position, scale, euler, color, emission);

        public void Pill(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Capsule), position, scale, euler, color, emission);

        public void Can(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cylinder), position, scale, euler, color, emission);

        public void Cone(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Cone, position, scale, euler, color, emission);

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
        /// Short boxes laid along an elliptical arc in the pivot's XY plane,
        /// turned by <paramref name="euler"/>: ribs, hooks, bows, bands.
        /// Angles are degrees from +X towards +Y.
        /// </summary>
        public void Arc(Transform pivot, Vector3 centre, Vector2 radius, float fromDeg, float toDeg, int segments,
            Vector2 thickness, Color color, Vector3 euler = default, float emission = 0)
        {
            var turn = Quaternion.Euler(euler);
            float step = (toDeg - fromDeg) / segments;
            color.a = Mathf.Clamp01(emission / 3f);
            for (int i = 0; i < segments; i++)
            {
                float a0 = (fromDeg + step * i) * Mathf.Deg2Rad;
                float a1 = (fromDeg + step * (i + 1)) * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Cos(a0) * radius.x, Mathf.Sin(a0) * radius.y, 0);
                var p1 = new Vector3(Mathf.Cos(a1) * radius.x, Mathf.Sin(a1) * radius.y, 0);
                var along = p1 - p0;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                var local = Matrix4x4.TRS(centre + turn * ((p0 + p1) * 0.5f), turn * Quaternion.Euler(0, 0, angle),
                    new Vector3(along.magnitude * 1.12f, thickness.x, thickness.y));
                _parts.Add(new Part { Pivot = pivot, Mesh = MeshFactory.Primitive(PrimitiveType.Cube), Local = local, Color = color });
            }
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
                if (part.Bevel > 0f) AppendBevelled(bucket, matrix, part.Color, part.Bevel);
                else Append(bucket, part.Mesh, matrix, part.Color, part.Fades ? part.Tip : part.Color);
            }

            _parts.Clear();
            var paint = new FigurePaint();
            foreach (var group in order)
            {
                var bucket = buckets[group];
                paint.Add(bucket.Vertices, bucket.Normals, bucket.Colors, bucket.Triangles, root.worldToLocalMatrix * group.localToWorldMatrix);
            }

            paint.Apply();
            var renderers = new List<Renderer>(order.Count);
            foreach (var group in order) renderers.Add(Emit(group, buckets[group], material));
            FigureCache.Keep(keep, renderers);
            return renderers;
        }

        private void Add(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission)
        {
            color.a = Mathf.Clamp01(emission / 3f);
            _parts.Add(new Part
            {
                Pivot = pivot,
                Mesh = mesh,
                Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale),
                Color = color,
            });
        }

        private static void Append(Bucket bucket, Mesh mesh, Matrix4x4 matrix, Color color, Color tip)
        {
            var normalMatrix = matrix.inverse.transpose;
            bool flip = matrix.determinant < 0f;
            int start = bucket.Vertices.Count;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            float foot = mesh.bounds.min.y;
            float top = mesh.bounds.max.y;
            bool fades = color != tip && top > foot;
            for (int i = 0; i < vertices.Length; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(vertices[i]));
                bucket.Normals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                bucket.Colors.Add(fades ? Color.Lerp(color, tip, Mathf.InverseLerp(foot, top, vertices[i].y)) : color);
            }

            var triangles = mesh.triangles;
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
            mesh.SetColors(bucket.Colors);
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

        private static Mesh SmallBall => _smallBall != null
            ? _smallBall
            : _smallBall = ShapeMeshes.Lathe("GD_EnemySmallBall", SmallBallProfile(), 10, false);

        private static Vector2[] SmallBallProfile()
        {
            const int rings = 7;
            var profile = new Vector2[rings + 1];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                profile[r] = new Vector2(Mathf.Sin(phi) * 0.5f, -Mathf.Cos(phi) * 0.5f);
            }

            return profile;
        }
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
