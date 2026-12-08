using System.Collections.Generic;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 7-9. A forge built inside something's ribcage: basalt slabs
    /// floating on lava that glows through every seam, lava channels along the
    /// walls, walls of stacked skulls, giant ribs overhead and chains swaying
    /// from the dark. Embers rise the whole way.
    /// </summary>
    internal sealed class ForgeDresser : BiomeDresser
    {
        private const float PillarX = 2.72f;
        private const float ChannelX = 2.5f;
        private const float RibBase = 3.3f;
        private const float RibTop = 6.2f;

        private static readonly Color Lava = Palette.Hex(0xFF4A10);
        private static readonly Color LavaBed = Palette.Hex(0xB8300A);
        private static readonly Color LavaHot = Palette.Hex(0xFFC24A);
        private static readonly Color IronDark = Palette.Hex(0x2A2628);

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

        public override void Dress(Segment s)
        {
            var t = s.Theme;
            var k = Kit;

            // Floor: basalt slabs over lava, which shows and glows in every seam.
            k.Box(s.Static, new Vector3(0, -0.3f, Length * 0.5f), new Vector3(HalfWidth * 2f + 0.2f, 0.4f, Length), LavaBed, default, 1.3f);
            _seams.Clear();
            Flagstones(s, 2, 3, 4, t.Ground, t.GroundLight, 2.2f, 0.12f, _seams);
            k.Shine(s.Static, SeamGlow(s, _seams, 0.5f, Lava.WithAlpha(0.28f)), Vector3.zero, Vector3.one, Color.white);
            if (s.Chance(0.6f)) Crack(s);

            // Lava channels along both walls, rimmed with rock.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s.Static, new Vector3(side * ChannelX, -0.12f, Length * 0.5f), new Vector3(0.6f, 0.1f, Length + 0.02f), LavaHot, default, 2.8f);
                for (int i = 0; i < 5; i++)
                {
                    k.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * (ChannelX - 0.42f), 0.02f, 0.4f + i * 0.8f + s.Range(-0.1f, 0.1f)),
                        new Vector3(0.4f, 0.22f, 0.55f) * s.Range(0.8f, 1.2f), Color.Lerp(t.StoneDark, t.Stone, s.Next()), new Vector3(0, s.Range(0f, 360f), 0));
                }
            }

            var glow = new WorldMeshBuilder();
            if (!k.Muted)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    glow.SoftStroke(new Vector3(side * ChannelX, 0.06f, 0), new Vector3(side * ChannelX, 0.06f, Length), 1.6f, Lava.WithAlpha(0.6f), Vector3.up);
                    glow.SoftStroke(new Vector3(side * (WallFace - 0.02f), 0.2f, 0), new Vector3(side * (WallFace - 0.02f), 0.2f, Length), 1.4f, Lava.WithAlpha(0.35f), Vector3.right);
                }

                k.Shine(s.Static, s.Temporary(glow.ToMesh("Channel Glow")), Vector3.zero, Vector3.one, Color.white);
            }

            // Walls: rough rock with an ossuary band of skulls.
            WallMass(s, RibTop + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                RockWall(s, side);
                if ((s.Variant + (side > 0 ? 1 : 0)) % 2 == 0) SkullWall(s, side);
                BonePillar(s, side * PillarX, 0f);
                Rib(s, side, 0f);
            }

            Vault(s, PillarX + 0.2f, RibBase, RibTop + 0.6f, 0.6f, 8, t.StoneDark);
            for (int i = 0; i < 3; i++)
            {
                var c = Color.Lerp(Bone, BoneShade, 0.3f);
                k.Prism(s.Static, 8, new Vector3(0, RibTop + 0.55f, 0.15f + i * 0.5f - 0.5f), new Vector3(0.6f, 0.26f, 0.6f), c, new Vector3(90f, 0, 0));
            }

            // Props.
            switch (s.Variant % 3)
            {
                case 0:
                    SkullTotem(s, new Vector3(s.Side() * 1.85f, 0, s.Range(1f, 3f)));
                    break;
                case 1:
                    BonePile(s, new Vector3(s.Side() * 1.8f, 0, s.Range(1f, 3f)), 1.3f);
                    BrokenSword(s, new Vector3(s.Side() * 1.75f, 0, s.Range(0.6f, 3.4f)));
                    break;
                default:
                    Brimstone(s, new Vector3(s.Side() * 1.9f, 0, s.Range(1f, 3f)));
                    break;
            }

            if (s.Chance(0.5f)) BonePile(s, new Vector3(s.Side() * s.Range(1.5f, 2f), 0, s.Range(0.4f, 3.6f)), 0.8f);

            // Chains (and now and then a cage) swaying from the dark.
            int chainSide = s.Side();
            HangChain(s, new Vector3(chainSide * s.Range(1.6f, 2.1f), RibTop + 1f, s.Range(0.5f, 3.5f)), s.Chance(0.5f) ? _chainLong : _chainShort);
            if (s.Variant % 4 == 1) HangChain(s, new Vector3(-chainSide * 1.9f, RibTop + 1f, 2.2f), _cage);
            else if (s.Chance(0.5f)) HangChain(s, new Vector3(-chainSide * s.Range(1.7f, 2.2f), RibTop + 1f, s.Range(0.5f, 3.5f)), _chainShort);

            // One low, hot light per segment, off the lava channel.
            int lampSide = (s.Index & 1) == 0 ? -1 : 1;
            var lamp = k.Lamp(s.Live, new Vector3(lampSide * 1.9f, 0.7f, 2f), t.Fire, 7f, 1.7f);
            s.Motion.Flicker(lamp, 0.25f, s.Phase());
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
                k.Box(s.Static, (a + b) * 0.5f, new Vector3(0.05f, 0.02f, along.magnitude + 0.03f), LavaHot,
                    new Vector3(0, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0), 3f);
            }

            if (k.Muted) return;
            var glow = new WorldMeshBuilder();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                glow.SoftStroke(points[i] + Vector3.up * 0.02f, points[i + 1] + Vector3.up * 0.02f, 0.5f, Lava.WithAlpha(0.7f), Vector3.up);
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

        /// <summary>One giant rib rising from the wall and curving in over the corridor.</summary>
        private void Rib(Segment s, int side, float z)
        {
            const int pieces = 7;
            for (int i = 0; i < pieces; i++)
            {
                float a0 = i / (float)pieces * Mathf.PI * 0.5f;
                float a1 = (i + 1) / (float)pieces * Mathf.PI * 0.5f;
                // A quarter ellipse: steep off the wall, curling in at the top.
                var p0 = new Vector3(side * (PillarX - (1f - Mathf.Cos(a0)) * (PillarX - 0.55f)), RibBase + Mathf.Sin(a0) * (RibTop - RibBase), z);
                var p1 = new Vector3(side * (PillarX - (1f - Mathf.Cos(a1)) * (PillarX - 0.55f)), RibBase + Mathf.Sin(a1) * (RibTop - RibBase), z);
                var along = p1 - p0;
                float thickness = Mathf.Lerp(0.42f, 0.22f, i / (float)pieces);
                Kit.Pill(s.Static, (p0 + p1) * 0.5f, new Vector3(thickness, along.magnitude * 0.62f, thickness * 0.9f), Color.Lerp(Bone, BoneShade, i * 0.08f),
                    Quaternion.FromToRotation(Vector3.up, along).eulerAngles);
            }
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
                k.Ball(s.Static, p + Vector3.up * size * 0.25f, Vector3.one * size * 0.35f, LavaHot, default, 2.5f);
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
