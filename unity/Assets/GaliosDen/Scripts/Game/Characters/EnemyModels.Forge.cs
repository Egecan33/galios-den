using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Ossuary Forge's four: soot iron, old bone and embers.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Iron = Palette.Hex(0x3A3A42);
        private static readonly Color IronDark = Palette.Hex(0x222026);
        private static readonly Color IronEdge = Palette.Hex(0x5C5A62);
        private static readonly Color Ember = Palette.Hex(0xE8530C);
        private static readonly Color EmberHot = Palette.Hex(0xFFB23A);
        private static readonly Color ForgeBone = Palette.Hex(0xE6D8BC);
        private static readonly Color Leather = Palette.Hex(0x5A3A26);
        private static readonly Color LeatherDark = Palette.Hex(0x3A2418);
        private static readonly Color Ash = Palette.Hex(0x8F8C92);

        // ---------- Forge Golem: a walking furnace ----------

        private static Mesh BoilerMesh => ShapeMeshes.Lathe("GD_Boiler", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.6f, 0.16f), new Vector2(0.64f, 0.5f), new Vector2(0.6f, 0.86f),
            new Vector2(0.48f, 1.02f), new Vector2(0.26f, 1.1f), new Vector2(0f, 1.12f),
        }, 16, false);

        private CharacterRig ForgeGolem(Transform parent)
        {
            var f = Begin(parent, "ForgeGolem");
            var k = f.Kit;
            var rig = f.Rig;
            // Burnt copper over soot-black iron, the seams worn bright: warm against the plum floor.
            var copper = Hex(0x7A4A30);
            var copperDark = Hex(0x5A3324);
            var copperEdge = Hex(0xBE7A44);
            var sootIron = Hex(0x2A1C20);
            var horn = Hex(0xF0A24E);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.3f * side, 0.5f, 0));
                k.Can(leg, new Vector3(0, -0.24f, 0), new Vector3(0.26f, 0.22f, 0.26f), copper);
                k.Ring(leg, new Vector3(0, -0.12f, 0), new Vector3(0.36f, 0.4f, 0.36f), copperEdge);
                k.Block(leg, new Vector3(0, -0.43f, -0.06f), new Vector3(0.38f, 0.14f, 0.46f), copperDark, bevel: 0.04f);
                k.Box(leg, new Vector3(0, -0.435f, -0.24f), new Vector3(0.4f, 0.1f, 0.13f), sootIron);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.46f, 0));
            rig.body = body;
            k.Custom(body, BoilerMesh, Vector3.zero, new Vector3(1f, 1f, 0.92f), copper);
            foreach (float y in new[] { 0.14f, 0.92f })
            {
                k.Can(body, new Vector3(0, y, 0), new Vector3(1.3f, 0.045f, 1.2f), copperEdge);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 10f;
                    k.Ball(body, new Vector3(Mathf.Sin(a) * 0.645f, y, -Mathf.Cos(a) * 0.595f), Vector3.one * 0.075f, Hex(0xE0A060));
                }
            }

            // Boiler plates: upright seams with a lapped edge, a darker belly plate low on each side, soot under the top band.
            for (int i = 0; i < 8; i++)
            {
                float deg = 45f * i + 22.5f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < 40f) continue;
                Strip(k, body, Around(deg, 0.612f, 0.18f), Around(deg, 0.646f, 0.52f), Around(deg, 1f, 0f), 0.05f, 0.035f, copperDark);
                Strip(k, body, Around(deg, 0.646f, 0.52f), Around(deg, 0.606f, 0.88f), Around(deg, 1f, 0f), 0.05f, 0.035f, copperDark);
            }

            k.Can(body, new Vector3(0, 0.865f, 0), new Vector3(1.235f, 0.02f, 1.135f), sootIron);
            k.Can(body, new Vector3(0, 0.055f, 0), new Vector3(1.12f, 0.035f, 1.03f), sootIron);
            // The whole golem is built round its furnace mouth: a broad orange aperture behind
            // four thick bars, framed in edged iron, the fire showing through.
            k.Box(body, new Vector3(0, 0.5f, -0.56f), new Vector3(0.7f, 0.6f, 0.08f), sootIron);
            k.Box(body, new Vector3(0, 0.5f, -0.6f), new Vector3(0.54f, 0.44f, 0.02f), Hex(0xD8400C), emission: 0.55f);
            k.Box(body, new Vector3(0, 0.38f, -0.606f), new Vector3(0.52f, 0.2f, 0.02f), Hex(0xFF8A1E), emission: 0.8f);
            for (int i = 0; i < 5; i++) k.Ball(body, new Vector3(-0.2f + i * 0.1f, 0.295f, -0.6f), new Vector3(0.12f, 0.09f, 0.06f), i % 2 == 0 ? Hex(0xFFC23A) : Hex(0x3A1410), emission: i % 2 == 0 ? 0.9f : 0f);
            for (int i = 0; i < 4; i++) k.Box(body, new Vector3(-0.18f + i * 0.12f, 0.5f, -0.625f), new Vector3(0.045f, 0.46f, 0.045f), sootIron);
            k.Box(body, new Vector3(0, 0.8f, -0.625f), new Vector3(0.78f, 0.09f, 0.08f), copperEdge);
            for (int s = -1; s <= 1; s += 2) for (int t = 0; t < 2; t++) k.Ball(body, new Vector3(0.345f * s, 0.8f - 0.6f * t, -0.67f), Vector3.one * 0.05f, sootIron);
            k.Box(body, new Vector3(0, 0.2f, -0.625f), new Vector3(0.78f, 0.09f, 0.08f), copperEdge);
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.345f * s, 0.5f, -0.625f), new Vector3(0.08f, 0.6f, 0.076f), copperEdge);
            Flame(f, body, "Furnace", new Vector3(0, 0.3f, -0.585f), 0.4f, FlameColors.Forge, 1.3f, 0.3f);

            // Chimneys out of the back, coughing embers.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.28f * s, 1.12f, 0.3f), new Vector3(0.15f, 0.26f, 0.15f), sootIron, new Vector3(-10, 0, -8 * s));
                k.Ring(body, new Vector3(0.29f * s, 1.36f, 0.34f), new Vector3(0.24f, 0.5f, 0.24f), copperEdge, new Vector3(-10, 0, -8 * s));
                k.Can(body, new Vector3(0.29f * s, 1.36f, 0.34f), new Vector3(0.11f, 0.02f, 0.11f), Ember, new Vector3(-10, 0, -8 * s), 1.6f);
            }

            var embers = Part(f, body, "Embers", new Vector3(0, 1.45f, 0.34f));
            k.Ball(embers, new Vector3(-0.3f, 0, 0), Vector3.one * 0.06f, EmberHot, emission: 2.5f);
            k.Ball(embers, new Vector3(0.27f, 0.22f, 0.02f), Vector3.one * 0.045f, Ember, emission: 2.5f);
            k.Ball(embers, new Vector3(-0.24f, 0.4f, -0.03f), Vector3.one * 0.035f, EmberHot, emission: 2.5f);
            f.Life.Rise(embers, 0.7f, 0.6f);

            // A pressure dial on the shoulder of the boiler.
            k.Can(body, new Vector3(-0.42f, 0.98f, -0.36f), new Vector3(0.17f, 0.02f, 0.17f), copperEdge, new Vector3(-52, 38, 0));
            k.Can(body, new Vector3(-0.43f, 0.99f, -0.372f), new Vector3(0.125f, 0.018f, 0.125f), Hex(0xF2E2BC), new Vector3(-52, 38, 0));

            // A pot helmet with a glowing slit and a pair of bone horns.
            var head = Part(f, body, "Head", new Vector3(0, 1.08f, -0.12f));
            rig.head = head;
            k.Custom(head, DomeMesh, new Vector3(0, -0.04f, 0), new Vector3(0.5f, 0.56f, 0.48f), copper);
            k.Can(head, new Vector3(0, -0.02f, 0), new Vector3(0.5f, 0.07f, 0.48f), copperEdge);
            k.Box(head, new Vector3(0, 0.1f, -0.2f), new Vector3(0.36f, 0.095f, 0.06f), Hex(0x120A0C));
            k.Box(head, new Vector3(0, 0.165f, -0.2f), new Vector3(0.38f, 0.04f, 0.09f), copperEdge, new Vector3(10, 0, 0));
            for (int i = -1; i <= 1; i++) k.Box(head, new Vector3(0.07f * i, 0.0f, -0.235f), new Vector3(0.022f, 0.09f, 0.03f), sootIron);
            k.Box(head, new Vector3(0, -0.06f, -0.22f), new Vector3(0.04f, 0.18f, 0.04f), copperEdge);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Cone(head, new Vector3(0.28f * s, 0.12f, 0), new Vector3(0.19f, 0.32f, 0.19f), horn, new Vector3(0, 0, -72 * s));
                k.Ring(head, new Vector3(0.235f * s, 0.105f, 0), new Vector3(0.2f, 0.36f, 0.2f), sootIron, new Vector3(0, 0, -72 * s));
                k.Cone(head, new Vector3(0.445f * s, 0.29f, 0), new Vector3(0.14f, 0.34f, 0.14f), Hex(0xFFCB80), new Vector3(0, 0, -16 * s));
            }

            GlowEyes(f, head, new Vector3(0, 0.1f, -0.235f), 0.08f, new Vector3(0.1f, 0.05f, 0.03f), EmberHot, 1.2f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Arm(f, body, side < 0 ? "HammerArm" : "OffArm", new Vector3(0.7f * side, 0.84f, 0), copper, 0.2f, 0.26f);
                k.Ball(arm, Vector3.zero, new Vector3(0.42f, 0.38f, 0.42f), copperEdge);
                k.Ring(arm, new Vector3(0, -0.3f, 0), new Vector3(0.32f, 0.4f, 0.32f), sootIron);
                if (side < 0)
                {
                    // A hammer for a fist: an iron block banded in brass, hot at the face.
                    k.Block(arm, new Vector3(0, -0.66f, 0), new Vector3(0.4f, 0.34f, 0.4f), sootIron, bevel: 0.05f);
                    k.Box(arm, new Vector3(0, -0.66f, 0), new Vector3(0.43f, 0.09f, 0.43f), copperEdge);
                    k.Box(arm, new Vector3(0, -0.83f, 0), new Vector3(0.3f, 0.04f, 0.3f), Ember, emission: 0.9f);
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.86f, 0));
                }
                else
                {
                    k.Ball(arm, new Vector3(0, -0.62f, 0), new Vector3(0.3f, 0.28f, 0.3f), sootIron);
                    for (int t = -1; t <= 1; t++) k.Box(arm, new Vector3(0.07f * t, -0.74f, -0.08f), new Vector3(0.06f, 0.1f, 0.06f), copperEdge);
                    rig.offArm = arm;
                }
            }

            rig.castOrigin = Anchor(f, body, "Cast", new Vector3(0, 0.5f, -0.66f));
            rig.ringScale = 1.15f;
            rig.bobSpeed = 1.4f;
            // Taller than the Knight's helmet, as golems should be.
            return Finish(f, 0.75f, new Vector3(0, 1.15f, 0), 1.24f);
        }

        // ---------- Ember Bats: a little swarm ----------

        private CharacterRig EmberBats(Transform parent)
        {
            var f = Begin(parent, "EmberBats");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var fur = Palette.Hex(0x452A34);
            var membrane = Palette.Hex(0xD9480F);
            var bone = Palette.Hex(0x24161C);

            var swarm = Part(f, f.Root, "Swarm", new Vector3(0, 1.2f, 0));
            rig.body = swarm;
            var spots = new[] { new Vector3(-0.42f, 0.1f, 0f), new Vector3(0.42f, 0.34f, 0.18f), new Vector3(0.05f, -0.26f, -0.22f) };
            var sizes = new[] { 1f, 0.85f, 0.78f };
            for (int b = 0; b < 3; b++)
            {
                var bat = Part(f, swarm, "Bat" + b, spots[b], new Vector3(0, (b - 1) * 18f, 0));
                float s = sizes[b];
                k.Ball(bat, Vector3.zero, new Vector3(0.36f, 0.33f, 0.32f) * s, fur);
                // Fur down the back in tufts, its tips still glowing: the bat carries the forge's heat with it.
                for (int i = 0; i < 7; i++)
                {
                    float over = i < 3 ? 38f : i < 5 ? 78f : 112f;
                    float across = (i < 3 ? i - 1f : i < 5 ? i - 3.5f : i - 5.5f) * 46f;
                    var out1 = Quaternion.Euler(0, across, 0) * (Quaternion.Euler(-over, 0, 0) * Vector3.up);
                    out1.z = Mathf.Abs(out1.z);
                    var root = Vector3.Scale(out1, new Vector3(0.155f, 0.14f, 0.135f));
                    k.Stroke(bat, new[] { Key(root * s, 0.1f * s), Key((Vector3.Scale(out1, new Vector3(0.19f, 0.175f, 0.175f)) + Vector3.down * 0.03f) * s, 0.09f * s), Key((Vector3.Scale(out1, new Vector3(0.22f, 0.2f, 0.225f)) + Vector3.down * 0.095f) * s, 0.008f * s) },
                        0.55f, out1, Color.Lerp(fur, Palette.Hex(0x6A3A3A), 0.4f), i % 2 == 0 ? Palette.Hex(0xE8541A) : fur, steps: 2);
                }

                // A pale ruff under the chin and little feet tucked up.
                k.Ball(bat, new Vector3(0, -0.075f, -0.075f) * s, new Vector3(0.24f, 0.13f, 0.18f) * s, Palette.Hex(0x9A6A5A));
                for (int t = -1; t <= 1; t += 2) k.Ball(bat, new Vector3(0.055f * t, -0.165f, -0.02f) * s, new Vector3(0.05f, 0.05f, 0.08f) * s, bone);
                k.Ball(bat, new Vector3(0, 0.035f, -0.12f) * s, new Vector3(0.26f, 0.2f, 0.12f) * s, bone);
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Stroke(bat, new[] { Key(new Vector3(0.07f * e, 0.1f, 0) * s, 0.09f * s), Key(new Vector3(0.105f * e, 0.2f, 0) * s, 0.13f * s), Key(new Vector3(0.135f * e, 0.29f, 0.012f) * s, 0.075f * s), Key(new Vector3(0.15f * e, 0.35f, 0.03f) * s, 0.006f * s) }, 0.45f, Vector3.back, fur, steps: 2, sides: 7);
                    k.Stroke(bat, new[] { Key(new Vector3(0.085f * e, 0.14f, -0.026f) * s, 0.04f * s), Key(new Vector3(0.107f * e, 0.205f, -0.03f) * s, 0.07f * s), Key(new Vector3(0.132f * e, 0.29f, -0.01f) * s, 0.006f * s) }, 0.4f, Vector3.back, membrane, emission: 0.25f, steps: 2);
                    k.Ball(bat, new Vector3(0.068f * e, 0.05f, -0.165f) * s, new Vector3(0.088f, 0.08f, 0.05f) * s, EmberHot, new Vector3(0, 0, 14f * e), 1.2f);
                    k.Cone(bat, new Vector3(0.036f * e, -0.05f, -0.172f) * s, new Vector3(0.034f, 0.07f, 0.03f) * s, ForgeBone, new Vector3(180, 0, 0));
                }

                k.Box(bat, new Vector3(0, -0.018f, -0.172f) * s, new Vector3(0.12f, 0.016f, 0.014f) * s, Soot);
                k.Cone(bat, new Vector3(0, -0.17f, 0.04f) * s, new Vector3(0.08f, 0.1f, 0.08f) * s, fur, new Vector3(180, 0, 0));
                for (int w = -1; w <= 1; w += 2)
                {
                    var wing = Part(f, bat, "Wing", new Vector3(0.12f * w, 0.04f, 0.02f) * s, new Vector3(0, 0, 10 * w));
                    k.Custom(wing, BatWingMesh, Vector3.zero, new Vector3(0.96f * w, 0.98f, 0.02f) * s, membrane, emission: 0.3f);
                    // Lit skin near the body and three finger bones, so the wing reads as a wing and not a leaf.
                    k.Custom(wing, BatWingMesh, new Vector3(0.01f * w, 0.004f, 0) * s, new Vector3(0.52f * w, 0.62f, 0.032f) * s, Palette.Hex(0xFF8A2A), emission: 0.45f);
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = (8f - 27f * i) * w;
                        var along = Quaternion.Euler(0, 0, turn) * new Vector3(w, 0, 0);
                        float len = 0.4f - 0.07f * i;
                        k.Box(wing, (new Vector3(0.03f * w, 0.05f, 0) + along * len * 0.5f) * s, new Vector3(len, 0.018f, 0.045f) * s, bone, new Vector3(0, 0, turn));
                    }

                    k.Box(wing, new Vector3(0.22f * w, 0.1f, 0) * s, new Vector3(0.46f, 0.025f, 0.035f) * s, fur, new Vector3(0, 0, 10 * w));
                    f.Life.Swing(wing, new Vector3(0, 0, 42f * w), 5.5f + b * 0.6f, b * 0.31f);
                }

                f.Life.Hover(bat, new Vector3(0.05f * (b - 1), 0.1f, 0.04f), 0.9f + b * 0.23f, b * 0.37f);
            }

            rig.castOrigin = Anchor(f, swarm, "Cast", Vector3.zero);
            rig.weaponTip = Anchor(f, swarm, "Tip", new Vector3(0, 0, -0.3f));
            rig.ringScale = 0.9f;
            rig.bobSpeed = 2.6f;
            rig.bobAmplitude = 0.03f;
            return Finish(f, 0.45f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Chain Jailer: a hooded brute dragging a chain and hook ----------

        /// <summary>A leather apron bent round the front of a broad belly, a little wider at the hem.</summary>
        private static Mesh JailerApron => SculptMeshes.Plate("GD_JailerApron", new[]
        {
            new Vector2(0.45f, -0.5f), new Vector2(0.485f, -0.25f), new Vector2(0.5f, 0f), new Vector2(0.495f, 0.3f), new Vector2(0.46f, 0.5f),
        }, new[] { new Vector2(44, 44), new Vector2(42, 42), new Vector2(37, 37), new Vector2(32, 32), new Vector2(29, 29) }, 0.05f, 12);

        private CharacterRig ChainJailer(Transform parent)
        {
            var f = Begin(parent, "ChainJailer");
            var k = f.Kit;
            var rig = f.Rig;
            var chain = Palette.Hex(0x7C7480);
            var skin = Palette.Hex(0xD99C68);
            var brass = Palette.Hex(0xDBA23F);

            Legs(f, 0.6f, 0.2f, 0.2f, Palette.Hex(0x2E2626), Palette.Hex(0x1E1816), Palette.Hex(0x120E0C));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.42f, 0), new Vector3(0.98f, 0.9f, 0.72f), skin);
            k.Ball(body, new Vector3(0, 0.18f, -0.06f), new Vector3(0.86f, 0.55f, 0.66f), skin);
            k.Ring(body, new Vector3(0, 0.08f, 0), new Vector3(0.88f, 0.4f, 0.7f), LeatherDark);
            k.Box(body, new Vector3(0, 0.08f, -0.34f), new Vector3(0.16f, 0.12f, 0.05f), brass);
            // Leather apron, burnt at the hem, rivets down the straps.
            k.Custom(body, JailerApron, new Vector3(0, 0.1f, 0), new Vector3(0.95f, 0.72f, 0.8f), Leather);
            // Stitching round the edge, a pocket with tongs in it, old scorch marks.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 6; i++) k.Box(body, new Vector3((0.222f + 0.009f * i) * s, 0.36f - i * 0.105f, -0.347f + i * (i > 3 ? 0.004f : -0.001f)), new Vector3(0.014f, 0.05f, 0.022f), Palette.Hex(0xC79A68), new Vector3(0, -34f * s, 0));
            }

            k.Box(body, new Vector3(0.07f, 0.18f, -0.4f), new Vector3(0.24f, 0.2f, 0.035f), Palette.Hex(0x7A4E32), new Vector3(0, -8, 0));
            k.Box(body, new Vector3(0.07f, 0.275f, -0.403f), new Vector3(0.26f, 0.035f, 0.045f), LeatherDark, new Vector3(0, -8, 0));
            for (int s = -1; s <= 1; s += 2) k.Can(body, new Vector3(0.07f + 0.03f * s, 0.345f, -0.4f), new Vector3(0.026f, 0.08f, 0.026f), chain, new Vector3(-4, 0, -9f * s));
            // Chest, a belly fold and a scar.
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.19f * s, 0.58f, -0.24f), new Vector3(0.36f, 0.26f, 0.24f), skin, new Vector3(0, 0, -8f * s));
            Strip(k, body, new Vector3(0.3f, 0.62f, -0.352f), new Vector3(0.18f, 0.5f, -0.372f), Vector3.back, 0.018f, 0.02f, Palette.Hex(0x8A3A34));
            // Straps cross on the bare back through an iron ring.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(body, new[] { new Vector4(0.27f * s, 0.78f, 0.1f, 0.085f), new Vector4(0.17f * s, 0.66f, 0.305f, 0.09f), new Vector4(0, 0.45f, 0.375f, 0.09f), new Vector4(-0.2f * s, 0.24f, 0.345f, 0.09f), new Vector4(-0.32f * s, 0.1f, 0.26f, 0.085f) }, 0.28f, Vector3.forward, Leather, LeatherDark, steps: 3, square: 3f);
            }

            k.Ring(body, new Vector3(0, 0.45f, 0.385f), new Vector3(0.19f, 0.34f, 0.19f), chain, new Vector3(90, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.2f * s, 0.58f, -0.3f), new Vector3(0.07f, 0.36f, 0.03f), Leather, new Vector3(-20, 0, 12 * s));
                k.Ball(body, new Vector3(0.24f * s, 0.62f, -0.36f), Vector3.one * 0.055f, brass);
                k.Ball(body, new Vector3(0.36f * s, 0.62f, 0), new Vector3(0.38f, 0.32f, 0.38f), skin);
            }

            // A chain bandolier from shoulder to hip.
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                var at = Vector3.Lerp(new Vector3(0.34f, 0.72f, -0.32f), new Vector3(-0.34f, 0.12f, -0.4f), t);
                at.z -= Mathf.Sin(t * Mathf.PI) * 0.06f;
                k.Ring(body, at, new Vector3(0.11f, 0.17f, 0.15f), i % 2 == 0 ? chain : Palette.Hex(0x575060), new Vector3(90, i % 2 == 0 ? 0 : 90, 48));
            }

            // Leather hood over an iron mask.
            var head = Part(f, body, "Head", new Vector3(0, 0.92f, -0.08f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.06f, 0.02f), new Vector3(0.42f, 0.46f, 0.42f), LeatherDark);
            Strip(k, head, new Vector3(0, 0.27f, -0.11f), new Vector3(0, 0.3f, 0.05f), Vector3.up, 0.03f, 0.03f, Leather);
            k.Stroke(head, new[] { new Vector4(0, 0.2f, 0.08f, 0.3f), new Vector4(0, 0.28f, 0.16f, 0.2f), new Vector4(0, 0.31f, 0.25f, 0.11f), new Vector4(0, 0.28f, 0.33f, 0.015f) }, 1f, Vector3.right, LeatherDark, steps: 3, sides: 10);
            k.Custom(head, CowlMesh, new Vector3(0, -0.1f, 0.05f), new Vector3(0.66f, 0.24f, 0.56f), LeatherDark);
            Strip(k, head, new Vector3(0, 0.2f, 0.215f), new Vector3(0, -0.02f, 0.235f), Vector3.forward, 0.03f, 0.02f, Leather);
            k.Block(head, new Vector3(0, 0.04f, -0.185f), new Vector3(0.3f, 0.32f, 0.07f), Palette.Hex(0x4C4654), new Vector3(-4, 0, 0), bevel: 0.022f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Dark holes for the eyes under a riveted brow, straps back to the hood.
                k.Box(head, new Vector3(0.072f * s, 0.082f, -0.218f), new Vector3(0.115f, 0.065f, 0.024f), Palette.Hex(0x0E0A0C), new Vector3(-4, 0, -8f * s));
                k.Box(head, new Vector3(0.075f * s, 0.135f, -0.225f), new Vector3(0.14f, 0.036f, 0.04f), Palette.Hex(0x756D80), new Vector3(-4, 0, 11f * s));
                k.Box(head, new Vector3(0.185f * s, 0.06f, -0.09f), new Vector3(0.05f, 0.05f, 0.2f), Leather, new Vector3(0, -16f * s, 0));
            }
            k.Box(head, new Vector3(0, 0.04f, -0.225f), new Vector3(0.04f, 0.3f, 0.02f), IronEdge);
            for (int i = 0; i < 3; i++) k.Box(head, new Vector3(0, -0.04f - i * 0.035f, -0.225f), new Vector3(0.18f, 0.012f, 0.02f), IronDark);
            for (int s = -1; s <= 1; s += 2) k.Ball(head, new Vector3(0.12f * s, 0.16f, -0.22f), Vector3.one * 0.03f, IronEdge);
            GlowEyes(f, head, new Vector3(0, 0.08f, -0.234f), 0.07f, new Vector3(0.08f, 0.035f, 0.03f), EmberHot, 1.2f, new Vector3(0, 0, -10));

            // The weapon hand drags a chain that ends in a meat hook.
            var hookArm = Arm(f, body, "HookArm", new Vector3(-0.5f, 0.6f, 0), skin, 0.17f, 0.25f);
            k.Custom(hookArm, BossCuff, new Vector3(0, -0.36f, 0), new Vector3(0.275f, 0.17f, 0.275f), Leather);
            foreach (float y in new[] { -0.29f, -0.43f }) k.Can(hookArm, new Vector3(0, y, 0), new Vector3(0.285f, 0.011f, 0.285f), LeatherDark);
            k.Ball(hookArm, new Vector3(0, -0.36f, -0.155f), Vector3.one * 0.05f, brass);
            Fist(k, hookArm, new Vector3(0, -0.55f, 0), 0.19f, skin, -1);
            rig.weaponArm = hookArm;
            rig.weaponRest = new Vector3(18, 0, -8);
            // The chain is held short, so the hook swings at hand level instead of trailing on the floor.
            var drag = Hang(f, hookArm, "Chain", new Vector3(0, -0.6f, 0), 16f, 1.2f, 0.7f);
            Chain(k, drag, new Vector3(0, -0.06f, 0), new Vector3(0, -0.11f, 0), 2, 0.16f, chain);
            // The shank hangs from the last link and the point turns outward, clear of the floor even at full swing.
            k.Arc(drag, new Vector3(-0.16f, -0.28f, 0), new Vector2(0.16f, 0.18f), 160f, 360f, 8, new Vector2(0.06f, 0.055f), Palette.Hex(0xC4BECA));
            k.Cone(drag, new Vector3(-0.31f, -0.22f, 0), new Vector3(0.075f, 0.14f, 0.055f), Palette.Hex(0xC4BECA), new Vector3(0, 0, -20));
            k.Box(drag, new Vector3(-0.16f, -0.45f, 0), new Vector3(0.045f, 0.045f, 0.045f), Palette.Hex(0x6A1E12));
            rig.weaponTip = Anchor(f, drag, "Tip", new Vector3(-0.16f, -0.46f, 0));

            var coilArm = Arm(f, body, "CoilArm", new Vector3(0.5f, 0.6f, 0), skin, 0.17f, 0.25f, new Vector3(30, 0, 18));
            k.Custom(coilArm, BossCuff, new Vector3(0, -0.36f, 0), new Vector3(0.275f, 0.17f, 0.275f), Leather);
            foreach (float y in new[] { -0.29f, -0.43f }) k.Can(coilArm, new Vector3(0, y, 0), new Vector3(0.285f, 0.011f, 0.285f), LeatherDark);
            k.Ball(coilArm, new Vector3(0, -0.36f, -0.155f), Vector3.one * 0.05f, brass);
            Fist(k, coilArm, new Vector3(0, -0.55f, 0), 0.19f, skin, 1);
            for (int i = 0; i < 3; i++) k.Ring(coilArm, new Vector3(0, -0.6f - i * 0.05f, 0), new Vector3(0.34f - i * 0.03f, 0.5f, 0.34f), chain, new Vector3(0, i * 25f, 70));
            rig.offArm = coilArm;

            // Keys and a lock swing at the belt.
            var keys = Hang(f, body, "BeltChain", new Vector3(0.36f, 0.06f, -0.2f), 14f, 1.4f, 0.6f);
            Chain(k, keys, new Vector3(0, -0.04f, 0), new Vector3(0, -0.07f, 0), 3, 0.08f, chain);
            k.Box(keys, new Vector3(0, -0.27f, 0), new Vector3(0.12f, 0.1f, 0.06f), Palette.Hex(0x8A6A2A));
            k.Ring(keys, new Vector3(0, -0.2f, 0), new Vector3(0.09f, 0.3f, 0.09f), Palette.Hex(0x8A6A2A), new Vector3(90, 0, 0));

            rig.hunch = 8f;
            rig.breathRate = 0.28f;
            rig.breathDepth = 0.045f;
            rig.lookAround = 6f;
            rig.ringScale = 1.1f;
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.6f, new Vector3(0, 1.15f, 0), 1.05f);
        }

        // ---------- Slag Slime: a crusted puddle of molten metal ----------

        private CharacterRig SlagSlime(Transform parent)
        {
            var f = Begin(parent, "SlagSlime");
            var k = f.Kit;
            var rig = f.Rig;
            var molten = Palette.Hex(0xD9480F);
            var crust = Palette.Hex(0x2C1C20);
            var crustEdge = Palette.Hex(0x5E3A34);

            k.Can(f.Root, new Vector3(0, 0.012f, -0.05f), new Vector3(1.55f, 0.012f, 1.4f), Palette.Hex(0xB8380A), emission: 0.45f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + 0.4f;
                k.Ball(f.Root, new Vector3(Mathf.Cos(a) * 0.75f, 0.02f, Mathf.Sin(a) * 0.65f), new Vector3(0.18f, 0.06f, 0.16f), crust);
            }

            var body = Part(f, f.Root, "Body", Vector3.zero);
            rig.body = body;
            k.Custom(body, DomeMesh, Vector3.zero, new Vector3(1.36f, 1.5f, 1.24f), Palette.Hex(0xEE6414), emission: 0.12f);
            // Hot veins run up from the skirt and between the plates; the crown is hottest.
            k.Ball(body, new Vector3(0, 0.655f, -0.02f), new Vector3(0.62f, 0.26f, 0.56f), Palette.Hex(0xFFA52E), emission: 0.45f);
            for (int i = 0; i < 9; i++)
            {
                float deg = 40f * i + 20f;
                Strip(k, body, Around(deg, 0.672f, 0.06f), Around(deg + 9f, 0.622f, 0.34f), Around(deg, 1f, 0f), 0.042f, 0.05f, Palette.Hex(0xFFA02E), 0.35f);
                Strip(k, body, Around(deg + 9f, 0.625f, 0.33f), Around(deg - 4f, 0.5f, 0.53f), Around(deg, 1f, 0.5f), 0.026f, 0.05f, Palette.Hex(0xFFA02E), 0.35f);
            }

            // A skirt of cooled slag where it drags on the floor.
            for (int i = 0; i < 13; i++)
            {
                float a = (i + 0.3f) * Mathf.PI * 2f / 13f;
                float w = 0.2f + 0.05f * (i % 3);
                k.Custom(body, Plate, new Vector3(Mathf.Sin(a) * 0.69f, 0.045f + 0.015f * (i % 2), -Mathf.Cos(a) * 0.63f), new Vector3(w, 0.13f, w), i % 3 == 0 ? crustEdge : crust, new Vector3(-Mathf.Cos(a) * 24f, a * Mathf.Rad2Deg, -Mathf.Sin(a) * 24f));
            }

            // Dark crust islands, each with molten gaps all round it.
            var plates = new[]
            {
                (lat: 58f, lon: -28f, s: 0.24f), (lat: 50f, lon: 38f, s: 0.2f), (lat: 66f, lon: 120f, s: 0.26f), (lat: 56f, lon: 230f, s: 0.24f),
                (lat: 30f, lon: 75f, s: 0.2f), (lat: 22f, lon: 160f, s: 0.24f), (lat: 32f, lon: 300f, s: 0.2f), (lat: 84f, lon: 30f, s: 0.22f),
                (lat: 14f, lon: 215f, s: 0.2f), (lat: 26f, lon: -55f, s: 0.17f), (lat: 12f, lon: 120f, s: 0.18f), (lat: 40f, lon: 180f, s: 0.16f),
            };
            foreach (var p in plates)
            {
                OnSphere(k, body, Plate, new Vector3(0, 0.0f, 0), new Vector3(0.68f, 0.75f, 0.62f), p.lat, p.lon,
                    new Vector3(p.s * 1.12f, 0.07f, p.s * 0.98f), crustEdge, p.lon, 0f, 0.0f);
                OnSphere(k, body, Plate, new Vector3(0, 0.0f, 0), new Vector3(0.68f, 0.75f, 0.62f), p.lat, p.lon,
                    new Vector3(p.s * 0.9f, 0.08f, p.s * 0.78f), crust, p.lon, 0f, 0.018f);
            }

            k.Ball(body, new Vector3(0, 0.3f, -0.56f), new Vector3(0.4f, 0.17f, 0.12f), Palette.Hex(0x2A0A06));
            k.Ball(body, new Vector3(0, 0.29f, -0.59f), new Vector3(0.26f, 0.06f, 0.07f), EmberHot, emission: 0.9f);
            for (int i = 0; i < 4; i++) k.Cone(body, new Vector3(-0.12f + i * 0.08f, i % 2 == 0 ? 0.35f : 0.25f, -0.605f), new Vector3(0.055f, 0.075f, 0.05f), crust, new Vector3(i % 2 == 0 ? 180f : 0f, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.155f * s, 0.545f, -0.475f), new Vector3(0.21f, 0.22f, 0.1f), Palette.Hex(0x3A0E08), new Vector3(-20, 0, 0));
            var stare = GlowEyes(f, body, new Vector3(0, 0.545f, -0.507f), 0.15f, new Vector3(0.14f, 0.15f, 0.08f), Palette.Hex(0xFFE9A8), 0.9f, new Vector3(-20, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Ball(stare, new Vector3(0.138f * s, -0.012f, -0.036f), new Vector3(0.05f, 0.07f, 0.025f), Palette.Hex(0x2A0A06), new Vector3(-20, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(body, new Vector3(0.15f * s, 0.652f, -0.495f), new Vector3(0.21f, 0.06f, 0.1f), crust, new Vector3(-20, 0, 20 * s));

            var bubble = Part(f, body, "Bubble", new Vector3(0.2f, 0.72f, 0.1f));
            k.Ball(bubble, Vector3.zero, Vector3.one * 0.18f, Palette.Hex(0xFFB040), emission: 0.5f);
            f.Life.Pulse(bubble, 0.35f, 0.7f);
            var drop = Part(f, body, "Drip", new Vector3(-0.5f, 0.3f, -0.3f));
            k.Ball(drop, Vector3.zero, new Vector3(0.09f, 0.12f, 0.09f), Palette.Hex(0xFF8A1E), emission: 1.6f);
            f.Life.Drip(drop, 0.28f, 0.55f);

            for (int side = -1; side <= 1; side += 2)
            {
                var pod = Part(f, body, side < 0 ? "RightPod" : "LeftPod", new Vector3(0.58f * side, 0.32f, -0.1f), new Vector3(0, 0, -50 * side));
                k.Pill(pod, new Vector3(0, -0.14f, 0), new Vector3(0.18f, 0.16f, 0.18f), molten, emission: 0.2f);
                k.Ball(pod, new Vector3(0, -0.3f, 0), new Vector3(0.24f, 0.2f, 0.24f), molten, emission: 0.2f);
                OnSphere(k, pod, Plate, new Vector3(0, -0.3f, 0), new Vector3(0.12f, 0.1f, 0.12f), 40f, 20f * side, new Vector3(0.14f, 0.05f, 0.12f), crust);
                if (side < 0)
                {
                    rig.weaponArm = pod;
                    rig.weaponTip = Anchor(f, pod, "Tip", new Vector3(0, -0.38f, 0));
                }
                else
                {
                    rig.offArm = pod;
                }
            }

            rig.weaponRest = new Vector3(0, 0, -50);
            rig.weaponRaised = new Vector3(-80, 0, -20);
            rig.weaponStruck = new Vector3(60, 0, -30);
            rig.castOrigin = Anchor(f, body, "Cast", new Vector3(0, 0.3f, -0.62f));
            Halo(f, f.Root, new Vector3(0, 0.45f, 0.35f), 2.1f, new Color(1f, 0.42f, 0.12f, 0.28f), 0.2f, 0.7f);
            rig.breathRate = 1.1f;
            rig.breathDepth = 0.05f;
            rig.bobAmplitude = 0.015f;
            rig.ringScale = 1.05f;
            return Finish(f, 0.8f, new Vector3(0, 0.6f, 0));
        }
    }
}
