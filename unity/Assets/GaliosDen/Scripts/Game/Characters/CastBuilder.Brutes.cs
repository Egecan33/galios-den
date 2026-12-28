using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The big ones: a cyclops dressed for dinner, a grump with his own weather, a mutant who only wants to say hello.</summary>
    public sealed partial class CastBuilder
    {
        private CharacterRig Brute(Transform parent, string variant)
        {
            switch (variant)
            {
                case "cyclops": return Cyclops(parent);
                case "grump": return Grump(parent);
                default: return Mutant(parent);
            }
        }

        /// <summary>A pear on legs, fat end down: the body all three start from.</summary>
        private static Mesh PearMesh => ShapeMeshes.Lathe("GD_BrutePear", new[]
        {
            new Vector2(0f, -0.02f), new Vector2(0.3f, 0f), new Vector2(0.45f, 0.1f), new Vector2(0.5f, 0.28f), new Vector2(0.48f, 0.46f),
            new Vector2(0.42f, 0.64f), new Vector2(0.36f, 0.8f), new Vector2(0.24f, 0.94f), new Vector2(0f, 1f),
        }, 20, false);

        /// <summary>A short thick leg on a broad foot with three toes.</summary>
        private static void Stumps(Figure f, float spread, float thick, Color skin, Color shade, Color nail, float width = 0.36f, float length = 0.46f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(spread * side, 0.6f, 0));
                f.Kit.Stroke(leg, new[]
                {
                    new Vector4(0, 0.1f, 0, thick * 1.2f), new Vector4(0, -0.1f, 0, thick * 1.12f), new Vector4(0, -0.26f, 0.015f, thick * 0.94f), new Vector4(0, -0.4f, 0.02f, thick * 0.98f), new Vector4(0, -0.56f, 0, thick * 0.84f),
                }, 1f, Vector3.forward, skin, steps: 2, sides: 12);
                f.Kit.Custom(leg, BandMesh, new Vector3(0, -0.4f, 0), new Vector3(thick * 0.9f, 0.05f, thick * 0.9f), shade);
                BareFoot(f.Kit, leg, -0.6f, side, width, length, skin, nail, 3);
                if (side < 0) f.Rig.leftLeg = leg;
                else f.Rig.rightLeg = leg;
            }
        }

        /// <summary>A heavy arm: shoulder, upper arm, a fatter forearm. Returns the wrist.</summary>
        private static Transform HeavyArm(Figure f, Transform body, int side, Vector3 shoulder, float length, float thick, Color skin, Color shade, Vector3 rest)
        {
            var arm = f.Part(body, "Arm", new Vector3(shoulder.x * side, shoulder.y, shoulder.z), side > 0 ? rest : Vector3.zero);
            // One muscle from the shoulder to the wrist: round at the top, narrow at the elbow, fattest below it.
            f.Kit.Stroke(arm, new[]
            {
                new Vector4(-0.05f * side, thick * 0.42f, 0, thick * 0.95f), new Vector4(0, 0, 0, thick * 1.42f), new Vector4(0.01f * side, -length * 0.3f, -0.01f, thick * 1.12f),
                new Vector4(0, -length * 0.48f, 0.02f, thick * 0.98f), new Vector4(0, -length * 0.7f, 0, thick * 1.3f), new Vector4(0, -length * 1.02f, 0, thick * 0.92f),
            }, 0.96f, Vector3.forward, skin, steps: 3, sides: 12);
            f.Kit.Stroke(arm, new[]
            {
                new Vector4(-thick * 0.36f, -length * 0.45f, thick * 0.3f, 0.02f), new Vector4(0, -length * 0.5f, thick * 0.5f, thick * 0.2f), new Vector4(thick * 0.36f, -length * 0.45f, thick * 0.3f, 0.02f),
            }, 0.6f, Vector3.forward, shade, steps: 2, sides: 5);
            if (side < 0) f.Rig.weaponArm = arm;
            else f.Rig.offArm = arm;
            return f.Kit.Pivot(arm, "Hand", new Vector3(0, -length, 0));
        }

        // ---------- Hungry cyclops: napkin on, fork ready ----------

        private CharacterRig Cyclops(Transform parent)
        {
            var skin = Palette.Hex(0x7CC46A);
            var shade = Palette.Hex(0x4F8F4C);
            var belly = Palette.Hex(0xC6E89A);
            var nail = Palette.Hex(0xF4EBCF);
            var red = Palette.Hex(0xE0483E);
            var wood = Palette.Hex(0xA9724A);
            var woodDark = Palette.Hex(0x74492E);
            var f = Begin(parent, "Brute");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Custom(body, PearMesh, new Vector3(0, -0.14f, 0), new Vector3(1.16f, 1.24f, 0.98f), skin);
            k.Ball(body, new Vector3(0, 0.27f, -0.17f), new Vector3(0.92f, 0.82f, 0.86f), belly);
            k.Custom(body, DotMesh, new Vector3(0, 0.14f, -0.585f), new Vector3(0.07f, 0.09f, 0.03f), shade);
            // A loincloth of fur, a rope, and a spare spoon.
            k.Custom(body, Cloth("GD_CyclopsKilt", new[] { new Vector2(0.52f, -0.24f), new Vector2(0.53f, -0.1f), new Vector2(0.5f, 0.04f) }, 24, 6, 0.05f, 0.09f), Vector3.zero, new Vector3(1.09f, 1f, 0.95f), Palette.Hex(0xB07A4C));
            k.Custom(body, BandMesh, new Vector3(0, 0.02f, 0), new Vector3(1.16f, 0.1f, 1.0f), woodDark);
            for (int i = 0; i < 5; i++) Lump(k, body, Around(-60f + i * 34f, 0.565f, 0.49f, -0.1f - (i % 2) * 0.05f), new Vector3(0.12f, 0.09f, 0.05f), Palette.Hex(0x7E5232), new Vector3(0, 60f - i * 34f, 0));
            var spoon = k.Pivot(body, "Spoon", new Vector3(-0.35f, 0.04f, -0.42f), new Vector3(6, 34, 14));
            Between(k, spoon, DigitMesh, new Vector3(0, 0.12f, -0.03f), new Vector3(0, -0.2f, -0.03f), 0.05f, wood);
            Lump(k, spoon, new Vector3(0, 0.21f, -0.03f), new Vector3(0.16f, 0.22f, 0.07f), wood);

            // The napkin: checks, tied behind, already dribbled on.
            var bib = k.Pivot(body, "Bib", new Vector3(0, 0.8f, -0.41f), new Vector3(17, 0, 0));
            const int Checks = 5;
            for (int row = 0; row < 4; row++)
            {
                int across = row == 3 ? 3 : Checks;
                for (int c = 0; c < across; c++)
                {
                    float x = (c - (across - 1) * 0.5f) * 0.115f;
                    k.Box(bib, new Vector3(x, -0.02f - row * 0.115f, -0.03f - row * 0.03f + Mathf.Abs(x) * 0.22f), new Vector3(0.117f, 0.117f, 0.03f), (row + c + (row == 3 ? 1 : 0)) % 2 == 0 ? red : Linen, new Vector3(14, x * -60f, 0));
                }
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.84f, -0.02f), new Vector3(0.74f, 0.08f, 0.68f), Linen, new Vector3(10, 0, 0));
            for (int s = -1; s <= 1; s += 2) Between(k, body, LockMesh, new Vector3(0.03f * s, 0.87f, 0.33f), new Vector3(0.21f * s, 0.98f, 0.4f), 0.14f, s < 0 ? red : Linen);

            var head = f.Part(body, "Head", new Vector3(0, 1.12f, -0.05f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.03f, 0), new Vector3(0.68f, 0.62f, 0.62f), skin);
            k.Ball(head, new Vector3(0, -0.15f, -0.05f), new Vector3(0.62f, 0.36f, 0.56f), skin);
            // A mouth that waters: two tusks up, a tongue at the corner.
            k.Custom(head, MouthMesh, new Vector3(0, -0.12f, -0.318f), new Vector3(0.38f, 0.24f, 0.05f), Gum, new Vector3(-8, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                Between(k, head, ClawMesh, new Vector3(0.115f * s, -0.2f, -0.335f), new Vector3(0.12f * s, -0.08f, -0.35f), 0.075f, Tooth);
                k.Box(head, new Vector3(0.05f * s, -0.13f, -0.345f), new Vector3(0.062f, 0.05f, 0.03f), Tooth);
                k.Custom(head, LockMesh, new Vector3(0.3f * s, 0.02f, 0.02f), new Vector3(0.18f, 0.3f, 0.07f), skin, new Vector3(0, 14f * s, 112f * s));
                k.Custom(head, LockMesh, new Vector3(0.31f * s, 0.02f, -0.005f), new Vector3(0.11f, 0.2f, 0.06f), Palette.Hex(0xE79AA0), new Vector3(0, 14f * s, 112f * s));
                Lump(k, head, new Vector3(0.235f * s, -0.07f, -0.24f), new Vector3(0.14f, 0.1f, 0.07f), Palette.Hex(0xF2A27E), new Vector3(0, -36f * s, 0));
            }

            Between(k, head, LimbMesh, new Vector3(0.08f, -0.17f, -0.33f), new Vector3(0.17f, -0.27f, -0.375f), 0.12f, Palette.Hex(0xE8607A), 0f, 0.6f);
            k.Custom(head, ClawMesh, new Vector3(0.185f, -0.33f, -0.38f), new Vector3(0.05f, 0.075f, 0.05f), Palette.Hex(0x9FE3FF), new Vector3(180, 0, 0), 0.25f);
            // One eye, for looking at dinner.
            var eyes = f.Part(head, "Eyes", new Vector3(0, 0.09f, -0.245f));
            rig.eyes.Add(eyes);
            k.Ball(eyes, Vector3.zero, new Vector3(0.35f, 0.36f, 0.28f), EyeWhite);
            k.Ball(eyes, new Vector3(0, -0.02f, -0.1f), new Vector3(0.21f, 0.22f, 0.1f), Palette.Hex(0xE8A321));
            Lump(k, eyes, new Vector3(0, -0.02f, -0.137f), new Vector3(0.12f, 0.14f, 0.05f), Ink);
            k.Custom(eyes, DotMesh, new Vector3(0.05f, 0.05f, -0.15f), Vector3.one * 0.062f, Color.white, default, 1.6f);
            k.Custom(head, DomeMesh, new Vector3(0, 0.09f, -0.24f), new Vector3(0.4f, 0.43f, 0.34f), shade, new Vector3(30, 0, 0));
            k.Block(head, new Vector3(0, 0.285f, -0.2f), new Vector3(0.34f, 0.08f, 0.14f), Palette.Hex(0x3A5A34), new Vector3(-30, 0, 5), 0f, 0.022f);
            k.Custom(head, Sweep("GD_CyclopsHorn", Bow(Vector3.zero, new Vector3(0, 0.2f, 0.02f), new Vector3(0, 0.33f, -0.11f), 6), 0.17f, 0f, 9), new Vector3(0, 0.29f, 0.03f), Vector3.one, nail);
            k.Custom(head, BandMesh, new Vector3(0, 0.33f, 0.03f), new Vector3(0.2f, 0.07f, 0.2f), shade);

            // A club with two nails through it.
            var hand = HeavyArm(f, body, -1, new Vector3(0.58f, 0.76f, 0), 0.62f, 0.25f, skin, shade, default);
            Fist(k, hand, -1, 0.29f, skin, shade);
            k.Custom(hand, ShapeMeshes.Lathe("GD_CyclopsClub", new[]
            {
                new Vector2(0f, -0.2f), new Vector2(0.09f, -0.18f), new Vector2(0.1f, -0.13f), new Vector2(0.065f, -0.06f), new Vector2(0.075f, 0.25f),
                new Vector2(0.13f, 0.5f), new Vector2(0.185f, 0.78f), new Vector2(0.17f, 0.96f), new Vector2(0.1f, 1.04f), new Vector2(0f, 1.05f),
            }, 12, false), Vector3.zero, Vector3.one, wood, new Vector3(-90, 0, 0));
            for (int i = 0; i < 2; i++) k.Custom(hand, BandMesh, new Vector3(0, 0, -0.46f - i * 0.4f), new Vector3(0.28f + i * 0.1f, 0.06f, 0.28f + i * 0.1f), Palette.Hex(0x6B7488), new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                var out1 = Quaternion.Euler(0, 0, i * 110f + 20f) * Vector3.up;
                var at = new Vector3(0, 0, -0.62f - i * 0.1f);
                Between(k, hand, ClawMesh, at + out1 * 0.13f, at + out1 * 0.3f, 0.07f, Palette.Hex(0xC9D2E2));
            }

            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0, -1.05f));
            Armed(rig, -22f);

            // The fork, with a taster.
            hand = HeavyArm(f, body, 1, new Vector3(0.58f, 0.76f, 0), 0.6f, 0.25f, skin, shade, new Vector3(58, 0, 20));
            var fork = k.Pivot(hand, "Fork", Vector3.zero, new Vector3(-58, 0, -16));
            Fist(k, fork, 1, 0.27f, skin, shade);
            var tin = Palette.Hex(0xDDE4F0);
            Between(k, fork, DigitMesh, new Vector3(0, 0.4f, 0), new Vector3(0, -0.24f, 0), 0.07f, tin);
            k.Block(fork, new Vector3(0, 0.43f, 0), new Vector3(0.24f, 0.09f, 0.05f), tin, default, 0.05f, 0.018f);
            for (int i = -1; i <= 1; i++) Between(k, fork, DigitMesh, new Vector3(0.092f * i, 0.43f, 0), new Vector3(0.092f * i, 0.72f, 0), 0.05f, tin, 0.05f);
            Between(k, fork, LimbMesh, new Vector3(-0.17f, 0.6f, 0), new Vector3(0.19f, 0.66f, 0), 0.17f, Palette.Hex(0xC9543C));
            for (int i = 0; i < 3; i++) k.Box(fork, new Vector3(-0.08f + i * 0.09f, 0.625f + i * 0.013f, -0.078f), new Vector3(0.024f, 0.1f, 0.02f), Palette.Hex(0x7A2A24), new Vector3(0, 0, -28));

            Stumps(f, 0.27f, 0.32f, skin, shade, nail);
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.4f;
            rig.lookAround = 6f;
            return Finish(f, 0.85f, new Vector3(0, 1.35f, 0));
        }

        // ---------- Grump: it only ever rains on him ----------

        private CharacterRig Grump(Transform parent)
        {
            var fur = Palette.Hex(0x9A74E0);
            var furDark = Palette.Hex(0x5F3FA8);
            var furLight = Palette.Hex(0xC3A8F5);
            var belly = Palette.Hex(0xE4D3F7);
            var nose = Palette.Hex(0xF08AA0);
            var nail = Palette.Hex(0xF4EBCF);
            var f = Begin(parent, "Brute");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Custom(body, ShapeMeshes.Lathe("GD_GrumpBody", new[]
            {
                new Vector2(0f, -0.1f), new Vector2(0.36f, -0.08f), new Vector2(0.49f, 0.04f), new Vector2(0.53f, 0.3f), new Vector2(0.52f, 0.6f), new Vector2(0.44f, 0.8f), new Vector2(0.26f, 0.92f), new Vector2(0f, 0.95f),
            }, 20, false), Vector3.zero, new Vector3(1.1f, 1f, 0.86f), fur);
            k.Ball(body, new Vector3(0, 0.33f, -0.17f), new Vector3(0.82f, 0.78f, 0.7f), belly);
            // Shaggy in rows, longest at the bottom.
            for (int row = 0; row < 3; row++)
            {
                int count = 11;
                for (int i = 0; i < count; i++)
                {
                    float a = 34f + (i + (row % 2) * 0.5f) * (292f / count);
                    float y = 0.08f + row * 0.29f;
                    var root = Around(a, 0.55f, 0.42f, y + 0.07f);
                    Between(k, body, LockMesh, root, Around(a + 4f, 0.63f, 0.5f, y - 0.19f), 0.25f, (i + row) % 3 == 0 ? furDark : (i + row) % 3 == 1 ? fur : furLight, 0f, 0.6f);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                // The belly has its own fringe, and a tuft at the throat.
                Between(k, body, LockMesh, new Vector3((i - 2) * 0.13f, 0.07f, -0.4f), new Vector3((i - 2) * 0.16f, -0.16f, -0.43f), 0.2f, i % 2 == 0 ? furLight : fur, 0f, 0.6f);
                Between(k, body, LockMesh, new Vector3((i - 2) * 0.12f, 0.74f, -0.34f), new Vector3((i - 2) * 0.15f, 0.52f + Mathf.Abs(i - 2) * 0.05f, -0.5f), 0.2f, i % 2 == 0 ? furLight : fur, 0f, 0.6f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.98f, -0.1f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.01f, 0), new Vector3(0.86f, 0.64f, 0.68f), fur);
            // An underlip like a shelf, with two teeth parked on it.
            Lump(k, head, new Vector3(0, -0.19f, -0.12f), new Vector3(0.66f, 0.27f, 0.56f), furLight);
            k.Arc(head, new Vector3(0, -0.2f, -0.392f), new Vector2(0.23f, 0.11f), 25f, 155f, 8, new Vector2(0.034f, 0.036f), Gum);
            for (int s = -1; s <= 1; s += 2)
            {
                Between(k, head, ClawMesh, new Vector3(0.17f * s, -0.15f, -0.385f), new Vector3(0.185f * s, 0.01f, -0.41f), 0.105f, Tooth);
                Between(k, head, LockMesh, new Vector3(0.36f * s, 0.12f, 0.02f), new Vector3(0.6f * s, -0.12f, 0.04f), 0.23f, furDark, 0f, 0.5f);
                Lump(k, head, new Vector3(0.12f * s, 0.0f, -0.3f), new Vector3(0.21f, 0.1f, 0.08f), furDark);
            }

            Lump(k, head, new Vector3(0, -0.035f, -0.36f), new Vector3(0.21f, 0.16f, 0.15f), nose);
            Eyes(f, head, new Vector3(0, 0.08f, -0.29f), 0.125f, 0.19f, 0.19f, Palette.Hex(0xE8A321), new Vector2(0, -0.1f));
            for (int s = -1; s <= 1; s += 2) Lid(k, head, new Vector3(0.125f * s, 0.08f, -0.285f), 0.19f, furDark, 8f, 14f);
            // One eyebrow, enough for two.
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3) * 0.075f;
                Between(k, head, LockMesh, new Vector3(x, 0.155f + Mathf.Abs(x) * 0.42f, -0.325f), new Vector3(x * 1.5f, 0.15f + Mathf.Abs(x) * 0.95f, -0.42f), 0.13f, i % 2 == 0 ? Palette.Hex(0x35235F) : furDark);
            }

            for (int i = 0; i < 6; i++)
            {
                float a = 30f + i * 60f;
                Between(k, head, LockMesh, Around(a, 0.17f, 0.14f, 0.26f), Around(a, 0.35f, 0.29f, 0.36f + (i % 2) * 0.05f), 0.19f, i % 2 == 0 ? furLight : fur);
            }

            // His cloud. It follows him about.
            var cloud = f.Part(body, "Cloud", new Vector3(0.03f, 1.62f, -0.05f));
            var grey = Palette.Hex(0xB9BFD6);
            var greyDark = Palette.Hex(0x7F86A6);
            Lump(k, cloud, new Vector3(0, 0.02f, 0), new Vector3(0.44f, 0.32f, 0.34f), grey);
            Lump(k, cloud, new Vector3(-0.24f, -0.02f, 0), new Vector3(0.32f, 0.24f, 0.28f), grey);
            Lump(k, cloud, new Vector3(0.24f, -0.03f, 0), new Vector3(0.34f, 0.23f, 0.28f), grey);
            Lump(k, cloud, new Vector3(0.11f, 0.1f, 0.02f), new Vector3(0.27f, 0.22f, 0.25f), Palette.Hex(0xDCE0EE));
            Lump(k, cloud, new Vector3(-0.11f, 0.12f, 0.02f), new Vector3(0.23f, 0.2f, 0.22f), Palette.Hex(0xDCE0EE));
            k.Custom(cloud, LumpMesh, new Vector3(0, -0.09f, 0), new Vector3(0.68f, 0.13f, 0.3f), greyDark);
            for (int s = -1; s <= 1; s += 2) k.Custom(cloud, DotMesh, new Vector3(0.07f * s, 0.0f, -0.165f), new Vector3(0.036f, 0.055f, 0.02f), Ink);
            k.Arc(cloud, new Vector3(0, -0.075f, -0.165f), new Vector2(0.045f, 0.03f), 25f, 155f, 4, new Vector2(0.016f, 0.02f), Ink);
            f.Life.Hover(cloud, new Vector3(0.05f, 0.04f, 0), 0.35f);
            for (int i = 0; i < 2; i++)
            {
                var drop = f.Part(body, "Drop", new Vector3(-0.15f + i * 0.34f, 1.44f, -0.09f));
                for (int d = 0; d < 2; d++) k.Custom(drop, ClawMesh, new Vector3(d * 0.12f - 0.04f, d * 0.09f, d * 0.09f), new Vector3(0.062f, 0.11f, 0.062f), Palette.Hex(0x8FD6FF), new Vector3(180, 0, 0), 0.3f);
                f.Life.Drip(drop, 0.3f, 0.9f, i * 0.5f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var hand = HeavyArm(f, body, side, new Vector3(0.6f, 0.7f, 0), 0.62f, 0.27f, fur, furDark, new Vector3(16, 0, 16));
                var arm = side < 0 ? rig.weaponArm : rig.offArm;
                for (int i = 0; i < 5; i++) Between(k, arm, LockMesh, Around(i * 72f, 0.13f, 0.13f, -0.32f), Around(i * 72f + 8f, 0.21f, 0.21f, -0.56f), 0.17f, i % 2 == 0 ? furLight : furDark, 0f, 0.6f);
                Fist(k, hand, side, 0.34f, furLight, fur);
                if (side < 0) rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, -0.18f, -0.05f));
            }

            rig.weaponRest = new Vector3(18, 0, -18);
            rig.weaponRaised = new Vector3(-165, 0, -30);
            Stumps(f, 0.28f, 0.34f, fur, furDark, nail, 0.4f, 0.48f);
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.2f;
            return Finish(f, 0.85f, new Vector3(0, 1.35f, 0));
        }

        // ---------- Mutant: three eyes, three arms, one of them friendly ----------

        private CharacterRig Mutant(Transform parent)
        {
            var skin = Palette.Hex(0xC6DB62);
            var shade = Palette.Hex(0x8FA63C);
            var spot = Palette.Hex(0xE58ACB);
            var ooze = Palette.Hex(0x7CF09A);
            var nail = Palette.Hex(0xF4EBCF);
            var trousers = Palette.Hex(0x7A5BB8);
            var trousersDark = Palette.Hex(0x4E3880);
            var f = Begin(parent, "Brute");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            k.Custom(body, PearMesh, new Vector3(0, -0.12f, 0), new Vector3(1.08f, 1.2f, 0.92f), skin);
            // Nothing about him is even: a hump, a second belly, a rash that glows.
            k.Ball(body, new Vector3(0.3f, 0.78f, 0.12f), new Vector3(0.58f, 0.52f, 0.52f), skin);
            k.Ball(body, new Vector3(-0.1f, 0.25f, -0.2f), new Vector3(0.78f, 0.68f, 0.7f), Palette.Hex(0xE4EE9C));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 42f - 20f;
                var root = new Vector3(0.3f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.25f, 0.8f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.21f, 0.16f);
                Between(k, body, ClawMesh, root, root + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.2f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.2f, 0.05f), 0.13f, nail);
            }

            var pox = new[] { new Vector3(0.28f, 0.5f, -0.36f), new Vector3(0.42f, 0.36f, -0.31f), new Vector3(0.34f, 0.28f, -0.385f), new Vector3(-0.42f, 0.5f, -0.24f), new Vector3(-0.36f, 0.62f, -0.255f) };
            for (int i = 0; i < pox.Length; i++) Lump(k, body, pox[i], Vector3.one * (0.105f + i % 3 * 0.025f), i % 2 == 0 ? ooze : spot, default, i % 2 == 0 ? 0.4f : 0f);
            Stitches(k, body, new Vector3(-0.28f, 0.365f, -0.5f), new Vector3(-0.12f, 0.385f, -0.545f), new Vector3(-0.2f, 0.3f, -1f), 3, Palette.Hex(0x5B6B22), 0.09f);
            Stitches(k, body, new Vector3(-0.12f, 0.385f, -0.545f), new Vector3(0.04f, 0.41f, -0.505f), new Vector3(0.2f, 0.3f, -1f), 3, Palette.Hex(0x5B6B22), 0.09f);
            // Shorts that fitted before the accident.
            k.Custom(body, Cloth("GD_MutantShorts", new[] { new Vector2(0.49f, -0.2f), new Vector2(0.51f, -0.06f), new Vector2(0.5f, 0.06f) }, 24, 4, 0.03f, 0.05f), Vector3.zero, new Vector3(1.08f, 1f, 0.95f), trousers);
            k.Custom(body, BandMesh, new Vector3(0, 0.055f, 0), new Vector3(1.1f, 0.07f, 0.97f), trousersDark);
            Patch(k, body, new Vector3(0.28f, -0.06f, -0.435f), 0.17f, Palette.Hex(0xF0B93A), Linen, new Vector3(-6, -28, 10));

            var head = f.Part(body, "Head", new Vector3(-0.05f, 1.08f, -0.08f), new Vector3(0, 0, 7));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0, 0), new Vector3(0.66f, 0.56f, 0.6f), skin);
            k.Ball(head, new Vector3(0.05f, -0.13f, -0.05f), new Vector3(0.6f, 0.34f, 0.54f), skin);
            k.Custom(head, MouthMesh, new Vector3(0.02f, -0.095f, -0.312f), new Vector3(0.4f, 0.27f, 0.05f), Gum, new Vector3(-8, 0, -6));
            Lump(k, head, new Vector3(0.06f, -0.18f, -0.318f), new Vector3(0.18f, 0.08f, 0.07f), spot);
            var teeth = new[] { -0.13f, -0.045f, 0.06f, 0.15f };
            for (int i = 0; i < 4; i++) k.Box(head, new Vector3(teeth[i] + 0.02f, -0.115f - (i % 2) * 0.012f - teeth[i] * 0.1f, -0.338f), new Vector3(0.06f, i % 2 == 0 ? 0.075f : 0.05f, 0.03f), Tooth, new Vector3(0, 0, i * 7 - 12));
            // Two eyes in front, not the same size, and the third on a stalk to keep watch.
            var eyes = f.Part(head, "Eyes", new Vector3(0, 0.07f, -0.235f));
            rig.eyes.Add(eyes);
            EyeBall(k, eyes, new Vector3(-0.14f, -0.01f, 0), 0.17f, Palette.Hex(0x7A5BB8), new Vector2(0.1f, 0.02f));
            EyeBall(k, eyes, new Vector3(0.12f, 0.03f, -0.01f), 0.25f, Palette.Hex(0xE0483E), new Vector2(-0.04f, 0));
            Lid(k, head, new Vector3(-0.14f, 0.06f, -0.232f), 0.17f, shade, 22f, -8f);
            Lid(k, head, new Vector3(0.12f, 0.1f, -0.242f), 0.25f, shade, 36f, 4f);
            var stalk = f.Hang(head, "Stalk", new Vector3(-0.05f, 0.24f, 0f), 8f, 1f, 0.8f, new Vector3(0, 0, 6));
            k.Custom(stalk, Sweep("GD_MutantStalk", new[] { Vector3.zero, new Vector3(-0.02f, 0.1f, 0), new Vector3(0.03f, 0.2f, -0.01f), new Vector3(0.0f, 0.3f, -0.03f) }, 0.12f, 0.075f, 9), Vector3.zero, Vector3.one, shade);
            EyeBall(k, stalk, new Vector3(0, 0.37f, -0.05f), 0.2f, Palette.Hex(0x3FA7C4), new Vector2(-0.12f, -0.06f));
            k.Custom(stalk, DomeMesh, new Vector3(0, 0.375f, -0.045f), new Vector3(0.23f, 0.24f, 0.21f), skin, new Vector3(28, 0, -8));
            for (int i = 0; i < 3; i++) Between(k, head, LockMesh, new Vector3(0.13f + i * 0.05f, 0.23f - i * 0.03f, 0.02f), new Vector3(0.18f + i * 0.1f, 0.4f - i * 0.05f, 0.05f), 0.09f, trousersDark);

            // The strong one: a fist grown over with rock.
            var hand = HeavyArm(f, body, -1, new Vector3(0.55f, 0.72f, 0), 0.62f, 0.28f, skin, shade, default);
            Fist(k, hand, -1, 0.38f, skin, shade);
            for (int i = 0; i < 3; i++) Between(k, hand, ClawMesh, new Vector3((i - 1) * 0.13f, -0.05f, -0.2f), new Vector3((i - 1) * 0.16f, -0.12f, -0.36f), 0.12f, nail);
            Bandage(k, rig.weaponArm, -0.34f, -0.46f, 0.34f, 3, Linen, LinenShade, -1);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, -0.1f, -0.34f));
            rig.weaponRest = new Vector3(26, 0, -18);
            rig.weaponRaised = new Vector3(-165, 0, -32);

            // The weak one, a size too small.
            hand = Sleeve(f, body, 1, new Vector3(0.6f, 0.66f, -0.06f), 0.44f, 0.17f, LimbMesh, skin, shade, new Vector3(34, 0, 22));
            Hand(k, hand, 1, 0.17f, skin, nail, 0.05f, 24f);

            // And the third, out of the hump: "Hi!"
            var third = f.Part(body, "Wave", new Vector3(0.44f, 0.92f, 0.02f), new Vector3(170, 0, 22));
            Between(k, third, LimbMesh, new Vector3(0, 0.1f, 0), new Vector3(0, -0.36f, 0), 0.16f, skin);
            Hand(k, k.Pivot(third, "Hand", new Vector3(0, -0.36f, 0), new Vector3(0, 180, 0)), -1, 0.2f, skin, nail, 0f, 0f, 3);
            f.Life.Swing(third, new Vector3(0, 0, 17), 1.1f);

            Stumps(f, 0.26f, 0.3f, skin, shade, nail);
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.6f;
            rig.lookAround = 6f;
            return Finish(f, 0.82f, new Vector3(0, 1.35f, 0));
        }
    }
}
