using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Floors 7-9, after the concept view. A dark vault carried like a rib cage:
    /// slim ember ribs of cut blocks spring from stacked piers and stop short of
    /// a spine of vertebrae down the crown; big riveted plum iron plates
    /// underfoot, with lava showing only in short channels either side of the
    /// lane; pipes from pier to pier, a furnace turned towards the hero, an
    /// anvil with a blade still glowing on it; chains and amber lanterns
    /// overhead; skulls, bones and dark rock along the walls; a carved gate
    /// with teal sigils at the far end. Bands of skulls in the walls name the
    /// place. Embers rise the whole way.
    /// </summary>
    internal sealed class ForgeDresser : BiomeDresser
    {
        private const float PillarX = 2.62f;
        private const float PierWidth = 0.86f;
        private const float RibBase = 3.4f;
        private const float RibTop = 6.6f;
        private const float LavaLineX = 1.46f;
        private const float ChannelWidth = 0.17f;

        private static readonly Color Lava = Palette.Hex(0xFF5A14);
        private static readonly Color LavaHot = Palette.Hex(0xFFB040);
        private static readonly Color IronDark = Palette.Hex(0x2A2230);
        private static readonly Color IronEdge = Palette.Hex(0x54405A);
        private static readonly Color Brick = Palette.Hex(0xC46553);
        private static readonly Color BrickLight = Palette.Hex(0xEC8C68);
        private static readonly Color BrickDark = Palette.Hex(0x88424F);
        private static readonly Color LavaGlow = Palette.Hex(0xD0500E);
        private static readonly Color Copper = Palette.Hex(0x9A4A30);
        private static readonly Color LampGlass = Palette.Hex(0xE8922E);
        private static readonly Color GateEyes = Palette.Hex(0x2A9A9A);
        private static readonly Color GateDoor = Palette.Hex(0xA8581A);

        private Mesh _chainLong;
        private Mesh _chainShort;
        private Mesh _cage;

        public ForgeDresser(WorldKit kit) : base(kit)
        {
        }

        public override void Paints(BiomeTheme theme)
        {
            base.Paints(theme);
            WorldSurface.DeclareMix(SurfaceKind.Stone, BrickLight, BrickDark);
            WorldSurface.DeclareMix(SurfaceKind.Metal, Copper, Color.Lerp(Copper, Brick, 0.8f));
            WorldSurface.Declare(SurfaceKind.Metal, IronDark, IronEdge);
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
            _cage = Kit.Model("Forge Lantern", root =>
            {
                // A heavy six-sided lamp on a chain; the glass glows by itself, so it needs no live flame.
                Chain(root, 8, false);
                Kit.Cone(root, new Vector3(0, -1.64f, 0), new Vector3(0.62f, 0.26f, 0.62f), IronDark);
                Kit.Prism(root, 6, new Vector3(0, -1.79f, 0), new Vector3(0.64f, 0.08f, 0.64f), IronDark);
                Kit.Prism(root, 6, new Vector3(0, -2.06f, 0), new Vector3(0.46f, 0.5f, 0.46f), LampGlass, default, 0.8f);
                Kit.Prism(root, 6, new Vector3(0, -2.06f, 0), new Vector3(0.5f, 0.045f, 0.5f), IronDark);
                Kit.Prism(root, 6, new Vector3(0, -2.34f, 0), new Vector3(0.58f, 0.09f, 0.58f), IronDark);
                Kit.Cone(root, new Vector3(0, -2.44f, 0), new Vector3(0.3f, 0.14f, 0.3f), IronDark, new Vector3(180f, 0, 0));
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.5f) * 60f * Mathf.Deg2Rad;
                    Kit.Box(root, new Vector3(Mathf.Cos(a) * 0.24f, -2.06f, Mathf.Sin(a) * 0.24f), new Vector3(0.045f, 0.54f, 0.045f), IronDark);
                }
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

            // Floor: big riveted iron plates with dark joints; lava only in a short channel either side of the lane.
            Bed(s, t.Grout);
            Plates(s);
            Channels(s);
            WallShadows(s, 0.4f, 1.5f);

            // Walls: dark rock behind stacked piers, pipes between them, now and then an ossuary band of skulls.
            int furnaceSide = (s.Index & 1) == 0 ? -1 : 1;
            bool furnace = s.Variant % 3 == 0;
            bool skulls = s.Variant % 4 == 2;
            WallMass(s, RibTop + 1.5f, t.StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                RockWall(s, side);
                Pier(s, side);
                if (skulls && side == -furnaceSide) SkullWall(s, side);
                else if (!furnace || side != furnaceSide) Pipes(s, side);
                Rubble(s, side);
            }

            Ribs(s);
            Vault(s, PillarX + 0.2f, RibBase, RibTop + 0.4f, 0.6f, 9, Color.Lerp(t.Ground, t.GroundLight, 0.4f));

            // One clear thing per side: the furnace, and across from it an anvil, a sword or old bones.
            if (furnace) Furnace(s, furnaceSide);
            switch (s.Variant % 4)
            {
                case 0:
                    SkullAndBones(s, new Vector3(-furnaceSide * s.Range(1.75f, 1.95f), 0, s.Range(1.4f, 2.6f)), 1.1f, s.Range(-40f, 40f));
                    break;
                case 1:
                    Anvil(s, new Vector3(-furnaceSide * 2.05f, 0, s.Range(1.7f, 2.3f)));
                    break;
                case 2:
                    SkullAndBones(s, new Vector3(-furnaceSide * 1.8f, 0, s.Range(2.2f, 3.0f)), 1f, s.Range(-40f, 40f));
                    break;
                default:
                    BonePile(s, new Vector3(-furnaceSide * 1.95f, 0, s.Range(1.2f, 1.8f)), 1.1f);
                    BrokenSword(s, new Vector3(-furnaceSide * 1.9f, 0, s.Range(2.5f, 3f)));
                    break;
            }

            // Chains and lanterns swinging overhead, always beside the lane.
            int chainSide = s.Side();
            HangChain(s, new Vector3(chainSide * s.Range(1.75f, 2.1f), RibTop + 0.6f, s.Range(0.8f, 3.2f)), s.Chance(0.5f) ? _chainLong : _chainShort);
            if (s.Variant % 2 == 1) HangLantern(s, new Vector3(-chainSide * 1.95f, 6.6f, s.Range(1.6f, 2.4f)));

            // One real light every other segment, low and hot, by the furnace side.
            if ((s.Index & 1) == 0)
            {
                var lamp = k.Lamp(s.Live, new Vector3(furnaceSide * 1.7f, 1.5f, 1.6f), t.Fire, 6.5f, 0.75f);
                s.Motion.Flicker(lamp, 0.22f, s.Phase());
            }
        }

        /// <summary>
        /// Two rows of iron plates per segment. In the first the middle plate is
        /// the lane itself, with a lava channel in the joint on each side; the
        /// second row covers the channels and breaks its joints elsewhere.
        /// </summary>
        private void Plates(Segment s)
        {
            float middle = s.Range(-0.5f, 0.5f);
            Plate(s, -HalfWidth, -LavaLineX - ChannelWidth * 0.5f, 0f);
            Plate(s, -LavaLineX + ChannelWidth * 0.5f, LavaLineX - ChannelWidth * 0.5f, 0f);
            Plate(s, LavaLineX + ChannelWidth * 0.5f, HalfWidth, 0f);
            Plate(s, -HalfWidth, middle, 2f);
            Plate(s, middle, HalfWidth, 2f);
        }

        private void Plate(Segment s, float x0, float x1, float z0)
        {
            var t = s.Theme;
            const float gap = 0.05f, row = 2f;
            var tone = Color.Lerp(t.GroundLight, t.StoneLight, s.Range(0.05f, 0.4f));
            float sink = s.Range(0.004f, 0.02f);
            float width = x1 - x0 - gap;
            var centre = new Vector3((x0 + x1) * 0.5f, -0.1f - sink, z0 + row * 0.5f);
            Masonry.Block(Kit, s, s.Static, centre, new Vector3(width, 0.2f, row - gap), 0.03f, Color.Lerp(tone, Color.white, 0.07f), 0.92f);
            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    var at = centre + new Vector3(ix * (width * 0.5f - 0.17f), 0.105f, iz * (row * 0.5f - 0.2f));
                    Kit.Prism(s.Static, 6, at, new Vector3(0.15f, 0.045f, 0.15f), Color.Lerp(tone, Color.white, 0.05f));
                }
            }
        }

        /// <summary>The lava channels: a dull crust, a bright core running down the middle, and a soft spill of light on the iron.</summary>
        private void Channels(Segment s)
        {
            var k = Kit;
            const float z = 1f, length = 1.94f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * LavaLineX;
                k.Box(s.Static, new Vector3(x, -0.12f, z), new Vector3(ChannelWidth + 0.04f, 0.14f, length), LavaGlow, default, 0.55f);
                k.Box(s.Static, new Vector3(x, -0.11f, z), new Vector3(0.085f, 0.14f, length), LavaHot, default, 0.6f);
            }

            if (k.Muted) return;
            var glow = new WorldMeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * LavaLineX;
                glow.SoftStroke(new Vector3(x, 0.03f, 0.1f), new Vector3(x, 0.03f, 1.9f), 0.95f, Warm(Lava).WithAlpha(0.3f), Vector3.up);
            }

            k.Haze(s.Static, s.Temporary(glow.ToMesh("Channel Glow")), Vector3.zero, Vector3.one, Color.white);
            for (int side = -1; side <= 1; side += 2)
            {
                // Upright and faint: the bake reads it as a lamp and warms the stone around it from below.
                k.Halo(s.Static, new Vector3(side * (LavaLineX + 0.35f), 0.25f, 0.7f), 1.5f, Lava.WithAlpha(0.13f));
            }
        }

        /// <summary>A pier of stacked ember blocks, broad and narrow by turns like vertebrae, under a bevelled capital.</summary>
        private void Pier(Segment s, int side)
        {
            var k = Kit;
            float x = side * PillarX;
            const int courses = 7;
            float top = RibBase - 0.42f;
            float h = top / courses;
            for (int i = 0; i < courses; i++)
            {
                bool broad = (i & 1) == 0;
                float width = broad ? PierWidth + 0.06f : PierWidth - 0.14f;
                var tone = Color.Lerp(BrickLight, BrickDark, i * 0.07f + s.Range(0f, 0.3f));
                Masonry.Block(k, s, s.Static, new Vector3(x, h * (i + 0.5f), 0f), new Vector3(width, h - 0.02f, width), 0.05f, tone, 0.86f, underside: true);
            }

            Masonry.Block(k, s, s.Static, new Vector3(x, RibBase - 0.21f, 0f), new Vector3(PierWidth + 0.26f, 0.42f, PierWidth + 0.2f), 0.12f, BrickLight, 0.88f, underside: true);
            FootShadow(s, s.Static, new Vector3(x, 0, 0), PierWidth, PierWidth, 0.55f, 0.35f);

            // Firelight climbing the pier from the floor, on the face that looks down the corridor.
            float half = PierWidth * 0.5f + 0.045f;
            LitFace(s, new Vector3(x - half, 0.02f, -half), Vector3.right, Vector3.up, half * 2f, 1.5f, new Vector3(x - side * 0.5f, 0f, -half - 0.25f), 1.5f, Lava, 0.5f);
        }

        /// <summary>
        /// The rib cage: from each pier five cut blocks curve up and stop short
        /// of the crown, where a spine of vertebrae runs the length of the hall.
        /// </summary>
        private void Ribs(Segment s)
        {
            var k = Kit;
            const int stones = 13;
            const float thickness = 0.44f;
            Vector3 On(float a, float lift) => new Vector3(-Mathf.Cos(a) * (PillarX + lift - 0.18f), RibBase + Mathf.Sin(a) * (RibTop - RibBase + lift), 0f);
            for (int i = 0; i < stones; i++)
            {
                float a0 = Mathf.PI * i / stones + 0.006f;
                float a1 = Mathf.PI * (i + 1) / stones - 0.006f;
                float height = Mathf.Sin((a0 + a1) * 0.5f);
                var tone = Color.Lerp(BrickLight, BrickDark, height * 0.5f + s.Range(-0.08f, 0.12f));
                if (i == stones / 2) continue;

                // The last block before the gap tapers like the end of a rib.
                bool leftEnd = i == stones / 2 - 1, rightEnd = i == stones / 2 + 1;
                float from = leftEnd ? 0f : rightEnd ? 0.1f : 0f, to = leftEnd ? 0.1f : 0f;
                Masonry.Voussoir(k, s, s.Static, On(a0, from), On(a1, to), On(a1, thickness - to), On(a0, thickness - from), 0.56f, 0.07f, tone, 0.86f);
            }

            var bone = Color.Lerp(Brick, BrickDark, 0.35f);
            Masonry.Block(k, s, s.Static, new Vector3(0, RibTop + 0.2f, 0f), new Vector3(0.74f, 0.6f, 0.7f), 0.14f, Color.Lerp(bone, BrickLight, 0.3f), 0.86f, underside: true);
            for (int i = 0; i < 3; i++)
            {
                Masonry.Block(k, s, s.Static, new Vector3(0, RibTop + 0.34f, 1f + i), new Vector3(0.5f, 0.42f, 0.62f), 0.1f, bone, 0.86f, underside: true);
            }
        }

        /// <summary>Dark faceted rock at the foot of the wall and a few chips on the plates.</summary>
        private void Rubble(Segment s, int side)
        {
            var t = s.Theme;
            for (int i = 0; i < 2; i++)
            {
                float size = s.Range(0.55f, 0.95f);
                Kit.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * (WallFace - 0.28f), size * 0.25f, 1.1f + i * 1.7f + s.Range(-0.3f, 0.3f)),
                    new Vector3(0.8f, 1f, 1f) * size, Color.Lerp(t.StoneDark, t.Stone, s.Range(0.2f, 0.7f)), new Vector3(s.Range(-20f, 20f), s.Range(0f, 360f), 0));
            }

            float chip = s.Range(0.2f, 0.34f);
            Kit.Rock(s.Static, s.Pick(WorldMeshes.RockVariants), new Vector3(side * s.Range(1.75f, 2.1f), 0.03f, s.Range(0.7f, 3.4f)), new Vector3(chip, chip * 0.45f, chip * 0.8f),
                Color.Lerp(t.StoneDark, t.Stone, 0.5f), new Vector3(0, s.Range(0f, 360f), 0));
        }

        /// <summary>Two thick pipes from pier to pier, bolted to a plate at each end, with collars between.</summary>
        private void Pipes(Segment s, int side)
        {
            var k = Kit;
            float x = side * (PillarX + 0.02f);
            float half = PierWidth * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float y = 1.5f + i * 0.62f;
                var tone = Color.Lerp(Copper, Brick, 0.35f + i * 0.2f);
                k.Can(s.Static, new Vector3(x, y, Length * 0.5f), new Vector3(0.3f, Length * 0.5f, 0.3f), tone, new Vector3(90f, 0, 0));
                for (int c = 0; c < 3; c++)
                {
                    k.Can(s.Static, new Vector3(x, y, 1.15f + c * 0.85f), new Vector3(0.38f, 0.07f, 0.38f), Color.Lerp(tone, BrickDark, 0.35f), new Vector3(90f, 0, 0));
                }
            }

            for (int end = 0; end < 2; end++)
            {
                Masonry.Block(k, s, s.Static, new Vector3(x, 1.81f, end == 0 ? half + 0.05f : Length - half - 0.05f), new Vector3(0.54f, 1.16f, 0.1f), 0.03f, BrickDark, 0.72f, underside: true);
            }
        }

        /// <summary>
        /// A cast-iron furnace against the wall, turned a little towards the
        /// hero: a stepped foot, a bevelled body, a cut-cornered frame around a
        /// grate of white-hot bars, and a hood running up into the dark.
        /// </summary>
        private void Furnace(Segment s, int side)
        {
            var t = s.Theme;
            var k = Kit;
            var p = k.Pivot(s.Static, "Furnace", new Vector3(side * 2.5f, 0, 2.15f), new Vector3(0, side * 32f, 0));
            var iron = Color.Lerp(IronEdge, t.StoneLight, 0.35f);
            Masonry.Block(k, s, p, new Vector3(0, 0.14f, 0), new Vector3(1.5f, 0.28f, 1.15f), 0.05f, iron, 0.62f);
            Masonry.Block(k, s, p, new Vector3(0, 0.94f, 0.02f), new Vector3(1.36f, 1.32f, 1.0f), 0.1f, iron, 0.6f);
            Masonry.Block(k, s, p, new Vector3(0, 1.68f, 0), new Vector3(1.5f, 0.18f, 1.14f), 0.05f, iron, 0.7f, underside: true);
            Masonry.Lid(k, s, p, new Vector3(0, 1.77f, 0), new Vector2(1.3f, 0.98f), new Vector2(0.56f, 0.5f), 0.6f, iron, 0.62f);
            Masonry.Block(k, s, p, new Vector3(0, 3.1f, 0.06f), new Vector3(0.5f, 1.7f, 0.46f), 0.05f, iron, 0.55f);
            k.Can(s.Static, new Vector3(side * 2.5f, 2.62f, 2.2f), new Vector3(0.66f, 0.05f, 0.66f), IronDark);

            // The mouth: embers behind, bright bars in front, a heavy frame with cut corners.
            const float front = -0.5f, y = 0.96f;
            k.Box(p, new Vector3(0, y, front), new Vector3(0.96f, 0.86f, 0.05f), LavaGlow, default, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                k.Can(p, new Vector3(-0.34f + i * 0.17f, y, front - 0.04f), new Vector3(0.085f, 0.42f, 0.085f), LavaHot, default, 0.55f);
            }

            for (int i = -1; i <= 1; i += 2)
            {
                k.Box(p, new Vector3(0, y + i * 0.46f, front - 0.05f), new Vector3(0.84f, 0.13f, 0.16f), IronEdge);
                k.Box(p, new Vector3(i * 0.5f, y, front - 0.05f), new Vector3(0.13f, 0.7f, 0.16f), IronEdge);
                for (int j = -1; j <= 1; j += 2)
                {
                    k.Box(p, new Vector3(i * 0.44f, y + j * 0.4f, front - 0.055f), new Vector3(0.13f, 0.28f, 0.17f), IronEdge, new Vector3(0, 0, i * j * 45f));
                }
            }

            FootShadow(s, p, Vector3.zero, 1.5f, 1.15f, 0.6f, 0.4f);
            var mouth = p.TransformDirection(Vector3.back);
            var at = p.localPosition + mouth * 0.85f;
            k.Halo(s.Static, at + new Vector3(0, y, -0.1f), 2.2f, Lava.WithAlpha(0.26f));
            FloorPool(s.Static, p.localPosition + mouth * 1.05f, 1.15f, 0.95f, t.Fire, 0.6f);
        }

        /// <summary>An anvil on a stump with a half-made blade cooling across it.</summary>
        private void Anvil(Segment s, Vector3 at)
        {
            var k = Kit;
            var p = k.Pivot(s.Static, "Anvil", at, new Vector3(0, s.Range(-25f, 25f), 0));
            k.Prism(p, 8, new Vector3(0, 0.2f, 0), new Vector3(0.74f, 0.4f, 0.74f), Palette.Hex(0x4A3034));
            k.Prism(p, 8, new Vector3(0, 0.3f, 0), new Vector3(0.79f, 0.07f, 0.79f), IronDark);
            var iron = Palette.Hex(0x7A6480);
            Masonry.Block(k, s, p, new Vector3(0, 0.46f, 0), new Vector3(0.52f, 0.13f, 0.38f), 0.03f, iron, 0.66f);
            k.Box(p, new Vector3(0, 0.61f, 0), new Vector3(0.28f, 0.2f, 0.24f), IronDark);
            Masonry.Block(k, s, p, new Vector3(0.06f, 0.8f, 0), new Vector3(0.68f, 0.22f, 0.34f), 0.04f, iron, 0.7f, underside: true);
            k.Cone(p, new Vector3(-0.46f, 0.82f, 0), new Vector3(0.24f, 0.4f, 0.26f), Color.Lerp(iron, IronDark, 0.35f), new Vector3(0, 0, 90f));
            k.Box(p, new Vector3(0.08f, 0.93f, -0.06f), new Vector3(0.1f, 0.03f, 0.8f), LavaHot, new Vector3(0, 24f, 0), 0.5f);
            k.Box(p, new Vector3(0.25f, 0.93f, 0.34f), new Vector3(0.07f, 0.05f, 0.3f), IronDark, new Vector3(0, 24f, 0));
            k.Halo(s.Static, at + new Vector3(0, 0.98f, -0.3f), 1.0f, Lava.WithAlpha(0.2f));
            FootShadow(s, p, Vector3.zero, 0.66f, 0.66f, 0.6f, 0.35f);
        }

        /// <summary>A lantern swinging on its chain: one shared mesh, its glow baked into the segment.</summary>
        private void HangLantern(Segment s, Vector3 top)
        {
            var t = s.Theme;
            if (_cage == null) return;
            var hang = Kit.Pivot(s.Live, "Lantern", top, new Vector3(0, s.Range(0f, 360f), 0));
            Kit.Instance(hang, _cage, Vector3.zero, Vector3.zero, Vector3.one);
            Kit.Halo(s.Static, top + new Vector3(0, -2.06f, 0.1f), 2.1f, t.Fire.WithAlpha(0.32f));
            FloorPool(s.Static, new Vector3(top.x, 0, top.z), 1.0f, 0.9f, t.Fire, 0.3f);
            s.Motion.Sway(hang, Vector3.forward, 2f, 0.6f, s.Phase());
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
                    var shade = Color.Lerp(s.Theme.StoneDark, Color.black, row * 0.08f);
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
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), y0 - 0.12f, Length * 0.5f), new Vector3(0.6f, 0.16f, 3.1f), Brick);
            k.Box(s.Static, new Vector3(side * (WallFace - 0.05f), y0 + 1.42f, Length * 0.5f), new Vector3(0.6f, 0.16f, 3.1f), Brick);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 6; i++)
                {
                    var c = Color.Lerp(BoneShade, BrickDark, s.Range(0.1f, 0.5f));
                    Skull(s.Static, new Vector3(side * (WallFace - 0.12f), y0 + row * 0.44f, 0.82f + i * 0.47f + (row & 1) * 0.2f), 0.36f,
                        side * -90f + s.Range(-15f, 15f), c, Palette.Night);
                }
            }
        }

        private void BrokenSword(Segment s, Vector3 at)
        {
            var p = Kit.Pivot(s.Static, "Sword", at, new Vector3(s.Range(-12f, 12f), s.Range(0f, 360f), s.Range(-14f, 14f)));
            Kit.Box(p, new Vector3(0, 0.35f, 0), new Vector3(0.1f, 0.8f, 0.03f), Palette.SteelDark);
            Kit.Box(p, new Vector3(0, 0.78f, 0), new Vector3(0.42f, 0.07f, 0.08f), IronDark);
            Kit.Box(p, new Vector3(0, 0.98f, 0), new Vector3(0.07f, 0.34f, 0.07f), Palette.Leather);
            Kit.Ball(p, new Vector3(0, 1.17f, 0), Vector3.one * 0.1f, IronDark);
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
