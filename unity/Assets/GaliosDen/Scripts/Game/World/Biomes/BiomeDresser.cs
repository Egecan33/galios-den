using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// One corridor segment while it is being furnished. Static parts go under
    /// <see cref="Static"/> and are baked (or skipped when the segment's
    /// variant is already cached); lights and moving parts go under
    /// <see cref="Live"/>. Both share the segment's frame: x across the
    /// corridor, y up, z from 0 to <see cref="DungeonView.SegmentLength"/>.
    /// </summary>
    internal sealed class Segment
    {
        public int Index;
        public int Variant;
        public Transform Static;
        public Transform Live;
        public System.Random Random;
        public BiomeTheme Theme;
        public WorldMotion Motion;

        public float Next() => (float)Random.NextDouble();

        public float Range(float min, float max) => min + (max - min) * (float)Random.NextDouble();

        public int Pick(int count) => Random.Next(count);

        public bool Chance(float probability) => Random.NextDouble() < probability;

        /// <summary>-1 or +1: which wall.</summary>
        public int Side() => Random.Next(2) == 0 ? -1 : 1;

        /// <summary>A phase for motion that differs per segment and per call, so nothing moves in lockstep.</summary>
        public float Phase() => Index * 1.618f + (float)Random.NextDouble() * 6.283f;

        /// <summary>Meshes generated for this segment's static parts; released once baked.</summary>
        public readonly System.Collections.Generic.List<Mesh> Scratch = new System.Collections.Generic.List<Mesh>();

        public Mesh Temporary(Mesh mesh)
        {
            Scratch.Add(mesh);
            return mesh;
        }
    }

    /// <summary>
    /// Furnishes corridor segments for one biome. Subclasses decide what the
    /// place is; this base holds the shared carpentry (floors, walls, arches,
    /// candles, flames) and keeps the fight lane, |x| &lt; 1.3, clear of
    /// anything tall.
    /// </summary>
    internal abstract class BiomeDresser
    {
        protected const float HalfWidth = DungeonView.HalfWidth;
        protected const float Length = DungeonView.SegmentLength;
        protected const float WallFace = HalfWidth;
        protected const float LaneHalfWidth = 1.3f;

        protected static readonly Color Wax = Palette.Hex(0xEDE3C8);
        protected static readonly Color WaxShade = Palette.Hex(0xD8C9A4);
        protected static readonly Color Bone = Palette.Hex(0xE3D8BE);
        protected static readonly Color BoneShade = Palette.Hex(0xB9AA88);
        protected static readonly Color Iron = Palette.Hex(0x3E3B47);

        protected BiomeDresser(WorldKit kit)
        {
            Kit = kit;
        }

        public abstract BiomeId Biome { get; }

        protected WorldKit Kit { get; }

        /// <summary>The theme the shared models were made for.</summary>
        protected BiomeTheme Theme { get; private set; }

        /// <summary>Builds the biome's shared models (books, chains, banners) for a theme.</summary>
        public void Prepare(BiomeTheme theme)
        {
            Release();
            Theme = theme;
            BuildModels(theme);
        }

        /// <summary>Destroys the shared models.</summary>
        public virtual void Release()
        {
        }

        protected virtual void BuildModels(BiomeTheme theme)
        {
        }

        /// <summary>Furnishes one segment.</summary>
        public abstract void Dress(Segment s);

        /// <summary>The corridor-wide motes: colour, how many per second, size.</summary>
        public virtual void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.45f);
            rate = 10f;
            size = 0.06f;
        }

        /// <summary>A second corridor-wide system (embers, glyph sparks), or rate 0 for none.</summary>
        public virtual void Accent(BiomeTheme theme, out Color color, out float rate, out bool rising)
        {
            color = theme.Accent;
            rate = 0f;
            rising = false;
        }

        // ---------- Floors ----------

        /// <summary>The dark bed the floor stones sit in; it shows in the gaps as grout.</summary>
        protected void Bed(Segment s, Color color)
        {
            Kit.Box(s.Static, new Vector3(0, -0.25f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.2f, 0.4f, Length), color);
        }

        /// <summary>
        /// Rows of irregular flagstones across the corridor, each a little
        /// raised, tilted and tinted on its own.
        /// </summary>
        protected void Flagstones(Segment s, int rows, int minPerRow, int maxPerRow, Color dark, Color light, float tilt, float gap = 0.07f,
            System.Collections.Generic.List<Vector3> seams = null)
        {
            float rowLength = Length / rows;
            for (int r = 0; r < rows; r++)
            {
                if (seams != null)
                {
                    seams.Add(new Vector3(-HalfWidth, 0, r * rowLength));
                    seams.Add(new Vector3(HalfWidth, 0, r * rowLength));
                }

                int count = minPerRow + s.Pick(maxPerRow - minPerRow + 1);
                float x = -HalfWidth;
                float remaining = HalfWidth * 2f;
                for (int i = 0; i < count; i++)
                {
                    float width = i == count - 1 ? remaining : remaining / (count - i) * s.Range(0.7f, 1.3f);
                    float h = s.Range(0.16f, 0.22f);
                    var tone = Color.Lerp(dark, light, s.Range(0f, 0.75f));
                    var euler = new Vector3(s.Range(-tilt, tilt), 0, s.Range(-tilt, tilt));
                    Kit.Box(s.Static, new Vector3(x + width * 0.5f, -h * 0.5f + s.Range(-0.012f, 0.012f), r * rowLength + rowLength * 0.5f),
                        new Vector3(width - gap, h, rowLength - gap), tone, euler);
                    x += width;
                    remaining -= width;
                    if (seams != null && i < count - 1)
                    {
                        seams.Add(new Vector3(x, 0, r * rowLength));
                        seams.Add(new Vector3(x, 0, (r + 1) * rowLength));
                    }
                }
            }
        }

        /// <summary>A checkerboard of square tiles: polished marble or glazed library tile.</summary>
        protected void Tiles(Segment s, float size, Color a, Color b, float gap)
        {
            int across = Mathf.RoundToInt(HalfWidth * 2f / size);
            int along = Mathf.RoundToInt(Length / size);
            for (int ix = 0; ix < across; ix++)
            {
                for (int iz = 0; iz < along; iz++)
                {
                    bool odd = ((ix + iz + s.Index * along) & 1) == 1;
                    var tone = Color.Lerp(odd ? a : b, Color.white, s.Range(0f, 0.04f));
                    Kit.Box(s.Static, new Vector3(-HalfWidth + (ix + 0.5f) * size, -0.08f, (iz + 0.5f) * size),
                        new Vector3(size - gap, 0.16f, size - gap), tone);
                }
            }
        }

        /// <summary>A runner down the fight lane with a border: carpets and rugs.</summary>
        protected void Runner(Segment s, float halfWidth, Color cloth, Color border, float borderWidth)
        {
            Kit.Box(s.Static, new Vector3(0, 0.012f, Length * 0.5f), new Vector3(halfWidth * 2f, 0.03f, Length + 0.01f), cloth);
            for (int side = -1; side <= 1; side += 2)
            {
                Kit.Box(s.Static, new Vector3(side * (halfWidth - borderWidth * 0.5f), 0.02f, Length * 0.5f),
                    new Vector3(borderWidth, 0.03f, Length + 0.01f), border);
            }
        }

        /// <summary>Dark soft strips where floor meets wall: cheap contact shadow that seats the walls.</summary>
        protected void WallShadows(Segment s, float strength = 0.45f, float reach = 1.4f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Kit.Haze(s.Static, MeshFactory.Quad, new Vector3(side * (WallFace - reach * 0.25f), 0.02f, Length * 0.5f),
                    new Vector3(reach, Length * 1.6f, 1f), new Color(0, 0, 0, strength), new Vector3(90, 0, 0));
            }
        }

        /// <summary>Turns a list of seam pairs into one soft glow mesh lying just above the floor.</summary>
        protected Mesh SeamGlow(Segment s, System.Collections.Generic.List<Vector3> seams, float width, Color color)
        {
            if (Kit.Muted) return null;
            var b = new WorldMeshBuilder();
            for (int i = 0; i + 1 < seams.Count; i += 2)
            {
                b.SoftStroke(seams[i] + Vector3.up * 0.03f, seams[i + 1] + Vector3.up * 0.03f, width, color, Vector3.up);
            }

            return s.Temporary(b.ToMesh("Seams"));
        }

        // ---------- Walls ----------

        /// <summary>The solid mass behind a wall, so nothing shows through between bricks.</summary>
        protected void WallMass(Segment s, float height, Color color)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Kit.Box(s.Static, new Vector3(side * (WallFace + 0.6f), height * 0.5f, Length * 0.5f), new Vector3(1.0f, height, Length + 0.02f), color);
            }
        }

        /// <summary>
        /// Staggered ashlar on both walls. A row whose index is in the gap mask
        /// leaves a hole between gapStart and gapEnd (z) for a niche or shelf.
        /// </summary>
        protected void Bricks(Segment s, int rowCount, float rowHeight, Color dark, Color light, int gapRowMask = 0, float gapStart = 0, float gapEnd = 0)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < rowCount; row++)
                {
                    float offset = (row & 1) == 0 ? 0f : 0.66f;
                    float z = -offset;
                    while (z < Length)
                    {
                        float length = s.Range(1.1f, 1.5f);
                        float z0 = Mathf.Max(0f, z);
                        float z1 = Mathf.Min(Length, z + length);
                        z += length;
                        if (z1 - z0 < 0.2f) continue;
                        bool gapRow = (gapRowMask & (1 << row)) != 0;
                        if (gapRow && z1 > gapStart && z0 < gapEnd)
                        {
                            // Trim the brick to stop at the hole.
                            if (z0 < gapStart) z1 = gapStart;
                            else if (z1 > gapEnd) z0 = gapEnd;
                            else continue;
                            if (z1 - z0 < 0.15f) continue;
                        }

                        var tone = Color.Lerp(dark, light, s.Range(0f, 0.8f));
                        float depth = s.Range(0.3f, 0.42f);
                        Kit.Box(s.Static, new Vector3(side * (WallFace + depth * 0.5f), rowHeight * (row + 0.5f), (z0 + z1) * 0.5f),
                            new Vector3(depth, rowHeight - 0.06f, z1 - z0 - 0.06f), tone);
                    }
                }
            }
        }

        // ---------- Structure ----------

        /// <summary>A square pillar with a plinth and a capital, standing at a segment boundary.</summary>
        protected void SquarePillar(Segment s, float x, float z, float width, float height, Color body, Color trim)
        {
            Kit.Box(s.Static, new Vector3(x, height * 0.5f, z), new Vector3(width, height, width), body);
            Kit.Box(s.Static, new Vector3(x, 0.18f, z), new Vector3(width + 0.22f, 0.36f, width + 0.22f), trim);
            Kit.Box(s.Static, new Vector3(x, height - 0.15f, z), new Vector3(width + 0.24f, 0.3f, width + 0.24f), trim);
        }

        /// <summary>
        /// A stone arch across the corridor built from voussoirs along a half
        /// ellipse: springs at (±span, spring) and peaks at apex.
        /// </summary>
        protected void Arch(Segment s, float z, float span, float spring, float apex, float thickness, float depth, int stones, Color color, Color keystone)
        {
            float rise = apex - spring;
            for (int i = 0; i < stones; i++)
            {
                float a0 = Mathf.PI * i / stones;
                float a1 = Mathf.PI * (i + 1) / stones;
                var p0 = new Vector3(-Mathf.Cos(a0) * span, spring + Mathf.Sin(a0) * rise, z);
                var p1 = new Vector3(-Mathf.Cos(a1) * span, spring + Mathf.Sin(a1) * rise, z);
                var mid = (p0 + p1) * 0.5f;
                var along = p1 - p0;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                var outward = new Vector3(-along.y, along.x, 0).normalized;
                bool key = i == stones / 2 && stones % 2 == 1;
                var tone = key ? keystone : Color.Lerp(color, Color.black, s.Range(0f, 0.12f));
                Kit.Box(s.Static, mid + outward * (thickness * 0.5f), new Vector3(along.magnitude + 0.04f, thickness * (key ? 1.25f : 1f), depth * (key ? 1.15f : 1f)),
                    tone, new Vector3(0, 0, angle));
            }
        }

        /// <summary>A barrel vault between two arches: slabs following the same half ellipse, set back above it.</summary>
        protected void Vault(Segment s, float span, float spring, float apex, float lift, int slabs, Color color)
        {
            float rise = apex - spring;
            for (int i = 0; i < slabs; i++)
            {
                float a0 = Mathf.PI * i / slabs;
                float a1 = Mathf.PI * (i + 1) / slabs;
                var p0 = new Vector3(-Mathf.Cos(a0) * (span + lift), spring + Mathf.Sin(a0) * (rise + lift), Length * 0.5f);
                var p1 = new Vector3(-Mathf.Cos(a1) * (span + lift), spring + Mathf.Sin(a1) * (rise + lift), Length * 0.5f);
                var along = p1 - p0;
                var outward = new Vector3(-along.y, along.x, 0).normalized;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                var tone = Color.Lerp(color, Color.black, s.Range(0f, 0.15f));
                Kit.Box(s.Static, (p0 + p1) * 0.5f + outward * 0.2f, new Vector3(along.magnitude + 0.05f, 0.4f, Length + 0.02f), tone, new Vector3(0, 0, angle));
            }
        }

        // ---------- Fire ----------

        /// <summary>
        /// A live flame: an outer and a core double cone on the unlit material,
        /// stretching on noise. A paired light rides the same noise.
        /// </summary>
        protected Transform Flame(Segment s, Transform parent, Vector3 position, float size, Color outer, Color core, Light light = null, float amount = 0.28f)
        {
            var pivot = Kit.Pivot(parent, "Flame", position);
            Kit.Flame(pivot, Vector3.zero, new Vector3(0.45f, 1f, 0.45f) * size, outer);
            Kit.Flame(pivot, new Vector3(0, 0.02f * size, 0), new Vector3(0.24f, 0.55f, 0.24f) * size, core);
            s.Motion.Fire(pivot, light, amount, s.Phase() * 10f);
            return pivot;
        }

        /// <summary>
        /// A cluster of candles of mixed heights with wax drips, live flames, a
        /// baked halo and a warm pool on the ground. Returns the tallest wick.
        /// </summary>
        protected Vector3 Candles(Segment s, Vector3 at, int count, float spread, bool pool = true, float scale = 1f)
        {
            var t = s.Theme;
            var tallest = at;
            for (int i = 0; i < count; i++)
            {
                float angle = s.Range(0f, Mathf.PI * 2f);
                float distance = i == 0 ? 0f : s.Range(0.35f, 1f) * spread;
                var p = at + new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
                float h = (i == 0 ? s.Range(0.38f, 0.5f) : s.Range(0.12f, 0.36f)) * scale;
                float r = s.Range(0.05f, 0.075f) * scale;
                Kit.Can(s.Static, p + Vector3.up * (h * 0.5f), new Vector3(r * 2f, h * 0.5f, r * 2f), Color.Lerp(Wax, WaxShade, s.Next()));
                Kit.Ball(s.Static, p + new Vector3(r * 0.7f, h * 0.78f, -r * 0.4f), new Vector3(r * 0.7f, r * 1.4f, r * 0.7f), Wax);
                var wick = p + Vector3.up * (h + 0.01f);
                if (wick.y > tallest.y) tallest = wick;
                Flame(s, s.Live, wick, 0.2f * scale, t.Fire, t.FireCore);
            }

            Kit.Halo(s.Static, tallest + new Vector3(0, 0.05f, -0.2f), 1.3f * scale, t.Fire.WithAlpha(0.32f));
            if (pool) Kit.Pool(s.Static, at, 2.4f * scale, t.Fire.WithAlpha(0.2f));
            return tallest;
        }

        /// <summary>A skull: a cranium, a jaw and two dark sockets, facing -z unless turned.</summary>
        protected void Skull(Transform parent, Vector3 at, float size, float yaw, Color bone, Color socket)
        {
            var p = Kit.Pivot(parent, "Skull", at, new Vector3(0, yaw, 0));
            Kit.Ball(p, new Vector3(0, size * 0.55f, 0), new Vector3(size, size * 0.92f, size * 1.05f), bone);
            Kit.Box(p, new Vector3(0, size * 0.16f, -size * 0.2f), new Vector3(size * 0.62f, size * 0.3f, size * 0.55f), bone);
            Kit.Ball(p, new Vector3(-size * 0.2f, size * 0.52f, -size * 0.4f), Vector3.one * size * 0.27f, socket);
            Kit.Ball(p, new Vector3(size * 0.2f, size * 0.52f, -size * 0.4f), Vector3.one * size * 0.27f, socket);
        }

        /// <summary>A few long bones and a skull lying in a heap.</summary>
        protected void BonePile(Segment s, Vector3 at, float size)
        {
            var p = Kit.Pivot(s.Static, "Bones", at, new Vector3(0, s.Range(0f, 360f), 0));
            int bones = 3 + s.Pick(3);
            for (int i = 0; i < bones; i++)
            {
                var c = Color.Lerp(Bone, BoneShade, s.Next());
                Kit.Pill(p, new Vector3(s.Range(-0.25f, 0.25f) * size, 0.05f * size + i * 0.03f * size, s.Range(-0.25f, 0.25f) * size),
                    new Vector3(0.08f, 0.26f, 0.08f) * size, c, new Vector3(s.Range(-15f, 15f), s.Range(0f, 180f), 90));
            }

            Skull(p, new Vector3(0.12f * size, 0.02f, -0.1f * size), 0.3f * size, s.Range(-40f, 40f), Bone, Palette.Night);
        }
    }
}
