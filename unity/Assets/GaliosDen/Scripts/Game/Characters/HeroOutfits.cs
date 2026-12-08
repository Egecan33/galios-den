using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The five class outfits. Each one owns the torso, the arms' sleeves,
    /// the weapon, the headgear and whatever hangs off the back, because the
    /// back is what the fight camera sees: a cape and plume, a half cape and
    /// coat tails, a fur mantle, a still, an oud.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Knight: plate, open helmet with a plume, sword and round shield ----------

        private static void Knight(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var cloth = f.Cloth;

            // Skirt and waist under the plate.
            k.Cone(b, new Vector3(0, 0.0f, 0), new Vector3(w * 1.12f, 0.42f, d * 1.14f), cloth);
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.9f, 0.2f, d * 0.9f), cloth);
            // Cuirass with a raised centre ridge, so it reads as plate and not a ball.
            k.Ball(b, new Vector3(0, 0.44f, 0), new Vector3(w * 1.08f, 0.58f, d * 1.1f), Steel);
            k.Ball(b, new Vector3(0, 0.46f, 0.02f), new Vector3(w * 0.5f, 0.56f, d * 1.16f), f.Crest);
            k.Ball(b, new Vector3(0, 0.47f, 0.055f), new Vector3(0.11f, 0.13f, d * 1.12f), Gold, emission: 0.25f);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.27f, 0.05f), new Vector3(w * 0.96f, 0.4f, d + f.Belly * 1.7f), Steel);

            // Belt and a hanging tabard flap in the family colour.
            Belt(f, Leather, Gold, 0.07f);
            k.Box(b, new Vector3(0, -0.06f, d * 0.5f + 0.03f + f.Belly * 0.5f), new Vector3(w * 0.4f, 0.3f, 0.035f), f.Crest, new Vector3(-6, 0, 0));
            k.Box(b, new Vector3(0, -0.21f, d * 0.5f + 0.045f + f.Belly * 0.5f), new Vector3(w * 0.42f, 0.03f, 0.04f), Gold, new Vector3(-6, 0, 0));

            // Gorget and layered pauldrons: the knight's shoulders are its back silhouette.
            k.Can(b, new Vector3(0, f.NeckY - 0.12f, 0), new Vector3(0.32f, 0.05f, 0.3f), SteelDark);
            float sy = f.ShoulderY;
            for (int s = -1; s <= 1; s += 2)
            {
                if (f.NoPauldrons)
                {
                    k.Ball(b, new Vector3((f.ShoulderX - 0.02f) * s, sy + 0.02f, 0), new Vector3(0.24f, 0.18f, 0.3f), f.Cloth);
                    continue;
                }

                k.Ball(b, new Vector3((f.ShoulderX + 0.02f) * s, sy + 0.06f, 0), new Vector3(0.36f, 0.26f, 0.4f), Steel);
                k.Ball(b, new Vector3((f.ShoulderX + 0.05f) * s, sy, 0), new Vector3(0.34f, 0.2f, 0.38f), SteelDark);
                k.Ball(b, new Vector3((f.ShoulderX + 0.02f) * s, sy + 0.14f, 0), new Vector3(0.1f, 0.06f, 0.1f), Gold, emission: 0.2f);
            }

            // Cape in two flaring panels with a crest device on its back.
            var cape = k.Pivot(b, "Cape", new Vector3(0, f.ShoulderY + 0.12f, -d * 0.5f - 0.05f));
            float len = 0.9f * CapeLength(f);
            float cw = 0.32f * CapeWidth(f);
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = new Vector3(-6, 12f * s, -6f * s);
                k.Box(cape, new Vector3((cw * 0.47f) * s, -len * 0.49f, -0.02f), new Vector3(cw, len, 0.045f), f.Crest, turn);
                if (f.T.Cape == CapeStyle.Grand) k.Box(cape, new Vector3((cw * 0.47f) * s, -len * 0.49f, 0.01f), new Vector3(cw * 0.96f, len * 0.98f, 0.02f), Gold, turn, 0.2f);
                var hem = new Vector3((cw * 0.66f) * s, -len * 0.985f, -0.055f);
                k.Box(cape, hem, new Vector3(cw * 1.03f, 0.045f, 0.05f), Gold, turn);
                Hem(f, cape, hem + new Vector3(0, 0.02f, 0), cw, turn, f.Crest);
            }

            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.04f, -d * 0.36f));

            float device = -Mathf.Min(0.36f, len * 0.45f);
            k.Can(cape, new Vector3(0, device, -0.06f), new Vector3(0.26f, 0.012f, 0.26f), Gold, new Vector3(90, 0, 0), 0.15f);
            k.Can(cape, new Vector3(0, device, -0.07f), new Vector3(0.2f, 0.012f, 0.2f), f.CrestDark, new Vector3(90, 0, 0));
            CrestDevice(f, cape, new Vector3(0, device, -0.08f));
            k.Ball(cape, new Vector3(0, 0, 0.02f), new Vector3(0.62f * CapeWidth(f), 0.12f, 0.16f), f.Crest);
            Sway(f, cape, 2.2f, 0.4f, 0.55f);

            Helmet(f);

            // Sword arm: vambrace, couter, gauntlet.
            KnightArm(f, f.WeaponArm);
            Hand(f, f.WeaponHand, SteelDark);
            var sword = f.Kit.Pivot(f.WeaponHand, "Sword", new Vector3(0, -0.01f, 0));
            k.Can(sword, new Vector3(0, 0, -0.02f), new Vector3(0.05f, 0.08f, 0.05f), Leather, new Vector3(90, 0, 0));
            k.Ball(sword, new Vector3(0, 0, -0.12f), Vector3.one * 0.085f, Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.09f), new Vector3(0.34f, 0.055f, 0.06f), Gold, emission: 0.2f);
            for (int s = -1; s <= 1; s += 2) k.Ball(sword, new Vector3(0.17f * s, 0, 0.09f), Vector3.one * 0.065f, Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.56f), new Vector3(0.11f, 0.035f, 0.88f), Steel, emission: 0.18f);
            k.Box(sword, new Vector3(0, 0, 0.52f), new Vector3(0.026f, 0.042f, 0.72f), SteelDark);
            k.Cone(sword, new Vector3(0, 0, 1.06f), new Vector3(0.11f, 0.14f, 0.035f), Steel, new Vector3(90, 0, 0), 0.18f);
            f.SparkPivot = k.Pivot(sword, "Spark", new Vector3(0, 0, 0.55f));
            f.TipPivot = k.Pivot(sword, "Tip", new Vector3(0, 0, 1.1f));

            // Shield arm with a round shield in the family colour, worn facing out and forward.
            KnightArm(f, f.OffArm);
            Hand(f, f.OffHand, SteelDark);
            var shield = k.Pivot(f.OffHand, "Shield", new Vector3(-0.1f, 0.14f, 0.06f), new Vector3(90, -32, 0));
            k.Can(shield, Vector3.zero, new Vector3(0.64f, 0.035f, 0.64f), f.Crest);
            k.Ring(shield, new Vector3(0, 0.01f, 0), new Vector3(0.66f, 0.45f, 0.66f), Gold, emission: 0.15f);
            k.Ball(shield, new Vector3(0, 0.03f, 0), new Vector3(0.16f, 0.09f, 0.16f), Gold, emission: 0.2f);
            k.Box(shield, new Vector3(0, 0.025f, 0), new Vector3(0.07f, 0.02f, 0.52f), Gold, emission: 0.1f);
            k.Box(shield, new Vector3(0, 0.025f, 0), new Vector3(0.52f, 0.02f, 0.07f), Gold, emission: 0.1f);
            k.Can(shield, new Vector3(0, -0.03f, 0), new Vector3(0.6f, 0.02f, 0.6f), Wood);
            k.Box(shield, new Vector3(0, -0.05f, 0), new Vector3(0.1f, 0.03f, 0.36f), Leather);
            f.ShieldPivot = k.Pivot(shield, "Face", new Vector3(0, 0.06f, 0));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, cloth);
                k.Can(leg, new Vector3(0, -f.Hip * 0.62f, 0), new Vector3(f.LegT * 1.22f, 0.13f, f.LegT * 1.22f), Steel);
                k.Ball(leg, new Vector3(0, -f.Hip * 0.42f, 0.04f), new Vector3(f.LegT * 1.15f, 0.12f, f.LegT * 1.0f), SteelDark);
                Boot(f, leg, SteelDark, 0.06f);
            }

            var rig = f.Rig;
            rig.weaponRest = new Vector3(-16, 0, -8);
            rig.weaponRaised = new Vector3(-125, 0, -45);
            rig.weaponStruck = new Vector3(35, 35, 55);
            rig.guardWithOffArm = true;
            rig.offArmGuard = new Vector3(-62, 28, 18);
            f.Moves = HeroMoves.Sword;
            f.Moves.ParryWithShield = true;
        }

        private static void KnightArm(Frame f, Transform arm)
        {
            var k = f.Kit;
            UpperArm(f, arm, f.Cloth, f.ArmT * 0.9f);
            k.Pill(arm, new Vector3(0, -f.ArmLen * 1.35f, 0), new Vector3(f.ArmT * 1.08f, f.ArmLen * 0.55f, f.ArmT * 1.08f), Steel);
            k.Ball(arm, new Vector3(0, -f.ArmLen * 0.95f, 0), Vector3.one * f.ArmT * 1.05f, SteelDark);
            k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.03f, 0), new Vector3(f.ArmT * 1.25f, 0.035f, f.ArmT * 1.25f), SteelDark);
        }

        /// <summary>An open-faced helmet: the face stays visible for the Hall, the dome and plume read from behind.</summary>
        private static void Helmet(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            k.Ball(h, new Vector3(0, 0.25f, -0.07f), new Vector3(0.6f, 0.5f, 0.62f), Steel);
            k.Ring(h, new Vector3(0, 0.27f, -0.02f), new Vector3(0.6f, 0.5f, 0.64f), SteelDark, new Vector3(-6, 0, 0));
            k.Ball(h, new Vector3(0, 0.04f, -0.17f), new Vector3(0.52f, 0.3f, 0.34f), Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(h, new Vector3(0.235f * s, 0.06f, 0.05f), new Vector3(0.06f, 0.22f, 0.17f), Steel, new Vector3(0, 0, 8f * s));
                k.Ball(h, new Vector3(0.26f * s, 0.16f, 0.0f), Vector3.one * 0.06f, Gold, emission: 0.2f);
            }

            k.Box(h, new Vector3(0, 0.5f, -0.07f), new Vector3(0.05f, 0.07f, 0.52f), Gold, emission: 0.15f);
            if (!f.PlumeOff)
            {
                PlumeColors(f, out var a, out var b, out float glow);
                float big = f.T.Cape == CapeStyle.Grand ? 1.4f : 1f;
                var plume = k.Pivot(h, "Plume", new Vector3(0, 0.52f, -0.04f));
                k.Ball(plume, new Vector3(0, 0.07f, -0.02f) * big, new Vector3(0.16f, 0.2f, 0.16f) * big, a, emission: glow);
                k.Ball(plume, new Vector3(0, 0.12f, -0.15f) * big, new Vector3(0.15f, 0.17f, 0.22f) * big, a, new Vector3(-30, 0, 0), glow);
                k.Ball(plume, new Vector3(0, 0.08f, -0.3f) * big, new Vector3(0.13f, 0.14f, 0.2f) * big, a, new Vector3(-55, 0, 0), glow);
                k.Ball(plume, new Vector3(0, -0.01f, -0.41f) * big, new Vector3(0.1f, 0.12f, 0.15f) * big, b, new Vector3(-80, 0, 0), glow);
                Sway(f, plume, 3.5f, 0.55f, 0.6f);
            }

            f.HeadTop = 0.52f;
            f.BrimY = 0.27f;
            f.FeatherAt = new Vector3(-0.27f, 0.32f, -0.08f);
            f.FeatherEuler = new Vector3(-30, 0, 28);
        }

        /// <summary>The plume's colours: the crest, or flame for Ember Blood.</summary>
        private static void PlumeColors(Frame f, out Color a, out Color b, out float glow)
        {
            if (f.T.Tips.HasValue)
            {
                a = Ember;
                b = Flame;
                glow = 1.6f;
                return;
            }

            a = f.Crest;
            b = f.CrestDark;
            glow = 0f;
        }

        /// <summary>The family's device on the cape, the same for every heir of a bloodline: a cross, a chevron, a star or a sun.</summary>
        private static void CrestDevice(Frame f, Transform pivot, Vector3 at)
        {
            var k = f.Kit;
            switch (f.Spec.Look.crestColor % 4)
            {
                case 1:
                    for (int s = -1; s <= 1; s += 2) k.Box(pivot, at + new Vector3(0.035f * s, 0, 0), new Vector3(0.04f, 0.13f, 0.01f), Gold, new Vector3(0, 0, 40f * s), 0.15f);
                    break;
                case 2:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 90f + i * 72f;
                        var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
                        k.Cone(pivot, at + dir * 0.04f, new Vector3(0.04f, 0.06f, 0.01f), Gold, new Vector3(0, 0, a - 90f), 0.15f);
                    }

                    break;
                case 3:
                    k.Can(pivot, at, new Vector3(0.08f, 0.01f, 0.08f), Gold, new Vector3(90, 0, 0), 0.15f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        k.Ball(pivot, at + new Vector3(Mathf.Cos(a) * 0.07f, Mathf.Sin(a) * 0.07f, 0), Vector3.one * 0.025f, Gold, emission: 0.15f);
                    }

                    break;
                default:
                    k.Box(pivot, at, new Vector3(0.05f, 0.14f, 0.01f), Gold, emission: 0.15f);
                    k.Box(pivot, at + new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.04f, 0.01f), Gold, emission: 0.15f);
                    break;
            }
        }

        // ---------- Duelist: slim, long coat, half cape, rapier, gloves, feathered hat ----------

        private static void Duelist(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var coat = f.Cloth;
            var coatLight = Color.Lerp(coat, Color.white, 0.12f);
            var breeches = Palette.Hex(0xB9A887);
            var boot = Palette.Hex(0x2B2026);
            var glove = Palette.Hex(0xE8D3A8);

            // Coat body: narrow waist, a little chest, shirt and cravat in the opening.
            k.Pill(b, new Vector3(0, 0.22f, 0), new Vector3(w * 0.86f, 0.2f, d * 0.86f), coat);
            k.Ball(b, new Vector3(0, 0.46f, 0), new Vector3(w * 1.06f, 0.54f, d * 1.06f), coat);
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
            k.Box(b, new Vector3(0, 0.72f, -0.13f), new Vector3(0.32f, 0.13f, 0.05f), coatLight, new Vector3(-22, 0, 0));

            // Coat skirts: open front flaps and two long tails behind that swing with each step.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(b, new Vector3(0.14f * s, -0.04f, d * 0.4f), new Vector3(0.16f, 0.34f, 0.035f), coat, new Vector3(-4, 14f * s, -6f * s));
                k.Box(b, new Vector3(0.25f * s, -0.04f, 0f), new Vector3(0.035f, 0.34f, 0.3f), coat, new Vector3(0, 0, -6f * s));
            }

            var tails = k.Pivot(b, "CoatTails", new Vector3(0, 0.12f, -d * 0.42f));
            float tl = 0.56f * CapeLength(f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(tails, new Vector3(0.1f * s, -tl * 0.48f, -0.02f), new Vector3(0.2f, tl, 0.035f), coat, new Vector3(-6, 0, -5f * s));
                k.Box(tails, new Vector3(0.12f * s, -tl * 0.96f, -0.05f), new Vector3(0.2f, 0.03f, 0.04f), Gold, new Vector3(-6, 0, -5f * s));
                Hem(f, tails, new Vector3(0.12f * s, -tl * 0.95f, -0.05f), 0.2f, new Vector3(-6, 0, -5f * s), coat);
            }

            Sway(f, tails, 2f, 0.4f, 0.7f);

            // The half cape over the off shoulder.
            var cape = k.Pivot(b, "HalfCape", new Vector3(-0.17f, f.ShoulderY + 0.16f, -0.08f));
            float cl = 0.66f * CapeLength(f);
            float cw = 0.36f * CapeWidth(f);
            k.Ball(cape, new Vector3(0.0f, -0.02f, 0.04f), new Vector3(0.34f * CapeWidth(f), 0.14f, 0.42f), f.Crest);
            k.Box(cape, new Vector3(0.0f, -cl * 0.55f, -0.12f), new Vector3(cw, cl, 0.035f), f.Crest, new Vector3(-8, -14, -4));
            if (f.T.Cape == CapeStyle.Grand) k.Box(cape, new Vector3(0.0f, -cl * 0.55f, -0.09f), new Vector3(cw * 0.95f, cl * 0.97f, 0.02f), Gold, new Vector3(-8, -14, -4), 0.2f);
            k.Box(cape, new Vector3(0.02f, -cl * 1.05f, -0.17f), new Vector3(cw * 1.03f, 0.035f, 0.045f), Gold, new Vector3(-8, -14, -4));
            Hem(f, cape, new Vector3(0.02f, -cl * 1.04f, -0.17f), cw, new Vector3(-8, -14, -4), f.Crest);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.06f, -d * 0.34f));
            k.Ball(cape, new Vector3(0.16f, 0.0f, 0.2f), Vector3.one * 0.06f, Gold, emission: 0.3f);
            Sway(f, cape, 2.4f, 0.45f, 0.6f);

            if (!f.HatOff) DuelistHat(f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, coat, f.ArmT);
                k.Ball(arm, new Vector3(0, -0.03f, 0), Vector3.one * f.ArmT * 1.25f, coat);
                k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.04f, 0), new Vector3(f.ArmT * 1.35f, 0.04f, f.ArmT * 1.35f), coatLight);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 2f + 0.0f, 0), new Vector3(f.ArmT * 1.5f, 0.08f, f.ArmT * 1.5f), glove, new Vector3(180, 0, 0));
            }

            f.HandSize = 0.14f;
            Hand(f, f.WeaponHand, glove);
            Hand(f, f.OffHand, glove);

            // Rapier: swept hilt, long thin blade.
            var rapier = k.Pivot(f.WeaponHand, "Rapier", new Vector3(0, -0.01f, 0), new Vector3(60, 0, 0));
            k.Can(rapier, new Vector3(0, 0, -0.02f), new Vector3(0.035f, 0.07f, 0.035f), LeatherDark, new Vector3(90, 0, 0));
            k.Ball(rapier, new Vector3(0, 0, -0.11f), Vector3.one * 0.06f, Gold, emission: 0.3f);
            k.Ring(rapier, new Vector3(0.03f, 0, 0.03f), new Vector3(0.16f, 0.6f, 0.2f), Gold, new Vector3(0, 0, 90), 0.25f);
            k.Ball(rapier, new Vector3(0, 0, 0.07f), new Vector3(0.12f, 0.12f, 0.04f), Gold, emission: 0.25f);
            k.Box(rapier, new Vector3(0, 0, 0.08f), new Vector3(0.24f, 0.025f, 0.025f), Gold, emission: 0.25f);
            k.Box(rapier, new Vector3(0, 0, 0.62f), new Vector3(0.032f, 0.024f, 1.04f), Steel, emission: 0.22f);
            f.SparkPivot = k.Pivot(rapier, "Spark", new Vector3(0, 0, 0.5f));
            f.TipPivot = k.Pivot(rapier, "Tip", new Vector3(0, 0, 1.14f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, breeches);
                Boot(f, leg, boot, f.Hip * 0.48f, Color.Lerp(boot, Palette.Hex(0x6B4A3A), 0.5f));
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

        private static void DuelistHat(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var felt = Palette.Hex(0x23273A);
            var hat = k.Pivot(h, "Hat", new Vector3(0, 0.37f, -0.03f), new Vector3(-6, 0, 7 + f.T.HatTilt));
            k.Can(hat, Vector3.zero, new Vector3(0.76f, 0.02f, 0.7f), felt);
            k.Ball(hat, new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.34f, 0.42f), felt);
            k.Can(hat, new Vector3(0, 0.04f, 0), new Vector3(0.43f, 0.03f, 0.43f), Gold, emission: 0.2f);
            // The brim turned up on the off side, cavalier style.
            k.Box(hat, new Vector3(-0.3f, 0.09f, 0f), new Vector3(0.02f, 0.18f, 0.44f), felt, new Vector3(0, 0, -18));

            PlumeColors(f, out var fa, out var fb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.4f : 1f;
            var feather = k.Pivot(hat, "Feather", new Vector3(-0.17f, 0.12f, -0.04f));
            k.Ball(feather, new Vector3(0, 0.12f, -0.1f) * big, new Vector3(0.09f, 0.3f, 0.06f) * big, fa, new Vector3(-35, 0, 12), glow);
            k.Ball(feather, new Vector3(0.01f, 0.2f, -0.3f) * big, new Vector3(0.08f, 0.26f, 0.05f) * big, fa, new Vector3(-70, 0, 10), glow);
            k.Ball(feather, new Vector3(0.02f, 0.16f, -0.47f) * big, new Vector3(0.06f, 0.2f, 0.04f) * big, glow > 0f ? fb : Color.Lerp(f.Crest, Color.white, 0.35f), new Vector3(-110, 0, 8), glow);
            Sway(f, feather, 4f, 0.6f, 0.7f);

            f.HeadTop = 0.58f;
            f.BrimY = 0.37f;
            f.FeatherAt = new Vector3(0.2f, 0.42f, -0.06f);
            f.FeatherEuler = new Vector3(-30, 0, -30);
        }

        // ---------- Brute: broad, bare-armed, fur mantle, topknot, war paint, two-handed axe ----------

        private static void Brute(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var skin = f.Skin;
            var pants = Palette.Hex(0x5E4232);
            var fur = Palette.Hex(0x7D6B57);
            var furLight = Palette.Hex(0xA8957A);
            var furDark = Palette.Hex(0x54473A);
            var bracer = Palette.Hex(0x4A3428);

            // A V-shaped bare torso: big chest, narrower waist.
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.8f, 0.22f, d * 0.85f), skin);
            k.Ball(b, new Vector3(0, 0.48f, 0), new Vector3(w * 1.1f, 0.56f, d * 1.02f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(b, new Vector3(0.18f * s, 0.5f, d * 0.3f), new Vector3(0.36f, 0.24f, 0.24f), Color.Lerp(skin, Color.white, 0.05f));
                // War paint: two claw stripes across each side of the chest.
                for (int i = 0; i < 2; i++)
                {
                    k.Box(b, new Vector3(0.18f * s, 0.46f + i * 0.07f, d * 0.42f + 0.02f), new Vector3(0.24f, 0.03f, 0.04f), f.Crest, new Vector3(0, -18f * s, 18f * s));
                }
            }

            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.25f, 0.08f), new Vector3(w * 0.9f, 0.42f, d + f.Belly * 1.5f), skin);
            k.Pill(b, new Vector3(0, 0.03f, 0), new Vector3(w * 0.84f, 0.16f, d * 0.86f), pants);
            Belt(f, LeatherDark, Palette.Hex(0xE8DCC0), 0.1f);
            // Loincloth front and back in the family colour.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(b, new Vector3(0, -0.14f, (d * 0.44f + f.Belly * 0.5f) * s), new Vector3(0.28f, 0.36f, 0.03f), f.Crest, new Vector3(6f * s, 0, 0));
            }

            // Fur mantle: open at the front so the chest shows, heaped on the shoulders and down the back.
            k.Ball(b, new Vector3(0, 0.7f, -d * 0.2f), new Vector3(w * 1.05f, 0.24f, d * 0.75f), fur);
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.PI * (-0.12f + 1.24f * i / 10f);
                var at = new Vector3(Mathf.Cos(a) * w * 0.52f, 0.72f + Mathf.Sin(i * 2.3f) * 0.025f, -Mathf.Sin(a) * d * 0.5f - 0.03f);
                float size = 0.2f + 0.03f * Mathf.Sin(i * 1.7f);
                k.Ball(b, at, new Vector3(size, size * 0.85f, size), i % 2 == 0 ? furLight : fur);
            }

            var pelt = k.Pivot(b, "Pelt", new Vector3(0, f.ShoulderY + 0.14f, -d * 0.5f - 0.02f));
            float pl = CapeLength(f);
            k.Ball(pelt, new Vector3(0, -0.28f * pl, -0.05f), new Vector3(w * 0.9f * CapeWidth(f), 0.62f * pl, 0.2f), fur);
            // Darker stripes across the pelt, so the back reads as a hide and not a blanket.
            for (int i = 0; i < 3; i++)
            {
                k.Ball(pelt, new Vector3(0, (-0.14f - i * 0.15f) * pl, -0.12f), new Vector3(w * (0.72f - i * 0.1f), 0.06f, 0.08f), furDark, new Vector3(0, 0, i % 2 == 0 ? 5 : -5));
            }
            for (int i = -2; i <= 2; i++)
            {
                k.Cone(pelt, new Vector3(i * 0.14f, -0.6f * pl + Mathf.Abs(i) * 0.04f, -0.06f), new Vector3(0.13f, 0.2f, 0.1f),
                    i % 2 == 0 ? furDark : fur, new Vector3(180, 0, 0));
            }

            Hem(f, pelt, new Vector3(0, -0.56f * pl, -0.1f), w * 0.8f, Vector3.zero, fur);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.02f, -d * 0.3f));

            Sway(f, pelt, 1.8f, 0.35f, 0.4f);

            // Topknot on every brute, whatever else the hair does.
            var h = f.Head;
            var knot = k.Pivot(h, "Topknot", new Vector3(0, 0.42f, -0.05f));
            k.Ball(knot, new Vector3(0, 0.04f, 0), new Vector3(0.17f, 0.17f, 0.17f), f.Hair);
            k.Can(knot, new Vector3(0, -0.04f, 0), new Vector3(0.11f, 0.025f, 0.11f), f.Crest);
            k.Pill(knot, new Vector3(0, 0.08f, -0.13f), new Vector3(0.08f, 0.1f, 0.08f), f.Hair, new Vector3(-70, 0, 0));
            Sway(f, knot, 3f, 0.5f, 0.5f);
            // Heavy brow ridge and face paint: two claw stripes down each cheek.
            k.Box(h, new Vector3(0, 0.2f, 0.2f), new Vector3(0.34f, 0.05f, 0.08f), f.SkinShade);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    k.Box(h, new Vector3((0.115f + i * 0.045f) * s, 0.04f, 0.205f - i * 0.02f), new Vector3(0.026f, 0.1f, 0.03f), f.Crest,
                        new Vector3(0, 22f * s, -14f * s));
                }
            }
            f.HeadTop = 0.5f;
            f.FeatherAt = new Vector3(-0.1f, 0.46f, -0.06f);
            f.FeatherEuler = new Vector3(-25, 0, 30);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, skin, f.ArmT);
                k.Ball(arm, new Vector3(0, -0.02f, 0), Vector3.one * f.ArmT * 1.35f, skin);
                k.Can(arm, new Vector3(0, -f.ArmLen * 0.55f, 0), new Vector3(f.ArmT * 1.03f, 0.022f, f.ArmT * 1.03f), f.Crest);
                k.Can(arm, new Vector3(0, -f.ArmLen * 1.62f, 0), new Vector3(f.ArmT * 1.18f, 0.1f, f.ArmT * 1.18f), bracer);
                for (int i = -1; i <= 1; i += 2)
                {
                    k.Ball(arm, new Vector3(0.12f * i, -f.ArmLen * 1.62f, 0), Vector3.one * 0.045f, Steel);
                }
            }

            f.HandSize = 0.21f;
            Hand(f, f.WeaponHand, skin);
            Hand(f, f.OffHand, skin);

            // Two-handed axe: the haft continues the arm, so a raised arm lifts it high and a chop brings it down.
            var axe = k.Pivot(f.WeaponHand, "Axe", new Vector3(0.02f, 0, 0), new Vector3(90, 0, 0));
            k.Can(axe, new Vector3(0, 0, 0.46f), new Vector3(0.075f, 0.52f, 0.075f), Wood, new Vector3(90, 0, 0));
            k.Ball(axe, new Vector3(0, 0, -0.04f), Vector3.one * 0.1f, LeatherDark);
            for (int i = 0; i < 3; i++) k.Ring(axe, new Vector3(0, 0, 0.08f + i * 0.06f), new Vector3(0.1f, 0.4f, 0.1f), LeatherDark, new Vector3(90, 0, 0));
            k.Box(axe, new Vector3(0, 0, 0.92f), new Vector3(0.1f, 0.16f, 0.2f), SteelDark);
            for (int s = -1; s <= 1; s += 2)
            {
                // A double bit: each blade a flattened half-moon flaring away from the haft.
                k.Ball(axe, new Vector3(0, 0.2f * s, 0.92f), new Vector3(0.05f, 0.34f, 0.42f), SteelDark);
                k.Ball(axe, new Vector3(0, 0.3f * s, 0.92f), new Vector3(0.055f, 0.16f, 0.44f), Steel, emission: 0.15f);
            }

            k.Cone(axe, new Vector3(0, 0, 1.08f), new Vector3(0.08f, 0.14f, 0.08f), SteelDark, new Vector3(90, 0, 0));
            f.SparkPivot = k.Pivot(axe, "Spark", new Vector3(0, 0, 0.6f));
            f.TipPivot = k.Pivot(axe, "Tip", new Vector3(0, 0.36f, 0.92f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, pants);
                k.Ball(leg, new Vector3(0, -f.Hip + 0.2f, 0), new Vector3(f.LegT * 1.45f, 0.14f, f.LegT * 1.45f), furLight);
                Boot(f, leg, bracer, 0.04f);
            }

            var rig = f.Rig;
            // The axe continues the arm: resting head-down in front, raised straight overhead, chopping forward.
            rig.weaponRest = new Vector3(-32, 0, -14);
            rig.weaponRaised = new Vector3(-190, 0, -8);
            rig.weaponStruck = new Vector3(-55, 0, 4);
            rig.guardWithOffArm = true;
            rig.offArmGuard = new Vector3(-70, -20, 25);
            f.OffArm.localEulerAngles = new Vector3(-12, 0, -10);
            f.Moves = HeroMoves.Axe;
        }

        // ---------- Alchemist: robe, apron, goggles, flask bandolier, backpack still, short staff ----------

        private static void Alchemist(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var robe = f.Cloth;
            var robeDark = Color.Lerp(robe, Palette.Night, 0.35f);
            var apron = Palette.Hex(0xA8743F);
            var apronDark = Palette.Hex(0x7E5530);
            var copper = Palette.Hex(0xC8743A);
            var brass = Palette.Hex(0xD9A441);

            // Robe: a soft torso and a long flared skirt with the family colour at the hem.
            k.Pill(b, new Vector3(0, 0.24f, 0), new Vector3(w * 0.9f, 0.22f, d * 0.9f), robe);
            k.Ball(b, new Vector3(0, 0.46f, 0), new Vector3(w * 1.04f, 0.52f, d * 1.02f), robe);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.26f, 0.06f), new Vector3(w * 0.95f, 0.42f, d + f.Belly * 1.6f), robe);
            k.Cone(b, new Vector3(0, -0.06f, 0), new Vector3(w * 1.5f, 0.78f, d * 1.62f), robe);
            k.Ring(b, new Vector3(0, -0.44f, 0), new Vector3(w * 1.47f, 0.3f, d * 1.6f), f.Crest);
            Hem(f, b, new Vector3(0, -0.42f, -d * 0.8f), w * 0.9f, new Vector3(0, 180, 0), robe);

            // Leather apron over the front, tied at the back.
            float front = d * 0.5f + f.Belly;
            k.Box(b, new Vector3(0, 0.46f, front + 0.005f), new Vector3(0.3f, 0.24f, 0.03f), apron);
            k.Box(b, new Vector3(0, -0.02f, front + 0.06f), new Vector3(0.42f, 0.78f, 0.03f), apron, new Vector3(-10, 0, 0));
            k.Box(b, new Vector3(0, 0.02f, front + 0.09f), new Vector3(0.2f, 0.11f, 0.02f), apronDark, new Vector3(-10, 0, 0));
            k.Box(b, new Vector3(0, -0.4f, front + 0.13f), new Vector3(0.43f, 0.03f, 0.035f), apronDark, new Vector3(-10, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(b, new Vector3(0.11f * s, 0.64f, 0.12f), new Vector3(0.03f, 0.2f, 0.03f), apronDark, new Vector3(-30, 0, 18f * s));
            }

            Belt(f, apronDark, brass, 0.05f);
            k.Ball(b, new Vector3(0, f.BeltY, -f.BeltRz - 0.02f), new Vector3(0.12f, 0.08f, 0.06f), apron);

            // Bandolier from the weapon shoulder to the off hip, with flasks that sway on their own.
            const float strapTilt = 38f;
            var dir = new Vector3(-Mathf.Sin(strapTilt * Mathf.Deg2Rad), Mathf.Cos(strapTilt * Mathf.Deg2Rad), 0);
            float strapZ = d * 0.5f + 0.04f + f.Belly * 0.6f;
            k.Box(b, new Vector3(0, 0.4f, strapZ), new Vector3(0.08f, 0.86f, 0.03f), LeatherDark, new Vector3(0, 0, strapTilt));
            k.Box(b, new Vector3(0, 0.4f, -d * 0.5f - 0.03f), new Vector3(0.08f, 0.86f, 0.03f), LeatherDark, new Vector3(0, 0, -strapTilt));
            Color[] potions = { Palette.Health, Palette.Good, Palette.Hex(0x5CC8FF), Palette.Rage };
            // All four flasks hang from one bone, so the bandolier is one mesh that jiggles as one.
            var bandolier = k.Pivot(b, "Bandolier", new Vector3(0, 0.4f, strapZ + 0.03f));
            for (int i = 0; i < potions.Length; i++)
            {
                float t = -0.24f + i * 0.16f;
                var at = dir * t;
                k.Can(bandolier, at + new Vector3(0, 0.0f, 0), new Vector3(0.03f, 0.03f, 0.03f), Ivory);
                k.Can(bandolier, at + new Vector3(0, -0.04f, 0.01f), new Vector3(0.035f, 0.025f, 0.035f), Palette.Hex(0xBFE8F2));
                k.Ball(bandolier, at + new Vector3(0, -0.1f, 0.02f), new Vector3(0.09f, 0.1f, 0.08f), potions[i], emission: 0.55f);
                k.Ball(bandolier, at + new Vector3(0.018f, -0.08f, 0.055f), new Vector3(0.02f, 0.03f, 0.01f), Color.white, emission: 1.5f);
            }

            Sway(f, bandolier, 3f, 0.8f, 0.9f);

            // Backpack with a little copper still that puffs now and then.
            float back = -d * 0.5f - 0.15f;
            k.Box(b, new Vector3(0, 0.4f, back), new Vector3(0.44f, 0.48f, 0.26f), Palette.Hex(0x7A5232));
            k.Box(b, new Vector3(0, 0.6f, back - 0.02f), new Vector3(0.46f, 0.1f, 0.28f), Palette.Hex(0x5E3E25));
            k.Box(b, new Vector3(0, 0.42f, back - 0.14f), new Vector3(0.26f, 0.18f, 0.04f), Palette.Hex(0x5E3E25));
            k.Ball(b, new Vector3(0, 0.42f, back - 0.16f), Vector3.one * 0.05f, brass, emission: 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(b, new Vector3(0.25f * s, 0.34f, back), new Vector3(0.1f, 0.2f, 0.16f), Palette.Hex(0x6B4A2C));
            }

            k.Ball(b, new Vector3(0, 0.82f, back), new Vector3(0.3f, 0.28f, 0.3f), copper, emission: 0.08f);
            k.Ring(b, new Vector3(0, 0.79f, back), new Vector3(0.3f, 0.3f, 0.3f), brass);
            k.Cone(b, new Vector3(0, 1.0f, back), new Vector3(0.17f, 0.14f, 0.17f), copper);
            k.Can(b, new Vector3(0, 1.1f, back), new Vector3(0.05f, 0.06f, 0.05f), copper);
            k.Can(b, new Vector3(0.12f, 1.14f, back), new Vector3(0.04f, 0.13f, 0.04f), copper, new Vector3(0, 0, -70));
            k.Ring(b, new Vector3(0.27f, 0.96f, back), new Vector3(0.16f, 0.6f, 0.16f), brass);
            k.Ring(b, new Vector3(0.27f, 0.9f, back), new Vector3(0.16f, 0.6f, 0.16f), brass);
            k.Ball(b, new Vector3(0.27f, 0.8f, back), new Vector3(0.1f, 0.11f, 0.1f), Palette.Good, emission: 0.9f);
            f.StillTop = new Vector3(0, 1.17f, back);

            // Goggles pushed up on the forehead, over the hair.
            var h = f.Head;
            k.Ring(h, new Vector3(0, 0.27f, -0.02f), new Vector3(0.56f, 0.35f, 0.56f), LeatherDark, new Vector3(-14, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(h, new Vector3(0.085f * s, 0.32f, 0.215f), new Vector3(0.13f, 0.035f, 0.13f), brass, new Vector3(68, 0, 0), 0.2f);
                k.Can(h, new Vector3(0.085f * s, 0.333f, 0.245f), new Vector3(0.1f, 0.01f, 0.1f), Palette.Hex(0x9FF0FF), new Vector3(68, 0, 0), 0.8f);
            }

            f.HeadTop = 0.44f;
            f.FeatherAt = new Vector3(-0.22f, 0.33f, -0.05f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, robe, f.ArmT * 1.05f);
                k.Ball(arm, new Vector3(0, -0.02f, 0), Vector3.one * f.ArmT * 1.3f, robe);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 1.8f, 0), new Vector3(f.ArmT * 1.9f, 0.18f, f.ArmT * 1.9f), robe);
                k.Ring(arm, new Vector3(0, -f.ArmLen * 1.8f - 0.08f, 0), new Vector3(f.ArmT * 1.85f, 0.25f, f.ArmT * 1.85f), f.Crest);
            }

            Hand(f, f.WeaponHand, f.Skin);
            Hand(f, f.OffHand, f.Skin);

            // A short staff with a glowing flask in a brass claw.
            var staff = k.Pivot(f.WeaponHand, "Staff", new Vector3(0.03f, 0, 0.02f), new Vector3(90, 0, 0));
            k.Can(staff, new Vector3(0, 0, 0.4f), new Vector3(0.055f, 0.46f, 0.055f), Wood, new Vector3(90, 0, 0));
            k.Ring(staff, new Vector3(0, 0, 0.84f), new Vector3(0.12f, 0.5f, 0.12f), brass, new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                var claw = Quaternion.Euler(0, 0, i * 120f) * new Vector3(0.06f, 0, 0);
                k.Cone(staff, new Vector3(claw.x, claw.y, 0.98f), new Vector3(0.04f, 0.14f, 0.04f), brass, new Vector3(90, 0, 0));
            }

            k.Ball(staff, new Vector3(0, 0, 0.98f), new Vector3(0.13f, 0.13f, 0.15f), Palette.Good, emission: 1.2f);
            k.Can(staff, new Vector3(0, 0, -0.05f), new Vector3(0.07f, 0.03f, 0.07f), brass, new Vector3(90, 0, 0));
            f.SparkPivot = k.Pivot(staff, "Spark", new Vector3(0, 0, 0.5f));
            f.TipPivot = k.Pivot(staff, "Tip", new Vector3(0, 0, 0.98f));

            // A flask ready in the off hand.
            k.Ball(f.OffHand, new Vector3(0, -0.07f, 0.05f), new Vector3(0.1f, 0.12f, 0.1f), Palette.Health, emission: 0.6f);
            k.Can(f.OffHand, new Vector3(0, 0.0f, 0.05f), new Vector3(0.035f, 0.03f, 0.035f), Ivory);
            f.ThrowPivot = k.Pivot(f.OffHand, "Throw", new Vector3(0, -0.07f, 0.05f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, robeDark);
                Boot(f, leg, Palette.Hex(0x5B3A29), 0.08f);
            }

            var rig = f.Rig;
            rig.weaponRest = new Vector3(-28, 0, -8);
            rig.weaponRaised = new Vector3(-150, 0, -25);
            rig.weaponStruck = new Vector3(-60, 20, 25);
            rig.guardWithOffArm = true;
            rig.offArmGuard = new Vector3(-80, 0, 10);
            f.Moves = HeroMoves.Staff;
        }

        // ---------- Bard: wide feathered hat, vest and sash, oud on the back, short sword ----------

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

            // Puffed trunk hose and the sash, knotted on the off hip with tails that swing.
            k.Ball(b, new Vector3(0, 0.03f, 0), new Vector3(w * 1.08f, 0.34f, d * 1.08f), hose);
            k.Ring(b, new Vector3(0, f.BeltY, 0), new Vector3(w * 1.02f + f.Belly * 0.8f, 0.7f, d * 1.02f + f.Belly * 1.6f), f.Crest, new Vector3(0, 0, -5));
            k.Ball(b, new Vector3(-w * 0.45f, f.BeltY, 0.08f), Vector3.one * 0.12f, f.Crest);
            var sash = k.Pivot(b, "SashTails", new Vector3(-w * 0.46f, f.BeltY - 0.02f, 0.08f));
            k.Pill(sash, new Vector3(-0.02f, -0.12f, 0.0f), new Vector3(0.07f, 0.11f, 0.04f), f.Crest, new Vector3(0, 0, -10));
            k.Pill(sash, new Vector3(0.04f, -0.16f, 0.02f), new Vector3(0.07f, 0.13f, 0.04f), f.CrestDark, new Vector3(0, 0, 8));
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
                k.Ball(arm, new Vector3(0, -0.06f, 0), new Vector3(0.27f, 0.26f, 0.27f), shirt);
                UpperArm(f, arm, shirt, f.ArmT);
                k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.05f, 0), new Vector3(f.ArmT * 1.25f, 0.035f, f.ArmT * 1.25f), vest);
            }

            Hand(f, f.WeaponHand, f.Skin);
            Hand(f, f.OffHand, f.Skin);

            var sword = k.Pivot(f.WeaponHand, "ShortSword", new Vector3(0, -0.01f, 0));
            k.Can(sword, new Vector3(0, 0, -0.02f), new Vector3(0.045f, 0.07f, 0.045f), Leather, new Vector3(90, 0, 0));
            k.Ball(sword, new Vector3(0, 0, -0.11f), Vector3.one * 0.07f, Gold, emission: 0.25f);
            k.Box(sword, new Vector3(0, 0, 0.08f), new Vector3(0.22f, 0.04f, 0.05f), Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.39f), new Vector3(0.085f, 0.03f, 0.58f), Steel, emission: 0.18f);
            k.Cone(sword, new Vector3(0, 0, 0.73f), new Vector3(0.085f, 0.1f, 0.03f), Steel, new Vector3(90, 0, 0), 0.18f);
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
        /// The oud on the bard's back, soundboard out so the camera sees the
        /// rose and strings. It hangs from a mount the Cast clip swings round
        /// to the front; the oud itself sways on the mount.
        /// </summary>
        private static void Oud(Frame f)
        {
            var k = f.Kit;
            var wood = Palette.Hex(0xB87336);
            var woodDark = Palette.Hex(0x6E3F1E);
            float d = f.TorsoD;
            f.OudMount = k.Pivot(f.Body, "OudMount", new Vector3(0, 0.38f, 0));
            var oud = k.Pivot(f.OudMount, "Oud", new Vector3(0.04f, 0.2f, -d * 0.5f - 0.17f), new Vector3(0, 180, 24));
            // Built facing +Z in its own frame; the 180 turn points the soundboard away from the back.
            k.Ball(oud, new Vector3(0, -0.2f, -0.05f), new Vector3(0.5f, 0.6f, 0.24f), woodDark);
            k.Ball(oud, new Vector3(0, -0.2f, -0.02f), new Vector3(0.48f, 0.58f, 0.2f), wood);
            k.Ball(oud, new Vector3(0, -0.2f, 0.0f), new Vector3(0.46f, 0.56f, 0.16f), Palette.Hex(0xE0B07A));
            k.Ring(oud, new Vector3(0, -0.14f, 0.075f), new Vector3(0.14f, 0.3f, 0.14f), woodDark, new Vector3(90, 0, 0));
            k.Can(oud, new Vector3(0, -0.14f, 0.072f), new Vector3(0.11f, 0.01f, 0.11f), Palette.Hex(0x2A1A10), new Vector3(90, 0, 0));
            k.Box(oud, new Vector3(0, -0.36f, 0.075f), new Vector3(0.18f, 0.035f, 0.03f), woodDark);
            k.Box(oud, new Vector3(0, 0.22f, 0.02f), new Vector3(0.09f, 0.42f, 0.05f), woodDark);
            k.Box(oud, new Vector3(0, 0.46f, -0.04f), new Vector3(0.1f, 0.18f, 0.05f), wood, new Vector3(-55, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Can(oud, new Vector3(0.07f * s, 0.43f + i * 0.04f, -0.05f - i * 0.045f), new Vector3(0.025f, 0.03f, 0.025f), Ivory, new Vector3(0, 0, 90));
                }
            }

            // Strings on their own bone: they shimmer, and a crest tassel hangs off the pegbox.
            var strings = k.Pivot(oud, "Strings", new Vector3(0, 0.4f, 0.06f));
            for (int i = -2; i <= 2; i++)
            {
                k.Box(strings, new Vector3(i * 0.016f, -0.38f, 0.035f), new Vector3(0.006f, 0.76f, 0.006f), Palette.Hex(0xF4EEDF), emission: 0.4f);
            }

            k.Can(strings, new Vector3(0.0f, -0.02f, -0.06f), new Vector3(0.03f, 0.03f, 0.03f), f.Crest);
            k.Pill(strings, new Vector3(0.02f, -0.12f, -0.07f), new Vector3(0.04f, 0.08f, 0.04f), f.Crest, new Vector3(0, 0, 10));
            Sway(f, oud, 1.5f, 0.4f, 0.35f);
            f.CastPivot = k.Pivot(oud, "Rose", new Vector3(0, -0.14f, 0.1f));
        }

        private static void BardHat(Frame f)
        {
            var k = f.Kit;
            var felt = Palette.Hex(0x6A4530);
            var hat = k.Pivot(f.Head, "Hat", new Vector3(0, 0.37f, -0.04f), new Vector3(-8, 0, -6 - f.T.HatTilt));
            k.Can(hat, Vector3.zero, new Vector3(0.96f, 0.022f, 0.9f), felt);
            k.Ring(hat, new Vector3(0, 0.005f, 0), new Vector3(0.95f, 0.18f, 0.89f), Color.Lerp(felt, Palette.Night, 0.3f));
            k.Ball(hat, new Vector3(0, 0.11f, 0), new Vector3(0.44f, 0.34f, 0.44f), felt);
            k.Can(hat, new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.035f, 0.45f), f.Crest);

            PlumeColors(f, out var pa, out var pb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.4f : 1f;
            var plume = k.Pivot(hat, "Plume", new Vector3(0.18f, 0.12f, -0.06f));
            k.Ball(plume, new Vector3(0.04f, 0.14f, -0.08f) * big, new Vector3(0.12f, 0.36f, 0.07f) * big, pa, new Vector3(-28, 0, -22), glow);
            k.Ball(plume, new Vector3(0.1f, 0.26f, -0.26f) * big, new Vector3(0.1f, 0.32f, 0.06f) * big, pa, new Vector3(-62, 0, -26), glow);
            k.Ball(plume, new Vector3(0.14f, 0.24f, -0.46f) * big, new Vector3(0.08f, 0.26f, 0.05f) * big, glow > 0f ? pb : Color.Lerp(f.Crest, Color.white, 0.35f), new Vector3(-100, 0, -24), glow);
            k.Ball(plume, new Vector3(-0.04f, 0.1f, -0.1f), new Vector3(0.07f, 0.26f, 0.05f), Ivory, new Vector3(-40, 0, 10));
            Sway(f, plume, 4.5f, 0.55f, 0.75f);

            f.HeadTop = 0.6f;
            f.BrimY = 0.37f;
            f.FeatherAt = new Vector3(-0.2f, 0.42f, -0.08f);
            f.FeatherEuler = new Vector3(-30, 0, 30);
        }

        /// <summary>A belt at <see cref="Frame.BeltY"/> wrapping the waist, with a buckle in front.</summary>
        private static void Belt(Frame f, Color strap, Color buckle, float height)
        {
            var k = f.Kit;
            float wide = f.Has(GeneId.IronGut) ? 2.2f : 1f;
            float rx = f.BeltRx + 0.02f;
            float rz = f.BeltRz + 0.02f;
            k.Can(f.Body, new Vector3(0, f.BeltY, f.Belly * 0.35f), new Vector3(rx * 2f, height * 0.5f * wide, rz * 2f), strap);
            k.Box(f.Body, new Vector3(0, f.BeltY, rz + f.Belly * 0.35f + 0.005f), new Vector3(0.1f * wide, height * 1.25f * wide, 0.035f), buckle, emission: 0.2f);
            if (wide > 1f)
            {
                k.Box(f.Body, new Vector3(0, f.BeltY, rz + f.Belly * 0.35f + 0.02f), new Vector3(0.06f, height * 1.3f, 0.02f), Leather);
            }
        }
    }
}
