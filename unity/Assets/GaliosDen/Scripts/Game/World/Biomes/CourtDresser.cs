using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 10-12. A throne-room gallery in black marble: a polished
    /// checkerboard floor and a red carpet, tall octagonal columns with gold
    /// capitals, red banners stirring on the walls, stone knights in alcoves,
    /// and moonlight falling in shafts from tall windows on the left.
    /// </summary>
    internal sealed class CourtDresser : BiomeDresser
    {
        private const float ColumnX = 2.72f;
        private const float ColumnHeight = 6.6f;
        private const float WindowBottom = 3.0f;
        private const float WindowTop = 6.3f;
        private const float WindowWidth = 1.3f;

        private static readonly Color StatueStone = Palette.Hex(0x666B80);
        private static readonly Color StatueShade = Palette.Hex(0x474B5C);
        private static readonly Color Glass = Palette.Hex(0x9DB8FF);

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
                Kit.Solid(root, WorldMeshes.Pennant, new Vector3(0, -0.08f, 0), new Vector3(1f, 1.4f, 1f), theme.Cloth);
                Kit.Solid(root, WorldMeshes.Pennant, new Vector3(0, -0.08f, -0.012f), new Vector3(0.82f, 1.3f, 0.6f), Color.Lerp(theme.Cloth, Color.black, 0.25f));
                // A gold crown over a gold bar: the court's arms.
                Kit.Box(root, new Vector3(0, -0.75f, -0.05f), new Vector3(0.42f, 0.08f, 0.02f), theme.Trim, default, 0.3f);
                for (int i = -1; i <= 1; i++)
                {
                    Kit.Box(root, new Vector3(i * 0.15f, -0.6f + (i == 0 ? 0.04f : 0f), -0.05f), new Vector3(0.07f, 0.24f, 0.02f), theme.Trim, new Vector3(0, 0, i * -12f), 0.3f);
                }

                Kit.Box(root, new Vector3(0, -1.1f, -0.05f), new Vector3(0.06f, 0.3f, 0.02f), theme.Trim, default, 0.3f);
                Kit.Box(root, new Vector3(0, 0.02f, 0), new Vector3(1.25f, 0.07f, 0.07f), theme.Trim, default, 0.2f);
                Kit.Ball(root, new Vector3(-0.66f, 0.02f, 0), Vector3.one * 0.12f, theme.Trim, default, 0.2f);
                Kit.Ball(root, new Vector3(0.66f, 0.02f, 0), Vector3.one * 0.12f, theme.Trim, default, 0.2f);
            });
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.5f);
            rate = 11f;
            size = 0.05f;
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: black and charcoal marble, a red carpet with gold borders.
            Bed(s, t.Grout);
            Tiles(s, 1f, t.Ground, t.GroundLight, 0.025f);
            Runner(s, 1.0f, t.Cloth, t.Trim, 0.09f);
            WallShadows(s, 0.5f, 1.2f);

            // Walls: a marble dado, gold trim lines, panels; windows on the left.
            WallMass(s, ColumnHeight + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (WallFace + 0.05f), 0.55f, Length * 0.5f), new Vector3(0.3f, 1.1f, Length), t.Stone);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.1f), 1.12f, Length * 0.5f), new Vector3(0.06f, 0.06f, Length), t.Trim, default, 0.3f);
                k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 2.6f, Length * 0.5f), new Vector3(0.06f, 0.05f, Length), t.Trim, default, 0.2f);
                k.Box(s.Static, new Vector3(side * WallFace, (2.6f + ColumnHeight) * 0.5f, Length * 0.5f), new Vector3(0.12f, ColumnHeight - 2.6f, Length), t.Stone);
                Column(s, side * ColumnX, 0f);
            }

            Window(s, -1, 2f);
            Shaft(s);

            // The right wall: a stone knight in an alcove, or a banner.
            if (s.Variant % 2 == 0) Statue(s, 1, 2f);
            else Banner(s, 1, 2f, 4.9f);

            // Banners on the columns, every other segment.
            if (s.Variant % 2 == 1) Banner(s, -1, 0.45f, 5.6f, 0.7f);

            if (s.Variant % 3 == 1) Candelabra(s, new Vector3(-1.9f, 0, s.Range(0.9f, 1.3f)));

            // Cross beams high above, lost in the dark.
            k.Box(s.Static, new Vector3(0, ColumnHeight + 0.4f, 0f), new Vector3(HalfWidth * 2f + 0.6f, 0.5f, 0.6f), t.StoneDark);
        }

        /// <summary>An octagonal black marble column with a gold base, collar and capital.</summary>
        private void Column(Segment s, float x, float z)
        {
            var t = s.Theme;
            var k = Kit;
            k.Prism(s.Static, 8, new Vector3(x, ColumnHeight * 0.5f, z), new Vector3(0.72f, ColumnHeight, 0.72f), t.Stone);
            k.Prism(s.Static, 8, new Vector3(x, 0.14f, z), new Vector3(0.96f, 0.28f, 0.96f), t.StoneLight);
            k.Prism(s.Static, 8, new Vector3(x, 0.34f, z), new Vector3(0.84f, 0.1f, 0.84f), t.Trim, default, 0.25f);
            k.Prism(s.Static, 8, new Vector3(x, 1.3f, z), new Vector3(0.78f, 0.07f, 0.78f), t.Trim, default, 0.25f);
            k.Prism(s.Static, 8, new Vector3(x, ColumnHeight - 0.15f, z), new Vector3(0.98f, 0.3f, 0.98f), t.Trim, default, 0.2f);
            k.Prism(s.Static, 8, new Vector3(x, ColumnHeight - 0.42f, z), new Vector3(0.84f, 0.22f, 0.84f), t.StoneLight);
        }

        /// <summary>A tall pointed window of pale glass, mullioned, glowing with the moon outside.</summary>
        private void Window(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            float x = side * (WallFace - 0.1f);
            float mid = (WindowBottom + WindowTop) * 0.5f;
            float height = WindowTop - WindowBottom;
            k.Box(s.Static, new Vector3(x, mid, z), new Vector3(0.05f, height, WindowWidth), Glass, default, 1.8f);
            // Pointed head: two leaning slabs of wall closing over the glass.
            for (int i = -1; i <= 1; i += 2)
            {
                k.Box(s.Static, new Vector3(x - side * 0.02f, WindowTop + 0.05f, z + i * 0.42f), new Vector3(0.1f, 1.0f, 0.7f), t.Stone, new Vector3(i * -32f, 0, 0));
            }

            k.Box(s.Static, new Vector3(x - side * 0.04f, mid - 0.2f, z), new Vector3(0.06f, height - 0.2f, 0.07f), t.StoneDark);
            for (int i = 0; i < 3; i++)
            {
                k.Box(s.Static, new Vector3(x - side * 0.04f, WindowBottom + 0.85f + i * 0.85f, z), new Vector3(0.06f, 0.06f, WindowWidth), t.StoneDark);
            }

            k.Box(s.Static, new Vector3(x - side * 0.1f, WindowBottom - 0.06f, z), new Vector3(0.3f, 0.14f, WindowWidth + 0.3f), t.StoneLight);
            k.Halo(s.Static, new Vector3(x - side * 0.3f, mid, z - 0.4f), 3.2f, t.Accent.WithAlpha(0.22f));
        }

        /// <summary>Moonlight falling from the left window to the floor, with its pool where it lands.</summary>
        private void Shaft(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            var window = new Vector3(-WallFace + 0.1f, (WindowBottom + WindowTop) * 0.5f + 0.3f, 2f);
            var landing = new Vector3(0f, 0f, 2.6f);
            var along = window - landing;
            float angle = Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg;
            // Moonlight is paler than the court's accent, so the beam reads as light rather than paint.
            var moon = Color.Lerp(t.Accent, Color.white, 0.6f);
            k.Shine(s.Static, WorldMeshes.Shaft, landing, new Vector3(2.2f, along.magnitude, 1f), moon.WithAlpha(0.5f), new Vector3(0, 0, angle));
            k.Shine(s.Static, WorldMeshes.Shaft, landing + new Vector3(0.45f, 0, 0.25f), new Vector3(0.8f, along.magnitude * 0.95f, 1f), moon.WithAlpha(0.4f), new Vector3(0, 0, angle));
            k.Shine(s.Static, MeshFactory.Quad, landing + Vector3.up * 0.04f, new Vector3(3.4f, 2.2f, 1f), moon.WithAlpha(0.6f), new Vector3(90f, 0, 0));
        }

        /// <summary>A stone knight on a plinth in a shallow alcove, sword point down.</summary>
        private void Statue(Segment s, int side, float z)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.1f), 2.4f, z), new Vector3(0.3f, 4.8f, 1.6f), t.StoneDark);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), 4.85f, z), new Vector3(0.4f, 0.2f, 1.8f), t.Trim, default, 0.2f);
            var p = k.Pivot(s.Static, "Statue", new Vector3(side * 2.35f, 0, z), new Vector3(0, side > 0 ? -90f : 90f, 0));
            k.Box(p, new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.9f, 0.9f), t.StoneLight);
            k.Box(p, new Vector3(0, 0.93f, 0), new Vector3(1.1f, 0.08f, 1.0f), t.Trim, default, 0.2f);
            var body = k.Pivot(p, "Knight", new Vector3(0, 0.97f, 0));
            k.Box(body, new Vector3(-0.16f, 0.4f, 0), new Vector3(0.2f, 0.8f, 0.24f), StatueShade);
            k.Box(body, new Vector3(0.16f, 0.4f, 0), new Vector3(0.2f, 0.8f, 0.24f), StatueShade);
            k.Pill(body, new Vector3(0, 1.2f, 0), new Vector3(0.62f, 0.5f, 0.42f), StatueStone);
            k.Ball(body, new Vector3(-0.36f, 1.5f, 0), Vector3.one * 0.3f, StatueStone);
            k.Ball(body, new Vector3(0.36f, 1.5f, 0), Vector3.one * 0.3f, StatueStone);
            k.Ball(body, new Vector3(0, 1.88f, 0), new Vector3(0.36f, 0.4f, 0.38f), StatueStone);
            k.Box(body, new Vector3(0, 1.86f, -0.18f), new Vector3(0.24f, 0.05f, 0.04f), StatueShade);
            k.Cone(body, new Vector3(0, 2.14f, 0), new Vector3(0.12f, 0.26f, 0.3f), StatueStone);
            // Sword planted in front, hands on the pommel.
            k.Box(body, new Vector3(0, 0.55f, -0.36f), new Vector3(0.1f, 1.0f, 0.04f), Color.Lerp(StatueStone, Color.white, 0.12f));
            k.Box(body, new Vector3(0, 1.08f, -0.36f), new Vector3(0.44f, 0.07f, 0.08f), StatueShade);
            k.Ball(body, new Vector3(0, 1.2f, -0.36f), new Vector3(0.2f, 0.14f, 0.16f), StatueStone);
            k.Box(body, new Vector3(0, 1.1f, 0.18f), new Vector3(0.6f, 1.1f, 0.06f), StatueShade, new Vector3(-8f, 0, 0));
            k.Halo(s.Static, new Vector3(side * 2.2f, 2.2f, z - 0.3f), 2.4f, t.Accent.WithAlpha(0.08f));
        }

        /// <summary>A red banner on a gold rod, stirring in a draught. Lives outside the bake so it can move.</summary>
        private void Banner(Segment s, int side, float z, float top, float scale = 1f)
        {
            if (_banner == null) return;
            float x = side * (WallFace - 0.08f);
            if (z < 1f) x = side * (ColumnX - 0.42f);
            var hang = Kit.Pivot(s.Live, "Banner", new Vector3(x, top, z), new Vector3(0, side > 0 ? 90f : -90f, 0));
            Kit.Instance(hang, _banner, Vector3.zero, Vector3.zero, new Vector3(scale, scale * 1.25f, 1f));
            s.Motion.Sway(hang, Vector3.right, 3.5f, 0.8f, s.Phase());
        }

        /// <summary>A tall gold candelabrum with three red flames and real light.</summary>
        private void Candelabra(Segment s, Vector3 at)
        {
            var t = s.Theme;
            var k = Kit;
            k.Can(s.Static, at + Vector3.up * 0.05f, new Vector3(0.45f, 0.05f, 0.45f), t.Trim, default, 0.2f);
            k.Can(s.Static, at + Vector3.up * 0.95f, new Vector3(0.07f, 0.9f, 0.07f), t.Trim, default, 0.2f);
            k.Box(s.Static, at + Vector3.up * 1.82f, new Vector3(0.8f, 0.05f, 0.05f), t.Trim, default, 0.2f);
            Light light = null;
            for (int i = -1; i <= 1; i++)
            {
                var cup = at + new Vector3(i * 0.38f, 1.86f + (i == 0 ? 0.12f : 0f), 0);
                if (i == 0) k.Box(s.Static, at + Vector3.up * 1.92f, new Vector3(0.05f, 0.16f, 0.05f), t.Trim, default, 0.2f);
                k.Can(s.Static, cup + Vector3.up * 0.13f, new Vector3(0.08f, 0.11f, 0.08f), Wax);
                if (i == 0) light = k.Lamp(s.Live, cup + new Vector3(0.5f, 0.4f, -0.2f), t.Fire, 6f, 1.4f);
                Flame(s, s.Live, cup + Vector3.up * 0.25f, 0.24f, t.Fire, t.FireCore, i == 0 ? light : null);
            }

            k.Halo(s.Static, at + new Vector3(0, 2.1f, -0.2f), 1.8f, t.Fire.WithAlpha(0.3f));
            k.Pool(s.Static, at, 2.2f, t.Fire.WithAlpha(0.16f));
            k.Shadow(s.Static, at, 0.9f, 0.5f);
        }
    }
}
