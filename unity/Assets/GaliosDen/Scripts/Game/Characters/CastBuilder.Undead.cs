using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The restless dead: a zombie and his snail, a baby zombie and her bear, a ghoul held together by plasters, a vampire with a straw.</summary>
    public sealed partial class CastBuilder
    {
        private static readonly Color RotSkin = Palette.Hex(0x8FC473);
        private static readonly Color RotShade = Palette.Hex(0x5F9152);
        private static readonly Color RotBruise = Palette.Hex(0x6E5488);
        private static readonly Color Gum = Palette.Hex(0x4A1626);
        private static readonly Color Linen = Palette.Hex(0xEFE6D0);
        private static readonly Color LinenShade = Palette.Hex(0xC9BB9C);

        private CharacterRig Undead(Transform parent, string variant)
        {
            switch (variant)
            {
                case "bone": return Skeleton(parent);
                case "baby": return BabyZombie(parent);
                case "ghoul": return Ghoul(parent);
                case "vampire": return Vampire(parent);
                default: return Zombie(parent);
            }
        }

        // ---------- Zombie: buried in his good suit, so slow that a snail rides along ----------

        private CharacterRig Zombie(Transform parent)
        {
            var suit = Palette.Hex(0x4F6D8F);
            var suitLight = Palette.Hex(0x7391B4);
            var suitDark = Palette.Hex(0x34485F);
            var tie = Palette.Hex(0xC8435A);
            var nail = Palette.Hex(0xF1E9D2);
            var f = Begin(parent, "Undead");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.03f, 0), new Vector3(0.66f, 0.72f, 0.47f), suit);
            k.Custom(body, BandMesh, new Vector3(0, -0.02f, 0), new Vector3(0.55f, 0.16f, 0.4f), suitDark);
            k.Custom(body, Cloth("GD_ZombieCoat", new[] { new Vector2(0.55f, -0.27f), new Vector2(0.5f, -0.1f), new Vector2(0.44f, 0.08f) }, 24, 5, 0.06f, 0.1f, 16f, 344f),
                Vector3.zero, new Vector3(0.68f, 1f, 0.5f), suit);
            // A shirt front, lapels, and a tie that has come loose.
            k.Block(body, new Vector3(0, 0.34f, -0.2f), new Vector3(0.24f, 0.56f, 0.075f), Linen);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, body, new Vector3(0.085f * s, 0.08f, -0.238f), new Vector3(0.17f * s, 0.6f, -0.2f), Vector3.back, 0.1f, 0.036f, suitLight);
                k.Box(body, new Vector3(0.19f * s, 0.49f, -0.22f), new Vector3(0.1f, 0.05f, 0.036f), suitLight, new Vector3(0, -14f * s, 24f * s));
            }

            Lump(k, body, new Vector3(0.012f, 0.585f, -0.255f), new Vector3(0.085f, 0.07f, 0.06f), tie);
            k.Box(body, new Vector3(0.036f, 0.42f, -0.262f), new Vector3(0.075f, 0.29f, 0.024f), tie, new Vector3(0, 0, 9));
            k.Custom(body, ShapeMeshes.Wedge, new Vector3(0.069f, 0.235f, -0.264f), new Vector3(0.105f, 0.1f, 0.024f), tie, new Vector3(0, 0, 189));
            for (int i = 0; i < 2; i++) k.Box(body, new Vector3(0.024f + i * 0.02f, 0.49f - i * 0.12f, -0.277f), new Vector3(0.08f, 0.026f, 0.012f), Palette.Hex(0xF0C24A), new Vector3(0, 0, 38));
            // A hole in the coat, and the ribs that show through it.
            Lump(k, body, new Vector3(0.215f, 0.18f, -0.135f), new Vector3(0.19f, 0.25f, 0.14f), Palette.Hex(0x2B1A40), new Vector3(0, -34, 0));
            for (int i = 0; i < 3; i++) k.Box(body, new Vector3(0.218f, 0.255f - i * 0.07f, -0.19f), new Vector3(0.17f, 0.034f, 0.034f), Tooth, new Vector3(0, -38, 5));
            Patch(k, body, new Vector3(-0.2f, 0.15f, -0.2f), 0.13f, Palette.Hex(0xD79A3E), Linen, new Vector3(0, 30, -9));
            Lump(k, body, new Vector3(0, 0.69f, 0), new Vector3(0.21f, 0.2f, 0.2f), RotShade);
            k.Custom(body, BandMesh, new Vector3(0, 0.655f, -0.005f), new Vector3(0.3f, 0.075f, 0.28f), Linen, new Vector3(6, 0, 4));

            var head = f.Part(body, "Head", new Vector3(0, 0.86f, -0.02f), new Vector3(0, 0, 6));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.12f, 0), new Vector3(0.52f, 0.48f, 0.49f), RotSkin);
            k.Ball(head, new Vector3(0.01f, -0.06f, -0.06f), new Vector3(0.4f, 0.26f, 0.36f), RotSkin, new Vector3(0, 0, -5));
            // A jaw that hangs, with the three teeth he has left.
            Lump(k, head, new Vector3(0.015f, -0.08f, -0.185f), new Vector3(0.27f, 0.17f, 0.14f), Gum, new Vector3(0, 0, -6));
            Lump(k, head, new Vector3(0.05f, -0.125f, -0.225f), new Vector3(0.14f, 0.055f, 0.08f), Palette.Hex(0xE0708A), new Vector3(0, 0, -6));
            k.Box(head, new Vector3(-0.055f, -0.03f, -0.246f), new Vector3(0.05f, 0.06f, 0.026f), Tooth, new Vector3(0, 0, 4));
            k.Box(head, new Vector3(0.075f, -0.04f, -0.243f), new Vector3(0.042f, 0.045f, 0.026f), Tooth, new Vector3(0, 0, -8));
            k.Box(head, new Vector3(-0.03f, -0.145f, -0.24f), new Vector3(0.045f, 0.05f, 0.026f), Tooth, new Vector3(0, 0, -5));
            Lump(k, head, new Vector3(0, 0.05f, -0.25f), new Vector3(0.09f, 0.075f, 0.08f), RotShade);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, head, new Vector3(0.12f * s, 0.085f, -0.185f), new Vector3(0.21f, 0.15f, 0.1f), RotBruise);
                Lump(k, head, new Vector3(0.26f * s, 0.09f, 0.02f), new Vector3(0.08f, 0.14f, 0.1f), RotShade, new Vector3(0, 0, -10f * s));
            }

            Eyes(f, head, new Vector3(0, 0.13f, -0.205f), 0.12f, 0.2f, 0.15f, Palette.Hex(0xE9C93C), new Vector2(0.06f, -0.08f));
            Lid(k, head, new Vector3(-0.12f, 0.13f, -0.2f), 0.2f, RotShade, 14f, -10f);
            Lid(k, head, new Vector3(0.12f, 0.13f, -0.2f), 0.15f, RotShade, 30f, -14f);
            Stitches(k, head, new Vector3(0.03f, 0.325f, -0.12f), new Vector3(0.2f, 0.25f, -0.13f), new Vector3(0.35f, 0.7f, -0.7f), 4, Palette.Hex(0x35503A), 0.055f);
            for (int i = 0; i < 4; i++)
            {
                Between(k, head, LockMesh, new Vector3(0.05f + i * 0.055f, 0.33f - i * 0.018f, 0.03f), new Vector3(0.05f + i * 0.095f, 0.47f - i * 0.055f, -0.02f + i * 0.02f), 0.085f, Palette.Hex(0x35503A));
            }

            Snail(k, head, new Vector3(-0.1f, 0.335f, -0.04f), new Vector3(-6, 14, 12));

            // One arm reaches out, the other is still thinking about it.
            for (int side = -1; side <= 1; side += 2)
            {
                bool reaches = side > 0;
                var arm = f.Part(body, "Arm", new Vector3(0.36f * side, 0.57f, 0), reaches ? new Vector3(76, 0, -4) : Vector3.zero);
                Between(k, arm, SleeveMesh, new Vector3(0, 0.02f, 0), new Vector3(0, reaches ? -0.22f : -0.3f, 0), 0.25f, suit);
                Tatters(k, arm, reaches ? -0.2f : -0.28f, 0.115f, 0.115f, 6, 0.09f, suit, suitDark, 20f);
                Between(k, arm, LimbMesh, new Vector3(0, -0.16f, 0), new Vector3(0, -0.47f, 0), 0.15f, RotSkin);
                if (reaches) Bandage(k, arm, -0.31f, -0.4f, 0.16f, 3, Linen, LinenShade, side);
                var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.46f, 0), reaches ? new Vector3(-48, 0, 0) : Vector3.zero);
                Hand(k, hand, side, 0.18f, RotSkin, nail, 0.075f, reaches ? 6f : 24f);
                if (reaches) rig.offArm = arm;
                else rig.weaponArm = arm;
            }

            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.72f, -0.05f));
            rig.weaponRest = new Vector3(30, 0, -14);

            // A shoe on one foot; the other shoe stayed in the grave.
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.15f * side, 0.72f, 0));
                float hem = side < 0 ? -0.5f : -0.36f;
                Between(k, leg, SleeveMesh, Vector3.zero, new Vector3(0, hem, 0), 0.27f, suitDark);
                if (side < 0)
                {
                    Boot(k, leg, -0.72f, 0.21f, 0.34f, Palette.Hex(0x5B3A29), Palette.Hex(0x2A1B18), Palette.Hex(0x7A5138), 0.1f);
                    rig.leftLeg = leg;
                }
                else
                {
                    Tatters(k, leg, hem + 0.03f, 0.13f, 0.13f, 7, 0.1f, suitDark, suit, 10f);
                    Between(k, leg, LimbMesh, new Vector3(0, -0.32f, 0), new Vector3(0, -0.66f, 0), 0.16f, RotSkin);
                    BareFoot(k, leg, -0.72f, side, 0.2f, 0.32f, RotSkin, nail);
                    rig.rightLeg = leg;
                }
            }

            rig.hunch = 7f;
            rig.lookAround = 5f;
            rig.bobSpeed = 1.5f;
            return Finish(f, 0.55f, new Vector3(0, 1.2f, 0));
        }

        /// <summary>The passenger: a cream foot, two eyes on stalks and a coral shell.</summary>
        private static void Snail(EnemyKit k, Transform on, Vector3 at, Vector3 euler)
        {
            var snail = k.Pivot(on, "Snail", at, euler);
            var foot = Palette.Hex(0xF7DDA8);
            Lump(k, snail, new Vector3(0, 0.02f, 0), new Vector3(0.29f, 0.07f, 0.11f), foot);
            Between(k, snail, LimbMesh, new Vector3(-0.11f, 0.02f, 0), new Vector3(-0.16f, 0.13f, -0.01f), 0.075f, foot);
            for (int s = -1; s <= 1; s += 2)
            {
                var tip = new Vector3(-0.18f + 0.02f * s, 0.215f, -0.01f + 0.035f * s);
                Between(k, snail, DigitMesh, new Vector3(-0.16f, 0.12f, 0.01f * s), tip, 0.024f, foot);
                k.Custom(snail, DotMesh, tip, Vector3.one * 0.045f, Ink);
            }

            Lump(k, snail, new Vector3(0.035f, 0.135f, 0), new Vector3(0.23f, 0.23f, 0.14f), Palette.Hex(0xF08A5D));
            k.Arc(snail, new Vector3(0.035f, 0.135f, -0.058f), new Vector2(0.068f, 0.068f), -30f, 250f, 8, new Vector2(0.024f, 0.03f), Palette.Hex(0xA8432F));
            k.Custom(snail, DotMesh, new Vector3(0.035f, 0.135f, -0.07f), new Vector3(0.05f, 0.05f, 0.03f), Palette.Hex(0xA8432F));
        }

        // ---------- Baby zombie: all head, one curl, two teeth, a bear dragged by the paw ----------

        private CharacterRig BabyZombie(Transform parent)
        {
            var romper = Palette.Hex(0x6C93C4);
            var romperDark = Palette.Hex(0x4A6C99);
            var nappy = Palette.Hex(0xF3EEE2);
            var gold = Palette.Hex(0xF0B93A);
            var nail = Palette.Hex(0xF1E9D2);
            var f = Begin(parent, "Undead");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.44f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.32f, 0), new Vector3(0.56f, 0.62f, 0.48f), RotSkin);
            k.Custom(body, TorsoMesh, new Vector3(0, 0.02f, 0), new Vector3(0.62f, 0.5f, 0.54f), romper);
            // A nappy that has seen better centuries, held by one huge pin.
            k.Ball(body, new Vector3(0, 0.0f, 0), new Vector3(0.62f, 0.36f, 0.56f), nappy);
            k.Custom(body, BandMesh, new Vector3(0, 0.1f, 0), new Vector3(0.64f, 0.08f, 0.58f), Palette.Hex(0xD9D0BC), new Vector3(3, 0, -4));
            k.Arc(body, new Vector3(0.02f, 0.045f, -0.29f), new Vector2(0.1f, 0.038f), 0f, 360f, 10, new Vector2(0.02f, 0.02f), gold, new Vector3(-6, 0, 12), 0.15f);
            Lump(k, body, new Vector3(0.115f, 0.068f, -0.285f), new Vector3(0.07f, 0.08f, 0.05f), gold, default, 0.15f);
            // Romper straps with a button each, and a dummy on a ribbon.
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, body, new Vector3(0.12f * s, 0.27f, -0.26f), new Vector3(0.17f * s, 0.49f, -0.16f), new Vector3(0, 0.4f, -1f), 0.075f, 0.036f, romperDark);
                Lump(k, body, new Vector3(0.12f * s, 0.29f, -0.285f), new Vector3(0.06f, 0.06f, 0.035f), gold);
            }

            var pink = Palette.Hex(0xF06C8C);
            Strip(k, body, new Vector3(-0.1f, 0.46f, -0.21f), new Vector3(0.0f, 0.3f, -0.29f), Vector3.back, 0.02f, 0.02f, pink);
            k.Custom(body, LumpMesh, new Vector3(0, 0.25f, -0.295f), new Vector3(0.13f, 0.085f, 0.035f), pink);
            Lump(k, body, new Vector3(0, 0.25f, -0.33f), new Vector3(0.06f, 0.06f, 0.06f), Linen);

            var head = f.Part(body, "Head", new Vector3(0, 0.72f, -0.02f), new Vector3(0, 0, -5));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.12f, 0), new Vector3(0.72f, 0.62f, 0.64f), RotSkin);
            k.Ball(head, new Vector3(0, -0.02f, -0.06f), new Vector3(0.6f, 0.36f, 0.5f), RotSkin);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, head, new Vector3(0.36f * s, 0.07f, 0.02f), new Vector3(0.1f, 0.16f, 0.12f), RotShade, new Vector3(0, 0, -12f * s));
                Lump(k, head, new Vector3(0.21f * s, -0.045f, -0.255f), new Vector3(0.13f, 0.085f, 0.06f), Palette.Hex(0xE58AA0), new Vector3(0, -32f * s, 0));
                Lump(k, head, new Vector3(0.145f * s, 0.07f, -0.245f), new Vector3(0.25f, 0.2f, 0.12f), RotBruise);
            }

            Eyes(f, head, new Vector3(0, 0.1f, -0.265f), 0.145f, 0.24f, 0.21f, Palette.Hex(0xE9C93C), new Vector2(0.02f, 0.05f));
            Lid(k, head, new Vector3(-0.145f, 0.1f, -0.26f), 0.24f, RotShade, 34f, 12f);
            Lid(k, head, new Vector3(0.145f, 0.1f, -0.26f), 0.21f, RotShade, 26f, 16f);
            Lump(k, head, new Vector3(0, 0.02f, -0.325f), new Vector3(0.075f, 0.06f, 0.06f), RotShade);
            Lump(k, head, new Vector3(0, -0.075f, -0.27f), new Vector3(0.24f, 0.13f, 0.1f), Gum);
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.034f * s, -0.045f, -0.318f), new Vector3(0.058f, 0.062f, 0.026f), Tooth, new Vector3(0, 0, 4f * s));
            // One proud curl, tied with a bow.
            k.Custom(head, Sweep("GD_BabyCurl", new[]
            {
                new Vector3(0, 0, 0), new Vector3(-0.015f, 0.09f, -0.01f), new Vector3(0.03f, 0.18f, -0.02f), new Vector3(0.12f, 0.2f, -0.035f),
                new Vector3(0.175f, 0.13f, -0.05f), new Vector3(0.14f, 0.06f, -0.06f), new Vector3(0.075f, 0.08f, -0.07f), new Vector3(0.085f, 0.135f, -0.08f),
            }, 0.07f, 0.028f, 7), new Vector3(-0.03f, 0.4f, -0.03f), Vector3.one, Palette.Hex(0x4A2F52));
            for (int s = -1; s <= 1; s += 2) k.Custom(head, LockMesh, new Vector3(-0.03f, 0.435f, -0.045f), new Vector3(0.1f, 0.13f, 0.06f), pink, new Vector3(0, 0, 100f * s + 180f));
            k.Custom(head, DotMesh, new Vector3(-0.03f, 0.435f, -0.07f), Vector3.one * 0.055f, Linen);
            Stitches(k, head, new Vector3(-0.27f, 0.26f, -0.18f), new Vector3(-0.1f, 0.35f, -0.17f), new Vector3(-0.4f, 0.7f, -0.7f), 4, Palette.Hex(0x35503A), 0.06f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.3f * side, 0.42f, 0), side > 0 ? new Vector3(14, 0, 34) : Vector3.zero);
                Between(k, arm, SleeveMesh, new Vector3(0, 0.02f, 0), new Vector3(0, -0.15f, 0), 0.2f, romper);
                Between(k, arm, LimbMesh, new Vector3(0, -0.1f, 0), new Vector3(0, -0.29f, 0), 0.15f, RotSkin);
                var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.28f, 0));
                Hand(k, hand, side, 0.15f, RotSkin, nail, side < 0 ? 0.05f : 0f, side < 0 ? 20f : 60f);
                if (side < 0) rig.weaponArm = arm;
                else rig.offArm = arm;
            }

            rig.weaponRest = new Vector3(62, 0, -24);
            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.46f, -0.04f));
            Bear(k, f.Hang(rig.offArm, "Bear", new Vector3(0.01f, -0.36f, -0.03f), 5f, 0.7f, 0.5f, new Vector3(-14, 0, -30)));

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.15f * side, 0.42f, 0));
                Between(k, leg, LimbMesh, new Vector3(0, 0.02f, 0), new Vector3(0, -0.36f, 0), 0.23f, RotSkin);
                k.Custom(leg, BandMesh, new Vector3(0, -0.12f, 0), new Vector3(0.24f, 0.05f, 0.24f), RotShade);
                BareFoot(k, leg, -0.42f, side, 0.21f, 0.3f, RotSkin, nail);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.lookAround = 9f;
            rig.bobSpeed = 3f;
            return Finish(f, 0.5f, new Vector3(0, 0.95f, 0), 0.86f);
        }

        /// <summary>A bear hung by one paw: button eyes, a sewn belly, stuffing at the ear.</summary>
        private static void Bear(EnemyKit k, Transform paw)
        {
            var fur = Palette.Hex(0xC98A52);
            var furDark = Palette.Hex(0x8F5B35);
            var muzzle = Palette.Hex(0xF0D2A4);
            Between(k, paw, DigitMesh, new Vector3(0, 0.02f, 0), new Vector3(0.05f, -0.12f, 0), 0.085f, fur);
            Lump(k, paw, new Vector3(0.09f, -0.24f, 0), new Vector3(0.19f, 0.22f, 0.16f), fur);
            Lump(k, paw, new Vector3(0.09f, -0.245f, -0.045f), new Vector3(0.13f, 0.15f, 0.1f), muzzle);
            Between(k, paw, DigitMesh, new Vector3(0.16f, -0.19f, 0), new Vector3(0.24f, -0.27f, 0), 0.075f, furDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Between(k, paw, DigitMesh, new Vector3(0.09f + 0.05f * s, -0.31f, 0), new Vector3(0.09f + 0.07f * s, -0.42f, -0.02f), 0.09f, fur);
                Lump(k, paw, new Vector3(0.14f + 0.085f * s, -0.01f, 0.01f), new Vector3(0.085f, 0.085f, 0.05f), furDark);
                k.Custom(paw, DotMesh, new Vector3(0.14f + 0.04f * s, -0.06f, -0.092f), Vector3.one * 0.032f, Ink);
            }

            Lump(k, paw, new Vector3(0.14f, -0.08f, 0), new Vector3(0.21f, 0.19f, 0.18f), fur);
            Lump(k, paw, new Vector3(0.14f, -0.105f, -0.075f), new Vector3(0.105f, 0.08f, 0.07f), muzzle);
            k.Custom(paw, DotMesh, new Vector3(0.14f, -0.09f, -0.112f), new Vector3(0.04f, 0.028f, 0.02f), Ink);
        }

        // ---------- Ghoul: long arms, a mouthful of needles, plasters on everything ----------

        private CharacterRig Ghoul(Transform parent)
        {
            var skin = Palette.Hex(0xA9DEC2);
            var shade = Palette.Hex(0x5F9C8E);
            var back = Palette.Hex(0x2E5A5C);
            var cloth = Palette.Hex(0x3B3049);
            var claw = Palette.Hex(0xF1E9D2);
            var plaster = Palette.Hex(0xF2B28C);
            var f = Begin(parent, "Undead");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0.04f));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.02f, 0), new Vector3(0.6f, 0.68f, 0.44f), skin);
            k.Ball(body, new Vector3(0, 0.45f, 0.1f), new Vector3(0.56f, 0.42f, 0.38f), shade);
            for (int i = 0; i < 5; i++)
            {
                k.Cone(body, new Vector3(0, 0.12f + i * 0.13f, 0.215f + Mathf.Sin(i * 0.8f) * 0.07f), new Vector3(0.11f, 0.15f, 0.09f), back, new Vector3(66 - i * 13, 0, 0));
            }

            // A hollow belly under a ladder of ribs.
            Lump(k, body, new Vector3(0, 0.14f, -0.13f), new Vector3(0.3f, 0.24f, 0.14f), shade);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) Between(k, body, DigitMesh, new Vector3(0.05f * s, 0.47f - i * 0.085f, -0.21f + i * 0.008f), new Vector3(0.23f * s, 0.41f - i * 0.085f, -0.14f), 0.055f, i == 1 ? skin : Palette.Hex(0xDCEBE2));
            }

            Patch(k, body, new Vector3(0.12f, 0.21f, -0.218f), 0.11f, plaster, Linen, new Vector3(0, -18, 35));
            k.Custom(body, BandMesh, new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.085f, 0.45f), Linen, new Vector3(5, 0, 24));
            k.Custom(body, BandMesh, new Vector3(0, 0.33f, 0), new Vector3(0.605f, 0.07f, 0.455f), LinenShade, new Vector3(8, 0, 17));
            k.Custom(body, BandMesh, new Vector3(0, 0.02f, 0), new Vector3(0.54f, 0.1f, 0.42f), Palette.Hex(0x8A6242));
            k.Custom(body, Cloth("GD_GhoulRag", new[] { new Vector2(0.52f, -0.34f), new Vector2(0.5f, -0.14f), new Vector2(0.45f, 0.02f) }, 18, 4, 0.1f, 0.14f), Vector3.zero, new Vector3(0.58f, 1f, 0.46f), cloth);
            k.Ball(body, new Vector3(0.05f, 0.02f, -0.215f), new Vector3(0.1f, 0.1f, 0.05f), Palette.Hex(0x6B4730));

            // The head hangs forward: bat ears, lamps for eyes, a grin from ear to ear.
            var head = f.Part(body, "Head", new Vector3(0, 0.72f, -0.13f), new Vector3(-14, 0, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.12f, 0), new Vector3(0.54f, 0.46f, 0.5f), skin);
            k.Ball(head, new Vector3(0, -0.02f, -0.07f), new Vector3(0.5f, 0.3f, 0.42f), skin);
            k.Ball(head, new Vector3(0, -0.035f, -0.12f), new Vector3(0.42f, 0.2f, 0.35f), Gum);
            for (int i = 0; i < 6; i++)
            {
                float a = -50f + i * 20f;
                var at = Around(a, 0.205f, 0.165f, 0.035f) + new Vector3(0, 0, -0.12f);
                Between(k, head, ClawMesh, at, at + new Vector3(0, -0.085f - (i % 2) * 0.03f, 0), 0.056f, Tooth);
                if (i == 5) continue;
                at = Around(a + 10f, 0.2f, 0.16f, -0.115f) + new Vector3(0, 0, -0.12f);
                Between(k, head, ClawMesh, at, at + new Vector3(0, 0.07f + (i % 2) * 0.025f, 0), 0.052f, Tooth);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                // Ears like sails, one of them nicked, the pink inside turned to the front.
                k.Custom(head, LockMesh, new Vector3(0.22f * s, 0.15f, 0.04f), new Vector3(0.24f, 0.42f, 0.1f), skin, new Vector3(0, 12f * s, 122f * s));
                k.Custom(head, LockMesh, new Vector3(0.235f * s, 0.155f, 0.005f), new Vector3(0.15f, 0.31f, 0.08f), Palette.Hex(0xE08AA8), new Vector3(0, 12f * s, 122f * s));
                Lump(k, head, new Vector3(0.12f * s, 0.13f, -0.205f), new Vector3(0.2f, 0.17f, 0.1f), back);
                k.Block(head, new Vector3(0.12f * s, 0.215f, -0.215f), new Vector3(0.21f, 0.055f, 0.1f), shade, new Vector3(8, 0, 20f * s), 0, 0.018f);
            }

            Lights(f, head, new Vector3(0, 0.125f, -0.25f), 0.115f, new Vector3(0.12f, 0.1f, 0.05f), Palette.Hex(0xFFD84A), 1.5f, 14f);
            for (int s = -1; s <= 1; s += 2) k.Custom(head, DotMesh, new Vector3(0.03f * s, 0.055f, -0.255f), new Vector3(0.035f, 0.05f, 0.03f), back);
            // A plaster on the crown, crossed twice for luck.
            k.Box(head, new Vector3(0.09f, 0.325f, -0.1f), new Vector3(0.2f, 0.07f, 0.024f), plaster, new Vector3(56, 0, 32));
            k.Box(head, new Vector3(0.09f, 0.33f, -0.1f), new Vector3(0.2f, 0.07f, 0.024f), Linen, new Vector3(56, 0, -52));

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.33f * side, 0.55f, 0), side > 0 ? new Vector3(46, 0, 14) : Vector3.zero);
                Lump(k, arm, new Vector3(0, 0, 0), new Vector3(0.22f, 0.2f, 0.2f), shade);
                Between(k, arm, LimbMesh, new Vector3(0, 0.02f, 0), new Vector3(0, -0.33f, 0.03f), 0.15f, skin);
                Lump(k, arm, new Vector3(0, -0.33f, 0.035f), new Vector3(0.14f, 0.14f, 0.15f), shade);
                Between(k, arm, LimbMesh, new Vector3(0, -0.33f, 0.03f), new Vector3(0, -0.63f, -0.03f), 0.135f, skin);
                if (side < 0) Bandage(k, arm, -0.42f, -0.54f, 0.15f, 3, Linen, LinenShade, side);
                else k.Box(arm, new Vector3(0.05f, -0.18f, -0.055f), new Vector3(0.12f, 0.055f, 0.02f), plaster, new Vector3(0, -30, 25));
                var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.62f, -0.03f));
                if (side < 0)
                {
                    Hand(k, hand, side, 0.2f, skin, claw, 0.14f, 20f);
                    rig.weaponArm = arm;
                }
                else
                {
                    // The snack he mends between: a leg bone with a bite out of it.
                    Fist(k, hand, side, 0.18f, skin, shade);
                    Between(k, hand, LimbMesh, new Vector3(0.2f, 0.12f, -0.02f), new Vector3(-0.22f, -0.13f, -0.02f), 0.09f, Tooth);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Lump(k, hand, new Vector3(0.22f, 0.13f + 0.045f * s, -0.02f), new Vector3(0.12f, 0.1f, 0.1f), Tooth, new Vector3(0, 0, 30));
                        Lump(k, hand, new Vector3(-0.24f, -0.14f + 0.04f * s, -0.02f), new Vector3(0.1f, 0.09f, 0.09f), Tooth, new Vector3(0, 0, 30));
                    }

                    Lump(k, hand, new Vector3(0.13f, 0.085f, -0.02f), new Vector3(0.15f, 0.13f, 0.13f), Palette.Hex(0xB54A5C), new Vector3(0, 0, 30));
                    rig.offArm = arm;
                }
            }

            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.98f, -0.1f));
            rig.weaponRest = new Vector3(4, 0, -16);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.15f * side, 0.72f, 0));
                Between(k, leg, LimbMesh, Vector3.zero, new Vector3(0.03f * side, -0.34f, -0.05f), 0.19f, skin);
                Lump(k, leg, new Vector3(0.03f * side, -0.35f, -0.05f), new Vector3(0.16f, 0.15f, 0.16f), shade);
                Between(k, leg, LimbMesh, new Vector3(0.03f * side, -0.34f, -0.05f), new Vector3(0, -0.66f, 0.02f), 0.14f, skin);
                if (side > 0) Bandage(k, leg, -0.47f, -0.57f, 0.16f, 3, Linen, LinenShade, side);
                BareFoot(k, leg, -0.72f, side, 0.21f, 0.36f, skin, claw, 3, 0.06f);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.hunch = 19f;
            rig.lookAround = 8f;
            rig.bobSpeed = 1.9f;
            return Finish(f, 0.58f, new Vector3(0, 1.15f, -0.1f));
        }

        // ---------- Vampire: collar, cape, and a drink with a straw ----------

        private CharacterRig Vampire(Transform parent)
        {
            var skin = Palette.Hex(0xFBF6F4);
            var skinShade = Palette.Hex(0xCFC0D2);
            var black = Palette.Hex(0x241B31);
            var blackLight = Palette.Hex(0x43355A);
            var red = Palette.Hex(0xC9203F);
            var redDark = Palette.Hex(0x7F1330);
            var gold = Palette.Hex(0xE8B23C);
            var f = Begin(parent, "Undead");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Custom(body, TorsoMesh, new Vector3(0, -0.04f, 0), new Vector3(0.58f, 0.74f, 0.42f), black);
            // Waistcoat, shirt front and a jabot with a ruby in it.
            k.Block(body, new Vector3(0, 0.22f, -0.175f), new Vector3(0.27f, 0.44f, 0.08f), red);
            k.Custom(body, ShapeMeshes.Wedge, new Vector3(-0.07f, -0.035f, -0.18f), new Vector3(0.14f, 0.1f, 0.07f), red, new Vector3(0, 0, 180));
            k.Custom(body, ShapeMeshes.Wedge, new Vector3(0.07f, -0.035f, -0.18f), new Vector3(0.14f, 0.1f, 0.07f), red, new Vector3(0, 0, 180));
            for (int i = 0; i < 3; i++) Lump(k, body, new Vector3(0, 0.26f - i * 0.11f, -0.222f), new Vector3(0.045f, 0.045f, 0.03f), gold, default, 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, body, new Vector3(0.115f * s, 0.05f, -0.215f), new Vector3(0.17f * s, 0.58f, -0.19f), Vector3.back, 0.085f, 0.036f, blackLight);
                Lump(k, body, new Vector3(0.24f * s, 0.57f, 0), new Vector3(0.24f, 0.18f, 0.26f), black);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Custom(body, LockMesh, new Vector3(0, 0.62f - i * 0.075f, -0.2f - i * 0.012f), new Vector3(0.23f - i * 0.045f, 0.16f, 0.1f), i == 1 ? LinenShade : Linen);
            }

            k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.6f, -0.262f), new Vector3(0.09f, 0.08f, 0.09f), red, new Vector3(-90, 0, 0), 0.6f);

            // The cape: night outside, red inside, its hem cut like a bat's wing.
            var line = new[] { new Vector2(0.62f, -1.24f), new Vector2(0.56f, -0.9f), new Vector2(0.49f, -0.5f), new Vector2(0.42f, -0.14f), new Vector2(0.3f, 0.02f) };
            var cape = f.Hang(body, "Cape", new Vector3(0, 0.64f, 0.03f), 3.5f, 0.7f, 0.4f);
            var spread = new Vector3(1.02f, 1f, 0.74f);
            k.Custom(cape, Cloth("GD_VampireCape", line, 36, 12, 0.09f, 0.13f, 62f, 298f), Vector3.zero, spread, black);
            k.Custom(cape, Cloth("GD_VampireLining", line, 36, 12, 0.09f, 0.13f, 62f, 298f, true), Vector3.zero, spread, red);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(k, cape, Around(62f * s, 0.62f * 1.02f, 0.62f * 0.74f, -1.18f), Around(62f * s, 0.43f * 1.02f, 0.43f * 0.74f, -0.16f), Around(62f * s, 1f, 1f, 0f), 0.036f, 0.036f, redDark);
            }

            var rise = new[] { new Vector2(0.17f, 0f), new Vector2(0.24f, 0.14f), new Vector2(0.35f, 0.36f) };
            k.Custom(body, Cloth("GD_VampireCollar", rise, 14, 0, 0f, 0f, 48f, 312f), new Vector3(0, 0.58f, 0.02f), Vector3.one, black);
            k.Custom(body, Cloth("GD_VampireCollarIn", rise, 14, 0, 0f, 0f, 48f, 312f, true), new Vector3(0, 0.58f, 0.02f), Vector3.one, red);
            for (int s = -1; s <= 1; s += 2) k.Custom(body, ShapeMeshes.Wedge, Around(56f * s, 0.355f, 0.355f, 0.97f) + new Vector3(0, 0, 0.02f), new Vector3(0.13f, 0.12f, 0.024f), red, new Vector3(-12, -56f * s, 0));

            var head = f.Part(body, "Head", new Vector3(0, 0.86f, -0.02f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0), new Vector3(0.44f, 0.46f, 0.44f), skin);
            Lump(k, head, new Vector3(0, -0.08f, -0.07f), new Vector3(0.27f, 0.22f, 0.28f), skin);
            // Hair like polished leather, drawn to a peak over the brow.
            k.Custom(head, DomeMesh, new Vector3(0, 0.14f, 0.025f), new Vector3(0.49f, 0.46f, 0.5f), black, new Vector3(9, 0, 0));
            k.Custom(head, DomeMesh, new Vector3(0, 0.2f, 0.06f), new Vector3(0.46f, 0.42f, 0.46f), blackLight, new Vector3(24, 0, 0));
            k.Custom(head, ShapeMeshes.Wedge, new Vector3(0, 0.2f, -0.205f), new Vector3(0.17f, 0.12f, 0.035f), black, new Vector3(16, 0, 180));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(head, new Vector3(0.205f * s, 0.06f, -0.075f), new Vector3(0.036f, 0.17f, 0.08f), black);
                k.Custom(head, LockMesh, new Vector3(0.2f * s, 0.05f, 0.0f), new Vector3(0.12f, 0.22f, 0.06f), skinShade, new Vector3(0, 10f * s, 148f * s));
                Lump(k, head, new Vector3(0.095f * s, 0.075f, -0.175f), new Vector3(0.15f, 0.11f, 0.09f), Palette.Hex(0x5E3A66));
                k.Box(head, new Vector3(0.1f * s, 0.155f, -0.205f), new Vector3(0.15f, 0.034f, 0.034f), black, new Vector3(0, 0, 24f * s));
                Between(k, head, ClawMesh, new Vector3(0.05f * s, -0.055f, -0.212f), new Vector3(0.05f * s, -0.135f, -0.222f), 0.036f, Color.white);
            }

            Lights(f, head, new Vector3(0, 0.075f, -0.215f), 0.092f, new Vector3(0.11f, 0.07f, 0.04f), Palette.Hex(0xE0142E), 0.75f, 14f);
            k.Cone(head, new Vector3(0, 0.03f, -0.235f), new Vector3(0.055f, 0.12f, 0.07f), skinShade, new Vector3(-16, 0, 0));
            k.Box(head, new Vector3(0.012f, -0.05f, -0.208f), new Vector3(0.17f, 0.024f, 0.024f), redDark, new Vector3(0, 0, 7));

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = f.Part(body, "Arm", new Vector3(0.33f * side, 0.56f, 0), side > 0 ? new Vector3(72, 0, 16) : Vector3.zero);
                Between(k, arm, SleeveMesh, new Vector3(0, 0.02f, 0), new Vector3(0, -0.42f, 0), 0.19f, black);
                k.Custom(arm, BandMesh, new Vector3(0, -0.4f, 0), new Vector3(0.2f, 0.06f, 0.2f), red);
                k.Custom(arm, CuffMesh, new Vector3(0, -0.45f, 0), new Vector3(0.17f, 0.06f, 0.17f), Linen, new Vector3(180, 0, 0));
                if (side < 0)
                {
                    Hand(k, k.Pivot(arm, "Hand", new Vector3(0, -0.46f, 0)), side, 0.155f, skin, red, 0.1f, 26f);
                    rig.weaponArm = arm;
                }
                else
                {
                    // Held upright whatever the arm does at rest: "just a sip".
                    var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.5f, 0), new Vector3(-72, 0, -10));
                    Fist(k, hand, side, 0.15f, skin, skinShade);
                    k.Can(hand, new Vector3(0, 0.06f, 0), new Vector3(0.034f, 0.11f, 0.034f), gold);
                    k.Custom(hand, CuffMesh, new Vector3(0, 0.255f, 0), new Vector3(0.21f, 0.2f, 0.21f), gold);
                    k.Custom(hand, BandMesh, new Vector3(0, 0.345f, 0), new Vector3(0.225f, 0.045f, 0.225f), Palette.Hex(0xFFD978));
                    k.Custom(hand, DomeMesh, new Vector3(0, 0.335f, 0), new Vector3(0.18f, 0.09f, 0.18f), red, default, 0.5f);
                    k.Custom(hand, Sweep("GD_VampireStraw", new[]
                    {
                        new Vector3(0, 0, 0), new Vector3(-0.02f, 0.16f, 0), new Vector3(-0.05f, 0.22f, -0.01f), new Vector3(-0.17f, 0.26f, -0.02f),
                    }, 0.034f, 0.034f, 6), new Vector3(0.02f, 0.34f, 0), Vector3.one, Linen);
                    rig.offArm = arm;
                }
            }

            rig.weaponTip = k.Pivot(rig.weaponArm, "Tip", new Vector3(0, -0.72f, -0.06f));
            rig.weaponRest = new Vector3(22, 0, -30);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.12f * side, 0.72f, 0));
                Between(k, leg, SleeveMesh, Vector3.zero, new Vector3(0, -0.6f, 0), 0.2f, blackLight);
                Boot(k, leg, -0.72f, 0.17f, 0.36f, Palette.Hex(0x17101F), redDark, Linen, 0.07f);
                Lump(k, leg, new Vector3(0, -0.6f, -0.13f), new Vector3(0.07f, 0.05f, 0.04f), gold);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.hunch = -3f;
            rig.lookAround = 6f;
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.55f, new Vector3(0, 1.2f, 0));
        }
    }
}
