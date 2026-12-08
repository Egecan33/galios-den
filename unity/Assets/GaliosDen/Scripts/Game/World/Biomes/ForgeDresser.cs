using System.Collections.Generic;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 7-9, after the concept view. A forge vaulted with ember-red arches
    /// of rounded blocks like a spine, each springing from a stacked brick pier;
    /// riveted plum iron plates underfoot with lava glowing along both edges of
    /// the lane and through the cracks; copper pipes and a furnace with a
    /// burning grate in the walls; chains and caged fires swinging overhead;
    /// skulls, bones and dark rock along the walls; a carved gate with teal
    /// sigils at the far end. The ossuary bands of skulls and the old bone
    /// pillars still turn up. Embers rise the whole way.
    /// </summary>
    internal sealed class ForgeDresser : BiomeDresser
    {
        private const float PillarX = 2.62f;
        private const float PierWidth = 0.86f;
        private const float RibBase = 3.4f;
        private const float RibTop = 6.6f;
        private const float LavaLineX = 1.42f;

        private static readonly Color Lava = Palette.Hex(0xFF4A10);
        private static readonly Color LavaBed = Palette.Hex(0xB8300A);
        private static readonly Color LavaHot = Palette.Hex(0xFFC24A);
        private static readonly Color IronDark = Palette.Hex(0x2A2628);
        private static readonly Color Brick = Palette.Hex(0xB2564C);
        private static readonly Color BrickLight = Palette.Hex(0xD8785C);
        private static readonly Color BrickDark = Palette.Hex(0x6E2C3C);
        private static readonly Color LavaGlow = Palette.Hex(0xB04A10);
        private static readonly Color Copper = Palette.Hex(0x9A4A30);
        private static readonly Color Rivet = Palette.Hex(0x2B1A26);
        private static readonly Color GateEyes = Palette.Hex(0x2A9A9A);
        private static readonly Color GateDoor = Palette.Hex(0xA8581A);

        private readonly List<Vector3> _seams = new List<Vector3>();
        private Mesh _chainLong;
        private Mesh _chainShort;
        private Mesh _cage;

        public ForgeDresser(WorldKit kit) : base(kit)
        {
        }

        public override BiomeId Biome => BiomeId.OssuaryForge;

        public override void Release()
        {
            WorldKit.Discard(_chainLong);
            WorldKit.Discard(_chainShort);
            WorldKit.Discard(_cage);
            _chainLong = _chainShort = _cage = null;
        }

        protected override void BuildModels(BiomeTheme theme)
        {
            _chainLong = Kit.Model("Chain Long", root => Chain(root, 13, true));
            _chainShort = Kit.Model("Chain Short", root => Chain(root, 7, true));
            _cage = Kit.Model("Cage", root =>
            {
                Chain(root, 5, false);
                Kit.Can(root, new Vector3(0, -0.62f, 0), new Vector3(0.7f, 0.03f, 0.7f), IronDark);
                Kit.Can(root, new Vector3(0, -1.72f, 0), new Vector3(0.74f, 0.04f, 0.74f), IronDark);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    Kit.Box(root, new Vector3(Mathf.Cos(a) * 0.34f, -1.17f, Mathf.Sin(a) * 0.34f), new Vector3(0.035f, 1.1f, 0.035f), IronDark);
                }

                Kit.Cone(root, new Vector3(0, -0.5f, 0), new Vector3(0.74f, 0.25f, 0.74f), IronDark);
                Kit.Ball(root, new Vector3(0.05f, -1.55f, 0.05f), new Vector3(0.28f, 0.24f, 0.3f), Bone);
                Kit.Pill(root, new Vector3(-0.1f, -1.64f, -0.08f), new Vector3(0.06f, 0.2f, 0.06f), BoneShade, new Vector3(0, 30f, 80f));
            });
        }

        public override void Motes(BiomeTheme theme, out Color color, out float rate, out float size)
        {
            color = Palette.Hex(0xB59A8A).WithAlpha(0.3f);
            rate = 7f;
            size = 0.06f;
        }

        public override void Accent(BiomeTheme theme, out Color color, out float rate, out bool rising)
        {
            color = theme.Mote;
            rate = 24f;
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

            // Floor: riveted iron plates over lava, glowing through the seams and along both edges of the lane.
            k.Box(s.Static, new Vector3(0, -0.3f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.2f, 0.4f, Length), LavaBed, default, 0.7f);
            _seams.Clear();
            Slabs(s, 2, 2f, t.Ground, t.GroundLight, 0.1f, 0.4f, _seams);
            Rivets(s);
            k.Shine(s.Static, SeamGlow(s, _seams, 0.35f, Lava.WithAlpha(0.1f)), Vector3.zero, Vector3.one, Color.white);
            LavaLines(s);
            if (s.Chance(0.45f)) Crack(s);

            // A thin lava seam where floor meets wall, rimmed with rock.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * (WallFace - 0.12f), -0.02f, Length * 0.5f), new Vector3(0.22f, 0.06f, Length + 0.02f), LavaGlow, default, 0.9f);
                for (int i = 0; i < 3; i++)
                {
                    k.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * (WallFace - 0.45f), 0.05f, 0.9f + i * 1.2f + s.Range(-0.2f, 0.2f)),
                        new Vector3(0.5f, 0.3f, 0.6f) * s.Range(0.8f, 1.2f), Color.Lerp(t.StoneDark, t.Stone, s.Next()), new Vector3(0, s.Range(0f, 360f), 0));
                }
            }

            // Walls: dark rock behind brick piers, pipes, now and then an ossuary band of skulls.
            WallMass(s, RibTop + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                RockWall(s, side);
                bool skulls = (s.Variant + (side > 0 ? 1 : 0)) % 3 == 0;
                if (skulls)
                {
                    SkullWall(s, side);
                    BonePillar(s, side * PillarX, 0f);
                }
                else
                {
                    Pipes(s, side);
                    BrickPier(s, side * PillarX, 0f);
                }
            }

            Arch(s, 0f, PillarX, RibBase, RibTop, 0.6f, 0.9f, 11, Brick, BrickLight);
            Vault(s, PillarX + 0.2f, RibBase, RibTop + 0.4f, 0.6f, 9, t.StoneDark);

            // Props along the walls.
            int furnaceSide = (s.Index & 1) == 0 ? -1 : 1;
            bool furnace = s.Variant % 3 == 0;
            if (furnace) Furnace(s, furnaceSide);
            switch (s.Variant % 4)
            {
                case 0:
                    SkullAndBones(s, new Vector3(-furnaceSide * s.Range(1.6f, 1.9f), 0, s.Range(1.4f, 2.6f)), 1.1f, s.Range(-40f, 40f));
                    break;
                case 1:
                    BonePile(s, new Vector3(-furnaceSide * 1.85f, 0, s.Range(1f, 3f)), 1.2f);
                    BrokenSword(s, new Vector3(furnaceSide * 1.8f, 0, s.Range(0.9f, 1.4f)));
                    break;
                case 2:
                    Brimstone(s, new Vector3(-furnaceSide * 1.95f, 0, s.Range(1f, 3f)));
                    SkullAndBones(s, new Vector3(furnaceSide * 1.7f, 0, s.Range(2.2f, 3.0f)), 1f, s.Range(-40f, 40f));
                    break;
                default:
                    SkullTotem(s, new Vector3(-furnaceSide * 1.9f, 0, s.Range(1.2f, 2.8f)));
                    break;
            }

            if (s.Chance(0.4f)) BonePile(s, new Vector3(furnaceSide * s.Range(1.6f, 1.9f), 0, s.Range(2.8f, 3.4f)), 0.7f);

            // Chains and caged fires swinging overhead, always beside the lane.
            int chainSide = s.Side();
            HangChain(s, new Vector3(chainSide * s.Range(1.75f, 2.1f), RibTop + 0.6f, s.Range(0.8f, 3.2f)), s.Chance(0.5f) ? _chainLong : _chainShort);
            if (s.Variant % 2 == 1) CageLantern(s, new Vector3(-chainSide * 1.9f, 5.35f, s.Range(1.6f, 2.4f)));
            else if (s.Chance(0.5f)) HangChain(s, new Vector3(-chainSide * s.Range(1.8f, 2.2f), RibTop + 0.6f, s.Range(0.8f, 3.2f)), _chainShort);

            // One real light every other segment, low and hot, by the furnace side.
            if ((s.Index & 1) == 0)
            {
                var lamp = k.Lamp(s.Live, new Vector3(furnaceSide * 2.0f, 1.6f, 2f), t.Fire, 6.5f, 0.75f);
                s.Motion.Flicker(lamp, 0.22f, s.Phase());
            }
        }

        /// <summary>A pier of stacked ember bricks, each course a little offset, under a capital the arch springs from.</summary>
        private void BrickPier(Segment s, float x, float z)
        {
            var k = Kit;
            float y = 0f;
            int course = 0;
            while (y < RibBase - 0.3f)
            {
                float h = s.Range(0.36f, 0.44f);
                float shift = (course & 1) == 0 ? 0.04f : -0.04f;
                var tone = Color.Lerp(BrickDark, Brick, s.Range(0.35f, 1f));
                k.Box(s.Static, new Vector3(x + shift, y + h * 0.5f, z + shift), new Vector3(PierWidth + s.Range(-0.04f, 0.06f), h - 0.05f, PierWidth), tone);
                y += h;
                course++;
            }

            k.Box(s.Static, new Vector3(x, RibBase - 0.15f, z), new Vector3(PierWidth + 0.24f, 0.3f, PierWidth + 0.24f), BrickLight);
            k.Box(s.Static, new Vector3(x, 0.12f, z), new Vector3(PierWidth + 0.2f, 0.24f, PierWidth + 0.2f), BrickDark);
        }

        /// <summary>Two copper pipes along the wall with flanged joints, one now and then bending down into the floor.</summary>
        private void Pipes(Segment s, int side)
        {
            var k = Kit;
            float x = side * (WallFace - 0.22f);
            for (int i = 0; i < 2; i++)
            {
                float y = 1.35f + i * 0.62f;
                float r = i == 0 ? 0.3f : 0.22f;
                k.Can(s.Static, new Vector3(x, y, Length * 0.5f), new Vector3(r, Length * 0.5f, r), Color.Lerp(Copper, BrickDark, i * 0.3f), new Vector3(90f, 0, 0));
                k.Can(s.Static, new Vector3(x, y, 1.0f + i * 1.6f), new Vector3(r + 0.1f, 0.06f, r + 0.1f), IronDark, new Vector3(90f, 0, 0));
            }

            if (s.Chance(0.4f))
            {
                float z = s.Range(1.3f, 2.7f);
                k.Can(s.Static, new Vector3(x - side * 0.05f, 0.67f, z), new Vector3(0.24f, 0.68f, 0.24f), Copper);
                k.Can(s.Static, new Vector3(x - side * 0.05f, 0.1f, z), new Vector3(0.36f, 0.06f, 0.36f), IronDark);
            }
        }

        /// <summary>A furnace built into the wall: a stone housing, a hood, and a grate with the fire roaring behind it.</summary>
        private void Furnace(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            float z = 2f;
            float x = side * (WallFace - 0.6f);
            k.Box(s.Static, new Vector3(x, 0.85f, z), new Vector3(1.3f, 1.7f, 1.9f), t.StoneLight);
            k.Box(s.Static, new Vector3(x, 1.78f, z), new Vector3(1.45f, 0.2f, 2.05f), BrickLight);
            k.Box(s.Static, new Vector3(x + side * 0.15f, 2.4f, z), new Vector3(1.0f, 1.1f, 1.4f), t.Stone);
            k.Box(s.Static, new Vector3(x - side * 0.66f, 0.88f, z), new Vector3(0.04f, 1.0f, 1.2f), LavaGlow, default, 1.3f);
            for (int i = 0; i < 6; i++)
            {
                k.Box(s.Static, new Vector3(x - side * 0.7f, 0.88f, z - 0.5f + i * 0.2f), new Vector3(0.07f, 1.06f, 0.07f), IronDark);
            }

            k.Box(s.Static, new Vector3(x - side * 0.7f, 1.42f, z), new Vector3(0.1f, 0.12f, 1.3f), IronDark);
            k.Box(s.Static, new Vector3(x - side * 0.7f, 0.33f, z), new Vector3(0.1f, 0.12f, 1.3f), IronDark);
            k.Halo(s.Static, new Vector3(x - side * 1.0f, 0.95f, z - 0.2f), 2.6f, Lava.WithAlpha(0.4f));
            k.Pool(s.Static, new Vector3(x - side * 1.1f, 0, z), 2.6f, Lava.WithAlpha(0.18f));
        }

        /// <summary>A caged fire hanging on a chain: the cage model with a live flame inside and a halo.</summary>
        private void CageLantern(Segment s, Vector3 top)
        {
            var t = s.Theme;
            if (_cage == null) return;
            var hang = Kit.Pivot(s.Live, "Cage", top, new Vector3(0, s.Range(0f, 360f), 0));
            Kit.Instance(hang, _cage, Vector3.zero, Vector3.zero, Vector3.one);
            Flame(s, hang, new Vector3(0, -1.66f, 0), 0.4f, t.Fire, t.FireCore);
            Kit.Halo(s.Static, top + new Vector3(0, -1.2f, -0.2f), 1.6f, t.Fire.WithAlpha(0.2f));
            s.Motion.Sway(hang, Vector3.forward, 2.5f, 0.6f, s.Phase());
        }

        /// <summary>Rivets at the corners of every plate.</summary>
        private void Rivets(Segment s)
        {
            for (int r = 0; r <= 2; r++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 2f + (((r + s.Index * 2) & 1) == 1 ? 1f : 0f);
                    if (Mathf.Abs(x) > HalfWidth - 0.2f) continue;
                    Kit.Prism(s.Static, 6, new Vector3(x - 0.2f, 0.02f, r * 2f + (r == 2 ? -0.2f : 0.2f)), new Vector3(0.1f, 0.05f, 0.1f), Rivet);
                    Kit.Prism(s.Static, 6, new Vector3(x + 0.2f, 0.02f, r * 2f + (r == 2 ? -0.2f : 0.2f)), new Vector3(0.1f, 0.05f, 0.1f), Rivet);
                }
            }
        }

        /// <summary>Lava glowing up through two long cracks along both edges of the lane, white-hot at the core.</summary>
        private void LavaLines(Segment s)
        {
            var k = Kit;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * LavaLineX, 0.01f, Length * 0.5f), new Vector3(0.09f, 0.03f, Length + 0.01f), LavaGlow, default, 0.9f);
            }

            if (k.Muted) return;
            var glow = new WorldMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                glow.SoftStroke(new Vector3(side * LavaLineX, 0.04f, 0), new Vector3(side * LavaLineX, 0.04f, Length), 0.42f, Lava.WithAlpha(0.32f), Vector3.up);
            }

            k.Shine(s.Static, s.Temporary(glow.ToMesh("Lava Lines")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>A jagged crack across the slabs with a white-hot core and a soft orange spill.</summary>
        private void Crack(Segment s)
        {
            var k = Kit;
            var points = new List<Vector3>();
            var p = new Vector3(s.Range(-1.8f, 1.8f), 0.012f, s.Range(0.3f, 1.2f));
            points.Add(p);
            int steps = 4 + s.Pick(3);
            for (int i = 0; i < steps; i++)
            {
                p += new Vector3(s.Range(-0.6f, 0.6f), 0, s.Range(0.35f, 0.6f));
                p.x = Mathf.Clamp(p.x, -2.1f, 2.1f);
                p.z = Mathf.Min(p.z, Length - 0.2f);
                points.Add(p);
            }

            for (int i = 0; i + 1 < points.Count; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var along = b - a;
                k.Box(s.Static, (a + b) * 0.5f, new Vector3(0.05f, 0.02f, along.magnitude + 0.03f), LavaGlow,
                    new Vector3(0, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0), 1.1f);
            }

            if (k.Muted) return;
            var glow = new WorldMeshBuilder();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                glow.SoftStroke(points[i] + Vector3.up * 0.02f, points[i + 1] + Vector3.up * 0.02f, 0.36f, Lava.WithAlpha(0.3f), Vector3.up);
            }

            k.Shine(s.Static, s.Temporary(glow.ToMesh("Crack")), Vector3.zero, Vector3.one, Color.white);
        }

        /// <summary>Big faceted boulders stacked against the wall, darker towards the top.</summary>
        private void RockWall(Segment s, int side)
        {
            for (int row = 0; row < 3; row++)
            {
                float z = s.Range(-0.4f, 0.2f);
                while (z < Length)
                {
                    float size = s.Range(1.3f, 1.9f);
                    var shade = Color.Lerp(s.Theme.StoneDark, Color.black, row * 0.12f);
                    var tone = Color.Lerp(shade, s.Theme.Stone, s.Range(0f, 0.7f));
                    Kit.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * (WallFace + 0.35f + s.Range(-0.1f, 0.15f)), 0.7f + row * 1.25f, z + size * 0.5f),
                        new Vector3(size * 0.8f, size, size), tone, new Vector3(s.Range(0f, 360f), s.Range(0f, 360f), s.Range(0f, 360f)));
                    z += size * 0.8f;
                }
            }
        }

        /// <summary>A recessed band of skulls packed in rows, the ossuary that names the place.</summary>
        private void SkullWall(Segment s, int side)
        {
            var k = Kit;
            const float y0 = 1.3f;
            k.Box(s.Static, new Vector3(side * (WallFace + 0.05f), y0 + 0.65f, Length * 0.5f), new Vector3(0.5f, 1.5f, 2.9f), s.Theme.Grout);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), y0 - 0.12f, Length * 0.5f), new Vector3(0.6f, 0.16f, 3.1f), BoneShade);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), y0 + 1.42f, Length * 0.5f), new Vector3(0.6f, 0.16f, 3.1f), BoneShade);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 6; i++)
                {
                    var c = Color.Lerp(Bone, BoneShade, s.Range(0f, 0.6f));
                    Skull(s.Static, new Vector3(side * (WallFace - 0.12f), y0 + row * 0.44f, 0.82f + i * 0.47f + (row & 1) * 0.2f), 0.36f,
                        side * -90f + s.Range(-15f, 15f), c, Palette.Night);
                }
            }
        }

        /// <summary>A column of stacked vertebrae with a skull on top.</summary>
        private void BonePillar(Segment s, float x, float z)
        {
            var k = Kit;
            float y = 0;
            int i = 0;
            while (y < RibBase - 0.2f)
            {
                bool disc = (i & 1) == 0;
                float h = disc ? 0.28f : 0.12f;
                var c = disc ? Color.Lerp(Bone, BoneShade, s.Range(0f, 0.4f)) : BoneShade;
                k.Prism(s.Static, 8, new Vector3(x, y + h * 0.5f, z), new Vector3(disc ? 0.66f : 0.46f, h, disc ? 0.66f : 0.46f), c, new Vector3(0, s.Range(0f, 45f), 0));
                y += h;
                i++;
            }

            Skull(s.Static, new Vector3(x, y, z), 0.5f, x > 0 ? -90f : 90f, Bone, Palette.Night);
        }

        /// <summary>A pole of stacked skulls whose sockets burn.</summary>
        private void SkullTotem(Segment s, Vector3 at)
        {
            var k = Kit;
            k.Can(s.Static, at + Vector3.up * 0.9f, new Vector3(0.09f, 0.9f, 0.09f), Palette.Wood);
            for (int i = 0; i < 3; i++)
            {
                var p = at + Vector3.up * (0.6f + i * 0.46f);
                Skull(s.Static, p, 0.42f, at.x > 0 ? -60f : 60f, Bone, Lava);
            }

            k.Halo(s.Static, at + new Vector3(0, 1.3f, -0.3f), 1.4f, Lava.WithAlpha(0.25f));
            k.Shadow(s.Static, at, 1f, 0.4f);
        }

        private void BrokenSword(Segment s, Vector3 at)
        {
            var p = Kit.Pivot(s.Static, "Sword", at, new Vector3(s.Range(-12f, 12f), s.Range(0f, 360f), s.Range(-14f, 14f)));
            Kit.Box(p, new Vector3(0, 0.35f, 0), new Vector3(0.1f, 0.8f, 0.03f), Palette.SteelDark);
            Kit.Box(p, new Vector3(0, 0.78f, 0), new Vector3(0.42f, 0.07f, 0.08f), IronDark);
            Kit.Box(p, new Vector3(0, 0.98f, 0), new Vector3(0.07f, 0.34f, 0.07f), Palette.Leather);
            Kit.Ball(p, new Vector3(0, 1.17f, 0), Vector3.one * 0.1f, IronDark);
        }

        /// <summary>A heap of rock still glowing from inside.</summary>
        private void Brimstone(Segment s, Vector3 at)
        {
            var k = Kit;
            for (int i = 0; i < 4; i++)
            {
                float size = s.Range(0.35f, 0.7f);
                var p = at + new Vector3(s.Range(-0.35f, 0.35f), size * 0.3f, s.Range(-0.35f, 0.35f));
                k.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), p, Vector3.one * size, Color.Lerp(s.Theme.StoneDark, Lava, 0.15f), new Vector3(0, s.Range(0f, 360f), 0));
                k.Ball(s.Static, p + Vector3.up * size * 0.25f, Vector3.one * size * 0.35f, LavaGlow, default, 1.2f);
            }

            k.Halo(s.Static, at + new Vector3(0, 0.6f, -0.2f), 1.6f, Lava.WithAlpha(0.3f));
            k.Pool(s.Static, at, 2.2f, Lava.WithAlpha(0.25f));
        }

        private void HangChain(Segment s, Vector3 top, Mesh model)
        {
            if (model == null) return;
            var hang = Kit.Pivot(s.Live, "Chain", top, new Vector3(0, s.Range(0f, 360f), 0));
            Kit.Instance(hang, model, Vector3.zero, Vector3.zero, Vector3.one);
            s.Motion.Sway(hang, Vector3.forward, s.Range(2f, 4f), s.Range(0.5f, 0.8f), s.Phase());
        }

        /// <summary>Alternating iron links hanging down from the origin, ending in a hook when asked.</summary>
        private void Chain(Transform root, int links, bool hook)
        {
            const float pitch = 0.22f;
            for (int i = 0; i < links; i++)
            {
                var euler = new Vector3(0, (i & 1) == 0 ? 0f : 90f, 90f);
                Kit.Ring(root, new Vector3(0, -i * pitch, 0), new Vector3(0.3f, 0.5f, 0.18f), IronDark, euler);
            }

            if (!hook) return;
            float end = -links * pitch;
            Kit.Box(root, new Vector3(0, end - 0.05f, 0), new Vector3(0.05f, 0.24f, 0.05f), IronDark);
            Kit.Ring(root, new Vector3(0.09f, end - 0.24f, 0), new Vector3(0.24f, 0.6f, 0.24f), IronDark, new Vector3(90f, 0, 0));
        }
    }
}
