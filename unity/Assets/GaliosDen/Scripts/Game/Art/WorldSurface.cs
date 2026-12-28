using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>What a baked part is made of. The toon shader gives each its own grain, edge and highlight.</summary>
    public enum SurfaceKind
    {
        /// <summary>No surface at all: flames, eyes, and every mesh that never went through the bake.</summary>
        None = 0,
        Stone = 1,
        Wood = 2,
        Metal = 3,
        Cloth = 4,

        /// <summary>Bone, wax and paper: pale and soft, light goes a little way in.</summary>
        Bone = 5,
    }

    /// <summary>
    /// The feel of the world's materials: which paint is which material, and
    /// the one noise tile the shader reads for grain, stains and worn edges.
    /// The tile is made in code when the game starts (nothing is downloaded) and
    /// has mip levels, so grain melts into a plain tone at a distance instead of
    /// shimmering.
    /// </summary>
    public static class WorldSurface
    {
        /// <summary>Texels along one side of the noise tile.</summary>
        public const int TileSize = 128;

        /// <summary>Emission (as baked, a third of its value) from which a part is a light and not a surface: gilding glimmers below it, flames and windows are above.</summary>
        public const float Lit = 0.12f;

        /// <summary>How far (squared) a paint may lie from a mix and still be one.</summary>
        private const float NearMix = 0.0012f;

        private static readonly int GrainId = Shader.PropertyToID("_GD_Grain");
        private static readonly Dictionary<int, SurfaceKind> Known = new Dictionary<int, SurfaceKind>();
        private static readonly List<Run> Runs = new List<Run>();

        /// <summary>Two paints and every mix of them.</summary>
        private struct Run
        {
            public Vector3 From, To;
            public SurfaceKind Kind;
        }

        private static Texture2D _tile;

        private static readonly HashSet<Mesh> Ground = new HashSet<Mesh>();

        /// <summary>Marks a mesh as grown and not cut: its facets have no worn edges, and far away it is plain colour.</summary>
        public static void Land(Mesh mesh) => Ground.Add(mesh);

        public static bool IsLand(Mesh mesh) => Ground.Contains(mesh);

        /// <summary>Forgets every declared paint: the next place starts with its own. A plum board in the library must not turn the crypt's floor to wood.</summary>
        public static void Begin()
        {
            Known.Clear();
            Runs.Clear();
            Ground.Clear();
        }

        /// <summary>Names the material of exact paints whose colour alone would not say it (grey iron beside grey stone).</summary>
        public static void Declare(SurfaceKind kind, params Color[] paints)
        {
            foreach (var paint in paints) Known[Key(paint)] = kind;
        }

        /// <summary>Names the material of two paints and of everything mixed from them (bricks laid in many tones).</summary>
        public static void DeclareMix(SurfaceKind kind, Color from, Color to)
        {
            var run = new Run { From = Rgb(from), To = Rgb(to), Kind = kind };
            foreach (var known in Runs)
            {
                if (known.From == run.From && known.To == run.To) return;
            }

            Runs.Add(run);
        }

        private static Vector3 Rgb(Color c) => new Vector3(c.r, c.g, c.b);

        /// <summary>The material of a paint: declared, or read from its colour the way an eye would guess it. <paramref name="baked"/> is its emission as the bake stores it.</summary>
        public static SurfaceKind Of(Color paint, float baked = 0f)
        {
            if (baked > Lit) return SurfaceKind.None;
            if (Known.TryGetValue(Key(paint), out var kind)) return kind;
            var p = Rgb(paint);
            // The nearest mix, if any is near: two lines of paint can pass close by each other.
            float nearest = NearMix;
            var found = SurfaceKind.None;
            foreach (var run in Runs)
            {
                var along = run.To - run.From;
                float t = Mathf.Clamp01(Vector3.Dot(p - run.From, along) / Mathf.Max(along.sqrMagnitude, 1e-5f));
                float away = (run.From + along * t - p).sqrMagnitude;
                if (away >= nearest) continue;
                nearest = away;
                found = run.Kind;
            }

            if (found != SurfaceKind.None) return found;

            Color.RGBToHSV(paint, out float h, out float s, out float v);
            h *= 360f;
            if (s < 0.32f && v > 0.66f) return SurfaceKind.Bone;
            if (h >= 28f && h <= 56f && s > 0.45f && v > 0.62f) return SurfaceKind.Metal;
            if (h >= 8f && h <= 48f && s > 0.28f) return SurfaceKind.Wood;
            if ((h >= 318f || h <= 6f) && s > 0.52f && v > 0.24f) return SurfaceKind.Cloth;
            return SurfaceKind.Stone;
        }

        /// <summary>Hands the noise tile to the shaders, making it on first use.</summary>
        public static void Bind()
        {
            if (_tile == null) _tile = Build();
            Shader.SetGlobalTexture(GrainId, _tile);
        }

        /// <summary>The noise tile, for tests and galleries.</summary>
        public static Texture2D Tile
        {
            get
            {
                Bind();
                return _tile;
            }
        }

        private static int Key(Color c)
        {
            Color32 b = c;
            return b.r << 16 | b.g << 8 | b.b;
        }

        /// <summary>R fine grain, G broad stains, B long fibres (wood, brushed iron), A cracks and chips. Every channel tiles and averages one half.</summary>
        private static Texture2D Build()
        {
            const int n = TileSize;
            var fine = new float[n * n];
            var broad = new float[n * n];
            var fibre = new float[n * n];
            var chips = new float[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    int i = x + y * n;
                    fine[i] = Tiled(u, v, 32, 32, 11) * 0.55f + Tiled(u, v, 64, 64, 12) * 0.45f;
                    broad[i] = Tiled(u, v, 3, 3, 21) * 0.55f + Tiled(u, v, 7, 7, 22) * 0.3f + Tiled(u, v, 15, 15, 23) * 0.15f;
                    fibre[i] = Tiled(u, v, 3, 40, 31) * 0.6f + Tiled(u, v, 6, 64, 32) * 0.4f;
                    float a = Tiled(u, v, 6, 6, 41) - 0.5f, b = Tiled(u, v, 13, 13, 42) - 0.5f;
                    chips[i] = 1f - Mathf.Clamp01(Mathf.Abs(a * 0.7f + b * 0.3f) * 9f);
                }
            }

            Even(fine);
            Even(broad);
            Even(fibre);
            var pixels = new Color32[n * n];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(Byte(fine[i]), Byte(broad[i]), Byte(fibre[i]), Byte(chips[i]));
            }

            var tile = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            {
                name = "Grain",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tile.SetPixels32(pixels);
            tile.Apply(true, true);
            return tile;
        }

        private static byte Byte(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

        /// <summary>Stretches a field to fill 0..1 around one half, so grain neither brightens nor dims a surface.</summary>
        private static void Even(float[] field)
        {
            float sum = 0f;
            foreach (float f in field) sum += f;
            float mean = sum / field.Length;
            float reach = 0f;
            foreach (float f in field) reach = Mathf.Max(reach, Mathf.Abs(f - mean));
            for (int i = 0; i < field.Length; i++) field[i] = 0.5f + (field[i] - mean) / (reach * 2f);
        }

        /// <summary>Smooth value noise that repeats at the tile's edge.</summary>
        private static float Tiled(float u, float v, int cellsX, int cellsY, int seed)
        {
            float x = u * cellsX, y = v * cellsY;
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x1 = (x0 + 1) % cellsX, y1 = (y0 + 1) % cellsY;
            return Mathf.Lerp(
                Mathf.Lerp(WorldNoise.Hash(x0, y0, seed), WorldNoise.Hash(x1, y0, seed), fx),
                Mathf.Lerp(WorldNoise.Hash(x0, y1, seed), WorldNoise.Hash(x1, y1, seed), fx), fy);
        }
    }

    /// <summary>Seeded noise for shapes and surfaces: the same numbers on every machine, so the same place looks the same.</summary>
    public static class WorldNoise
    {
        /// <summary>0..1 from three whole numbers.</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Smooth value noise, 0..1.</summary>
        public static float Value(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(
                Mathf.Lerp(Hash(x0, y0, seed), Hash(x0 + 1, y0, seed), fx),
                Mathf.Lerp(Hash(x0, y0 + 1, seed), Hash(x0 + 1, y0 + 1, seed), fx), fy);
        }

        /// <summary>Layered noise, 0..1: each octave half as tall and twice as fine.</summary>
        public static float Layers(float x, float y, int seed, int octaves)
        {
            float sum = 0f, weight = 0f, size = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x, y, seed + i * 17) * size;
                weight += size;
                size *= 0.5f;
                x *= 2.03f;
                y *= 2.03f;
            }

            return sum / weight;
        }

        /// <summary>Layered noise folded into sharp crests, 0..1: mountain ridges.</summary>
        public static float Ridges(float x, float y, int seed, int octaves)
        {
            float sum = 0f, weight = 0f, size = 1f, carry = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Value(x, y, seed + i * 31) * 2f - 1f);
                n *= n * carry;
                carry = Mathf.Clamp01(n * 1.6f);
                sum += n * size;
                weight += size;
                size *= 0.5f;
                x *= 2.1f;
                y *= 2.1f;
            }

            return sum / weight;
        }
    }
}
