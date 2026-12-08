using System.Collections.Generic;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 13 and below. A raw cave where pieces of every biome above have
    /// sunk and darkened: a toppled bookshelf, a split coffin, a marble stump,
    /// bones, chains. Glowing veins run through floor and walls, crystals grow
    /// from the rock, and shards of stone float. Each floor deeper is darker
    /// and its glow more saturated (see <see cref="BiomeTheme"/>).
    /// </summary>
    internal sealed class DeepDresser : BiomeDresser
    {
        private const float CaveSpring = 3.4f;
        private const float CaveApex = 6.2f;

        private static readonly Color[] SunkenBooks =
        {
            Palette.Hex(0x4A2330), Palette.Hex(0x5A4424), Palette.Hex(0x1F4744), Palette.Hex(0x2A2F4A),
        };

        private readonly List<Vector3> _seams = new List<Vector3>();
        private Mesh _chain;

        public DeepDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.Deep;

        public override void Release()
        {
            WorldKit.Discard(_chain);
            _chain = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            _chain = Kit.Model("Deep Chain", root =>
            {
                for (int i = 0; i < 10; i++)
                {
                    var euler = new Vector3(0, (i & 1) == 0 ? 0f : 90f, 90f);
                    Kit.Ring(root, new Vector3(0, -i * 0.22f, 0), new Vector3(0.3f, 0.5f, 0.18f), Palette.Hex(0x1E1B24), euler);
                }
            });
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = theme.AccentAlt.WithAlpha(0.45f);
            rate = 9f;
            size = 0.06f;
        }

        public override void Accent(BiomeTheme theme, out Color color, out float rate, out bool rising)
        {
            color = theme.Accent;
            rate = 12f;
            rising = true;
        }

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: broken dark slabs, the seams and a few veins glowing.
            Bed(s, Color.Lerp(t.Grout, t.Accent, 0.25f));
            _seams.Clear();
            Flagstones(s, 2, 3, 5, t.Ground, t.GroundLight, 3.2f, 0.1f, _seams);
            k.Shine(s.Static, SeamGlow(s, _seams, 0.3f, t.Accent.WithAlpha(0.1f)), Vector3.zero, Vector3.one, Color.white);
            Veins(s);
            WallShadows(s, 0.5f, 1.4f);

            // Walls: raw rock in a rough cave vault, stalactites, veins on the faces.
            WallMass(s, CaveApex + 1f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                CaveWall(s, side);
            }

            Vault(s, HalfWidth - 0.1f, CaveSpring, CaveApex, 0.4f, 7, t.StoneDark);
            for (int i = 0; i < 3; i++)
            {
                float x = s.Range(-2.2f, 2.2f);
                float h = s.Range(0.6f, 1.4f);
                k.Cone(s.Static, new Vector3(x, CaveApex - 0.4f - h * 0.5f + (Mathf.Abs(x) > 1.5f ? -0.8f : 0f), s.Range(0.3f, 3.7f)),
                    new Vector3(h * 0.4f, h, h * 0.4f), t.StoneDark, new Vector3(180f, 0, 0));
            }

            // Something sunk from above, darkened and half swallowed.
            int side0 = s.Side();
            switch (s.Variant % 5)
            {
                case 0:
                    SunkenShelf(s, side0);
                    break;
                case 1:
                    SplitCoffin(s, side0);
                    break;
                case 2:
                    MarbleStump(s, side0);
                    break;
                case 3:
                    BonePile(s, new Vector3(side0 * 1.9f, 0, s.Range(1f, 3f)), 1.2f);
                    break;
                default:
                    Crystals(s, new Vector3(side0 * 2.05f, 0, s.Range(1.2f, 2.8f)), 5, t.AccentAlt);
                    break;
            }

            Crystals(s, new Vector3(-side0 * s.Range(2.0f, 2.3f), 0, s.Range(0.6f, 3.4f)), 3 + s.Pick(2), s.Chance(0.5f) ? t.Accent : t.AccentAlt);

            if (s.Variant % 3 == 0) Shard(s, new Vector3(s.Range(-1.8f, 1.8f), s.Range(3.4f, 4.4f), s.Range(0.5f, 3.5f)));
            if (s.Variant % 4 == 2 && _chain != null)
            {
                var hang = k.Pivot(s.Live, "Chain", new Vector3(side0 * 1.7f, CaveApex, s.Range(0.5f, 3.5f)));
                k.Instance(hang, _chain, Vector3.zero, Vector3.zero, Vector3.one);
                s.Motion.Sway(hang, Vector3.forward, 2.5f, 0.5f, s.Phase());
            }

            var glow = (s.Index & 1) == 0 ? t.Accent : t.AccentAlt;
            var lamp = k.Lamp(s.Live, new Vector3(-side0 * 1.8f, 1.2f, 2f), glow, 6.5f, 1.5f);
            s.Motion.Flicker(lamp, 0.2f, s.Phase());
        }

        /// <summary>Branching veins across the floor: a hot thin core and a soft glow around it.</summary>
        private void Veins(Segment s)
        {
            var t = s.Theme;
            var k = Kit;
            var lines = new List<Vector3>();
            int veins = 1 + s.Pick(2);
            for (int v = 0; v < veins; v++)
            {
                var p = new Vector3(s.Range(-2.6f, 2.6f), 0.01f, s.Range(0f, 1f));
                for (int i = 0; i < 6; i++)
                {
                    var q = p + new Vector3(s.Range(-0.35f, 0.35f), 0, s.Range(0.3f, 0.6f));
                    q.x = Mathf.Clamp(q.x, -2.7f, 2.7f);
                    if (q.z > Length) break;
                    lines.Add(p);
                    lines.Add(q);
                    if (s.Chance(0.3f))
                    {
                        lines.Add(q);
                        lines.Add(q + new Vector3(s.Range(-0.6f, 0.6f), 0, s.Range(0.2f, 0.4f)));
                    }

                    p = q;
                }
            }

            var core = Color.Lerp(t.Accent, Color.white, 0.2f);
            for (int i = 0; i + 1 < lines.Count; i += 2)
            {
                var along = lines[i + 1] - lines[i];
                k.Box(s.Static, (lines[i] + lines[i + 1]) * 0.5f, new Vector3(0.03f, 0.02f, along.magnitude + 0.02f), core,
                    new Vector3(0, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0), 1.4f);
            }

            k.Shine(s.Static, SeamGlow(s, lines, 0.4f, t.Accent.WithAlpha(0.3f)), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>Jagged rock up the wall, with a vein of light climbing it now and then.</summary>
        private void CaveWall(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            for (int row = 0; row < 3; row++)
            {
                float z = s.Range(-0.5f, 0f);
                while (z < Length)
                {
                    float size = s.Range(1.2f, 2.0f);
                    var tone = Color.Lerp(Color.Lerp(t.StoneDark, Color.black, row * 0.15f), t.Stone, s.Range(0f, 0.6f));
                    k.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * (WallFace + 0.3f - row * 0.15f + s.Range(-0.1f, 0.2f)), 0.6f + row * 1.2f, z + size * 0.5f),
                        new Vector3(size * 0.9f, size * 1.1f, size), tone, new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), s.Range(0f, 360f)));
                    z += size * 0.75f;
                }
            }

            if (!s.Chance(0.6f) || k.Muted) return;
            var b = new WorldMeshBuilder();
            var p = new Vector3(side * (WallFace - 0.3f), 0.1f, s.Range(0.5f, 3.5f));
            for (int i = 0; i < 5; i++)
            {
                var q = p + new Vector3(0, s.Range(0.5f, 0.8f), s.Range(-0.4f, 0.4f));
                b.SoftStroke(p, q, 0.3f, s.Theme.AccentAlt.WithAlpha(0.8f), Vector3.right);
                p = q;
            }

            k.Shine(s.Static, s.Temporary(b.ToMesh("Wall Vein")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>A cluster of glowing crystals with a halo and a pool of their colour.</summary>
        private void Crystals(Segment s, Vector3 at, int count, Color color)
        {
            var k = Kit;
            for (int i = 0; i < count; i++)
            {
                float h = i == 0 ? s.Range(0.9f, 1.3f) : s.Range(0.35f, 0.8f);
                float w = h * s.Range(0.3f, 0.4f);
                var p = at + new Vector3(s.Range(-0.3f, 0.3f), -h * 0.1f, s.Range(-0.3f, 0.3f));
                var lean = new Vector3(s.Range(-25f, 25f), s.Range(0f, 360f), s.Range(-25f, 25f));
                // The flame mesh, stretched, is a faceted point: a crystal that catches the light on one side.
                k.Solid(s.Static, WorldMeshes.Flame, p, new Vector3(w, h, w), Color.Lerp(color, Palette.Night, 0.35f), lean, 0.7f);
            }

            k.Halo(s.Static, at + new Vector3(0, 0.7f, -0.3f), 1.9f, color.WithAlpha(0.35f));
            k.Pool(s.Static, at, 2.6f, color.WithAlpha(0.28f));
        }

        /// <summary>A shelf from the Hex Library, tipped against the wall, a few dark books still on it.</summary>
        private void SunkenShelf(Segment s, int side)
        {
            var k = Kit;
            var wood = Palette.Hex(0x2A1C16);
            var p = k.Pivot(s.Static, "Shelf", new Vector3(side * 2.3f, 0, s.Range(1.2f, 2.8f)), new Vector3(0, 0, side * 14f));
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
            var p = k.Pivot(s.Static, "Coffin", new Vector3(side * 2.0f, 0, s.Range(1.2f, 2.8f)), new Vector3(0, s.Range(-20f, 20f), side * 6f));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(0, 0.18f, 0), new Vector3(0.8f, 0.36f, 1.9f), Palette.Hex(0x2B2024));
            k.Solid(p, WorldMeshes.Coffin, new Vector3(side * 0.4f, 0.12f, -0.2f), new Vector3(0.84f, 0.06f, 1.9f), Palette.Hex(0x352830), new Vector3(0, 0, -side * 70f));
            k.Box(p, new Vector3(0, 0.365f, 0.1f), new Vector3(0.36f, 0.012f, 1.05f), Color.Lerp(s.Theme.AccentAlt, Color.black, 0.3f), default, 0.9f);
            k.Halo(s.Static, p.localPosition + new Vector3(0, 0.6f, -0.4f), 1.6f, s.Theme.AccentAlt.WithAlpha(0.25f));
        }

        private void MarbleStump(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var at = new Vector3(side * 2.15f, 0, s.Range(1.2f, 2.8f));
            var marble = Palette.Hex(0x1C1A24);
            k.Prism(s.Static, 8, at + Vector3.up * 0.9f, new Vector3(0.72f, 1.8f, 0.72f), marble);
            k.Prism(s.Static, 8, at + Vector3.up * 0.14f, new Vector3(0.96f, 0.28f, 0.96f), Palette.Hex(0x2A2733));
            k.Prism(s.Static, 8, at + Vector3.up * 0.34f, new Vector3(0.84f, 0.08f, 0.84f), Palette.Hex(0x6B5A2A));
            k.Prism(s.Static, 8, at + new Vector3(-side * 0.9f, 0.3f, 0.6f), new Vector3(0.66f, 1.6f, 0.66f), marble, new Vector3(90f, s.Range(-30f, 30f), 0));
            k.Solid(s.Static, WorldMeshes.Pennant, at + new Vector3(-side * 0.38f, 1.7f, 0), new Vector3(0.5f, 0.6f, 1f), Palette.Hex(0x4A1424), new Vector3(0, side * 90f, 0));
            k.Rock(s.Static, 2, at + new Vector3(0, 1.85f, 0), new Vector3(0.6f, 0.3f, 0.6f), marble);
            k.Halo(s.Static, at + new Vector3(0, 1.2f, -0.4f), 1.4f, t.Accent.WithAlpha(0.12f));
        }

        /// <summary>A rock torn loose and floating, a vein of light through it, turning slowly.</summary>
        private void Shard(Segment s, Vector3 at)
        {
            var t = s.Theme;
            var p = Kit.Pivot(s.Live, "Shard", at, new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), 0));
            Kit.LiveSolid(p, WorldMeshes.Rock(s.Pick(WorldMeshes.RockVariants)), Vector3.zero, new Vector3(0.7f, 0.9f, 0.7f), t.Stone);
            Kit.LiveSolid(p, WorldMeshes.Prism(6), new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.95f, 0.12f), t.Accent, new Vector3(20f, 0, 0), 2f);
            s.Motion.Hover(p, 0.2f, 0.7f, s.Phase(), 40f);
        }
    }
}
