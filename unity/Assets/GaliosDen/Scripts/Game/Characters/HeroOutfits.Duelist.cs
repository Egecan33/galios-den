using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Duelist's outfit: a slim coat, a crest half cape and a low-brimmed hat. The shared parts are in HeroOutfits.cs.</summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Duelist: slim, long coat, crest half cape, narrow rapier, gloves, low-brimmed hat ----------

        private static void Duelist(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var coat = Palette.Hex(0x303463);
            var coatLight = Color.Lerp(coat, Color.white, 0.16f);
            var coatDark = Color.Lerp(coat, Palette.Night, 0.45f);
            var breeches = Color.Lerp(Navy, Color.white, 0.07f);
            var boot = Palette.Hex(0x3A2A26);
            var glove = Palette.Hex(0xE8D3A8);

            // Coat body: narrow waist, a little chest, shirt and cravat in the opening.
            k.Custom(b, BodiceMesh, new Vector3(0, 0.37f, 0), new Vector3(w * 1.06f, 0.76f, d * 1.02f), coat);
            Yoke(f, coat);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.28f, 0.05f), new Vector3(w * 0.9f, 0.38f, d + f.Belly * 1.6f), coat);
            k.Box(b, new Vector3(0, 0.45f, d * 0.47f + f.Belly * 0.3f), new Vector3(0.13f, 0.34f, 0.04f), Ivory);
            k.Cone(b, new Vector3(0, 0.56f, d * 0.52f + 0.02f), new Vector3(0.12f, 0.14f, 0.06f), Ivory, new Vector3(180, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(b, new Vector3(0.09f * s, 0.5f, d * 0.47f + 0.01f), new Vector3(0.07f, 0.26f, 0.03f), coatLight, new Vector3(0, 0, -16f * s));
                for (int i = 0; i < 3; i++)
                {
                    k.Ball(b, new Vector3(0.1f * s, 0.24f + i * 0.09f, d * 0.5f + 0.015f + f.Belly * 0.3f), Vector3.one * 0.035f, Gold, emission: 0.3f);
                }
            }

            Belt(f, LeatherDark, Gold, 0.05f);
            // A popped collar at the back of the neck.
            k.Custom(b, CoatCollar, new Vector3(0, 0.62f, 0.02f), Vector3.one, coatLight);
            k.Custom(b, CoatCollarTrim, new Vector3(0, 0.62f, 0.02f), Vector3.one, Gold, default, 0.1f);

            // Coat skirts: open front flaps and two long tails behind that swing with each step. A worn armor has a skirt of its own.
            k.Layer = HideLayer.Shoulders;
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(b, CoatSkirt(s), new Vector3(0, -0.04f, 0f), new Vector3(w * 1.08f + f.Belly * 0.8f, 0.36f, d * 1.16f + f.Belly * 1.8f), coat);
            }

            var tails = k.Pivot(b, "CoatTails", new Vector3(0, 0.12f, -d * 0.42f));
            float tl = 0.56f * CapeLength(f);
            // One cloth, parted in the middle, dark inside, a gold hem; it flares away from the boots.
            var skirt = new Vector3(w * 1.02f, tl, 0.8f);
            var flare = new Vector3(-5, 0, 0);
            k.Custom(tails, HeroShapes.Cape(true), Vector3.zero, skirt, coat, flare);
            k.Custom(tails, HeroShapes.CapeLining(true), Vector3.zero, skirt, coatDark, flare);
            k.Custom(tails, HeroShapes.CapeHem(true), Vector3.zero, skirt, Gold, flare, 0.1f);
            // Two buttons where the tails are sewn on. They stay when a worn armor hides the rest, so this mesh is never empty.
            k.Layer = 0;
            for (int s = -1; s <= 1; s += 2) k.Ball(tails, new Vector3(0.07f * s, 0.05f, -0.03f), Vector3.one * 0.036f, Gold, emission: 0.2f);
            k.Layer = HideLayer.Shoulders;
            for (int s = -1; s <= 1; s += 2)
            {
                Hem(f, tails, new Vector3(0.12f * s, -tl * 0.95f, -0.05f), 0.2f, new Vector3(-6, 0, -5f * s), coat);
            }

            Sway(f, tails, 2f, 0.4f, 0.7f);
            k.Layer = 0;

            // The half cape in the family's colour, thrown over the off shoulder and hanging down that side of the back,
            // gold along its hem and inner edge, the family mark on it. It stays below the hat brim and clear of the hands.
            var cape = k.Pivot(b, "HalfCape", new Vector3(-0.18f, f.ShoulderY + 0.16f, -0.08f));
            float cl = 0.68f * CapeLength(f);
            float cw = 0.4f * CapeWidth(f);
            var hang = new Vector3(-3, -12, -3);
            var hangTurn = Quaternion.Euler(hang);
            k.Ball(cape, new Vector3(0.0f, -0.02f, 0.05f), new Vector3(0.38f * CapeWidth(f), 0.16f, 0.46f), f.Crest);
            // A fold of the same cloth lies across the top, where it is gathered under the clasp.
            k.Ring(cape, new Vector3(0.0f, -0.05f, 0.04f), new Vector3(0.33f * CapeWidth(f), 0.3f, 0.4f), f.CrestShade, new Vector3(0, 0, 6));
            var panel = new Vector3(0.02f, 0.0f, -0.14f);
            var cloth = new Vector3(cw * 1.22f, cl * 1.02f, 1f);
            k.Custom(cape, HeroShapes.Cape(false), panel, cloth, f.Crest, hang);
            k.Custom(cape, HeroShapes.CapeLining(false), panel, cloth, f.CrestDark, hang);
            if (f.T.Cape != CapeStyle.Tattered && f.T.Cape != CapeStyle.Torn) k.Custom(cape, HeroShapes.CapeHem(false), panel, cloth, Gold, hang, 0.12f);
            Hem(f, cape, panel + hangTurn * new Vector3(0, -cl * 0.99f, HeroShapes.CapeDepth(1f)), cw, hang, f.Crest);
            FamilyMark(f, cape, panel + hangTurn * new Vector3(0, -cl * 0.4f, HeroShapes.CapeDepth(0.4f) - 0.014f), 0.85f);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.06f, -d * 0.34f));
            k.Ball(cape, new Vector3(0.17f, 0.0f, 0.21f), Vector3.one * 0.06f, Gold, emission: 0.3f);
            Sway(f, cape, 2.4f, 0.45f, 0.6f);

            if (!f.HatOff) DuelistHat(f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, coat, f.ArmT);
                k.Ball(arm, new Vector3(0, -0.02f, 0), new Vector3(f.ArmT * 1.42f, f.ArmT * 1.35f, f.ArmT * 1.42f), coat);
                k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.04f, 0), new Vector3(f.ArmT * 1.35f, 0.04f, f.ArmT * 1.35f), Gold, emission: 0.15f);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 2f + 0.0f, 0), new Vector3(f.ArmT * 1.5f, 0.08f, f.ArmT * 1.5f), glove, new Vector3(180, 0, 0));
            }

            f.HandSize = 0.14f;
            Hand(f, f.WeaponHand, glove, 60f);
            Hand(f, f.OffHand, glove);

            // Rapier: a gold cup and ring guard, a long and very narrow blade.
            var rapier = k.Pivot(f.WeaponHand, "Rapier", new Vector3(0, -0.01f, 0), new Vector3(60, 0, 0));
            k.Layer = HideLayer.Weapon;
            k.Can(rapier, new Vector3(0, 0, -0.02f), new Vector3(0.035f, 0.07f, 0.035f), LeatherDark, new Vector3(90, 0, 0));
            k.Ball(rapier, new Vector3(0, 0, -0.11f), Vector3.one * 0.055f, Gold, emission: 0.3f);
            k.Ring(rapier, new Vector3(0.03f, 0, 0.03f), new Vector3(0.15f, 0.5f, 0.19f), Gold, new Vector3(0, 0, 90), 0.25f);
            k.Ball(rapier, new Vector3(0, 0, 0.07f), new Vector3(0.12f, 0.12f, 0.045f), Gold, emission: 0.25f);
            k.Box(rapier, new Vector3(0, 0, 0.08f), new Vector3(0.22f, 0.022f, 0.022f), Gold, emission: 0.25f);
            k.Box(rapier, new Vector3(0, 0, 0.6f), new Vector3(0.022f, 0.018f, 1.02f), Blade, emission: 0.22f);
            k.Cone(rapier, new Vector3(0, 0, 1.13f), new Vector3(0.022f, 0.05f, 0.018f), Blade, new Vector3(90, 0, 0), 0.22f);
            k.Layer = 0;
            f.SparkPivot = k.Pivot(rapier, "Spark", new Vector3(0, 0, 0.5f));
            f.TipPivot = k.Pivot(rapier, "Tip", new Vector3(0, 0, 1.14f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, breeches);
                Boot(f, leg, boot, f.Hip * 0.48f, Gold);
            }

            var rig = f.Rig;
            rig.weaponRest = new Vector3(-58, 0, -6);
            rig.weaponRaised = new Vector3(-40, 0, -55);
            rig.weaponStruck = new Vector3(-92, -24, 4);
            rig.guardWithOffArm = true;
            rig.offArmGuard = new Vector3(-20, 0, -115);
            f.OffArm.localEulerAngles = new Vector3(8, 0, -14);
            f.Moves = HeroMoves.Rapier;
        }

        /// <summary>One front of the coat below the belt: bent round the hip from beside the buttons to the tails, cut away at the front corner.</summary>
        private static Mesh CoatSkirt(int side) => SculptMeshes.Plate(side > 0 ? "GD_HeroCoatSkirt" : "GD_HeroCoatSkirtOff", new[]
        {
            new Vector2(0.64f, -0.5f), new Vector2(0.6f, -0.3f), new Vector2(0.545f, 0.05f), new Vector2(0.485f, 0.5f),
        }, side > 0 ? new[] { new Vector2(-28, 148), new Vector2(-28, 154), new Vector2(-28, 162), new Vector2(-28, 170) }
            : new[] { new Vector2(148, -28), new Vector2(154, -28), new Vector2(162, -28), new Vector2(170, -28) }, 0.045f, 9);

        private static Mesh CoatCollar => HeroShapes.Shell("GD_HeroCoatCollar", new[]
        {
            new Vector2(0.15f, 0f), new Vector2(0.155f, 0.09f), new Vector2(0.19f, 0.17f),
        }, 128f, 0.028f);

        private static Mesh CoatCollarTrim => HeroShapes.Shell("GD_HeroCoatCollarTrim", new[]
        {
            new Vector2(0.19f, 0.162f), new Vector2(0.2f, 0.178f), new Vector2(0.204f, 0.19f),
        }, 127f, 0.034f);

        private static Mesh BrimFlap => HeroShapes.Shell("GD_HeroBrimFlap", new[]
        {
            new Vector2(0.3f, 0.0f), new Vector2(0.325f, 0.05f), new Vector2(0.335f, 0.13f), new Vector2(0.33f, 0.18f),
        }, 46f, 0.024f, 10);

        /// <summary>A felt hat worn low, brim just over the brows, turned up on the off side, gold band and a crest feather.</summary>
        private static void DuelistHat(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var felt = Palette.Hex(0x23273A);
            var hat = k.Pivot(h, "Hat", new Vector3(0, 0.34f, -0.02f), new Vector3(8, 0, 7 + f.T.HatTilt));
            k.Layer = HideLayer.Topper;
            var feltLight = Color.Lerp(felt, Color.white, 0.12f);
            k.Custom(hat, HeroShapes.HatBrim, Vector3.zero, new Vector3(0.82f, 1.15f, 0.76f), felt);
            k.Ring(hat, new Vector3(0, 0.019f, 0), new Vector3(0.78f, 0.09f, 0.72f), Gold, emission: 0.08f);
            k.Custom(hat, HeroShapes.HatCrown, new Vector3(0, 0.01f, -0.01f), new Vector3(0.43f, 0.25f, 0.43f), feltLight);
            k.Can(hat, new Vector3(0, 0.05f, -0.01f), new Vector3(0.442f, 0.03f, 0.442f), Gold, emission: 0.12f);
            // The brim turned up on the off side, cavalier style: a felt flap that follows the crown, pinned with a gold button.
            k.Custom(hat, BrimFlap, new Vector3(-0.07f, 0.0f, -0.01f), Vector3.one, felt, new Vector3(0, 90, 0));
            k.Ball(hat, new Vector3(-0.415f, 0.11f, -0.01f), new Vector3(0.03f, 0.06f, 0.06f), Gold, emission: 0.2f);

            PlumeColors(f, out var fa, out var fb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.35f : 1f;
            var feather = k.Pivot(hat, "Feather", new Vector3(-0.19f, 0.07f, -0.05f), Droop(f, new Vector3(-30, 0, 60)));
            k.Custom(feather, HeroShapes.Feather, Vector3.zero, Vector3.one * 0.62f * big, glow > 0f ? fa : Color.Lerp(f.Crest, Color.white, 0.14f), new Vector3(-16, 0, 10), glow);
            k.Custom(feather, HeroShapes.Feather, new Vector3(0.01f, 0, -0.03f), Vector3.one * 0.42f * big, glow > 0f ? fb : f.CrestShade, new Vector3(-34, 0, -12), glow);
            Sway(f, feather, 4f, 0.6f, 0.7f);
            k.Layer = 0;

            f.HeadTop = 0.54f;
            f.BrimY = 0.34f;
            f.FeatherAt = new Vector3(0.2f, 0.4f, -0.06f);
            f.FeatherEuler = new Vector3(-30, 0, -30);
        }
    }
}
