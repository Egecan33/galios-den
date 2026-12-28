using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// The world-building layer over <see cref="ModelKit"/>. Solids use the toon
    /// material so <see cref="WorldBaker"/> folds them into one mesh; light is
    /// faked with additive shapes (halos, pools, shafts) that bake into one more;
    /// point lights stay few. Every destroy goes through <see cref="Discard"/>,
    /// so the same code builds scenes in edit mode for the world gallery.
    /// </summary>
    public sealed class WorldKit
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public WorldKit(ModelKit kit)
        {
            Kit = kit;
        }

        public ModelKit Kit { get; }

        public GameArt Art => Kit.Art;

        /// <summary>
        /// While true, every bakeable part (toon, additive, haze) is skipped and
        /// its call returns null. A corridor segment whose baked mesh is cached
        /// runs its builder muted, so the random sequence, and with it every live
        /// part's position, stays identical without rebuilding the stone.
        /// </summary>
        public bool Muted { get; set; }

        // ---------- Shapes from the cast's kit ----------

        public Transform Pivot(Transform parent, string name, Vector3 position, Vector3 euler = default) => Kit.Pivot(parent, name, position, euler);

        public Transform Box(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Box(parent, position, scale, color, euler, emission);

        public Transform Ball(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Ball(parent, position, scale, color, euler, emission);

        public Transform Can(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Can(parent, position, scale, color, euler, emission);

        public Transform Cone(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Cone(parent, position, scale, color, euler, emission);

        public Transform Ring(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Ring(parent, position, scale, color, euler, emission);

        public Transform Pill(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Muted ? null : Kit.Pill(parent, position, scale, color, euler, emission);

        // ---------- World shapes ----------

        /// <summary>A toon-lit part with any mesh; bakes like the kit's own shapes.</summary>
        public Transform Solid(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0)
        {
            if (Muted) return null;
            var renderer = Part(parent, "Solid", mesh, position, scale, euler, Art.toon);
            _block.Clear();
            _block.SetColor(ColorId, color);
            _block.SetFloat(EmissionId, emission);
            _block.SetFloat(RimId, GameArt.MasonryRim);
            renderer.SetPropertyBlock(_block);
            return renderer.transform;
        }

        public Transform Rock(Transform parent, int variant, Vector3 position, Vector3 scale, Color color, Vector3 euler = default) =>
            Solid(parent, WorldMeshes.Boulder(variant), position, scale, color, euler);

        public Transform Prism(Transform parent, int sides, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0) =>
            Solid(parent, WorldMeshes.Prism(sides), position, scale, color, euler, emission);

        /// <summary>A flame that ignores lighting: the low-poly double cone on the unlit, instanced material.</summary>
        public Transform Flame(Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            var renderer = Part(parent, "Flame", WorldMeshes.Flame, position, scale, euler, Art.unlit);
            _block.Clear();
            _block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(_block);
            return renderer.transform;
        }

        /// <summary>An additive shape tinted by colour (alpha is strength). Bakes into the root's glow mesh.</summary>
        public Transform Shine(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            if (Muted) return null;
            var renderer = Part(parent, "Shine", mesh, position, scale, euler, Art.glowAdditive);
            Tint(renderer, color);
            return renderer.transform;
        }

        /// <summary>An alpha-blended shape: cobwebs, smoke, shadows. Bakes into the root's haze mesh.</summary>
        public Transform Haze(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            if (Muted) return null;
            var renderer = Part(parent, "Haze", mesh, position, scale, euler, Art.glowAlpha);
            Tint(renderer, color);
            return renderer.transform;
        }

        /// <summary>A piece of sky, in its own vertex colours. Higher <paramref name="layer"/> draws over lower.</summary>
        public Transform Sky(Transform parent, Mesh mesh, Vector3 position, int layer)
        {
            var renderer = Part(parent, "Sky", mesh, position, Vector3.one, Vector3.zero, Art.Sky);
            renderer.sortingOrder = -100 + layer;
            return renderer.transform;
        }

        /// <summary>A sheet of still water. <paramref name="color"/> is the water's own; its alpha is how much it hides what lies below. Bakes into the root's water mesh.</summary>
        public Transform Water(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            if (Muted) return null;
            var renderer = Part(parent, "Water", mesh, position, scale, euler, Art.Water);
            Tint(renderer, color);
            return renderer.transform;
        }

        /// <summary>A part that lives outside the bake (it moves or pulses), so it is built even while muted.</summary>
        public Transform LiveSolid(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default, float emission = 0)
        {
            bool muted = Muted;
            Muted = false;
            var t = Solid(parent, mesh, position, scale, color, euler, emission);
            Muted = muted;
            return t;
        }

        /// <summary>An additive part kept out of the bake, so its colour can pulse on its own renderer.</summary>
        public Transform LiveShine(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            bool muted = Muted;
            Muted = false;
            var t = Shine(parent, mesh, position, scale, color, euler);
            Muted = muted;
            return t;
        }

        /// <summary>A haze part kept out of the bake, so it can sway.</summary>
        public Transform LiveHaze(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Vector3 euler = default)
        {
            bool muted = Muted;
            Muted = false;
            var t = Haze(parent, mesh, position, scale, color, euler);
            Muted = muted;
            return t;
        }

        /// <summary>A soft upright disc of light facing -z (the corridor camera): the glow around a flame or a window.</summary>
        public Transform Halo(Transform parent, Vector3 position, float size, Color color, Vector3 euler = default) =>
            Shine(parent, MeshFactory.Quad, position, Vector3.one * size, color, euler);

        /// <summary>A soft disc of light lying on the floor: where a lamp or a moonbeam lands.</summary>
        public Transform Pool(Transform parent, Vector3 position, float size, Color color) =>
            Shine(parent, MeshFactory.Quad, position + Vector3.up * 0.015f, new Vector3(size, size, 1), color, new Vector3(90, 0, 0));

        /// <summary>A soft dark disc on the floor that grounds a prop.</summary>
        public Transform Shadow(Transform parent, Vector3 position, float size, float strength = 0.5f) =>
            Haze(parent, MeshFactory.Quad, position + Vector3.up * 0.01f, new Vector3(size, size, 1), new Color(0, 0, 0, strength), new Vector3(90, 0, 0));

        /// <summary>A live lamp without shadows, for flames that move the light on the cast. Kept rare: the shader adds up at most eight (<see cref="World.WorldLamps"/>).</summary>
        public Light Lamp(Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            // The toon shader reads the lamps from World.WorldLamps; per vertex, Unity never draws a pass of its own for them.
            light.renderMode = LightRenderMode.ForceVertex;
            go.AddComponent<World.WorldLamp>();
            return light;
        }

        /// <summary>A renderer that shares a prebaked model mesh, so identical props draw instanced.</summary>
        public Transform Instance(Transform parent, Mesh model, Vector3 position, Vector3 euler, Vector3 scale)
        {
            var renderer = WorldBaker.Renderer(parent, model.name, model, Art.Masonry);
            var t = renderer.transform;
            t.localPosition = position;
            t.localEulerAngles = euler;
            t.localScale = scale;
            return t;
        }

        /// <summary>Builds a small model under a scratch root and bakes it to one shareable mesh.</summary>
        public Mesh Model(string name, System.Action<Transform> build)
        {
            var root = new GameObject(name).transform;
            bool muted = Muted;
            Muted = false;
            build(root);
            Muted = muted;
            var mesh = WorldBaker.Model(root, Art);
            if (mesh != null) mesh.name = name;
            Discard(root.gameObject);
            return mesh;
        }

        /// <summary>Sets a renderer's colour through a property block, without touching the shared material.</summary>
        public void Tint(Renderer renderer, Color color)
        {
            _block.Clear();
            _block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(_block);
        }

        /// <summary>Destroys at the end of the frame in play mode, at once in edit mode (the gallery).</summary>
        public static void Discard(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }

        private MeshRenderer Part(Transform parent, string name, Mesh mesh, Vector3 position, Vector3 scale, Vector3 euler, Material material)
        {
            var renderer = WorldBaker.Renderer(parent, name, mesh, material);
            var t = renderer.transform;
            t.localPosition = position;
            t.localEulerAngles = euler;
            t.localScale = scale;
            return renderer;
        }
    }
}
