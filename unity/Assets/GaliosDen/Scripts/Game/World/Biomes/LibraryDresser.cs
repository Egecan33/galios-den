using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 4-6, after the concept view. A tall indigo hall lined floor to
    /// gallery with navy bookshelves: runs of old bindings in wine, plum, slate
    /// and ochre, with dark gaps, lying piles and rolled scrolls between them.
    /// Old gold rails along the galleries and gold seams in the floor, a maroon
    /// runner with lozenges leading to the far arch. Open books drift overhead
    /// in a breath of teal, brass lanterns hang on brackets, ladders lean on
    /// the shelves, teal crystals glow on little side tables beside a magnifier
    /// on its stand, green fire burns in gold braziers, and teal rune circles
    /// turn slowly on the floor.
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

        private static readonly Color Wood = Palette.Hex(0x324374);
        private static readonly Color WoodLight = Palette.Hex(0x43568F);
        private static readonly Color Board = Palette.Hex(0x38224A);
        private static readonly Color BoardEdge = Palette.Hex(0x5C3E72);
        private static readonly Color Backing = Palette.Hex(0x0E0B1E);
        private static readonly Color VaultRib = Palette.Hex(0x5E4794);
        private static readonly Color VaultStone = Palette.Hex(0x53408A);
        private static readonly Color VaultKey = Palette.Hex(0x8A549E);
        private static readonly Color Parchment = Palette.Hex(0xD9C7A0);
        private static readonly Color ParchmentShade = Palette.Hex(0xA08C70);
        private static readonly Color TableWood = Palette.Hex(0x7A4630);
        private static readonly Color DarkWood = Palette.Hex(0x3E2230);
        private static readonly Color Crystal = Palette.Hex(0x1E8C94);
        private static readonly Color CrystalGlow = Palette.Hex(0x44E8E0);
        private static readonly Color Sigil = Palette.Hex(0x18C8BE);
        private static readonly Color Brass = Palette.Hex(0xB9842F);
        private static readonly Color OldGold = Palette.Hex(0xC08A38);
        private static readonly Color Gilt = Palette.Hex(0xB07C34);
        private static readonly Color LanternGlass = Palette.Hex(0xA8581A);
        private static readonly Color LampLight = Palette.Hex(0xFFB458);

        /// <summary>Old bindings: wine and plum lead, slate and dusk teal cool them, ochre and vellum are the few pale ones.</summary>
        private static readonly Color[] BookColors =
        {
            Palette.Hex(0xAB3154), Palette.Hex(0xE08F39), Palette.Hex(0x478D92), Palette.Hex(0xC8AE86),
            Palette.Hex(0x5665B2), Palette.Hex(0x7C45A3), Palette.Hex(0xC65159), Palette.Hex(0x8F346D),
            Palette.Hex(0x995180), Palette.Hex(0x6A80B0),
        };

        private readonly Mesh[] _floating = new Mesh[5];

        public LibraryDresser(WorldKit kit) : base(kit)
        {
        }

        public override void Paints(BiomeTheme theme)
        {
            base.Paints(theme);
            WorldSurface.DeclareMix(SurfaceKind.Wood, Wood, WoodLight);
            WorldSurface.DeclareMix(SurfaceKind.Wood, Board, BoardEdge);
            WorldSurface.Declare(SurfaceKind.Metal, Brass, OldGold, Gilt);
        }

        public override BiomeId Biome => BiomeId.HexLibrary;

        public override void Release()
        {
            for (int i = 0; i < _floating.Length; i++)
            {
                WorldKit.Discard(_floating[i]);
                _floating[i] = null;
            }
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
                    Kit.Box(root, new Vector3(-0.165f, 0f, 0f), new Vector3(0.03f, 0.1f, 0.47f), OldGold);
                });
            }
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

        /// <summary>The dark arch between its two posts.</summary>
        public override void VistaDoor(out Vector3 at, out Vector2 size)
        {
            at = new Vector3(0, 0f, 0.29f);
            size = new Vector2(2.4f, 4.6f);
        }

        public override void Vista(Transform still, Transform live, WorldMotion motion, BiomeTheme theme)
        {
            // A dark arch at the end of the stacks, a faint teal light somewhere beyond it.
            var k = Kit;
            k.Box(still, new Vector3(0, 5f, 1.0f), new Vector3(HalfWidth * 2f + 2f, 12f, 1.2f), Color.Lerp(theme.StoneDark, Color.black, 0.3f));
            k.Box(still, new Vector3(0, 2.6f, 0.36f), new Vector3(2.4f, 5.2f, 0.1f), Color.Lerp(theme.StoneDark, Color.black, 0.6f));
            Arch(VistaSegment(still, theme), 0.2f, 1.35f, 4.2f, 5.6f, 0.3f, 0.5f, 9, VaultRib, VaultKey);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(still, new Vector3(side * 1.35f, 2.1f, 0.2f), new Vector3(0.3f, 4.2f, 0.5f), theme.StoneLight);
            }

            k.Halo(still, new Vector3(0, 2.4f, 0.1f), 3.6f, CrystalGlow.WithAlpha(0.12f));
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: navy slabs with thin old-gold seams across, and a maroon runner whose lozenges lead to the arch.
            Bed(s, t.Grout);
            Slabs(s, 4, 1.5f, t.Ground, t.GroundLight, 0.045f, 0f);
            for (int i = 0; i < 2; i++)
            {
                k.Box(s.Static, new Vector3(0, -0.008f, 0.02f + i * 2f), new Vector3(HalfWidth * 2f, 0.03f, 0.045f), OldGold);
            }

            Runner(s, 1.15f, t.Cloth, OldGold, 0.085f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * 0.96f, 0.007f, Length * 0.5f), new Vector3(0.03f, 0.02f, Length + 0.01f), Color.Lerp(t.Cloth, OldGold, 0.3f));
            }

            for (int i = 0; i < 2; i++)
            {
                float z = i * 2f + 1f;
                k.Box(s.Static, new Vector3(0, 0.008f, z), new Vector3(0.27f, 0.02f, 0.27f), Color.Lerp(t.Cloth, Color.black, 0.35f), new Vector3(0, 45f, 0));
                k.Box(s.Static, new Vector3(0, 0.014f, z), new Vector3(0.18f, 0.02f, 0.18f), OldGold, new Vector3(0, 45f, 0));
            }

            WallShadows(s, 0.4f, 1.2f);

            // Walls: bookshelves to the gallery, a gold rail, then indigo stone to the vault.
            WallMass(s, Apex + 1f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                Shelves(s, side);
                Pilaster(s, side);
                Railing(s, side);
                k.Box(s.Static, new Vector3(side * (WallFace + 0.1f), (ShelfTop + Spring) * 0.5f + 0.3f, Length * 0.5f),
                    new Vector3(0.2f, Spring - ShelfTop - 0.6f, Length), t.Stone);
            }

            Arch(s, 0f, PillarX, Spring, Apex, 0.45f, 0.8f, 9, VaultRib, VaultKey);
            Vault(s, PillarX, Spring, Apex, 0.3f, 9, VaultStone);

            // Light: a brass lantern on a bracket every segment, alternating walls; every other one is real.
            int side0 = (s.Index & 1) == 0 ? -1 : 1;
            var glass = WallLantern(s, new Vector3(side0 * (PillarX - 0.33f), 3.75f, 0f), side0, Brass, LanternGlass, LampLight, 0.5f, 1.15f);
            bool lanternLit = ((s.Index >> 1) & 1) == 0;
            if (lanternLit)
            {
                var lamp = k.Lamp(s.Live, glass + new Vector3(-side0 * 0.6f, -0.4f, -0.4f), LampLight, 7.5f, 1.2f);
                s.Motion.Flicker(lamp, 0.12f, s.Phase());
            }

            // A brazier carries real light only where the lantern does not, so the two never stack.
            if (s.Variant % 4 == 0) Brazier(s, side0, !lanternLit);
            if (s.Variant % 3 == 2) RuneCircle(s);

            // Two or three clear groups a segment: calm shelves need calm floors.
            switch (s.Variant % 4)
            {
                case 1:
                    CrystalTable(s, new Vector3(-side0 * 1.95f, 0, s.Range(1.2f, 1.8f)));
                    BookStack(s, new Vector3(-side0 * s.Range(1.95f, 2.15f), 0, s.Range(3.0f, 3.4f)));
                    Magnifier(s, new Vector3(side0 * 2.0f, 0, s.Range(1.6f, 2.6f)), side0);
                    break;
                case 2:
                    Lectern(s, -side0);
                    CrystalTable(s, new Vector3(side0 * 1.95f, 0, s.Range(1.1f, 1.5f)));
                    Ladder(s, side0, s.Range(2.7f, 3.1f));
                    break;
                case 3:
                    Globe(s, -side0);
                    BookStack(s, new Vector3(side0 * s.Range(1.95f, 2.15f), 0, s.Range(1.2f, 1.7f)));
                    ScrollPile(s, new Vector3(side0 * 2.1f, 0, s.Range(2.7f, 3.2f)));
                    break;
                default:
                    Ladder(s, -side0, s.Range(1.0f, 1.4f));
                    CrystalTable(s, new Vector3(-side0 * 1.95f, 0, s.Range(2.5f, 3.0f)));
                    break;
            }

            FloatingBooks(s, 2 + s.Pick(2));
        }

        /// <summary>A scratch segment frame for building the vista with the segment helpers.</summary>
        private static Segment VistaSegment(Transform still, BiomeTheme theme) => new Segment
        {
            Index = 0,
            Variant = 0,
            Static = still,
            Live = still,
            Random = new System.Random(4),
            Theme = theme,
        };

        /// <summary>A little round table on three legs with a teal crystal glowing on it.</summary>
        private void CrystalTable(Segment s, Vector3 at)
        {
            var k = Kit;
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                var foot = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.3f;
                var top = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.16f + Vector3.up * 0.82f;
                k.Box(s.Static, (foot + top) * 0.5f, new Vector3(0.05f, (top - foot).magnitude, 0.05f), TableWood, Quaternion.FromToRotation(Vector3.up, top - foot).eulerAngles);
            }

            k.Can(s.Static, at + Vector3.up * 0.86f, new Vector3(0.62f, 0.04f, 0.62f), TableWood);
            k.Can(s.Static, at + Vector3.up * 0.91f, new Vector3(0.68f, 0.018f, 0.68f), Palette.Hex(0xC08A58));
            k.Prism(s.Static, 6, at + Vector3.up * 0.97f, new Vector3(0.24f, 0.08f, 0.24f), OldGold);
            k.Solid(s.Static, WorldMeshes.Flame, at + Vector3.up * 0.98f, new Vector3(0.26f, 0.5f, 0.26f), Crystal, new Vector3(0, s.Range(0f, 60f), 0), 0.22f);
            k.Halo(s.Static, at + new Vector3(0, 1.25f, 0.12f), 1.3f, Sigil.WithAlpha(0.3f));
            k.Pool(s.Static, at, 1.8f, CrystalGlow.WithAlpha(0.14f));
            k.Shadow(s.Static, at, 0.9f, 0.4f);
        }

        /// <summary>A great magnifying glass on a stand, turned towards the hall.</summary>
        private void Magnifier(Segment s, Vector3 at, int side)
        {
            var t = s.Theme;
            var k = Kit;
            k.Box(s.Static, at + Vector3.up * 0.05f, new Vector3(0.5f, 0.1f, 0.4f), DarkWood);
            k.Box(s.Static, at + Vector3.up * 0.125f, new Vector3(0.32f, 0.06f, 0.26f), Color.Lerp(DarkWood, Color.white, 0.06f));
            k.Can(s.Static, at + Vector3.up * 0.5f, new Vector3(0.06f, 0.4f, 0.06f), DarkWood);
            k.Ball(s.Static, at + Vector3.up * 0.86f, Vector3.one * 0.11f, OldGold);
            var lens = k.Pivot(s.Static, "Lens", at + Vector3.up * 1.2f, new Vector3(90f, side * 25f, 0));
            k.Ring(lens, Vector3.zero, new Vector3(0.66f, 1.1f, 0.66f), OldGold);
            k.Ball(lens, Vector3.zero, new Vector3(0.6f, 0.04f, 0.6f), Palette.Hex(0x46588A), default, 0.1f);
            k.Halo(s.Static, at + new Vector3(0, 1.2f, -0.2f), 1.1f, t.AccentAlt.WithAlpha(0.12f));
            k.Shadow(s.Static, at, 0.8f, 0.4f);
        }

        /// <summary>A navy pier between two bays: plinth, sunk panel, an old-gold collar where the gallery rail meets it.</summary>
        private void Pilaster(Segment s, int side)
        {
            var k = Kit;
            float x = side * PillarX;
            SquarePillar(s, x, 0f, 0.66f, Spring, Wood, WoodLight);
            k.Box(s.Static, new Vector3(x, 0.4f, 0f), new Vector3(0.74f, 0.08f, 0.74f), Wood);
            k.Box(s.Static, new Vector3(x, 2.5f, -0.335f), new Vector3(0.4f, 3.5f, 0.03f), Color.Lerp(Wood, Color.black, 0.16f));
            k.Box(s.Static, new Vector3(x - side * 0.335f, 2.05f, 0f), new Vector3(0.03f, 2.6f, 0.4f), Color.Lerp(Wood, Color.black, 0.16f));
            k.Box(s.Static, new Vector3(x, ShelfTop + 0.05f, 0f), new Vector3(0.78f, 0.12f, 0.78f), OldGold);
            k.Box(s.Static, new Vector3(x, ShelfTop - 0.05f, 0f), new Vector3(0.72f, 0.08f, 0.72f), WoodLight);
        }

        /// <summary>
        /// A bay of shelves: dark backing, thick boards with a paler nosing, a
        /// cornice, and on every shelf runs of matching volumes broken by gaps,
        /// lying piles and scrolls.
        /// </summary>
        private void Shelves(Segment s, int side)
        {
            var k = Kit;
            float front = side * (ShelfX - ShelfDepth * 0.5f);
            k.Box(s.Static, new Vector3(side * (WallFace + 0.02f), ShelfTop * 0.5f, Length * 0.5f), new Vector3(0.08f, ShelfTop, Length), Backing);
            for (int i = 0; i <= ShelfCount; i++)
            {
                float y = 0.05f + i * ShelfPitch;
                bool cornice = i == ShelfCount;
                k.Box(s.Static, new Vector3(side * ShelfX, y, Length * 0.5f), new Vector3(ShelfDepth, 0.07f, Length), cornice ? Wood : Board);
                k.Box(s.Static, new Vector3(front, y, Length * 0.5f), new Vector3(0.05f, cornice ? 0.16f : 0.1f, Length), cornice ? WoodLight : BoardEdge);
            }

            for (int i = 0; i < ShelfCount; i++) ShelfRow(s, side, i, 0.085f + i * ShelfPitch);
        }

        /// <summary>One shelf, filled from pier to pier. Folios stand low, small volumes high; the shelves at head height are the darkest, so a foe's face owns that part of the view.</summary>
        private void ShelfRow(Segment s, int side, int row, float floor)
        {
            const float end = Length - 0.4f;
            float dusk = row == 1 || row == 2 ? 0.16f : row == 0 ? 0.08f : 0f;
            float tall = row < 2 ? 0.7f : 0.6f;
            float z = 0.4f + s.Range(0f, 0.06f);
            int last = -1;
            while (z < end - 0.12f)
            {
                float roll = s.Next();
                if (roll < 0.72f)
                {
                    int pick = s.Pick(BookColors.Length);
                    if (pick == last) pick = (pick + 3) % BookColors.Length;
                    last = pick;
                    z = Volumes(s, side, floor, z, end, pick, tall, dusk);
                }
                else if (roll < 0.84f)
                {
                    z = Mathf.Min(end, z + s.Range(0.1f, 0.24f));
                }
                else if (roll < 0.93f)
                {
                    z = LyingPile(s, side, floor, z, end, dusk);
                }
                else
                {
                    z = ScrollCell(s, side, floor, z, end, dusk);
                }
            }
        }

        /// <summary>A run of one to five volumes of one set: same cloth, nearly the same height, the same gilt bands. Now and then the last one leans.</summary>
        private float Volumes(Segment s, int side, float floor, float z, float end, int pick, float tall, float dusk)
        {
            var k = Kit;
            int count = 1 + s.Pick(5);
            float width = s.Range(0.09f, 0.19f);
            float height = tall * s.Range(0.72f, 1.08f);
            float reach = s.Range(0.34f, 0.42f);
            int bands = s.Pick(3);
            bool leans = s.Chance(0.3f);
            var cloth = BookColors[pick];
            for (int i = 0; i < count; i++)
            {
                float w = width * s.Range(0.88f, 1.15f);
                float shade = dusk + s.Range(0f, 0.14f);
                float h = height * s.Range(0.97f, 1.03f);
                bool leaning = leans && i == count - 1 && count > 1;
                float lean = leaning ? -s.Range(8f, 13f) : 0f;
                float room = leaning ? w + h * 0.2f : w;
                if (z + room > end) return end;
                var tone = Color.Lerp(cloth, Color.black, shade);
                var centre = new Vector3(side * (WallFace - 0.03f - reach * 0.5f), floor + h * 0.5f, z + room * 0.5f);
                var euler = new Vector3(lean, 0, 0);
                k.Box(s.Static, centre, new Vector3(reach, h, w - 0.014f), tone, euler);
                if (!leaning && bands > 0)
                {
                    float face = side * (WallFace - 0.03f - reach - 0.004f);
                    var gilt = Color.Lerp(Gilt, Color.black, shade);
                    k.Box(s.Static, new Vector3(face, floor + h * 0.8f, centre.z), new Vector3(0.016f, 0.035f, w - 0.02f), gilt);
                    if (bands > 1) k.Box(s.Static, new Vector3(face, floor + h * 0.2f, centre.z), new Vector3(0.016f, 0.035f, w - 0.02f), gilt);
                }

                z += room;
            }

            return z;
        }

        /// <summary>Two to four volumes lying on their sides, page edges to the lane.</summary>
        private float LyingPile(Segment s, int side, float floor, float z, float end, float dusk)
        {
            float length = s.Range(0.4f, 0.52f);
            int count = 2 + s.Pick(3);
            if (z + length + 0.06f > end) return end;
            float y = floor;
            for (int i = 0; i < count; i++)
            {
                float h = s.Range(0.08f, 0.12f);
                float l = length * s.Range(0.82f, 1f);
                var cover = Color.Lerp(BookColors[s.Pick(BookColors.Length)], Color.black, dusk);
                Volume(s.Static, new Vector3(side * 2.77f, y, z + 0.03f + length * 0.5f), new Vector3(0.36f, h, l), cover,
                    Color.Lerp(ParchmentShade, Color.black, dusk), 0f, side);
                y += h;
            }

            return z + length + 0.06f;
        }

        /// <summary>Rolled scrolls stacked in a heap on the shelf, their ends to the lane.</summary>
        private float ScrollCell(Segment s, int side, float floor, float z, float end, float dusk)
        {
            const float radius = 0.062f;
            const float width = radius * 2f * 4f;
            if (z + width + 0.08f > end) return end;
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 4 - row; i++)
                {
                    float x = side * (2.76f + s.Range(-0.05f, 0.05f));
                    var at = new Vector3(x, floor + radius + row * radius * 1.74f, z + 0.04f + radius * (1 + row + i * 2f));
                    Kit.Can(s.Static, at, new Vector3(radius * 1.94f, 0.2f, radius * 1.94f), Color.Lerp(ParchmentShade, Color.black, dusk + s.Range(0f, 0.15f)), new Vector3(0, 0, 90f));
                    Kit.Can(s.Static, at - new Vector3(side * 0.196f, 0, 0), new Vector3(radius * 0.9f, 0.01f, radius * 0.9f), DarkWood, new Vector3(0, 0, 90f));
                }
            }

            return z + width + 0.08f;
        }

        /// <summary>A closed book lying flat, its bottom at <paramref name="at"/>: two boards, a spine and the page block between them.</summary>
        private void Volume(Transform parent, Vector3 at, Vector3 size, Color cover, Color pages, float yaw, int spineSide)
        {
            var k = Kit;
            var p = k.Pivot(parent, "Volume", at, new Vector3(0, yaw, 0));
            float board = size.y * 0.27f;
            k.Box(p, new Vector3(0, board * 0.5f, 0), new Vector3(size.x, board, size.z), cover);
            k.Box(p, new Vector3(0, size.y - board * 0.5f, 0), new Vector3(size.x, board, size.z), cover);
            k.Box(p, new Vector3(0, size.y * 0.5f, 0), new Vector3(size.x - 0.05f, size.y - board * 2f, size.z - 0.05f), pages);
            k.Box(p, new Vector3(spineSide * (size.x * 0.5f - 0.012f), size.y * 0.5f, 0), new Vector3(0.03f, size.y - 0.012f, size.z - 0.004f), cover);
        }

        /// <summary>The gallery rail above the shelves: an old-gold bar on slim balusters, a foot rail under them.</summary>
        private void Railing(Segment s, int side)
        {
            var k = Kit;
            float x = side * (ShelfX - ShelfDepth * 0.5f);
            k.Box(s.Static, new Vector3(x, ShelfTop + 0.62f, Length * 0.5f), new Vector3(0.09f, 0.07f, Length), OldGold);
            k.Box(s.Static, new Vector3(x, ShelfTop + 0.08f, Length * 0.5f), new Vector3(0.06f, 0.05f, Length), Gilt);
            for (int i = 0; i < 6; i++)
            {
                k.Box(s.Static, new Vector3(x, ShelfTop + 0.33f, 0.4f + i * 0.64f), new Vector3(0.05f, 0.55f, 0.05f), Gilt);
            }
        }

        /// <summary>A library ladder leaning on the shelves, its feet clear of the lane.</summary>
        private void Ladder(Segment s, int side, float z)
        {
            var k = Kit;
            var foot = new Vector3(side * 1.94f, 0f, z);
            var top = new Vector3(side * 2.42f, 3.5f, z);
            var along = top - foot;
            float angle = Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg;
            var rail = Color.Lerp(TableWood, DarkWood, 0.35f);
            for (int i = -1; i <= 1; i += 2)
            {
                k.Box(s.Static, (foot + top) * 0.5f + new Vector3(0, 0, i * 0.27f), new Vector3(0.08f, along.magnitude, 0.06f), rail, new Vector3(0, 0, angle));
            }

            for (int i = 1; i <= 8; i++)
            {
                k.Box(s.Static, Vector3.Lerp(foot, top, i / 9f), new Vector3(0.09f, 0.045f, 0.5f), TableWood, new Vector3(0, 0, angle));
            }

            k.Shadow(s.Static, foot, 0.9f, 0.4f);
        }

        /// <summary>A pyramid of great rolled maps on the floor, tied with wine ribbon.</summary>
        private void ScrollPile(Segment s, Vector3 at)
        {
            const float radius = 0.095f;
            var k = Kit;
            var p = k.Pivot(s.Static, "Scrolls", at, new Vector3(0, s.Range(-12f, 12f), 0));
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 3 - row; i++)
                {
                    var c = new Vector3((i - (2 - row) * 0.5f) * radius * 2f, radius + row * radius * 1.74f, s.Range(-0.05f, 0.05f));
                    k.Can(p, c, new Vector3(radius * 1.94f, 0.36f, radius * 1.94f), Color.Lerp(Parchment, ParchmentShade, s.Range(0.2f, 0.9f)), new Vector3(90f, 0, 0));
                    k.Can(p, c, new Vector3(radius * 2.08f, 0.035f, radius * 2.08f), BookColors[0], new Vector3(90f, 0, 0));
                    k.Can(p, c - new Vector3(0, 0, 0.355f), new Vector3(radius, 0.01f, radius), DarkWood, new Vector3(90f, 0, 0));
                }
            }

            k.Shadow(s.Static, at, 1.2f, 0.45f);
        }

        /// <summary>A gold tripod brazier burning green: a halo, a pool and, when lit, real green light.</summary>
        private void Brazier(Segment s, int side, bool lit)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.05f, 0, 2f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 90f) * Mathf.Deg2Rad;
                var foot = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.34f;
                var top = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.14f + Vector3.up * 0.95f;
                k.Box(s.Static, (foot + top) * 0.5f, new Vector3(0.05f, (top - foot).magnitude, 0.05f), OldGold, Quaternion.FromToRotation(Vector3.up, top - foot).eulerAngles);
            }

            k.Ball(s.Static, at + Vector3.up * 1.02f, new Vector3(0.68f, 0.32f, 0.68f), Brass);
            k.Ring(s.Static, at + Vector3.up * 1.13f, new Vector3(0.72f, 0.4f, 0.72f), OldGold);
            for (int i = 0; i < 4; i++)
            {
                k.Ball(s.Static, at + new Vector3(s.Range(-0.15f, 0.15f), 1.14f, s.Range(-0.15f, 0.15f)), Vector3.one * 0.13f, Palette.Hex(0x1C2A22), default, 0.4f);
            }

            var light = lit ? k.Lamp(s.Live, at + new Vector3(-side * 0.5f, 1.7f, 0), t.Accent, 7f, 1.5f) : null;
            Flame(s, s.Live, at + Vector3.up * 1.12f, 0.85f, t.Accent, t.FireCore, light, 0.3f);
            Flame(s, s.Live, at + new Vector3(0.14f, 1.12f, 0.06f), 0.5f, t.Accent, t.FireCore);
            Flame(s, s.Live, at + new Vector3(-0.12f, 1.12f, -0.08f), 0.45f, t.Accent, t.FireCore);
            k.Halo(s.Static, at + new Vector3(0, 1.55f, -0.25f), 2.6f, t.Accent.WithAlpha(0.32f));
            k.Pool(s.Static, at, 3.8f, t.Accent.WithAlpha(0.22f));
            k.Shadow(s.Static, at, 0.9f, 0.5f);
        }

        /// <summary>A magic circle on the floor, turning slowly and breathing light.</summary>
        private void RuneCircle(Segment s)
        {
            // A dark breath under the lines keeps them teal on the maroon cloth instead of pink.
            var color = Sigil.WithAlpha(0.7f);
            Kit.Shadow(s.Static, new Vector3(0, 0.035f, 2f), 3.1f, 0.5f);
            var circle = Kit.LiveShine(s.Live, WorldMeshes.RuneCircle, new Vector3(0, 0.06f, 2f), new Vector3(2.7f, 1f, 2.7f), color);
            s.Motion.Spin(circle, Vector3.up, 9f, s.Phase());
            s.Motion.Pulse(circle.GetComponent<Renderer>(), color, 0.3f, 1.4f, s.Phase());
            Kit.Pool(s.Static, new Vector3(0, 0.04f, 2f), 3.4f, Sigil.WithAlpha(0.12f));
        }

        private void Lectern(Segment s, int side)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "Lectern", new Vector3(side * 2.0f, 0, s.Range(1.2f, 2.8f)), new Vector3(0, side * 90f, 0));
            k.Box(p, new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.1f, 0.5f), DarkWood);
            k.Box(p, new Vector3(0, 0.55f, 0), new Vector3(0.16f, 1.0f, 0.16f), TableWood);
            k.Box(p, new Vector3(0, 0.16f, 0), new Vector3(0.3f, 0.12f, 0.28f), TableWood);
            var top = k.Pivot(p, "Top", new Vector3(0, 1.08f, 0), new Vector3(-28f, 0, 0));
            k.Box(top, Vector3.zero, new Vector3(0.62f, 0.06f, 0.46f), DarkWood);
            OpenBook(top, BookColors[s.Pick(BookColors.Length)], 0.06f);
            k.Shadow(s.Static, p.localPosition, 1.1f, 0.45f);
            Candles(s, new Vector3(side * 2.35f, 0, p.localPosition.z + 0.5f), 2, 0.15f, pool: false, scale: 0.8f);
        }

        private void Globe(Segment s, int side)
        {
            var k = Kit;
            var at = new Vector3(side * 2.0f, 0, s.Range(1.2f, 2.8f));
            k.Prism(s.Static, 6, at + Vector3.up * 0.05f, new Vector3(0.56f, 0.1f, 0.56f), DarkWood);
            k.Can(s.Static, at + Vector3.up * 0.42f, new Vector3(0.08f, 0.36f, 0.08f), TableWood);
            k.Ball(s.Static, at + Vector3.up * 0.79f, Vector3.one * 0.13f, OldGold);
            k.Ball(s.Static, at + Vector3.up * 1.15f, Vector3.one * 0.62f, Palette.Hex(0x34548A));
            k.Ball(s.Static, at + new Vector3(0.1f, 1.25f, -0.1f), new Vector3(0.36f, 0.3f, 0.36f), Palette.Hex(0xA88A5C));
            k.Ball(s.Static, at + new Vector3(-0.13f, 1.05f, -0.12f), new Vector3(0.3f, 0.22f, 0.3f), Palette.Hex(0x8E7450));
            k.Ring(s.Static, at + Vector3.up * 1.15f, new Vector3(0.8f, 0.6f, 0.8f), OldGold, new Vector3(90f, side * 30f, 23f));
            k.Shadow(s.Static, at, 1f, 0.45f);
        }

        /// <summary>A tower of books on the floor, each turned its own way, cream pages showing between the boards.</summary>
        private void BookStack(Segment s, Vector3 at)
        {
            int count = 4 + s.Pick(3);
            float y = 0;
            for (int i = 0; i < count; i++)
            {
                float h = s.Range(0.1f, 0.15f);
                float taper = 1f - i * 0.045f;
                var cover = Color.Lerp(BookColors[4 + s.Pick(BookColors.Length - 4)], Color.black, s.Range(0f, 0.2f));
                Volume(s.Static, at + new Vector3(s.Range(-0.04f, 0.04f), y, s.Range(-0.04f, 0.04f)),
                    new Vector3(s.Range(0.38f, 0.46f) * taper, h, s.Range(0.48f, 0.58f) * taper), cover, Color.Lerp(Parchment, ParchmentShade, 0.6f), s.Range(-22f, 22f) + (s.Chance(0.75f) ? 90f : 0f), 1);
                y += h;
            }

            Kit.Shadow(s.Static, at, 1.05f, 0.45f);
        }

        /// <summary>Books adrift above the hall, each bobbing and turning on its own clock. Over the lane they keep above the tallest boss's head.</summary>
        private void FloatingBooks(Segment s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = s.Range(-2.2f, 2.2f);
                float y = Mathf.Abs(x) < LaneHalfWidth + 0.35f ? s.Range(HeadRoom + 0.35f, HeadRoom + 0.8f) : s.Range(3.3f, 5.3f);
                var p = Kit.Pivot(s.Live, "Book", new Vector3(x, y, s.Range(0.3f, 3.7f)), new Vector3(s.Range(-18f, 18f), s.Range(0f, 360f), s.Range(-12f, 12f)));
                var mesh = _floating[s.Pick(_floating.Length)];
                if (mesh != null) Kit.Instance(p, mesh, Vector3.zero, Vector3.zero, Vector3.one * s.Range(0.9f, 1.25f));
                Kit.Halo(s.Static, p.localPosition + new Vector3(0, 0, 0.1f), 0.95f, Sigil.WithAlpha(0.09f));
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
