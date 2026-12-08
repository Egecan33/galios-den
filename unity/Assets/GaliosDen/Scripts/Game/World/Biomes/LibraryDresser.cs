using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 4-6. A tall teal hall lined floor to gallery with bookshelves,
    /// gold inlay in the tiles and a maroon runner down the middle. Books drift
    /// overhead, green fire burns in gold braziers, warm lanterns hang between,
    /// and rune circles turn slowly on the floor.
    /// </summary>
    internal sealed class LibraryDresser : BiomeDresser
    {
        private const float PillarX = 2.75f;
        private const float Spring = 5.4f;
        private const float Apex = 7.0f;
        private const float ShelfX = 2.74f;
        private const float ShelfDepth = 0.5f;
        private const float ShelfPitch = 0.9f;
        private const int ShelfCount = 5;
        private const float ShelfTop = ShelfPitch * ShelfCount + 0.1f;

        private static readonly Color Wood = Palette.Hex(0x3E2619);
        private static readonly Color WoodLight = Palette.Hex(0x5C3A26);
        private static readonly Color Backing = Palette.Hex(0x170E0A);
        private static readonly Color Parchment = Palette.Hex(0xEDE2BD);

        private static readonly Color[] BookColors =
        {
            Palette.Hex(0x8A2C3A), Palette.Hex(0xC98A2B), Palette.Hex(0x2E8C86), Palette.Hex(0xE0D2A8),
            Palette.Hex(0x2B3F73), Palette.Hex(0x5D3A6E), Palette.Hex(0x3F6B3A), Palette.Hex(0xA0522D),
        };

        private readonly Mesh[] _floating = new Mesh[5];
        private Mesh _lantern;

        public LibraryDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.HexLibrary;

        public override void Release()
        {
            for (int i = 0; i < _floating.Length; i++)
            {
                WorldKit.Discard(_floating[i]);
                _floating[i] = null;
            }

            WorldKit.Discard(_lantern);
            _lantern = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            for (int i = 0; i < 3; i++)
            {
                var cover = BookColors[i * 2 + 1];
                _floating[i] = Kit.Model("Open Book " + i, root => OpenBook(root, cover));
            }

            for (int i = 0; i < 2; i++)
            {
                var cover = BookColors[i * 4];
                _floating[3 + i] = Kit.Model("Closed Book " + i, root =>
                {
                    Kit.Box(root, Vector3.zero, new Vector3(0.34f, 0.09f, 0.46f), cover);
                    Kit.Box(root, new Vector3(0.02f, 0f, 0f), new Vector3(0.32f, 0.07f, 0.43f), Parchment);
                    Kit.Box(root, new Vector3(-0.165f, 0f, 0f), new Vector3(0.03f, 0.1f, 0.47f), theme.Trim, default, 0.3f);
                });
            }

            _lantern = Kit.Model("Lantern", root =>
            {
                Kit.Box(root, new Vector3(0, 0.3f, 0), new Vector3(0.36f, 0.06f, 0.36f), theme.Trim);
                Kit.Box(root, new Vector3(0, -0.3f, 0), new Vector3(0.32f, 0.06f, 0.32f), theme.Trim);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                    Kit.Box(root, new Vector3(Mathf.Cos(a) * 0.17f, 0, Mathf.Sin(a) * 0.17f), new Vector3(0.035f, 0.6f, 0.035f), theme.Trim);
                }

                Kit.Cone(root, new Vector3(0, 0.45f, 0), new Vector3(0.3f, 0.24f, 0.3f), theme.Trim);
                Kit.Box(root, new Vector3(0, 1.1f, 0), new Vector3(0.025f, 1.2f, 0.025f), Iron);
            });
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.Mote.WithAlpha(0.55f);
            rate = 12f;
            size = 0.07f;
        }

        public override void Accent(BiomeTheme theme, out Color color, out float rate, out bool rising)
        {
            color = theme.Accent.WithAlpha(0.6f);
            rate = 5f;
            rising = false;
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: glazed teal tiles, gold inlay, and a maroon runner with gold lozenges.
            Bed(s, t.Grout);
            Tiles(s, 1f, t.Ground, t.GroundLight, 0.05f);
            k.Box(s.Static, new Vector3(0, 0.005f, 0.02f), new Vector3(HalfWidth * 2f, 0.02f, 0.07f), t.Trim, default, 0.12f);
            Runner(s, 1.15f, t.Cloth, t.Trim, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                k.Box(s.Static, new Vector3(0, 0.035f, i + 0.5f), new Vector3(0.2f, 0.02f, 0.2f), t.Trim, new Vector3(0, 45f, 0), 0.1f);
            }

            WallShadows(s, 0.4f, 1.2f);

            // Walls: bookshelves to the gallery, a gold rail, then teal stone to the vault.
            WallMass(s, Apex + 1f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                Shelves(s, side);
                SquarePillar(s, side * PillarX, 0f, 0.66f, Spring, t.Stone, t.StoneLight);
                k.Box(s.Static, new Vector3(side * PillarX, ShelfTop + 0.05f, 0f), new Vector3(0.78f, 0.14f, 0.78f), t.Trim, default, 0.3f);
                Railing(s, side);
                k.Box(s.Static, new Vector3(side * (WallFace + 0.1f), (ShelfTop + Spring) * 0.5f + 0.3f, Length * 0.5f),
                    new Vector3(0.2f, Spring - ShelfTop - 0.6f, Length), t.Stone);
            }

            Arch(s, 0f, PillarX, Spring, Apex, 0.45f, 0.8f, 9, t.StoneLight, t.Trim);
            Vault(s, PillarX, Spring, Apex, 0.3f, 9, t.StoneDark);

            int side0 = (s.Index & 1) == 0 ? -1 : 1;
            if (s.Variant % 2 == 0) Brazier(s, side0);
            else Lantern(s, side0);

            if (s.Variant % 3 == 2) RuneCircle(s);

            switch (s.Variant % 4)
            {
                case 1:
                    Lectern(s, -side0);
                    break;
                case 3:
                    Globe(s, -side0);
                    break;
                default:
                    BookStack(s, new Vector3(-side0 * s.Range(1.9f, 2.2f), 0, s.Range(0.8f, 3.2f)));
                    break;
            }

            if (s.Chance(0.5f)) BookStack(s, new Vector3(side0 * s.Range(1.9f, 2.2f), 0, s.Range(2.6f, 3.6f)));

            FloatingBooks(s, 2 + s.Pick(2));
        }

        /// <summary>A wall of shelves packed with books of every colour, a few gaps and a few leaning.</summary>
        private void Shelves(Segment s, int side)
        {
            var k = Kit;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.02f), ShelfTop * 0.5f, Length * 0.5f), new Vector3(0.08f, ShelfTop, Length), Backing);
            for (int i = 0; i <= ShelfCount; i++)
            {
                float y = 0.05f + i * ShelfPitch;
                k.Box(s.Static, new Vector3(side * ShelfX, y, Length * 0.5f), new Vector3(ShelfDepth, 0.07f, Length), i == ShelfCount ? WoodLight : Wood);
            }

            for (int i = 0; i < ShelfCount; i++)
            {
                float floor = 0.085f + i * ShelfPitch;
                float z = 0.42f + s.Range(0f, 0.12f);
                while (z < Length - 0.42f)
                {
                    float w = s.Range(0.1f, 0.22f);
                    if (z + w > Length - 0.4f) break;
                    if (s.Chance(0.05f))
                    {
                        z += w * 2f;
                        continue;
                    }

                    float h = s.Range(0.48f, 0.76f);
                    var color = Color.Lerp(BookColors[s.Pick(BookColors.Length)], Color.black, s.Range(0f, 0.3f));
                    float lean = s.Chance(0.07f) ? s.Range(10f, 18f) * (s.Chance(0.5f) ? 1 : -1) : 0f;
                    k.Box(s.Static, new Vector3(side * (ShelfX + 0.02f), floor + h * 0.5f - Mathf.Abs(lean) * 0.004f, z + w * 0.5f),
                        new Vector3(0.4f, h, w - 0.012f), color, new Vector3(lean, 0, 0));
                    if (s.Chance(0.25f))
                    {
                        k.Box(s.Static, new Vector3(side * (ShelfX - 0.19f), floor + h * 0.72f, z + w * 0.5f), new Vector3(0.02f, 0.04f, w - 0.02f), s.Theme.Trim, default, 0.2f);
                    }

                    z += w;
                }
            }
        }

        /// <summary>The gallery rail above the shelves: a gold bar on gold balusters.</summary>
        private void Railing(Segment s, int side)
        {
            var k = Kit;
            float x = side * (ShelfX - ShelfDepth * 0.5f);
            k.Box(s.Static, new Vector3(x, ShelfTop + 0.62f, Length * 0.5f), new Vector3(0.07f, 0.07f, Length), s.Theme.Trim, default, 0.3f);
            for (int i = 0; i < 6; i++)
            {
                k.Box(s.Static, new Vector3(x, ShelfTop + 0.33f, 0.4f + i * 0.64f), new Vector3(0.05f, 0.55f, 0.05f), s.Theme.Trim, default, 0.2f);
            }
        }

        /// <summary>A gold tripod brazier burning green: real green light, a halo and a pool.</summary>
        private void Brazier(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.05f, 0, 2f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 90f) * Mathf.Deg2Rad;
                var foot = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.34f;
                var top = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.14f + Vector3.up * 0.95f;
                k.Box(s.Static, (foot + top) * 0.5f, new Vector3(0.05f, (top - foot).magnitude, 0.05f), t.Trim, Quaternion.FromToRotation(Vector3.up, top - foot).eulerAngles);
            }

            k.Ball(s.Static, at + Vector3.up * 1.02f, new Vector3(0.68f, 0.32f, 0.68f), t.Trim);
            k.Ring(s.Static, at + Vector3.up * 1.13f, new Vector3(0.72f, 0.4f, 0.72f), Color.Lerp(t.Trim, Color.white, 0.2f), default, 0.2f);
            for (int i = 0; i < 4; i++)
            {
                k.Ball(s.Static, at + new Vector3(s.Range(-0.15f, 0.15f), 1.14f, s.Range(-0.15f, 0.15f)), Vector3.one * 0.13f, Palette.Hex(0x1C2A22), default, 0.4f);
            }

            var light = k.Lamp(s.Live, at + new Vector3(-side * 0.5f, 1.7f, 0), t.Accent, 7.5f, 2.0f);
            Flame(s, s.Live, at + Vector3.up * 1.12f, 0.85f, t.Accent, t.FireCore, light, 0.3f);
            Flame(s, s.Live, at + new Vector3(0.14f, 1.12f, 0.06f), 0.5f, t.Accent, t.FireCore);
            Flame(s, s.Live, at + new Vector3(-0.12f, 1.12f, -0.08f), 0.45f, t.Accent, t.FireCore);
            k.Halo(s.Static, at + new Vector3(0, 1.55f, -0.25f), 2.6f, t.Accent.WithAlpha(0.32f));
            k.Pool(s.Static, at, 3.8f, t.Accent.WithAlpha(0.22f));
            k.Shadow(s.Static, at, 0.9f, 0.5f);
        }

        /// <summary>A gold lantern hanging on a rod from the vault, swaying a little, warm against the teal.</summary>
        private void Lantern(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var warm = t.AccentAlt;
            var hang = k.Pivot(s.Live, "Lantern", new Vector3(side * 1.95f, 5.6f, 2f));
            k.Instance(hang, _lantern, new Vector3(0, -1.75f, 0), Vector3.zero, Vector3.one);
            k.Kit.Glow(hang, new Vector3(0, -1.75f, 0), new Vector3(0.18f, 0.3f, 0.18f), Color.Lerp(warm, Color.white, 0.4f));
            var light = k.Lamp(hang, new Vector3(-side * 0.3f, -1.8f, 0), warm, 6.5f, 1.5f);
            s.Motion.Flicker(light, 0.12f, s.Phase());
            s.Motion.Sway(hang, Vector3.forward, 2.5f, 0.7f, s.Phase());
            k.Halo(s.Static, new Vector3(side * 1.95f, 3.85f, 1.8f), 1.6f, warm.WithAlpha(0.3f));
            k.Pool(s.Static, new Vector3(side * 1.95f, 0, 2f), 2.8f, warm.WithAlpha(0.12f));
        }

        /// <summary>A magic circle on the floor, turning slowly and breathing light.</summary>
        private void RuneCircle(Segment s)
        {
            var t = s.Theme;
            var color = Color.Lerp(t.Accent, t.AccentAlt, 0.35f).WithAlpha(0.75f);
            var circle = Kit.LiveShine(s.Live, WorldMeshes.RuneCircle, new Vector3(0, 0.06f, 2f), new Vector3(2.7f, 1f, 2.7f), color);
            s.Motion.Spin(circle, Vector3.up, 9f, s.Phase());
            s.Motion.Pulse(circle.GetComponent<Renderer>(), color, 0.3f, 1.4f, s.Phase());
            Kit.Pool(s.Static, new Vector3(0, 0, 2f), 3.4f, t.Accent.WithAlpha(0.14f));
        }

        private void Lectern(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var p = k.Pivot(s.Static, "Lectern", new Vector3(side * 2.0f, 0, s.Range(1.2f, 2.8f)), new Vector3(0, side * 90f, 0));
            k.Box(p, new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.1f, 0.5f), Wood);
            k.Box(p, new Vector3(0, 0.55f, 0), new Vector3(0.16f, 1.0f, 0.16f), WoodLight);
            var top = k.Pivot(p, "Top", new Vector3(0, 1.08f, 0), new Vector3(-28f, 0, 0));
            k.Box(top, Vector3.zero, new Vector3(0.62f, 0.06f, 0.46f), Wood);
            OpenBook(top, BookColors[s.Pick(BookColors.Length)], 0.06f);
            Candles(s, new Vector3(side * 2.35f, 0, p.localPosition.z + 0.5f), 2, 0.15f, pool: false, scale: 0.8f);
        }

        private void Globe(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.0f, 0, s.Range(1.2f, 2.8f));
            k.Box(s.Static, at + Vector3.up * 0.05f, new Vector3(0.5f, 0.1f, 0.5f), Wood);
            k.Can(s.Static, at + Vector3.up * 0.45f, new Vector3(0.08f, 0.4f, 0.08f), WoodLight);
            k.Ball(s.Static, at + Vector3.up * 1.15f, Vector3.one * 0.62f, t.StoneLight);
            k.Ball(s.Static, at + new Vector3(0.1f, 1.25f, -0.1f), new Vector3(0.36f, 0.3f, 0.36f), Palette.Hex(0xC9A86A));
            k.Ring(s.Static, at + Vector3.up * 1.15f, new Vector3(0.8f, 0.5f, 0.8f), t.Trim, new Vector3(90f, side * 30f, 23f), 0.2f);
        }

        private void BookStack(Segment s, Vector3 at)
        {
            var k = Kit;
            int count = 3 + s.Pick(4);
            float y = 0;
            for (int i = 0; i < count; i++)
            {
                float h = s.Range(0.07f, 0.12f);
                k.Box(s.Static, at + new Vector3(s.Range(-0.04f, 0.04f), y + h * 0.5f, s.Range(-0.04f, 0.04f)),
                    new Vector3(s.Range(0.32f, 0.42f), h, s.Range(0.42f, 0.55f)), BookColors[s.Pick(BookColors.Length)], new Vector3(0, s.Range(-25f, 25f), 0));
                y += h;
            }

            k.Shadow(s.Static, at, 0.9f, 0.35f);
        }

        /// <summary>Books adrift above the hall, each bobbing and turning on its own clock. Kept clear of the fighters' heads.</summary>
        private void FloatingBooks(Segment s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = s.Range(-2.1f, 2.1f);
                float y = Mathf.Abs(x) < 1.1f ? s.Range(3.6f, 4.8f) : s.Range(2.6f, 4.6f);
                var p = Kit.Pivot(s.Live, "Book", new Vector3(x, y, s.Range(0.3f, 3.7f)), new Vector3(s.Range(-18f, 18f), s.Range(0f, 360f), s.Range(-12f, 12f)));
                var mesh = _floating[s.Pick(_floating.Length)];
                if (mesh != null) Kit.Instance(p, mesh, Vector3.zero, Vector3.zero, Vector3.one * s.Range(0.9f, 1.25f));
                s.Motion.Hover(p, s.Range(0.08f, 0.17f), s.Range(0.8f, 1.3f), s.Phase(), s.Range(14f, 32f));
            }
        }

        /// <summary>An open book: two covers in a shallow V with their page blocks and a spine.</summary>
        private void OpenBook(Transform root, Color cover, float lift = 0f)
        {
            var k = Kit;
            for (int side = -1; side <= 1; side += 2)
            {
                var half = k.Pivot(root, "Half", new Vector3(0, lift, 0), new Vector3(0, 0, -side * 11f));
                k.Box(half, new Vector3(side * 0.18f, 0f, 0f), new Vector3(0.36f, 0.025f, 0.5f), cover);
                k.Box(half, new Vector3(side * 0.17f, 0.035f, 0f), new Vector3(0.33f, 0.05f, 0.46f), Parchment);
            }

            k.Box(root, new Vector3(0, lift - 0.01f, 0), new Vector3(0.05f, 0.04f, 0.5f), cover);
        }
    }
}
