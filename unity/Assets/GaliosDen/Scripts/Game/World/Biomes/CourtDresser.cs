using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 10-12, after the concept view. A formal court gallery in indigo
    /// marble: a broad checkerboard floor and a plum runner with narrow gold
    /// edges, square columns with gold collars paired across the lane, tall
    /// window strips on the left laying pale bands of moonlight across the
    /// floor, forked banners on the left columns, a row of stone knights with
    /// shields on gold-trimmed plinths along the right, and three-candle gold
    /// stands outside the runner. A tall gold-framed door closes the far end,
    /// mostly lost in violet haze.
    /// </summary>
    internal sealed class CourtDresser : BiomeDresser
    {
        private const float ColumnX = 2.72f;
        private const float ColumnWidth = 0.7f;
        private const float ColumnHeight = 6.6f;
        private const float WindowBottom = 2.8f;
        private const float WindowTop = 6.3f;
        private const float WindowWidth = 1.1f;

        private static readonly Color StatueStone = Palette.Hex(0x665B80);
        private static readonly Color StatueShade = Palette.Hex(0x4A4062);
        private static readonly Color Glass = Palette.Hex(0xBDB4E6);

        private Mesh _banner;

        public CourtDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.ShadowCourt;

        public override void Release()
        {
            WorldKit.Discard(_banner);
            _banner = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            _banner = Kit.Model("Court Banner", root =>
            {
                // A forked banner with one gold crown on it, so the aisle reads at phone size.
                Kit.Solid(root, WorldMeshes.Pennant, new Vector3(0, -0.08f, 0), new Vector3(1f, 1.4f, 1f), theme.Cloth);
                Kit.Solid(root, WorldMeshes.Pennant, new Vector3(0, -0.08f, -0.012f), new Vector3(0.82f, 1.3f, 0.6f), Color.Lerp(theme.Cloth, Color.black, 0.25f));
                Kit.Box(root, new Vector3(0, -0.86f, -0.05f), new Vector3(0.44f, 0.08f, 0.02f), theme.Trim, default, 0.3f);
                for (int i = -1; i <= 1; i++)
                {
                    Kit.Box(root, new Vector3(i * 0.16f, -0.7f + (i == 0 ? 0.05f : 0f), -0.05f), new Vector3(0.08f, 0.26f, 0.02f), theme.Trim, new Vector3(0, 0, i * -12f), 0.3f);
                }

                Kit.Box(root, new Vector3(0, 0.02f, 0), new Vector3(1.25f, 0.07f, 0.07f), theme.Trim, default, 0.2f);
                Kit.Ball(root, new Vector3(-0.66f, 0.02f, 0), Vector3.one * 0.12f, theme.Trim, default, 0.2f);
                Kit.Ball(root, new Vector3(0.66f, 0.02f, 0), Vector3.one * 0.12f, theme.Trim, default, 0.2f);
            });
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
            k.Pool(still, new Vector3(0, 0, -2.2f), 4f, moon.WithAlpha(0.12f));
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: a broad checker of indigo marble, a plum runner with narrow gold edges.
            Bed(s, t.Grout);
            Tiles(s, 1f, t.Ground, t.GroundLight, 0.025f);
            Runner(s, 1.0f, t.Cloth, t.Trim, 0.07f);
            WallShadows(s, 0.5f, 1.2f);

            // Walls: a marble dado, gold trim lines, panels; columns paired across the lane.
            WallMass(s, ColumnHeight + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (WallFace + 0.05f), 0.55f, Length * 0.5f), new Vector3(0.3f, 1.1f, Length), t.Stone);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.1f), 1.12f, Length * 0.5f), new Vector3(0.06f, 0.06f, Length), t.Trim, default, 0.3f);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 2.6f, Length * 0.5f), new Vector3(0.06f, 0.05f, Length), t.Trim, default, 0.2f);
                k.Box(s.Static, new Vector3(side * WallFace, (2.6f + ColumnHeight) * 0.5f, Length * 0.5f), new Vector3(0.12f, ColumnHeight - 2.6f, Length), t.Stone);
                Column(s, side * ColumnX, 0f);
            }

            // Left: a tall window strip every bay, a forked banner on the column, moonlight on the floor.
            Window(s, -1, 2f);
            MoonBand(s, 2f);
            Banner(s, -1, 0.45f, 5.7f, 0.72f);

            // Right: a stone knight on a plinth in each bay, now and then a banner on the wall instead.
            if (s.Variant % 4 == 3) Banner(s, 1, 2f, 5.0f);
            else Statue(s, 1, 2f);

            // Three-candle stands outside the runner every other bay; only some carry real light.
            if ((s.Index & 1) == 0) Candelabra(s, new Vector3(-1.78f, 0, 1.1f), s.Index % 4 == 0);

            // Cross beams high above, lost in the dark.
            k.Box(s.Static, new Vector3(0, ColumnHeight + 0.4f, 0f), new Vector3(HalfWidth * 2f + 0.6f, 0.5f, 0.6f), t.StoneDark);
            k.Box(s.Static, new Vector3(0, ColumnHeight + 0.4f, 2f), new Vector3(HalfWidth * 2f + 0.6f, 0.3f, 0.3f), t.StoneDark);
        }

        /// <summary>A square indigo marble column with a gold collar at the base and a gold capital.</summary>
        private void Column(Segment s, float x, float z)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(x, ColumnHeight * 0.5f, z), new Vector3(ColumnWidth, ColumnHeight, ColumnWidth), t.Stone);
            k.Box(s.Static, new Vector3(x, 0.15f, z), new Vector3(ColumnWidth + 0.26f, 0.3f, ColumnWidth + 0.26f), t.StoneLight);
            k.Box(s.Static, new Vector3(x, 0.36f, z), new Vector3(ColumnWidth + 0.14f, 0.1f, ColumnWidth + 0.14f), t.Trim, default, 0.25f);
            k.Box(s.Static, new Vector3(x, 1.3f, z), new Vector3(ColumnWidth + 0.06f, 0.07f, ColumnWidth + 0.06f), t.Trim, default, 0.25f);
            k.Box(s.Static, new Vector3(x, ColumnHeight - 0.15f, z), new Vector3(ColumnWidth + 0.28f, 0.3f, ColumnWidth + 0.28f), t.Trim, default, 0.2f);
            k.Box(s.Static, new Vector3(x, ColumnHeight - 0.42f, z), new Vector3(ColumnWidth + 0.12f, 0.22f, ColumnWidth + 0.12f), t.StoneLight);
        }

        /// <summary>A tall window strip of pale glass, mullioned, glowing with the moon outside.</summary>
        private void Window(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            float x = side * (WallFace - 0.1f);
            float mid = (WindowBottom + WindowTop) * 0.5f;
            float height = WindowTop - WindowBottom;
            k.Box(s.Static, new Vector3(x, mid, z), new Vector3(0.05f, height, WindowWidth), Glass, default, 1.2f);
            // Pointed head: two leaning slabs of wall closing over the glass.
            for (int i = -1; i <= 1; i += 2)
            {
                k.Box(s.Static, new Vector3(x - side * 0.02f, WindowTop + 0.05f, z + i * 0.38f), new Vector3(0.1f, 1.0f, 0.62f), t.Stone, new Vector3(i * -32f, 0, 0));
            }

            k.Box(s.Static, new Vector3(x - side * 0.04f, mid - 0.2f, z), new Vector3(0.06f, height - 0.2f, 0.07f), t.StoneDark);
            for (int i = 0; i < 3; i++)
            {
                k.Box(s.Static, new Vector3(x - side * 0.04f, WindowBottom + 0.9f + i * 0.9f, z), new Vector3(0.06f, 0.06f, WindowWidth), t.StoneDark);
            }

            k.Box(s.Static, new Vector3(x - side * 0.1f, WindowBottom - 0.06f, z), new Vector3(0.3f, 0.14f, WindowWidth + 0.3f), t.StoneLight);
            k.Halo(s.Static, new Vector3(x - side * 0.3f, mid, z - 0.4f), 2.8f, t.Accent.WithAlpha(0.12f));
        }

        /// <summary>A pale band of moonlight laid across the floor from the window, with a faint beam above it.</summary>
        private void MoonBand(Segment s, float z)
        {
            var t = s.Theme;
            var k = Kit;
            var moon = Color.Lerp(t.Accent, Color.white, 0.5f);
            var landing = new Vector3(-1.25f, 0.035f, z + 0.35f);
            k.Shine(s.Static, MeshFactory.Quad, landing, new Vector3(2.9f, 0.95f, 1f), moon.WithAlpha(0.3f), new Vector3(90f, -14f, 0));
            var window = new Vector3(-WallFace + 0.1f, (WindowBottom + WindowTop) * 0.5f, z);
            var along = window - landing;
            float angle = Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg;
            k.Shine(s.Static, WorldMeshes.Shaft, landing, new Vector3(1.4f, along.magnitude, 1f), moon.WithAlpha(0.12f), new Vector3(0, 0, angle));
        }

        /// <summary>A stone knight with a faceted helm and one shield on a gold-trimmed square plinth, sword point down.</summary>
        private void Statue(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.1f), 2.4f, z), new Vector3(0.3f, 4.8f, 1.6f), t.StoneDark);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 4.85f, z), new Vector3(0.4f, 0.2f, 1.8f), t.Trim, default, 0.2f);
            var p = k.Pivot(s.Static, "Statue", new Vector3(side * 2.35f, 0, z), new Vector3(0, side > 0 ? -90f : 90f, 0));
            k.Box(p, new Vector3(0, 0.45f, 0), new Vector3(0.95f, 0.9f, 0.95f), t.StoneLight);
            k.Box(p, new Vector3(0, 0.93f, 0), new Vector3(1.05f, 0.08f, 1.05f), t.Trim, default, 0.2f);
            k.Box(p, new Vector3(0, 0.05f, 0), new Vector3(1.05f, 0.1f, 1.05f), t.Trim, default, 0.2f);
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
            float x = side * (WallFace - 0.08f);
            if (z < 1f) x = side * (ColumnX - ColumnWidth * 0.5f - 0.08f);
            var hang = Kit.Pivot(s.Live, "Banner", new Vector3(x, top, z), new Vector3(0, side > 0 ? 90f : -90f, 0));
            Kit.Instance(hang, _banner, Vector3.zero, Vector3.zero, new Vector3(scale, scale * 1.25f, 1f));
            s.Motion.Sway(hang, Vector3.right, 3.5f, 0.8f, s.Phase());
        }

        /// <summary>A tall gold stand with three candles. Only some stands carry a real light.</summary>
        private void Candelabra(Segment s, Vector3 at, bool lit)
        {
            var t = s.Theme;
            var k = Kit;
            k.Can(s.Static, at + Vector3.up * 0.05f, new Vector3(0.45f, 0.05f, 0.45f), t.Trim, default, 0.2f);
            k.Can(s.Static, at + Vector3.up * 0.95f, new Vector3(0.07f, 0.9f, 0.07f), t.Trim, default, 0.2f);
            k.Box(s.Static, at + Vector3.up * 1.82f, new Vector3(0.7f, 0.05f, 0.05f), t.Trim, default, 0.2f);
            Light light = lit ? k.Lamp(s.Live, at + new Vector3(0.4f, 2.2f, -0.2f), t.Fire, 5.5f, 1.0f) : null;
            for (int i = -1; i <= 1; i++)
            {
                var cup = at + new Vector3(i * 0.33f, 1.86f + (i == 0 ? 0.12f : 0f), 0);
                if (i == 0) k.Box(s.Static, at + Vector3.up * 1.92f, new Vector3(0.05f, 0.16f, 0.05f), t.Trim, default, 0.2f);
                k.Can(s.Static, cup + Vector3.up * 0.13f, new Vector3(0.08f, 0.11f, 0.08f), Wax);
                Flame(s, s.Live, cup + Vector3.up * 0.25f, 0.2f, t.Fire, t.FireCore, i == 0 ? light : null);
            }

            k.Halo(s.Static, at + new Vector3(0, 2.1f, -0.2f), 1.5f, t.Fire.WithAlpha(0.22f));
            k.Pool(s.Static, at, 2.0f, t.Fire.WithAlpha(0.12f));
            k.Shadow(s.Static, at, 0.9f, 0.5f);
        }
    }
}
