using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The den's lodgers on two legs: a warrior on the boil, an assassin nobody can name, a slasher covered in his own plasters, a warden with a cell door, a salesman and a tired traveller.</summary>
    public sealed partial class CastBuilder
    {
        private static readonly Color SkinWarm = Palette.Hex(0xF2C09A);
        private static readonly Color SkinWarmShade = Palette.Hex(0xCF8F6C);
        private static readonly Color Leather = Palette.Hex(0x8A5A3A);
        private static readonly Color LeatherDark = Palette.Hex(0x553424);
        private static readonly Color SoleDark = Palette.Hex(0x2A1B1E);
        private static readonly Color Brass = Palette.Hex(0xF0B93A);

        private CharacterRig Humanoid(Transform parent, string variant)
        {
            switch (variant)
            {
                case "rage": return Warrior(parent);
                case "faceless": return Assassin(parent);
                case "slasher": return Slasher(parent);
                case "warden": return Warden(parent);
                case "conman": return ConMan(parent);
                default: return Wanderer(parent);
            }
        }

        // ---------- What people share ----------

        /// <summary>Two legs in loose cloth, tucked into boots.</summary>
        private static void Legs(Figure f, float spread, float thick, Color cloth, Color leather, Color cuff, float width = 0.21f, float length = 0.36f, float shaft = 0.2f, float hip = 0.72f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(spread * side, hip, 0));
                Between(f.Kit, leg, SleeveMesh, new Vector3(0, 0.02f, 0), new Vector3(0, shaft + 0.03f - hip, 0), thick, cloth);
                Boot(f.Kit, leg, -hip, width, length, leather, SoleDark, cuff, shaft);
                if (side < 0) f.Rig.leftLeg = leg;
                else f.Rig.rightLeg = leg;
            }
        }

        /// <summary>
        /// An arm in a sleeve (or bare, with <see cref="LimbMesh"/>) with a cuff at the wrist: the weapon arm on the
        /// left of the picture, the other one at rest at <paramref name="rest"/>. Returns the wrist.
        /// </summary>
        private static Transform Sleeve(Figure f, Transform body, int side, Vector3 shoulder, float length, float thick, Mesh mesh, Color cloth, Color cuff, Vector3 rest = default, Vector3 wrist = default)
        {
            var arm = f.Part(body, "Arm", new Vector3(shoulder.x * side, shoulder.y, shoulder.z), side > 0 ? rest : Vector3.zero);
            Between(f.Kit, arm, mesh, new Vector3(0, 0.02f, 0), new Vector3(0, 0.06f - length, 0), thick, cloth);
            f.Kit.Custom(arm, BandMesh, new Vector3(0, 0.1f - length, 0), new Vector3(thick * 1.04f, 0.09f, thick * 1.04f), cuff);
            if (side < 0) f.Rig.weaponArm = arm;
            else f.Rig.offArm = arm;
            return f.Kit.Pivot(arm, "Hand", new Vector3(0, -length, 0), wrist);
        }

        /// <summary>Holds a blade up and across at rest, cocked over the shoulder on the wind-up, and chops down at the hero.</summary>
        private static void Armed(CharacterRig rig, float outwards = -20f)
        {
            rig.weaponRest = new Vector3(44, 0, outwards);
            rig.weaponRaised = new Vector3(136, 0, -30);
            rig.weaponStruck = new Vector3(16, 0, 12);
        }

        // ---------- Raging warrior: so angry that his helmet steams ----------

        private CharacterRig Warrior(Transform parent)
        {
            var skin = Palette.Hex(0xEFA27C);
            var skinShade = Palette.Hex(0xC96F52);
            var red = Palette.Hex(0xD64545);
            var redDark = Palette.Hex(0x8E2A35);
            var beard = Palette.Hex(0xF59A38);
            var beardDark = Palette.Hex(0xC8641E);
            var steel = Palette.Hex(0x8C98AE);
            var steelDark = Palette.Hex(0x5A647A);
            var fur = Palette.Hex(0xE9D6B4);
            var furDark = Palette.Hex(0xB6966E);
            var horn = Palette.Hex(0xF4EBCF);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.84f, 0.78f, 0.54f), skin);
            for (int s = -1; s <= 1; s += 2) Lump(k, body, new Vector3(0.15f * s, 0.42f, -0.185f), new Vector3(0.31f, 0.23f, 0.17f), skin, new Vector3(0, -14f * s, 0));
            k.Custom(body, Cloth("GD_WarriorKilt", new[] { new Vector2(0.56f, -0.3f), new Vector2(0.5f, -0.1f), new Vector2(0.44f, 0.08f) }, 24, 8, 0.07f, 0.07f), Vector3.zero, new Vector3(0.82f, 1f, 0.6f), red);
            Tatters(k, body, 0.0f, 0.38f, 0.27f, 9, 0.17f, furDark, fur, 20f, 14f);
            k.Custom(body, BandMesh, new Vector3(0, 0.06f, 0), new Vector3(0.79f, 0.13f, 0.56f), Leather);
            k.Block(body, new Vector3(0, 0.06f, -0.285f), new Vector3(0.2f, 0.17f, 0.05f), Brass);
            k.Box(body, new Vector3(0, 0.06f, -0.315f), new Vector3(0.09f, 0.07f, 0.02f), LeatherDark);
            Strip(k, body, new Vector3(0.3f, 0.1f, -0.2f), new Vector3(-0.22f, 0.64f, -0.2f), Vector3.back, 0.1f, 0.075f, Leather);
            for (int i = 0; i < 3; i++) Lump(k, body, Vector3.Lerp(new Vector3(0.22f, 0.18f, -0.255f), new Vector3(-0.12f, 0.53f, -0.265f), i * 0.5f), Vector3.one * 0.055f, Brass);
            for (int i = 0; i < 11; i++)
            {
                float a = 25f + i * 31f;
                Between(k, body, LockMesh, Around(a, 0.2f, 0.17f, 0.7f), Around(a, 0.44f, 0.33f, 0.5f - 0.04f * (i % 2)), 0.24f, i % 2 == 0 ? fur : furDark, 0f, 0.6f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.86f, -0.05f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.08f, 0), new Vector3(0.52f, 0.5f, 0.48f), Palette.Hex(0xF08A6A));
            // The shout: a square hole with teeth above and below.
            k.Block(head, new Vector3(0, -0.095f, -0.215f), new Vector3(0.27f, 0.2f, 0.12f), Gum, default, 0f, 0.03f);
            for (int i = -1; i <= 1; i++)
            {
                k.Box(head, new Vector3(0.075f * i, -0.025f, -0.268f), new Vector3(0.068f, 0.06f, 0.036f), Tooth);
                if (i != 0) k.Box(head, new Vector3(0.055f * i, -0.165f, -0.265f), new Vector3(0.06f, 0.055f, 0.036f), Tooth, new Vector3(0, 0, 5f * i));
            }

            Lump(k, head, new Vector3(0, -0.145f, -0.25f), new Vector3(0.13f, 0.06f, 0.09f), Palette.Hex(0xE0708A));
            for (int i = 0; i < 9; i++)
            {
                float a = (i - 4) * 24f;
                bool braid = i == 3 || i == 5;
                if (braid) continue;
                Between(k, head, LockMesh, Around(a, 0.23f, 0.215f, i == 4 ? -0.18f : -0.05f - 0.02f * (4 - Mathf.Abs(i - 4))), Around(a, 0.24f, 0.29f, -0.36f - 0.03f * (4 - Mathf.Abs(i - 4))), 0.19f, i % 2 == 0 ? beard : beardDark);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++) Lump(k, head, new Vector3((0.12f + i * 0.012f) * s, -0.24f - i * 0.085f, -0.27f - i * 0.01f), new Vector3(0.135f - i * 0.013f, 0.115f, 0.115f), i % 2 == 0 ? beard : beardDark);
                k.Custom(head, BandMesh, new Vector3(0.165f * s, -0.56f, -0.305f), new Vector3(0.09f, 0.06f, 0.09f), Brass);
                Between(k, head, LockMesh, new Vector3(0.166f * s, -0.57f, -0.305f), new Vector3(0.175f * s, -0.68f, -0.31f), 0.085f, beard);
                Between(k, head, LockMesh, new Vector3(0.01f * s, 0.02f, -0.265f), new Vector3(0.25f * s, -0.075f, -0.22f), 0.11f, beard);
                k.Block(head, new Vector3(0.115f * s, 0.185f, -0.225f), new Vector3(0.21f, 0.075f, 0.1f), beardDark, new Vector3(6, 0, 26f * s), 0f, 0.022f);
                for (int i = 0; i < 2; i++) k.Box(head, new Vector3((0.19f + 0.012f * i) * s, 0.035f - i * 0.045f, -0.195f), new Vector3(0.1f, 0.026f, 0.02f), Palette.Hex(0x3F7FD0), new Vector3(0, -42f * s, -10f * s));
            }

            Lump(k, head, new Vector3(0, 0.055f, -0.26f), new Vector3(0.12f, 0.1f, 0.1f), Palette.Hex(0xD9583F));
            Eyes(f, head, new Vector3(0, 0.105f, -0.185f), 0.105f, 0.15f, 0.15f, Palette.Hex(0x8E1F2B), new Vector2(0, -0.04f));

            // Iron cap: a rim, a nose guard, one good horn and one that met a door frame.
            k.Custom(head, DomeMesh, new Vector3(0, 0.17f, 0.025f), new Vector3(0.59f, 0.54f, 0.57f), steelDark, new Vector3(-5, 0, 0));
            k.Custom(head, BandMesh, new Vector3(0, 0.205f, 0.02f), new Vector3(0.62f, 0.085f, 0.6f), steel, new Vector3(-5, 0, 0));
            k.Box(head, new Vector3(0, 0.19f, -0.29f), new Vector3(0.062f, 0.21f, 0.036f), steel, new Vector3(-4, 0, 0));
            for (int i = -2; i <= 2; i++) if (i != 0) k.Custom(head, DotMesh, Around(i * 32f, 0.312f, 0.3f, 0.215f), Vector3.one * 0.042f, Brass);
            for (int s = -1; s <= 1; s += 2) k.Custom(head, BandMesh, new Vector3(0.285f * s, 0.29f, 0.02f), new Vector3(0.165f, 0.07f, 0.165f), Brass, new Vector3(0, 0, -68f * s));
            k.Custom(head, Sweep("GD_WarriorHorn", Bow(Vector3.zero, new Vector3(-0.25f, 0.0f, 0), new Vector3(-0.23f, 0.36f, -0.05f), 7), 0.145f, 0f, 9), new Vector3(-0.27f, 0.29f, 0.02f), Vector3.one, horn);
            k.Custom(head, Sweep("GD_WarriorStump", Bow(Vector3.zero, new Vector3(0.2f, 0.0f, 0), new Vector3(0.235f, 0.17f, -0.02f), 5), 0.145f, 0.095f, 9), new Vector3(0.27f, 0.29f, 0.02f), Vector3.one, horn);
            for (int i = 0; i < 2; i++) k.Box(head, new Vector3(0.48f, 0.37f, -0.045f), new Vector3(0.17f, 0.055f, 0.022f), i == 0 ? Palette.Hex(0xF2B28C) : Linen, new Vector3(0, 0, i == 0 ? 42 : -36));

            // Steam from under the rim.
            var steam = f.Part(head, "Steam", new Vector3(0, 0.2f, 0.02f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) Lump(k, steam, new Vector3((0.36f + i * 0.085f) * s, -0.045f + i * 0.02f - i * i * 0.004f, 0.02f), Vector3.one * (0.1f + i * 0.035f), Palette.Hex(0xF4F0F6), default, 0.15f);
            }

            f.Life.Pulse(steam, 0.11f, 2.3f);

            var hand = Sleeve(f, body, -1, new Vector3(0.42f, 0.56f, 0), 0.52f, 0.23f, LimbMesh, skin, Leather);
            Fist(k, hand, -1, 0.2f, skin, skinShade);
            k.Can(hand, new Vector3(0, 0, -0.28f), new Vector3(0.07f, 0.48f, 0.07f), Leather, new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++) k.Can(hand, new Vector3(0, 0, -0.16f - i * 0.07f), new Vector3(0.085f, 0.014f, 0.085f), LeatherDark, new Vector3(90, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(hand, HeroShapes.Plate(s < 0 ? "GD_WarriorAxeLow" : "GD_WarriorAxe", new[]
                {
                    new Vector2(-0.56f, 0.02f * s), new Vector2(-0.52f, 0.15f * s), new Vector2(-0.42f, 0.28f * s), new Vector2(-0.6f, 0.345f * s),
                    new Vector2(-0.74f, 0.345f * s), new Vector2(-0.92f, 0.28f * s), new Vector2(-0.82f, 0.15f * s), new Vector2(-0.78f, 0.02f * s),
                }), Vector3.zero, new Vector3(0.05f, 1f, 1f), steel, default, 0.08f);
                k.Custom(hand, HeroShapes.Plate(s < 0 ? "GD_WarriorEdgeLow" : "GD_WarriorEdge", new[]
                {
                    new Vector2(-0.41f, 0.27f * s), new Vector2(-0.6f, 0.33f * s), new Vector2(-0.74f, 0.33f * s), new Vector2(-0.93f, 0.27f * s),
                    new Vector2(-0.97f, 0.32f * s), new Vector2(-0.76f, 0.395f * s), new Vector2(-0.58f, 0.395f * s), new Vector2(-0.37f, 0.32f * s),
                }), Vector3.zero, new Vector3(0.022f, 1f, 1f), Palette.Hex(0xE6ECF5), default, 0.15f);
            }

            Lump(k, hand, new Vector3(0, 0, -0.67f), new Vector3(0.13f, 0.17f, 0.2f), Brass);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0.1f, -0.92f));
            Armed(rig);

            hand = Sleeve(f, body, 1, new Vector3(0.42f, 0.56f, 0), 0.52f, 0.23f, LimbMesh, skin, Leather, new Vector3(38, 0, 30));
            Fist(k, hand, 1, 0.21f, skin, skinShade);

            Legs(f, 0.18f, 0.27f, redDark, Leather, fur, 0.24f, 0.4f, 0.24f);
            rig.hunch = 6f;
            rig.bobSpeed = 3.2f;
            return Finish(f, 0.62f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Faceless assassin: the name tag is blank as well ----------

        private CharacterRig Assassin(Transform parent)
        {
            var cloth = Palette.Hex(0x3F4760);
            var clothDark = Palette.Hex(0x262A3C);
            var clothLight = Palette.Hex(0x6C7596);
            var mask = Palette.Hex(0xFBF7EE);
            var trim = Palette.Hex(0xE9E4E2);
            var sash = Palette.Hex(0xC93A56);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.6f, 0.74f, 0.42f), cloth);
            // A sash knotted at the hip and a split skirt.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(body, Sweep(s < 0 ? "GD_AssassinCollarL" : "GD_AssassinCollarR", new[]
                {
                    new Vector3(0.11f * s, 0.678f, -0.07f), new Vector3(0.1f * s, 0.626f, -0.157f), new Vector3(0.07f * s, 0.552f, -0.202f), new Vector3(0.035f * s, 0.5f, -0.211f), new Vector3(0, 0.455f, -0.213f),
                }, 0.04f, 0.034f, 6), Vector3.zero, Vector3.one, clothLight);
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.09f, 0), new Vector3(0.57f, 0.16f, 0.42f), sash);
            k.Custom(body, BandMesh, new Vector3(0, 0.09f, 0), new Vector3(0.585f, 0.034f, 0.435f), Palette.Hex(0x8A2440), new Vector3(0, 0, 4));
            Lump(k, body, new Vector3(0.18f, 0.09f, -0.185f), new Vector3(0.13f, 0.13f, 0.09f), sash);
            var skirt = new[] { new Vector2(0.52f, -0.42f), new Vector2(0.47f, -0.2f), new Vector2(0.43f, 0.04f) };
            k.Custom(body, Cloth("GD_AssassinSkirt", skirt, 20, 5, 0.09f, 0.1f, 28f, 332f), Vector3.zero, new Vector3(0.62f, 1f, 0.5f), cloth);
            k.Custom(body, Cloth("GD_AssassinSkirtIn", skirt, 20, 5, 0.09f, 0.1f, 28f, 332f, true), Vector3.zero, new Vector3(0.62f, 1f, 0.5f), clothDark);
            // HELLO, MY NAME IS ... nobody ever filled it in.
            var tag = k.Pivot(body, "Tag", new Vector3(-0.135f, 0.42f, -0.215f), new Vector3(4, 14, 7));
            k.Box(tag, Vector3.zero, new Vector3(0.2f, 0.15f, 0.022f), mask);
            k.Box(tag, new Vector3(0, 0.05f, -0.004f), new Vector3(0.2f, 0.052f, 0.022f), Palette.Hex(0x3F7FD0));
            k.Box(tag, new Vector3(0, -0.035f, -0.006f), new Vector3(0.14f, 0.012f, 0.016f), Palette.Hex(0xB9B2C4));

            var tail = f.Hang(body, "Sash", new Vector3(0.2f, 0.05f, -0.21f), 7f, 0.9f, 0.7f, new Vector3(4, 0, 8));
            for (int s = -1; s <= 1; s += 2) k.Box(tail, new Vector3(0.036f * s, -0.18f + 0.03f * s, -0.008f * s), new Vector3(0.075f, 0.36f, 0.022f), s < 0 ? sash : Palette.Hex(0x8A2440), new Vector3(0, 0, 7f * s));

            var head = f.Part(body, "Head", new Vector3(0, 0.88f, 0));
            rig.head = head;
            // A deep hood with a drooping tip, and a face like a dinner plate.
            k.Custom(head, HeroShapes.Shell("GD_AssassinHood", new[]
            {
                new Vector2(0.27f, -0.22f), new Vector2(0.3f, -0.05f), new Vector2(0.305f, 0.12f), new Vector2(0.25f, 0.27f), new Vector2(0.14f, 0.37f), new Vector2(0.02f, 0.41f),
            }, 138f, 0.036f, 18), new Vector3(0, 0, -0.01f), Vector3.one, cloth, new Vector3(0, 180, 0));
            Lump(k, head, new Vector3(0, 0.07f, 0.02f), new Vector3(0.48f, 0.54f, 0.46f), clothDark);
            Between(k, head, LockMesh, new Vector3(0, 0.3f, 0.06f), new Vector3(0.03f, 0.24f, 0.44f), 0.26f, cloth);
            // The hem of the hood is a pale cord: it draws the head against a dark room.
            k.Custom(head, Sweep("GD_AssassinHoodHem", new[]
            {
                new Vector3(-0.187f, -0.22f, -0.21f), new Vector3(-0.207f, -0.05f, -0.23f), new Vector3(-0.21f, 0.12f, -0.234f), new Vector3(-0.173f, 0.27f, -0.192f), new Vector3(-0.098f, 0.365f, -0.112f), new Vector3(0, 0.415f, -0.03f),
                new Vector3(0.098f, 0.365f, -0.112f), new Vector3(0.173f, 0.27f, -0.192f), new Vector3(0.21f, 0.12f, -0.234f), new Vector3(0.207f, -0.05f, -0.23f), new Vector3(0.187f, -0.22f, -0.21f),
            }, 0.056f, 0.056f, 7), Vector3.zero, Vector3.one, trim);
            k.Ball(head, new Vector3(0, 0.05f, -0.15f), new Vector3(0.36f, 0.44f, 0.2f), mask);
            Lump(k, head, new Vector3(0, 0.03f, -0.235f), new Vector3(0.055f, 0.11f, 0.05f), Palette.Hex(0xDDD3DA));
            // One hairline crack; nothing else to tell him by.
            Strip(k, head, new Vector3(0.1f, 0.2f, -0.215f), new Vector3(0.065f, 0.145f, -0.236f), Vector3.back, 0.014f, 0.02f, Palette.Hex(0x7A6F8C));
            Strip(k, head, new Vector3(0.065f, 0.145f, -0.236f), new Vector3(0.095f, 0.09f, -0.238f), Vector3.back, 0.014f, 0.02f, Palette.Hex(0x7A6F8C));
            // A short cape over the shoulders with a torn edge.
            k.Custom(body, Cloth("GD_AssassinCape", new[] { new Vector2(0.45f, 0.4f), new Vector2(0.4f, 0.56f), new Vector2(0.27f, 0.68f), new Vector2(0.18f, 0.74f) }, 24, 6, 0.06f, 0.08f, 38f, 322f), Vector3.zero, new Vector3(0.98f, 1f, 0.76f), clothDark);

            for (int side = -1; side <= 1; side += 2)
            {
                var hand = Sleeve(f, body, side, new Vector3(0.32f, 0.56f, 0), 0.5f, 0.18f, SleeveMesh, cloth, clothLight, new Vector3(52, 0, 34));
                for (int i = 0; i < 2; i++) k.Custom(hand, BandMesh, new Vector3(0, 0.13f + i * 0.055f, 0), new Vector3(0.155f, 0.036f, 0.155f), i == 0 ? Linen : LinenShade, new Vector3(0, 0, 8 - i * 14));
                Fist(k, hand, side, 0.155f, clothDark, clothLight);
                Dagger(k, hand, "GD_AssassinDagger", 0.5f, sash);
                if (side < 0) rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0.03f, -0.62f));
            }

            Armed(rig, -30f);
            Legs(f, 0.13f, 0.2f, clothDark, clothLight, Linen, 0.17f, 0.32f, 0.2f);
            rig.hunch = 9f;
            rig.bobSpeed = 1.8f;
            return Finish(f, 0.55f, new Vector3(0, 1.2f, 0));
        }

        /// <summary>A leaf-shaped dagger in a fist, point forward, with a wrapped grip and a round pommel.</summary>
        private static void Dagger(EnemyKit k, Transform hand, string name, float length, Color grip)
        {
            k.Can(hand, Vector3.zero, new Vector3(0.05f, 0.13f, 0.05f), grip, new Vector3(90, 0, 0));
            Lump(k, hand, new Vector3(0, 0, 0.14f), Vector3.one * 0.075f, Brass);
            k.Block(hand, new Vector3(0, 0, -0.13f), new Vector3(0.062f, 0.2f, 0.045f), Brass, default, 0.05f, 0.014f);
            k.Custom(hand, HeroShapes.Plate(name, new[]
            {
                new Vector2(-0.14f, 0.045f), new Vector2(-0.14f - length * 0.35f, 0.07f), new Vector2(-0.14f - length * 0.75f, 0.05f), new Vector2(-0.14f - length, 0.004f),
                new Vector2(-0.14f - length, -0.004f), new Vector2(-0.14f - length * 0.75f, -0.05f), new Vector2(-0.14f - length * 0.35f, -0.07f), new Vector2(-0.14f, -0.045f),
            }), Vector3.zero, new Vector3(0.036f, 1f, 1f), Palette.Hex(0xE6ECF5), default, 0.15f);
            k.Box(hand, new Vector3(0, 0, -0.16f - length * 0.35f), new Vector3(0.042f, 0.02f, length * 0.62f), Palette.Hex(0x9AA6BC));
        }

        // ---------- Slasher: far too many knives, and a plaster for each ----------

        private CharacterRig Slasher(Transform parent)
        {
            var skin = Palette.Hex(0xE3DAD2);
            var skinShade = Palette.Hex(0xA9A0A6);
            var coat = Palette.Hex(0x5D6472);
            var coatDark = Palette.Hex(0x3C414D);
            var red = Palette.Hex(0xE0383E);
            var redDark = Palette.Hex(0x98202F);
            var hair = Palette.Hex(0x2B2433);
            var plaster = Palette.Hex(0xF2B28C);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.62f, 0.74f, 0.43f), Palette.Hex(0xE6DFD2));
            // A long coat, open, with the collar up.
            var line = new[] { new Vector2(0.58f, -0.44f), new Vector2(0.5f, -0.16f), new Vector2(0.45f, 0.1f), new Vector2(0.46f, 0.34f), new Vector2(0.49f, 0.5f), new Vector2(0.42f, 0.62f), new Vector2(0.24f, 0.69f) };
            k.Custom(body, Cloth("GD_SlasherCoat", line, 24, 6, 0.09f, 0.1f, 27f, 333f), Vector3.zero, new Vector3(0.68f, 1f, 0.52f), coat);
            k.Custom(body, Cloth("GD_SlasherCoatIn", line, 24, 6, 0.09f, 0.1f, 27f, 333f, true), Vector3.zero, new Vector3(0.68f, 1f, 0.52f), redDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, body, new Vector3(0.15f * s, 0.12f, -0.225f), new Vector3(0.16f * s, 0.6f, -0.205f), new Vector3(0.3f * s, 0, -1f), 0.085f, 0.036f, coatDark);
                k.Box(body, new Vector3(0.15f * s, 0.69f, -0.1f), new Vector3(0.036f, 0.17f, 0.2f), coatDark, new Vector3(0, -24f * s, -14f * s));
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.07f, 0), new Vector3(0.6f, 0.11f, 0.45f), Leather);
            k.Block(body, new Vector3(0, 0.07f, -0.23f), new Vector3(0.13f, 0.13f, 0.04f), Brass);
            // Knives across the chest, handles up.
            Strip(k, body, new Vector3(0.23f, 0.14f, -0.215f), new Vector3(-0.2f, 0.62f, -0.205f), Vector3.back, 0.1f, 0.06f, Leather);
            for (int i = 0; i < 4; i++)
            {
                var at = Vector3.Lerp(new Vector3(0.17f, 0.21f, -0.262f), new Vector3(-0.14f, 0.555f, -0.262f), i / 3f);
                Between(k, body, DigitMesh, at + new Vector3(0.055f, 0.07f, 0), at, 0.045f, i % 2 == 0 ? red : hair);
                Between(k, body, ClawMesh, at, at + new Vector3(-0.08f, -0.105f, 0), 0.055f, Palette.Hex(0xE6ECF5), 0.12f, 0.5f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.87f, -0.02f), new Vector3(0, 0, -5));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.09f, 0), new Vector3(0.48f, 0.5f, 0.46f), skin);
            // The scarf over his nose, tied behind.
            k.Custom(head, BandMesh, new Vector3(0, -0.045f, 0), new Vector3(0.51f, 0.21f, 0.5f), red, new Vector3(4, 0, 0));
            k.Custom(head, ShapeMeshes.Wedge, new Vector3(0, -0.18f, -0.235f), new Vector3(0.34f, 0.18f, 0.04f), red, new Vector3(-10, 0, 180));
            k.Custom(head, BandMesh, new Vector3(0, 0.05f, 0), new Vector3(0.52f, 0.03f, 0.505f), redDark, new Vector3(4, 0, 0));
            // A stitched grin on the outside, since nobody can see the one inside.
            Stitches(k, head, new Vector3(-0.1f, -0.06f, -0.252f), new Vector3(0.1f, -0.06f, -0.252f), Vector3.back, 5, Linen, 0.055f);
            Eyes(f, head, new Vector3(0, 0.13f, -0.185f), 0.1f, 0.165f, 0.125f, Palette.Hex(0xE0383E), new Vector2(-0.04f, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(head, new Vector3(0.105f * s, 0.225f, -0.205f), new Vector3(0.16f, 0.04f, 0.05f), hair, new Vector3(0, 0, (s < 0 ? 12f : 26f) * s));
                Lump(k, head, new Vector3(0.24f * s, 0.09f, 0.02f), new Vector3(0.07f, 0.13f, 0.1f), skinShade);
            }

            for (int i = 0; i < 10; i++)
            {
                float a = -144f + i * 32f;
                Between(k, head, LockMesh, Around(a, 0.17f, 0.15f, 0.28f), Around(a + 6f, 0.29f, 0.26f, 0.43f + 0.05f * (i % 2)), 0.17f, i % 2 == 0 ? hair : Palette.Hex(0x4A3E58));
            }

            k.Custom(head, DomeMesh, new Vector3(0, 0.17f, 0.03f), new Vector3(0.48f, 0.36f, 0.45f), hair, new Vector3(10, 0, 0));
            k.Box(head, new Vector3(-0.15f, 0.06f, -0.215f), new Vector3(0.11f, 0.045f, 0.02f), plaster, new Vector3(0, 32, 30));
            var knot = f.Hang(head, "Knot", new Vector3(0, -0.03f, 0.25f), 9f, 1f, 0.8f);
            for (int s = -1; s <= 1; s += 2) k.Box(knot, new Vector3(0.1f * s, -0.06f, 0.1f), new Vector3(0.1f, 0.022f, 0.26f), s < 0 ? red : redDark, new Vector3(24, 34f * s, 0));

            var hand = Sleeve(f, body, -1, new Vector3(0.34f, 0.56f, 0), 0.5f, 0.19f, SleeveMesh, coat, coatDark);
            Fist(k, hand, -1, 0.17f, skin, plaster);
            // A sabre with a guard and a nick for every accident.
            k.Can(hand, Vector3.zero, new Vector3(0.055f, 0.14f, 0.055f), Leather, new Vector3(90, 0, 0));
            k.Can(hand, new Vector3(0, 0, -0.14f), new Vector3(0.17f, 0.015f, 0.2f), Brass, new Vector3(90, 0, 0));
            k.Custom(hand, Sweep("GD_SlasherGuard", Bow(new Vector3(0, -0.07f, -0.14f), new Vector3(0, -0.19f, 0), new Vector3(0, -0.02f, 0.15f), 6), 0.034f, 0.034f, 6), Vector3.zero, Vector3.one, Brass);
            k.Custom(hand, HeroShapes.Plate("GD_SlasherSabre", new[]
            {
                new Vector2(-0.15f, -0.05f), new Vector2(-0.45f, -0.045f), new Vector2(-0.72f, 0.0f), new Vector2(-0.94f, 0.09f), new Vector2(-1.1f, 0.22f),
                new Vector2(-1.02f, 0.22f), new Vector2(-0.88f, 0.15f), new Vector2(-0.68f, 0.085f), new Vector2(-0.45f, 0.055f), new Vector2(-0.15f, 0.045f),
            }), Vector3.zero, new Vector3(0.036f, 1f, 1f), Palette.Hex(0xE6ECF5), default, 0.15f);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0.2f, -1.07f));
            Armed(rig);

            // The other hand shows the price of the hobby.
            hand = Sleeve(f, body, 1, new Vector3(0.34f, 0.56f, 0), 0.5f, 0.19f, SleeveMesh, coat, coatDark, new Vector3(74, 0, 22), new Vector3(70, 0, 0));
            Hand(k, hand, 1, 0.19f, skin, skin, 0f, -6f);
            for (int i = 0; i < 3; i++) k.Custom(hand, BandMesh, new Vector3((i - 1) * 0.074f, -0.19f - (i % 2) * 0.03f, 0.004f), new Vector3(0.078f, 0.05f, 0.078f), i == 1 ? Linen : plaster, new Vector3(0, 0, (i - 1) * 9f));

            Legs(f, 0.14f, 0.22f, coatDark, hair, red, 0.19f, 0.37f, 0.22f);
            rig.hunch = 7f;
            rig.lookAround = 7f;
            rig.bobSpeed = 2.4f;
            return Finish(f, 0.58f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Warden: brought the cell door along, to be sure ----------

        private CharacterRig Warden(Transform parent)
        {
            var coat = Palette.Hex(0x5F7590);
            var coatDark = Palette.Hex(0x3D4C63);
            var steel = Palette.Hex(0xA9B5C9);
            var steelDark = Palette.Hex(0x68748C);
            var night = Palette.Hex(0x171B2A);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.05f, 0), new Vector3(0.94f, 0.8f, 0.64f), coat);
            k.Ball(body, new Vector3(0, 0.2f, -0.08f), new Vector3(0.72f, 0.56f, 0.52f), coat);
            k.Custom(body, Cloth("GD_WardenCoat", new[] { new Vector2(0.55f, -0.36f), new Vector2(0.5f, -0.14f), new Vector2(0.44f, 0.06f) }, 24, 6, 0.06f, 0f), Vector3.zero, new Vector3(0.92f, 1f, 0.68f), coatDark);
            k.Custom(body, BandMesh, new Vector3(0, 0.06f, 0), new Vector3(0.87f, 0.13f, 0.68f), Leather);
            k.Block(body, new Vector3(0, 0.06f, -0.345f), new Vector3(0.18f, 0.17f, 0.05f), Brass);
            k.Box(body, new Vector3(0, 0.06f, -0.375f), new Vector3(0.08f, 0.08f, 0.02f), LeatherDark);
            // Two rows of buttons up a stout front, a plate over the chest.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) Lump(k, body, new Vector3(0.12f * s, 0.18f + i * 0.12f, -0.33f + i * 0.018f), new Vector3(0.06f, 0.06f, 0.04f), Brass);
                k.Ball(body, new Vector3(0.42f * s, 0.6f, 0), new Vector3(0.42f, 0.3f, 0.44f), steel, new Vector3(0, 0, -16f * s));
                k.Custom(body, BandMesh, new Vector3(0.46f * s, 0.545f, 0), new Vector3(0.43f, 0.05f, 0.44f), Brass, new Vector3(0, 0, -16f * s));
                Lump(k, body, new Vector3(0.43f * s, 0.63f, -0.19f), new Vector3(0.09f, 0.09f, 0.07f), Brass);
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.7f, 0), new Vector3(0.46f, 0.11f, 0.42f), steelDark);

            // Keys for every door but the one he carries.
            var ring = f.Hang(body, "Keys", new Vector3(-0.3f, 0.02f, -0.31f), 9f, 0.9f, 0.8f);
            k.Arc(ring, new Vector3(0, -0.1f, 0), new Vector2(0.095f, 0.095f), 0f, 360f, 14, new Vector2(0.024f, 0.024f), Brass, default, 0.1f);
            for (int i = 0; i < 3; i++)
            {
                var key = k.Pivot(ring, "Key", new Vector3((i - 1) * 0.055f, -0.185f, -0.012f * i), new Vector3(0, 0, (i - 1) * 20f));
                var metal = i == 1 ? Palette.Hex(0xFFD978) : i == 0 ? steel : Brass;
                k.Arc(key, new Vector3(0, -0.03f, 0), new Vector2(0.036f, 0.036f), 0f, 360f, 8, new Vector2(0.022f, 0.022f), metal, default, 0.1f);
                k.Box(key, new Vector3(0, -0.15f, 0), new Vector3(0.024f, 0.18f, 0.022f), metal, default, 0.1f);
                for (int t = 0; t < 2; t++) k.Box(key, new Vector3(0.03f, -0.19f - t * 0.045f, 0), new Vector3(0.055f, 0.022f, 0.022f), metal, default, 0.1f);
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.88f, -0.02f));
            rig.head = head;
            // A bucket of a helmet: ridge, slot, breathing holes, rivets.
            k.Custom(head, ShapeMeshes.Lathe("GD_WardenHelm", new[]
            {
                new Vector2(0.25f, -0.18f), new Vector2(0.285f, -0.16f), new Vector2(0.28f, 0.1f), new Vector2(0.29f, 0.24f), new Vector2(0.23f, 0.36f), new Vector2(0.1f, 0.41f), new Vector2(0f, 0.415f),
            }, 18, false), Vector3.zero, Vector3.one, steelDark);
            k.Custom(head, BandMesh, new Vector3(0, -0.13f, 0), new Vector3(0.6f, 0.075f, 0.6f), steel);
            k.Custom(head, BandMesh, new Vector3(0, 0.24f, 0), new Vector3(0.61f, 0.075f, 0.61f), steel);
            k.Block(head, new Vector3(0, 0.12f, -0.26f), new Vector3(0.44f, 0.12f, 0.1f), night, default, 0f, 0.02f);
            k.Box(head, new Vector3(0, 0.05f, -0.3f), new Vector3(0.07f, 0.36f, 0.05f), Brass);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++) k.Custom(head, DotMesh, new Vector3((0.085f + 0.055f * (i % 2)) * s, 0.0f - (i / 2) * 0.055f, -0.27f + 0.018f * (i % 2)), Vector3.one * 0.034f, night);
                k.Custom(head, DotMesh, Around(48f * s, 0.305f, 0.305f, 0.24f), Vector3.one * 0.045f, Brass);
            }

            Lights(f, head, new Vector3(0, 0.12f, -0.312f), 0.115f, new Vector3(0.105f, 0.06f, 0.03f), Palette.Hex(0xFFD84A), 1.3f, 12f);
            // A stub of candle on top: the night shift.
            k.Custom(head, CuffMesh, new Vector3(0, 0.44f, 0), new Vector3(0.17f, 0.05f, 0.17f), Brass);
            k.Custom(head, CuffMesh, new Vector3(0, 0.515f, 0), new Vector3(0.095f, 0.13f, 0.095f), Linen, new Vector3(180, 0, 0));
            Between(k, head, LockMesh, new Vector3(0, 0.6f, 0), new Vector3(0.01f, 0.72f, 0), 0.07f, Palette.Hex(0xFFB03A), 1.3f);

            var hand = Sleeve(f, body, -1, new Vector3(0.46f, 0.56f, 0), 0.52f, 0.25f, SleeveMesh, coat, steelDark);
            Fist(k, hand, -1, 0.2f, Leather, LeatherDark);
            k.Can(hand, new Vector3(0, 0, -0.25f), new Vector3(0.075f, 0.42f, 0.075f), Leather, new Vector3(90, 0, 0));
            Lump(k, hand, new Vector3(0, 0, 0.18f), Vector3.one * 0.11f, Brass);
            k.Ball(hand, new Vector3(0, 0, -0.72f), Vector3.one * 0.3f, steelDark);
            k.Can(hand, new Vector3(0, 0, -0.56f), new Vector3(0.13f, 0.03f, 0.13f), Brass, new Vector3(90, 0, 0));
            for (int i = 0; i < 6; i++)
            {
                var spike = Quaternion.Euler(0, 0, i * 60f) * Vector3.up;
                Between(k, hand, ClawMesh, new Vector3(0, 0, -0.72f) + spike * 0.12f, new Vector3(0, 0, -0.72f) + spike * 0.24f, 0.1f, steel);
            }

            Between(k, hand, ClawMesh, new Vector3(0, 0, -0.84f), new Vector3(0, 0, -0.97f), 0.1f, steel);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0, -0.95f));
            Armed(rig, -16f);

            // The shield is a cell door, lock and all. Something small still lives behind it.
            hand = Sleeve(f, body, 1, new Vector3(0.46f, 0.56f, 0), 0.48f, 0.25f, SleeveMesh, coat, steelDark, new Vector3(30, 0, 10));
            Fist(k, hand, 1, 0.2f, Leather, LeatherDark);
            var door = k.Pivot(hand, "Shield", new Vector3(0.03f, 0.03f, -0.17f), new Vector3(-30, 4, -10));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(door, new Vector3(0.27f * s, 0, 0), new Vector3(0.09f, 0.94f, 0.09f), steelDark, default, 0f, 0.02f);
                k.Block(door, new Vector3(0, 0.43f * s, 0), new Vector3(0.6f, 0.1f, 0.095f), steelDark, default, 0f, 0.02f);
                for (int c = -1; c <= 1; c += 2) k.Custom(door, DotMesh, new Vector3(0.27f * s, 0.43f * c, -0.05f), Vector3.one * 0.05f, Brass);
            }

            k.Box(door, new Vector3(0, 0, 0.012f), new Vector3(0.5f, 0.8f, 0.022f), night);
            for (int i = -1; i <= 1; i++) k.Can(door, new Vector3(0.13f * i, 0, -0.012f), new Vector3(0.05f, 0.42f, 0.05f), steel);
            k.Block(door, new Vector3(0, -0.06f, -0.03f), new Vector3(0.52f, 0.075f, 0.062f), steelDark, default, 0f, 0.016f);
            k.Block(door, new Vector3(0.17f, -0.06f, -0.06f), new Vector3(0.17f, 0.21f, 0.05f), Brass, default, 0.08f, 0.02f);
            k.Custom(door, DotMesh, new Vector3(0.17f, -0.035f, -0.088f), new Vector3(0.05f, 0.05f, 0.02f), night);
            k.Box(door, new Vector3(0.17f, -0.08f, -0.086f), new Vector3(0.022f, 0.07f, 0.014f), night);
            for (int s = -1; s <= 1; s += 2) k.Custom(door, DotMesh, new Vector3(-0.065f + 0.035f * s, 0.2f, -0.008f), new Vector3(0.036f, 0.05f, 0.03f), Palette.Hex(0xFFD84A), default, 1.2f);

            Legs(f, 0.2f, 0.29f, coatDark, LeatherDark, steel, 0.26f, 0.42f, 0.22f);
            rig.bobSpeed = 1.4f;
            rig.ringScale = 1.1f;
            return Finish(f, 0.75f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Con-man: everything must go, most of it is yours ----------

        private CharacterRig ConMan(Transform parent)
        {
            var suit = Palette.Hex(0x7E5CD0);
            var suitDark = Palette.Hex(0x4C3392);
            var stripe = Palette.Hex(0xB79BF2);
            var lining = Palette.Hex(0xF2C94C);
            var hat = Palette.Hex(0x2B2240);
            var hatLight = Palette.Hex(0x4A3D6B);
            var green = Palette.Hex(0x3FB87C);
            var hair = Palette.Hex(0x3A2230);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.58f, 0.74f, 0.44f), green);
            k.Ball(body, new Vector3(0, 0.2f, -0.05f), new Vector3(0.48f, 0.44f, 0.4f), green);
            k.Block(body, new Vector3(0, 0.5f, -0.175f), new Vector3(0.2f, 0.24f, 0.07f), Linen);
            for (int s = -1; s <= 1; s += 2) k.Custom(body, LockMesh, new Vector3(0.012f * s, 0.6f, -0.225f), new Vector3(0.1f, 0.13f, 0.06f), Palette.Hex(0xE0383E), new Vector3(0, 0, 90f * s));
            Lump(k, body, new Vector3(0, 0.6f, -0.235f), new Vector3(0.06f, 0.06f, 0.05f), Palette.Hex(0x98202F));
            for (int i = 0; i < 3; i++) Lump(k, body, new Vector3(0, 0.33f - i * 0.1f, -0.25f + i * 0.0f), new Vector3(0.045f, 0.045f, 0.03f), Brass);
            k.Arc(body, new Vector3(-0.09f, 0.22f, -0.25f), new Vector2(0.09f, 0.06f), 180f, 360f, 6, new Vector2(0.018f, 0.018f), Brass, default, 0.1f);

            // The long coat hangs wide open on one side, and that side is a shop.
            var line = new[] { new Vector2(0.6f, -0.46f), new Vector2(0.52f, -0.2f), new Vector2(0.46f, 0.08f), new Vector2(0.45f, 0.36f), new Vector2(0.48f, 0.52f), new Vector2(0.4f, 0.63f), new Vector2(0.2f, 0.7f) };
            k.Custom(body, Cloth("GD_ConCoat", line, 24, 6, 0.06f, 0f, 40f, 322f), Vector3.zero, new Vector3(0.7f, 1f, 0.56f), suit);
            k.Custom(body, Cloth("GD_ConCoatIn", line, 24, 6, 0.06f, 0f, 40f, 322f, true), Vector3.zero, new Vector3(0.7f, 1f, 0.56f), lining);
            for (int i = 0; i < 9; i++)
            {
                float a = 62f + i * 29f;
                Strip(k, body, Around(a, 0.425f, 0.34f, -0.42f), Around(a, 0.34f, 0.272f, 0.1f), Around(a, 1f, 1f, 0f), 0.022f, 0.02f, stripe);
            }

            for (int s = -1; s <= 1; s += 2) Strip(k, body, new Vector3(0.18f * s, 0.2f, -0.215f), new Vector3(0.13f * s, 0.66f, -0.185f), new Vector3(0.35f * s, 0, -1f), 0.11f, 0.036f, suitDark);
            // The open flap: watches on hooks, a price on each.
            var shop = f.Hang(body, "Flap", new Vector3(0.22f, 0.56f, -0.2f), 4f, 0.7f, 0.5f, new Vector3(0, -12, 0));
            k.Block(shop, new Vector3(0.2f, -0.42f, 0.02f), new Vector3(0.42f, 0.94f, 0.036f), suit, default, 0f, 0.016f);
            k.Block(shop, new Vector3(0.2f, -0.42f, -0.006f), new Vector3(0.37f, 0.88f, 0.036f), lining, default, 0f, 0.012f);
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(0.11f + (i % 2) * 0.18f, -0.17f - (i / 2) * 0.25f - (i % 2) * 0.03f, -0.034f);
                Strip(k, shop, at + new Vector3(0, 0.1f, 0), at + new Vector3(0, 0.02f, 0), Vector3.back, 0.016f, 0.016f, i % 3 == 0 ? suitDark : LeatherDark);
                k.Can(shop, at, new Vector3(0.13f, 0.014f, 0.13f), i % 3 == 1 ? Palette.Hex(0xDDE4F0) : Palette.Hex(0xD98A22), new Vector3(90, 0, 0), 0.08f);
                k.Can(shop, at + new Vector3(0, 0, -0.006f), new Vector3(0.095f, 0.014f, 0.095f), Color.white, new Vector3(90, 0, 0));
                k.Box(shop, at + new Vector3(0.012f, 0.012f, -0.022f), new Vector3(0.012f, 0.045f, 0.01f), Ink, new Vector3(0, 0, -40));
            }

            var head = f.Part(body, "Head", new Vector3(0, 0.86f, -0.02f), new Vector3(0, 0, 5));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.09f, 0), new Vector3(0.46f, 0.5f, 0.45f), SkinWarm);
            Lump(k, head, new Vector3(0, -0.1f, -0.06f), new Vector3(0.26f, 0.2f, 0.26f), SkinWarm);
            Between(k, head, LimbMesh, new Vector3(0, 0.09f, -0.19f), new Vector3(0, 0.02f, -0.33f), 0.1f, SkinWarmShade);
            // The smile, with one gold tooth in it, under a moustache that took all morning.
            k.Custom(head, MouthMesh, new Vector3(0.015f, -0.055f, -0.222f), new Vector3(0.21f, 0.17f, 0.036f), Gum, new Vector3(-6, 0, 6));
            for (int i = 0; i < 4; i++) k.Box(head, new Vector3(-0.055f + i * 0.045f, -0.07f + i * 0.005f, -0.246f), new Vector3(0.04f, 0.036f, 0.016f), i == 2 ? Brass : Color.white, new Vector3(0, 0, 6), i == 2 ? 0.4f : 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(head, Sweep(s < 0 ? "GD_ConTacheL" : "GD_ConTacheR", new[]
                {
                    Vector3.zero, new Vector3(0.08f * s, -0.025f, 0), new Vector3(0.17f * s, -0.01f, 0.015f), new Vector3(0.225f * s, 0.045f, 0.03f), new Vector3(0.205f * s, 0.095f, 0.03f), new Vector3(0.165f * s, 0.08f, 0.025f),
                }, 0.062f, 0.018f, 7), new Vector3(0, -0.015f, -0.25f), Vector3.one, hair);
                k.Box(head, new Vector3(0.105f * s, s < 0 ? 0.2f : 0.23f, -0.215f), new Vector3(0.13f, 0.036f, 0.04f), hair, new Vector3(0, 0, s < 0 ? 10 : 14));
                Lump(k, head, new Vector3(0.23f * s, 0.07f, 0.02f), new Vector3(0.07f, 0.13f, 0.1f), SkinWarmShade);
                k.Box(head, new Vector3(0.215f * s, 0.12f, -0.03f), new Vector3(0.036f, 0.18f, 0.12f), hair);
            }

            Between(k, head, LockMesh, new Vector3(0, -0.17f, -0.19f), new Vector3(0, -0.29f, -0.21f), 0.08f, hair);
            Eyes(f, head, new Vector3(0, 0.12f, -0.185f), 0.1f, 0.13f, 0.155f, Palette.Hex(0x3FB87C), new Vector2(0.14f, 0));
            Lid(k, head, new Vector3(-0.1f, 0.12f, -0.182f), 0.13f, SkinWarmShade, 16f);
            k.Arc(head, new Vector3(0.1f, 0.12f, -0.262f), new Vector2(0.095f, 0.095f), 0f, 360f, 14, new Vector2(0.022f, 0.024f), Brass, default, 0.2f);
            Strip(k, head, new Vector3(0.19f, 0.09f, -0.25f), new Vector3(0.23f, -0.14f, -0.13f), new Vector3(0.6f, 0, -1f), 0.012f, 0.012f, Brass);

            // A top hat with the lid hanging open and an ace in the band.
            var top = k.Pivot(head, "Hat", new Vector3(0, 0.28f, 0.03f), new Vector3(7, 0, -8));
            k.Custom(top, BrimMesh, Vector3.zero, new Vector3(0.76f, 0.8f, 0.76f), hat);
            k.Custom(top, CuffMesh, new Vector3(0, 0.23f, 0), new Vector3(0.45f, 0.44f, 0.45f), hat);
            k.Custom(top, BandMesh, new Vector3(0, 0.08f, 0), new Vector3(0.45f, 0.1f, 0.45f), Palette.Hex(0xE0383E));
            k.Can(top, new Vector3(-0.05f, 0.5f, 0.02f), new Vector3(0.46f, 0.02f, 0.46f), hatLight, new Vector3(0, 0, -16));
            k.Box(top, new Vector3(0.15f, 0.17f, -0.215f), new Vector3(0.12f, 0.17f, 0.02f), Color.white, new Vector3(0, -28, -16));
            k.Custom(top, ShapeMeshes.Gem, new Vector3(0.15f, 0.175f, -0.228f), new Vector3(0.06f, 0.08f, 0.02f), Palette.Hex(0xE0383E), new Vector3(0, -28, -16));

            var hand = Sleeve(f, body, -1, new Vector3(0.32f, 0.56f, 0), 0.5f, 0.18f, SleeveMesh, suit, Linen);
            Fist(k, hand, -1, 0.16f, Linen, LinenShade);
            k.Can(hand, new Vector3(0, 0, -0.36f), new Vector3(0.05f, 0.44f, 0.05f), hat, new Vector3(90, 0, 0));
            k.Can(hand, new Vector3(0, 0, -0.79f), new Vector3(0.062f, 0.03f, 0.062f), Brass, new Vector3(90, 0, 0));
            k.Ball(hand, new Vector3(0, 0, 0.12f), Vector3.one * 0.13f, Brass, default, 0.15f);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0, -0.82f));
            Armed(rig, -30f);

            // Holding the coat open: "Psst."
            hand = Sleeve(f, body, 1, new Vector3(0.32f, 0.56f, 0), 0.46f, 0.18f, SleeveMesh, suit, Linen, new Vector3(34, 0, 62));
            Fist(k, hand, 1, 0.155f, Linen, LinenShade);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.13f * side, 0.72f, 0));
                Between(k, leg, SleeveMesh, new Vector3(0, 0.02f, 0), new Vector3(0, -0.6f, 0), 0.21f, suitDark);
                for (int i = -1; i <= 1; i += 2) k.Box(leg, new Vector3(0.045f * i, -0.32f, -0.092f), new Vector3(0.018f, 0.5f, 0.02f), stripe, new Vector3(2, 0, 0));
                Boot(k, leg, -0.72f, 0.17f, 0.38f, hat, Palette.Hex(0xE0383E), Linen, 0.06f);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.lookAround = 10f;
            rig.bobSpeed = 2f;
            return Finish(f, 0.6f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Wanderer: the whole house is on his back ----------

        private CharacterRig Wanderer(Transform parent)
        {
            var coat = Palette.Hex(0xA9794E);
            var coatDark = Palette.Hex(0x74502F);
            var felt = Palette.Hex(0x7A5A3E);
            var feltDark = Palette.Hex(0x4E3826);
            var scarf = Palette.Hex(0x4FA08E);
            var pack = Palette.Hex(0x8C9A4A);
            var packDark = Palette.Hex(0x5F6A30);
            var beard = Palette.Hex(0xC9BFB4);
            var beardDark = Palette.Hex(0x9A8E84);
            var f = Begin(parent, "Humanoid");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.66f, 0.74f, 0.48f), coat);
            k.Custom(body, Cloth("GD_WandererCoat", new[] { new Vector2(0.58f, -0.4f), new Vector2(0.5f, -0.16f), new Vector2(0.44f, 0.08f) }, 24, 6, 0.08f, 0.09f), Vector3.zero, new Vector3(0.7f, 1f, 0.54f), coat);
            k.Custom(body, BandMesh, new Vector3(0, 0.07f, 0), new Vector3(0.62f, 0.06f, 0.47f), Palette.Hex(0xE8C98A), new Vector3(0, 0, 3));
            Lump(k, body, new Vector3(0.1f, 0.06f, -0.235f), new Vector3(0.09f, 0.09f, 0.06f), Palette.Hex(0xE8C98A));
            Patch(k, body, new Vector3(-0.17f, -0.14f, -0.27f), 0.15f, Palette.Hex(0xC8435A), Linen, new Vector3(-10, 24, 8));
            Patch(k, body, new Vector3(0.18f, 0.24f, -0.2f), 0.12f, scarf, Linen, new Vector3(4, -30, -10));
            for (int s = -1; s <= 1; s += 2) Strip(k, body, new Vector3(0.21f * s, 0.12f, -0.2f), new Vector3(0.19f * s, 0.66f, -0.14f), new Vector3(0.3f * s, 0.2f, -1f), 0.075f, 0.06f, LeatherDark);
            // A scarf wound twice and forgotten.
            k.Custom(body, BandMesh, new Vector3(0, 0.67f, -0.02f), new Vector3(0.44f, 0.12f, 0.4f), scarf, new Vector3(6, 0, 5));
            k.Custom(body, BandMesh, new Vector3(0, 0.6f, -0.03f), new Vector3(0.5f, 0.1f, 0.43f), Palette.Hex(0x3A7B70), new Vector3(8, 0, -6));

            // The pack: a sack, a bedroll, a pan, a kettle and one sock drying on the line.
            var load = f.Hang(body, "Pack", new Vector3(0, 0.34f, 0.24f), 2.5f, 0.6f, 0.3f);
            k.Block(load, new Vector3(0, 0.1f, 0.2f), new Vector3(0.74f, 0.84f, 0.42f), pack, default, 0f, 0.09f);
            k.Block(load, new Vector3(0, 0.44f, 0.2f), new Vector3(0.79f, 0.2f, 0.47f), packDark, default, 0f, 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(load, new Vector3(0.41f * s, 0f, 0.18f), new Vector3(0.17f, 0.36f, 0.32f), packDark, default, 0f, 0.05f);
                k.Can(load, new Vector3(0.45f * s, 0.66f, 0.18f), new Vector3(0.29f, 0.04f, 0.29f), Palette.Hex(0xF4EBCF), new Vector3(0, 0, 90));
                k.Can(load, new Vector3(0.452f * s, 0.66f, 0.18f), new Vector3(0.17f, 0.045f, 0.17f), Palette.Hex(0xC8435A), new Vector3(0, 0, 90));
                k.Can(load, new Vector3(0.2f * s, 0.66f, 0.18f), new Vector3(0.32f, 0.03f, 0.32f), LeatherDark, new Vector3(0, 0, 90));
            }

            k.Can(load, new Vector3(0, 0.66f, 0.18f), new Vector3(0.3f, 0.44f, 0.3f), Palette.Hex(0xE0707E), new Vector3(0, 0, 90));
            // The pan hangs on the left, the kettle on the right.
            k.Can(load, new Vector3(-0.58f, 0.1f, 0.06f), new Vector3(0.32f, 0.03f, 0.32f), Palette.Hex(0x6B7488), new Vector3(90, 0, 8));
            k.Can(load, new Vector3(-0.58f, 0.1f, 0.045f), new Vector3(0.26f, 0.03f, 0.26f), Palette.Hex(0x3B4254), new Vector3(90, 0, 8));
            k.Box(load, new Vector3(-0.555f, 0.36f, 0.06f), new Vector3(0.045f, 0.24f, 0.036f), Palette.Hex(0x6B7488), new Vector3(0, 0, -6));
            Lump(k, load, new Vector3(0.6f, 0.02f, 0.06f), new Vector3(0.25f, 0.23f, 0.23f), Palette.Hex(0xE08A4A));
            k.Can(load, new Vector3(0.6f, 0.14f, 0.06f), new Vector3(0.12f, 0.02f, 0.12f), Palette.Hex(0xA8552A));
            k.Arc(load, new Vector3(0.6f, 0.14f, 0.06f), new Vector2(0.1f, 0.12f), 0f, 180f, 7, new Vector2(0.022f, 0.022f), Palette.Hex(0xA8552A));
            Between(k, load, DigitMesh, new Vector3(0.69f, 0.0f, 0.04f), new Vector3(0.8f, 0.1f, 0.02f), 0.05f, Palette.Hex(0xE08A4A));

            var head = f.Part(body, "Head", new Vector3(0, 0.84f, -0.06f), new Vector3(3, 0, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.08f, 0), new Vector3(0.48f, 0.48f, 0.45f), SkinWarm);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 27f;
                float low = 3 - Mathf.Abs(i - 3);
                Between(k, head, LockMesh, Around(a, 0.215f, 0.2f, -0.02f - low * 0.018f), Around(a, 0.2f, 0.25f, -0.22f - low * 0.045f), 0.19f, i % 2 == 0 ? beard : beardDark);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Between(k, head, LockMesh, new Vector3(0.01f * s, -0.01f, -0.235f), new Vector3(0.18f * s, -0.075f, -0.21f), 0.1f, beard);
                // Bags under the eyes you could pack for a week.
                Lump(k, head, new Vector3(0.1f * s, 0.03f, -0.2f), new Vector3(0.15f, 0.075f, 0.07f), Palette.Hex(0xB97F86));
                k.Box(head, new Vector3(0.105f * s, 0.2f, -0.215f), new Vector3(0.14f, 0.045f, 0.05f), beardDark, new Vector3(0, 0, -20f * s));
                Lump(k, head, new Vector3(0.24f * s, 0.06f, 0.02f), new Vector3(0.07f, 0.13f, 0.1f), SkinWarmShade);
            }

            Lump(k, head, new Vector3(0, 0.05f, -0.245f), new Vector3(0.12f, 0.11f, 0.12f), Palette.Hex(0xE58F78));
            Eyes(f, head, new Vector3(0, 0.11f, -0.19f), 0.1f, 0.165f, 0.165f, Palette.Hex(0x5B7FB0), new Vector2(0, -0.1f));
            for (int s = -1; s <= 1; s += 2) Lid(k, head, new Vector3(0.1f * s, 0.11f, -0.187f), 0.165f, SkinWarmShade, 10f, -9f);
            // A wide hat with a dent, a patch and a feather that has given up.
            var top = k.Pivot(head, "Hat", new Vector3(0, 0.265f, 0.03f), new Vector3(9, 0, 4));
            k.Custom(head, DomeMesh, new Vector3(0, 0.14f, 0.04f), new Vector3(0.5f, 0.34f, 0.45f), beardDark, new Vector3(14, 0, 0));
            k.Custom(top, BrimMesh, Vector3.zero, new Vector3(0.92f, 1.0f, 0.92f), felt);
            k.Custom(top, ShapeMeshes.Lathe("GD_WandererCrown", new[]
            {
                new Vector2(0.25f, 0f), new Vector2(0.245f, 0.12f), new Vector2(0.21f, 0.25f), new Vector2(0.15f, 0.3f), new Vector2(0.07f, 0.265f), new Vector2(0f, 0.25f),
            }, 16, false), Vector3.zero, Vector3.one, felt);
            k.Custom(top, BandMesh, new Vector3(0, 0.075f, 0), new Vector3(0.51f, 0.075f, 0.51f), feltDark);
            Patch(k, top, new Vector3(-0.15f, 0.17f, -0.185f), 0.12f, Palette.Hex(0xD79A3E), Linen, new Vector3(12, 38, 8));
            k.Custom(top, HeroShapes.Feather, new Vector3(0.23f, 0.06f, 0.0f), new Vector3(0.9f, 0.42f, 0.6f), Palette.Hex(0xE0383E), new Vector3(10, -70, -26));

            var hand = Sleeve(f, body, -1, new Vector3(0.35f, 0.55f, 0), 0.5f, 0.2f, SleeveMesh, coat, coatDark);
            Fist(k, hand, -1, 0.17f, SkinWarm, SkinWarmShade);
            // The stick keeps upright at rest; the lantern on its crook lights the way.
            var stick = k.Pivot(hand, "Staff", Vector3.zero, new Vector3(-38, 0, 16));
            k.Custom(stick, Sweep("GD_WandererStick", new[]
            {
                new Vector3(0, -0.42f, 0), new Vector3(0.012f, 0f, 0), new Vector3(-0.01f, 0.5f, 0), new Vector3(0, 0.86f, 0), new Vector3(-0.03f, 1.02f, -0.02f),
                new Vector3(-0.12f, 1.1f, -0.05f), new Vector3(-0.22f, 1.07f, -0.08f), new Vector3(-0.25f, 0.99f, -0.09f),
            }, 0.07f, 0.045f, 8), Vector3.zero, Vector3.one, Leather);
            rig.weaponTip = k.Pivot(stick, "Orb", new Vector3(-0.25f, 0.78f, -0.09f));
            rig.castOrigin = rig.weaponTip;
            var lamp = f.Hang(stick, "Lantern", new Vector3(-0.25f, 0.99f, -0.09f), 8f, 0.8f, 0.8f, new Vector3(4, 0, -4));
            k.Can(lamp, new Vector3(0, -0.07f, 0), new Vector3(0.022f, 0.06f, 0.022f), Palette.Hex(0x3B4254));
            k.Custom(lamp, DomeMesh, new Vector3(0, -0.17f, 0), new Vector3(0.2f, 0.12f, 0.2f), Palette.Hex(0x3B4254));
            k.Can(lamp, new Vector3(0, -0.33f, 0), new Vector3(0.18f, 0.02f, 0.18f), Palette.Hex(0x3B4254));
            Lump(k, lamp, new Vector3(0, -0.245f, 0), new Vector3(0.14f, 0.17f, 0.14f), Palette.Hex(0xFFC24A), default, 1.1f);
            for (int i = 0; i < 4; i++) k.Box(lamp, Around(45 + i * 90f, 0.08f, 0.08f, -0.245f), new Vector3(0.018f, 0.16f, 0.018f), Palette.Hex(0x3B4254));
            Halo(f, lamp, new Vector3(0, -0.245f, 0), 0.85f, new Color(1f, 0.68f, 0.24f, 0.4f), 0.2f, 1.3f);
            rig.weaponRest = new Vector3(38, 0, -16);
            // Drawn back on the wind-up, tipped at the hero on the strike.
            rig.weaponRaised = new Vector3(84, 0, -30);
            rig.weaponStruck = new Vector3(-14, 0, 8);

            // The other thumb is out: is anybody going down?
            hand = Sleeve(f, body, 1, new Vector3(0.35f, 0.55f, 0), 0.48f, 0.2f, SleeveMesh, coat, coatDark, new Vector3(58, 0, 30), new Vector3(0, 0, 0));
            Fist(k, hand, 1, 0.17f, SkinWarm, SkinWarmShade);
            Between(k, hand, DigitMesh, new Vector3(-0.02f, 0, -0.06f), new Vector3(-0.03f, 0.03f, -0.21f), 0.062f, SkinWarm);

            // Boots worn through at the toe.
            Legs(f, 0.15f, 0.23f, Palette.Hex(0x6B5A6E), Leather, coatDark, 0.21f, 0.36f, 0.18f);
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s < 0 ? rig.leftLeg : rig.rightLeg;
                Lump(k, leg, new Vector3(-0.035f * s, -0.66f, -0.245f), new Vector3(0.085f, 0.075f, 0.1f), SkinWarm);
                k.Custom(leg, DotMesh, new Vector3(0.036f * s, -0.665f, -0.24f), new Vector3(0.062f, 0.06f, 0.08f), SkinWarm);
            }

            rig.hunch = 10f;
            rig.lookAround = 5f;
            rig.bobSpeed = 1.5f;
            return Finish(f, 0.65f, new Vector3(0, 1.2f, 0));
        }

        // ---------- Yourself, but better: the armour fits, the teeth shine, there is a rosette ----------

        private CharacterRig Better(Transform parent)
        {
            var c = KnightColors.Mirror;
            var armor = Palette.Hex(0x544C78);
            var armorDark = Palette.Hex(0x2E2840);
            var armorLight = Palette.Hex(0x8279AE);
            var cape = Palette.Hex(0x9A5CFF);
            var capeDark = Palette.Hex(0x5C2CB8);
            var gold = Palette.Hex(0xFFC94A);
            var skin = Palette.Hex(0xFBE0D2);
            var skinShade = Palette.Hex(0xD6A5A8);
            var hair = Palette.Hex(0xFFD978);
            var f = Begin(parent, "Knight");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            // A breastplate with muscles beaten into it.
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.74f, 0.76f, 0.5f), armor);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, body, new Vector3(0.13f * s, 0.43f, -0.17f), new Vector3(0.27f, 0.21f, 0.17f), armorLight, new Vector3(0, -12f * s, 0));
                for (int i = 0; i < 2; i++) Lump(k, body, new Vector3(0.07f * s, 0.27f - i * 0.095f, -0.19f), new Vector3(0.14f, 0.1f, 0.09f), armor);
                k.Ball(body, new Vector3(0.38f * s, 0.59f, 0), new Vector3(0.36f, 0.28f, 0.38f), armorLight, new Vector3(0, 0, -16f * s));
                k.Custom(body, BandMesh, new Vector3(0.42f * s, 0.53f, 0), new Vector3(0.37f, 0.05f, 0.385f), gold, new Vector3(0, 0, -18f * s));
            }

            k.Custom(body, BandMesh, new Vector3(0, 0.68f, 0), new Vector3(0.37f, 0.09f, 0.34f), gold);
            k.Custom(body, Cloth("GD_BetterSkirt", new[] { new Vector2(0.54f, -0.26f), new Vector2(0.49f, -0.08f), new Vector2(0.44f, 0.08f) }, 28, 7, 0.09f), Vector3.zero, new Vector3(0.74f, 1f, 0.56f), c.Tunic);
            k.Custom(body, BandMesh, new Vector3(0, 0.06f, 0), new Vector3(0.69f, 0.11f, 0.5f), Leather);
            k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.06f, -0.27f), new Vector3(0.19f, 0.17f, 0.07f), gold, default, 0.15f);
            // First prize, awarded by himself.
            var prize = k.Pivot(body, "Rosette", new Vector3(0.17f, 0.4f, -0.27f), new Vector3(0, -14, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(prize, new Vector3(0.036f * s, -0.14f, 0.01f), new Vector3(0.06f, 0.17f, 0.02f), Palette.Hex(0xC9303A), new Vector3(0, 0, 13f * s));
            for (int i = 0; i < 8; i++) Lump(k, prize, Quaternion.Euler(0, 0, i * 45f) * new Vector3(0, 0.07f, 0), new Vector3(0.07f, 0.07f, 0.04f), Palette.Hex(0xE0383E));
            k.Can(prize, new Vector3(0, 0, -0.018f), new Vector3(0.115f, 0.012f, 0.115f), Color.white, new Vector3(90, 0, 0));
            k.Box(prize, new Vector3(0, 0, -0.036f), new Vector3(0.022f, 0.07f, 0.014f), Palette.Hex(0xC9303A));

            var line = new[] { new Vector2(0.62f, -1.18f), new Vector2(0.55f, -0.84f), new Vector2(0.47f, -0.46f), new Vector2(0.4f, -0.12f), new Vector2(0.28f, 0.03f) };
            var cloak = f.Hang(body, "Cape", new Vector3(0, 0.63f, 0.04f), 5f, 0.8f, 0.6f);
            k.Custom(cloak, Cloth("GD_BetterCape", line, 36, 10, 0.11f, 0f, 74f, 286f), Vector3.zero, new Vector3(1.02f, 1f, 0.78f), cape);
            k.Custom(cloak, Cloth("GD_BetterLining", line, 36, 10, 0.11f, 0f, 74f, 286f, true), Vector3.zero, new Vector3(1.02f, 1f, 0.78f), capeDark);
            for (int s = -1; s <= 1; s += 2) Lump(k, body, new Vector3(0.22f * s, 0.62f, -0.17f), new Vector3(0.11f, 0.11f, 0.07f), gold, default, 0.1f);

            var head = f.Part(body, "Head", new Vector3(0, 0.87f, -0.02f), new Vector3(-3, 0, -4));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.09f, 0), new Vector3(0.46f, 0.49f, 0.45f), skin);
            // The chin arrives first.
            k.Block(head, new Vector3(0, -0.085f, -0.1f), new Vector3(0.31f, 0.21f, 0.27f), skin, default, 0f, 0.075f);
            k.Box(head, new Vector3(0, -0.15f, -0.236f), new Vector3(0.014f, 0.06f, 0.014f), skinShade);
            k.Custom(head, MouthMesh, new Vector3(0.02f, -0.014f, -0.236f), new Vector3(0.25f, 0.17f, 0.036f), Gum, new Vector3(0, 0, 9));
            k.Custom(head, MouthMesh, new Vector3(0.02f, -0.02f, -0.243f), new Vector3(0.22f, 0.13f, 0.036f), Color.white, new Vector3(0, 0, 9));
            k.Box(head, new Vector3(0.018f, -0.03f, -0.262f), new Vector3(0.18f, 0.014f, 0.014f), skinShade, new Vector3(0, 0, 9));
            for (int i = 0; i < 2; i++) k.Custom(head, ShapeMeshes.Gem, new Vector3(0.105f, -0.03f, -0.285f), i == 0 ? new Vector3(0.035f, 0.17f, 0.02f) : new Vector3(0.17f, 0.035f, 0.02f), Color.white, new Vector3(0, 0, 12), 1.6f);
            Lump(k, head, new Vector3(0, 0.06f, -0.235f), new Vector3(0.09f, 0.11f, 0.1f), skinShade);
            Eyes(f, head, new Vector3(0, 0.125f, -0.185f), 0.1f, 0.14f, 0.14f, gold, new Vector2(-0.06f, 0), 0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Lid(k, head, new Vector3(0.1f * s, 0.125f, -0.182f), 0.14f, skinShade, 12f, -4f);
                k.Box(head, new Vector3(0.105f * s, s < 0 ? 0.215f : 0.25f, -0.205f), new Vector3(0.14f, 0.036f, 0.04f), hair, new Vector3(0, 0, s < 0 ? 8 : 20));
                Between(k, head, LockMesh, new Vector3(0.2f * s, 0.17f, -0.02f), new Vector3(0.27f * s, -0.12f, 0.0f), 0.13f, hair);
            }

            // Visor up, so as not to deprive anybody.
            k.Custom(head, DomeMesh, new Vector3(0, 0.17f, 0.04f), new Vector3(0.55f, 0.54f, 0.54f), armor, new Vector3(12, 0, 0));
            k.Custom(head, BandMesh, new Vector3(0, 0.2f, 0.035f), new Vector3(0.575f, 0.06f, 0.565f), gold, new Vector3(12, 0, 0));
            k.Block(head, new Vector3(0, 0.37f, -0.215f), new Vector3(0.4f, 0.17f, 0.07f), armorLight, new Vector3(58, 0, 0), 0f, 0.024f);
            for (int i = -1; i <= 1; i++) k.Box(head, new Vector3(0.1f * i, 0.385f, -0.245f), new Vector3(0.026f, 0.11f, 0.026f), armorDark, new Vector3(58, 0, 0));
            Between(k, head, LockMesh, new Vector3(-0.02f, 0.265f, -0.235f), new Vector3(0.13f, 0.17f, -0.27f), 0.1f, hair);
            var plume = f.Hang(head, "Plume", new Vector3(0, 0.44f, 0.05f), 6f, 1f, 0.7f);
            for (int i = 0; i < 4; i++)
            {
                k.Custom(plume, HeroShapes.Feather, new Vector3(0.035f * (i - 1.5f), 0, 0), new Vector3(1.05f, 0.56f - i % 2 * 0.1f, 0.62f), i % 2 == 0 ? cape : Palette.Hex(0xC9A2FF), new Vector3(0, 180f + (i - 1.5f) * 26f, 0));
            }

            var hand = Sleeve(f, body, -1, new Vector3(0.38f, 0.56f, 0), 0.5f, 0.19f, SleeveMesh, armor, gold);
            Fist(k, hand, -1, 0.17f, armorLight, armor);
            k.Can(hand, Vector3.zero, new Vector3(0.055f, 0.14f, 0.055f), Leather, new Vector3(90, 0, 0));
            Lump(k, hand, new Vector3(0, 0, 0.17f), Vector3.one * 0.105f, gold, default, 0.1f);
            for (int s = -1; s <= 1; s += 2) Between(k, hand, ClawMesh, new Vector3(0, 0.02f * s, -0.14f), new Vector3(0, 0.22f * s, -0.2f), 0.085f, gold, 0.1f);
            k.Custom(hand, ShapeMeshes.Gem, new Vector3(0, 0, -0.14f), new Vector3(0.1f, 0.11f, 0.1f), Palette.Hex(0xE0383E), default, 0.4f);
            k.Custom(hand, HeroShapes.Plate("GD_BetterSword", new[]
            {
                new Vector2(-0.17f, 0.062f), new Vector2(-0.5f, 0.055f), new Vector2(-0.98f, 0.055f), new Vector2(-1.14f, 0.004f),
                new Vector2(-1.14f, -0.004f), new Vector2(-0.98f, -0.055f), new Vector2(-0.5f, -0.055f), new Vector2(-0.17f, -0.062f),
            }), Vector3.zero, new Vector3(0.036f, 1f, 1f), Palette.Hex(0xEEF1FA), default, 0.2f);
            k.Box(hand, new Vector3(0, 0, -0.56f), new Vector3(0.044f, 0.024f, 0.72f), gold, default, 0.1f);
            rig.weaponTip = k.Pivot(hand, "Tip", new Vector3(0, 0, -1.1f));
            Armed(rig);

            // Where the hero keeps a shield, he keeps a mirror.
            hand = Sleeve(f, body, 1, new Vector3(0.38f, 0.56f, 0), 0.48f, 0.19f, SleeveMesh, armor, gold, new Vector3(58, 0, 24));
            Fist(k, hand, 1, 0.17f, armorLight, armor);
            var glass = k.Pivot(hand, "Shield", new Vector3(0.03f, 0.0f, -0.05f), new Vector3(-64, 22, -14));
            Between(k, glass, DigitMesh, new Vector3(0, 0.14f, 0), new Vector3(0, -0.13f, 0), 0.062f, gold, 0.1f);
            k.Can(glass, new Vector3(0, 0.38f, 0.02f), new Vector3(0.52f, 0.02f, 0.58f), armorDark, new Vector3(90, 0, 0));
            k.Can(glass, new Vector3(0, 0.38f, -0.004f), new Vector3(0.42f, 0.014f, 0.48f), Palette.Hex(0xBFE6FF), new Vector3(90, 0, 0), 0.25f);
            k.Arc(glass, new Vector3(0, 0.38f, 0), new Vector2(0.235f, 0.265f), 0f, 360f, 20, new Vector2(0.055f, 0.062f), gold, default, 0.1f);
            for (int i = 0; i < 2; i++) k.Box(glass, new Vector3(-0.04f + i * 0.1f, 0.4f - i * 0.02f, -0.024f), new Vector3(i == 0 ? 0.05f : 0.022f, 0.3f - i * 0.06f, 0.012f), Color.white, new Vector3(0, 0, -32), 0.5f);
            for (int s = -1; s <= 1; s++) k.Custom(glass, DotMesh, new Vector3(0.1f * s, 0.665f - Mathf.Abs(s) * 0.03f, 0), Vector3.one * (s == 0 ? 0.1f : 0.07f), gold, default, 0.1f);

            Legs(f, 0.15f, 0.22f, c.Tunic, armor, gold, 0.2f, 0.38f, 0.24f);
            rig.hunch = -3f;
            rig.bobSpeed = 1.7f;
            rig.lookAround = 5f;
            return Finish(f, 0.6f, new Vector3(0, 1.15f, 0));
        }
    }
}
