using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Bard's outfit: a wide feathered hat, a sash and a diagonal oud on the back. The shared parts are in HeroOutfits.cs.</summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Bard: wide feathered hat, vest and sash, diagonal oud on the back, short sword ----------

        private static void Bard(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var vest = f.Cloth;
            var shirt = Palette.Hex(0xF1E6CF);
            var hose = Palette.Hex(0x3E3550);

            k.Pill(b, new Vector3(0, 0.22f, 0), new Vector3(w * 0.9f, 0.2f, d * 0.9f), shirt);
            k.Ball(b, new Vector3(0, 0.45f, 0), new Vector3(w * 1.06f, 0.54f, d * 1.04f), vest);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.27f, 0.06f), new Vector3(w * 0.95f, 0.4f, d + f.Belly * 1.6f), vest);
            // The vest's hem over the shirt, and an open shirt collar that stands behind the neck.
            k.Ring(b, new Vector3(0, 0.27f, 0), new Vector3(w * 0.86f + f.Belly * 0.6f, 0.24f, d * 0.86f + f.Belly * 1.2f), Color.Lerp(vest, Palette.Night, 0.35f));
            k.Custom(b, ShirtCollar, new Vector3(0, 0.64f, 0.01f), Vector3.one, shirt);
            float front = d * 0.5f + f.Belly * 0.5f;
            k.Box(b, new Vector3(0, 0.43f, front + 0.01f), new Vector3(0.12f, 0.42f, 0.03f), shirt);
            for (int i = 0; i < 3; i++)
            {
                k.Box(b, new Vector3(0, 0.33f + i * 0.09f, front + 0.03f), new Vector3(0.1f, 0.012f, 0.012f), Palette.Hex(0x3A2A22), new Vector3(0, 0, 25));
                k.Box(b, new Vector3(0, 0.33f + i * 0.09f, front + 0.03f), new Vector3(0.1f, 0.012f, 0.012f), Palette.Hex(0x3A2A22), new Vector3(0, 0, -25));
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Ball(b, new Vector3(0.085f * s, 0.32f + i * 0.09f, front + 0.02f), Vector3.one * 0.032f, Gold, emission: 0.3f);
                }
            }

            // Puffed trunk hose and the sash in the family's colour, knotted on the off hip with tails that swing.
            k.Ball(b, new Vector3(0, 0.03f, 0), new Vector3(w * 1.08f, 0.34f, d * 1.08f), hose);
            k.Ring(b, new Vector3(0, f.BeltY, 0), new Vector3(w * 1.02f + f.Belly * 0.8f, 0.7f, d * 1.02f + f.Belly * 1.6f), f.Crest, new Vector3(0, 0, -5));
            // Wound round twice: the second turn crosses the first.
            k.Ring(b, new Vector3(0, f.BeltY + 0.035f, 0), new Vector3(w * 1.0f + f.Belly * 0.8f, 0.36f, d * 1.0f + f.Belly * 1.6f), f.CrestShade, new Vector3(0, 0, 8));
            k.Ball(b, new Vector3(-w * 0.45f, f.BeltY, 0.08f), Vector3.one * 0.12f, f.Crest);
            var sash = k.Pivot(b, "SashTails", new Vector3(-w * 0.46f, f.BeltY - 0.02f, 0.08f));
            k.Custom(sash, HeroShapes.Cape(false), new Vector3(-0.03f, 0.0f, 0.0f), new Vector3(0.13f, 0.27f, 0.5f), f.Crest, new Vector3(0, 40, -10));
            k.Custom(sash, HeroShapes.Cape(false), new Vector3(0.03f, 0.01f, -0.02f), new Vector3(0.12f, 0.34f, 0.5f), f.CrestShade, new Vector3(0, 30, 8));
            Hem(f, sash, new Vector3(0.01f, -0.28f, 0.01f), 0.12f, Vector3.zero, f.Crest);
            Sway(f, sash, 4f, 0.6f, 0.8f);

            // Strap across the chest for the oud.
            k.Box(b, new Vector3(0, 0.42f, front + 0.04f), new Vector3(0.06f, 0.82f, 0.025f), Leather, new Vector3(0, 0, -36));
            k.Box(b, new Vector3(0, 0.42f, -d * 0.5f - 0.03f), new Vector3(0.06f, 0.82f, 0.025f), Leather, new Vector3(0, 0, 36));

            Oud(f);
            if (!f.HatOff) BardHat(f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                // A full sleeve gathered at the elbow and the wrist.
                k.Ball(arm, new Vector3(0, -0.07f, 0), new Vector3(0.29f, 0.29f, 0.29f), shirt);
                k.Ring(arm, new Vector3(0, -0.2f, 0), new Vector3(0.17f, 0.17f, 0.17f), Color.Lerp(shirt, vest, 0.35f));
                k.Ball(arm, new Vector3(0, -f.ArmLen * 1.45f, 0), new Vector3(f.ArmT * 1.3f, f.ArmLen * 0.95f, f.ArmT * 1.3f), shirt);
                UpperArm(f, arm, shirt, f.ArmT);
                k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.05f, 0), new Vector3(f.ArmT * 1.25f, 0.035f, f.ArmT * 1.25f), vest);
            }

            Hand(f, f.WeaponHand, f.Skin);
            Hand(f, f.OffHand, f.Skin);

            var sword = k.Pivot(f.WeaponHand, "ShortSword", new Vector3(0, -0.01f, 0));
            k.Layer = HideLayer.Weapon;
            k.Can(sword, new Vector3(0, 0, -0.02f), new Vector3(0.045f, 0.07f, 0.045f), Leather, new Vector3(90, 0, 0));
            k.Ball(sword, new Vector3(0, 0, -0.11f), Vector3.one * 0.07f, Gold, emission: 0.25f);
            k.Box(sword, new Vector3(0, 0, 0.08f), new Vector3(0.22f, 0.04f, 0.05f), Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.39f), new Vector3(0.085f, 0.03f, 0.58f), Blade, emission: 0.18f);
            k.Cone(sword, new Vector3(0, 0, 0.73f), new Vector3(0.085f, 0.1f, 0.03f), Blade, new Vector3(90, 0, 0), 0.18f);
            k.Layer = 0;
            f.SparkPivot = k.Pivot(sword, "Spark", new Vector3(0, 0, 0.4f));
            f.TipPivot = k.Pivot(sword, "Tip", new Vector3(0, 0, 0.76f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, hose);
                Boot(f, leg, Palette.Hex(0x6B4A30), f.Hip * 0.32f, Palette.Hex(0x8A6440));
            }

            var rig = f.Rig;
            rig.weaponRest = new Vector3(-20, 0, -10);
            rig.weaponRaised = new Vector3(-120, 0, -48);
            rig.weaponStruck = new Vector3(30, 30, 50);
            rig.guardWithOffArm = true;
            rig.offArmGuard = new Vector3(-55, 20, 20);
            f.Moves = HeroMoves.ShortSword;
        }

        /// <summary>
        /// The oud on the bard's back, soundboard out and slung diagonally,
        /// neck up toward the weapon shoulder and well under the hat brim: a
        /// flattened pear of a body, a short neck, a pegbox bent back and four
        /// narrow strings. It hangs from a mount the Cast clip swings round to
        /// the front; the oud itself sways on the mount.
        /// </summary>
        private static void Oud(Frame f)
        {
            var k = f.Kit;
            var wood = Palette.Hex(0xB06A30);
            var woodDark = Palette.Hex(0x5E3318);
            var board = Palette.Hex(0xE9BE86);
            float d = f.TorsoD;
            f.OudMount = k.Pivot(f.Body, "OudMount", new Vector3(0, 0.38f, 0));
            var oud = k.Pivot(f.OudMount, "Oud", new Vector3(0.03f, 0.1f, -d * 0.5f - 0.15f), new Vector3(0, 180, 38));
            // Built facing +Z in its own frame; the 180 turn points the soundboard away from the back.
            // The pear: a round lower bowl and a smaller upper lobe, flattened front to back.
            k.Ball(oud, new Vector3(0, -0.2f, -0.05f), new Vector3(0.48f, 0.48f, 0.22f), woodDark);
            k.Ball(oud, new Vector3(0, 0.02f, -0.04f), new Vector3(0.32f, 0.36f, 0.18f), woodDark);
            k.Ball(oud, new Vector3(0, -0.2f, -0.015f), new Vector3(0.45f, 0.45f, 0.16f), wood);
            k.Ball(oud, new Vector3(0, 0.02f, -0.01f), new Vector3(0.3f, 0.34f, 0.13f), wood);
            k.Ball(oud, new Vector3(0, -0.2f, 0.01f), new Vector3(0.42f, 0.42f, 0.11f), board);
            k.Ball(oud, new Vector3(0, 0.02f, 0.012f), new Vector3(0.27f, 0.31f, 0.09f), board);
            // The rose and the bridge.
            k.Ring(oud, new Vector3(0, -0.1f, 0.058f), new Vector3(0.13f, 0.3f, 0.13f), woodDark, new Vector3(90, 0, 0));
            k.Can(oud, new Vector3(0, -0.1f, 0.055f), new Vector3(0.1f, 0.01f, 0.1f), Palette.Hex(0x2A1A10), new Vector3(90, 0, 0));
            k.Box(oud, new Vector3(0, -0.33f, 0.06f), new Vector3(0.15f, 0.03f, 0.03f), woodDark);
            // Two small roses beside the bridge and a dark pick guard, as on a real oud.
            for (int s = -1; s <= 1; s += 2) k.Can(oud, new Vector3(0.115f * s, -0.2f, 0.053f), new Vector3(0.045f, 0.008f, 0.045f), woodDark, new Vector3(90, 0, 0));
            // A short neck and the pegbox bent back.
            k.Box(oud, new Vector3(0, 0.27f, 0.015f), new Vector3(0.08f, 0.24f, 0.05f), woodDark);
            k.Box(oud, new Vector3(0, 0.42f, -0.035f), new Vector3(0.09f, 0.14f, 0.05f), wood, new Vector3(-50, 0, 0));
            for (int i = 0; i < 2; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Can(oud, new Vector3(0.06f * s, 0.4f + i * 0.045f, -0.03f - i * 0.05f), new Vector3(0.025f, 0.03f, 0.025f), Ivory, new Vector3(0, 0, 90));
                }
            }

            // Four strings on their own bone: they shimmer, and a crest tassel hangs off the pegbox.
            var strings = k.Pivot(oud, "Strings", new Vector3(0, 0.36f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                k.Box(strings, new Vector3((i - 1.5f) * 0.018f, -0.35f, 0.015f), new Vector3(0.008f, 0.68f, 0.006f), Palette.Hex(0xF4EEDF), emission: 0.4f);
            }

            k.Can(strings, new Vector3(0.0f, 0.02f, -0.07f), new Vector3(0.03f, 0.03f, 0.03f), f.Crest);
            k.Pill(strings, new Vector3(0.02f, -0.08f, -0.08f), new Vector3(0.04f, 0.08f, 0.04f), f.Crest, new Vector3(0, 0, 10));
            Sway(f, oud, 1.5f, 0.4f, 0.35f);
            f.CastPivot = k.Pivot(oud, "Rose", new Vector3(0, -0.1f, 0.1f));
        }

        private static Mesh ShirtCollar => HeroShapes.Shell("GD_HeroShirtCollar", new[]
        {
            new Vector2(0.145f, 0f), new Vector2(0.15f, 0.07f), new Vector2(0.185f, 0.13f),
        }, 125f, 0.025f);

        private static void BardHat(Frame f)
        {
            var k = f.Kit;
            var felt = Palette.Hex(0x6A4530);
            var hat = k.Pivot(f.Head, "Hat", new Vector3(0, 0.37f, -0.04f), new Vector3(-8, 0, -6 - f.T.HatTilt));
            k.Layer = HideLayer.Topper;
            k.Custom(hat, HeroShapes.HatBrim, Vector3.zero, new Vector3(1f, 1.15f, 0.94f), felt);
            k.Ring(hat, new Vector3(0, 0.018f, 0), new Vector3(0.95f, 0.1f, 0.89f), Color.Lerp(felt, Palette.Night, 0.38f));
            k.Custom(hat, HeroShapes.HatCrown, new Vector3(0, 0.01f, 0), new Vector3(0.45f, 0.29f, 0.45f), felt);
            k.Can(hat, new Vector3(0, 0.055f, 0), new Vector3(0.462f, 0.034f, 0.462f), f.Crest);

            PlumeColors(f, out var pa, out var pb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.3f : 1f;
            // Rooted on the weapon side of the crown but curling back over it toward the off side, so it never
            // rises across the enemy in the fight camera; Sleepy's flops backward.
            var plume = k.Pivot(hat, "Plume", new Vector3(0.16f, 0.08f, -0.06f), Droop(f, new Vector3(-70, 0, 12)));
            k.Custom(plume, HeroShapes.Feather, new Vector3(0, 0, 0.01f), Vector3.one * 0.68f * big, glow > 0f ? pa : Color.Lerp(f.Crest, Color.white, 0.12f), new Vector3(-14, 0, 16), glow);
            k.Custom(plume, HeroShapes.Feather, new Vector3(-0.03f, 0, -0.02f), Vector3.one * 0.5f * big, glow > 0f ? pb : f.CrestShade, new Vector3(-26, 0, 40), glow);
            k.Custom(plume, HeroShapes.Feather, new Vector3(0.02f, 0, -0.01f), Vector3.one * 0.36f, Ivory, new Vector3(-20, 0, -10));
            k.Ball(plume, new Vector3(0, 0.01f, 0), new Vector3(0.075f, 0.075f, 0.06f), Gold, emission: 0.2f);
            Sway(f, plume, 4.5f, 0.55f, 0.75f);
            k.Layer = 0;

            f.HeadTop = 0.6f;
            f.BrimY = 0.37f;
            f.FeatherAt = new Vector3(-0.2f, 0.42f, -0.08f);
            f.FeatherEuler = new Vector3(-30, 0, 30);
        }
    }
}
