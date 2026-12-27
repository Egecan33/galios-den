using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 13 and below, after the concept view. A flooded cistern: a dry
    /// causeway of large cut slabs between two chunky curbs runs down the
    /// middle, still indigo water lies open on both sides, and a row of square
    /// piers with heavy feet and capitals carries eight-sided stone frames over
    /// it. Rusted chains are bolted to the piers, small amber lanterns hang low
    /// in alternating bays with broken reflections on the water, and a carved
    /// gate glows through the haze at the far end. Pieces of every biome above
    /// have sunk into the water. It grows stranger as it goes down: from floor
    /// 16 violet crystal breaks through the stone and rubble hangs in the air,
    /// from floor 20 the curbs are broken and teal rings burn under the water.
    /// Each floor deeper is darker (see <see cref="BiomeTheme"/>).
    /// </summary>
    internal sealed class DeepDresser : BiomeDresser
    {
        private const float FrameX = 2.92f;
        private const float FrameWidth = 0.94f;
        private const float FrameDepth = 0.9f;
        private const float FrameInner = FrameX - FrameWidth * 0.5f;
        private const float OpeningTop = 6.0f;
        private const float CapitalTop = 4.5f;
        private const float CausewayHalf = 1.42f;

        /// <summary>The cistern's own walls, far out in the dark behind the piers.</summary>
        private const float FarWall = 5.2f;
        private const float WaterY = -0.28f;
        private const float Sink = -0.18f;

        private static readonly Color[] SunkenBooks =
        {
            Palette.Hex(0x4A2330), Palette.Hex(0x5A4424), Palette.Hex(0x1F4744), Palette.Hex(0x2A2F4A),
        };

        private static readonly Color Water = Palette.Hex(0x2C2566);
        private static readonly Color Ripple = Palette.Hex(0x8E7CC8);
        private static readonly Color Rust = Palette.Hex(0xA0623F);
        private static readonly Color RustDark = Palette.Hex(0x5A3A34);
        private static readonly Color LanternMetal = Palette.Hex(0x2A2433);
        private static readonly Color LanternGlass = Palette.Hex(0xA8581A);
        private static readonly Color LanternGlow = Palette.Hex(0xFFAD4A);
        private static readonly Color GateEyes = Palette.Hex(0x2A9A9A);
        private static readonly Color GateDoor = Palette.Hex(0xA8581A);

        public DeepDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.Deep;

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.35f);
            rate = 8f;
            size = 0.06f;
        }

        public override void Accent(BiomeTheme theme, out Color color, out float rate, out bool rising)
        {
            color = theme.AccentAlt;
            rate = 8f;
            rising = true;
        }

        public override void Vista(Transform still, Transform live, WorldMotion motion, BiomeTheme theme)
        {
            CarvedGate(still, theme, Color.Lerp(theme.Stone, theme.StoneLight, 0.4f), theme.StoneLight, theme.StoneDark, GateEyes, GateDoor, GateEyes);
            // The haze is thickest here, so the one warm thing down here burns through it on its own.
            var ember = Warm(theme.Fire);
            Kit.Halo(still, new Vector3(0, 0.95f, -8f), 1.7f, ember.WithAlpha(0.4f));
            Kit.Halo(still, new Vector3(0, 1.2f, -8.2f), 5.5f, ember.WithAlpha(0.2f));
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // How far from the world above: 0 a drowned cistern, 1 the crystal has got in, 2 the place has stopped obeying.
            int strange = t.Floor >= 20 ? 2 : t.Floor >= 16 ? 1 : 0;

            // Still indigo water from wall to wall, the dry causeway raised through it. The touch of emission keeps its colour even.
            var water = Color.Lerp(Color.Lerp(Water, t.StoneDark, 0.3f), Color.black, strange * 0.12f);
            k.Box(s.Static, new Vector3(0, WaterY - 0.3f, Length * 0.5f), new Vector3(FarWall * 2f + 0.4f, 0.6f, Length + 0.01f), water, default, 0.12f);
            Causeway(s, strange);
            Ripples(s);

            // The far walls and the roof are only darkness with an edge; the piers stand clear against them.
            var gloom = Color.Lerp(t.StoneDark, Color.black, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (FarWall + 0.5f), 3.4f, Length * 0.5f), new Vector3(1f, 8f, Length + 0.02f), gloom);
                k.Box(s.Static, new Vector3(side * (FarWall - 0.1f), 2.6f, 2f), new Vector3(0.5f, 7f, 1.1f), Color.Lerp(gloom, t.Stone, 0.3f));
                k.Haze(s.Static, MeshFactory.Quad, new Vector3(side * 3.9f, 0.5f, 2.2f), new Vector3(3.6f, 2.6f, 1f), t.Fog.WithAlpha(0.32f));
            }

            k.Box(s.Static, new Vector3(0, 7.5f, Length * 0.5f), new Vector3(FarWall * 2f + 0.4f, 0.5f, Length + 0.02f), gloom);
            Frame(s, 0f, strange);

            // Chains on one pier, a low amber lantern on the other; the side alternates by bay.
            int side0 = (s.Index & 1) == 0 ? -1 : 1;
            Chain(s, -side0, 0f);
            Lantern(s, side0, (s.Index & 2) == 0);

            // Something sunk from above, darkened and half under the water.
            int side1 = s.Side();
            switch (s.Variant % 6)
            {
                case 1:
                    SunkenShelf(s, side1);
                    break;
                case 3:
                    SplitCoffin(s, side1);
                    break;
                case 4:
                    MarbleStump(s, side1);
                    break;
                case 5:
                    BonePile(s, new Vector3(side1 * 2.15f, Sink, s.Range(1.2f, 2.8f)), 1.0f);
                    break;
            }

            if (strange == 0)
            {
                if (s.Variant % 4 == 2) Crystals(s, new Vector3(-side1 * 2.3f, WaterY, s.Range(1.4f, 3.0f)), 3, t.AccentAlt, 0.8f);
            }
            else
            {
                Crystals(s, new Vector3(side1 * 2.35f, WaterY, s.Range(1.3f, 2.8f)), 4 + strange, t.AccentAlt, 1f + strange * 0.25f);
                if ((s.Variant & 1) == 0) Crystals(s, new Vector3(-side1 * 3.4f, WaterY, s.Range(1.4f, 2.6f)), 3, t.AccentAlt, 1.5f);
                HangingRubble(s, strange);
            }

            if (strange == 2) DrownedRing(s, -side1);
            if (s.Variant % 5 == 0) Shard(s, new Vector3(side1 * s.Range(2.1f, 2.4f), s.Range(2.4f, 3.2f), s.Range(1.4f, 2.8f)));
        }

        /// <summary>The dry path: a few very large cut slabs on a solid body, and a row of chunky curb stones along each edge.</summary>
        private void Causeway(Segment s, int strange)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(0, -0.46f, Length * 0.5f), new Vector3(CausewayHalf * 2f + 0.3f, 0.56f, Length + 0.01f), t.StoneDark);
            var mesh = k.Muted ? null : new WorldMeshBuilder();
            const int rows = 2;
            float z = 0f;
            for (int r = 0; r < rows; r++)
            {
                float end = r == rows - 1 ? Length : (r + 1) * (Length / rows) + s.Range(-0.3f, 0.3f);
                bool whole = ((r + s.Index) & 1) == 0 && s.Chance(0.6f);
                float split = s.Range(0.3f, 0.6f) * s.Side();
                if (whole)
                {
                    Slab(s, mesh, -CausewayHalf, CausewayHalf, z, end, 0.06f, 0.25f, t.Ground, t.GroundLight);
                }
                else
                {
                    Slab(s, mesh, -CausewayHalf, split, z, end, 0.06f, 0.25f, t.Ground, t.GroundLight);
                    Slab(s, mesh, split, CausewayHalf, z, end, 0.06f, 0.25f, t.Ground, t.GroundLight);
                }

                z = end;
            }

            if (mesh != null) k.Solid(s.Static, s.Temporary(mesh.ToMesh("Causeway")), Vector3.zero, Vector3.one, Color.white);

            for (int side = -1; side <= 1; side += 2)
            {
                float at = 0f;
                for (int i = 0; i < 3; i++)
                {
                    float next = i == 2 ? Length : (i + 1) * (Length / 3f) + s.Range(-0.2f, 0.2f);
                    float rise = s.Range(-0.02f, 0.03f), turn = s.Range(-1.2f, 1.2f), out0 = s.Range(-0.02f, 0.02f);
                    bool lost = s.Next() < 0.3f && strange == 2;
                    var tone = Color.Lerp(t.Stone, t.StoneLight, s.Range(0.35f, 0.75f));
                    if (lost)
                    {
                        // Broken away: what is left of it leans in the water.
                        rise = -0.3f;
                        turn *= 9f;
                        out0 += 0.24f;
                    }

                    Block(s, s.Static, new Vector3(side * (CausewayHalf + 0.17f + out0), -0.19f + rise, (at + next) * 0.5f), new Vector3(0.36f, 0.62f, next - at - 0.05f),
                        0.05f, 0.05f, tone, Color.Lerp(tone, Color.white, 0.14f), new Vector3(0, turn, 0));
                    at = next;
                }
            }

            // The path's own shadow on the water, so it stands in it and not on it.
            if (k.Muted) return;
            var b = new WorldMeshBuilder();
            Color deep = ShadowTone.WithAlpha(0.6f), clear = ShadowTone.WithAlpha(0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = new Vector3(side * (CausewayHalf + 0.3f), WaterY + 0.012f, 0);
                var far = new Vector3(side * (CausewayHalf + 0.85f), WaterY + 0.012f, 0);
                var along = new Vector3(0, 0, Length);
                b.Quad(foot, foot + along, far + along, far, deep, deep, clear, clear);
            }

            k.Haze(s.Static, s.Temporary(b.ToMesh("Causeway Shadow")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>A few flat lavender rings on the water near the causeway edge.</summary>
        private void Ripples(Segment s)
        {
            var k = Kit;
            int count = 1 + s.Pick(2);
            for (int i = 0; i < count; i++)
            {
                int side = s.Side();
                float size = s.Range(0.7f, 1.25f);
                var at = new Vector3(side * s.Range(2.1f, 3.0f), WaterY + 0.016f, s.Range(0.9f, 3.4f));
                k.Shine(s.Static, WorldMeshes.Annulus(0.86f), at, new Vector3(size, 1f, size), Ripple.WithAlpha(0.5f));
                k.Shine(s.Static, WorldMeshes.Annulus(0.8f), at, new Vector3(size * 0.55f, 1f, size * 0.55f), Ripple.WithAlpha(0.36f));
            }
        }

        /// <summary>
        /// One bay's frame: two square piers of stacked blocks standing in the
        /// water on stepped feet, chunky capitals, and an eight-sided stone arch
        /// from one to the other with a cut rim.
        /// </summary>
        private void Frame(Segment s, float z, int strange)
        {
            var t = s.Theme;
            var k = Kit;
            var edge = Color.Lerp(t.StoneLight, Color.white, 0.12f);
            var pale = Color.Lerp(t.Stone, t.StoneLight, 0.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * FrameX;
                Block(s, s.Static, new Vector3(x, 0.02f, z), new Vector3(FrameWidth + 0.42f, 0.84f, FrameDepth + 0.42f), 0.07f, 0.07f, Color.Lerp(t.Stone, t.StoneLight, 0.3f), edge);
                Block(s, s.Static, new Vector3(x, 0.55f, z), new Vector3(FrameWidth + 0.2f, 0.26f, FrameDepth + 0.2f), 0.09f, 0.12f, Color.Lerp(t.Stone, t.StoneLight, 0.2f), pale);

                // The shaft: three great blocks, no two of a height, a dark joint between them.
                k.Box(s.Static, new Vector3(x, 2.3f, z), new Vector3(FrameWidth - 0.08f, 3.6f, FrameDepth - 0.08f), t.StoneDark);
                float y = 0.66f;
                for (int i = 0; i < 3; i++)
                {
                    float top = i == 2 ? CapitalTop - 0.72f : y + s.Range(0.9f, 1.15f);
                    var tone = Color.Lerp(t.Stone, t.StoneLight, s.Range(0f, 0.35f));
                    Masonry.Block(k, s, s.Static, new Vector3(x, (y + top) * 0.5f, z), new Vector3(FrameWidth, top - y - 0.035f, FrameDepth), 0.045f, Color.Lerp(tone, Color.white, 0.14f), 0.84f);
                    y = top;
                }

                Block(s, s.Static, new Vector3(x, CapitalTop - 0.6f, z), new Vector3(FrameWidth + 0.14f, 0.24f, FrameDepth + 0.14f), 0.07f, 0.1f, Color.Lerp(t.Stone, t.StoneLight, 0.25f), pale, default, hanging: true);
                Block(s, s.Static, new Vector3(x, CapitalTop - 0.24f, z), new Vector3(FrameWidth + 0.36f, 0.48f, FrameDepth + 0.36f), 0.06f, 0.06f, Color.Lerp(t.Stone, t.StoneLight, 0.6f), edge);
            }

            // The arch in the frame's plane: a short upright, a long slanted stone and a lintel, all of one thickness.
            Vector3 P(float px, float py) => new Vector3(px, py, z);
            const float inX = 2.62f, outX = 3.18f, slantFoot = 4.85f, slantFootOut = 5.08f, slantTop = 1.42f, slantTopOut = 1.66f, over = OpeningTop + 0.56f;
            for (int side = -1; side <= 1; side += 2)
            {
                var tone = Color.Lerp(edge, t.Stone, s.Range(0.1f, 0.3f));
                Masonry.Voussoir(k, s, s.Static, P(side * inX, CapitalTop - 0.05f), P(side * inX, slantFoot - 0.02f), P(side * outX, slantFootOut - 0.02f), P(side * outX, CapitalTop - 0.05f), FrameDepth - 0.1f, 0.06f, tone, 0.8f);
                Masonry.Voussoir(k, s, s.Static, P(side * inX, slantFoot + 0.02f), P(side * (slantTop + 0.03f), OpeningTop), P(side * (slantTopOut + 0.03f), over), P(side * outX, slantFootOut + 0.02f), FrameDepth - 0.1f, 0.06f, tone, 0.8f);
            }

            Masonry.Voussoir(k, s, s.Static, P(-slantTop, OpeningTop), P(slantTop, OpeningTop), P(slantTopOut, over), P(-slantTopOut, over), FrameDepth - 0.1f, 0.06f, edge, 0.84f);

            // The piers' reflections: pale bands lying on the water in front of them, and a dark foot.
            if (k.Muted) return;
            var b = new WorldMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * FrameX;
                var stone = Color.Lerp(t.StoneLight, Ripple, 0.4f);
                b.Quad(new Vector3(x - 0.5f, WaterY + 0.013f, z - 0.68f), new Vector3(x + 0.5f, WaterY + 0.013f, z - 0.68f), new Vector3(x + 0.42f, WaterY + 0.013f, z - 3f), new Vector3(x - 0.42f, WaterY + 0.013f, z - 3f),
                    stone.WithAlpha(0.42f), stone.WithAlpha(0.42f), stone.WithAlpha(0f), stone.WithAlpha(0f));
            }

            k.Haze(s.Static, s.Temporary(b.ToMesh("Pier Reflections")), Vector3.zero, Vector3.one, Color.white);
            for (int side = -1; side <= 1; side += 2)
            {
                FootShadow(s, s.Static, new Vector3(side * FrameX, WaterY - 0.004f, z), FrameWidth + 0.42f, FrameDepth + 0.42f, 0.6f, 0.4f);
            }
        }

        /// <summary>A rusted plate bolted to the front of a pier with a heavy chain hanging from it, sometimes ending in a great ring.</summary>
        private void Chain(Segment s, int side, float z)
        {
            var k = Kit;
            float front = z - FrameDepth * 0.5f;
            float x = side * (FrameInner + 0.2f);
            Masonry.Block(k, s, s.Static, new Vector3(x, 3.38f, front - 0.05f), new Vector3(0.42f, 0.46f, 0.14f), 0.035f, Rust, 0.8f);
            k.Ball(s.Static, new Vector3(x, 3.44f, front - 0.14f), Vector3.one * 0.15f, RustDark);
            int links = 2 + s.Pick(2);
            float y = 3.16f;
            for (int i = 0; i < links; i++)
            {
                // Links lie by turns flat to the pier and edge-on to it.
                bool flat = (i & 1) == 0;
                k.Ring(s.Static, new Vector3(x, y, front - 0.15f), new Vector3(0.24f, 0.36f, 0.34f), flat ? Rust : RustDark, flat ? new Vector3(90f, 0, 0) : new Vector3(90f, 90f, 0));
                y -= 0.25f;
            }

            if (s.Chance(0.6f)) k.Ring(s.Static, new Vector3(x, y - 0.13f, front - 0.14f), new Vector3(0.52f, 0.6f, 0.56f), Rust, new Vector3(90f, 0, 0));
        }

        /// <summary>A small amber lantern low on the pier, and under it its reflection, broken into bars by the water.</summary>
        private void Lantern(Segment s, int side, bool lit)
        {
            var t = s.Theme;
            var face = new Vector3(side * FrameInner, 3.05f, -0.1f);
            var glass = WallLantern(s, face, side, LanternMetal, LanternGlass, LanternGlow, 0.36f, 0.95f, 0.8f, pier: FrameDepth, pierZ: 0f);
            if (lit)
            {
                var lamp = Kit.Lamp(s.Live, glass + new Vector3(-side * 0.2f, 0, -0.3f), t.Fire, 5.6f, 1.25f);
                s.Motion.Flicker(lamp, 0.12f, s.Phase());
            }

            if (Kit.Muted) return;
            var b = new WorldMeshBuilder();
            var warm = Warm(LanternGlow);
            float x = side * 2.08f;
            for (int i = 0; i < 7; i++)
            {
                float z = -0.5f - i * 0.3f;
                float half = (0.25f - i * 0.016f) * ((i & 1) == 0 ? 1f : 0.72f);
                float drift = ((i * 5) % 3 - 1) * 0.03f;
                b.SoftStroke(new Vector3(x + drift - half, WaterY + 0.02f, z), new Vector3(x + drift + half, WaterY + 0.02f, z), 0.28f, warm.WithAlpha(1f - i * 0.12f), Vector3.up);
            }

            Kit.Shine(s.Static, s.Temporary(b.ToMesh("Lantern Reflection")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>Broken stone that never finished falling: lumps hanging still in the dark between the piers.</summary>
        private void HangingRubble(Segment s, int strange)
        {
            var t = s.Theme;
            for (int i = 0; i < 2 + strange * 2; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                float size = s.Range(0.22f, 0.5f);
                var at = new Vector3(side * s.Range(2.3f, 4.2f), s.Range(1.5f, 5.2f), s.Range(1.0f, 3.2f));
                var turn = new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), 0);
                Kit.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), at, new Vector3(size, size * 1.2f, size), Color.Lerp(t.Stone, t.StoneLight, s.Next()), turn);
            }
        }

        /// <summary>A teal sigil ring burning under the water: something below has noticed.</summary>
        private void DrownedRing(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.75f, WaterY + 0.02f, s.Range(1.7f, 2.5f));
            float size = s.Range(1.3f, 1.7f);
            k.Shine(s.Static, WorldMeshes.RuneCircle, at, new Vector3(size, 1f, size), t.Accent.WithAlpha(0.5f), new Vector3(0, s.Range(0f, 360f), 0));
            k.Pool(s.Static, at, size * 1.7f, t.Accent.WithAlpha(0.2f));
            k.Halo(s.Static, at + new Vector3(0, 0.5f, 0), 1.6f, t.Accent.WithAlpha(0.14f));
        }

        /// <summary>A cluster of violet crystal chips at the water's edge.</summary>
        private void Crystals(Segment s, Vector3 at, int count, Color color, float scale)
        {
            var k = Kit;
            for (int i = 0; i < count; i++)
            {
                float h = (i == 0 ? s.Range(0.7f, 1.0f) : s.Range(0.3f, 0.6f)) * scale;
                float w = h * s.Range(0.3f, 0.4f);
                var p = at + new Vector3(s.Range(-0.25f, 0.25f), -h * 0.1f, s.Range(-0.3f, 0.3f)) * Mathf.Max(1f, scale * 0.9f);
                var lean = new Vector3(s.Range(-25f, 25f), s.Range(0f, 360f), s.Range(-25f, 25f));
                // The flame mesh, stretched, is a faceted point: a crystal that catches the light on one side.
                k.Solid(s.Static, WorldMeshes.Flame, p, new Vector3(w, h, w), Color.Lerp(color, Palette.Night, 0.35f), lean, 0.6f);
            }

            k.Halo(s.Static, at + new Vector3(0, 0.45f * scale, 0.2f), 1.5f * scale, color.WithAlpha(0.3f));
            k.Pool(s.Static, new Vector3(at.x, WaterY, at.z), 1.8f * scale, color.WithAlpha(0.16f));
        }

        /// <summary>A shelf from the Hex Library, tipped against the wall and half sunk, a few dark books still on it.</summary>
        private void SunkenShelf(Segment s, int side)
        {
            var k = Kit;
            var wood = Palette.Hex(0x2A1C16);
            var p = k.Pivot(s.Static, "Shelf", new Vector3(side * 3.1f, Sink - 0.5f, s.Range(1.6f, 2.6f)), new Vector3(0, 0, side * 14f));
            k.Box(p, new Vector3(0, 1.3f, -0.8f), new Vector3(0.45f, 2.6f, 0.08f), wood);
            k.Box(p, new Vector3(0, 1.3f, 0.8f), new Vector3(0.45f, 2.6f, 0.08f), wood);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.1f + i * 0.85f;
                k.Box(p, new Vector3(0, y, 0), new Vector3(0.45f, 0.06f, 1.6f), wood);
                int books = 2 + s.Pick(4);
                for (int b = 0; b < books; b++)
                {
                    float h = s.Range(0.4f, 0.6f);
                    k.Box(p, new Vector3(0, y + h * 0.5f, -0.6f + b * 0.2f), new Vector3(0.36f, h, 0.15f), SunkenBooks[s.Pick(SunkenBooks.Length)], new Vector3(s.Range(-10f, 10f), 0, 0));
                }
            }
        }

        private void SplitCoffin(Segment s, int side)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "Coffin", new Vector3(side * 2.45f, Sink, s.Range(1.6f, 2.6f)), new Vector3(0, s.Range(-12f, 12f), side * 6f));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(0, 0.18f, 0), new Vector3(0.8f, 0.36f, 1.9f), Palette.Hex(0x2B2024));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(side * 0.4f, 0.12f, -0.2f), new Vector3(0.84f, 0.06f, 1.9f), Palette.Hex(0x352830), new Vector3(0, 0, -side * 70f));
            k.Box(p, new Vector3(0, 0.365f, 0.1f), new Vector3(0.36f, 0.012f, 1.05f), Color.Lerp(s.Theme.AccentAlt, Color.black, 0.3f), default, 0.8f);
            k.Halo(s.Static, p.localPosition + new Vector3(0, 0.6f, -0.4f), 1.4f, s.Theme.AccentAlt.WithAlpha(0.2f));
        }

        private void MarbleStump(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.7f, Sink, s.Range(1.7f, 2.6f));
            var marble = Palette.Hex(0x3A3450);
            k.Prism(s.Static, 8, at + Vector3.up * 0.9f, new Vector3(0.72f, 1.8f, 0.72f), marble);
            k.Prism(s.Static, 8, at + Vector3.up * 0.14f, new Vector3(0.96f, 0.28f, 0.96f), Palette.Hex(0x2A2733));
            k.Prism(s.Static, 8, at + Vector3.up * 0.34f, new Vector3(0.84f, 0.08f, 0.84f), Palette.Hex(0x6B5A2A));
            k.Solid(s.Static, WorldMeshes.Pennant, at + new Vector3(-side * 0.38f, 1.7f, 0), new Vector3(0.5f, 0.6f, 1f), Palette.Hex(0x4A1424), new Vector3(0, side * 90f, 0));
            k.Rock(s.Static, 2, at + new Vector3(0, 1.85f, 0), new Vector3(0.6f, 0.3f, 0.6f), marble);
            k.Halo(s.Static, at + new Vector3(0, 1.2f, -0.4f), 1.4f, t.Accent.WithAlpha(0.1f));
        }

        /// <summary>A rock torn loose and hanging over the water, a crystal grown right through it. Baked: a live one costs a pass for every lantern near it.</summary>
        private void Shard(Segment s, Vector3 at)
        {
            var t = s.Theme;
            var p = Kit.Pivot(s.Static, "Shard", at, new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), 0));
            Kit.Solid(p, WorldMeshes.Rock(s.Pick(WorldMeshes.RockVariants)), Vector3.zero, new Vector3(0.55f, 0.7f, 0.55f), t.Stone);
            Kit.Solid(p, WorldMeshes.Flame, new Vector3(0, -0.34f, 0), new Vector3(0.26f, 0.95f, 0.26f), Color.Lerp(t.AccentAlt, Palette.Night, 0.25f), new Vector3(8f, 0, 0), 0.7f);
        }
    }
}
