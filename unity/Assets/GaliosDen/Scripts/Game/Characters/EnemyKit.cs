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

        public void Box(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cube), position, scale, euler, color, emission);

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
        public List<Renderer> Bake(Transform root, HashSet<Transform> groups, Material material)
        {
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
                Append(bucket, part.Mesh, matrix, part.Color);
            }

            _parts.Clear();
            var renderers = new List<Renderer>(order.Count);
            foreach (var group in order) renderers.Add(Emit(group, buckets[group], material));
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

        private static void Append(Bucket bucket, Mesh mesh, Matrix4x4 matrix, Color color)
        {
            var normalMatrix = matrix.inverse.transpose;
            bool flip = matrix.determinant < 0f;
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
            for (int i = 0; i < triangles.Length; i += 3)
            {
                // A mirrored shape (negative scale) turns inside out unless its winding flips too.
                bucket.Triangles.Add(start + triangles[i]);
                bucket.Triangles.Add(start + triangles[flip ? i + 2 : i + 1]);
                bucket.Triangles.Add(start + triangles[flip ? i + 1 : i + 2]);
            }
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

            var go = new GameObject("Baked");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<OwnedMesh>().Mesh = mesh;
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
