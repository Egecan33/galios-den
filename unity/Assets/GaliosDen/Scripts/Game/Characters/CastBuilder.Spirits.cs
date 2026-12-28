using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>What floats: a wisp under its own candle snuffer, a ghost in a bedsheet and slippers, two demons with a rhythm section.</summary>
    public sealed partial class CastBuilder
    {
        private CharacterRig Spirit(Transform parent, string variant)
        {
            switch (variant)
            {
                case "demon": return DancingDemons(parent);
                case "phantom": return Phantom(parent);
                default: return Wisp(parent);
            }
        }

        // ---------- Wisp: a flame with its tongue out, wearing the snuffer meant to stop it ----------

        private CharacterRig Wisp(Transform parent)
        {
            var core = Palette.Hex(0xC9FBFF);
            var flame = Palette.Hex(0x7FE9F5);
            var deep = Palette.Hex(0x3BA7C4);
            var brass = Palette.Hex(0xE0A53C);
            var brassDark = Palette.Hex(0x9C6A22);
            var f = Begin(parent, "Spirit");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;

            var body = f.Part(f.Root, "Body", new Vector3(0, 1.1f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0, 0.02f), new Vector3(0.74f, 0.7f, 0.66f), flame, default, 0.28f);
            Lump(k, body, new Vector3(0, -0.02f, -0.1f), new Vector3(0.58f, 0.54f, 0.52f), core, default, 0.42f);
            // The flame licks up round the face and trails off in a curl below.
            for (int i = 0; i < 9; i++)
            {
                float a = 60f + i * 30f;
                var root = Around(a, 0.29f, 0.26f, 0.03f + (i % 2) * 0.05f);
                var lick = Around(a + 9f, 0.41f, 0.37f, 0.42f + (i % 3) * 0.09f);
                var along = lick - root;
                k.Fade(body, LockMesh, root, new Vector3(0.27f, along.magnitude, 0.2f), flame, deep, Quaternion.FromToRotation(Vector3.down, along).eulerAngles, 0.25f, 0.12f);
            }

            k.Fade(body, Sweep("GD_WispTrail", new[]
            {
                new Vector3(0, 0, 0), new Vector3(0.02f, -0.15f, 0), new Vector3(-0.03f, -0.29f, 0.01f), new Vector3(-0.1f, -0.41f, 0.02f), new Vector3(-0.1f, -0.52f, 0.02f),
                new Vector3(-0.03f, -0.61f, 0.01f), new Vector3(0.07f, -0.62f, 0), new Vector3(0.13f, -0.56f, 0),
            }, 0.46f, 0f, 10), new Vector3(0, -0.2f, 0.02f), Vector3.one, deep, flame, default, 0.15f, 0.3f);

            // A cheeky face: round eyes, one brow up, tongue out.
            var eyes = f.Part(body, "Eyes", new Vector3(0, 0.07f, -0.335f));
            rig.eyes.Add(eyes);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, eyes, new Vector3(0.125f * s, 0, 0), new Vector3(0.13f, 0.19f, 0.07f), Palette.Hex(0x12314A));
                k.Custom(eyes, DotMesh, new Vector3(0.125f * s + 0.025f, 0.045f, -0.034f), Vector3.one * 0.05f, Color.white, default, 1.2f);
                Lump(k, body, new Vector3(0.22f * s, -0.055f, -0.29f), new Vector3(0.12f, 0.075f, 0.05f), Palette.Hex(0xFF9EC0), new Vector3(0, -30f * s, 0));
                k.Box(body, new Vector3(0.13f * s, s < 0 ? 0.2f : 0.235f, -0.315f), new Vector3(0.13f, 0.036f, 0.036f), Palette.Hex(0x1D5E7A), new Vector3(0, 0, s < 0 ? 12f : 22f));
            }

            k.Custom(body, MouthMesh, new Vector3(0, -0.055f, -0.345f), new Vector3(0.21f, 0.24f, 0.036f), Palette.Hex(0x12314A));
            k.Custom(body, LimbMesh, new Vector3(0.025f, -0.1f, -0.36f), new Vector3(0.105f, 0.15f, 0.05f), Palette.Hex(0xFF6F91), new Vector3(16, 0, 6));

            // The snuffer: a brass bell on a long handle, worn at an angle.
            var hat = f.Part(body, "Snuffer", new Vector3(0.05f, 0.31f, -0.02f), new Vector3(-6, 0, -14));
            f.Life.Swing(hat, new Vector3(3, 0, 6), 0.45f);
            k.Custom(hat, ShapeMeshes.Lathe("GD_WispSnuffer", new[]
            {
                new Vector2(0.25f, 0f), new Vector2(0.275f, 0.025f), new Vector2(0.24f, 0.05f), new Vector2(0.2f, 0.14f), new Vector2(0.13f, 0.29f),
                new Vector2(0.05f, 0.37f), new Vector2(0f, 0.385f),
            }, 16, false), Vector3.zero, Vector3.one, brass, default, 0.08f);
            k.Custom(hat, BandMesh, new Vector3(0, 0.085f, 0), new Vector3(0.475f, 0.036f, 0.475f), brassDark);
            Lump(k, hat, new Vector3(0, 0.4f, 0), new Vector3(0.1f, 0.1f, 0.1f), brassDark);
            k.Custom(hat, Sweep("GD_WispHandle", new[]
            {
                new Vector3(0, 0, 0), new Vector3(0.16f, 0.05f, 0), new Vector3(0.32f, 0.03f, 0), new Vector3(0.44f, -0.05f, 0), new Vector3(0.52f, -0.03f, 0),
                new Vector3(0.52f, 0.05f, 0), new Vector3(0.45f, 0.06f, 0),
            }, 0.045f, 0.036f, 6), new Vector3(0.12f, 0.24f, 0), Vector3.one, brassDark);

            // Two small hands of flame. One of them is about to pinch somebody.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.36f * side, -0.05f, -0.04f), side > 0 ? new Vector3(30, 0, 46) : Vector3.zero);
                Between(k, arm, DigitMesh, new Vector3(0, 0.05f, 0), new Vector3(0, -0.17f, 0), 0.11f, flame, 0.25f);
                Lump(k, arm, new Vector3(0, -0.22f, 0), new Vector3(0.16f, 0.16f, 0.13f), core, default, 0.35f);
                for (int i = -1; i <= 1; i++) Between(k, arm, DigitMesh, new Vector3(0.045f * i, -0.27f, 0), new Vector3(0.075f * i, -0.35f, -0.03f), 0.058f, core, 0.35f);
                if (side < 0) rig.weaponArm = arm;
                else rig.offArm = arm;
            }

            rig.weaponRest = new Vector3(40, 0, -52);
            rig.weaponRaised = new Vector3(-165, 0, -44);
            rig.weaponStruck = new Vector3(88, 0, 10);
            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.36f, -0.03f));

            // Three sparks that run rings round it.
            var orbit = f.Part(body, "Orbit", new Vector3(0, -0.02f, 0), new Vector3(9, 0, 7));
            for (int i = 0; i < 3; i++)
            {
                var at = Around(i * 120f, 0.62f, 0.62f, 0.08f * i - 0.08f);
                k.Custom(orbit, DotMesh, at, Vector3.one * 0.115f, core, default, 0.9f);
                k.Custom(orbit, ClawMesh, at + new Vector3(0, 0.02f, 0), new Vector3(0.1f, 0.14f, 0.1f), flame, new Vector3(180, 0, 0), 0.5f);
            }

            f.Life.Spin(orbit, new Vector3(0, 95, 0));
            Halo(f, body, new Vector3(0, 0.02f, 0.3f), 2.1f, new Color(0.35f, 0.9f, 1f, 0.42f), 0.22f, 0.8f);
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.45f, new Vector3(0, 1.1f, 0));
        }

        // ---------- Phantom: somebody's best bedsheet, fresh from the line ----------

        private CharacterRig Phantom(Transform parent)
        {
            var sheet = Palette.Hex(0xF3EFFF);
            var fold = Palette.Hex(0xBDB2E3);
            var hollow = Palette.Hex(0x241B3D);
            var slipper = Palette.Hex(0xF58FB4);
            var wood = Palette.Hex(0xD9A566);
            var f = Begin(parent, "Spirit");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;

            var body = f.Part(f.Root, "Body", new Vector3(0, 1.1f, 0));
            rig.body = body;
            var drape = new[]
            {
                new Vector2(0.58f, -0.74f), new Vector2(0.52f, -0.5f), new Vector2(0.455f, -0.16f), new Vector2(0.42f, 0.14f), new Vector2(0.385f, 0.34f),
                new Vector2(0.3f, 0.52f), new Vector2(0.16f, 0.62f), new Vector2(0f, 0.655f),
            };
            k.Custom(body, Cloth("GD_PhantomSheet", drape, 42, 7, 0.17f, 0.05f), Vector3.zero, new Vector3(1f, 1f, 0.86f), sheet, default, 0.12f);
            k.Custom(body, Cloth("GD_PhantomInside", drape, 28, 7, 0.17f, 0.05f, -180f, 180f, true), Vector3.zero, new Vector3(0.985f, 1f, 0.846f), hollow);

            // Holes cut for the eyes, sewn round the edge, and something bright looking out.
            var eyes = f.Part(body, "Eyes", new Vector3(0, 0.27f, -0.33f), new Vector3(8, 0, 0));
            rig.eyes.Add(eyes);
            for (int s = -1; s <= 1; s += 2)
            {
                var hole = new Vector3(0.14f * s, 0.27f, -0.315f);
                Lump(k, body, hole, new Vector3(0.18f, 0.25f, 0.09f), hollow, new Vector3(8, -18f * s, 7f * s));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f + 15f;
                    var off = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.1f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.135f, 0);
                    k.Box(body, hole + off + new Vector3(0, 0, -0.018f - Mathf.Abs(off.y) * 0.06f), new Vector3(0.014f, 0.052f, 0.02f), fold, new Vector3(8, -18f * s, -a));
                }

                k.Custom(eyes, DotMesh, new Vector3(0.135f * s, -0.015f, -0.034f), new Vector3(0.088f, 0.1f, 0.05f), Palette.Hex(0xFFD84A), default, 1.1f);
                k.Custom(eyes, DotMesh, new Vector3(0.128f * s, -0.02f, -0.056f), new Vector3(0.036f, 0.05f, 0.02f), Ink);
                Lump(k, body, new Vector3(0.24f * s, 0.12f, -0.315f), new Vector3(0.13f, 0.075f, 0.05f), Palette.Hex(0xF7A8C4), new Vector3(0, -34f * s, 0));
            }

            Lump(k, body, new Vector3(0.01f, 0.05f, -0.365f), new Vector3(0.15f, 0.19f, 0.07f), hollow);
            Patch(k, body, new Vector3(-0.2f, -0.32f, -0.425f), 0.16f, Palette.Hex(0x8FB8F0), Palette.Hex(0x5B7FC0), new Vector3(-8, 24, 12));
            // Two pegs and the end of the line are still attached.
            k.Custom(body, Sweep("GD_PhantomLine", new[]
            {
                new Vector3(-0.56f, 0.5f, 0.08f), new Vector3(-0.36f, 0.62f, 0.05f), new Vector3(-0.14f, 0.655f, 0.02f), new Vector3(0.14f, 0.655f, 0.02f),
                new Vector3(0.36f, 0.6f, 0.05f), new Vector3(0.52f, 0.44f, 0.08f), new Vector3(0.6f, 0.24f, 0.08f),
            }, 0.036f, 0.03f, 6), Vector3.zero, Vector3.one, Palette.Hex(0xE8C98A));
            for (int s = -1; s <= 1; s += 2)
            {
                var peg = k.Pivot(body, "Peg", new Vector3(0.18f * s, 0.63f, -0.02f), new Vector3(-8, 0, -16f * s));
                for (int h = -1; h <= 1; h += 2) k.Box(peg, new Vector3(0.024f * h, 0.02f, 0), new Vector3(0.04f, 0.22f, 0.05f), wood, new Vector3(0, 0, 5f * h));
                k.Box(peg, new Vector3(0, 0.03f, 0), new Vector3(0.1f, 0.034f, 0.062f), Palette.Steel);
            }

            // Arms up under the sheet: the oldest trick there is.
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.33f * side, 0.12f, -0.02f), side > 0 ? new Vector3(104, 0, 34) : Vector3.zero);
                Between(k, arm, LimbMesh, new Vector3(0, 0.06f, 0), new Vector3(0, -0.4f, 0), 0.27f, sheet, 0.12f);
                Between(k, arm, LimbMesh, new Vector3(0, -0.36f, 0), new Vector3(0, -0.45f, 0.14f), 0.2f, sheet, 0.12f);
                for (int i = 0; i < 3; i++)
                {
                    Between(k, arm, LockMesh, new Vector3(0.05f * (i - 1), -0.36f + i * 0.1f, 0.05f), new Vector3(0.06f * (i - 1), -0.36f + i * 0.12f, 0.34f - i * 0.07f), 0.17f, i == 1 ? fold : sheet);
                }

                if (side < 0) rig.weaponArm = arm;
                else rig.offArm = arm;
            }

            rig.weaponRest = new Vector3(112, 0, -34);
            rig.weaponRaised = new Vector3(158, 0, -30);
            rig.weaponStruck = new Vector3(66, 0, 8);
            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.5f, 0.05f));

            // Nobody told it that a ghost does not need slippers.
            for (int s = -1; s <= 1; s += 2)
            {
                var foot = f.Hang(body, "Slipper", new Vector3(0.17f * s, -0.62f, -0.04f), 8f, 0.9f, 0.6f, new Vector3(20, 0, 0));
                Between(k, foot, LimbMesh, new Vector3(0, 0.1f, 0), new Vector3(0, -0.17f, 0), 0.12f, fold);
                k.Custom(foot, DomeMesh, new Vector3(0, -0.25f, -0.06f), new Vector3(0.2f, 0.25f, 0.33f), slipper);
                k.Box(foot, new Vector3(0, -0.26f, -0.06f), new Vector3(0.19f, 0.036f, 0.32f), Palette.Hex(0xC85C86));
                for (int e = -1; e <= 1; e += 2)
                {
                    Between(k, foot, DigitMesh, new Vector3(0.045f * e, -0.16f, -0.08f), new Vector3(0.085f * e, -0.01f, -0.05f), 0.062f, slipper);
                    k.Custom(foot, DotMesh, new Vector3(0.045f * e, -0.18f, -0.19f), Vector3.one * 0.03f, Ink);
                }

                k.Custom(foot, DotMesh, new Vector3(0, -0.215f, -0.225f), Vector3.one * 0.045f, Color.white);
            }

            Halo(f, body, new Vector3(0, 0.05f, 0.4f), 2.2f, new Color(0.7f, 0.6f, 1f, 0.24f));
            rig.bobSpeed = 1.4f;
            return Finish(f, 0.45f, new Vector3(0, 1.1f, 0));
        }

        // ---------- Dancing demons: never one without the other ----------

        private CharacterRig DancingDemons(Transform parent)
        {
            var f = Begin(parent, "Spirit");
            var rig = f.Rig;
            rig.floating = true;
            var body = f.Part(f.Root, "Body", new Vector3(0, 1.1f, 0));
            rig.body = body;
            for (int side = -1; side <= 1; side += 2) Imp(f, body, side);
            rig.weaponRest = new Vector3(18, 0, -118);
            rig.weaponRaised = new Vector3(10, 0, -166);
            rig.weaponStruck = new Vector3(74, 0, -20);
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.62f, new Vector3(0, 0.95f, 0), 1.14f);
        }

        private static void Imp(Figure f, Transform body, int side)
        {
            bool shaker = side < 0;
            var skin = shaker ? Palette.Hex(0xF0566A) : Palette.Hex(0xF58A4B);
            var shade = shaker ? Palette.Hex(0xA82D4E) : Palette.Hex(0xB84F2A);
            var belly = shaker ? Palette.Hex(0xFFB3A8) : Palette.Hex(0xFFD9A0);
            var horn = Palette.Hex(0xF4E3BE);
            var hoof = Palette.Hex(0x3A2130);
            var k = f.Kit;
            var imp = f.Part(body, "Imp", new Vector3(0.38f * side, -0.2f, 0));
            f.Rig.wobblers.Add(imp);

            Lump(k, imp, new Vector3(0, -0.19f, 0), new Vector3(0.38f, 0.42f, 0.34f), skin);
            Lump(k, imp, new Vector3(0, -0.2f, -0.06f), new Vector3(0.27f, 0.31f, 0.26f), belly);
            k.Ball(imp, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.44f, 0.46f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(imp, Sweep(s < 0 ? "GD_ImpHornL" : "GD_ImpHornR", Bow(Vector3.zero, new Vector3(0.12f * s, 0.06f, 0), new Vector3(0.1f * s, 0.24f, -0.03f), 5), 0.1f, 0f, 8), new Vector3(0.14f * s, 0.28f, 0), Vector3.one, horn);
                k.Custom(imp, BandMesh, new Vector3(0.15f * s, 0.295f, 0), new Vector3(0.115f, 0.036f, 0.115f), shade, new Vector3(0, 0, -30f * s));
                k.Custom(imp, LockMesh, new Vector3(0.22f * s, 0.12f, 0.02f), new Vector3(0.13f, 0.22f, 0.05f), shade, new Vector3(0, 0, 108f * s));
                // Goat's legs kicking, a hoof on each.
                var kneeAt = new Vector3(0.13f * s, -0.43f, -0.05f);
                var ankle = new Vector3((0.1f + (s == side ? 0.08f : 0f)) * s, s == side ? -0.52f : -0.6f, s == side ? -0.12f : 0.02f);
                Between(k, imp, LimbMesh, new Vector3(0.09f * s, -0.3f, 0), kneeAt, 0.15f, skin);
                Between(k, imp, LimbMesh, kneeAt, ankle, 0.1f, shade);
                k.Custom(imp, CuffMesh, ankle + new Vector3(0, -0.045f, -0.01f), new Vector3(0.12f, 0.1f, 0.14f), hoof, new Vector3(180, 0, 0));
                // Bat wings, too small to fly with.
                k.Custom(imp, ShapeMeshes.Slab("GD_ImpWing", new[]
                {
                    new Vector2(0f, -0.05f), new Vector2(0.17f, -0.1f), new Vector2(0.36f, -0.06f), new Vector2(0.42f, 0.12f), new Vector2(0.36f, 0.3f), new Vector2(0.1f, 0.14f), new Vector2(0f, 0.06f),
                }), new Vector3(0.1f * s, -0.08f, 0.17f), new Vector3(s, 1f, 0.036f), shade, new Vector3(0, -16f * s, 0));
                Lump(k, imp, new Vector3(0.16f * s, 0.045f, -0.18f), new Vector3(0.11f, 0.075f, 0.06f), Palette.Hex(0xFF9FB0), new Vector3(0, -34f * s, 0));
                k.Box(imp, new Vector3(0.1f * s, 0.245f, -0.19f), new Vector3(0.12f, 0.036f, 0.036f), hoof, new Vector3(0, 0, -14f * s));
            }

            var eyes = f.Part(imp, "Eyes", new Vector3(0, 0.15f, -0.195f));
            f.Rig.eyes.Add(eyes);
            for (int s = -1; s <= 1; s += 2) EyeBall(k, eyes, new Vector3(0.095f * s, 0, 0), 0.14f, Palette.Hex(0xFFC93A), new Vector2(-0.08f * side, 0.02f));
            k.Custom(imp, MouthMesh, new Vector3(0, 0.035f, -0.222f), new Vector3(0.2f, 0.2f, 0.036f), Gum, new Vector3(-10, 0, 0));
            for (int s = -1; s <= 1; s += 2) Between(k, imp, ClawMesh, new Vector3(0.06f * s, 0.04f, -0.245f), new Vector3(0.06f * s, -0.015f, -0.245f), 0.04f, Tooth);
            Lump(k, imp, new Vector3(0, 0.075f, -0.235f), new Vector3(0.07f, 0.055f, 0.05f), shade);

            // A tail with a spade on it.
            string tail = shaker ? "GD_ImpTailL" : "GD_ImpTailR";
            var end = new Vector3(0.36f * side, 0.08f, 0.2f);
            k.Custom(imp, Sweep(tail, new[]
            {
                Vector3.zero, new Vector3(0.05f * side, -0.08f, 0.14f), new Vector3(0.18f * side, -0.12f, 0.22f), new Vector3(0.3f * side, -0.05f, 0.22f), end,
            }, 0.07f, 0.034f, 7), new Vector3(0, -0.3f, 0.13f), Vector3.one, shade);
            k.Custom(imp, ShapeMeshes.Gem, new Vector3(0, -0.3f, 0.13f) + end + new Vector3(0.01f * side, 0.05f, 0), new Vector3(0.13f, 0.17f, 0.05f), shade, new Vector3(0, 0, -10f * side));

            // The inner hand is up in the air, the outer one keeps time.
            var inner = new Vector3(-0.19f * side, -0.1f, -0.02f);
            var palm = new Vector3(-0.3f * side, 0.06f, -0.12f);
            Between(k, imp, LimbMesh, inner, palm, 0.1f, skin);
            Lump(k, imp, palm, new Vector3(0.12f, 0.12f, 0.1f), skin);
            for (int i = -1; i <= 1; i++) Between(k, imp, DigitMesh, palm + new Vector3(0.03f * i, 0.03f, 0), palm + new Vector3(0.055f * i, 0.11f, -0.01f), 0.045f, skin);

            var arm = f.Part(imp, "Arm", new Vector3(0.19f * side, -0.08f, 0), shaker ? Vector3.zero : new Vector3(20, 0, 128));
            Between(k, arm, LimbMesh, Vector3.zero, new Vector3(0, -0.27f, 0), 0.1f, skin);
            var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.29f, 0));
            Fist(k, hand, side, 0.11f, skin, shade);
            if (shaker)
            {
                // A maraca, painted.
                Between(k, hand, DigitMesh, new Vector3(0, 0.12f, 0), new Vector3(0, -0.14f, 0), 0.055f, Palette.Wood);
                Lump(k, hand, new Vector3(0, -0.22f, 0), new Vector3(0.2f, 0.25f, 0.2f), Palette.Hex(0x3FB8A6));
                k.Custom(hand, BandMesh, new Vector3(0, -0.21f, 0), new Vector3(0.212f, 0.05f, 0.212f), Palette.Hex(0xFFD23F));
                k.Custom(hand, BandMesh, new Vector3(0, -0.27f, 0), new Vector3(0.185f, 0.034f, 0.185f), Palette.Hex(0xF4EBCF));
                f.Rig.weaponArm = arm;
                f.Rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, -0.35f, 0));
                return;
            }

            // A tambourine: a hoop, a skin and brass jingles.
            var drum = k.Pivot(hand, "Tambourine", new Vector3(0, -0.17f, -0.02f), new Vector3(90, 0, 0));
            k.Custom(drum, BandMesh, Vector3.zero, new Vector3(0.34f, 0.09f, 0.34f), Palette.Hex(0x3FB8A6));
            k.Can(drum, new Vector3(0, -0.01f, 0), new Vector3(0.315f, 0.036f, 0.315f), Palette.Hex(0xF4EBCF));
            for (int i = 0; i < 6; i++) k.Custom(drum, DotMesh, Around(i * 60f, 0.172f, 0.172f, 0), new Vector3(0.062f, 0.036f, 0.062f), Palette.Hex(0xFFD23F), default, 0.15f);
            f.Rig.offArm = arm;
        }
    }
}
