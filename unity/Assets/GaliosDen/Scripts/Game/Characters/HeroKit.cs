using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds a hero from shapes without a GameObject per shape. Each shape is
    /// recorded against its pivot; <see cref="Bake"/> then merges every shape
    /// that moves with the same animated pivot into one vertex-coloured mesh.
    /// A hero of ~200 shapes ends up as ~12 renderers, one per moving part,
    /// using the same toon shader the dungeon bakes with.
    /// </summary>
    public sealed class HeroKit
    {
        private struct Part
        {
            public Transform Pivot;
            public Mesh Mesh;
            public Matrix4x4 Local;

            /// <summary>RGB colour; alpha is emission / 3, which is how the baked toon shader reads it.</summary>
            public Color Color;
        }

        private sealed class Bucket
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>Shapes smaller than this use a coarse sphere: nobody counts the facets on a button.</summary>
        private const float SmallShape = 0.13f;

        private static readonly Matrix4x4 MirrorX = Matrix4x4.Scale(new Vector3(-1, 1, 1));
        private static Mesh _smallBall;
        private static Mesh _smallPill;

        private readonly List<Part> _parts = new List<Part>();

        public int ShapeCount => _parts.Count;

        /// <summary>
        /// Recolours every shape added while it is set: the builder points it
        /// at a palette shift while the outfit goes on, so one gene can
        /// restyle a whole class outfit without touching it.
        /// </summary>
        public System.Func<Color, Color> Filter;

        public Transform Pivot(Transform parent, string name, Vector3 position, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            return t;
        }

        public void Box(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cube), position, scale, euler, color, emission);

        public void Ball(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, Max(scale) < SmallShape ? SmallBall : MeshFactory.Primitive(PrimitiveType.Sphere), position, scale, euler, color, emission);

        public void Pill(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, Max(scale) < SmallShape ? SmallPill : MeshFactory.Primitive(PrimitiveType.Capsule), position, scale, euler, color, emission);

        public void Can(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cylinder), position, scale, euler, color, emission);

        public void Cone(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Cone, position, scale, euler, color, emission);

        public void Ring(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Torus, position, scale, euler, color, emission);

        /// <summary>
        /// Short boxes laid along an elliptical arc in the pivot's XY plane,
        /// turned by <paramref name="euler"/>: head bands, straps, sashes.
        /// Angles are degrees from +X towards +Y.
        /// </summary>
        public void Arc(Transform pivot, Vector3 center, Vector2 radius, float fromDeg, float toDeg, int segments,
            Vector2 thickness, Color color, Vector3 euler = default)
        {
            var turn = Quaternion.Euler(euler);
            float step = (toDeg - fromDeg) / segments;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (fromDeg + step * i) * Mathf.Deg2Rad;
                float a1 = (fromDeg + step * (i + 1)) * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Cos(a0) * radius.x, Mathf.Sin(a0) * radius.y, 0);
                var p1 = new Vector3(Mathf.Cos(a1) * radius.x, Mathf.Sin(a1) * radius.y, 0);
                var mid = (p0 + p1) * 0.5f;
                var along = p1 - p0;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                var rotation = turn * Quaternion.Euler(0, 0, angle);
                var local = Matrix4x4.TRS(center + turn * mid, rotation,
                    new Vector3(along.magnitude * 1.12f, thickness.x, thickness.y));
                var tinted = Filter != null ? Filter(color) : color;
                tinted.a = 0f;
                _parts.Add(new Part { Pivot = pivot, Mesh = MeshFactory.Primitive(PrimitiveType.Cube), Local = local, Color = tinted });
            }
        }

        /// <summary>
        /// Reflects every pivot under <paramref name="root"/> across its YZ
        /// plane. Shapes follow at bake time. Every primitive is symmetric in X,
        /// so the mirrored hero is built from the same meshes with no negative
        /// scales, and the rig still animates it with ordinary rotations.
        /// </summary>
        public static void MirrorPivots(Transform root)
        {
            var stack = new Stack<Transform>();
            for (int i = 0; i < root.childCount; i++) stack.Push(root.GetChild(i));
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                var p = t.localPosition;
                t.localPosition = new Vector3(-p.x, p.y, p.z);
                var q = t.localRotation;
                t.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);
                for (int i = 0; i < t.childCount; i++) stack.Push(t.GetChild(i));
            }
        }

        /// <summary>The same reflection applied to an Euler pose the rig lerps between.</summary>
        public static Vector3 MirrorEuler(Vector3 euler) => new Vector3(euler.x, -euler.y, -euler.z);

        /// <summary>
        /// Merges the recorded shapes into one mesh per group: each shape joins
        /// the nearest pivot above it that is in <paramref name="groups"/> (or
        /// the root). Returns the renderers it made.
        /// </summary>
        public List<Renderer> Bake(Transform root, HashSet<Transform> groups, Material material, bool mirrored)
        {
            var buckets = new Dictionary<Transform, Bucket>();
            foreach (var part in _parts)
            {
                var group = part.Pivot;
                while (group != root && !groups.Contains(group)) group = group.parent;
                if (!buckets.TryGetValue(group, out var bucket))
                {
                    bucket = new Bucket();
                    buckets[group] = bucket;
                }

                var local = mirrored ? MirrorX * part.Local * MirrorX : part.Local;
                var matrix = group.worldToLocalMatrix * part.Pivot.localToWorldMatrix * local;
                Append(bucket, part.Mesh, matrix, part.Color);
            }

            _parts.Clear();
            var renderers = new List<Renderer>();
            foreach (var pair in buckets)
            {
                renderers.Add(Emit(pair.Key, pair.Value, material, null));
            }

            return renderers;
        }

        /// <summary>
        /// Merges every recorded shape into one see-through mesh under
        /// <paramref name="root"/>, with soft light from <paramref name="lightDir"/>
        /// baked into the vertex colours. Shape alpha is kept. The UVs all sit
        /// at the centre of the soft-glow disc, so the glow shader draws flat colour.
        /// </summary>
        public Renderer BakeTranslucent(Transform root, Material material, Vector3 lightDir)
        {
            var bucket = new Bucket();
            var light = lightDir.normalized;
            foreach (var part in _parts)
            {
                var matrix = root.worldToLocalMatrix * part.Pivot.localToWorldMatrix * part.Local;
                int start = bucket.Vertices.Count;
                Append(bucket, part.Mesh, matrix, part.Color);
                for (int i = start; i < bucket.Vertices.Count; i++)
                {
                    float lit = 0.62f + 0.38f * Mathf.Max(0f, Vector3.Dot(bucket.Normals[i], light));
                    float rim = Mathf.Pow(1f - Mathf.Abs(bucket.Normals[i].z), 3f) * 0.25f;
                    var c = bucket.Colors[i];
                    bucket.Colors[i] = new Color(Mathf.Min(1f, c.r * lit + rim), Mathf.Min(1f, c.g * lit + rim), Mathf.Min(1f, c.b * lit + rim), c.a);
                }
            }

            _parts.Clear();
            var uv = new List<Vector2>(bucket.Vertices.Count);
            for (int i = 0; i < bucket.Vertices.Count; i++) uv.Add(new Vector2(0.5f, 0.5f));
            return Emit(root, bucket, material, uv);
        }

        private void Add(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission)
        {
            if (Filter != null)
            {
                color.a = 1f;
                color = Filter(color);
            }

            color.a = Mathf.Clamp01(emission / 3f);
            _parts.Add(new Part
            {
                Pivot = pivot,
                Mesh = mesh,
                Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale),
                Color = color,
            });
        }

        /// <summary>For see-through shapes: colour alpha is opacity, not emission.</summary>
        public void Shape(Transform pivot, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            var mesh = type == PrimitiveType.Sphere && Max(scale) < SmallShape ? SmallBall : MeshFactory.Primitive(type);
            _parts.Add(new Part { Pivot = pivot, Mesh = mesh, Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale), Color = color });
        }

        private static void Append(Bucket bucket, Mesh mesh, Matrix4x4 matrix, Color color)
        {
            var normalMatrix = matrix.inverse.transpose;
            int start = bucket.Vertices.Count;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(vertices[i]));
                bucket.Normals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                bucket.Colors.Add(color);
            }

            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i++) bucket.Triangles.Add(start + triangles[i]);
        }

        private static Renderer Emit(Transform parent, Bucket bucket, Material material, List<Vector2> uv)
        {
            var mesh = new Mesh { name = parent.name + " (hero)" };
            if (bucket.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(bucket.Vertices);
            mesh.SetNormals(bucket.Normals);
            mesh.SetColors(bucket.Colors);
            if (uv != null) mesh.SetUVs(0, uv);
            mesh.SetTriangles(bucket.Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            var go = new GameObject("Baked");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<BakedMesh>().Mesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        private static float Max(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

        private static Mesh SmallBall => _smallBall != null ? _smallBall : _smallBall = Lathe("GD_SmallBall", 0f);

        private static Mesh SmallPill => _smallPill != null ? _smallPill : _smallPill = Lathe("GD_SmallPill", 0.5f);

        /// <summary>A coarse sphere or capsule with the same size as the fine ones.</summary>
        private static Mesh Lathe(string name, float halfHeight)
        {
            // An odd ring count keeps a ring off the equator, so a capsule's straight middle stays straight.
            const int segments = 10;
            const int rings = 7;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                float y = Mathf.Cos(phi);
                float ring = Mathf.Sin(phi);
                float offset = y > 0 ? halfHeight : -halfHeight;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2 * Mathf.PI * s / segments;
                    var n = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring);
                    vertices.Add(n * 0.5f + Vector3.up * offset);
                    normals.Add(n);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + segments + 1;
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// Frees a baked hero mesh together with the object that draws it: on a
    /// rebuild, or once a shattered piece has finished flying.
    /// </summary>
    public sealed class BakedMesh : MonoBehaviour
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
