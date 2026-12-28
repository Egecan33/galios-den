using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// Folds a built root into three draw calls (a flooded place needs three
    /// more: the water, and the image in it): toon solids into one
    /// vertex-coloured mesh (as <see cref="MeshBaker"/> does), additive glows
    /// into one, and alpha-blended haze into one. Unlike MeshBaker it returns
    /// the meshes, so a corridor segment can be cached and reused, and it is
    /// safe in edit mode, where the world gallery builds the same scenes.
    /// </summary>
    public static class WorldBaker
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");

        /// <summary>The meshes one bake produced. Any of them may be null when nothing of that kind was built.</summary>
        public sealed class Baked
        {
            public Mesh Solid;
            public Mesh Glow;
            public Mesh Haze;
            public Mesh Water;

            /// <summary>Set when the water is wide enough to hold an image of the place: its height in the root's frame.</summary>
            public float? Mirror;

            /// <summary>The vertices of the parts that were given a group, in the solid or the glow mesh: a light a scene can put out later.</summary>
            public readonly List<Span> Spans = new List<Span>();

            public void Release()
            {
                WorldKit.Discard(Solid);
                WorldKit.Discard(Glow);
                WorldKit.Discard(Haze);
                WorldKit.Discard(Water);
                Solid = Glow = Haze = Water = null;
            }
        }

        /// <summary>One grouped part's run of vertices in a baked mesh.</summary>
        public struct Span
        {
            public int Group;

            /// <summary>True in the glow mesh, false in the solid one.</summary>
            public bool Glow;
            public int Start;
            public int Count;
        }

        /// <summary>Water wider than this (metres) mirrors the place; a puddle only catches the lamps.</summary>
        private const float MirrorWidth = 4f;

        /// <summary>How much of a glow is left in its image: what the water's skin lets through at the angle a corridor is seen from.</summary>
        private const float ImageGlow = 0.6f;

        /// <summary>Editor audits only: sees each root with its parts still separate, just before they are baked.</summary>
        public static System.Action<Transform> BeforeBake { get; set; }

        /// <summary>Bakes every toon, additive and haze part under the root, removes them, and attaches the result.</summary>
        /// <param name="focus">For open country (the Hall): the box, in the root's frame, that gets baked shade. Places of room size need none.</param>
        /// <param name="groups">Parts whose vertices should be found again after the bake (<see cref="Baked.Spans"/>), each with its group's number. The meshes come out the same with or without.</param>
        /// <param name="sheet">False when one sheet of water runs through many roots (<see cref="Sheet"/>): then none of them gets its own.</param>
        public static Baked Bake(Transform root, GameArt art, Bounds? focus = null, IReadOnlyDictionary<Transform, int> groups = null, bool sheet = true)
        {
            var baked = Collect(root, art, WorldShade.Enabled ? new WorldShade() : null, focus, groups);
            Attach(root, baked, art, sheet);
            return baked;
        }

        /// <summary>Bakes the parts under the root into meshes without attaching them; the parts are removed.</summary>
        public static Baked Collect(Transform root, GameArt art, WorldShade shade = null, Bounds? focus = null, IReadOnlyDictionary<Transform, int> groups = null)
        {
            BeforeBake?.Invoke(root);
            var block = new MaterialPropertyBlock();
            var solid = new WorldMeshBuilder();
            var glow = new WorldMeshBuilder();
            var haze = new WorldMeshBuilder();
            var water = new WorldMeshBuilder();
            var doomed = new List<GameObject>();
            var toLocal = root.worldToLocalMatrix;

            var spans = new List<Span>();
            var solids = new List<Part>();
            var reach = new Bounds();
            int order = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || filter.sharedMesh == null) continue;
                var material = renderer.sharedMaterial;
                WorldMeshBuilder target;
                if (material == art.toon) target = solid;
                else if (material == art.glowAdditive) target = glow;
                else if (material == art.glowAlpha) target = haze;
                else if (renderer.name == "Water" && material == art.Water) target = water;
                else continue;

                renderer.GetPropertyBlock(block);
                var color = block.isEmpty ? Color.white : block.GetColor(ColorId);
                if (target == solid)
                {
                    // Baked toon meshes carry emission / 3 in vertex alpha.
                    color.a = Mathf.Clamp01(block.GetFloat(EmissionId) / 3f);
                }

                var matrix = FaceSeparation.Apply(filter.sharedMesh, toLocal * filter.transform.localToWorldMatrix, FaceSeparation.Reach, order++);
                doomed.Add(filter.gameObject);
                int group = groups != null && groups.TryGetValue(filter.transform, out int g) ? g : 0;
                if (target != solid || shade == null)
                {
                    int first = target.VertexCount;
                    if (target == solid) solid.AppendSurface(filter.sharedMesh, matrix, color, null, 1f, order);
                    else target.Append(filter.sharedMesh, matrix, color, true);
                    if (group > 0 && target != haze) spans.Add(new Span { Group = group, Glow = target == glow, Start = first, Count = target.VertexCount - first });
                    if (target == glow && shade != null) solids.Add(new Part { Mesh = filter.sharedMesh, Matrix = matrix, Color = color, Glow = true });
                    continue;
                }

                var box = BoundsOf(filter.sharedMesh, matrix);
                if (reach.size == Vector3.zero) reach = box;
                else reach.Encapsulate(box);
                solids.Add(new Part { Mesh = filter.sharedMesh, Matrix = matrix, Color = color, Order = order, Group = group });
            }

            if (shade != null) Paint(solids, solid, shade, reach, focus, spans);

            foreach (var go in doomed) WorldKit.Discard(go);

            var baked = new Baked
            {
                Solid = solid.VertexCount > 0 ? solid.ToMesh(root.name + " (solid)") : null,
                Haze = haze.VertexCount > 0 ? haze.ToMesh(root.name + " (haze)") : null,
                Water = water.VertexCount > 0 ? water.ToMesh(root.name + " (water)") : null,
            };
            baked.Spans.AddRange(spans);
            if (baked.Water != null && baked.Water.bounds.size.x > MirrorWidth)
            {
                baked.Mirror = baked.Water.bounds.center.y;
                // The lamps' own light in the water goes into the glow mesh, upside down: drawn with it, it costs nothing more.
                glow.AppendImage(baked.Mirror.Value, ImageGlow);
            }

            baked.Glow = glow.VertexCount > 0 ? glow.ToMesh(root.name + " (glow)") : null;
            return baked;
        }

        /// <summary>A part waiting for the whole place to be known, so its stone can be shaded by its neighbours.</summary>
        private struct Part
        {
            public Mesh Mesh;
            public Matrix4x4 Matrix;
            public Color Color;
            public int Order;
            public int Group;
            public bool Glow;
        }

        /// <summary>Appends the solids with their shade, lamplight and block tone in the vertex colours.</summary>
        private static void Paint(List<Part> parts, WorldMeshBuilder solid, WorldShade shade, Bounds reach, Bounds? focus, List<Span> spans)
        {
            shade.Frame(reach, focus);
            foreach (var part in parts)
            {
                if (part.Glow) shade.Glow(part.Mesh, part.Matrix, part.Color);
                else if (part.Color.a <= WorldSurface.Lit) shade.Block(part.Mesh, part.Matrix);
                else shade.Ember(part.Mesh, part.Matrix, part.Color);
            }

            shade.Settle();
            foreach (var part in parts)
            {
                if (part.Glow) continue;
                int first = solid.VertexCount;
                bool plain = !shade.Ready || part.Color.a > WorldSurface.Lit || (focus.HasValue && !focus.Value.Contains(part.Matrix.MultiplyPoint3x4(part.Mesh.bounds.center)));
                float tone = part.Color.a > WorldSurface.Lit ? 1f : WorldShade.Tone(part.Mesh, part.Matrix, part.Order);
                solid.AppendSurface(part.Mesh, part.Matrix, part.Color, plain ? null : shade, tone, part.Order);
                if (part.Group > 0) spans.Add(new Span { Group = part.Group, Start = first, Count = solid.VertexCount - first });
            }
        }

        private static Bounds BoundsOf(Mesh mesh, Matrix4x4 matrix)
        {
            var b = mesh.bounds;
            var e = b.extents;
            var x = matrix.GetColumn(0) * e.x;
            var y = matrix.GetColumn(1) * e.y;
            var z = matrix.GetColumn(2) * e.z;
            var half = new Vector3(
                Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(matrix.MultiplyPoint3x4(b.center), half * 2f);
        }

        /// <summary>Adds renderers for already baked meshes under a root: how a cached segment is reused.</summary>
        public static void Attach(Transform root, Baked baked, GameArt art, bool sheet = true)
        {
            if (baked.Solid != null) Renderer(root, "Baked", baked.Solid, art.Masonry);
            if (baked.Glow != null) Renderer(root, "BakedGlow", baked.Glow, art.glowAdditive);
            if (baked.Haze != null) Renderer(root, "BakedHaze", baked.Haze, art.glowAlpha);
            if (baked.Water != null && (sheet || !baked.Mirror.HasValue)) Renderer(root, "BakedWater", baked.Water, art.Water);
            if (baked.Mirror.HasValue) AttachImage(root, baked, art, baked.Mirror.Value, false);
        }

        /// <summary>
        /// One sheet of water as long as <paramref name="count"/> segments of <paramref name="length"/> metres, for a
        /// corridor whose segments all hold the same water: one draw instead of one for each. Ends at the root's z = 0.
        /// </summary>
        public static Mesh Sheet(Baked baked, int count, float length)
        {
            var sheet = new WorldMeshBuilder();
            for (int i = 1; i <= count; i++) sheet.Append(baked.Water, Matrix4x4.Translate(new Vector3(0, 0, -i * length)), Color.white, true);
            return sheet.ToMesh("Water");
        }

        /// <summary>Hangs the image of a baked place under the water at <paramref name="level"/> (in the root's frame).</summary>
        /// <param name="glow">False when the glow mesh holds its own image already.</param>
        public static void AttachImage(Transform root, Baked baked, GameArt art, float level, bool glow = true)
        {
            if (baked.Solid != null) Turn(Renderer(root, "Image", baked.Solid, art.Mirror));
            if (glow && baked.Glow != null) Turn(Renderer(root, "ImageGlow", baked.Glow, art.MirrorGlow));

            void Turn(Renderer image)
            {
                image.transform.localPosition = new Vector3(0, level * 2f, 0);
                image.transform.localScale = new Vector3(1f, -1f, 1f);
            }
        }

        /// <summary>
        /// Bakes a small model into one solid mesh and throws the parts away: a
        /// prop built once (a floating book, a chain, a banner) that many
        /// instanced renderers then share.
        /// </summary>
        public static Mesh Model(Transform root, GameArt art)
        {
            var baked = Collect(root, art);
            WorldKit.Discard(baked.Glow);
            WorldKit.Discard(baked.Haze);
            return baked.Solid;
        }

        public static MeshRenderer Renderer(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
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
    }
}
