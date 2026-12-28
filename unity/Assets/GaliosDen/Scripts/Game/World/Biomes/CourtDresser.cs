using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 10-12, after the concept view. A formal court gallery in indigo
    /// marble: a broad checkerboard floor and a plum runner with narrow gold
    /// edges, slender eight-sided columns with gold bands paired across the lane,
    /// tall arched windows on the left laying the moon's panes across the
    /// floor, forked banners on the left columns, a row of stone knights with
    /// shields on gold-trimmed plinths along the right, and three-candle gold
    /// stands outside the runner. A tall gold-framed door closes the far end,
    /// mostly lost in violet haze.
    /// </summary>
    internal sealed class CourtDresser : BiomeDresser
    {
        private const float ColumnX = 2.74f;
        private const float ColumnWidth = 0.56f;
        private const float ColumnHeight = 6.6f;
        private const float WindowBottom = 2.8f;
        private const float WindowSpring = 5.3f;
        private const float WindowHalf = 0.92f;

        /// <summary>The plane the moonlight passes through: the inner face of the windows' frames.</summary>
        private const float WindowPlane = -WallFace + 0.24f;

        /// <summary>
        /// Where the moon stands, for the toon shader's GdWindows: going one metre back towards the windows, the
        /// light comes from this much further along z and this much higher. Then the windows' plane and one bay.
        /// </summary>
        internal static readonly Vector4 MoonWay = new Vector4(0.34f, 1.9f, WindowPlane, DungeonView.SegmentLength);

        /// <summary>Where the light on the floor thinks the sill is: lower than the real one, so the panes lie long across the tiles and not only on the runner.</summary>
        private const float MoonSill = 1f;

        /// <summary>The windows themselves: the middle of the first bay, half a width, the sill, and where the arch springs.</summary>
        internal static readonly Vector4 Panes = new Vector4(2f, WindowHalf, MoonSill, WindowSpring);

        private static readonly Color StatueStone = Palette.Hex(0x665B80);
        private static readonly Color StatueShade = Palette.Hex(0x4A4062);
        private static readonly Color GlassHigh = Palette.Hex(0xD2CCF6);
        private static readonly Color GlassLow = Palette.Hex(0x8F86CC);
        private static readonly Color Moonlight = Palette.Hex(0xC4C2FF);
        private static readonly Color Gold = Palette.Hex(0xE0A53E);
        private static readonly Color Crimson = Palette.Hex(0xB02556);

        private Mesh _banner;

        public CourtDresser(WorldKit kit) : base(kit)
        {
        }

        public override void Paints(BiomeTheme theme)
        {
            base.Paints(theme);
            WorldSurface.Declare(SurfaceKind.Metal, Gold);
        }

        public override BiomeId Biome => BiomeId.ShadowCourt;

        public override void Release()
        {
            WorldKit.Discard(_banner);
            _banner = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            var cloth = BannerCloth(Color.Lerp(theme.Cloth, Crimson, 0.6f));
            _banner = Kit.Model("Court Banner", root =>
            {
                // A forked banner in soft folds with a gold hem and the house sign on it: a crown over a bar.
                Kit.Solid(root, cloth, Vector3.zero, Vector3.one, Color.white);
                Kit.Box(root, new Vector3(0, -0.86f, -0.1f), new Vector3(0.42f, 0.09f, 0.03f), Gold, default, 0.25f);
                for (int i = -1; i <= 1; i++)
                {
                    Kit.Box(root, new Vector3(i * 0.15f, -0.67f + (i == 0 ? 0.05f : 0f), -0.1f), new Vector3(0.085f, 0.32f, 0.03f), Gold, new Vector3(0, 0, i * -10f), 0.25f);
                }

                Kit.Box(root, new Vector3(0, -1.22f, -0.1f), new Vector3(0.11f, 0.38f, 0.03f), Gold, default, 0.25f);
                Kit.Can(root, new Vector3(0, 0.02f, 0), new Vector3(0.075f, 0.62f, 0.075f), Gold, new Vector3(0, 0, 90f), 0.2f);
                Kit.Ball(root, new Vector3(-0.64f, 0.02f, 0), Vector3.one * 0.13f, Gold, default, 0.2f);
                Kit.Ball(root, new Vector3(0.64f, 0.02f, 0), Vector3.one * 0.13f, Gold, default, 0.2f);
            });
            WorldKit.Discard(cloth);
        }

        /// <summary>
        /// The banner's cloth, one unit wide, facing -z: five hanging folds painted light on the crest and dark in
        /// the hollow, darker under the rod, and a gold hem along the swallowtail.
        /// </summary>
        private static Mesh BannerCloth(Color cloth)
        {
            var b = new WorldMeshBuilder();
            const int across = 10;
            const float hem = 0.09f;
            float[] drop = { 0f, 0.12f, 0.55f, 1f };
            float Foot(float x) => -2.24f + 0.46f * (1f - Mathf.Abs(x) * 2f);
            float Fold(float x) => Mathf.Cos(x * Mathf.PI * 5f);
            Vector3 P(float x, float y) => new Vector3(x, y, -0.025f - 0.012f * Fold(x) * Mathf.Clamp01(-y * 1.5f));
            Color Tone(float x, float y)
            {
                var c = Color.Lerp(cloth, Color.black, 0.36f * (0.5f - 0.5f * Fold(x)));
                c = Color.Lerp(c, Color.white, 0.08f * Mathf.Max(0f, Fold(x)));
                return Color.Lerp(c, Color.black, 0.35f * Mathf.Clamp01(1f + y * 5f));
            }

            for (int i = 0; i < across; i++)
            {
                float x0 = i / (float)across - 0.5f, x1 = (i + 1) / (float)across - 0.5f;
                float f0 = Foot(x0) + hem, f1 = Foot(x1) + hem;
                for (int r = 0; r + 1 < drop.Length; r++)
                {
                    float a0 = f0 * drop[r + 1], a1 = f1 * drop[r + 1], c0 = f0 * drop[r], c1 = f1 * drop[r];
                    b.Quad(P(x0, a0), P(x0, c0), P(x1, c1), P(x1, a1), Tone(x0, a0), Tone(x0, c0), Tone(x1, c1), Tone(x1, a1));
                }

                b.Quad(P(x0, f0 - hem), P(x0, f0), P(x1, f1), P(x1, f1 - hem), Gold);
            }

            return b.ToMesh("Banner Cloth");
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.45f);
            rate = 9f;
            size = 0.05f;
        }

        /// <summary>The double door between the gold jambs.</summary>
        public override void VistaDoor(out Vector3 at, out Vector2 size)
        {
            at = new Vector3(0, 0.1f, -0.17f);
            size = new Vector2(2.0f, 3.6f);
        }

        public override void Vista(Transform still, Transform live, WorldMotion motion, BiomeTheme theme)
        {
            var t = theme;
            var k = Kit;
            var moon = Color.Lerp(t.Accent, Color.white, 0.4f);
            k.Box(still, new Vector3(0, 5f, 1.0f), new Vector3(HalfWidth * 2f + 2f, 12f, 1.2f), t.StoneDark);

            // A tall double door in a gold frame with a pointed head, up two shallow steps.
            for (int i = 0; i < 2; i++)
            {
                k.Box(still, new Vector3(0, 0.08f + i * 0.16f, -1.1f + i * 0.3f), new Vector3(3.4f - i * 0.4f, 0.16f + i * 0.16f, 0.6f), t.StoneLight);
            }

            k.Box(still, new Vector3(0, 2.2f, 0.25f), new Vector3(2.9f, 4.4f, 0.4f), t.Stone);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(still, new Vector3(side * 1.25f, 2.1f, -0.05f), new Vector3(0.18f, 4.2f, 0.2f), t.Trim, default, 0.08f);
                k.Box(still, new Vector3(side * 0.62f, 2.45f, 0.4f), new Vector3(1.15f, 0.28f, 0.2f), t.Trim, new Vector3(0, 0, side * -32f), 0.08f);
                k.Box(still, new Vector3(side * 0.55f, 1.9f, -0.02f), new Vector3(1.0f, 3.6f, 0.08f), Color.Lerp(t.Stone, t.Cloth, 0.25f));
                k.Ball(still, new Vector3(side * 0.18f, 1.9f, -0.08f), Vector3.one * 0.12f, t.Trim, default, 0.1f);

                // Flanking columns, the last pair of the gallery.
                k.Box(still, new Vector3(side * 2.2f, 3.3f, -0.2f), new Vector3(ColumnWidth, 6.6f, ColumnWidth), t.Stone);
                k.Box(still, new Vector3(side * 2.2f, 0.3f, -0.2f), new Vector3(ColumnWidth + 0.16f, 0.12f, ColumnWidth + 0.16f), t.Trim, default, 0.08f);
                k.Box(still, new Vector3(side * 2.2f, 6.4f, -0.2f), new Vector3(ColumnWidth + 0.24f, 0.24f, ColumnWidth + 0.24f), t.Trim, default, 0.08f);
            }

            k.Box(still, new Vector3(0, 4.25f, -0.05f), new Vector3(2.7f, 0.18f, 0.2f), t.Trim, default, 0.08f);
            k.Box(still, new Vector3(0, 1.9f, -0.06f), new Vector3(0.05f, 3.6f, 0.06f), t.Trim, default, 0.08f);
            k.Halo(still, new Vector3(0, 4.6f, -0.6f), 3.4f, moon.WithAlpha(0.1f));
            // The hall ends in pale night air: the farthest thing is the calmest and lightest.
            k.Halo(still, new Vector3(0, 2.6f, -1.4f), 9f, moon.WithAlpha(0.13f));
            k.Pool(still, new Vector3(0, 0, -2.2f), 4f, moon.WithAlpha(0.12f));
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: a broad checker of indigo marble, a plum runner with narrow gold edges.
            Bed(s, t.Grout);
            Tiles(s, 1f, t.Ground, t.GroundLight, 0.025f);
            Runner(s, 1.0f, Color.Lerp(t.Cloth, Color.black, 0.08f), Gold, 0.08f);
            WallShadows(s, 0.5f, 1.2f);

            // Walls: a marble dado, gold trim lines, panels; columns paired across the lane.
            WallMass(s, ColumnHeight + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (WallFace + 0.05f), 0.55f, Length * 0.5f), new Vector3(0.3f, 1.1f, Length), t.Stone);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.1f), 1.12f, Length * 0.5f), new Vector3(0.06f, 0.06f, Length), Gold, default, 0.2f);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 2.6f, Length * 0.5f), new Vector3(0.06f, 0.05f, Length), Gold, default, 0.12f);
                k.Box(s.Static, new Vector3(side * WallFace, (2.6f + ColumnHeight) * 0.5f, Length * 0.5f), new Vector3(0.12f, ColumnHeight - 2.6f, Length), t.Stone);
                Column(s, side * ColumnX, 0f);
            }

            // Left: a tall window every bay with the moon on the floor under it, a forked banner on every second column.
            Window(s, 2f);
            MoonBeam(s, 2f);
            if ((s.Index & 1) == 1) Banner(s, -1, -0.42f, 5.65f, 0.86f);

            // Right: a stone knight on a plinth in each bay, now and then a banner on the wall instead.
            if (s.Variant % 4 == 3) Banner(s, 1, 2f, 5.0f);
            else Statue(s, 1, 2f);

            // Three-candle stands outside the runner every other bay; only some carry real light.
            if ((s.Index & 1) == 0) Candelabra(s, new Vector3(-1.78f, 0, 1.1f), s.Index % 4 == 0);

            // Cross beams high above, lost in the dark.
            k.Box(s.Static, new Vector3(0, ColumnHeight + 0.4f, 0f), new Vector3(HalfWidth * 2f + 0.6f, 0.5f, 0.6f), t.StoneDark);
            k.Box(s.Static, new Vector3(0, ColumnHeight + 0.4f, 2f), new Vector3(HalfWidth * 2f + 0.6f, 0.3f, 0.3f), t.StoneDark);
        }

        /// <summary>A slender eight-sided marble column: a stepped foot, gold bands at the foot and at hand height, a gold capital.</summary>
        private void Column(Segment s, float x, float z)
        {
            var t = s.Theme;
            var k = Kit;
            void Drum(float y, float height, float width, Color color, float emission = 0f) =>
                k.Prism(s.Static, 8, new Vector3(x, y, z), new Vector3(width, height, width), color, default, emission);
            Drum(ColumnHeight * 0.5f, ColumnHeight, ColumnWidth, t.Stone);
            Drum(0.14f, 0.28f, ColumnWidth + 0.34f, t.StoneLight);
            Drum(0.33f, 0.1f, ColumnWidth + 0.24f, Color.Lerp(t.StoneLight, Color.white, 0.08f));
            Drum(0.43f, 0.1f, ColumnWidth + 0.16f, Gold, 0.15f);
            Drum(1.34f, 0.1f, ColumnWidth + 0.09f, Gold, 0.15f);
            Drum(ColumnHeight - 0.62f, 0.2f, ColumnWidth + 0.12f, t.StoneLight);
            Drum(ColumnHeight - 0.47f, 0.1f, ColumnWidth + 0.2f, Color.Lerp(Gold, Color.black, 0.3f), 0.1f);
            Drum(ColumnHeight - 0.24f, 0.36f, ColumnWidth + 0.32f, Gold, 0.22f);
            FootShadow(s, s.Static, new Vector3(x, 0, z), ColumnWidth + 0.2f, ColumnWidth + 0.2f, 0.6f, 0.5f);
        }

        /// <summary>
        /// A tall arched window on the left wall: pale glass, brightest at the top, behind stone bars, in a deep
        /// frame whose edge catches the moon.
        /// </summary>
        private void Window(Segment s, float z)
        {
            var t = s.Theme;
            var k = Kit;
            const float glassX = -WallFace + 0.12f, frameX = -WallFace + 0.24f, band = 0.17f;
            const int arc = 8;
            if (!k.Muted)
            {
                var glass = new WorldMeshBuilder();
                var frame = new WorldMeshBuilder();
                float top = WindowSpring + WindowHalf;
                Color Pane(float y) => Color.Lerp(GlassLow, GlassHigh, Mathf.Pow(Mathf.InverseLerp(WindowBottom, top, y), 0.7f));
                Vector3 G(float dz, float y) => new Vector3(glassX, y, z + dz);
                Vector3 F(float dz, float y) => new Vector3(frameX, y, z + dz);
                var face = Color.Lerp(t.StoneLight, Color.white, 0.06f);
                var lit = Color.Lerp(t.StoneLight, Moonlight, 0.45f);
                // Seen from the lane (+x) the winding runs up the far side and down the near one.
                for (int r = 0; r < 3; r++)
                {
                    float y0 = Mathf.Lerp(WindowBottom, WindowSpring, r / 3f), y1 = Mathf.Lerp(WindowBottom, WindowSpring, (r + 1) / 3f);
                    glass.Quad(G(-WindowHalf, y0), G(-WindowHalf, y1), G(WindowHalf, y1), G(WindowHalf, y0), Pane(y0), Pane(y1), Pane(y1), Pane(y0));
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    float a = side * WindowHalf, c = side * (WindowHalf + band);
                    Upright(frame, F(a, WindowBottom), F(a, WindowSpring), F(c, WindowSpring), F(c, WindowBottom), face, Vector3.right);
                    Upright(frame, G(a, WindowBottom), G(a, WindowSpring), F(a, WindowSpring), F(a, WindowBottom), lit, Vector3.back * side);
                }

                var centre = G(0, WindowSpring);
                for (int i = 0; i < arc; i++)
                {
                    float a0 = Mathf.PI * i / arc, a1 = Mathf.PI * (i + 1) / arc;
                    var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                    var g0 = G(d0.x * WindowHalf, WindowSpring + d0.y * WindowHalf);
                    var g1 = G(d1.x * WindowHalf, WindowSpring + d1.y * WindowHalf);
                    glass.TriangleOut(centre, g0, g1, centre + Vector3.left, Pane(WindowSpring + (d0.y + d1.y) * 0.5f * WindowHalf));
                    float o = WindowHalf + band;
                    var f0 = F(d0.x * WindowHalf, WindowSpring + d0.y * WindowHalf);
                    var f1 = F(d1.x * WindowHalf, WindowSpring + d1.y * WindowHalf);
                    Upright(frame, f0, F(d0.x * o, WindowSpring + d0.y * o), F(d1.x * o, WindowSpring + d1.y * o), f1, face, Vector3.right);
                    Upright(frame, g0, f0, f1, g1, lit, new Vector3(0, -(d0.y + d1.y), -(d0.x + d1.x)));
                }

                k.Solid(s.Static, s.Temporary(glass.ToMesh("Court Glass")), Vector3.zero, Vector3.one, Color.white, default, 0.85f);
                k.Solid(s.Static, s.Temporary(frame.ToMesh("Court Window")), Vector3.zero, Vector3.one, Color.white);
            }

            // Stone bars across the glass, the ledge under it.
            var bar = Color.Lerp(t.Stone, t.StoneLight, 0.6f);
            k.Box(s.Static, new Vector3(glassX + 0.03f, (WindowBottom + WindowSpring + WindowHalf) * 0.5f, z), new Vector3(0.07f, WindowSpring + WindowHalf - WindowBottom, 0.08f), bar);
            for (int i = 0; i < 3; i++)
            {
                k.Box(s.Static, new Vector3(glassX + 0.026f, WindowBottom + 0.84f + i * 0.84f, z), new Vector3(0.06f, 0.07f, WindowHalf * 2f), bar);
            }

            k.Box(s.Static, new Vector3(-WallFace + 0.2f, WindowBottom - 0.07f, z), new Vector3(0.42f, 0.15f, WindowHalf * 2f + 0.55f), Color.Lerp(t.StoneLight, Moonlight, 0.2f));
            k.Box(s.Static, new Vector3(-WallFace + 0.16f, WindowBottom - 0.2f, z), new Vector3(0.3f, 0.12f, WindowHalf * 2f + 0.35f), t.Stone);
            // The glass blooms on the stone around it.
            k.Shine(s.Static, MeshFactory.Quad, new Vector3(-WallFace + 0.32f, 4.5f, z), new Vector3(3.4f, 5.4f, 1f), Moonlight.WithAlpha(0.16f), new Vector3(0, -90f, 0));
        }

        /// <summary>A quad turned to face <paramref name="towards"/>.</summary>
        private static void Upright(WorldMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color color, Vector3 towards)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), towards) < 0f) b.Quad(p0, p3, p2, p1, color);
            else b.Quad(p0, p1, p2, p3, color);
        }

        /// <summary>
        /// The beam under a window. The shader lays the panes themselves on the floor, the runner and whoever
        /// stands there; this is only the lit air between: upright sheets along the moon's way, bright at the
        /// glass, gone near the floor, soft at both sides.
        /// </summary>
        private void MoonBeam(Segment s, float z)
        {
            var k = Kit;
            if (k.Muted) return;
            var b = new WorldMeshBuilder();
            const int sheets = 5, steps = 5;
            float top = WindowSpring + WindowHalf * 0.7f, height = top - WindowBottom;
            // Along the way the light has gone so far down to the floor, from the middle of the window.
            float reach = (WindowBottom + height * 0.5f) / MoonWay.y;
            float[] across = { 0f, 0.22f, 0.78f, 1f };
            float[] strength = { 0f, 1f, 1f, 0f };
            for (int i = 0; i < sheets; i++)
            {
                float dz = ((i + 0.5f) / sheets - 0.5f) * WindowHalf * 1.8f;
                for (int n = 0; n < steps; n++)
                {
                    float r0 = reach * n / steps, r1 = reach * (n + 1) / steps;
                    float a0 = Mathf.Pow(1f - n / (float)steps, 1.4f), a1 = Mathf.Pow(1f - (n + 1) / (float)steps, 1.4f);
                    for (int j = 0; j + 1 < across.Length; j++)
                    {
                        b.Quad(At(r0, across[j]), At(r0, across[j + 1]), At(r1, across[j + 1]), At(r1, across[j]),
                            Color.white.WithAlpha(a0 * strength[j]), Color.white.WithAlpha(a0 * strength[j + 1]), Color.white.WithAlpha(a1 * strength[j + 1]), Color.white.WithAlpha(a1 * strength[j]));
                    }
                }

                Vector3 At(float r, float v) => new Vector3(WindowPlane + r, WindowBottom + height * v - MoonWay.y * r, z + dz - MoonWay.x * r);
            }

            k.Shine(s.Static, s.Temporary(b.ToMesh("Moon Beam")), Vector3.zero, Vector3.one, Moonlight.WithAlpha(0.085f));

            // Polished stone gives a little of the night back on the far side of the runner.
            k.Shine(s.Static, MeshFactory.Quad, new Vector3(1.95f, 0.02f, z + 0.3f), new Vector3(1.3f, 3.2f, 1f), Moonlight.WithAlpha(0.12f), new Vector3(90f, 0, 0));
        }

        /// <summary>A stone knight with a faceted helm and one shield on a gold-trimmed square plinth, sword point down.</summary>
        private void Statue(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.1f), 2.4f, z), new Vector3(0.3f, 4.8f, 1.6f), t.StoneDark);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 4.85f, z), new Vector3(0.4f, 0.2f, 1.8f), t.StoneLight);
            var p = k.Pivot(s.Static, "Statue", new Vector3(side * 2.35f, 0, z), new Vector3(0, side > 0 ? -90f : 90f, 0));
            k.Box(p, new Vector3(0, 0.45f, 0), new Vector3(0.95f, 0.9f, 0.95f), t.StoneLight);
            k.Box(p, new Vector3(0, 0.93f, 0), new Vector3(1.05f, 0.08f, 1.05f), Gold, default, 0.12f);
            k.Box(p, new Vector3(0, 0.05f, 0), new Vector3(1.05f, 0.1f, 1.05f), Gold, default, 0.12f);
            FootShadow(s, p, Vector3.zero, 1.05f, 1.05f, 0.6f, 0.45f);
            var body = k.Pivot(p, "Knight", new Vector3(0, 0.97f, 0));
            k.Box(body, new Vector3(-0.16f, 0.4f, 0), new Vector3(0.2f, 0.8f, 0.24f), StatueShade);
            k.Box(body, new Vector3(0.16f, 0.4f, 0), new Vector3(0.2f, 0.8f, 0.24f), StatueShade);
            k.Pill(body, new Vector3(0, 1.2f, 0), new Vector3(0.62f, 0.5f, 0.42f), StatueStone);
            k.Ball(body, new Vector3(-0.36f, 1.5f, 0), Vector3.one * 0.3f, StatueStone);
            k.Ball(body, new Vector3(0.36f, 1.5f, 0), Vector3.one * 0.3f, StatueStone);
            // Faceted helm rising to a point, with a dark visor slit.
            k.Prism(body, 6, new Vector3(0, 1.88f, 0), new Vector3(0.4f, 0.4f, 0.4f), StatueStone, new Vector3(0, 30f, 0));
            k.Cone(body, new Vector3(0, 2.2f, 0), new Vector3(0.4f, 0.34f, 0.4f), StatueStone);
            k.Box(body, new Vector3(0, 1.88f, -0.19f), new Vector3(0.24f, 0.05f, 0.04f), StatueShade);
            // One kite shield on the off arm, the sword planted in front.
            k.Prism(body, 6, new Vector3(0.44f, 1.1f, -0.16f), new Vector3(0.5f, 0.06f, 0.68f), StatueShade, new Vector3(90f, 0, 0));
            k.Prism(body, 6, new Vector3(0.44f, 1.1f, -0.2f), new Vector3(0.36f, 0.03f, 0.52f), StatueStone, new Vector3(90f, 0, 0));
            k.Box(body, new Vector3(-0.05f, 0.55f, -0.36f), new Vector3(0.1f, 1.0f, 0.04f), Color.Lerp(StatueStone, Color.white, 0.12f));
            k.Box(body, new Vector3(-0.05f, 1.08f, -0.36f), new Vector3(0.44f, 0.07f, 0.08f), StatueShade);
            k.Ball(body, new Vector3(-0.05f, 1.2f, -0.36f), new Vector3(0.2f, 0.14f, 0.16f), StatueStone);
            k.Box(body, new Vector3(0, 1.1f, 0.18f), new Vector3(0.6f, 1.1f, 0.06f), StatueShade, new Vector3(-8f, 0, 0));
            k.Halo(s.Static, new Vector3(side * 2.2f, 2.2f, z - 0.3f), 2.4f, t.Accent.WithAlpha(0.07f));
        }

        /// <summary>A forked banner on a gold rod, stirring in a draught. Lives outside the bake so it can move.</summary>
        private void Banner(Segment s, int side, float z, float top, float scale = 1f)
        {
            if (_banner == null) return;
            // On a wall it lies flat; on a column it hangs in front and turns to whoever comes down the hall.
            bool column = z < 1f;
            float x = side * (column ? ColumnX - 0.3f : WallFace - 0.1f);
            var hang = Kit.Pivot(s.Live, "Banner", new Vector3(x, top, z), new Vector3(0, side * (column ? 32f : 90f), 0));
            Kit.Instance(hang, _banner, Vector3.zero, Vector3.zero, new Vector3(scale, scale * 1.15f, 1f));
            s.Motion.Sway(hang, Vector3.right, 3.5f, 0.8f, s.Phase());
        }

        /// <summary>A tall gold stand with three candles. Only some stands carry a real light.</summary>
        private void Candelabra(Segment s, Vector3 at, bool lit)
        {
            var t = s.Theme;
            var k = Kit;
            k.Can(s.Static, at + Vector3.up * 0.05f, new Vector3(0.45f, 0.05f, 0.45f), Gold, default, 0.15f);
            k.Can(s.Static, at + Vector3.up * 0.95f, new Vector3(0.07f, 0.9f, 0.07f), Gold, default, 0.15f);
            k.Box(s.Static, at + Vector3.up * 1.82f, new Vector3(0.7f, 0.05f, 0.05f), Gold, default, 0.15f);
            Light light = lit ? k.Lamp(s.Live, at + new Vector3(0.4f, 2.2f, -0.2f), t.Fire, 5.5f, 1.0f) : null;
            for (int i = -1; i <= 1; i++)
            {
                var cup = at + new Vector3(i * 0.33f, 1.86f + (i == 0 ? 0.12f : 0f), 0);
                if (i == 0) k.Box(s.Static, at + Vector3.up * 1.92f, new Vector3(0.05f, 0.16f, 0.05f), Gold, default, 0.15f);
                k.Can(s.Static, cup + Vector3.up * 0.13f, new Vector3(0.08f, 0.11f, 0.08f), Wax);
                Flame(s, s.Live, cup + Vector3.up * 0.25f, 0.2f, t.Fire, t.FireCore, i == 0 ? light : null);
            }

            k.Halo(s.Static, at + new Vector3(0, 2.1f, -0.2f), 1.5f, t.Fire.WithAlpha(0.22f));
            FloorPool(s.Static, at, 1.0f, 1.15f, t.Fire, 0.3f);
            FootShadow(s, s.Static, at, 0.34f, 0.34f, 0.55f, 0.22f);
            // The three flames once more, long and faint in the polished floor.
            k.Shine(s.Static, MeshFactory.Quad, at + new Vector3(0, 0.03f, -1.0f), new Vector3(0.8f, 2.4f, 1f), t.Fire.WithAlpha(0.16f), new Vector3(90f, 0, 0));
        }
    }
}
