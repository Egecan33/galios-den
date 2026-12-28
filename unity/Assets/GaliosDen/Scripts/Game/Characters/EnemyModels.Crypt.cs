using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Crypt's four: cold violet stone, candlelight, coffins and bone.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Bone = Palette.Hex(0xF6E8C2);
        private static readonly Color BoneShade = Palette.Hex(0xB59E7C);
        private static readonly Color CryptViolet = Palette.Hex(0x4B2E83);
        private static readonly Color Lavender = Palette.Hex(0xB9A7FF);

        // ---------- Gravedigger: hunched, lantern, shovel ----------

        private static Mesh CoatMesh => SculptMeshes.Skirt("GD_Coat", new[]
        {
            new Vector2(0.37f, 0f), new Vector2(0.34f, 0.2f), new Vector2(0.305f, 0.44f), new Vector2(0.3f, 0.7f),
            new Vector2(0.33f, 0.88f), new Vector2(0.29f, 1.0f), new Vector2(0.15f, 1.07f), new Vector2(0.01f, 1.09f),
        }, 9, 0.1f);

        /// <summary>A fringe of fur round a hem or a cuff, one unit wide.</summary>
        private static Mesh FurHem => SculptMeshes.Fur("GD_EnemyFurHem", new[]
        {
            new Vector2(0.5f, -0.4f), new Vector2(0.53f, -0.1f), new Vector2(0.49f, 0.3f), new Vector2(0.4f, 0.5f),
        }, 13, 0.42f);

        /// <summary>A soft hat's crown with the dent pressed into its top.</summary>
        private static Mesh DentedCrown => ShapeMeshes.Lathe("GD_DentedCrown", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.475f, -0.1f), new Vector2(0.465f, 0.25f), new Vector2(0.42f, 0.44f), new Vector2(0.33f, 0.5f), new Vector2(0.2f, 0.36f), new Vector2(0f, 0.28f),
        }, 22, false);

        private static Mesh SpadeMesh => ShapeMeshes.Slab("GD_Spade", new[]
        {
            new Vector2(-0.15f, 0.12f), new Vector2(0.15f, 0.12f), new Vector2(0.16f, -0.1f), new Vector2(0.1f, -0.24f),
            new Vector2(0f, -0.3f), new Vector2(-0.1f, -0.24f), new Vector2(-0.16f, -0.1f),
        });

        private CharacterRig Gravedigger(Transform parent)
        {
            var f = Begin(parent, "Gravedigger");
            var k = f.Kit;
            var rig = f.Rig;
            var coat = Hex(0x413A66);
            var coatDark = Hex(0x231D38);
            var coatLight = Hex(0x5C5388);
            var fur = Hex(0xB08A5C);
            var patch = Hex(0x7A6A92);
            var skin = Hex(0xC9BCA6);
            var skinShade = Hex(0xA8987F);
            var hat = Hex(0x231C2A);
            var scarf = Hex(0x9C2F5E);
            var mud = Hex(0x4A3A2E);
            var grey = Hex(0xA9A4A0);

            Legs(f, 0.6f, 0.14f, 0.19f, Hex(0x3A3348), mud, Hex(0x221A16));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Custom(body, CoatMesh, new Vector3(0, -0.38f, 0), new Vector3(1f, 1f, 0.8f), coat);
            k.Box(body, new Vector3(0, 0.12f, -0.245f), new Vector3(0.07f, 0.92f, 0.02f), coatDark);
            for (int i = 0; i < 4; i++) k.Ball(body, new Vector3(0.062f, 0.42f - i * 0.17f, -0.262f), Vector3.one * 0.05f, Hex(0xD9A441));
            // Lapels turned out, the edges of the coat parting towards the hem, a fur fringe along it.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(body, new[] { new Vector4(0.07f * s, 0.6f, -0.2f, 0.03f), new Vector4(0.12f * s, 0.49f, -0.246f, 0.11f), new Vector4(0.1f * s, 0.36f, -0.252f, 0.1f), new Vector4(0.045f * s, 0.24f, -0.25f, 0.015f) }, 0.25f, new Vector3(0.3f * s, 0, -1), coatLight, steps: 2, square: 3f);
                k.Stroke(body, new[] { new Vector4(0.03f * s, 0.22f, -0.25f, 0.026f), new Vector4(0.04f * s, 0f, -0.262f, 0.032f), new Vector4(0.062f * s, -0.18f, -0.285f, 0.034f), new Vector4(0.09f * s, -0.34f, -0.3f, 0.034f) }, 0.9f, Vector3.back, coatLight, steps: 2);
            }

            k.Custom(body, FurHem, new Vector3(0, -0.365f, 0), new Vector3(0.78f, 0.17f, 0.635f), fur);
            // Behind: the vent of the coat and a half belt on two buttons.
            k.Stroke(body, new[] { new Vector4(0, 0.16f, 0.245f, 0.012f), new Vector4(0, -0.08f, 0.262f, 0.03f), new Vector4(0, -0.33f, 0.292f, 0.04f) }, 0.7f, Vector3.forward, coatDark, steps: 2);
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.12f * s, 0.2f, 0.235f), Vector3.one * 0.05f, Hex(0xD9A441));
            k.Box(body, new Vector3(0.17f, -0.08f, -0.24f), new Vector3(0.14f, 0.13f, 0.02f), patch, new Vector3(0, 0, 12));
            for (int i = 0; i < 3; i++) k.Box(body, new Vector3(0.115f + i * 0.045f, -0.022f + i * 0.01f, -0.252f), new Vector3(0.012f, 0.04f, 0.012f), Hex(0xE0D2B0), new Vector3(0, 0, 12));
            k.Box(body, new Vector3(-0.16f, 0.3f, -0.235f), new Vector3(0.1f, 0.1f, 0.02f), Hex(0x463C58), new Vector3(0, 0, -8));
            // The hump and round shoulders: the outline says "hunched" before anything else does.
            k.Ball(body, new Vector3(0, 0.56f, 0.13f), new Vector3(0.58f, 0.44f, 0.46f), coat);
            k.Box(body, new Vector3(0.05f, 0.62f, 0.33f), new Vector3(0.12f, 0.12f, 0.02f), patch, new Vector3(-20, 0, 8));
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.27f * s, 0.6f, 0), new Vector3(0.26f, 0.2f, 0.3f), coat);
            k.Ring(body, new Vector3(0, 0.07f, 0), new Vector3(0.64f, 0.36f, 0.53f), fur);
            k.Box(body, new Vector3(-0.12f, -0.02f, -0.25f), new Vector3(0.05f, 0.18f, 0.04f), fur, new Vector3(0, 0, 10));
            k.Ball(body, new Vector3(-0.11f, 0.07f, -0.27f), new Vector3(0.09f, 0.08f, 0.06f), Hex(0x8C6B44));
            k.Ring(body, new Vector3(0, 0.72f, -0.03f), new Vector3(0.44f, 0.55f, 0.38f), scarf);
            k.Stroke(body, new[] { new Vector4(0.09f, 0.68f, -0.2f, 0.07f), new Vector4(0.115f, 0.56f, -0.262f, 0.1f), new Vector4(0.12f, 0.42f, -0.285f, 0.105f), new Vector4(0.13f, 0.32f, -0.28f, 0.1f) }, 0.32f, Vector3.back, scarf, Hex(0x6E2046), steps: 2, square: 3f);
            for (int i = 0; i < 3; i++) k.Stroke(body, new[] { new Vector4(0.094f + 0.036f * i, 0.335f, -0.28f, 0.028f), new Vector4(0.097f + 0.038f * i, 0.255f, -0.276f, 0.01f) }, 0.8f, Vector3.back, Hex(0x5A1A3C), steps: 1);
            k.Ring(body, new Vector3(0, 0.665f, -0.03f), new Vector3(0.5f, 0.36f, 0.42f), Hex(0x6E2046), new Vector3(4, 0, -5));

            var head = Part(f, body, "Head", new Vector3(0, 0.86f, -0.1f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.44f, 0.42f), skin);
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.21f * s, 0.08f, 0.02f), new Vector3(0.07f, 0.11f, 0.08f), skinShade);
            // A long hooked nose and a squint.
            k.Stroke(head, new[] { new Vector4(0, 0.15f, -0.185f, 0.05f), new Vector4(0, 0.11f, -0.25f, 0.08f), new Vector4(0, 0.055f, -0.315f, 0.098f), new Vector4(0, -0.005f, -0.332f, 0.075f), new Vector4(0, -0.032f, -0.312f, 0.02f) }, 1f, Vector3.right, Hex(0xB98F80), Hex(0xC98A7E), steps: 2, sides: 8);
            // The beard hangs in uneven locks from the jaw; the moustache droops over it.
            for (int i = -2; i <= 2; i++)
            {
                float back = 0.014f * i * i;
                k.Stroke(head, new[] { new Vector4(0.062f * i, -0.01f, -0.165f + back, 0.09f), new Vector4(0.07f * i, -0.11f, -0.19f + back, 0.095f), new Vector4(0.055f * i + 0.01f, -0.2f + 0.02f * i * i, -0.175f + back, 0.06f), new Vector4(0.045f * i + 0.02f, -0.29f + 0.03f * i * i, -0.14f + back, 0.008f) }, 0.7f, Vector3.back, i % 2 == 0 ? grey : Hex(0xC4BFB8), Hex(0x857E86), steps: 2);
            }

            for (int s = -1; s <= 1; s += 2) k.Stroke(head, new[] { new Vector4(0.012f * s, -0.0f, -0.235f, 0.035f), new Vector4(0.06f * s, -0.012f, -0.238f, 0.055f), new Vector4(0.12f * s, -0.045f, -0.2f, 0.04f), new Vector4(0.15f * s, -0.1f, -0.17f, 0.005f) }, 0.7f, Vector3.back, Hex(0xC4BFB8), grey, steps: 2);
                        CartoonEyes(f, head, new Vector3(0, 0.15f, -0.17f), 0.09f, 0.1f, Hex(0x6E7F3A));
            k.Ball(head, new Vector3(-0.09f, 0.2f, -0.18f), new Vector3(0.13f, 0.075f, 0.1f), skinShade, new Vector3(0, 0, 8));
            for (int s = -1; s <= 1; s += 2) k.Stroke(head, new[] { new Vector4(0.035f * s, 0.215f + 0.004f * s, -0.225f, 0.03f), new Vector4(0.09f * s, 0.232f + 0.012f * s, -0.222f, 0.05f), new Vector4(0.155f * s, 0.2f + 0.02f * s, -0.18f, 0.008f) }, 0.8f, Vector3.back, Hex(0xC4BFB8), grey, steps: 2);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) k.Stroke(head, new[] { new Vector4((0.19f - 0.03f * i) * s, 0.27f, 0.03f + 0.08f * i, 0.06f), new Vector4((0.225f - 0.045f * i) * s, 0.17f, 0.045f + 0.085f * i, 0.09f), new Vector4((0.23f - 0.05f * i) * s, 0.06f - 0.02f * i, 0.06f + 0.08f * i, 0.012f) }, 0.6f, new Vector3(s, 0, 0.5f * i), grey, Hex(0x857E86), steps: 2);
            // A floppy wide-brimmed hat, dented, drooping at the front.
            k.Custom(head, SculptMeshes.Brim("GD_DiggerBrim", new Vector2(0.19f, 0.18f), new Vector2(0.425f, 0.4f), 0.07f, 0.03f, 2, 0.024f), new Vector3(0, 0.3f, 0), Vector3.one, hat, new Vector3(-7, 0, 4));
            k.Custom(head, DentedCrown, new Vector3(0.01f, 0.41f, 0.015f), new Vector3(0.42f, 0.25f, 0.4f), hat, new Vector3(-7, 0, 9));
            k.Can(head, new Vector3(0.01f, 0.32f, 0.01f), new Vector3(0.44f, 0.036f, 0.42f), scarf, new Vector3(-7, 0, 4));
            k.Box(head, new Vector3(0.12f, 0.335f, -0.185f), new Vector3(0.075f, 0.07f, 0.025f), Hex(0xD9A441), new Vector3(-7, -32, 4));

            // Leaning on a shovel: the arm reaches forward, the shovel stands planted before the feet.
            var arm = Arm(f, body, "ShovelArm", new Vector3(-0.36f, 0.56f, 0), coat, 0.17f);
            rig.weaponArm = arm;
            k.Custom(arm, FurHem, new Vector3(0, -0.4f, 0), new Vector3(0.21f, 0.09f, 0.21f), fur);
            Fist(k, arm, new Vector3(0, -0.49f, -0.01f), 0.15f, skin, -1, new Vector3(50, 0, 0));
            // Held low on the shaft: the blade's tip rests on the floor and does not go through it (EnemyMotionTests).
            var shovel = Pivot(f, arm, "Shovel", new Vector3(0, -0.21f, -0.243f), new Vector3(-40, 0, 0));
            k.Can(shovel, new Vector3(0, -0.19f, 0), new Vector3(0.06f, 0.33f, 0.06f), Hex(0x7A5538));
            k.Ring(shovel, new Vector3(0, 0.2f, 0), new Vector3(0.17f, 0.35f, 0.22f), Hex(0x7A5538), new Vector3(90, 0, 0));
            k.Can(shovel, new Vector3(0, -0.53f, 0), new Vector3(0.085f, 0.06f, 0.085f), Palette.SteelDark);
            k.Custom(shovel, SpadeMesh, new Vector3(0, -0.72f, 0), new Vector3(1.06f, 1.05f, 0.03f), Hex(0xB9BECC));
            k.Custom(shovel, SpadeMesh, new Vector3(0, -0.705f, 0), new Vector3(0.82f, 0.84f, 0.05f), Hex(0x737A8E));
            k.Box(shovel, new Vector3(0, -0.68f, 0), new Vector3(0.05f, 0.22f, 0.07f), Hex(0x565C70));
            k.Ball(shovel, new Vector3(0, -0.92f, -0.02f), new Vector3(0.22f, 0.12f, 0.02f), mud);
            rig.weaponTip = Anchor(f, shovel, "Tip", new Vector3(0, -0.95f, 0));
            rig.weaponRest = new Vector3(40, 0, 0);

            // The lantern hand: held out front, the lantern swinging on its ring.
            var off = Arm(f, body, "LanternArm", new Vector3(0.36f, 0.56f, 0), coat, 0.17f, 0.25f, new Vector3(55, 0, -12));
            rig.offArm = off;
            k.Custom(off, FurHem, new Vector3(0, -0.4f, 0), new Vector3(0.21f, 0.09f, 0.21f), fur);
            Fist(k, off, new Vector3(0, -0.5f, 0), 0.15f, skin, 1);
            var lantern = Hang(f, off, "Lantern", new Vector3(0, -0.56f, 0), 4f, 0.5f, 0.6f, new Vector3(-35, 0, 12));
            var iron = Hex(0x2E2A34);
            k.Ring(lantern, new Vector3(0, -0.02f, 0), new Vector3(0.1f, 0.3f, 0.1f), iron, new Vector3(90, 0, 0));
            k.Cone(lantern, new Vector3(0, -0.12f, 0), new Vector3(0.2f, 0.1f, 0.2f), iron);
            k.Box(lantern, new Vector3(0, -0.29f, 0), new Vector3(0.15f, 0.22f, 0.15f), Hex(0xFFB347), emission: 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                k.Box(lantern, new Vector3(Mathf.Cos(a) * 0.1f, -0.29f, Mathf.Sin(a) * 0.1f), new Vector3(0.025f, 0.25f, 0.025f), iron);
            }

            k.Box(lantern, new Vector3(0, -0.42f, 0), new Vector3(0.2f, 0.04f, 0.2f), iron);
            Flame(f, lantern, "Flame", new Vector3(0, -0.37f, -0.02f), 0.13f, FlameColors.Candle, 0.9f);

            rig.hunch = 20f;
            rig.lookAround = 9f;
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.55f, new Vector3(0, 1.15f, 0));
        }

        // ---------- Coffin Mimic: an upright coffin whose lid is a jaw ----------

        // The coffin splits low: a short base box, and the tall lid above it that
        // hinges up about brass barrels at the back, opening a wedge of mouth.
        private const float CoffinSeam = 0.52f;
        private const float CoffinDepth = 0.5f;

        private static Mesh CoffinBaseMesh => ShapeMeshes.Slab("GD_CoffinBase", new[]
        {
            new Vector2(-0.25f, 0f), new Vector2(0.25f, 0f), new Vector2(0.354f, CoffinSeam), new Vector2(-0.354f, CoffinSeam),
        });

        /// <summary>The lid in hinge space, from the seam up: widest at the shoulders, corners clipped at the head.</summary>
        private static Mesh CoffinLidMesh => ShapeMeshes.Slab("GD_CoffinTop", new[]
        {
            new Vector2(-0.354f, 0f), new Vector2(0.354f, 0f), new Vector2(0.43f, 0.38f), new Vector2(0.3f, 1.17f),
            new Vector2(-0.3f, 1.17f), new Vector2(-0.43f, 0.38f),
        });

        /// <summary>The narrow panel inset in the lid's face.</summary>
        private static Mesh CoffinPanelMesh => ShapeMeshes.Slab("GD_CoffinPanel", new[]
        {
            new Vector2(-0.24f, 0.12f), new Vector2(0.24f, 0.12f), new Vector2(0.3f, 0.4f), new Vector2(0.21f, 1.04f),
            new Vector2(-0.21f, 1.04f), new Vector2(-0.3f, 0.4f),
        });

        private static Mesh CoffinGrooveMesh => ShapeMeshes.Slab("GD_CoffinGroove", new[]
        {
            new Vector2(-0.27f, 0.09f), new Vector2(0.27f, 0.09f), new Vector2(0.335f, 0.4f), new Vector2(0.235f, 1.075f),
            new Vector2(-0.235f, 1.075f), new Vector2(-0.335f, 0.4f),
        });

        private CharacterRig CoffinMimic(Transform parent)
        {
            var f = Begin(parent, "CoffinMimic");
            var k = f.Kit;
            var rig = f.Rig;
            var lid = Hex(0x521F4C);
            var rimLight = Hex(0x7E3A74);
            var iron = Hex(0x2C2434);
            var panel = Hex(0x6A2B60);
            var lining = Hex(0x8E3C9C);
            var liningDeep = Hex(0x2A0F30);
            var shadow = Hex(0x231228);
            var tooth = Hex(0xF2DDB4);
            var brass = Hex(0xBC8132);
            var mark = Hex(0xF2B030);
            float half = CoffinDepth * 0.5f;

            // Two short feet outside the base corners, ivory claws to the front.
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.3f * side, 0.26f, 0f));
                k.Box(leg, new Vector3(0, -0.1f, 0), new Vector3(0.16f, 0.2f, 0.22f), shadow);
                k.Block(leg, new Vector3(0.01f * side, -0.215f, -0.02f), new Vector3(0.22f, 0.09f, 0.3f), lid, bevel: 0.028f);
                for (int t = -1; t <= 1; t++) k.Ball(leg, new Vector3(0.068f * t + 0.01f * side, -0.215f, -0.155f), new Vector3(0.078f, 0.085f, 0.11f), panel);
                for (int t = -1; t <= 1; t++)
                {
                    k.Cone(leg, new Vector3(0.065f * t + 0.01f * side, -0.23f, -0.19f), new Vector3(0.055f, 0.1f, 0.055f), tooth, new Vector3(-100, 0, 0));
                }

                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            // The base box: a latch line with brass plates, and the padded floor of the mouth.
            var body = Part(f, f.Root, "Body", new Vector3(0, 0.24f, 0));
            rig.body = body;
            k.Custom(body, CoffinBaseMesh, Vector3.zero, new Vector3(1f, 1f, CoffinDepth), lid);
            k.Box(body, new Vector3(0, CoffinSeam - 0.07f, -half - 0.005f), new Vector3(0.6f, 0.025f, 0.02f), shadow);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.22f * s, CoffinSeam - 0.11f, -half - 0.012f), new Vector3(0.07f, 0.05f, 0.025f), brass, emission: 0.2f);
            }

            k.Box(body, new Vector3(0, 0.12f, half + 0.005f), new Vector3(0.48f, 0.025f, 0.02f), shadow);
            k.Box(body, new Vector3(0, CoffinSeam - 0.005f, 0), new Vector3(0.62f, 0.02f, CoffinDepth - 0.06f), liningDeep);
            // A tufted velvet floor, three by two, a button in every dip.
            for (int i = -1; i <= 1; i++)
            {
                k.Ball(body, new Vector3(0.205f * i, CoffinSeam + 0.028f, -0.115f), new Vector3(0.205f, 0.1f, 0.21f), lining);
                k.Ball(body, new Vector3(0.205f * i, CoffinSeam + 0.035f, 0.085f), new Vector3(0.205f, 0.1f, 0.21f), Hex(0x6E2C7E));
            }

            // The tongue: it lolls out over the front edge.
            k.Ball(body, new Vector3(0.05f, CoffinSeam + 0.07f, -0.13f), new Vector3(0.2f, 0.07f, 0.3f), Hex(0xD8527E), new Vector3(8, 0, 0));
            k.Pill(body, new Vector3(0.05f, CoffinSeam - 0.005f, -half - 0.03f), new Vector3(0.17f, 0.09f, 0.05f), Hex(0xD8527E), new Vector3(-6, 0, 4));
            k.Box(body, new Vector3(0.05f, CoffinSeam + 0.0f, -half - 0.055f), new Vector3(0.016f, 0.11f, 0.014f), Hex(0x9C2F58), new Vector3(-6, 0, 4));
            // Planed edges along the front of the base, and an iron band with rivets.
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, body, new Vector3(0.236f * s, 0.015f, -half - 0.004f), new Vector3(0.334f * s, CoffinSeam - 0.01f, -half - 0.004f), Vector3.back, 0.036f, 0.03f, rimLight);
                k.Ball(body, new Vector3(0.2f * s, 0.2f, -half - 0.022f), Vector3.one * 0.04f, brass);
            }

            k.Box(body, new Vector3(0, 0.03f, -half - 0.004f), new Vector3(0.47f, 0.036f, 0.03f), rimLight);
            k.Box(body, new Vector3(0, 0.2f, -half - 0.004f), new Vector3(0.53f, 0.06f, 0.028f), iron);

            // The back is planked and banded like the front.
            for (int i = -1; i <= 1; i += 2) k.Box(body, new Vector3(0.095f * i, 0.33f, half + 0.003f), new Vector3(0.014f, 0.33f, 0.016f), shadow);
            k.Box(body, new Vector3(0, 0.2f, half + 0.006f), new Vector3(0.56f, 0.06f, 0.028f), iron);
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.2f * s, 0.2f, half + 0.024f), Vector3.one * 0.04f, brass);

            // Two thick brass barrels carry the lid at the back, on one iron pin.
            k.Can(body, new Vector3(0, CoffinSeam, half + 0.04f), new Vector3(0.04f, 0.3f, 0.04f), shadow, new Vector3(0, 0, 90));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.17f * s, CoffinSeam, half + 0.04f), new Vector3(0.14f, 0.12f, 0.14f), brass, new Vector3(0, 0, 90), 0.2f);
                k.Can(body, new Vector3(0.17f * s + 0.125f * s, CoffinSeam, half + 0.04f), new Vector3(0.09f, 0.012f, 0.09f), Hex(0x8A5A22), new Vector3(0, 0, 90));
            }

            // The lid is the jaw: ajar at rest, flung up on the wind-up, slammed shut on the strike.
            var hinge = Pivot(f, body, "LidHinge", new Vector3(0, CoffinSeam, half));
            rig.weaponArm = hinge;
            var jaw = Part(f, hinge, "Lid", Vector3.zero);
            k.Custom(jaw, CoffinLidMesh, new Vector3(0, 0, -half), new Vector3(1f, 1f, CoffinDepth), lid);
            k.Box(jaw, new Vector3(0, -0.008f, -half), new Vector3(0.64f, 0.02f, CoffinDepth - 0.06f), lining);
            k.Custom(jaw, CoffinGrooveMesh, new Vector3(0, 0, -CoffinDepth - 0.004f), new Vector3(1f, 1f, 0.012f), shadow);
            k.Custom(jaw, CoffinPanelMesh, new Vector3(0, 0, -CoffinDepth - 0.009f), new Vector3(1f, 1f, 0.014f), panel);
            // The carved frame: a lighter lip all round the lid's face, so the coffin reads as cut wood.
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, jaw, new Vector3(0.337f * s, 0.015f, -CoffinDepth - 0.006f), new Vector3(0.412f * s, 0.38f, -CoffinDepth - 0.006f), Vector3.back, 0.034f, 0.034f, rimLight);
                Strip(k, jaw, new Vector3(0.412f * s, 0.38f, -CoffinDepth - 0.006f), new Vector3(0.286f * s, 1.155f, -CoffinDepth - 0.006f), Vector3.back, 0.034f, 0.034f, rimLight);
                // Iron straps round the shoulders of the coffin.
                k.Box(jaw, new Vector3(0.4f * s, 0.5f, -half), new Vector3(0.03f, 0.075f, CoffinDepth + 0.03f), iron, new Vector3(0, 0, 9f * s));
                k.Ball(jaw, new Vector3(0.418f * s, 0.5f, -CoffinDepth + 0.08f), Vector3.one * 0.05f, brass);
                k.Ball(jaw, new Vector3(0.418f * s, 0.5f, -0.1f), Vector3.one * 0.05f, brass);
            }

            k.Box(jaw, new Vector3(0, 1.152f, -CoffinDepth - 0.006f), new Vector3(0.6f, 0.034f, 0.034f), rimLight);
            k.Box(jaw, new Vector3(0, 0.02f, -CoffinDepth - 0.006f), new Vector3(0.68f, 0.045f, 0.036f), rimLight);
            // The back of the lid: three planks, two iron straps that run on from the sides, and what somebody scratched from inside.
            for (int i = -1; i <= 1; i += 2) k.Box(jaw, new Vector3(0.125f * i, 0.6f, 0.003f), new Vector3(0.016f, 1.06f, 0.016f), shadow);
            k.Box(jaw, new Vector3(0, 0.6f, 0.002f), new Vector3(0.2f, 1.02f, 0.012f), Color.Lerp(lid, rimLight, 0.35f));
            foreach (float y in new[] { 0.5f, 0.93f })
            {
                float wide = y < 0.7f ? 0.825f : 0.7f;
                k.Box(jaw, new Vector3(0, y, 0.006f), new Vector3(wide, 0.075f, 0.032f), iron);
                for (int i = -1; i <= 1; i++) k.Ball(jaw, new Vector3(i * wide * 0.4f, y, 0.024f), Vector3.one * 0.05f, brass);
            }

            for (int i = 0; i < 4; i++) k.Stroke(jaw, new[] { new Vector4(-0.05f + 0.033f * i, 0.82f - 0.01f * i, 0.008f, 0.004f), new Vector4(-0.056f + 0.033f * i, 0.74f, 0.01f, 0.014f), new Vector4(-0.07f + 0.033f * i, 0.62f + 0.02f * (i % 2), 0.008f, 0.003f) }, 0.6f, Vector3.forward, shadow, steps: 1);

            // The broad gold mark, a small crest pin by the upper corner, brass studs at the head.
            k.Box(jaw, new Vector3(0, 0.6f, -CoffinDepth - 0.024f), new Vector3(0.12f, 0.54f, 0.036f), mark, emission: 0.12f);
            k.Box(jaw, new Vector3(0, 0.75f, -CoffinDepth - 0.024f), new Vector3(0.4f, 0.12f, 0.03f), mark, emission: 0.12f);
            k.Box(jaw, new Vector3(0, 0.6f, -CoffinDepth - 0.012f), new Vector3(0.165f, 0.585f, 0.02f), Hex(0x8A5A22));
            k.Box(jaw, new Vector3(0, 0.75f, -CoffinDepth - 0.0125f), new Vector3(0.445f, 0.165f, 0.02f), Hex(0x8A5A22));
            k.Custom(jaw, ShapeMeshes.Gem, new Vector3(0.23f, 1.06f, -CoffinDepth - 0.03f), new Vector3(0.13f, 0.14f, 0.08f), mark, new Vector3(-90, 0, 45), 0.35f);
            k.Ball(jaw, new Vector3(0.23f, 1.06f, -CoffinDepth - 0.06f), Vector3.one * 0.04f, brass, emission: 0.3f);
            k.Ball(jaw, new Vector3(-0.2f, 1.1f, -CoffinDepth - 0.01f), Vector3.one * 0.055f, brass, emission: 0.2f);

            // Ivory cone teeth spaced along the lid's front rim and round its sides.
            // Fangs of uneven length, the two corner ones longest; stubs stand between them in the base.
            float[] fangs = { 0.2f, 0.12f, 0.15f, 0.11f, 0.13f, 0.21f };
            for (int i = 0; i < fangs.Length; i++)
            {
                float x = -0.28f + i * 0.112f;
                k.Cone(jaw, new Vector3(x, -fangs[i] * 0.5f + 0.02f, -CoffinDepth + 0.045f), new Vector3(0.095f, fangs[i], 0.085f), tooth, new Vector3(180, 0, (i % 2 == 0 ? 5f : -4f)));
            }

            for (int i = 0; i < 4; i++)
            {
                if (i == 2) continue;
                k.Cone(body, new Vector3(-0.225f + i * 0.15f, CoffinSeam + 0.045f, -half + 0.045f), new Vector3(0.07f, 0.1f, 0.065f), Hex(0xD6B98A), new Vector3(0, 0, i % 2 == 0 ? 4f : -5f));
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Teeth(k, jaw, new Vector3(0.3f * s, -0.04f, -CoffinDepth + 0.15f), new Vector3(0.3f * s, -0.04f, -0.2f), 2,
                    new Vector3(0.07f, 0.12f, 0.07f), tooth, Vector3.down);
            }

            f.Life.Swing(jaw, new Vector3(5f, 0, 0), 0.55f);
            rig.weaponTip = Anchor(f, jaw, "Tip", new Vector3(0, -0.02f, -CoffinDepth));
            rig.weaponRest = new Vector3(28, 0, 0);
            rig.weaponRaised = new Vector3(56, 0, 0);
            rig.weaponStruck = new Vector3(0, 0, 0);

            rig.bobSpeed = 1.3f;
            rig.ringScale = 1.1f;
            return Finish(f, 0.55f, new Vector3(0, 1.2f, -0.1f));
        }

        // ---------- Candle Wraith: melting wax body, flame head ----------

        private static Mesh WaxMesh => SculptMeshes.Skirt("GD_Wax", new[]
        {
            new Vector2(0.02f, -0.52f), new Vector2(0.1f, -0.46f), new Vector2(0.19f, -0.26f), new Vector2(0.26f, 0.05f),
            new Vector2(0.29f, 0.4f), new Vector2(0.32f, 0.62f), new Vector2(0.35f, 0.7f), new Vector2(0.3f, 0.76f),
            new Vector2(0.01f, 0.78f),
        }, 7, 0.09f, 0f, 4, true);

        /// <summary>Wax that has run over an edge and set in uneven tongues, one unit wide.</summary>
        private static Mesh WaxFringe => SculptMeshes.Fur("GD_WaxFringe", new[]
        {
            new Vector2(0.485f, -0.5f), new Vector2(0.52f, 0.05f), new Vector2(0.535f, 0.3f), new Vector2(0.47f, 0.5f),
        }, 9, 0.5f);

        private CharacterRig CandleWraith(Transform parent)
        {
            var f = Begin(parent, "CandleWraith");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var wax = Hex(0xF2DDB4);
            var waxWarm = Hex(0xFFCF86);
            var waxShade = Hex(0x9A83A8);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.55f, 0));
            rig.body = body;
            k.Custom(body, WaxMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), wax);
            // The pool of melted wax under the flame, lit from above, and the lip it runs over.
            k.Ring(body, new Vector3(0, 0.735f, 0), new Vector3(0.62f, 0.42f, 0.57f), waxWarm, emission: 0.25f);
            k.Can(body, new Vector3(0, 0.772f, 0), new Vector3(0.5f, 0.014f, 0.46f), Hex(0xFFC06A), emission: 0.6f);
            k.Custom(body, WaxFringe, new Vector3(0, 0.09f, 0), new Vector3(0.62f, 0.26f, 0.57f), waxShade);
            k.Custom(body, WaxFringe, new Vector3(0, -0.13f, 0), new Vector3(0.53f, 0.24f, 0.49f), Hex(0x7E698F), new Vector3(0, 20, 0));
            k.Custom(body, WaxFringe, new Vector3(0, 0.64f, 0), new Vector3(0.71f, 0.2f, 0.65f), waxWarm, new Vector3(0, 9, 0), 0.1f);
            // Drips over the rim and down the body.
            for (int i = 0; i < 11; i++)
            {
                float a = i * 0.57f + 0.3f;
                float len = 0.1f + 0.24f * Mathf.Abs(Mathf.Sin(i * 1.9f));
                float r = 0.325f;
                var at = new Vector3(Mathf.Sin(a) * r, 0.68f - len * 0.5f, -Mathf.Cos(a) * r * 0.92f);
                k.Pill(body, at, new Vector3(0.08f, len * 0.5f, 0.08f), i % 3 == 0 ? waxWarm : i % 3 == 1 ? wax : Hex(0xC4AA8C));
                k.Ball(body, at + Vector3.down * len * 0.45f, Vector3.one * 0.095f, i % 3 == 0 ? waxWarm : wax);
            }

            // Two candle stubs on the shoulders, burning low.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.23f * s, 0.76f, 0.1f), new Vector3(0.1f, 0.08f, 0.1f), wax);
                k.Can(body, new Vector3(0.23f * s, 0.86f, 0.1f), new Vector3(0.015f, 0.03f, 0.015f), Soot);
                k.Custom(body, FlameMesh, new Vector3(0.23f * s, 0.88f, 0.1f), new Vector3(0.07f, 0.12f, 0.07f), Hex(0xFFA21F), emission: 2f);
            }

            k.Can(body, new Vector3(0, 0.8f, 0), new Vector3(0.04f, 0.05f, 0.04f), Soot);
            // Sunken hollows in the wax: an old mouth that melted shut, and a row of ribs under it.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Pill(body, new Vector3(0.1f * s, 0.34f - i * 0.085f, -0.262f + i * 0.008f), new Vector3(0.026f, 0.075f - i * 0.012f, 0.02f), waxShade, new Vector3(0, 0, 66f * s));
                }
            }

            // The hem breaks into hanging tears instead of one point.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f;
                k.Pill(body, new Vector3(Mathf.Sin(a) * 0.13f, -0.38f - 0.04f * (i % 2), -Mathf.Cos(a) * 0.12f), new Vector3(0.075f, 0.13f, 0.075f), i % 2 == 0 ? waxShade : Hex(0x7E698F));
            }

            // The head is a flame with a face in it.
            var head = Flame(f, body, "Head", new Vector3(0, 0.8f, 0), 0.66f, FlameColors.Candle, 1.7f, 0.16f, true);
            rig.head = head;
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.082f * s, 0.27f, -0.165f), new Vector3(0.095f, 0.135f, 0.06f), Hex(0x2A0C04), new Vector3(0, 0, -16 * s));
            }

            k.Ball(head, new Vector3(0, 0.145f, -0.185f), new Vector3(0.1f, 0.055f, 0.05f), Hex(0x2A0C04));
            rig.castOrigin = Anchor(f, head, "Cast", new Vector3(0, 0.3f, -0.1f));

            // Melted arms with burning fingertips; both strike in the Twin.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Arm(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.33f * side, 0.55f, 0), wax, 0.13f, 0.22f, new Vector3(18, 0, 18 * side));
                k.Ball(arm, new Vector3(0, -0.47f, 0), new Vector3(0.18f, 0.16f, 0.18f), wax);
                k.Custom(arm, WaxFringe, new Vector3(0, -0.38f, 0), new Vector3(0.21f, 0.14f, 0.21f), waxShade, new Vector3(8, 0, 6f * side));
                k.Pill(arm, new Vector3(0.05f * side, -0.3f, -0.05f), new Vector3(0.05f, 0.08f, 0.05f), waxWarm);
                for (int t = -1; t <= 1; t++)
                {
                    var tip = new Vector3(0.05f * t, -0.6f + Mathf.Abs(t) * 0.03f, -0.03f);
                    k.Pill(arm, tip + Vector3.up * 0.05f, new Vector3(0.045f, 0.06f, 0.045f), waxShade);
                    k.Custom(arm, FlameMesh, tip + new Vector3(0, -0.05f, -0.03f), new Vector3(0.06f, 0.1f, 0.06f), Hex(0xFFA21F), emission: 2f);
                }

                if (side < 0)
                {
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.62f, 0));
                }
                else
                {
                    rig.offArm = arm;
                }
            }

            rig.weaponRest = new Vector3(18, 0, -18);
            var drop = Part(f, body, "Drip", new Vector3(0.2f, 0.22f, -0.2f));
            k.Ball(drop, Vector3.zero, new Vector3(0.07f, 0.09f, 0.07f), waxWarm);
            f.Life.Drip(drop, 0.55f, 0.4f);
            rig.bobSpeed = 1.2f;
            return Finish(f, 0.4f, new Vector3(0, 1.25f, 0));
        }

        // ---------- Bone Hound: a skeletal dog with glowing eyes ----------

        private CharacterRig BoneHound(Transform parent)
        {
            var f = Begin(parent, "BoneHound");
            var k = f.Kit;
            var rig = f.Rig;
            var iron = Hex(0x3A3440);
            var ember = Hex(0xFFB020);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.62f, 0.05f));
            rig.body = body;
            // Spine: an arched row of vertebrae with little spurs.
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float z = Mathf.Lerp(-0.36f, 0.44f, t);
                float y = 0.13f + Mathf.Sin(t * Mathf.PI) * 0.05f;
                k.Ball(body, new Vector3(0, y, z), new Vector3(0.1f, 0.09f, 0.1f), Bone);
                k.Cone(body, new Vector3(0, y + 0.06f, z + 0.01f), new Vector3(0.035f, 0.07f, 0.05f), BoneShade, new Vector3(20, 0, 0));
            }

            // Ribs, open at the top where they meet the spine, round a pale soul-light.
            for (int i = 0; i < 5; i++)
            {
                float z = -0.26f + i * 0.105f;
                var radius = new Vector2(0.21f - i * 0.014f, 0.22f - i * 0.022f);
                k.Arc(body, new Vector3(0, 0.14f - radius.y, z), radius, 105f, 435f, 12, new Vector2(0.035f, 0.035f), Bone);
            }

            k.Box(body, new Vector3(0, -0.3f, -0.12f), new Vector3(0.05f, 0.035f, 0.34f), BoneShade);
            k.Ball(body, new Vector3(0, -0.05f, 0.0f), new Vector3(0.23f, 0.2f, 0.42f), Hex(0x2B1A40));
            k.Ball(body, new Vector3(0, -0.06f, -0.12f), Vector3.one * 0.17f, Lavender, emission: 1.0f);
            Halo(f, body, new Vector3(0, -0.06f, -0.1f), 0.75f, new Color(0.7f, 0.6f, 1f, 0.45f), 0.25f, 0.7f);
            // Hips and shoulder blades: flat bones that swing out from the spine and carry the legs.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(body, new[] { new Vector4(0.02f * s, 0.15f, 0.36f, 0.07f), new Vector4(0.1f * s, 0.17f, 0.4f, 0.13f), new Vector4(0.155f * s, 0.09f, 0.44f, 0.1f), new Vector4(0.15f * s, 0.0f, 0.43f, 0.08f) }, 0.45f, new Vector3(0.6f * s, 1, 0.3f), Bone, BoneShade, steps: 2, sides: 7);
                k.Stroke(body, new[] { new Vector4(0.045f * s, 0.2f, -0.3f, 0.05f), new Vector4(0.125f * s, 0.14f, -0.31f, 0.14f), new Vector4(0.17f * s, 0.03f, -0.32f, 0.1f), new Vector4(0.155f * s, -0.08f, -0.32f, 0.06f) }, 0.32f, new Vector3(s, 0.3f, 0), Bone, BoneShade, steps: 2, sides: 7);
            }

            for (int i = 0; i < 3; i++) k.Ball(body, new Vector3(0, 0.14f + i * 0.04f, -0.42f - i * 0.05f), Vector3.one * 0.085f, Bone);
            // A spiked iron collar with a broken chain.
            k.Ring(body, new Vector3(0, 0.2f, -0.52f), new Vector3(0.24f, 0.4f, 0.24f), iron, new Vector3(70, 0, 0));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.6f;
                var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a) * 0.35f, -Mathf.Cos(a) * 0.4f);
                k.Cone(body, new Vector3(0, 0.2f, -0.52f) + dir * 0.13f, new Vector3(0.035f, 0.07f, 0.035f), Palette.SteelDark,
                    Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            }

            Chain(k, body, new Vector3(0, 0.08f, -0.56f), new Vector3(0, -0.06f, -0.01f), 3, 0.07f, iron);

            var head = Part(f, body, "Head", new Vector3(0, 0.27f, -0.56f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.05f, 0.03f), new Vector3(0.3f, 0.27f, 0.32f), Bone);
            k.Box(head, new Vector3(0, 0.1f, -0.1f), new Vector3(0.26f, 0.05f, 0.1f), BoneShade, new Vector3(-10, 0, 0));
            k.Stroke(head, new[] { new Vector4(0, 0.03f, -0.04f, 0.2f), new Vector4(0, 0.01f, -0.15f, 0.175f), new Vector4(0, -0.02f, -0.27f, 0.14f), new Vector4(0, -0.024f, -0.35f, 0.125f), new Vector4(0, -0.03f, -0.378f, 0.08f) }, 0.72f, Vector3.up, Bone, steps: 2, sides: 10, square: 2.6f);
            k.Ball(head, new Vector3(0, 0.012f, -0.365f), new Vector3(0.1f, 0.07f, 0.055f), Soot);
            k.Box(head, new Vector3(0, -0.076f, -0.2f), new Vector3(0.13f, 0.02f, 0.28f), Hex(0x3A1424));
            Strip(k, head, new Vector3(0.05f, 0.18f, -0.02f), new Vector3(0.09f, 0.15f, 0.07f), Vector3.up, 0.014f, 0.02f, BoneShade);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.088f * s, 0.068f, -0.112f), new Vector3(0.135f, 0.115f, 0.075f), Soot);
                k.Block(head, new Vector3(0.085f * s, 0.128f, -0.135f), new Vector3(0.13f, 0.035f, 0.08f), Bone, new Vector3(6, 0, 17f * s), bevel: 0.012f);
                k.Cone(head, new Vector3(0.115f * s, 0.22f, 0.07f), new Vector3(0.11f, 0.21f, 0.06f), Bone, new Vector3(-10, 0, -22 * s));
                k.Cone(head, new Vector3(0.113f * s, 0.212f, 0.052f), new Vector3(0.06f, 0.14f, 0.05f), BoneShade, new Vector3(-10, 0, -22 * s));
                Teeth(k, head, new Vector3(0.065f * s, -0.09f, -0.33f), new Vector3(0.065f * s, -0.09f, -0.12f), 4,
                    new Vector3(0.025f, 0.05f, 0.025f), Bone, Vector3.down);
            }

            GlowEyes(f, head, new Vector3(0, 0.07f, -0.14f), 0.085f, new Vector3(0.075f, 0.055f, 0.04f), ember, 2.2f);

            // The jaw bites: open at rest, wide on the wind-up, snapped shut on the strike.
            var jaw = Part(f, head, "Jaw", new Vector3(0, -0.07f, 0.02f));
            rig.weaponArm = jaw;
            k.Stroke(jaw, new[] { new Vector4(0, 0.0f, 0.0f, 0.17f), new Vector4(0, -0.035f, -0.1f, 0.16f), new Vector4(0, -0.036f, -0.24f, 0.135f), new Vector4(0, -0.026f, -0.33f, 0.09f) }, 0.4f, Vector3.up, BoneShade, steps: 2, sides: 8, square: 3f);
            for (int s = -1; s <= 1; s += 2)
            {
                Teeth(k, jaw, new Vector3(0.06f * s, 0f, -0.3f), new Vector3(0.06f * s, 0f, -0.1f), 4, new Vector3(0.025f, 0.05f, 0.025f), Bone, Vector3.up);
            }

            rig.weaponTip = Anchor(f, jaw, "Tip", new Vector3(0, -0.01f, -0.32f));
            rig.weaponRest = new Vector3(-14, 0, 0);
            rig.weaponRaised = new Vector3(-42, 0, 0);
            rig.weaponStruck = new Vector3(4, 0, 0);

            // Front legs walk with the rig; hind legs stand on the root.
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.15f * side, 0.52f, -0.28f));
                BoneLeg(k, leg, 0.52f, false);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
                var hind = Pivot(f, f.Root, "Hind", new Vector3(0.15f * side, 0.6f, 0.46f));
                BoneLeg(k, hind, 0.6f, true);
            }

            var tail = Hang(f, body, "Tail", new Vector3(0, 0.12f, 0.52f), 14f, 1.3f, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                k.Ball(tail, new Vector3(0, 0.05f * i, 0.075f * i), Vector3.one * (0.075f - i * 0.008f), i % 2 == 0 ? Bone : BoneShade);
            }

            rig.bobSpeed = 2.4f;
            rig.ringScale = 0.95f;
            // Grounded: the back stays below the Knight's waist.
            return Finish(f, 0.7f, new Vector3(0, 0.85f, -0.25f), 0.88f);
        }

        /// <summary>A bone leg from the hip to a paw: thigh, knee, shin, paw and toes. Hind legs bend back.</summary>
        private static void BoneLeg(EnemyKit k, Transform leg, float hip, bool hind)
        {
            float bend = hind ? 1f : -0.4f;
            k.Custom(leg, SculptMeshes.Bone, new Vector3(0, -hip * 0.24f, -0.04f * bend), new Vector3(0.12f, hip * 0.54f, 0.12f), Bone, new Vector3(-14 * bend, 0, 0));
            k.Custom(leg, SculptMeshes.Bone, new Vector3(0, -hip * 0.72f, -0.04f * bend), new Vector3(0.095f, hip * 0.5f, 0.095f), Bone, new Vector3(12 * bend, 0, 0));
            k.Ball(leg, new Vector3(0, -hip + 0.035f, -0.06f), new Vector3(0.12f, 0.06f, 0.15f), BoneShade);
            for (int t = -1; t <= 1; t++)
            {
                k.Pill(leg, new Vector3(0.035f * t, -hip + 0.025f, -0.13f), new Vector3(0.03f, 0.04f, 0.03f), Bone, new Vector3(-90, 0, 0));
            }
        }
    }
}
