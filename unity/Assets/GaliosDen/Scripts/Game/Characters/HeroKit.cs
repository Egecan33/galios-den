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

            public int Layer;
        }

        private sealed class Bucket
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>The hideable layers in this mesh, lowest first, and the triangle index each starts at.</summary>
            public List<int> Layers;
            public List<int> Starts;

            public void Mark(int layer)
            {
                if (Layers == null)
                {
                    Layers = new List<int>();
                    Starts = new List<int>();
                }

                if (Layers.Count > 0 && Layers[Layers.Count - 1] == layer) return;
                Layers.Add(layer);
                Starts.Add(Triangles.Count);
            }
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

        /// <summary>
        /// Shapes added while this is above zero can be hidden after the bake
        /// (see <see cref="BakedMesh.Hide"/>): the class weapon, the class
        /// boots, the hat and the hair a worn helm would clip through. See
        /// <see cref="HideLayer"/>.
        /// </summary>
        public int Layer;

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
                _parts.Add(new Part { Pivot = pivot, Mesh = MeshFactory.Primitive(PrimitiveType.Cube), Local = local, Color = tinted, Layer = Layer });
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
            var buckets = Fill(root, groups, mirrored);
            var renderers = new List<Renderer>();
            foreach (var pair in buckets)
            {
                renderers.Add(Emit(pair.Key, pair.Value, material, null));
            }

            return renderers;
        }

        /// <summary>
        /// Adds the recorded shapes to a hero that is already baked: each
        /// group's shapes join what its baked mesh shows now, so worn gear
        /// costs no draw call of its own. A group without a baked mesh gets
        /// one. Returns the meshes it dressed; <see cref="BakedMesh.Undress"/>
        /// takes the shapes off again.
        /// </summary>
        public List<BakedMesh> BakeOnto(Transform root, HashSet<Transform> groups, Material material, bool mirrored)
        {
            var buckets = Fill(root, groups, mirrored);
            var dressed = new List<BakedMesh>();
            foreach (var pair in buckets)
            {
                var baked = BakedMesh.Of(pair.Key);
                if (baked == null)
                {
                    baked = Emit(pair.Key, pair.Value, material, null).GetComponent<BakedMesh>();
                    baked.Loose = true;
                }
                else
                {
                    baked.Dress(pair.Value.Vertices, pair.Value.Normals, pair.Value.Colors, pair.Value.Triangles);
                }

                dressed.Add(baked);
            }

            return dressed;
        }

        /// <summary>
        /// Sorts the recorded shapes into one bucket per group. Layered shapes
        /// go last in each mesh, lowest layer first, so a layer and the ones
        /// after it can be cut off the end of the index list.
        /// </summary>
        private Dictionary<Transform, Bucket> Fill(Transform root, HashSet<Transform> groups, bool mirrored)
        {
            var buckets = new Dictionary<Transform, Bucket>();
            int layer = 0;
            while (true)
            {
                int next = int.MaxValue;
                foreach (var part in _parts)
                {
                    if (part.Layer > layer && part.Layer < next) next = part.Layer;
                    if (part.Layer != layer) continue;
                    var group = part.Pivot;
                    while (group != root && !groups.Contains(group)) group = group.parent;
                    if (!buckets.TryGetValue(group, out var bucket))
                    {
                        bucket = new Bucket();
                        buckets[group] = bucket;
                    }

                    if (layer > 0) bucket.Mark(layer);
                    var local = mirrored ? MirrorX * part.Local * MirrorX : part.Local;
                    var matrix = group.worldToLocalMatrix * part.Pivot.localToWorldMatrix * local;
                    Append(bucket, part.Mesh, matrix, part.Color);
                }

                if (next == int.MaxValue) break;
                layer = next;
            }

            _parts.Clear();
            return buckets;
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
                Layer = Layer,
            });
        }

        /// <summary>
        /// Any other mesh (see <see cref="ShapeMeshes"/>). A mirrored hero
        /// reflects it across X, so it must be the same on both sides of its YZ plane.
        /// </summary>
        public void Custom(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, mesh, position, scale, euler, color, emission);

        /// <summary>For see-through shapes: colour alpha is opacity, not emission.</summary>
        public void Shape(Transform pivot, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            var mesh = type == PrimitiveType.Sphere && Max(scale) < SmallShape ? SmallBall : MeshFactory.Primitive(type);
            _parts.Add(new Part { Pivot = pivot, Mesh = mesh, Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale), Color = color, Layer = Layer });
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
            var baked = go.AddComponent<BakedMesh>();
            baked.Mesh = mesh;
            baked.SetLayers(bucket.Layers, bucket.Starts, bucket.Triangles.Count);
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
    /// What a baked hero keeps hideable, as <see cref="HeroKit.Layer"/>
    /// values. A mesh only ever holds the layers of one line, so hiding one
    /// layer never takes another line's shapes with it.
    /// </summary>
    public static class HideLayer
    {
        /// <summary>The class weapon, hidden while a gear weapon is in the hand.</summary>
        public const int Weapon = 1;

        /// <summary>The class boots, hidden under worn boots.</summary>
        public const int Boots = 2;

        /// <summary>Hair, a topknot or goggles on top of the skull: hidden under a helm that covers the head.</summary>
        public const int HairTop = 3;

        /// <summary>The knight's own helmet: hidden under a covering helm, kept under a crown.</summary>
        public const int HelmShell = 4;

        /// <summary>Hats and plumes: hidden under any worn helm.</summary>
        public const int Topper = 5;

        /// <summary>The class's own shoulder pieces (the knight's pauldrons, the brute's fur): worn armor brings its own.</summary>
        public const int Shoulders = 6;

        public static int Bit(int layer) => 1 << layer;
    }

    /// <summary>
    /// Frees a baked hero mesh together with the object that draws it: on a
    /// rebuild, or once a shattered piece has finished flying. It can also
    /// hide the layered shapes at the end of its mesh, and show worn gear
    /// merged into the mesh in its place.
    /// </summary>
    public sealed class BakedMesh : MonoBehaviour
    {
        private static readonly List<Vector3> Vertices = new List<Vector3>();
        private static readonly List<Vector3> Normals = new List<Vector3>();
        private static readonly List<Color> Colors = new List<Color>();
        private static readonly List<int> Triangles = new List<int>();

        public Mesh Mesh;

        /// <summary>Set on a mesh that holds nothing but gear: it goes when the gear comes off.</summary>
        [System.NonSerialized] public bool Loose;

        private int[] _layers;
        private int[] _starts;
        private int _indices;
        private int _shown = -1;
        private Bounds _bounds;
        private Mesh _worn;

        /// <summary>The baked mesh drawn directly under <paramref name="group"/>, or null.</summary>
        public static BakedMesh Of(Transform group)
        {
            for (int i = 0; i < group.childCount; i++)
            {
                var child = group.GetChild(i);
                if (child.name != "Baked") continue;
                var baked = child.GetComponent<BakedMesh>();
                if (baked != null) return baked;
            }

            return null;
        }

        /// <summary>True when part of this mesh can be hidden.</summary>
        public bool Layered => _layers != null;

        /// <summary>True while gear is merged into what this object draws.</summary>
        public bool Dressed => _worn != null;

        internal void SetLayers(List<int> layers, List<int> starts, int indices)
        {
            _indices = indices;
            if (layers == null || Mesh == null) return;
            _layers = layers.ToArray();
            _starts = starts.ToArray();
            _bounds = Mesh.bounds;
        }

        /// <summary>
        /// Hides the first layer named in <paramref name="mask"/> (bits from
        /// <see cref="HideLayer.Bit"/>) and every layer baked after it; zero
        /// shows the whole mesh again.
        /// </summary>
        public void Hide(int mask)
        {
            if (_layers == null || Mesh == null) return;
            int count = _indices;
            for (int i = 0; i < _layers.Length; i++)
            {
                if ((mask & HideLayer.Bit(_layers[i])) == 0) continue;
                count = _starts[i];
                break;
            }

            if (_shown < 0 && count == _indices) return;
            if (count == _shown) return;
            _shown = count;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, count));
            // The bounds stay those of the whole mesh: a hidden hat must not change when the head is culled.
            Mesh.bounds = _bounds;
        }

        /// <summary>
        /// Draws the given shapes together with whatever of the baked mesh is
        /// not hidden, as one mesh. Call <see cref="Hide"/> first.
        /// </summary>
        internal void Dress(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles)
        {
            Undress();
            if (Mesh == null) return;
            Mesh.GetVertices(Vertices);
            Mesh.GetNormals(Normals);
            Mesh.GetColors(Colors);
            Mesh.GetIndices(Triangles, 0);
            int offset = Vertices.Count;
            Vertices.AddRange(vertices);
            Normals.AddRange(normals);
            Colors.AddRange(colors);
            for (int i = 0; i < triangles.Count; i++) Triangles.Add(offset + triangles[i]);

            var worn = new Mesh { name = Mesh.name + " geared" };
            if (Vertices.Count > 65000) worn.indexFormat = IndexFormat.UInt32;
            worn.SetVertices(Vertices);
            worn.SetNormals(Normals);
            worn.SetColors(Colors);
            worn.SetTriangles(Triangles, 0);
            worn.RecalculateBounds();
            worn.UploadMeshData(false);
            _worn = worn;
            GetComponent<MeshFilter>().sharedMesh = worn;
        }

        /// <summary>Takes the gear off: the baked mesh is drawn again as it was.</summary>
        internal void Undress()
        {
            if (_worn == null) return;
            var filter = GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = Mesh;
            Free(_worn);
            _worn = null;
        }

        private void OnDestroy()
        {
            if (_worn != null) Free(_worn);
            if (Mesh != null) Free(Mesh);
        }

        private static void Free(Mesh mesh)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
