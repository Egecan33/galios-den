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
    /// candles, flames, lanterns, the far gate) and keeps the fight lane,
    /// |x| &lt; 1.3, clear of anything standing, and the air above it clear
    /// of anything hanging lower than <see cref="HeadRoom"/>.
    /// </summary>
    internal abstract partial class BiomeDresser
    {
        protected const float HalfWidth = DungeonView.HalfWidth;
        protected const float Length = DungeonView.SegmentLength;
        protected const float WallFace = HalfWidth;
        protected const float LaneHalfWidth = DungeonView.LaneHalfWidth;
        protected const float HeadRoom = DungeonView.HeadRoom;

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

        /// <summary>
        /// Says what this floor's paints are made of, before anything of it is baked. Every mix of the
        /// masonry's tones is stone; a biome adds its wood, its iron and its gold.
        /// </summary>
        public virtual void Paints(BiomeTheme theme)
        {
            WorldSurface.Begin();
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.Ground, theme.GroundLight);
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.StoneDark, theme.Stone);
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.Stone, theme.StoneLight);
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.StoneDark, theme.StoneLight);
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.Ground, theme.StoneLight);
            WorldSurface.DeclareMix(SurfaceKind.Stone, theme.Grout, theme.Stone);
            WorldSurface.Declare(SurfaceKind.Metal, Iron);
        }

        /// <summary>Builds the biome's shared models (books, chains, banners) for a theme.</summary>
        public void Prepare(BiomeTheme theme)
        {
            Release();
            Theme = theme;
            Paints(theme);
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

        /// <summary>
        /// The far end that closes the view, built once per biome: static parts
        /// under <paramref name="still"/> (baked), moving ones under
        /// <paramref name="live"/>. Its frame is the corridor's, with z = 0 at
        /// the gate's face; the dungeon keeps it <see cref="DungeonView.VistaAhead"/>
        /// past the hero. Builds nothing by default: an open, fogged vista.
        /// </summary>
        public virtual void Vista(Transform still, Transform live, WorldMotion motion, BiomeTheme theme)
        {
        }

        /// <summary>
        /// The vista's doorway, for the dungeon to light when the floor is
        /// cleared: the bottom centre of the opening in the vista's frame, and
        /// its width and height. The default is the carved gate's door.
        /// </summary>
        public virtual void VistaDoor(out Vector3 at, out Vector2 size)
        {
            at = new Vector3(0, 0.3f, -1.045f);
            size = new Vector2(1.2f, 1.36f);
        }

        // ---------- Floors ----------

        /// <summary>The dark bed the floor stones sit in; it shows in the gaps as grout.</summary>
        protected void Bed(Segment s, Color color)
        {
            Kit.Box(s.Static, new Vector3(0, -0.25f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.2f, 0.4f, Length), color);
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

        /// <summary>A runner down the fight lane with a border: carpets and rugs. It lies lower than the fighters' shadows (0.02), which fall on it.</summary>
        protected void Runner(Segment s, float halfWidth, Color cloth, Color border, float borderWidth)
        {
            Kit.Box(s.Static, new Vector3(0, -0.003f, Length * 0.5f), new Vector3(halfWidth * 2f, 0.03f, Length + 0.01f), cloth);
            for (int side = -1; side <= 1; side += 2)
            {
                Kit.Box(s.Static, new Vector3(side * (halfWidth - borderWidth * 0.5f), 0f, Length * 0.5f),
                    new Vector3(borderWidth, 0.03f, Length + 0.01f), border);
            }
        }

        /// <summary>Dark strips where floor meets wall, fading towards the lane and up the stone: they seat the walls, and run on unbroken from segment to segment.</summary>
        protected void WallShadows(Segment s, float strength = 0.45f, float reach = 1.4f)
        {
            if (Kit.Muted) return;
            var b = new WorldMeshBuilder();
            Color deep = ShadowTone.WithAlpha(strength), half = ShadowTone.WithAlpha(strength * 0.42f), clear = ShadowTone.WithAlpha(0f);
            var along = new Vector3(0, 0, Length);
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = new Vector3(side * (WallFace - 0.012f), ShadowLift, 0);
                var near = new Vector3(side * (WallFace - reach * 0.34f), ShadowLift, 0);
                var far = new Vector3(side * (WallFace - reach), ShadowLift, 0);
                b.Quad(foot, foot + along, near + along, near, deep, deep, half, half);
                b.Quad(near, near + along, far + along, far, half, half, clear, clear);
                var up = new Vector3(0, reach * 0.8f, 0);
                b.Quad(foot, foot + along, foot + along + up, foot + up, deep, deep, clear, clear);
            }

            Kit.Haze(s.Static, s.Temporary(b.ToMesh("Wall Shadows")), Vector3.zero, Vector3.one, Color.white);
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

        /// <summary>A square pillar at a segment boundary: a stepped foot, a shaft, and a chunky capital on a sloped corbel.</summary>
        protected void SquarePillar(Segment s, float x, float z, float width, float height, Color body, Color trim)
        {
            var worn = Color.Lerp(trim, Color.white, 0.1f);
            var bodyWorn = Color.Lerp(body, trim, 0.7f);
            Kit.Box(s.Static, new Vector3(x, height * 0.5f, z), new Vector3(width, height, width), body);
            Block(s, s.Static, new Vector3(x, 0.17f, z), new Vector3(width + 0.34f, 0.34f, width + 0.34f), 0.05f, 0.05f, Color.Lerp(body, trim, 0.45f), worn);
            Block(s, s.Static, new Vector3(x, 0.45f, z), new Vector3(width + 0.16f, 0.22f, width + 0.16f), 0.07f, 0.1f, Color.Lerp(body, trim, 0.25f), bodyWorn);
            Block(s, s.Static, new Vector3(x, height - 0.17f, z), new Vector3(width + 0.3f, 0.34f, width + 0.3f), 0.04f, 0.04f, Color.Lerp(body, trim, 0.8f), worn);
            Block(s, s.Static, new Vector3(x, height - 0.44f, z), new Vector3(width + 0.22f, 0.2f, width + 0.22f), 0.1f, 0.18f, Color.Lerp(body, trim, 0.4f), Color.Lerp(body, trim, 0.2f), hanging: true);
            FootShadow(s, s.Static, new Vector3(x, 0, z), width + 0.34f, width + 0.34f, 0.5f, 0.42f);
        }

        /// <summary>
        /// A stone arch across the corridor built from cut voussoirs along a half
        /// ellipse: springs at (±span, spring) and peaks at apex. Each stone has
        /// a worn rim on the face the camera sees, with a dark joint to the next.
        /// </summary>
        protected void Arch(Segment s, float z, float span, float spring, float apex, float thickness, float depth, int stones, Color color, Color keystone)
        {
            var b = Kit.Muted ? null : new WorldMeshBuilder();
            float rise = apex - spring;
            for (int i = 0; i < stones; i++)
            {
                float a0 = Mathf.PI * i / stones;
                float a1 = Mathf.PI * (i + 1) / stones;
                bool key = i == stones / 2 && stones % 2 == 1;
                var tone = Color.Lerp(color, Color.black, s.Range(0f, 0.12f));
                if (b == null) continue;
                Voussoir(b, z, span, spring, rise, a0, a1, thickness * (key ? 1.22f : 1f), depth * (key ? 1.15f : 1f), key ? keystone : tone);
            }

            if (b != null) Kit.Solid(s.Static, s.Temporary(b.ToMesh("Arch")), Vector3.zero, Vector3.one, Color.white);
        }

        private static void Voussoir(WorldMeshBuilder b, float z, float span, float spring, float rise, float a0, float a1, float thickness, float depth, Color tone)
        {
            const float gap = 0.012f, rim = 0.055f;
            Vector3 On(float a, float lift)
            {
                var p = new Vector3(-Mathf.Cos(a) * span, spring + Mathf.Sin(a) * rise, z);
                var n = new Vector3(-Mathf.Cos(a) * rise, Mathf.Sin(a) * span, 0).normalized;
                return p + n * lift;
            }

            a0 += gap; a1 -= gap;
            // Inner and outer corners of the face, then the same drawn in by the rim.
            Vector3 i0 = On(a0, 0f), i1 = On(a1, 0f), o0 = On(a0, thickness), o1 = On(a1, thickness);
            var heart = (i0 + i1 + o0 + o1) * 0.25f;
            Vector3 In(Vector3 p) => p + (heart - p).normalized * (rim * 1.4f);
            var front = new Vector3(0, 0, -depth * 0.5f);
            var lip = front + new Vector3(0, 0, rim * 0.8f);
            var back = new Vector3(0, 0, depth * 0.5f);
            var inside = heart;
            var worn = Color.Lerp(tone, Color.white, 0.13f);
            var under = Color.Lerp(tone, Color.black, 0.06f);
            var deep = Color.Lerp(tone, Color.black, 0.34f);
            Face(b, inside, In(i0) + front, In(o0) + front, In(o1) + front, In(i1) + front, tone, under, under, tone);
            Face(b, inside, i0 + lip, In(i0) + front, In(i1) + front, i1 + lip, worn, worn, worn, worn);
            Face(b, inside, o0 + lip, In(o0) + front, In(o1) + front, o1 + lip, under, under, under, under);
            Face(b, inside, i0 + lip, In(i0) + front, In(o0) + front, o0 + lip, worn, worn, under, under);
            Face(b, inside, i1 + lip, In(i1) + front, In(o1) + front, o1 + lip, under, under, deep, deep);
            Face(b, inside, i0 + lip, i0 + back, i1 + back, i1 + lip, tone, deep, deep, tone);
            Face(b, inside, i0 + lip, i0 + back, o0 + back, o0 + lip, under, deep, deep, under);
            Face(b, inside, i1 + lip, i1 + back, o1 + back, o1 + lip, under, deep, deep, under);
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
                // Neighbouring slabs overlap at their joint, so every other one runs a hair longer: their ends share no plane.
                float run = Length + 0.02f + (i & 1) * 0.005f;
                Kit.Box(s.Static, (p0 + p1) * 0.5f + outward * 0.2f, new Vector3(along.magnitude + 0.05f, 0.4f, run), tone, new Vector3(0, 0, angle));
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
        /// baked halo and a warm pool on what they stand on. Returns the tallest wick.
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

            var warm = Warm(t.Fire);
            // Behind the flames, so they keep their own amber and pale core.
            Kit.Halo(s.Static, tallest + new Vector3(0, 0.05f, 0.12f), 0.85f * scale, warm.WithAlpha(0.5f));
            Kit.Halo(s.Static, tallest + new Vector3(0, 0f, 0.16f), 2.0f * scale, warm.WithAlpha(0.14f));
            if (pool) FloorPool(s.Static, at, 1.15f * scale, 1.15f * scale, t.Fire, 0.36f);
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
            Kit.Shadow(p, new Vector3(0, 0.012f, 0), 1.0f * size, 0.5f);
        }

        /// <summary>A small skull resting on two crossed bones, the way the den leaves its warnings.</summary>
        protected void SkullAndBones(Segment s, Vector3 at, float size, float yaw)
        {
            var p = Kit.Pivot(s.Static, "SkullBones", at, new Vector3(0, yaw, 0));
            for (int i = -1; i <= 1; i += 2)
            {
                var bone = Color.Lerp(Bone, BoneShade, s.Range(0.1f, 0.4f));
                Kit.Pill(p, new Vector3(0, 0.045f * size, 0.06f * size), new Vector3(0.07f, 0.3f, 0.07f) * size, bone, new Vector3(0, i * 38f, 90));
                for (int end = -1; end <= 1; end += 2)
                {
                    var dir = Quaternion.Euler(0, i * 38f, 0) * Vector3.right;
                    Kit.Ball(p, new Vector3(0, 0.045f * size, 0.06f * size) + dir * (end * 0.29f * size), Vector3.one * 0.1f * size, bone);
                }
            }

            Skull(p, new Vector3(0, 0.04f * size, -0.04f * size), 0.32f * size, 0f, Bone, Palette.Night);
            Kit.Shadow(p, new Vector3(0, 0.012f, 0), 1.0f * size, 0.34f);
            Kit.Shadow(p, new Vector3(0, 0.014f, 0), 0.56f * size, 0.42f);
        }

        // ---------- Concept-art carpentry ----------

        /// <summary>
        /// Big cut slabs in running bond, no two alike: uneven widths and rows,
        /// each with a worn, paler rim sloping into a dark joint, its own tone,
        /// and now and then a crack. The calm, readable floor of the concept
        /// views. The whole floor is one part, its tops just under y = 0.
        /// </summary>
        protected void Slabs(Segment s, int rows, float slab, Color dark, Color light, float gap, float tilt, System.Collections.Generic.List<Vector3> seams = null)
        {
            var b = Kit.Muted ? null : new WorldMeshBuilder();
            float rowLength = Length / rows;
            float z0 = 0f;
            for (int r = 0; r < rows; r++)
            {
                float z1 = r == rows - 1 ? Length : (r + 1) * rowLength + s.Range(-0.16f, 0.16f) * rowLength;
                bool offset = ((r + s.Index * rows) & 1) == 1;
                float x = -HalfWidth;
                bool first = true;
                while (x < HalfWidth - 0.01f)
                {
                    float width = slab * s.Range(0.78f, 1.22f) * (first && offset ? 0.55f : 1f);
                    float x1 = x + width;
                    if (HalfWidth - x1 < slab * 0.45f) x1 = HalfWidth;
                    Slab(s, b, x, x1, z0, z1, gap, tilt, dark, light);
                    if (seams != null && !first)
                    {
                        seams.Add(new Vector3(x, 0, z0));
                        seams.Add(new Vector3(x, 0, z1));
                    }

                    first = false;
                    x = x1;
                }

                if (seams != null)
                {
                    seams.Add(new Vector3(-HalfWidth, 0, z0));
                    seams.Add(new Vector3(HalfWidth, 0, z0));
                }

                z0 = z1;
            }

            if (b != null) Kit.Solid(s.Static, s.Temporary(b.ToMesh("Floor Slabs")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>One slab. Every roll of the dice happens whether or not there is a mesh to build, so a cached floor keeps its place in the sequence.</summary>
        protected static void Slab(Segment s, WorldMeshBuilder b, float x0, float x1, float z0, float z1, float gap, float tilt, Color dark, Color light)
        {
            var tone = Color.Lerp(dark, light, s.Range(0.05f, 0.95f));
            float lean = Mathf.Tan(tilt * Mathf.Deg2Rad) * 0.55f;
            float leanX = s.Range(-lean, lean), leanZ = s.Range(-lean, lean);
            float sink = s.Range(0.004f, 0.018f);
            float crack = s.Next(), crackAt = s.Range(0.25f, 0.75f), crackBend = s.Range(-0.3f, 0.3f), shade = s.Next();
            if (b == null) return;

            const float rim = 0.05f, drop = 0.045f;
            x0 += gap * 0.5f; x1 -= gap * 0.5f;
            z0 += gap * 0.5f; z1 -= gap * 0.5f;
            float Y(float x, float z) => -sink - Mathf.Abs(leanX) - Mathf.Abs(leanZ) + leanX * (2f * (x - x0) / (x1 - x0) - 1f) + leanZ * (2f * (z - z0) / (z1 - z0) - 1f);
            Vector3 Top(float x, float z) => new Vector3(x, Y(x, z), z);
            Vector3 Rim(float x, float z) => new Vector3(x, Y(x, z) - drop, z);
            Vector3 Foot(float x, float z) => new Vector3(x, -0.2f, z);

            var worn = Color.Lerp(tone, Color.white, 0.1f);
            var farRim = Color.Lerp(tone, Color.white, 0.03f);
            var joint = Color.Lerp(tone, Color.black, 0.5f);
            // A slab is never quite one colour: one side has been walked on more than the other.
            Color c0 = Color.Lerp(tone, light, 0.18f * shade), c1 = Color.Lerp(tone, dark, 0.22f * (1f - shade));
            float ax = x0 + rim, bx = x1 - rim, az = z0 + rim, bz = z1 - rim;
            b.Quad(Top(ax, az), Top(ax, bz), Top(bx, bz), Top(bx, az), c0, c1, c1, tone);
            b.Quad(Rim(x0, z0), Top(ax, az), Top(bx, az), Rim(x1, z0), worn, worn, worn, worn);
            b.Quad(Rim(x1, z1), Top(bx, bz), Top(ax, bz), Rim(x0, z1), farRim, farRim, farRim, farRim);
            b.Quad(Rim(x0, z1), Top(ax, bz), Top(ax, az), Rim(x0, z0), farRim, farRim, worn, worn);
            b.Quad(Rim(x1, z0), Top(bx, az), Top(bx, bz), Rim(x1, z1), worn, worn, farRim, farRim);
            b.Quad(Foot(x0, z0), Rim(x0, z0), Rim(x1, z0), Foot(x1, z0), joint, tone, tone, joint);
            b.Quad(Foot(x0, z1), Rim(x0, z1), Rim(x0, z0), Foot(x0, z0), joint, tone, tone, joint);
            b.Quad(Foot(x1, z0), Rim(x1, z0), Rim(x1, z1), Foot(x1, z1), joint, tone, tone, joint);

            if (crack > 0.2f || x1 - x0 < 1.2f) return;
            // A hairline crack from the near edge, dying out inside the slab.
            var ink = Color.Lerp(tone, Color.black, 0.42f);
            float cx = Mathf.Lerp(ax, bx, crackAt);
            Vector3 On(float x, float z) => new Vector3(x, Y(x, z) + 0.004f, z);
            var p0 = On(cx, az);
            var p1 = On(cx + crackBend * 0.5f, Mathf.Lerp(az, bz, 0.22f));
            var p2 = On(cx + crackBend * 0.2f, Mathf.Lerp(az, bz, 0.4f));
            var p3 = On(cx + crackBend, Mathf.Lerp(az, bz, 0.62f));
            b.Stroke(p0, p1, 0.034f, 0.026f, ink, ink);
            b.Stroke(p1, p2, 0.026f, 0.02f, ink, ink);
            b.Stroke(p2, p3, 0.02f, 0.004f, ink, ink);
        }

        /// <summary>
        /// A six-sided lantern hanging from an iron bracket on a pier face:
        /// glowing glass, caps and a point, a baked halo around it, its light on
        /// the two faces of the pier it hangs on and a soft pool on the floor.
        /// <paramref name="face"/> is where the bracket meets the stone; the arm
        /// reaches towards the lane. <paramref name="pier"/> is how deep the pier
        /// is along the corridor (0 for a bare wall) and <paramref name="pierZ"/>
        /// its middle, when the bracket is not fixed there. Returns the glass centre.
        /// </summary>
        protected Vector3 WallLantern(Segment s, Vector3 face, int side, Color metal, Color glass, Color glow, float reach = 0.5f, float scale = 1f, float shine = 0.75f, float pier = 0.66f, float? pierZ = null)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "Lantern", face, new Vector3(0, side < 0 ? 0f : 180f, 0));
            k.Box(p, new Vector3(0.03f, 0f, 0f), new Vector3(0.06f, 0.32f, 0.18f), metal);
            k.Box(p, new Vector3(reach * 0.5f + 0.02f, 0f, 0f), new Vector3(reach + 0.04f, 0.05f, 0.05f), metal);
            k.Box(p, new Vector3(reach * 0.38f, -0.13f, 0f), new Vector3(0.035f, reach * 0.75f, 0.035f), metal, new Vector3(0, 0, 52f));
            k.Ball(p, new Vector3(reach + 0.05f, 0.02f, 0f), Vector3.one * 0.07f, metal);
            k.Box(p, new Vector3(reach, -0.08f * scale, 0f), new Vector3(0.02f, 0.14f * scale, 0.02f), metal);

            var lamp = k.Pivot(p, "Lamp", new Vector3(reach, -0.15f * scale, 0f));
            lamp.localScale = Vector3.one * scale;
            k.Cone(lamp, new Vector3(0, -0.06f, 0), new Vector3(0.3f, 0.14f, 0.3f), metal);
            k.Ball(lamp, new Vector3(0, 0.02f, 0), Vector3.one * 0.06f, metal);
            k.Prism(lamp, 6, new Vector3(0, -0.15f, 0), new Vector3(0.34f, 0.05f, 0.34f), metal);
            k.Prism(lamp, 6, new Vector3(0, -0.34f, 0), new Vector3(0.27f, 0.34f, 0.27f), glass, default, shine);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                k.Box(lamp, new Vector3(Mathf.Cos(a) * 0.14f, -0.34f, Mathf.Sin(a) * 0.14f), new Vector3(0.025f, 0.36f, 0.025f), metal);
            }

            k.Prism(lamp, 6, new Vector3(0, -0.53f, 0), new Vector3(0.31f, 0.05f, 0.31f), metal);
            k.Cone(lamp, new Vector3(0, -0.61f, 0), new Vector3(0.12f, 0.12f, 0.12f), metal, new Vector3(180f, 0, 0));

            var centre = face + new Vector3(-side * reach, -(0.15f + 0.34f) * scale, 0f);
            var warm = Warm(glow);
            k.Halo(s.Static, centre + new Vector3(0, 0, 0.2f), 1.05f * scale, warm.WithAlpha(0.5f));
            k.Halo(s.Static, centre + new Vector3(side * 0.1f, 0, 0.02f), 2.1f * scale, warm.WithAlpha(0.12f));
            if (pier > 0f)
            {
                float front = (pierZ ?? face.z) - pier * 0.5f;
                float low = centre.y - 1.7f, height = 2.9f;
                // The face towards the lane, just clear of a raised panel, and the one towards the camera.
                LitFace(s, new Vector3(face.x - side * 0.056f, low, front), Vector3.forward, Vector3.up, pier, height, new Vector3(face.x - side * 0.1f, centre.y, face.z), 1.6f * scale, glow, 0.42f);
                LitFace(s, new Vector3(face.x, low, front - 0.014f), Vector3.right * side, Vector3.up, 0.62f, height, new Vector3(face.x - side * 0.18f, centre.y, front - 0.12f), 1.25f * scale, glow, 0.42f);
            }

            FloorPool(s.Static, new Vector3(centre.x, 0, centre.z - 0.1f), 1.15f * scale, 1.45f * scale, glow, 0.3f);
            return centre;
        }

        /// <summary>A rectangular stone coffin along the wall: plinth, panelled chest, bevelled lid and a cross in relief.</summary>
        protected void StoneCoffin(Segment s, int side, float z, Color stone, Color lid, Color relief, Color shade, float x = 2.05f)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "StoneCoffin", new Vector3(side * x, 0, z), new Vector3(0, s.Range(-2.5f, 2.5f), 0));
            var worn = Color.Lerp(lid, Color.white, 0.1f);
            Block(s, p, new Vector3(0, 0.07f, 0), new Vector3(1.04f, 0.14f, 2.02f), 0.04f, 0.04f, Color.Lerp(stone, shade, 0.6f), stone);
            k.Box(p, new Vector3(0, 0.42f, 0), new Vector3(0.8f, 0.6f, 1.76f), Color.Lerp(stone, shade, 0.7f));
            // Raised posts and rails round sunk panels, on the long side the lane sees and on both ends.
            for (int i = -1; i <= 1; i++)
            {
                k.Box(p, new Vector3(-side * 0.4f, 0.42f, i * 0.82f), new Vector3(0.1f, 0.6f, 0.16f), stone);
            }

            k.Box(p, new Vector3(-side * 0.4f, 0.2f, 0), new Vector3(0.08f, 0.12f, 1.78f), stone);
            k.Box(p, new Vector3(-side * 0.4f, 0.65f, 0), new Vector3(0.08f, 0.1f, 1.78f), stone);
            for (int end = -1; end <= 1; end += 2)
            {
                k.Box(p, new Vector3(-0.35f, 0.42f, end * 0.88f), new Vector3(0.14f, 0.6f, 0.06f), stone);
                k.Box(p, new Vector3(0.35f, 0.42f, end * 0.88f), new Vector3(0.14f, 0.6f, 0.06f), stone);
                k.Box(p, new Vector3(0, 0.65f, end * 0.88f), new Vector3(0.6f, 0.1f, 0.06f), stone);
            }

            // The lid overhangs, then slopes in to a flat top that carries the cross.
            Block(s, p, new Vector3(0, 0.77f, 0), new Vector3(1.0f, 0.12f, 1.98f), 0.02f, 0.02f, lid, worn);
            Block(s, p, new Vector3(0, 0.9f, 0), new Vector3(0.96f, 0.16f, 1.94f), 0.16f, 0.15f, lid, Color.Lerp(lid, stone, 0.35f));
            k.Box(p, new Vector3(0, 0.99f, 0.02f), new Vector3(0.11f, 0.05f, 1.1f), relief);
            k.Box(p, new Vector3(0, 0.99f, 0.3f), new Vector3(0.46f, 0.05f, 0.11f), relief);
            FootShadow(s, p, Vector3.zero, 1.04f, 2.02f, 0.6f, 0.42f);
        }

        /// <summary>A squat stone block with a cluster of candles burning on it.</summary>
        protected Vector3 CandleBlock(Segment s, Vector3 at, Color stone, Color top, int candles, float height = 0.42f)
        {
            Block(s, s.Static, at + Vector3.up * (height * 0.5f), new Vector3(0.66f, height, 0.66f), 0.05f, 0.05f, stone, Color.Lerp(top, Color.white, 0.08f));
            FootShadow(s, s.Static, at, 0.66f, 0.66f, 0.6f, 0.34f);
            // The flames stand on the block; their light falls past it, on the floor towards the lane.
            FloorPool(s.Static, new Vector3(at.x * 0.86f, at.y, at.z - 0.25f), 1.25f, 1.35f, s.Theme.Fire, 0.42f);
            return Candles(s, at + Vector3.up * (height + 0.004f), candles, 0.2f, pool: false, scale: 1.05f);
        }

        /// <summary>
        /// The carved gate that closes a vista (Crypt, Forge, Deep), the one
        /// focal point of a corridor: a giant stone head with a heavy brow and
        /// glowing eyes, and for a mouth a deep doorway under a stepped arch,
        /// each step warmer than the last, with a stair climbing into the light.
        /// Lanterns hang in the mouth, a sigil glows on each flank and haze lies
        /// in front, so the corridor falls away before it. A dark wall behind
        /// seals the corridor. Built at z = 0 facing -z.
        /// </summary>
        protected void CarvedGate(Transform still, BiomeTheme t, Color stone, Color light, Color dark, Color eyes, Color door, Color sigil)
        {
            var k = Kit;
            // Paler than the corridor's own stone: the far end is the calm, light thing in the room.
            var pale = Color.Lerp(light, Color.white, 0.1f);
            var body = Color.Lerp(stone, light, 0.55f);
            k.Box(still, new Vector3(0, 5f, 1.0f), new Vector3(HalfWidth * 2f + 2f, 12f, 1.2f), dark);

            // The head: shoulders behind the doorway, then a crown of steps.
            float[] half = { 2.35f, 1.84f, 1.62f, 1.3f, 0.92f, 0.52f, 0.22f };
            float[] top = { 3.45f, 4.55f, 5.0f, 5.38f, 5.72f, 6.04f, 6.36f };
            // Everything that stands on the floor goes a little way into it, each part to its own depth.
            float y0 = -0.09f;
            for (int i = 0; i < half.Length; i++)
            {
                var tone = (i & 1) == 0 ? body : Color.Lerp(body, light, 0.5f);
                float z = i == 0 ? -0.24f : -0.44f + i * 0.06f;
                k.Box(still, new Vector3(0, (y0 + top[i]) * 0.5f, z), new Vector3(half[i] * 2f, top[i] - y0, 0.9f), tone);
                // The cap stands a finger above its course: two tops on one height would shimmer.
                k.Box(still, new Vector3(0, top[i] - 0.035f, z - 0.02f), new Vector3(half[i] * 2f + 0.1f, 0.1f, 0.96f), pale);
                y0 = top[i];
            }

            // The face: heavy brows falling to the nose, eyes burning in dark sockets beneath them.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(still, new Vector3(side * 0.7f, 4.0f, -0.86f), new Vector3(0.84f, 0.36f, 0.08f), dark);
                k.Box(still, new Vector3(side * 0.68f, 4.0f, -0.92f), new Vector3(0.52f, 0.13f, 0.05f), eyes, default, 1.5f);
                k.Box(still, new Vector3(side * 0.86f, 4.36f, -0.96f), new Vector3(1.66f, 0.34f, 0.36f), body, new Vector3(0, 0, side * 13f));
                k.Box(still, new Vector3(side * 0.85f, 4.52f, -0.98f), new Vector3(1.7f, 0.07f, 0.4f), pale, new Vector3(0, 0, side * 13f));
                k.Box(still, new Vector3(side * 1.36f, 3.55f, -0.88f), new Vector3(0.5f, 0.5f, 0.12f), body);
                k.Halo(still, new Vector3(side * 0.68f, 4.0f, -1.2f), 0.85f, eyes.WithAlpha(0.5f));
            }

            k.Box(still, new Vector3(0, 3.78f, -0.96f), new Vector3(0.34f, 0.9f, 0.3f), body);
            k.Box(still, new Vector3(0, 3.4f, -1.02f), new Vector3(0.5f, 0.2f, 0.34f), pale);

            // The mouth: two square posts and a lintel.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(still, new Vector3(side * 1.6f, 1.38f, -0.86f), new Vector3(0.44f, 2.84f, 0.34f), body);
                k.Box(still, new Vector3(side * 1.6f, 0.13f, -0.92f), new Vector3(0.56f, 0.3f, 0.44f), pale);
                k.Box(still, new Vector3(side * 1.37f, 1.4f, -0.88f), new Vector3(0.05f, 2.7f, 0.32f), Color.Lerp(body, door, 0.6f), default, 0.3f);
            }

            k.Box(still, new Vector3(0, 2.93f, -0.9f), new Vector3(3.76f, 0.34f, 0.44f), body);
            k.Box(still, new Vector3(0, 3.12f, -0.92f), new Vector3(3.86f, 0.08f, 0.5f), pale);

            // Under the lintel, arches of steps one inside the other, warming towards the light.
            GateArch(still, 1.35f, 1.5f, 0.26f, -0.72f, Color.Lerp(body, door, 0.34f), 0.1f);
            GateArch(still, 1.12f, 1.36f, 0.22f, -0.8f, Color.Lerp(dark, door, 0.42f), 0.1f);
            GateArch(still, 0.92f, 1.26f, 0.18f, -0.88f, Color.Lerp(body, door, 0.75f), 0.7f);
            GateArch(still, 0.76f, 1.18f, 0.16f, -0.94f, Color.Lerp(dark, door, 0.8f), 0.9f);
            k.Solid(still, DoorGlow, new Vector3(0, 0.3f, -1.024f), new Vector3(1.24f, 1.3f, 1f), door, default, 1.25f);
            k.Solid(still, DoorGlow, new Vector3(0, 0.3f, -1.017f), new Vector3(0.8f, 1.52f, 1f), door, default, 1.1f);

            // A stair out of the light: the upper steps glow, the lower ones are stone again.
            for (int i = 0; i < 4; i++)
            {
                float lit = i / 3f;
                float width = 2.5f - i * 0.34f;
                float height = 0.1f + i * 0.1f;
                float z = -2.0f + i * 0.27f;
                float foot = 0.065f + i * 0.006f;
                k.Box(still, new Vector3(0, (height - foot) * 0.5f, z), new Vector3(width, height + foot, 0.3f), Color.Lerp(body, door, 0.16f + lit * 0.4f), default, lit * 0.35f);
                k.Box(still, new Vector3(0, height, z - 0.12f), new Vector3(width, 0.026f, 0.07f), Color.Lerp(pale, door, 0.3f + lit * 0.4f), default, 0.2f + lit * 0.9f);
            }

            var glowIn = Color.Lerp(Warm(door), Warm(t.Fire), 0.6f);
            k.Halo(still, new Vector3(0, 1.0f, -1.3f), 2.2f, glowIn.WithAlpha(0.6f));
            k.Halo(still, new Vector3(0, 1.2f, -1.5f), 5.0f, glowIn.WithAlpha(0.22f));
            // One more in front of the haze, so the light burns through it and stays amber.
            k.Halo(still, new Vector3(0, 0.95f, -6.4f), 1.7f, glowIn.WithAlpha(0.32f));
            FloorPool(still, new Vector3(0, 0, -3.4f), 2.0f, 3.2f, glowIn, 0.6f);

            // Haze lying in the last stretch, thick at the floor: the corridor falls away and the gate stands clear above it.
            var mist = Color.Lerp(t.Fog, pale, 0.5f);
            k.Haze(still, MeshFactory.Quad, new Vector3(0, 0.5f, -3.0f), new Vector3(9f, 3.4f, 1f), Color.Lerp(mist, glowIn, 0.3f).WithAlpha(0.2f));
            k.Haze(still, MeshFactory.Quad, new Vector3(0, 0.2f, -5.6f), new Vector3(11f, 2.2f, 1f), Color.Lerp(mist, glowIn, 0.12f).WithAlpha(0.24f));
            k.Haze(still, MeshFactory.Quad, new Vector3(0, 3.4f, -4.2f), new Vector3(11f, 9f, 1f), mist.WithAlpha(0.1f));

            // Lanterns hanging in the mouth, and a sigil on each flank.
            for (int side = -1; side <= 1; side += 2)
            {
                var lamp = new Vector3(side * 1.13f, 1.98f, -1.16f);
                k.Box(still, lamp + new Vector3(0, 0.46f, 0), new Vector3(0.03f, 0.5f, 0.03f), dark);
                k.Box(still, lamp + new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.07f, 0.2f), dark);
                k.Box(still, lamp, new Vector3(0.18f, 0.3f, 0.14f), Color.Lerp(door, Warm(t.Fire), 0.5f), default, 1.1f);
                k.Box(still, lamp - new Vector3(0, 0.19f, 0), new Vector3(0.2f, 0.06f, 0.18f), dark);
                k.Halo(still, lamp + new Vector3(0, 0, -0.15f), 0.9f, glowIn.WithAlpha(0.5f));

                var at = new Vector3(side * 2.02f, 2.55f, -0.74f);
                k.Box(still, at, new Vector3(0.075f, 0.95f, 0.04f), sigil, default, 1.4f);
                k.Box(still, at + new Vector3(-0.12f, -0.2f, 0), new Vector3(0.07f, 0.4f, 0.04f), sigil, new Vector3(0, 0, -38f), 1.4f);
                k.Box(still, at + new Vector3(0.12f, -0.2f, 0), new Vector3(0.07f, 0.4f, 0.04f), sigil, new Vector3(0, 0, 38f), 1.4f);
                k.Halo(still, at + new Vector3(0, 0, -0.15f), 1.3f, sigil.WithAlpha(0.32f));
            }
        }

        /// <summary>One stepped arch of the gate's mouth: a slab whose head narrows in three steps.</summary>
        private void GateArch(Transform still, float half, float spring, float step, float z, Color tone, float emission)
        {
            for (int i = 0; i < 4; i++)
            {
                float h = spring + i * step;
                float foot = 0.005f * i - 0.05f * z;
                Kit.Box(still, new Vector3(0, (h - foot) * 0.5f, z - i * 0.006f), new Vector3((half - i * step * 0.95f) * 2f, h + foot, 0.1f), tone, default, emission);
            }
        }
    }
}
