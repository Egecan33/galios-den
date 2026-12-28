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
            public FigureShape Shape;

            /// <summary>The mesh the shape was read from, when it has one: it settles which of two flush faces is in front.</summary>
            public Mesh Mesh;

            public Matrix4x4 Local;

            /// <summary>RGB colour; alpha is emission / 3, which is how the baked toon shader reads it.</summary>
            public Color Color;

            /// <summary>The colour a stroke ends in; it runs there along its length.</summary>
            public Color Tip;
            public bool Fades;

            public int Layer;

            /// <summary>How metallic the shape reads, 0 to 1 (see <see cref="Shine"/>).</summary>
            public float Gloss;

            /// <summary>Boxes and cans are rounded off in real millimetres while baking, so they need their size.</summary>
            public Form Form;

            public Vector3 Size;
        }

        private enum Form
        {
            Mesh,
            Box,
            Can,
        }

        private sealed class Bucket
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<Vector2> Gloss = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>The first vertex of every shape: each is painted from its foot to its top on its own.</summary>
            public readonly List<int> Shapes = new List<int>();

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

        /// <summary>The rounding of an edge in metres, and the most of a thin part it may take.</summary>
        private const float Bevel = 0.013f;
        private const float BevelShare = 0.32f;

        /// <summary>The mesh channel that carries the metal gloss to the toon shader (TEXCOORD3, x).</summary>
        internal const int GlossChannel = 3;

        private static readonly Dictionary<int, float> Shines = new Dictionary<int, float>();

        /// <summary>
        /// Declares paints that are metal: every shape added in one of these
        /// colours catches light like steel or gold, whatever a gene recolours it to later.
        /// </summary>
        public static void Shine(float gloss, params Color[] paints)
        {
            foreach (var paint in paints) Shines[Key(paint)] = gloss;
        }

        private static int Key(Color c)
        {
            Color32 b = c;
            return b.r << 16 | b.g << 8 | b.b;
        }

        private static float GlossOf(Color c) => Shines.TryGetValue(Key(c), out float gloss) ? gloss : 0f;

        private static readonly Matrix4x4 MirrorX = Matrix4x4.Scale(new Vector3(-1, 1, 1));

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

        /// <summary>Shapes whose middle lies lower than this in the root's space are left out of the bake: a picture of a face needs no boots.</summary>
        public float CutBelow = float.NegativeInfinity;

        public Transform Pivot(Transform parent, string name, Vector3 position, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localEulerAngles = euler;
            return t;
        }

        public void Box(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cube), position, scale, euler, color, emission, Form.Box);

        public void Ball(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Round(Max(scale)), null, position, scale, euler, color, emission);

        public void Pill(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Round(Mathf.Max(scale.x, scale.z), true), null, position, scale, euler, color, emission);

        public void Can(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Primitive(PrimitiveType.Cylinder), position, scale, euler, color, emission, Form.Can);

        public void Cone(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, FigureShape.Cone(Mathf.Max(scale.x, scale.z)), null, position, scale, euler, color, emission);

        public void Ring(Transform pivot, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, MeshFactory.Torus, position, scale, euler, color, emission);

        /// <summary>
        /// A band along an elliptical arc in the pivot's XY plane, turned by
        /// <paramref name="euler"/>: head bands, straps, sashes; a thin one
        /// tapers like a brush stroke. Angles are degrees from +X towards +Y.
        /// </summary>
        public void Arc(Transform pivot, Vector3 center, Vector2 radius, float fromDeg, float toDeg, int segments,
            Vector2 thickness, Color color, Vector3 euler = default, float emission = 0f)
        {
            Add(pivot, FigureShape.Band(radius, fromDeg, toDeg, segments, thickness), null, center, Vector3.one, euler, color, emission);
        }

        /// <summary>
        /// A rounded stroke through <paramref name="keys"/> (xyz, and w its width there), as thick as
        /// <paramref name="depth"/> of its width along <paramref name="facing"/>: brows, locks of hair, plumes, straps.
        /// </summary>
        public void Stroke(Transform pivot, Vector4[] keys, float depth, Vector3 facing, Color color, float emission = 0, int steps = 3, int sides = 6, float square = 2f) =>
            Add(pivot, FigureShape.Stroke(keys, depth, facing, steps, sides, square), null, Vector3.zero, Vector3.one, default, color, emission);

        /// <summary>The same stroke running from one colour to another along its length.</summary>
        public void Fade(Transform pivot, Vector4[] keys, float depth, Vector3 facing, Color color, Color tip, float emission = 0, int steps = 3, int sides = 6)
        {
            Stroke(pivot, keys, depth, facing, color, emission, steps, sides);
            var part = _parts[_parts.Count - 1];
            part.Tip = Filter != null ? Filter(tip) : tip;
            part.Tip.a = part.Color.a;
            part.Fades = true;
            _parts[_parts.Count - 1] = part;
        }

        /// <summary>
        /// Reflects every pivot under <paramref name="root"/> across its YZ
        /// plane. Shapes follow at bake time, so the mirrored hero has no negative
        /// scales and the rig still animates it with ordinary rotations.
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
            Paint(root, buckets, 0.52f, 0.12f);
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
            Paint(root, buckets, 0.5f, 0f);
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
                    baked.Dress(pair.Value.Vertices, pair.Value.Normals, pair.Value.Colors, pair.Value.Gloss, pair.Value.Triangles);
                }

                dressed.Add(baked);
            }

            return dressed;
        }

        /// <summary>Bakes soft contact shade into the paint: under brims, between limbs, where a strap meets the back.</summary>
        private static void Paint(Transform root, Dictionary<Transform, Bucket> buckets, float contact, float floor)
        {
            var paint = new FigurePaint();
            foreach (var pair in buckets)
            {
                paint.Add(pair.Value.Vertices, pair.Value.Normals, pair.Value.Colors, pair.Value.Triangles, pair.Value.Shapes, root.worldToLocalMatrix * pair.Key.localToWorldMatrix);
            }

            paint.Apply(contact, floor);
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
            int order = 0;
            while (true)
            {
                int next = int.MaxValue;
                foreach (var part in _parts)
                {
                    if (part.Layer > layer && part.Layer < next) next = part.Layer;
                    if (part.Layer != layer || Cut(root, part)) continue;
                    var group = part.Pivot;
                    while (group != root && !groups.Contains(group)) group = group.parent;
                    if (!buckets.TryGetValue(group, out var bucket))
                    {
                        bucket = new Bucket();
                        buckets[group] = bucket;
                    }

                    if (layer > 0) bucket.Mark(layer);
                    // Boxes and cans are the same on both sides; anything else is reflected whole and its faces are turned back out.
                    var local = !mirrored ? part.Local : part.Form == Form.Mesh ? MirrorX * part.Local : MirrorX * part.Local * MirrorX;
                    var matrix = group.worldToLocalMatrix * part.Pivot.localToWorldMatrix * local;
                    // Two flush faces of one hero would fight in the depth buffer, as in the enemies' and the rooms' bakes.
                    matrix = FaceSeparation.Apply(part.Mesh, matrix, FaceSeparation.CharacterReach, order++);
                    int start = bucket.Vertices.Count;
                    bucket.Shapes.Add(start);
                    if (part.Form == Form.Box) AppendBox(bucket, matrix, part.Size, part.Color);
                    else if (part.Form == Form.Can) AppendCan(bucket, matrix, part.Size, part.Color);
                    else Append(bucket, part, matrix);
                    for (int v = start; v < bucket.Vertices.Count; v++) bucket.Gloss.Add(new Vector2(part.Gloss, 0f));
                }

                if (next == int.MaxValue) break;
                layer = next;
            }

            _parts.Clear();
            return buckets;
        }

        private bool Cut(Transform root, Part part)
        {
            if (float.IsNegativeInfinity(CutBelow)) return false;
            var middle = part.Local.MultiplyPoint3x4(part.Mesh.bounds.center);
            return root.InverseTransformPoint(part.Pivot.TransformPoint(middle)).y < CutBelow;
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
                Append(bucket, part, matrix);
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

        private void Add(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission, Form form = Form.Mesh) =>
            Add(pivot, FigureShape.Of(mesh), mesh, position, scale, euler, color, emission, form);

        private void Add(Transform pivot, FigureShape shape, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Color color, float emission, Form form = Form.Mesh)
        {
            // A thin needle or a flat sheet has no size to round off.
            if (Mathf.Min(Mathf.Abs(scale.x), Mathf.Min(Mathf.Abs(scale.y), Mathf.Abs(scale.z))) < 0.0005f) form = Form.Mesh;
            float gloss = GlossOf(color);
            if (Filter != null)
            {
                color.a = 1f;
                color = Filter(color);
            }

            color.a = Mathf.Clamp01(emission / 3f);
            _parts.Add(new Part
            {
                Pivot = pivot,
                Shape = shape,
                Mesh = mesh,
                Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale),
                Color = color,
                Layer = Layer,
                Gloss = gloss,
                Form = form,
                Size = scale,
            });
        }

        /// <summary>Any other mesh that is built once and kept (see <see cref="ShapeMeshes"/>).</summary>
        public void Custom(Transform pivot, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Add(pivot, mesh, position, scale, euler, color, emission);

        /// <summary>For see-through shapes: colour alpha is opacity, not emission.</summary>
        public void Shape(Transform pivot, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            var shape = type == PrimitiveType.Sphere ? FigureShape.Round(Max(scale)) : FigureShape.Of(MeshFactory.Primitive(type));
            _parts.Add(new Part { Pivot = pivot, Shape = shape, Local = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale), Color = color, Layer = Layer });
        }

        private static void Append(Bucket bucket, in Part part, Matrix4x4 matrix)
        {
            var shape = part.Shape;
            var normalMatrix = matrix.inverse.transpose;
            bool flip = matrix.determinant < 0f;
            bool fades = part.Fades && shape.Along != null;
            int start = bucket.Vertices.Count;
            var vertices = shape.Vertices;
            var normals = shape.Normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(vertices[i]));
                bucket.Normals.Add(normalMatrix.MultiplyVector(normals[i]).normalized);
                var paint = fades ? Color.Lerp(part.Color, part.Tip, shape.Along[i]) : part.Color;
                bucket.Colors.Add(shape.Tints != null ? FigureShape.Tinted(paint, shape.Tints[i]) : paint);
            }

            var triangles = shape.Triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                bucket.Triangles.Add(start + triangles[i]);
                bucket.Triangles.Add(start + triangles[flip ? i + 2 : i + 1]);
                bucket.Triangles.Add(start + triangles[flip ? i + 1 : i + 2]);
            }
        }

        /// <summary>The 44 triangles of a box with cut edges: per face four corners, then the edges and the corners between them.</summary>
        private static int[] _boxTriangles;

        private static readonly Vector3[] BoxFaces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>Corner <paramref name="corner"/> (0 to 3) of a face of the box with half sides <paramref name="half"/>, drawn in by <paramref name="cut"/>.</summary>
        private static Vector3 BoxCorner(int face, int corner, Vector3 half, float cut)
        {
            var n = BoxFaces[face];
            int axis = face / 2;
            int u = (axis + 1) % 3;
            int w = (axis + 2) % 3;
            var p = Vector3.Scale(n, half);
            p[u] = (half[u] - cut) * ((corner & 1) == 0 ? -1f : 1f);
            p[w] = (half[w] - cut) * ((corner & 2) == 0 ? -1f : 1f);
            return p;
        }

        private static int[] BoxTriangles()
        {
            if (_boxTriangles != null) return _boxTriangles;
            var at = new Vector3[24];
            for (int i = 0; i < 24; i++) at[i] = BoxCorner(i / 4, i % 4, Vector3.one, 0.3f);
            var list = new List<int>();
            void Tri(int a, int b, int c)
            {
                bool outward = Vector3.Dot(Vector3.Cross(at[b] - at[a], at[c] - at[a]), at[a] + at[b] + at[c]) > 0f;
                list.Add(a);
                list.Add(outward ? b : c);
                list.Add(outward ? c : b);
            }

            for (int f = 0; f < 6; f++)
            {
                Tri(f * 4, f * 4 + 1, f * 4 + 3);
                Tri(f * 4, f * 4 + 3, f * 4 + 2);
            }

            // The nearest corners of two (three) faces meet in an edge strip (a corner).
            var near = new int[3];
            for (int c = 0; c < 8; c++)
            {
                var corner = new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1);
                for (int axis = 0; axis < 3; axis++) near[axis] = BoxVertex(axis, corner);
                Tri(near[0], near[1], near[2]);
                for (int axis = 0; axis < 3; axis++)
                {
                    if (corner[axis] > 0f) continue;
                    var other = corner;
                    other[axis] = 1f;
                    int u = (axis + 1) % 3;
                    int w = (axis + 2) % 3;
                    Tri(near[u], near[w], BoxVertex(w, other));
                    Tri(near[u], BoxVertex(w, other), BoxVertex(u, other));
                }
            }

            return _boxTriangles = list.ToArray();
        }

        /// <summary>The vertex of the face across <paramref name="axis"/> that lies at <paramref name="corner"/> (signs).</summary>
        private static int BoxVertex(int axis, Vector3 corner)
        {
            int face = axis * 2 + (corner[axis] > 0f ? 0 : 1);
            return face * 4 + (corner[(axis + 1) % 3] > 0f ? 1 : 0) + (corner[(axis + 2) % 3] > 0f ? 2 : 0);
        }

        /// <summary>
        /// A box whose edges are rounded by the same few millimetres whatever
        /// its shape: the faces keep flat normals, and the strips between them
        /// run from one to the other, so an edge catches the light.
        /// </summary>
        private static void AppendBox(Bucket bucket, Matrix4x4 matrix, Vector3 size, Color color)
        {
            var half = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
            float cut = Mathf.Min(Bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 2f * BevelShare);
            matrix *= Matrix4x4.Scale(new Vector3(1f / (half.x * 2f), 1f / (half.y * 2f), 1f / (half.z * 2f)));
            var normalMatrix = matrix.inverse.transpose;
            int start = bucket.Vertices.Count;
            for (int i = 0; i < 24; i++)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(BoxCorner(i / 4, i % 4, half, cut)));
                bucket.Normals.Add(normalMatrix.MultiplyVector(BoxFaces[i / 4]).normalized);
                bucket.Colors.Add(color);
            }

            var triangles = BoxTriangles();
            for (int i = 0; i < triangles.Length; i++) bucket.Triangles.Add(start + triangles[i]);
        }

        /// <summary>A cylinder (1 wide, 2 tall before scaling) with rounded rims, finer the wider it is.</summary>
        private static void AppendCan(Bucket bucket, Matrix4x4 matrix, Vector3 size, Color color)
        {
            float rx = Mathf.Abs(size.x) * 0.5f;
            float rz = Mathf.Abs(size.z) * 0.5f;
            float hy = Mathf.Abs(size.y);
            float wide = Mathf.Max(rx, rz);
            int segments = wide > 0.17f ? 28 : wide > 0.06f ? 16 : 10;
            float cut = Mathf.Min(Bevel, Mathf.Min(rx, Mathf.Min(rz, hy)) * 2f * BevelShare);
            matrix *= Matrix4x4.Scale(new Vector3(1f / (rx * 2f), 1f / hy, 1f / (rz * 2f)));
            var normalMatrix = matrix.inverse.transpose;
            int start = bucket.Vertices.Count;

            void Put(Vector3 at, Vector3 normal)
            {
                bucket.Vertices.Add(matrix.MultiplyPoint3x4(at));
                bucket.Normals.Add(normalMatrix.MultiplyVector(normal).normalized);
                bucket.Colors.Add(color);
            }

            for (int s = 0; s < segments; s++)
            {
                float theta = 2f * Mathf.PI * s / segments;
                float x = Mathf.Cos(theta);
                float z = Mathf.Sin(theta);
                var side = new Vector3(x / rx, 0f, z / rz).normalized;
                Put(new Vector3(x * (rx - cut), hy, z * (rz - cut)), Vector3.up);
                Put(new Vector3(x * rx, hy - cut, z * rz), side);
                Put(new Vector3(x * rx, cut - hy, z * rz), side);
                Put(new Vector3(x * (rx - cut), -hy, z * (rz - cut)), Vector3.down);
            }

            int top = bucket.Vertices.Count;
            Put(new Vector3(0f, hy, 0f), Vector3.up);
            Put(new Vector3(0f, -hy, 0f), Vector3.down);
            var t = bucket.Triangles;
            for (int s = 0; s < segments; s++)
            {
                int a = start + s * 4;
                int b = start + (s + 1) % segments * 4;
                for (int ring = 0; ring < 3; ring++)
                {
                    t.Add(a + ring);
                    t.Add(b + ring);
                    t.Add(a + ring + 1);
                    t.Add(b + ring);
                    t.Add(b + ring + 1);
                    t.Add(a + ring + 1);
                }

                t.Add(top);
                t.Add(b);
                t.Add(a);
                t.Add(top + 1);
                t.Add(a + 3);
                t.Add(b + 3);
            }
        }

        private static Renderer Emit(Transform parent, Bucket bucket, Material material, List<Vector2> uv)
        {
            var mesh = new Mesh { name = parent.name + " (hero)" };
            if (bucket.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(bucket.Vertices);
            mesh.SetNormals(bucket.Normals);
            mesh.SetColors(FigurePaint.Pack(bucket.Colors));
            if (bucket.Gloss.Count == bucket.Vertices.Count) mesh.SetUVs(GlossChannel, bucket.Gloss);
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
        private static readonly List<Vector2> Gloss = new List<Vector2>();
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
        internal void Dress(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<Vector2> gloss, List<int> triangles)
        {
            Undress();
            if (Mesh == null) return;
            Mesh.GetVertices(Vertices);
            Mesh.GetNormals(Normals);
            Mesh.GetColors(Colors);
            Mesh.GetUVs(HeroKit.GlossChannel, Gloss);
            Mesh.GetIndices(Triangles, 0);
            int offset = Vertices.Count;
            Vertices.AddRange(vertices);
            Normals.AddRange(normals);
            Colors.AddRange(colors);
            Gloss.AddRange(gloss);
            for (int i = 0; i < triangles.Count; i++) Triangles.Add(offset + triangles[i]);

            var worn = new Mesh { name = Mesh.name + " geared" };
            if (Vertices.Count > 65000) worn.indexFormat = IndexFormat.UInt32;
            worn.SetVertices(Vertices);
            worn.SetNormals(Normals);
            worn.SetColors(FigurePaint.Pack(Colors));
            if (Gloss.Count == Vertices.Count) worn.SetUVs(HeroKit.GlossChannel, Gloss);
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
