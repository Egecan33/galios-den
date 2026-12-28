using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Three of the den's bosses, built like the rest of the code-built cast
    /// (Galio has his own builder, the First Keeper its own file): the
    /// Hexmother, two tapered cones and a crescent staff; the Bone Colossus, a
    /// stack of separate rib bars on rounded bone legs; and the Shade Knight,
    /// compact, a dark round helm with amber eyes. Each is modelled at a
    /// person's scale and grown to its boss size by the build, which also sets
    /// the timing ring's size, so the fight spacing is what it was.
    /// <see cref="CastBuilder.Enemy"/> routes the boss kinds here.
    /// </summary>
    public sealed partial class EnemyModels
    {
        public const float HexmotherScale = 1.55f;
        public const float ColossusScale = 1.8f;
        public const float ShadeKnightScale = 1.4f;

        private static readonly Color HexViolet = Palette.Hex(0x66307A);
        private static readonly Color HexVioletDark = Palette.Hex(0x3A1C4A);
        private static readonly Color HexScarf = Palette.Hex(0xF1CE9D);
        private static readonly Color ColossusBone = Palette.Hex(0xE2CC9C);
        private static readonly Color ColossusBoneShade = Palette.Hex(0xAD8E68);
        private static readonly Color BossJoints = Palette.Hex(0x35283A);
        private static readonly Color ShadeArmour = Palette.Hex(0x282238);
        private static readonly Color Danger = Palette.Hex(0xBD3650);
        private static readonly Color BossGold = Palette.Hex(0xE2A03A);
        private static readonly Color BossIron = Palette.Hex(0x4A4456);

        /// <summary>
        /// A straight strip from <paramref name="a"/> to <paramref name="b"/> with its flat side turned to
        /// <paramref name="outward"/>: a fold in cloth, a strap, a crack, a seam.
        /// </summary>
        private static void Strip(EnemyKit k, Transform pivot, Vector3 a, Vector3 b, Vector3 outward, float width, float depth, Color color, float emission = 0f)
        {
            var along = b - a;
            var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(outward, along).normalized, along.normalized);
            k.Box(pivot, (a + b) * 0.5f, new Vector3(width, along.magnitude, depth), color, turn.eulerAngles, emission);
        }

        /// <summary>A point of a stroke with its full width there.</summary>
        private static Vector4 Key(Vector3 at, float width) => new Vector4(at.x, at.y, at.z, width);

        /// <summary>A point on a round, slightly flattened body: <paramref name="degrees"/> counted from the front, positive to +X.</summary>
        private static Vector3 Around(float degrees, float radius, float y, float flatten = 0.92f)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, y, -Mathf.Cos(a) * radius * flatten);
        }

        // ---------- The Hexmother: two tapered cones, a bent hat, a crescent staff ----------

        /// <summary>The robe falls in twelve soft pleats; its gold border, the mantle and the sleeves are cut the same way.</summary>
        private static Mesh HexRobeMesh => SculptMeshes.Skirt("GD_HexRobe", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.47f, 0.1f), new Vector2(0.405f, 0.35f), new Vector2(0.34f, 0.6f), new Vector2(0.275f, 0.85f), new Vector2(0.22f, 1.05f),
            new Vector2(0.15f, 1.28f), new Vector2(0.02f, 1.32f),
        }, 12, 0.085f);

        private static Mesh HexHatMesh => SculptMeshes.Skirt("GD_HexHat", new[]
        {
            new Vector2(0.27f, 0f), new Vector2(0.225f, 0.12f), new Vector2(0.2f, 0.25f), new Vector2(0.15f, 0.38f), new Vector2(0.115f, 0.5f), new Vector2(0.055f, 0.68f), new Vector2(0.01f, 0.7f),
        }, 5, 0.06f);

        private static Mesh HexHatTipMesh => ShapeMeshes.Lathe("GD_HexHatTip", new[]
        {
            new Vector2(0.065f, 0f), new Vector2(0.055f, 0.07f), new Vector2(0.036f, 0.16f), new Vector2(0f, 0.28f),
        }, 14, false);

        private static Mesh HexHemMesh => SculptMeshes.Skirt("GD_HexHem", new[]
        {
            new Vector2(0.44f, 0f), new Vector2(0.518f, 0.002f), new Vector2(0.522f, 0.055f), new Vector2(0.44f, 0.088f),
        }, 12, 0.085f, 0f, 4, true);

        private static Mesh HexMantleMesh => SculptMeshes.Skirt("GD_HexMantle", new[]
        {
            new Vector2(0.39f, -0.05f), new Vector2(0.375f, 0.05f), new Vector2(0.33f, 0.16f), new Vector2(0.21f, 0.27f), new Vector2(0.02f, 0.3f),
        }, 9, 0.07f);

        private static Mesh HexMantleTrimMesh => SculptMeshes.Skirt("GD_HexMantleTrim", new[]
        {
            new Vector2(0.36f, -0.055f), new Vector2(0.408f, -0.05f), new Vector2(0.405f, -0.012f), new Vector2(0.365f, 0.0f),
        }, 9, 0.07f, 0f, 4, true);

        private static Mesh HexBrimMesh => ShapeMeshes.Lathe("GD_HexBrim", new[]
        {
            new Vector2(0.4f, -0.02f), new Vector2(0.445f, -0.012f), new Vector2(0.44f, 0.012f), new Vector2(0.26f, 0.05f), new Vector2(0f, 0.06f),
        }, 26, false);

        private static Mesh HexSleeveMesh => SculptMeshes.Skirt("GD_HexSleeve", new[]
        {
            new Vector2(0.155f, 0f), new Vector2(0.13f, 0.07f), new Vector2(0.1f, 0.16f), new Vector2(0.075f, 0.26f), new Vector2(0.01f, 0.28f),
        }, 7, 0.09f);

        private static Mesh HexCuffMesh => SculptMeshes.Skirt("GD_HexCuff", new[]
        {
            new Vector2(0.13f, -0.004f), new Vector2(0.162f, 0f), new Vector2(0.158f, 0.03f), new Vector2(0.13f, 0.036f),
        }, 7, 0.09f, 0f, 4, true);

        /// <summary>A bell sleeve with a gold edge and a dark mouth, the hand coming out of it.</summary>
        private static void Sleeve(EnemyKit k, Transform arm)
        {
            k.Custom(arm, HexSleeveMesh, new Vector3(0, -0.485f, 0), Vector3.one, HexViolet);
            k.Custom(arm, HexCuffMesh, new Vector3(0, -0.487f, 0), Vector3.one, BossGold);
            k.Can(arm, new Vector3(0, -0.478f, 0), new Vector3(0.25f, 0.008f, 0.25f), Hex(0x24102E));
        }

        /// <summary>The Hexmother: a robe cone, a hat cone bent at the tip with an ivory bead, a crescent staff held clear of the robe.</summary>
        public CharacterRig Hexmother(Transform parent)
        {
            var f = Begin(parent, "Hexmother");
            var k = f.Kit;
            var rig = f.Rig;
            var skin = Hex(0xF2C9A6);
            var skinShade = Hex(0xD9A584);
            var hand = Hex(0xB58AD8);
            var bead = Hex(0x8E4FBF);
            var orb = Hex(0xC59BFF);
            var wood = Hex(0x6B4A2E);
            var gold = Hex(0xE8AA43);
            var ivory = Hex(0xF4E6CC);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.02f, 0));
            rig.body = body;
            k.Custom(body, HexRobeMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), HexViolet);
            k.Custom(body, HexHemMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), BossGold);
            k.Can(body, new Vector3(0, 0.012f, 0), new Vector3(0.94f, 0.012f, 0.87f), Hex(0x24102E));
            // The hex signs: small violet lights sewn above the hem.
            for (int i = -1; i <= 1; i++)
            {
                k.Custom(body, ShapeMeshes.Gem, Around(i * 36f, 0.462f, 0.2f), new Vector3(0.075f, 0.11f, 0.035f), Hex(0xA56CF0), new Vector3(0, -i * 36f, 0), 0.6f);
            }

            // A short mantle over the shoulders, its edge trimmed in gold.
            k.Custom(body, HexMantleMesh, new Vector3(0, 0.98f, 0), new Vector3(1f, 1f, 0.84f), HexVioletDark);
            k.Custom(body, HexMantleTrimMesh, new Vector3(0, 0.98f, 0), new Vector3(1f, 1f, 0.84f), BossGold);
            // A belt of beads with one hex charm hanging from it.
            k.Ring(body, new Vector3(0, 0.76f, 0), new Vector3(0.6f, 0.3f, 0.555f), Hex(0x2C1638));
            k.Custom(body, ShapeMeshes.Gem, new Vector3(0.2f, 0.69f, -0.245f), new Vector3(0.09f, 0.13f, 0.06f), Hex(0x6FE0B4), new Vector3(180, 0, 0), 0.5f);
            // The long scarf: wrapped at the neck, both ends down the front of the robe, fringed.
            k.Ring(body, new Vector3(0, 1.24f, 0), new Vector3(0.4f, 0.5f, 0.38f), HexScarf);
            k.Ring(body, new Vector3(0, 1.2f, 0), new Vector3(0.45f, 0.36f, 0.42f), Hex(0xD0A46E));
            for (int s = -1; s <= 1; s += 2)
            {
                // Each end leaves the wrap, falls over the mantle's edge and swings free over the pleats, with a red border and a fringe.
                bool long1 = s < 0;
                float end = long1 ? 0.55f : 0.68f;
                float x = long1 ? -0.062f : 0.072f;
                var wool = long1 ? HexScarf : Hex(0xDDB47E);
                k.Stroke(body, new[]
                {
                    new Vector4(x * 0.6f, 1.22f, -0.17f, 0.1f), new Vector4(x, 1.12f, -0.285f, 0.115f), new Vector4(x * 1.05f, 0.95f, -0.36f, 0.12f),
                    new Vector4(x * 0.95f, 0.8f, -0.36f, 0.12f), new Vector4(x * 1.15f, end, -0.42f + (long1 ? 0f : 0.03f), 0.135f),
                }, 0.24f, Vector3.back, wool, steps: 3, sides: 8, square: 4f);
                for (int i = 0; i < 2; i++)
                {
                    k.Box(body, new Vector3(x * 1.1f, end + 0.05f + i * 0.05f, -0.424f + (long1 ? 0f : 0.03f) + i * 0.013f), new Vector3(0.142f, 0.02f, 0.034f), Danger, new Vector3(14, 0, 0));
                }

                for (int i = -1; i <= 1; i++)
                {
                    k.Stroke(body, new[] { new Vector4(x * 1.15f + i * 0.042f, end + 0.01f, -0.42f + (long1 ? 0f : 0.03f), 0.035f), new Vector4(x * 1.15f + i * 0.048f, end - 0.075f, -0.435f + (long1 ? 0f : 0.03f), 0.022f) }, 0.8f, Vector3.back, wool, steps: 1, sides: 5);
                }
            }

            var head = Part(f, body, "Head", new Vector3(0, 1.44f, -0.02f));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.36f, 0.38f, 0.34f), skin);
            k.Ball(head, new Vector3(0, -0.15f, -0.07f), new Vector3(0.17f, 0.13f, 0.16f), skin);
            // A long nose that droops to a red tip with a wart on it, sharp cheekbones, brows that sweep up like wings.
            k.Stroke(head, new[]
            {
                new Vector4(0, 0.075f, -0.145f, 0.05f), new Vector4(0, 0.02f, -0.2f, 0.07f), new Vector4(0, -0.03f, -0.265f, 0.082f), new Vector4(0, -0.075f, -0.31f, 0.075f), new Vector4(0, -0.115f, -0.315f, 0.03f),
            }, 0.95f, Vector3.right, skin, Hex(0xD98670), steps: 3, sides: 9);
            k.Ball(head, new Vector3(0.03f, -0.045f, -0.305f), Vector3.one * 0.028f, Hex(0x9A5A66));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.108f * s, -0.05f, -0.12f), new Vector3(0.1f, 0.07f, 0.09f), Hex(0xE9A58C), new Vector3(0, 0, 18f * s));
                k.Ball(head, new Vector3(0.185f * s, -0.01f, 0.0f), new Vector3(0.04f, 0.09f, 0.07f), skinShade);
                k.Stroke(head, new[]
                {
                    new Vector4(0.018f * s, 0.098f, -0.192f, 0.026f), new Vector4(0.075f * s, 0.108f, -0.19f, 0.036f), new Vector4(0.13f * s, 0.142f, -0.158f, 0.026f), new Vector4(0.172f * s, 0.178f, -0.115f, 0.004f),
                }, 0.8f, Vector3.back, Hex(0x8E80A4), steps: 2);
                // A heavy violet lid over each eye.
                k.Ball(head, new Vector3(0.078f * s, 0.078f, -0.15f), new Vector3(0.118f, 0.07f, 0.095f), Hex(0x8A4E96), new Vector3(0, 0, 14f * s));
                // Grey locks either side of the face and down the back, tucked under the hat, each to its own point.
                for (int i = 0; i < 4; i++)
                {
                    float a = (56f + i * 32f) * Mathf.Deg2Rad;
                    float len = 0.36f + 0.05f * (i % 2) + 0.02f * i;
                    var out1 = new Vector3(Mathf.Sin(a) * s, 0, -Mathf.Cos(a));
                    k.Stroke(head, new[]
                    {
                        Key(out1 * 0.17f + new Vector3(0, 0.1f, 0), 0.09f), Key(out1 * 0.205f + new Vector3(0, -0.04f, 0), 0.12f), Key(out1 * 0.215f + new Vector3(0, -len * 0.55f, 0), 0.1f), Key(out1 * 0.2f + new Vector3(0.02f, -len, 0), 0.012f),
                    }, 0.62f, out1, i % 2 == 0 ? Hex(0xCFC4D8) : Hex(0xB3A6C2), Hex(0x8F82A6), steps: 2);
                }
            }

            CartoonEyes(f, head, new Vector3(0, 0.04f, -0.152f), 0.078f, 0.105f, Hex(0x7A3FC0), 0.4f);
            // A crooked smile that knows something, one tooth in it, and a sharp chin.
            k.Stroke(head, new[]
            {
                new Vector4(-0.075f, -0.122f, -0.142f, 0.006f), new Vector4(-0.035f, -0.142f, -0.165f, 0.017f), new Vector4(0.02f, -0.142f, -0.168f, 0.019f), new Vector4(0.07f, -0.115f, -0.15f, 0.013f), new Vector4(0.092f, -0.088f, -0.135f, 0.004f),
            }, 1f, Vector3.back, Hex(0x5A2438), steps: 2);
            k.Block(head, new Vector3(0.026f, -0.15f, -0.172f), new Vector3(0.022f, 0.024f, 0.012f), ivory, bevel: 0.004f);
            k.Ball(head, new Vector3(0, -0.2f, -0.115f), new Vector3(0.09f, 0.08f, 0.09f), skin);

            // The hat: a wide brim with a dark underside, a gold band with a moon on it, the cone, and a tip that bends off on its own pivot.
            k.Custom(head, HexBrimMesh, new Vector3(0, 0.15f, 0), Vector3.one, HexViolet, new Vector3(-3, 0, 2));
            k.Can(head, new Vector3(0, 0.137f, 0), new Vector3(0.8f, 0.01f, 0.8f), Hex(0x24102E), new Vector3(-3, 0, 2));
            k.Can(head, new Vector3(0, 0.2f, 0), new Vector3(0.525f, 0.032f, 0.525f), BossGold, new Vector3(-6, 0, 4));
            k.Arc(head, new Vector3(0.0f, 0.228f, -0.282f), new Vector2(0.05f, 0.055f), 60f, 300f, 7, new Vector2(0.028f, 0.03f), Hex(0xFFE3A0), default, 0.5f);
            var hatTurn = Quaternion.Euler(-6, 0, 4);
            k.Custom(head, HexHatMesh, new Vector3(0, 0.17f, 0), Vector3.one, HexViolet, hatTurn.eulerAngles);
            // Two creases where the felt has folded, and a patch.
            k.Ring(head, new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.34f, 0), new Vector3(0.325f, 0.16f, 0.325f), HexVioletDark, (hatTurn * Quaternion.Euler(9, 0, 7)).eulerAngles);
            k.Ring(head, new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.53f, 0), new Vector3(0.19f, 0.13f, 0.19f), HexVioletDark, (hatTurn * Quaternion.Euler(-8, 0, -9)).eulerAngles);
            k.Box(head, new Vector3(0.115f, 0.36f, -0.142f), new Vector3(0.09f, 0.09f, 0.03f), Hex(0x8E4FA0), new Vector3(20, -40, 12));
            var tip = Part(f, head, "HatTip", new Vector3(0, 0.17f, 0) + hatTurn * new Vector3(0, 0.66f, 0));
            var bend = Quaternion.Euler(24, 0, -28);
            k.Custom(tip, HexHatTipMesh, Vector3.zero, Vector3.one, HexViolet, bend.eulerAngles);
            k.Ball(tip, bend * new Vector3(0, 0.29f, 0), Vector3.one * 0.1f, ivory);
            rig.wobblers.Add(tip);

            // The staff hand reaches out to the side, so the crescent staff stands clear of the robe.
            var staffArm = Arm(f, body, "StaffArm", new Vector3(-0.29f, 1.12f, 0), HexViolet, 0.13f, 0.24f, new Vector3(0, 0, -20));
            rig.weaponArm = staffArm;
            rig.weaponRest = new Vector3(0, 0, -20);
            rig.weaponRaised = new Vector3(-120, 0, -14);
            rig.weaponStruck = new Vector3(45, 0, -20);
            Sleeve(k, staffArm);
            Fist(k, staffArm, new Vector3(0, -0.52f, 0), 0.115f, hand, -1, new Vector3(90, 0, 0));
            var staff = Pivot(f, staffArm, "Staff", new Vector3(0, -0.52f, -0.02f), new Vector3(0, 0, 20));
            // The staff stands on the floor; two oversized beads sit below the crescent.
            k.Can(staff, new Vector3(0, 0.3f, 0), new Vector3(0.055f, 0.94f, 0.055f), wood);
            k.Ball(staff, new Vector3(0, 0.6f, 0), Vector3.one * 0.21f, bead, emission: 0.35f);
            k.Ball(staff, new Vector3(0, 0.82f, 0), Vector3.one * 0.19f, bead, emission: 0.35f);
            foreach (float y in new[] { 0.48f, 0.712f, 0.935f, 1.16f }) k.Can(staff, new Vector3(0, y, 0), new Vector3(0.1f, 0.018f, 0.1f), gold);
            k.Can(staff, new Vector3(0, -0.6f, 0), new Vector3(0.075f, 0.045f, 0.075f), gold);
            k.Box(staff, new Vector3(0, 1.05f, 0), new Vector3(0.075f, 0.09f, 0.075f), Hex(0x4A3020), new Vector3(0, 45, 0));
            k.Arc(staff, new Vector3(0.03f, 1.38f, 0), new Vector2(0.15f, 0.17f), 62f, 308f, 13, new Vector2(0.062f, 0.075f), gold, default, 0.15f);
            k.Arc(staff, new Vector3(0.03f, 1.38f, 0), new Vector2(0.192f, 0.212f), 90f, 280f, 11, new Vector2(0.026f, 0.05f), Hex(0xA8662A));
            k.Ball(staff, new Vector3(0.05f, 1.38f, 0), Vector3.one * 0.14f, orb, emission: 1.2f);
            k.Ball(staff, new Vector3(0.035f, 1.405f, -0.045f), Vector3.one * 0.05f, Color.white, emission: 1.6f);
            Halo(f, staff, new Vector3(0.05f, 1.38f, -0.06f), 0.6f, new Color(0.75f, 0.5f, 1f, 0.36f), 0.25f, 0.8f);
            rig.castOrigin = Anchor(f, staff, "Orb", new Vector3(0.05f, 1.38f, 0));
            rig.weaponTip = rig.castOrigin;

            var hexArm = Arm(f, body, "HexArm", new Vector3(0.27f, 1.12f, 0), HexViolet, 0.13f, 0.24f, new Vector3(24, 0, 14));
            rig.offArm = hexArm;
            Sleeve(k, hexArm);
            Claw(k, hexArm, new Vector3(0, -0.52f, 0), 0.115f, hand, Hex(0x4A2060), 1);
            k.Ball(hexArm, new Vector3(0, -0.66f, -0.07f), Vector3.one * 0.1f, orb, emission: 1.5f);

            rig.bobSpeed = 1.0f;
            rig.ringScale = 1.3f;
            return Finish(f, 0.6f, new Vector3(0, 1.15f, 0), HexmotherScale);
        }

        // ---------- The Bone Colossus: separate rib bars, a square spine, rounded bone legs ----------

        /// <summary>An iron band with rolled edges, one unit wide and high.</summary>
        private static Mesh BossCuff => SculptMeshes.Hoop("GD_BossCuff", new[] { new Vector2(0.47f, -0.5f), new Vector2(0.5f, -0.3f), new Vector2(0.49f, 0f), new Vector2(0.5f, 0.3f), new Vector2(0.47f, 0.5f) }, 0.05f, 20);

        /// <summary>The Bone Colossus: a wide stack of rib bars with air between them, a soul-light behind them as the weak spot.</summary>
        public CharacterRig BoneColossus(Transform parent)
        {
            var f = Begin(parent, "BoneColossus");
            var k = f.Kit;
            var rig = f.Rig;
            var eye = Hex(0xE8344A);

            var crack = Hex(0x5E4238);
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.17f * side, 0.74f, 0));
                k.Custom(leg, SculptMeshes.Bone, new Vector3(0, -0.18f, 0), new Vector3(0.27f, 0.42f, 0.25f), ColossusBone);
                k.Ball(leg, new Vector3(0, -0.37f, -0.085f), new Vector3(0.15f, 0.15f, 0.09f), ColossusBone);
                k.Custom(leg, SculptMeshes.Bone, new Vector3(0.02f * side, -0.535f, 0), new Vector3(0.24f, 0.36f, 0.23f), ColossusBone);
                k.Custom(leg, SculptMeshes.Bone, new Vector3(-0.075f * side, -0.53f, 0.03f), new Vector3(0.1f, 0.34f, 0.1f), ColossusBoneShade);
                k.Custom(leg, BossCuff, new Vector3(0, -0.54f, 0), new Vector3(0.27f, 0.085f, 0.27f), BossIron);
                for (int i = -1; i <= 1; i++) k.Ball(leg, new Vector3(0.075f * i, -0.54f, -0.128f + 0.018f * i * i), Vector3.one * 0.036f, BossGold);
                // The foot: a heel, an instep, and three long toes that dig in.
                k.Ball(leg, new Vector3(0, -0.675f, 0.02f), new Vector3(0.2f, 0.13f, 0.2f), BossJoints);
                for (int t = -1; t <= 1; t++)
                {
                    k.Stroke(leg, new[]
                    {
                        new Vector4(0.045f * t, -0.66f, -0.02f, 0.1f), new Vector4(0.075f * t, -0.655f, -0.12f, 0.09f), new Vector4(0.095f * t, -0.695f, -0.2f, 0.085f), new Vector4(0.105f * t, -0.725f, -0.265f, 0.03f),
                    }, 0.95f, Vector3.up, ColossusBone, ColossusBoneShade, steps: 2, sides: 8);
                }

                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            // A pelvis with two flared wings and rounded joints, on the root so the legs swing beneath it.
            k.Block(f.Root, new Vector3(0, 0.8f, 0.03f), new Vector3(0.22f, 0.2f, 0.2f), ColossusBoneShade, bevel: 0.04f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(f.Root, new[]
                {
                    new Vector4(0.03f * s, 0.76f, -0.1f, 0.1f), new Vector4(0.13f * s, 0.8f, -0.115f, 0.15f), new Vector4(0.235f * s, 0.865f, -0.05f, 0.19f), new Vector4(0.24f * s, 0.88f, 0.06f, 0.17f), new Vector4(0.1f * s, 0.85f, 0.12f, 0.12f),
                }, 0.6f, new Vector3(0.7f * s, 0, -0.7f), ColossusBone, steps: 3, sides: 9, square: 2.6f);
                k.Ball(f.Root, new Vector3(0.17f * s, 0.75f, 0), new Vector3(0.2f, 0.18f, 0.2f), ColossusBoneShade);
            }

            k.Custom(f.Root, ShapeMeshes.Wedge, new Vector3(0, 0.71f, -0.02f), new Vector3(0.14f, 0.12f, 0.16f), ColossusBoneShade, new Vector3(0, 0, 180));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.86f, 0));
            rig.body = body;
            // A square spine up the back, one block per vertebra, each with a spur.
            for (int i = 0; i < 6; i++)
            {
                k.Block(body, new Vector3(0, 0.04f + i * 0.12f, 0.12f), new Vector3(0.15f, 0.09f, 0.14f), i % 2 == 0 ? ColossusBone : ColossusBoneShade, bevel: 0.022f);
                k.Stroke(body, new[] { new Vector4(0, 0.06f + i * 0.12f, 0.16f, 0.085f), new Vector4(0, 0.055f + i * 0.12f, 0.235f, 0.06f), new Vector4(0, 0.01f + i * 0.12f, 0.29f, 0.008f) }, 0.8f, Vector3.right, ColossusBone, ColossusBoneShade, steps: 2, sides: 7);
            }

            // Four pairs of ribs, each one bent from the spine round the side to the breast, dark air between them.
            // The two middle ones on the weapon side are broken off: the soul-light shows in the gap.
            for (int i = 0; i < 4; i++)
            {
                float y = 0.15f + i * 0.13f;
                float wide = 0.285f + i * 0.026f;
                for (int s = -1; s <= 1; s += 2)
                {
                    bool broken = s < 0 && (i == 1 || i == 2);
                    var keys = new[]
                    {
                        new Vector4(0.05f * s, y + 0.045f, 0.125f, 0.09f), new Vector4(wide * 0.7f * s, y + 0.07f, 0.14f, 0.1f), new Vector4(wide * 1.08f * s, y + 0.035f, 0.02f, 0.105f),
                        new Vector4(wide * 0.86f * s, y - 0.005f, -0.12f, 0.1f), broken ? new Vector4(wide * 0.56f * s, y - 0.03f + 0.03f * i, -0.18f, 0.05f) : i == 1 || i == 2 ? new Vector4(wide * 0.44f * s, y - 0.012f, -0.182f, 0.09f) : new Vector4(0.045f * s, y - 0.012f + (i == 0 ? 0.03f : 0f), -0.175f, 0.095f),
                    };
                    k.Stroke(body, keys, 1f, Vector3.up, i % 2 == 0 ? ColossusBone : Color.Lerp(ColossusBone, ColossusBoneShade, 0.28f), steps: 4, sides: 8, square: 3f);
                    if (broken) Teeth(k, body, new Vector3(wide * 0.52f * s, y - 0.045f + 0.03f * i, -0.186f), new Vector3(wide * 0.5f * s, y - 0.005f + 0.03f * i, -0.186f), 2, new Vector3(0.035f, 0.07f, 0.035f), ColossusBoneShade, new Vector3(-s, 0.1f, -0.15f));
                }
            }

            // The breast bone that ties them, with an iron clasp, and old cracks.
            k.Block(body, new Vector3(0, 0.555f, -0.185f), new Vector3(0.14f, 0.19f, 0.06f), ColossusBone, bevel: 0.024f);
            k.Block(body, new Vector3(0, 0.585f, -0.21f), new Vector3(0.2f, 0.06f, 0.035f), BossIron, bevel: 0.01f);
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.07f * s, 0.585f, -0.23f), Vector3.one * 0.034f, BossGold);
            Strip(k, body, new Vector3(-0.03f, 0.47f, -0.216f), new Vector3(0.015f, 0.54f, -0.216f), Vector3.back, 0.013f, 0.012f, crack);

            // Collar bones and a neck in two blocks.
            k.Block(body, new Vector3(0, 0.665f, 0.02f), new Vector3(0.5f, 0.11f, 0.26f), ColossusBoneShade, bevel: 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(body, new[]
                {
                    new Vector4(0.03f * s, 0.655f, -0.17f, 0.1f), new Vector4(0.17f * s, 0.69f, -0.165f, 0.085f), new Vector4(0.32f * s, 0.725f, -0.09f, 0.09f), new Vector4(0.45f * s, 0.71f, 0f, 0.13f),
                }, 0.95f, Vector3.up, ColossusBone, steps: 3, sides: 8, square: 2.6f);
                // The shoulder blade behind it.
                k.Block(body, new Vector3(0.25f * s, 0.52f, 0.19f), new Vector3(0.2f, 0.27f, 0.05f), ColossusBoneShade, new Vector3(8, -10f * s, 14f * s), bevel: 0.024f);
            }

            k.Block(body, new Vector3(0, 0.75f, 0.02f), new Vector3(0.17f, 0.07f, 0.17f), ColossusBone, bevel: 0.02f);
            k.Block(body, new Vector3(0, 0.81f, 0.02f), new Vector3(0.14f, 0.07f, 0.14f), ColossusBoneShade, bevel: 0.02f);

            // The weak spot: a red soul-light caged behind the ribs.
            var soul = Part(f, body, "Soul", new Vector3(0, 0.365f, -0.085f));
            k.Ball(soul, Vector3.zero, Vector3.one * 0.22f, Danger, emission: 0.9f);
            k.Ball(soul, new Vector3(0, 0.01f, -0.05f), Vector3.one * 0.125f, Hex(0xFF9A7A), emission: 1.1f);
            f.Life.Pulse(soul, 0.15f, 0.9f);
            rig.weakSpot = soul;

            var head = Part(f, body, "Head", new Vector3(0, 0.82f, 0));
            rig.head = head;
            k.Custom(head, SculptMeshes.Skull, new Vector3(0, 0.215f, 0), new Vector3(0.55f, 0.52f, 0.52f), ColossusBone);
            // The roof of the mouth, two rows of worn teeth on a curve with a gap in the lower one, and a heavy jaw hanging a little open.
            k.Ball(head, new Vector3(0, -0.02f, -0.1f), new Vector3(0.26f, 0.1f, 0.24f), Hex(0x1E1218));
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 19f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.135f, 0.004f, -0.085f - Mathf.Cos(a) * 0.145f);
                var turn = new Vector3(0, -(i - 3) * 19f, 0);
                k.Block(head, at, new Vector3(0.042f, 0.06f, 0.034f), Hex(0xF3E7C8), turn, bevel: 0.012f);
                if (i != 4) k.Block(head, at + new Vector3(0, -0.062f, 0.006f), new Vector3(0.039f, 0.046f, 0.032f), Hex(0xDCC79A), turn, bevel: 0.01f);
            }

            k.Stroke(head, new[]
            {
                new Vector4(-0.185f, 0.1f, 0.03f, 0.06f), new Vector4(-0.19f, -0.03f, 0.0f, 0.1f), new Vector4(-0.15f, -0.1f, -0.13f, 0.1f), new Vector4(-0.06f, -0.118f, -0.225f, 0.11f), new Vector4(0.06f, -0.118f, -0.225f, 0.11f),
                new Vector4(0.15f, -0.1f, -0.13f, 0.1f), new Vector4(0.19f, -0.03f, 0.0f, 0.1f), new Vector4(0.185f, 0.1f, 0.03f, 0.06f),
            }, 0.8f, Vector3.up, ColossusBoneShade, steps: 2, sides: 8, square: 2.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                // The cheek arch, standing clear of the temple, and a brow that frowns.
                k.Stroke(head, new[] { new Vector4(0.13f * s, 0.115f, -0.215f, 0.05f), new Vector4(0.215f * s, 0.12f, -0.15f, 0.06f), new Vector4(0.262f * s, 0.15f, -0.02f, 0.045f), new Vector4(0.255f * s, 0.18f, 0.06f, 0.02f) }, 0.8f, Vector3.right, ColossusBone, steps: 2, sides: 7);
                k.Stroke(head, new[] { new Vector4(0.025f * s, 0.262f, -0.268f, 0.05f), new Vector4(0.1f * s, 0.295f, -0.272f, 0.07f), new Vector4(0.185f * s, 0.32f, -0.222f, 0.06f), new Vector4(0.235f * s, 0.3f, -0.15f, 0.02f) }, 0.8f, Vector3.back, ColossusBone, steps: 2, sides: 8);
            }

            GlowEyes(f, head, new Vector3(0, 0.2f, -0.2f), 0.112f, new Vector3(0.09f, 0.09f, 0.05f), eye, 1.1f);
            // The split in the crown of the skull and the iron staple that holds it.
            Strip(k, head, new Vector3(0.05f, 0.35f, -0.205f), new Vector3(0.09f, 0.43f, -0.12f), new Vector3(0.2f, 0.6f, -1f), 0.02f, 0.03f, crack);
            Strip(k, head, new Vector3(0.09f, 0.43f, -0.12f), new Vector3(0.06f, 0.462f, -0.03f), new Vector3(0.2f, 1f, -0.4f), 0.018f, 0.03f, crack);
            k.Box(head, new Vector3(0.09f, 0.425f, -0.135f), new Vector3(0.12f, 0.035f, 0.04f), BossIron, new Vector3(-48, 0, -14));

            // Heavy block arms hanging clear of the ribs.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Part(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.5f * side, 0.62f, 0));
                // A bone cop bound in iron, a horn growing out of it.
                k.Custom(arm, CopMesh, new Vector3(0.015f * side, -0.02f, 0), new Vector3(0.36f, 0.32f, 0.36f), ColossusBone, new Vector3(0, 0, -16f * side));
                k.Custom(arm, BossCuff, new Vector3(0.012f * side, 0.0f, 0), new Vector3(0.385f, 0.075f, 0.385f), BossIron, new Vector3(0, 0, -16f * side));
                for (int i = -1; i <= 1; i++) k.Ball(arm, new Vector3(0.1f * i + 0.012f * side, -0.01f - 0.028f * i * side, -0.182f + 0.03f * i * i), Vector3.one * 0.042f, BossGold);
                k.Stroke(arm, new[]
                {
                    new Vector4(0.03f * side, 0.12f, 0, 0.13f), new Vector4(0.065f * side, 0.21f, 0, 0.1f), new Vector4(0.12f * side, 0.29f, 0, 0.055f), new Vector4(0.135f * side, 0.36f, 0, 0.006f),
                }, 1f, Vector3.forward, ColossusBone, ColossusBoneShade, steps: 2, sides: 8);
                k.Custom(arm, SculptMeshes.Bone, new Vector3(0, -0.21f, 0), new Vector3(0.24f, 0.42f, 0.24f), ColossusBone);
                k.Ball(arm, new Vector3(0, -0.4f, 0), Vector3.one * 0.17f, BossJoints);
                k.Custom(arm, SculptMeshes.Trunk("GD_ColossusForearm", new[] { 0.36f, 0.44f, 0.5f, 0.5f, 0.42f, 0.24f }, new[] { 0.38f, 0.45f, 0.5f, 0.49f, 0.4f, 0.22f }, 3f, 18), new Vector3(0, -0.61f, 0), new Vector3(0.29f, 0.42f, 0.3f), ColossusBone);
                // An iron cuff with bolts, a crack above it, and a fist of four knuckles.
                k.Custom(arm, BossCuff, new Vector3(0, -0.73f, 0), new Vector3(0.3f, 0.095f, 0.31f), BossIron);
                for (int i = -1; i <= 1; i += 2) k.Ball(arm, new Vector3(0.075f * i, -0.73f, -0.147f), Vector3.one * 0.045f, BossGold);
                Strip(k, arm, new Vector3(-0.05f, -0.52f, -0.147f), new Vector3(0.01f, -0.59f, -0.15f), Vector3.back, 0.014f, 0.012f, crack);
                Strip(k, arm, new Vector3(0.01f, -0.59f, -0.15f), new Vector3(-0.02f, -0.65f, -0.146f), Vector3.back, 0.012f, 0.012f, crack);
                Fist(k, arm, new Vector3(0, -0.86f, 0), 0.215f, ColossusBoneShade, side);
                if (side < 0)
                {
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.92f, 0));
                }
                else
                {
                    rig.offArm = arm;
                }
            }

            rig.bobSpeed = 1.4f;
            rig.breathRate = 0.3f;
            rig.breathDepth = 0.02f;
            rig.ringScale = 1.35f;
            return Finish(f, 0.6f, new Vector3(0, 1.2f, 0), ColossusScale);
        }

        // ---------- The Shade Knight: compact, a dark round helm, amber eyes, a short plume ----------

        private static Mesh ShadeLame => SculptMeshes.Hoop("GD_ShadeLame", new[] { new Vector2(0.545f, -0.5f), new Vector2(0.515f, 0f), new Vector2(0.48f, 0.5f) }, 0.04f, 18);

        /// <summary>A black glove under a flared steel-edged cuff.</summary>
        private static void Gauntlet(EnemyKit k, Transform arm, Color plate, Color edge, Color glove)
        {
            int side = arm.localPosition.x > 0f ? 1 : -1;
            // An elbow cop with a wing, a plate cuff that flares, a ribbed glove.
            k.Ball(arm, new Vector3(0, -0.19f, 0.01f), new Vector3(0.17f, 0.15f, 0.18f), plate);
            k.Stroke(arm, new[] { new Vector4(0.04f * side, -0.18f, 0.02f, 0.13f), new Vector4(0.12f * side, -0.16f, 0.03f, 0.1f), new Vector4(0.175f * side, -0.12f, 0.045f, 0.01f) }, 0.35f, Vector3.forward, edge, steps: 2, sides: 7);
            k.Custom(arm, SculptMeshes.Hoop("GD_ShadeCuff", new[] { new Vector2(0.36f, -0.5f), new Vector2(0.4f, -0.2f), new Vector2(0.48f, 0.35f), new Vector2(0.52f, 0.5f) }, 0.05f, 16), new Vector3(0, -0.31f, 0), new Vector3(0.21f, 0.18f, 0.22f), plate);
            k.Can(arm, new Vector3(0, -0.345f, 0), new Vector3(0.18f, 0.012f, 0.19f), edge);
            Fist(k, arm, new Vector3(0, -0.435f, -0.01f), 0.135f, glove, side, new Vector3(0, 90, 0));
        }

        /// <summary>The Shade Knight: a compact dark knight, amber eyes in an unbroken helm, a sword held level across the belt.</summary>
        public CharacterRig ShadeKnight(Transform parent)
        {
            var f = Begin(parent, "ShadeKnight");
            var k = f.Kit;
            var rig = f.Rig;
            var plate = Hex(0x3A3150);
            var dark = Hex(0x18141F);
            var helm = Hex(0x1C1828);
            var amber = Hex(0xFFB43A);
            var gold = Hex(0xD9A23A);
            var blade = Hex(0xC24A58);

            Legs(f, 0.5f, 0.14f, 0.18f, Hex(0x5A3A30), Hex(0x2A2130), dark);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.5f, 0));
            rig.body = body;
            var steel = Hex(0x8E88AC);
            // Greaves bent round the shins, a knee cop with a fan, steel along every edge.
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s < 0 ? rig.leftLeg : rig.rightLeg;
                k.Custom(leg, SculptMeshes.Plate("GD_ShadeGreave", new[] { new Vector2(0.5f, -0.5f), new Vector2(0.44f, -0.3f), new Vector2(0.49f, 0.1f), new Vector2(0.56f, 0.5f) },
                    new[] { new Vector2(125, 125), new Vector2(120, 120), new Vector2(118, 118), new Vector2(105, 105) }, 0.07f, 12), new Vector3(0, -0.29f, 0), new Vector3(0.23f, 0.24f, 0.25f), plate);
                k.Stroke(leg, new[] { new Vector4(0, -0.395f, -0.128f, 0.02f), new Vector4(0, -0.28f, -0.125f, 0.03f), new Vector4(0, -0.2f, -0.138f, 0.02f) }, 0.9f, Vector3.back, steel, steps: 2);
                k.Ball(leg, new Vector3(0, -0.16f, -0.075f), new Vector3(0.18f, 0.15f, 0.13f), steel);
                k.Cone(leg, new Vector3(0, -0.155f, -0.155f), new Vector3(0.06f, 0.07f, 0.06f), steel, new Vector3(-90, 0, 0));
                k.Ball(leg, new Vector3(0.095f * s, -0.16f, -0.03f), new Vector3(0.035f, 0.12f, 0.12f), plate);
                k.Can(leg, new Vector3(0, -0.075f, 0), new Vector3(0.235f, 0.045f, 0.24f), plate);
            }

            // A breastplate over a narrow waist: a ridge down the middle, steel along the neck and the arms, the court's crescent on it.
            k.Custom(body, SculptMeshes.Trunk("GD_ShadeCuirass", new[] { 0.36f, 0.37f, 0.43f, 0.51f, 0.53f, 0.47f, 0.34f, 0.18f }, new[] { 0.38f, 0.4f, 0.46f, 0.53f, 0.54f, 0.45f, 0.33f, 0.18f }, 2.6f, 26), new Vector3(0, 0.33f, 0.005f), new Vector3(0.58f, 0.6f, 0.44f), ShadeArmour);
            for (int s = -1; s <= 1; s += 2)
            {
                // Two breast plates that meet on the ridge.
                k.Stroke(body, new[]
                {
                    new Vector4(0.07f * s, 0.56f, -0.155f, 0.13f), new Vector4(0.105f * s, 0.45f, -0.215f, 0.22f), new Vector4(0.095f * s, 0.32f, -0.21f, 0.21f), new Vector4(0.05f * s, 0.18f, -0.175f, 0.11f),
                }, 0.34f, new Vector3(0.42f * s, 0, -1), plate, steps: 2, sides: 9, square: 2.8f);
                k.Stroke(body, new[] { new Vector4(0.012f * s, 0.175f, -0.208f, 0.022f), new Vector4(0.15f * s, 0.245f, -0.212f, 0.03f), new Vector4(0.235f * s, 0.37f, -0.165f, 0.028f), new Vector4(0.25f * s, 0.52f, -0.1f, 0.018f) }, 0.8f, Vector3.back, steel, steps: 3);
            }

            k.Stroke(body, new[] { new Vector4(0, 0.6f, -0.16f, 0.02f), new Vector4(0, 0.47f, -0.243f, 0.032f), new Vector4(0, 0.33f, -0.24f, 0.032f), new Vector4(0, 0.16f, -0.2f, 0.02f) }, 0.9f, Vector3.back, steel, steps: 3);
            k.Arc(body, new Vector3(0.012f, 0.43f, -0.272f), new Vector2(0.066f, 0.07f), 55f, 305f, 9, new Vector2(0.03f, 0.05f), gold, default, 0.35f);
            // A steel gorget that the helm sits in.
            k.Custom(body, SculptMeshes.Hoop("GD_ShadeGorget", new[] { new Vector2(0.56f, -0.5f), new Vector2(0.5f, -0.1f), new Vector2(0.44f, 0.25f), new Vector2(0.47f, 0.5f) }, 0.05f, 22), new Vector3(0, 0.625f, 0), new Vector3(0.37f, 0.15f, 0.33f), steel);
            // A belt, and under it four lames that swing out over the hips, a crimson cloth between the legs.
            k.Can(body, new Vector3(0, 0.055f, 0.005f), new Vector3(0.46f, 0.045f, 0.37f), dark);
            k.Block(body, new Vector3(0, 0.055f, -0.19f), new Vector3(0.13f, 0.105f, 0.035f), gold, emission: 0.15f, bevel: 0.012f);
            k.Can(body, new Vector3(0, 0.055f, -0.208f), new Vector3(0.05f, 0.008f, 0.05f), Hex(0x8E2340), new Vector3(90, 0, 0), 0.3f);
            for (int i = 3; i >= 0; i--)
            {
                k.Custom(body, ShadeLame, new Vector3(0, 0.0f - i * 0.055f, 0.005f), new Vector3(0.47f + i * 0.035f, 0.075f, 0.38f + i * 0.035f), i % 2 == 0 ? plate : ShadeArmour);
            }

            k.Custom(body, SculptMeshes.Drape("GD_ShadeTabard", 1.6f, 0.03f, 0.9f, 0f, 0.14f, 10, 5), new Vector3(0, 0.0f, -0.225f), new Vector3(0.17f, 0.36f, 0.6f), Hex(0xA02A48), new Vector3(0, 180, 0));

            // Shoulders in three lapped plates, a steel horn swept up from each.
            for (int s = -1; s <= 1; s += 2)
            {
                Pauldron(k, body, new Vector3(0.335f * s, 0.55f, 0), new Vector3(0.33f, 0.27f, 0.38f), s, plate, ShadeArmour, steel);
                k.Stroke(body, new[]
                {
                    new Vector4(0.34f * s, 0.66f, 0, 0.12f), new Vector4(0.42f * s, 0.735f, 0, 0.095f), new Vector4(0.505f * s, 0.83f, 0.01f, 0.05f), new Vector4(0.525f * s, 0.925f, 0.02f, 0.006f),
                }, 0.8f, Vector3.forward, plate, steel, steps: 3, sides: 8);
            }

            // A torn crimson cloak from the shoulders: the outline that lifts him off a dark hall. One cloth in heavy folds, dark inside.
            var cloak = Hang(f, body, "Cloak", new Vector3(0, 0.62f, 0.2f), 3f, 0.5f, 0.6f, new Vector3(-7, 0, 0));
            k.Custom(cloak, SculptMeshes.Drape("GD_ShadeCloak", 4.5f, 0.085f, 0.66f, 0.12f, 0.3f, 24, 8), Vector3.zero, new Vector3(1.02f, 1.08f, 1f), Hex(0xA62A49));
            k.Stroke(cloak, new[]
            {
                new Vector4(-0.36f, -0.03f, -0.13f, 0.11f), new Vector4(-0.25f, 0.035f, -0.02f, 0.15f), new Vector4(0, 0.05f, 0.035f, 0.17f), new Vector4(0.25f, 0.035f, -0.02f, 0.15f), new Vector4(0.36f, -0.03f, -0.13f, 0.11f),
            }, 0.75f, Vector3.up, Hex(0x74192F), steps: 3, sides: 8);
            for (int s = -1; s <= 1; s += 2) k.Ball(cloak, new Vector3(0.33f * s, 0.01f, -0.12f), Vector3.one * 0.09f, gold, emission: 0.15f);

            // A round dark helm: a visor that comes to a snout, a steel ridge over the crown, a slot with the amber eyes in it, breath holes.
            var head = Part(f, body, "Head", new Vector3(0, 0.8f, 0));
            rig.head = head;
            k.Custom(head, ShapeMeshes.Lathe("GD_ShadeHelm", new[]
            {
                new Vector2(0.4f, -0.5f), new Vector2(0.44f, -0.36f), new Vector2(0.485f, -0.12f), new Vector2(0.5f, 0.08f), new Vector2(0.475f, 0.24f), new Vector2(0.4f, 0.38f), new Vector2(0.26f, 0.485f), new Vector2(0.1f, 0.535f), new Vector2(0f, 0.55f),
            }, 22, false), new Vector3(0, 0.1f, 0), new Vector3(0.5f, 0.5f, 0.51f), Hex(0x2B2540));
            k.Custom(head, SculptMeshes.Hoop("GD_ShadeHelmLip", new[] { new Vector2(0.55f, -0.5f), new Vector2(0.49f, -0.1f), new Vector2(0.45f, 0.5f) }, 0.05f, 24), new Vector3(0, -0.125f, 0), new Vector3(0.47f, 0.11f, 0.48f), plate);
            k.Stroke(head, new[]
            {
                new Vector4(0, 0.2f, -0.252f, 0.05f), new Vector4(0, 0.31f, -0.185f, 0.085f), new Vector4(0, 0.385f, -0.05f, 0.1f), new Vector4(0, 0.38f, 0.075f, 0.1f), new Vector4(0, 0.29f, 0.205f, 0.09f), new Vector4(0, 0.12f, 0.268f, 0.05f), new Vector4(0, 0.0f, 0.255f, 0.02f),
            }, 0.42f, Vector3.right, steel, steps: 2, sides: 8);
            for (int s = -1; s <= 1; s += 2)
            {
                // The brow plates sweep up from the ridge; under the slot each half of the visor runs forward to the snout.
                k.Stroke(head, new[] { new Vector4(0.0f, 0.15f, -0.282f, 0.045f), new Vector4(0.09f * s, 0.18f, -0.262f, 0.06f), new Vector4(0.185f * s, 0.225f, -0.19f, 0.05f), new Vector4(0.26f * s, 0.285f, -0.09f, 0.01f) }, 0.7f, Vector3.back, steel, steps: 3, sides: 8);
                k.Stroke(head, new[] { new Vector4(0.012f * s, -0.01f, -0.29f, 0.13f), new Vector4(0.1f * s, 0.0f, -0.242f, 0.15f), new Vector4(0.195f * s, 0.015f, -0.15f, 0.15f), new Vector4(0.245f * s, 0.03f, -0.03f, 0.09f) }, 0.42f, new Vector3(0.75f * s, 0, -1), plate, steps: 3, sides: 9, square: 3f);
                k.Ball(head, new Vector3(0.247f * s, 0.06f, 0.0f), new Vector3(0.05f, 0.11f, 0.11f), steel);
                for (int i = 0; i < 3; i++) k.Pill(head, new Vector3((0.06f + i * 0.048f) * s, -0.012f, -0.302f + i * 0.024f), new Vector3(0.018f, 0.032f, 0.02f), dark, new Vector3(0, -32f * s, 0));
            }

            k.Ball(head, new Vector3(0, 0.1f, -0.15f), new Vector3(0.38f, 0.1f, 0.21f), Hex(0x08060C));
            GlowEyes(f, head, new Vector3(0, 0.1f, -0.248f), 0.1f, new Vector3(0.125f, 0.06f, 0.03f), amber, 1.1f, new Vector3(0, 0, -14));
            // The danger plume: horsehair that stands up from a gold cup and falls back in three locks.
            var plume = Part(f, head, "Plume", new Vector3(0, 0.36f, 0.02f));
            k.Block(plume, new Vector3(0, 0.02f, 0), new Vector3(0.085f, 0.07f, 0.14f), gold, emission: 0.2f, bevel: 0.018f);
            for (int i = -1; i <= 1; i++)
            {
                float big = i == 0 ? 1f : 0.82f;
                k.Stroke(plume, new[]
                {
                    new Vector4(0.01f * i, 0.03f, 0, 0.08f), new Vector4(0.03f * i, 0.16f * big, -0.01f, 0.15f * big), new Vector4(0.05f * i, 0.27f * big, 0.06f, 0.17f * big), new Vector4(0.065f * i, 0.27f * big, 0.19f, 0.15f * big),
                    new Vector4(0.075f * i, 0.17f * big, 0.3f, 0.11f * big), new Vector4(0.07f * i, 0.04f, 0.34f * big, 0.015f),
                }, 0.7f, Vector3.right, i == 0 ? Hex(0xD8405C) : Danger, Hex(0x74192F), steps: 2, sides: 7);
            }

            rig.wobblers.Add(plume);

            // The sword hand rests at the belt, the blade held level across the front.
            var swordArm = Arm(f, body, "SwordArm", new Vector3(0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f);
            rig.weaponArm = swordArm;
            Gauntlet(k, swordArm, plate, steel, dark);
            var sword = Pivot(f, swordArm, "Sword", new Vector3(0, -0.44f, -0.02f));
            k.Can(sword, new Vector3(0.07f, 0, 0), new Vector3(0.045f, 0.08f, 0.045f), Hex(0x3A2A22), new Vector3(0, 0, 90));
            k.Ball(sword, new Vector3(0.16f, 0, 0), Vector3.one * 0.07f, gold, emission: 0.2f);
            k.Box(sword, new Vector3(-0.03f, 0, 0), new Vector3(0.05f, 0.05f, 0.24f), gold, emission: 0.2f);
            // One blade: a flat lens that narrows to its point, a dark groove down it, light along the upper edge.
            k.Stroke(sword, new[]
            {
                new Vector4(-0.05f, 0, 0, 0.115f), new Vector4(-0.25f, 0, 0, 0.105f), new Vector4(-0.5f, 0, 0, 0.1f), new Vector4(-0.69f, 0, 0, 0.09f), new Vector4(-0.82f, 0, 0, 0.004f),
            }, 0.32f, Vector3.forward, blade, emission: 0.25f, steps: 2, sides: 4);
            k.Box(sword, new Vector3(-0.34f, 0, 0), new Vector3(0.5f, 0.024f, 0.042f), Hex(0x5E1428), emission: 0.1f);
            k.Stroke(sword, new[] { new Vector4(-0.06f, 0.055f, 0, 0.012f), new Vector4(-0.45f, 0.049f, 0, 0.014f), new Vector4(-0.7f, 0.04f, 0, 0.012f), new Vector4(-0.81f, 0.003f, 0, 0.003f) }, 1.2f, Vector3.forward, Hex(0xFFB0A8), emission: 0.5f, steps: 2, sides: 5);
            rig.weaponTip = Anchor(f, sword, "Tip", new Vector3(-0.78f, 0, 0));
            rig.weaponRest = new Vector3(38, 0, 0);

            var offArm = Arm(f, body, "OffArm", new Vector3(-0.34f, 0.48f, 0), ShadeArmour, 0.15f, 0.2f, new Vector3(6, 0, 0));
            rig.offArm = offArm;
            Gauntlet(k, offArm, plate, steel, dark);

            rig.weightShift = 0.012f;
            rig.ringScale = 1.25f;
            return Finish(f, 0.55f, new Vector3(0, 1.1f, 0), ShadeKnightScale);
        }
    }
}
