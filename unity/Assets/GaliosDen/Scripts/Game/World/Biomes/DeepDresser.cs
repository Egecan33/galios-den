using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 13 and below, after the concept view. A flooded cistern: a dry
    /// causeway of large bevelled slabs between two low curbs runs down the
    /// middle, still dark water fills the bays on both sides with a few
    /// lavender ripples, and thick squared-off violet frames stand over it
    /// every bay. Oversized rusted rings are bolted to the piers, small amber
    /// maintenance lanterns hang low in alternating bays with their
    /// reflections lying on the water, and a carved gate fades into indigo
    /// haze at the far end. Pieces of every biome above have sunk into the
    /// water: a tipped bookshelf, a split coffin, a marble stump, bones,
    /// violet crystal chips. Each floor deeper is darker (see <see cref="BiomeTheme"/>).
    /// </summary>
    internal sealed class DeepDresser : BiomeDresser
    {
        private const float FrameX = 2.5f;
        private const float FrameWidth = 0.9f;
        private const float FrameDepth = 0.9f;
        private const float FrameInner = FrameX - FrameWidth * 0.5f;
        private const float OpeningTop = 6.0f;
        private const float Chamfer = 0.6f;
        private const float CausewayHalf = 1.2f;
        private const float WaterY = -0.28f;
        private const float Sink = -0.18f;

        private static readonly Color[] SunkenBooks =
        {
            Palette.Hex(0x4A2330), Palette.Hex(0x5A4424), Palette.Hex(0x1F4744), Palette.Hex(0x2A2F4A),
        };

        private static readonly Color Ripple = Palette.Hex(0x7774A6);
        private static readonly Color Rust = Palette.Hex(0x93634E);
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
            CarvedGate(still, theme, theme.Stone, theme.StoneLight, theme.StoneDark, GateEyes, GateDoor, GateEyes);
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Still dark water across the whole bay, the dry causeway raised through it.
            var water = Color.Lerp(t.StoneDark, Color.black, 0.3f);
            k.Box(s.Static, new Vector3(0, WaterY - 0.3f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.2f, 0.6f, Length), water);
            Causeway(s);
            Ripples(s);

            // Walls: dark basalt with a course at the water line and a pilaster mid-bay; a flat ceiling high above.
            WallMass(s, OpeningTop + 1.4f, t.StoneDark);
            var basalt = Color.Lerp(t.StoneDark, t.Stone, 0.35f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (WallFace - 0.02f), WaterY + 0.25f, Length * 0.5f), new Vector3(0.24f, 0.6f, Length), basalt);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.12f), 2.4f, 2f), new Vector3(0.44f, 5.4f, 0.7f), basalt);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.14f), 5.1f, 2f), new Vector3(0.56f, 0.2f, 0.84f), t.Stone);
            }

            k.Box(s.Static, new Vector3(0, OpeningTop + 0.75f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.4f, 0.5f, Length + 0.02f), Color.Lerp(t.StoneDark, Color.black, 0.3f));
            Frame(s, 0f);

            // A rusted ring on a pier, and a low amber lantern below it; the side alternates by bay.
            int side0 = (s.Index & 1) == 0 ? -1 : 1;
            RustRing(s, side0, 0f);
            if (s.Variant % 3 == 0) RustRing(s, -side0, 0f);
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
                    BonePile(s, new Vector3(side1 * 2.05f, Sink, s.Range(1.2f, 2.8f)), 1.0f);
                    break;
            }

            if (s.Variant % 4 == 2) Crystals(s, new Vector3(-side1 * 2.15f, WaterY, s.Range(1.0f, 3.0f)), 3, t.AccentAlt);
            if (s.Variant % 5 == 0) Shard(s, new Vector3(side1 * s.Range(2.05f, 2.35f), s.Range(2.4f, 3.2f), s.Range(1.2f, 2.8f)));
        }

        /// <summary>The dry path: large bevelled slabs in running bond on a solid body, a low curb on each edge.</summary>
        private void Causeway(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(0, (WaterY - 0.5f) * 0.5f - 0.1f, Length * 0.5f), new Vector3(CausewayHalf * 2f, 0.3f - WaterY, Length + 0.01f), t.StoneDark);
            const int rows = 3;
            float rowLength = Length / rows;
            for (int r = 0; r < rows; r++)
            {
                bool offset = ((r + s.Index * rows) & 1) == 1;
                float split = offset ? s.Range(-0.6f, -0.35f) : 0f;
                float second = offset ? s.Range(0.35f, 0.6f) : CausewayHalf;
                float[] edges = offset ? new[] { -CausewayHalf, split, second, CausewayHalf } : new[] { -CausewayHalf, 0f, CausewayHalf };
                for (int i = 0; i + 1 < edges.Length; i++)
                {
                    float a = edges[i];
                    float b = edges[i + 1];
                    var tone = Color.Lerp(t.Ground, t.GroundLight, s.Range(0.1f, 0.9f));
                    var centre = new Vector3((a + b) * 0.5f, -0.1f, r * rowLength + rowLength * 0.5f);
                    k.Box(s.Static, centre, new Vector3(b - a - 0.07f, 0.2f, rowLength - 0.07f), tone);
                    k.Box(s.Static, centre + new Vector3(0, 0.1f, 0), new Vector3(b - a - 0.2f, 0.02f, rowLength - 0.2f), Color.Lerp(tone, Color.white, 0.06f));
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (CausewayHalf + 0.08f), 0.0f, Length * 0.5f), new Vector3(0.22f, 0.2f, Length + 0.01f), t.StoneLight);
                k.Box(s.Static, new Vector3(side * (CausewayHalf + 0.1f), (WaterY - 0.1f) * 0.5f - 0.05f, Length * 0.5f), new Vector3(0.24f, 0.4f, Length + 0.01f), t.Stone);
            }
        }

        /// <summary>A few flat lavender rings on the water near the causeway edge.</summary>
        private void Ripples(Segment s)
        {
            var k = Kit;
            int count = 1 + s.Pick(2);
            for (int i = 0; i < count; i++)
            {
                int side = s.Side();
                float size = s.Range(0.5f, 1.0f);
                var at = new Vector3(side * s.Range(1.7f, 2.2f), WaterY + 0.01f, s.Range(0.8f, 3.4f));
                k.Shine(s.Static, WorldMeshes.Annulus(0.86f), at, new Vector3(size, 1f, size), Ripple.WithAlpha(0.32f));
                k.Shine(s.Static, WorldMeshes.Annulus(0.8f), at, new Vector3(size * 0.55f, 1f, size * 0.55f), Ripple.WithAlpha(0.22f));
            }
        }

        /// <summary>A thick squared-off frame over the bay: two piers standing in the water, a lintel, chamfered inner corners.</summary>
        private void Frame(Segment s, float z)
        {
            var t = s.Theme;
            var k = Kit;
            float bottom = WaterY - 0.3f;
            float top = OpeningTop + 0.9f;
            var edge = Color.Lerp(t.Stone, t.StoneLight, 0.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * FrameX;
                k.Box(s.Static, new Vector3(x, (bottom + top) * 0.5f, z), new Vector3(FrameWidth, top - bottom, FrameDepth), t.Stone);
                k.Box(s.Static, new Vector3(x, WaterY + 0.14f, z), new Vector3(FrameWidth + 0.24f, 0.32f, FrameDepth + 0.24f), Color.Lerp(t.Stone, t.StoneDark, 0.35f));
                k.Box(s.Static, new Vector3(x, 4.3f, z), new Vector3(FrameWidth + 0.12f, 0.18f, FrameDepth + 0.12f), edge);
                // A paler bevel down the lane-side front edge.
                k.Box(s.Static, new Vector3(side * (FrameInner + 0.06f), (WaterY + OpeningTop - Chamfer) * 0.5f, z - FrameDepth * 0.5f - 0.01f),
                    new Vector3(0.12f, OpeningTop - Chamfer - WaterY, 0.04f), edge);

                // Chamfer across the inner top corner, its face on the line between the lintel and the pier.
                float c = Chamfer;
                var mid = new Vector3(side * (FrameInner - c * 0.5f), OpeningTop - c * 0.5f, z);
                var normal = new Vector3(side, 1f, 0) / Mathf.Sqrt(2f);
                k.Box(s.Static, mid + normal * 0.25f, new Vector3(c * 1.414f + 0.12f, 0.5f, FrameDepth), t.Stone, new Vector3(0, 0, -side * 45f));
                k.Box(s.Static, mid + normal * 0.01f + new Vector3(0, 0, -FrameDepth * 0.5f - 0.01f), new Vector3(c * 1.414f, 0.12f, 0.04f), edge, new Vector3(0, 0, -side * 45f));
            }

            k.Box(s.Static, new Vector3(0, OpeningTop + 0.45f, z), new Vector3(FrameInner * 2f, 0.9f, FrameDepth), t.Stone);
            k.Box(s.Static, new Vector3(0, OpeningTop + 0.06f, z - FrameDepth * 0.5f - 0.01f), new Vector3((FrameInner - Chamfer) * 2f, 0.12f, 0.04f), edge);
            k.Box(s.Static, new Vector3(0, top - 0.08f, z), new Vector3(FrameX * 2f + FrameWidth + 0.2f, 0.16f, FrameDepth + 0.16f), edge);

            // The piers' reflections: soft pale bands lying on the water in front of them.
            if (k.Muted) return;
            var b = new WorldMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (FrameX - 0.1f);
                b.SoftStroke(new Vector3(x, WaterY + 0.015f, z - 0.5f), new Vector3(x, WaterY + 0.015f, z - 2.2f), 0.7f, Ripple.WithAlpha(0.14f), Vector3.up);
            }

            k.Shine(s.Static, s.Temporary(b.ToMesh("Pier Reflections")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>An oversized rusted ring bolted to the lane face of a pier, one or two links hanging from it.</summary>
        private void RustRing(Segment s, int side, float z)
        {
            var k = Kit;
            float x = side * (FrameInner - 0.06f);
            var bolt = new Vector3(x, 4.0f, z);
            k.Box(s.Static, bolt, new Vector3(0.1f, 0.36f, 0.34f), RustDark);
            k.Ball(s.Static, bolt + new Vector3(-side * 0.06f, 0.08f, 0), Vector3.one * 0.09f, Rust);
            // The ring hangs flat against the stone, facing the lane.
            var ring = bolt + new Vector3(-side * 0.08f, -0.52f, 0);
            k.Ring(s.Static, ring, new Vector3(0.78f, 0.4f, 0.78f), Rust, new Vector3(0, 0, 90f));
            int links = 1 + s.Pick(2);
            for (int i = 0; i < links; i++)
            {
                var euler = (i & 1) == 0 ? new Vector3(90f, 0, 0) : new Vector3(0, 0, 90f);
                k.Ring(s.Static, ring + new Vector3(-side * 0.02f, -0.48f - i * 0.2f, 0), new Vector3(0.18f, 0.5f, 0.28f), RustDark, euler);
            }
        }

        /// <summary>A small amber maintenance lantern low on the pier, its reflection a short soft band on the water.</summary>
        private void Lantern(Segment s, int side, bool lit)
        {
            var t = s.Theme;
            var face = new Vector3(side * FrameInner, 2.75f, -0.3f);
            var glass = WallLantern(s, face, side, LanternMetal, LanternGlass, LanternGlow, 0.36f, 0.85f, 0.8f);
            if (lit)
            {
                var lamp = Kit.Lamp(s.Live, glass + new Vector3(-side * 0.2f, 0, -0.3f), t.Fire, 6.5f, 1.1f);
                s.Motion.Flicker(lamp, 0.12f, s.Phase());
            }

            if (Kit.Muted) return;
            var b = new WorldMeshBuilder();
            float x = side * 1.75f;
            b.SoftStroke(new Vector3(x, WaterY + 0.02f, -0.5f), new Vector3(x, WaterY + 0.02f, -1.7f), 0.22f, LanternGlow.WithAlpha(0.45f), Vector3.up);
            b.SoftStroke(new Vector3(x + side * 0.02f, WaterY + 0.02f, -0.6f), new Vector3(x + side * 0.02f, WaterY + 0.02f, -1.2f), 0.4f, LanternGlow.WithAlpha(0.12f), Vector3.up);
            Kit.Shine(s.Static, s.Temporary(b.ToMesh("Lantern Reflection")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>A cluster of violet crystal chips at the water's edge.</summary>
        private void Crystals(Segment s, Vector3 at, int count, Color color)
        {
            var k = Kit;
            for (int i = 0; i < count; i++)
            {
                float h = i == 0 ? s.Range(0.7f, 1.0f) : s.Range(0.3f, 0.6f);
                float w = h * s.Range(0.3f, 0.4f);
                var p = at + new Vector3(s.Range(-0.25f, 0.25f), -h * 0.1f, s.Range(-0.3f, 0.3f));
                var lean = new Vector3(s.Range(-25f, 25f), s.Range(0f, 360f), s.Range(-25f, 25f));
                // The flame mesh, stretched, is a faceted point: a crystal that catches the light on one side.
                k.Solid(s.Static, WorldMeshes.Flame, p, new Vector3(w, h, w), Color.Lerp(color, Palette.Night, 0.35f), lean, 0.6f);
            }

            k.Halo(s.Static, at + new Vector3(0, 0.6f, -0.3f), 1.5f, color.WithAlpha(0.25f));
        }

        /// <summary>A shelf from the Hex Library, tipped against the wall and half sunk, a few dark books still on it.</summary>
        private void SunkenShelf(Segment s, int side)
        {
            var k = Kit;
            var wood = Palette.Hex(0x2A1C16);
            var p = k.Pivot(s.Static, "Shelf", new Vector3(side * 2.3f, Sink, s.Range(1.2f, 2.8f)), new Vector3(0, 0, side * 14f));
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
            var p = k.Pivot(s.Static, "Coffin", new Vector3(side * 2.15f, Sink, s.Range(1.4f, 2.6f)), new Vector3(0, s.Range(-12f, 12f), side * 6f));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(0, 0.18f, 0), new Vector3(0.8f, 0.36f, 1.9f), Palette.Hex(0x2B2024));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(side * 0.4f, 0.12f, -0.2f), new Vector3(0.84f, 0.06f, 1.9f), Palette.Hex(0x352830), new Vector3(0, 0, -side * 70f));
            k.Box(p, new Vector3(0, 0.365f, 0.1f), new Vector3(0.36f, 0.012f, 1.05f), Color.Lerp(s.Theme.AccentAlt, Color.black, 0.3f), default, 0.8f);
            k.Halo(s.Static, p.localPosition + new Vector3(0, 0.6f, -0.4f), 1.4f, s.Theme.AccentAlt.WithAlpha(0.2f));
        }

        private void MarbleStump(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.2f, Sink, s.Range(1.4f, 2.6f));
            var marble = Palette.Hex(0x1C1A24);
            k.Prism(s.Static, 8, at + Vector3.up * 0.9f, new Vector3(0.72f, 1.8f, 0.72f), marble);
            k.Prism(s.Static, 8, at + Vector3.up * 0.14f, new Vector3(0.96f, 0.28f, 0.96f), Palette.Hex(0x2A2733));
            k.Prism(s.Static, 8, at + Vector3.up * 0.34f, new Vector3(0.84f, 0.08f, 0.84f), Palette.Hex(0x6B5A2A));
            k.Solid(s.Static, WorldMeshes.Pennant, at + new Vector3(-side * 0.38f, 1.7f, 0), new Vector3(0.5f, 0.6f, 1f), Palette.Hex(0x4A1424), new Vector3(0, side * 90f, 0));
            k.Rock(s.Static, 2, at + new Vector3(0, 1.85f, 0), new Vector3(0.6f, 0.3f, 0.6f), marble);
            k.Halo(s.Static, at + new Vector3(0, 1.2f, -0.4f), 1.4f, t.Accent.WithAlpha(0.1f));
        }

        /// <summary>A rock torn loose and floating over the water, a vein of light through it, turning slowly.</summary>
        private void Shard(Segment s, Vector3 at)
        {
            var t = s.Theme;
            var p = Kit.Pivot(s.Live, "Shard", at, new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), 0));
            Kit.LiveSolid(p, WorldMeshes.Rock(s.Pick(WorldMeshes.RockVariants)), Vector3.zero, new Vector3(0.55f, 0.7f, 0.55f), t.Stone);
            Kit.LiveSolid(p, WorldMeshes.Prism(6), new Vector3(0, 0.1f, 0), new Vector3(0.1f, 0.75f, 0.1f), t.AccentAlt, new Vector3(20f, 0, 0), 1.2f);
            s.Motion.Hover(p, 0.15f, 0.7f, s.Phase(), 40f);
        }
    }
}
