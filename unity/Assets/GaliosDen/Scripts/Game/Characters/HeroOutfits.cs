using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The five class outfits. Each one owns the torso, the arms' sleeves,
    /// the weapon, the headgear and whatever hangs off the back, because the
    /// back is what the fight camera sees: a split cape, a plume and a
    /// thick-rimmed shield; a half cape and a low hat; a round hide plate
    /// between broad shoulders; a pack and a copper retort; a diagonal oud.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Knight: plate, open helmet with an upright plume, sword and round shield ----------

        private static void Knight(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var under = Navy;

            // Plate skirt over the padding, the waist under the cuirass.
            k.Cone(b, new Vector3(0, 0.0f, 0), new Vector3(w * 1.12f, 0.42f, d * 1.14f), SteelDark);
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.9f, 0.2f, d * 0.9f), under);
            // Cuirass with the tabard down its middle and a raised gold ridge, so it reads as plate and not a ball.
            k.Ball(b, new Vector3(0, 0.44f, 0), new Vector3(w * 1.08f, 0.58f, d * 1.1f), Steel);
            k.Ball(b, new Vector3(0, 0.46f, 0.02f), new Vector3(w * 0.5f, 0.56f, d * 1.16f), f.Crest);
            k.Ball(b, new Vector3(0, 0.47f, 0.055f), new Vector3(0.11f, 0.13f, d * 1.12f), Gold, emission: 0.25f);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.27f, 0.05f), new Vector3(w * 0.96f, 0.4f, d + f.Belly * 1.7f), Steel);

            // Belt and a hanging tabard flap in the family colour.
            Belt(f, Leather, Gold, 0.07f);
            k.Box(b, new Vector3(0, -0.06f, d * 0.5f + 0.03f + f.Belly * 0.5f), new Vector3(w * 0.4f, 0.3f, 0.035f), f.Crest, new Vector3(-6, 0, 0));
            k.Box(b, new Vector3(0, -0.21f, d * 0.5f + 0.045f + f.Belly * 0.5f), new Vector3(w * 0.42f, 0.03f, 0.04f), Gold, new Vector3(-6, 0, 0));

            // Gorget and two-tier pauldrons: the knight's shoulders are its back silhouette.
            k.Can(b, new Vector3(0, f.NeckY - 0.12f, 0), new Vector3(0.32f, 0.05f, 0.3f), SteelDark);
            float sy = f.ShoulderY;
            k.Layer = HideLayer.Shoulders;
            for (int s = -1; s <= 1; s += 2)
            {
                if (f.NoPauldrons)
                {
                    k.Ball(b, new Vector3((f.ShoulderX - 0.02f) * s, sy + 0.02f, 0), new Vector3(0.24f, 0.18f, 0.3f), under);
                    continue;
                }

                k.Ball(b, new Vector3((f.ShoulderX + 0.02f) * s, sy + 0.06f, 0), new Vector3(0.38f, 0.27f, 0.42f), Steel);
                k.Ball(b, new Vector3((f.ShoulderX + 0.05f) * s, sy - 0.01f, 0), new Vector3(0.36f, 0.2f, 0.4f), SteelDark);
                k.Ball(b, new Vector3((f.ShoulderX - 0.02f) * s, sy + 0.12f, 0.02f), new Vector3(0.18f, 0.09f, 0.2f), SteelLight);
                k.Ball(b, new Vector3((f.ShoulderX + 0.02f) * s, sy + 0.16f, 0), new Vector3(0.09f, 0.06f, 0.09f), Gold, emission: 0.2f);
            }

            k.Layer = 0;
            KnightCape(f);
            Helmet(f);

            // Sword arm: vambrace, couter, gauntlet.
            KnightArm(f, f.WeaponArm);
            Hand(f, f.WeaponHand, SteelDark);
            var sword = f.Kit.Pivot(f.WeaponHand, "Sword", new Vector3(0, -0.01f, 0));
            k.Layer = HideLayer.Weapon;
            k.Can(sword, new Vector3(0, 0, -0.02f), new Vector3(0.05f, 0.08f, 0.05f), Leather, new Vector3(90, 0, 0));
            k.Ball(sword, new Vector3(0, 0, -0.12f), Vector3.one * 0.085f, Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.09f), new Vector3(0.34f, 0.055f, 0.06f), Gold, emission: 0.2f);
            for (int s = -1; s <= 1; s += 2) k.Ball(sword, new Vector3(0.17f * s, 0, 0.09f), Vector3.one * 0.065f, Gold, emission: 0.2f);
            k.Box(sword, new Vector3(0, 0, 0.56f), new Vector3(0.11f, 0.035f, 0.88f), Blade, emission: 0.18f);
            k.Box(sword, new Vector3(0, 0, 0.52f), new Vector3(0.026f, 0.042f, 0.72f), BladeDark);
            k.Cone(sword, new Vector3(0, 0, 1.06f), new Vector3(0.11f, 0.14f, 0.035f), Blade, new Vector3(90, 0, 0), 0.18f);
            k.Layer = 0;
            f.SparkPivot = k.Pivot(sword, "Spark", new Vector3(0, 0, 0.55f));
            f.TipPivot = k.Pivot(sword, "Tip", new Vector3(0, 0, 1.1f));

            // Shield arm with a round shield in the family colour, worn facing out and forward. It sits on a thick
            // gold backing plate wider than the face, so a gold rim shows in front and, from behind, the gold edge
            // breaks the knight's left outline past the cape.
            KnightArm(f, f.OffArm);
            Hand(f, f.OffHand, SteelDark);
            var shield = k.Pivot(f.OffHand, "Shield", new Vector3(-0.1f, 0.14f, 0.06f), new Vector3(90, -32, 0));
            const float r = 0.68f;
            k.Can(shield, new Vector3(0, -0.012f, 0), new Vector3(r * 1.12f, 0.042f, r * 1.12f), Gold, emission: 0.15f);
            k.Can(shield, new Vector3(0, 0.014f, 0), new Vector3(r * 0.96f, 0.03f, r * 0.96f), f.Crest);
            k.Ball(shield, new Vector3(0, 0.045f, 0), new Vector3(0.15f, 0.08f, 0.15f), Gold, emission: 0.2f);
            k.Box(shield, new Vector3(0, 0.045f, 0), new Vector3(0.06f, 0.02f, 0.5f), Gold, emission: 0.1f);
            k.Box(shield, new Vector3(0, 0.045f, 0), new Vector3(0.5f, 0.02f, 0.06f), Gold, emission: 0.1f);
            k.Can(shield, new Vector3(0, -0.06f, 0), new Vector3(r * 0.92f, 0.02f, r * 0.92f), Wood);
            k.Box(shield, new Vector3(0, -0.05f, 0), new Vector3(0.1f, 0.03f, 0.36f), Leather);
            f.ShieldPivot = k.Pivot(shield, "Face", new Vector3(0, 0.07f, 0));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, under);
                k.Can(leg, new Vector3(0, -f.Hip * 0.64f, 0), new Vector3(f.LegT * 1.24f, 0.15f, f.LegT * 1.24f), Steel);
                k.Ball(leg, new Vector3(0, -f.Hip * 0.42f, 0.04f), new Vector3(f.LegT * 1.15f, 0.12f, f.LegT * 1.0f), SteelLight);
                k.Can(leg, new Vector3(0, -f.Hip * 0.2f, 0), new Vector3(f.LegT * 1.18f, 0.1f, f.LegT * 1.18f), Steel);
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

        /// <summary>
        /// The cape: one bevelled piece across the shoulders carrying the
        /// family mark, parting below it into two bevelled panels with gold hems.
        /// </summary>
        private static void KnightCape(Frame f)
        {
            var k = f.Kit;
            float d = f.TorsoD;
            var cape = k.Pivot(f.Body, "Cape", new Vector3(0, f.ShoulderY + 0.12f, -d * 0.5f - 0.06f));
            float len = 0.92f * CapeLength(f);
            float cw = 0.66f * CapeWidth(f);
            float yoke = len * 0.46f;
            float lower = len - yoke;

            BevelPanel(k, cape, new Vector3(0, -yoke * 0.5f + 0.02f, -0.02f), new Vector3(cw, yoke + 0.04f, 0.05f), f.Crest, f.CrestShade, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = new Vector3(4, 5f * s, -2.5f * s);
                float px = (cw * 0.25f + 0.012f) * s;
                BevelPanel(k, cape, new Vector3(px, -yoke - lower * 0.5f + 0.02f, -0.025f), new Vector3(cw * 0.49f, lower + 0.02f, 0.05f), f.Crest, f.CrestShade, turn);
                if (f.T.Cape == CapeStyle.Grand) k.Box(cape, new Vector3(px, -yoke - lower * 0.5f, 0.012f), new Vector3(cw * 0.47f, lower, 0.02f), Gold, turn, 0.2f);
                var hem = new Vector3(px + 0.004f * s, -len + 0.03f, -0.045f - lower * 0.07f);
                k.Box(cape, hem, new Vector3(cw * 0.5f, 0.05f, 0.05f), Gold, turn, 0.15f);
                Hem(f, cape, hem + new Vector3(0, 0.02f, -0.01f), cw * 0.49f, turn, f.Crest);
            }

            GrandCollar(f, f.Body, new Vector3(0, f.NeckY - 0.04f, -d * 0.36f));

            // The family mark sits above the split, a gold ring round the bloodline's device.
            FamilyMark(f, cape, new Vector3(0, -yoke * 0.56f, -0.075f), 1f);
            k.Ball(cape, new Vector3(0, 0, 0.02f), new Vector3(0.62f * CapeWidth(f), 0.12f, 0.16f), f.Crest);
            Sway(f, cape, 2.2f, 0.4f, 0.55f);
        }

        /// <summary>
        /// A panel with bevelled edges: a darker slab, and a raised face inset
        /// from its edges toward -Z (the outside of whatever it hangs on).
        /// </summary>
        private static void BevelPanel(HeroKit k, Transform pivot, Vector3 at, Vector3 size, Color face, Color edge, Vector3 euler)
        {
            const float bevel = 0.035f;
            var turn = Quaternion.Euler(euler);
            k.Box(pivot, at, size, edge, euler);
            k.Box(pivot, at + turn * new Vector3(0, 0, -size.z * 0.3f), new Vector3(size.x - bevel * 2f, size.y - bevel * 2f, size.z * 0.7f), face, euler);
        }

        private static void KnightArm(Frame f, Transform arm)
        {
            var k = f.Kit;
            UpperArm(f, arm, Navy, f.ArmT * 0.9f);
            k.Pill(arm, new Vector3(0, -f.ArmLen * 1.35f, 0), new Vector3(f.ArmT * 1.08f, f.ArmLen * 0.55f, f.ArmT * 1.08f), Steel);
            k.Ball(arm, new Vector3(0, -f.ArmLen * 0.95f, 0), Vector3.one * f.ArmT * 1.05f, SteelDark);
            k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.03f, 0), new Vector3(f.ArmT * 1.25f, 0.035f, f.ArmT * 1.25f), SteelDark);
        }

        /// <summary>
        /// An open-faced helmet: a shallow dome on a band, a thick brim ring
        /// above the brows, cheek plates and a neck guard. The face stays
        /// visible for the Hall; from behind the dome, brim and upright plume read.
        /// </summary>
        private static void Helmet(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            // A worn helm replaces the helmet; a worn crown sits on it and replaces only the plume.
            k.Layer = HideLayer.HelmShell;
            k.Ball(h, new Vector3(0, 0.27f, -0.05f), new Vector3(0.58f, 0.5f, 0.6f), Steel);
            k.Ring(h, new Vector3(0, 0.25f, -0.03f), new Vector3(0.6f, 0.8f, 0.62f), SteelDark, new Vector3(-8, 0, 0));
            k.Ball(h, new Vector3(-0.08f, 0.41f, -0.02f), new Vector3(0.2f, 0.1f, 0.22f), SteelLight);
            k.Ball(h, new Vector3(0, 0.06f, -0.17f), new Vector3(0.52f, 0.3f, 0.34f), Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(h, new Vector3(0.235f * s, 0.07f, 0.05f), new Vector3(0.06f, 0.22f, 0.17f), Steel, new Vector3(0, 0, 8f * s));
                k.Ball(h, new Vector3(0.27f * s, 0.18f, 0.0f), Vector3.one * 0.07f, Gold, emission: 0.2f);
            }

            // A gold cup for the plume on the crown.
            k.Layer = HideLayer.Topper;
            k.Can(h, new Vector3(0, 0.5f, -0.05f), new Vector3(0.1f, 0.03f, 0.1f), Gold, emission: 0.15f);
            if (!f.PlumeOff)
            {
                PlumeColors(f, out var a, out var b, out float glow);
                float big = f.T.Cape == CapeStyle.Grand ? 1.3f : 1f;
                // Upright and curling back at the top; Sleepy's flops over to the shield side.
                var plume = k.Pivot(h, "Plume", new Vector3(0, 0.51f, -0.05f), Droop(f, new Vector3(-40, 0, 80)));
                k.Ball(plume, new Vector3(0, 0.07f, 0.0f) * big, new Vector3(0.17f, 0.19f, 0.17f) * big, a, emission: glow);
                k.Ball(plume, new Vector3(0, 0.15f, -0.05f) * big, new Vector3(0.16f, 0.17f, 0.19f) * big, a, new Vector3(-30, 0, 0), glow);
                k.Ball(plume, new Vector3(0, 0.17f, -0.14f) * big, new Vector3(0.1f, 0.12f, 0.15f) * big, b, new Vector3(-70, 0, 0), glow);
                Sway(f, plume, 3.5f, 0.55f, 0.6f);
            }

            k.Layer = 0;
            f.HeadTop = 0.52f;
            f.BrimY = 0.25f;
            f.FeatherAt = new Vector3(-0.28f, 0.34f, -0.08f);
            f.FeatherEuler = new Vector3(-30, 0, 28);
        }

        /// <summary>A plume or feather's rest turn: none, or flopped over by the composed droop.</summary>
        private static Vector3 Droop(Frame f, Vector3 flopped) => flopped * f.T.Droop;

        /// <summary>The plume's colours: the crest, or flame for Ember Blood.</summary>
        private static void PlumeColors(Frame f, out Color a, out Color b, out float glow)
        {
            if (f.T.Tips.HasValue)
            {
                a = Ember;
                b = Flame;
                glow = 0.7f;
                return;
            }

            a = f.Crest;
            b = f.CrestDark;
            glow = 0f;
        }

        /// <summary>
        /// The family mark: a gold ring facing -Z round the bloodline's device,
        /// the same for every heir of a bloodline (a bar, a chevron, a star or a sun).
        /// </summary>
        private static void FamilyMark(Frame f, Transform pivot, Vector3 at, float size)
        {
            var k = f.Kit;
            k.Ring(pivot, at, new Vector3(0.22f, 0.45f, 0.22f) * size, Gold, new Vector3(90, 0, 0), 0.2f);
            CrestDevice(f, pivot, at, size);
        }

        private static void CrestDevice(Frame f, Transform pivot, Vector3 at, float size)
        {
            var k = f.Kit;
            switch (f.Spec.Look.crestColor % 4)
            {
                case 1:
                    for (int s = -1; s <= 1; s += 2)
                        k.Box(pivot, at + new Vector3(0.03f * s, -0.005f, 0) * size, new Vector3(0.032f, 0.1f, 0.012f) * size, Gold, new Vector3(0, 0, 40f * s), 0.2f);
                    break;
                case 2:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 90f + i * 72f;
                        var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
                        k.Cone(pivot, at + dir * 0.032f * size, new Vector3(0.032f, 0.05f, 0.012f) * size, Gold, new Vector3(0, 0, a - 90f), 0.2f);
                    }

                    break;
                case 3:
                    k.Can(pivot, at, new Vector3(0.06f, 0.008f, 0.06f) * size, Gold, new Vector3(90, 0, 0), 0.2f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        k.Ball(pivot, at + new Vector3(Mathf.Cos(a) * 0.055f, Mathf.Sin(a) * 0.055f, 0) * size, Vector3.one * 0.02f * size, Gold, emission: 0.2f);
                    }

                    break;
                default:
                    k.Box(pivot, at, new Vector3(0.038f, 0.13f, 0.014f) * size, Gold, emission: 0.2f);
                    break;
            }
        }

        // ---------- Duelist: slim, long coat, crest half cape, narrow rapier, gloves, low-brimmed hat ----------

        private static void Duelist(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var coat = Navy;
            var coatLight = Color.Lerp(coat, Color.white, 0.14f);
            var breeches = Color.Lerp(Navy, Color.white, 0.07f);
            var boot = Palette.Hex(0x3A2A26);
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

            // The half cape in the family's colour, thrown over the off shoulder and hanging down that side of the back,
            // gold along its hem and inner edge, the family mark on it. It stays below the hat brim and clear of the hands.
            var cape = k.Pivot(b, "HalfCape", new Vector3(-0.18f, f.ShoulderY + 0.16f, -0.08f));
            float cl = 0.68f * CapeLength(f);
            float cw = 0.4f * CapeWidth(f);
            var hang = new Vector3(-6, -12, -3);
            var hangTurn = Quaternion.Euler(hang);
            k.Ball(cape, new Vector3(0.0f, -0.02f, 0.05f), new Vector3(0.36f * CapeWidth(f), 0.15f, 0.44f), f.Crest);
            var panel = new Vector3(0.02f, -cl * 0.52f, -0.13f);
            BevelPanel(k, cape, panel, new Vector3(cw, cl, 0.04f), f.Crest, f.CrestShade, hang);
            if (f.T.Cape == CapeStyle.Grand) k.Box(cape, panel + new Vector3(0, 0, 0.03f), new Vector3(cw * 0.95f, cl * 0.97f, 0.02f), Gold, hang, 0.2f);
            k.Box(cape, panel + hangTurn * new Vector3(0, -cl * 0.5f, -0.02f), new Vector3(cw * 1.03f, 0.04f, 0.045f), Gold, hang, 0.15f);
            k.Box(cape, panel + hangTurn * new Vector3(cw * 0.5f, 0, -0.02f), new Vector3(0.03f, cl, 0.045f), Gold, hang, 0.15f);
            Hem(f, cape, panel + hangTurn * new Vector3(0, -cl * 0.49f, -0.03f), cw, hang, f.Crest);
            FamilyMark(f, cape, panel + hangTurn * new Vector3(0, cl * 0.12f, -0.04f), 0.75f);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.06f, -d * 0.34f));
            k.Ball(cape, new Vector3(0.17f, 0.0f, 0.21f), Vector3.one * 0.06f, Gold, emission: 0.3f);
            Sway(f, cape, 2.4f, 0.45f, 0.6f);

            if (!f.HatOff) DuelistHat(f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, coat, f.ArmT);
                k.Ball(arm, new Vector3(0, -0.03f, 0), Vector3.one * f.ArmT * 1.25f, coat);
                k.Can(arm, new Vector3(0, -f.ArmLen * 2f + 0.04f, 0), new Vector3(f.ArmT * 1.35f, 0.04f, f.ArmT * 1.35f), Gold, emission: 0.15f);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 2f + 0.0f, 0), new Vector3(f.ArmT * 1.5f, 0.08f, f.ArmT * 1.5f), glove, new Vector3(180, 0, 0));
            }

            f.HandSize = 0.14f;
            Hand(f, f.WeaponHand, glove);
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

        /// <summary>A felt hat worn low, brim just over the brows, turned up on the off side, gold band and a crest feather.</summary>
        private static void DuelistHat(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var felt = Palette.Hex(0x23273A);
            var hat = k.Pivot(h, "Hat", new Vector3(0, 0.34f, -0.02f), new Vector3(8, 0, 7 + f.T.HatTilt));
            k.Layer = HideLayer.Topper;
            k.Can(hat, Vector3.zero, new Vector3(0.8f, 0.02f, 0.74f), felt);
            k.Ball(hat, new Vector3(0, 0.09f, -0.01f), new Vector3(0.42f, 0.3f, 0.42f), felt);
            k.Can(hat, new Vector3(0, 0.035f, -0.01f), new Vector3(0.43f, 0.03f, 0.43f), Gold, emission: 0.2f);
            // The brim turned up on the off side, cavalier style.
            k.Box(hat, new Vector3(-0.31f, 0.08f, 0f), new Vector3(0.02f, 0.17f, 0.44f), felt, new Vector3(0, 0, -18));

            PlumeColors(f, out var fa, out var fb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.4f : 1f;
            var feather = k.Pivot(hat, "Feather", new Vector3(-0.17f, 0.11f, -0.04f), Droop(f, new Vector3(-30, 0, 60)));
            k.Ball(feather, new Vector3(0, 0.12f, -0.1f) * big, new Vector3(0.09f, 0.3f, 0.06f) * big, fa, new Vector3(-35, 0, 12), glow);
            k.Ball(feather, new Vector3(0.01f, 0.2f, -0.3f) * big, new Vector3(0.08f, 0.26f, 0.05f) * big, fa, new Vector3(-70, 0, 10), glow);
            k.Ball(feather, new Vector3(0.02f, 0.16f, -0.47f) * big, new Vector3(0.06f, 0.2f, 0.04f) * big, glow > 0f ? fb : Color.Lerp(f.Crest, Color.white, 0.35f), new Vector3(-110, 0, 8), glow);
            Sway(f, feather, 4f, 0.6f, 0.7f);
            k.Layer = 0;

            f.HeadTop = 0.54f;
            f.BrimY = 0.34f;
            f.FeatherAt = new Vector3(0.2f, 0.4f, -0.06f);
            f.FeatherEuler = new Vector3(-30, 0, -30);
        }

        // ---------- Brute: broad, bare-armed, fur on the shoulders, a round hide plate, topknot, war paint, two-handed axe ----------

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
            var bracer = Palette.Hex(0x4A3428);

            // A V-shaped bare torso: big chest, narrower waist.
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.8f, 0.22f, d * 0.85f), skin);
            k.Ball(b, new Vector3(0, 0.48f, 0), new Vector3(w * 1.1f, 0.56f, d * 1.02f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(b, new Vector3(0.18f * s, 0.5f, d * 0.3f), new Vector3(0.36f, 0.24f, 0.24f), Color.Lerp(skin, Color.white, 0.05f));
                // Two old claw scars across each side of the chest.
                for (int i = 0; i < 2; i++)
                {
                    k.Box(b, new Vector3(0.18f * s, 0.46f + i * 0.07f, d * 0.42f + 0.02f), new Vector3(0.24f, 0.03f, 0.04f), f.SkinShade, new Vector3(0, -18f * s, 18f * s));
                }
            }

            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.25f, 0.08f), new Vector3(w * 0.9f, 0.42f, d + f.Belly * 1.5f), skin);
            k.Pill(b, new Vector3(0, 0.03f, 0), new Vector3(w * 0.84f, 0.16f, d * 0.86f), pants);
            Belt(f, LeatherDark, Palette.Hex(0xE8DCC0), 0.1f);
            // The apron in front and the loin panel behind, both in the family's colour with a dark hem.
            for (int s = -1; s <= 1; s += 2)
            {
                float z = (d * 0.44f + f.Belly * 0.5f) * s;
                k.Box(b, new Vector3(0, -0.15f, z), new Vector3(0.3f, 0.38f, 0.03f), f.Crest, new Vector3(6f * s, 0, 0));
                k.Box(b, new Vector3(0, -0.33f, z + 0.018f * s), new Vector3(0.31f, 0.035f, 0.025f), f.CrestDark, new Vector3(6f * s, 0, 0));
            }

            // Fur heaped on the shoulders only: the chest shows in front, the hide plate behind.
            k.Layer = HideLayer.Shoulders;
            for (int i = 0; i < 10; i++)
            {
                int s = i < 5 ? -1 : 1;
                int j = i % 5;
                var at = new Vector3((f.ShoulderX * 0.62f + j * 0.06f) * s, f.ShoulderY + 0.14f - j * 0.02f + Mathf.Sin(i * 2.3f) * 0.02f, -0.1f + j * 0.06f);
                float size = 0.2f + 0.03f * Mathf.Sin(i * 1.7f);
                k.Ball(b, at, new Vector3(size, size * 0.82f, size), j % 2 == 0 ? furLight : fur);
            }

            k.Layer = 0;
            BruteHidePlate(f);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.02f, -d * 0.3f));

            // Topknot on every brute, whatever else the hair does.
            var h = f.Head;
            var knot = k.Pivot(h, "Topknot", new Vector3(0, 0.42f, -0.05f));
            k.Layer = HideLayer.HairTop;
            k.Ball(knot, new Vector3(0, 0.04f, 0), new Vector3(0.17f, 0.17f, 0.17f), f.Hair);
            k.Can(knot, new Vector3(0, -0.04f, 0), new Vector3(0.11f, 0.025f, 0.11f), f.Crest);
            k.Pill(knot, new Vector3(0, 0.08f, -0.13f), new Vector3(0.08f, 0.1f, 0.08f), f.Hair, new Vector3(-70, 0, 0));
            Sway(f, knot, 3f, 0.5f, 0.5f);
            k.Layer = 0;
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
                // An arm band in the family's colour above the elbow, a leather bracer below it.
                k.Can(arm, new Vector3(0, -f.ArmLen * 0.62f, 0), new Vector3(f.ArmT * 1.08f, 0.045f, f.ArmT * 1.08f), f.Crest);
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
            k.Layer = HideLayer.Weapon;
            k.Can(axe, new Vector3(0, 0, 0.46f), new Vector3(0.075f, 0.52f, 0.075f), Wood, new Vector3(90, 0, 0));
            k.Ball(axe, new Vector3(0, 0, -0.04f), Vector3.one * 0.1f, LeatherDark);
            for (int i = 0; i < 3; i++) k.Ring(axe, new Vector3(0, 0, 0.08f + i * 0.06f), new Vector3(0.1f, 0.4f, 0.1f), LeatherDark, new Vector3(90, 0, 0));
            k.Box(axe, new Vector3(0, 0, 0.92f), new Vector3(0.1f, 0.16f, 0.2f), BladeDark);
            for (int s = -1; s <= 1; s += 2)
            {
                // A double bit: each blade a flattened half-moon flaring away from the haft.
                k.Ball(axe, new Vector3(0, 0.2f * s, 0.92f), new Vector3(0.05f, 0.34f, 0.42f), BladeDark);
                k.Ball(axe, new Vector3(0, 0.3f * s, 0.92f), new Vector3(0.055f, 0.16f, 0.44f), Blade, emission: 0.15f);
            }

            k.Cone(axe, new Vector3(0, 0, 1.08f), new Vector3(0.08f, 0.14f, 0.08f), BladeDark, new Vector3(90, 0, 0));
            k.Layer = 0;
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

        /// <summary>
        /// A round hide plate strapped between the shoulder blades: a stitched
        /// rim, claw-mark grooves across it, and straps over both shoulders.
        /// </summary>
        private static void BruteHidePlate(Frame f)
        {
            var k = f.Kit;
            float d = f.TorsoD;
            var hide = Palette.Hex(0x7A5A44);
            var hideDark = Palette.Hex(0x4E382A);
            var hideLight = Palette.Hex(0x96735A);
            float size = 0.8f * CapeWidth(f) * Mathf.Lerp(1f, CapeLength(f), 0.5f);
            var plate = k.Pivot(f.Body, "Pelt", new Vector3(0, f.ShoulderY - 0.02f, -d * 0.5f - 0.05f));
            var face = new Vector3(90, 0, 0);
            k.Can(plate, Vector3.zero, new Vector3(size, 0.05f, size), hide, face);
            k.Can(plate, new Vector3(0, 0.02f, -0.03f), new Vector3(size * 0.8f, 0.03f, size * 0.8f), hideLight, face);
            k.Ring(plate, new Vector3(0, 0, -0.02f), new Vector3(size * 0.96f, 0.5f, size * 0.96f), hideDark, face);
            for (int i = 0; i < 4; i++)
            {
                float y = (0.18f - i * 0.12f) * size;
                float span = Mathf.Sqrt(Mathf.Max(0.01f, 0.25f - (y / size) * (y / size))) * size * 1.3f;
                k.Box(plate, new Vector3(0.02f, y, -0.07f), new Vector3(span, 0.03f, 0.025f), hideDark, new Vector3(0, 0, i % 2 == 0 ? 6 : -4));
            }

            // Straps from the plate's top edge over both shoulders, and a buckle in the middle.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(plate, new Vector3(0.2f * size * s, size * 0.46f, 0.05f), new Vector3(0.09f, 0.24f, 0.03f), LeatherDark, new Vector3(-40, 0, -12f * s));
            }

            k.Box(plate, new Vector3(0, -size * 0.5f + 0.02f, -0.02f), new Vector3(0.12f, 0.06f, 0.04f), Palette.Hex(0xE8DCC0));
            Hem(f, plate, new Vector3(0, -size * 0.48f, -0.06f), size * 0.7f, Vector3.zero, hide);
            Sway(f, plate, 1.2f, 0.35f, 0.3f);
        }

        // ---------- Alchemist: robe, apron, goggles, teal focus vials, a pack with a copper retort, short staff ----------

        private static void Alchemist(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var robe = f.Cloth;
            var robeDark = Color.Lerp(robe, Palette.Night, 0.35f);
            var apron = f.Crest;
            var apronDark = f.CrestDark;
            var brass = Gold;

            // Robe: a soft torso and a long flared skirt with a gold ring at the hem.
            k.Pill(b, new Vector3(0, 0.24f, 0), new Vector3(w * 0.9f, 0.22f, d * 0.9f), robe);
            k.Ball(b, new Vector3(0, 0.46f, 0), new Vector3(w * 1.04f, 0.52f, d * 1.02f), robe);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.26f, 0.06f), new Vector3(w * 0.95f, 0.42f, d + f.Belly * 1.6f), robe);
            k.Cone(b, new Vector3(0, -0.06f, 0), new Vector3(w * 1.5f, 0.78f, d * 1.62f), robe);
            k.Ring(b, new Vector3(0, -0.44f, 0), new Vector3(w * 1.47f, 0.3f, d * 1.6f), Gold, emission: 0.15f);
            Hem(f, b, new Vector3(0, -0.42f, -d * 0.8f), w * 0.9f, new Vector3(0, 180, 0), robe);

            // The apron in the family colour over the front, tied at the back.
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

            // Bandolier from the weapon shoulder to the off hip, with teal focus vials that sway on their own.
            const float strapTilt = 38f;
            var dir = new Vector3(-Mathf.Sin(strapTilt * Mathf.Deg2Rad), Mathf.Cos(strapTilt * Mathf.Deg2Rad), 0);
            float strapZ = d * 0.5f + 0.04f + f.Belly * 0.6f;
            k.Box(b, new Vector3(0, 0.4f, strapZ), new Vector3(0.08f, 0.86f, 0.03f), LeatherDark, new Vector3(0, 0, strapTilt));
            k.Box(b, new Vector3(0, 0.4f, -d * 0.5f - 0.03f), new Vector3(0.08f, 0.86f, 0.03f), LeatherDark, new Vector3(0, 0, -strapTilt));
            var tealDeep = Color.Lerp(Teal, Navy, 0.25f);
            // All four vials hang from one bone, so the bandolier is one mesh that jiggles as one.
            var bandolier = k.Pivot(b, "Bandolier", new Vector3(0, 0.4f, strapZ + 0.03f));
            for (int i = 0; i < 4; i++)
            {
                float t = -0.24f + i * 0.16f;
                var at = dir * t;
                k.Can(bandolier, at + new Vector3(0, 0.0f, 0), new Vector3(0.03f, 0.03f, 0.03f), Ivory);
                k.Can(bandolier, at + new Vector3(0, -0.04f, 0.01f), new Vector3(0.035f, 0.025f, 0.035f), Palette.Hex(0xBFE8F2));
                k.Ball(bandolier, at + new Vector3(0, -0.1f, 0.02f), new Vector3(0.09f, 0.1f, 0.08f), i % 2 == 0 ? Teal : tealDeep, emission: 0.7f);
                k.Ball(bandolier, at + new Vector3(0.018f, -0.08f, 0.055f), new Vector3(0.02f, 0.03f, 0.01f), Color.white, emission: 1.5f);
            }

            Sway(f, bandolier, 3f, 0.8f, 0.9f);

            AlchemistPack(f, brass);

            // Goggles pushed up on the forehead, over the hair.
            var h = f.Head;
            k.Layer = HideLayer.HairTop;
            k.Ring(h, new Vector3(0, 0.27f, -0.02f), new Vector3(0.56f, 0.35f, 0.56f), LeatherDark, new Vector3(-14, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(h, new Vector3(0.085f * s, 0.32f, 0.215f), new Vector3(0.13f, 0.035f, 0.13f), brass, new Vector3(68, 0, 0), 0.2f);
                k.Can(h, new Vector3(0.085f * s, 0.333f, 0.245f), new Vector3(0.1f, 0.01f, 0.1f), Palette.Hex(0x9FF0FF), new Vector3(68, 0, 0), 0.8f);
            }

            k.Layer = 0;
            f.HeadTop = 0.44f;
            f.FeatherAt = new Vector3(-0.22f, 0.33f, -0.05f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, robe, f.ArmT * 1.05f);
                k.Ball(arm, new Vector3(0, -0.02f, 0), Vector3.one * f.ArmT * 1.3f, robe);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 1.8f, 0), new Vector3(f.ArmT * 1.9f, 0.18f, f.ArmT * 1.9f), robe);
                k.Ring(arm, new Vector3(0, -f.ArmLen * 1.8f - 0.08f, 0), new Vector3(f.ArmT * 1.85f, 0.25f, f.ArmT * 1.85f), Gold, emission: 0.15f);
            }

            Hand(f, f.WeaponHand, f.Skin);
            Hand(f, f.OffHand, f.Skin);

            // A short staff with a glowing teal vial in a brass claw.
            var staff = k.Pivot(f.WeaponHand, "Staff", new Vector3(0.03f, 0, 0.02f), new Vector3(90, 0, 0));
            k.Layer = HideLayer.Weapon;
            k.Can(staff, new Vector3(0, 0, 0.4f), new Vector3(0.055f, 0.46f, 0.055f), Wood, new Vector3(90, 0, 0));
            k.Ring(staff, new Vector3(0, 0, 0.84f), new Vector3(0.12f, 0.5f, 0.12f), brass, new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                var claw = Quaternion.Euler(0, 0, i * 120f) * new Vector3(0.06f, 0, 0);
                k.Cone(staff, new Vector3(claw.x, claw.y, 0.98f), new Vector3(0.04f, 0.14f, 0.04f), brass, new Vector3(90, 0, 0));
            }

            k.Ball(staff, new Vector3(0, 0, 0.98f), new Vector3(0.13f, 0.13f, 0.15f), Teal, emission: 1.2f);
            k.Can(staff, new Vector3(0, 0, -0.05f), new Vector3(0.07f, 0.03f, 0.07f), brass, new Vector3(90, 0, 0));
            k.Layer = 0;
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

        /// <summary>
        /// A rectangular pack with a lid and a drawer, a copper retort riding
        /// above the off shoulder with its neck bent outward (it puffs now and
        /// then), and a small teal lamp on the weapon side. Everything sits
        /// behind the head and clear of the hands.
        /// </summary>
        private static void AlchemistPack(Frame f, Color brass)
        {
            var k = f.Kit;
            var b = f.Body;
            float back = -f.TorsoD * 0.5f - 0.15f;
            var canvas = Palette.Hex(0x7A5232);
            var canvasDark = Palette.Hex(0x5E3E25);
            k.Box(b, new Vector3(0, 0.4f, back), new Vector3(0.46f, 0.52f, 0.26f), canvas);
            k.Box(b, new Vector3(0, 0.63f, back - 0.01f), new Vector3(0.48f, 0.08f, 0.28f), canvasDark);
            k.Box(b, new Vector3(0, 0.4f, back - 0.14f), new Vector3(0.3f, 0.2f, 0.04f), canvasDark);
            k.Box(b, new Vector3(0, 0.4f, back - 0.165f), new Vector3(0.24f, 0.14f, 0.02f), canvas);
            k.Ball(b, new Vector3(0, 0.4f, back - 0.18f), Vector3.one * 0.05f, brass, emission: 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(b, new Vector3(0.16f * s, 0.4f, back - 0.135f), new Vector3(0.04f, 0.54f, 0.02f), LeatherDark);
            }

            // The retort: a copper bulb on a brass collar above the off shoulder, its neck reaching out and down.
            var bulb = new Vector3(-0.17f, 0.84f, back - 0.04f);
            k.Can(b, bulb + new Vector3(0, -0.13f, 0), new Vector3(0.18f, 0.03f, 0.18f), brass);
            k.Ball(b, bulb, new Vector3(0.27f, 0.25f, 0.27f), Copper, emission: 0.08f);
            k.Ball(b, bulb + new Vector3(0.05f, 0.06f, -0.08f), new Vector3(0.08f, 0.06f, 0.05f), Color.Lerp(Copper, Color.white, 0.4f), emission: 0.2f);
            k.Can(b, bulb + new Vector3(-0.07f, 0.14f, 0), new Vector3(0.06f, 0.08f, 0.06f), Copper, new Vector3(0, 0, 30));
            k.Can(b, bulb + new Vector3(-0.2f, 0.19f, 0), new Vector3(0.045f, 0.1f, 0.045f), Copper, new Vector3(0, 0, 72));
            k.Can(b, bulb + new Vector3(-0.29f, 0.16f, 0), new Vector3(0.035f, 0.025f, 0.035f), brass, new Vector3(0, 0, 72));
            f.StillTop = bulb + new Vector3(-0.31f, 0.16f, 0);

            // A little brass lamp with a teal glow on the weapon side of the pack.
            var lamp = new Vector3(0.18f, 0.74f, back);
            k.Box(b, lamp, new Vector3(0.12f, 0.15f, 0.12f), brass);
            k.Box(b, lamp + new Vector3(0, 0, -0.01f), new Vector3(0.09f, 0.11f, 0.12f), Teal, emission: 1f);
            k.Cone(b, lamp + new Vector3(0, 0.11f, 0), new Vector3(0.12f, 0.07f, 0.12f), brass);
        }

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
            var wood = Palette.Hex(0xB87336);
            var woodDark = Palette.Hex(0x6E3F1E);
            var board = Palette.Hex(0xE0B07A);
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

        private static void BardHat(Frame f)
        {
            var k = f.Kit;
            var felt = Palette.Hex(0x6A4530);
            var hat = k.Pivot(f.Head, "Hat", new Vector3(0, 0.37f, -0.04f), new Vector3(-8, 0, -6 - f.T.HatTilt));
            k.Layer = HideLayer.Topper;
            k.Can(hat, Vector3.zero, new Vector3(0.96f, 0.022f, 0.9f), felt);
            k.Ring(hat, new Vector3(0, 0.005f, 0), new Vector3(0.95f, 0.18f, 0.89f), Color.Lerp(felt, Palette.Night, 0.3f));
            k.Ball(hat, new Vector3(0, 0.11f, 0), new Vector3(0.44f, 0.34f, 0.44f), felt);
            k.Can(hat, new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.035f, 0.45f), f.Crest);

            PlumeColors(f, out var pa, out var pb, out float glow);
            float big = f.T.Cape == CapeStyle.Grand ? 1.4f : 1f;
            // Rooted on the weapon side of the crown but curling back over it toward the off side, so it never
            // rises across the enemy in the fight camera; Sleepy's flops backward.
            var plume = k.Pivot(hat, "Plume", new Vector3(0.14f, 0.12f, -0.06f), Droop(f, new Vector3(-70, 0, 12)));
            k.Ball(plume, new Vector3(-0.04f, 0.14f, -0.08f) * big, new Vector3(0.12f, 0.36f, 0.07f) * big, pa, new Vector3(-28, 0, 22), glow);
            k.Ball(plume, new Vector3(-0.1f, 0.26f, -0.26f) * big, new Vector3(0.1f, 0.32f, 0.06f) * big, pa, new Vector3(-62, 0, 26), glow);
            k.Ball(plume, new Vector3(-0.14f, 0.24f, -0.46f) * big, new Vector3(0.08f, 0.26f, 0.05f) * big, glow > 0f ? pb : Color.Lerp(f.Crest, Color.white, 0.35f), new Vector3(-100, 0, 24), glow);
            k.Ball(plume, new Vector3(0.04f, 0.1f, -0.1f), new Vector3(0.07f, 0.26f, 0.05f), Ivory, new Vector3(-40, 0, -10));
            Sway(f, plume, 4.5f, 0.55f, 0.75f);
            k.Layer = 0;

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
