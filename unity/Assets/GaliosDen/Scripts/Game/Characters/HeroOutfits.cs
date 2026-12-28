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
        private static readonly Color BootBrown = Palette.Hex(0x7E4C30);

        /// <summary>A helmet's bowl: straight sides that round over to the crown.</summary>
        private static Mesh DomeMesh => ShapeMeshes.Lathe("GD_HeroDome", new[]
        {
            new Vector2(0.5f, -0.06f), new Vector2(0.5f, 0.08f), new Vector2(0.475f, 0.22f), new Vector2(0.4f, 0.36f),
            new Vector2(0.28f, 0.46f), new Vector2(0.14f, 0.515f), new Vector2(0f, 0.53f),
        }, 22, false);

        /// <summary>A kettle brim: thin, sloping down and out, with a rolled edge.</summary>
        private static Mesh BrimMesh => ShapeMeshes.Lathe("GD_HeroBrim", new[]
        {
            new Vector2(0.48f, -0.04f), new Vector2(0.6f, -0.1f), new Vector2(0.645f, -0.1f), new Vector2(0.66f, -0.075f),
            new Vector2(0.645f, -0.05f), new Vector2(0.57f, -0.005f), new Vector2(0.5f, 0.045f),
        }, 26, false);

        private static Mesh NeckGuard => HeroShapes.Shell("GD_HeroNeckGuard", new[]
        {
            new Vector2(0.3f, -0.095f), new Vector2(0.278f, -0.045f), new Vector2(0.268f, 0.05f), new Vector2(0.272f, 0.23f),
        }, 112f, 0.03f);

        private static Mesh NeckGuardLip => HeroShapes.Shell("GD_HeroNeckLip", new[]
        {
            new Vector2(0.318f, -0.105f), new Vector2(0.304f, -0.07f), new Vector2(0.29f, -0.045f),
        }, 110f, 0.03f);

        /// <summary>A shoulder cop: a dome with a rolled lip at its open edge.</summary>
        private static Mesh PauldronMesh => ShapeMeshes.Lathe("GD_HeroPauldron", new[]
        {
            new Vector2(0.44f, -0.2f), new Vector2(0.515f, -0.185f), new Vector2(0.52f, -0.13f), new Vector2(0.485f, -0.095f),
            new Vector2(0.485f, 0.04f), new Vector2(0.43f, 0.2f), new Vector2(0.31f, 0.33f), new Vector2(0.16f, 0.4f), new Vector2(0f, 0.42f),
        }, 20, false);

        /// <summary>The plate skirt: three lames, each lapping over the one below it.</summary>
        private static Mesh FauldMesh => ShapeMeshes.Lathe("GD_HeroFauld", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.5f, -0.19f), new Vector2(0.455f, -0.16f), new Vector2(0.455f, 0.14f),
            new Vector2(0.41f, 0.17f), new Vector2(0.4f, 0.5f),
        }, 20, false);

        // ---------- Knight: plate, open helmet with an upright plume, sword and round shield ----------

        private static void Knight(Frame f)
        {
            var k = f.Kit;
            var b = f.Body;
            float w = f.TorsoW;
            float d = f.TorsoD;
            var under = Navy;

            // Plate skirt over the padding, the waist under the cuirass.
            // The skirt is three overlapping lames, the lowest with a bright rolled edge.
            // A worn armor brings its own skirt, so this one and the tabard flap go with the shoulder pieces.
            k.Layer = HideLayer.Shoulders;
            k.Custom(b, FauldMesh, new Vector3(0, 0.0f, 0), new Vector3(w * 1.14f, 0.36f, d * 1.18f), SteelDark);
            k.Ring(b, new Vector3(0, -0.17f, 0), new Vector3(w * 1.1f, 0.13f, d * 1.14f), SteelLight);
            k.Layer = 0;
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.9f, 0.2f, d * 0.9f), under);
            // Cuirass with the tabard down its middle and a raised gold ridge, so it reads as plate and not a ball.
            k.Ball(b, new Vector3(0, 0.44f, 0), new Vector3(w * 1.08f, 0.58f, d * 1.1f), Steel);
            k.Ball(b, new Vector3(0, 0.46f, 0.02f), new Vector3(w * 0.5f, 0.56f, d * 1.16f), f.Crest);
            k.Ball(b, new Vector3(0, 0.47f, 0.055f), new Vector3(0.11f, 0.13f, d * 1.12f), Gold, emission: 0.25f);
            // The backplate's shoulder edge shows at both sides of the cape.
            k.Ring(b, new Vector3(0, 0.62f, 0), new Vector3(w * 0.82f, 0.2f, d * 0.86f), SteelDark);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.27f, 0.05f), new Vector3(w * 0.96f, 0.4f, d + f.Belly * 1.7f), Steel);

            // Belt and a hanging tabard flap in the family colour.
            Belt(f, Leather, Gold, 0.07f);
            k.Layer = HideLayer.Shoulders;
            k.Box(b, new Vector3(0, -0.06f, d * 0.5f + 0.03f + f.Belly * 0.5f), new Vector3(w * 0.4f, 0.3f, 0.035f), f.Crest, new Vector3(-6, 0, 0));
            k.Box(b, new Vector3(0, -0.21f, d * 0.5f + 0.045f + f.Belly * 0.5f), new Vector3(w * 0.42f, 0.03f, 0.04f), Gold, new Vector3(-6, 0, 0));
            k.Layer = 0;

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

                // A domed cop with a rolled lip over two narrower lames, tipped outwards; a gold stud holds it.
                float px = (f.ShoulderX + 0.03f) * s;
                var tip = new Vector3(0, 0, -16f * s);
                k.Custom(b, PauldronMesh, new Vector3(px, sy + 0.05f, 0), new Vector3(0.4f, 0.36f, 0.44f), Steel, tip);
                k.Custom(b, PauldronMesh, new Vector3(px + 0.012f * s, sy - 0.03f, 0), new Vector3(0.36f, 0.34f, 0.4f), SteelDark, tip);
                k.Custom(b, PauldronMesh, new Vector3(px + 0.02f * s, sy - 0.1f, 0), new Vector3(0.31f, 0.3f, 0.35f), Steel, tip);
                k.Ball(b, new Vector3(px + 0.02f * s, sy + 0.2f, 0), new Vector3(0.08f, 0.05f, 0.08f), Gold, emission: 0.2f);
            }

            k.Layer = 0;
            KnightCape(f);
            if (f.Gear == Headgear.Helmet) Helmet(f);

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
            k.Can(shield, new Vector3(0, -0.012f, 0), new Vector3(r * 1.1f, 0.03f, r * 1.1f), Gold, emission: 0.1f);
            k.Ring(shield, new Vector3(0, 0.012f, 0), new Vector3(r * 0.98f, r * 0.62f, r * 0.98f), Gold, emission: 0.1f);
            k.Can(shield, new Vector3(0, 0.016f, 0), new Vector3(r * 0.96f, 0.03f, r * 0.96f), f.Crest);
            k.Ring(shield, new Vector3(0, 0.046f, 0), new Vector3(r * 0.36f, r * 0.18f, r * 0.36f), Gold, emission: 0.1f);
            k.Ball(shield, new Vector3(0, 0.045f, 0), new Vector3(0.17f, 0.12f, 0.17f), Gold, emission: 0.15f);
            for (int i = 0; i < 4; i++)
            {
                // Four spokes from the boss to the rim, each with a rivet at its end.
                float turn = i * 90f;
                var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                k.Box(shield, way * (r * 0.32f) + new Vector3(0, 0.045f, 0), new Vector3(0.055f, 0.022f, r * 0.27f), Gold, new Vector3(0, turn, 0), 0.1f);
                k.Ball(shield, Quaternion.Euler(0, 45f, 0) * way * (r * 0.41f) + new Vector3(0, 0.046f, 0), new Vector3(0.05f, 0.03f, 0.05f), Gold, emission: 0.1f);
            }

            // The back, which the fight camera sees: planks inside the gold rim, a cross bar and an arm strap.
            k.Can(shield, new Vector3(0, -0.05f, 0), new Vector3(r * 0.96f, 0.02f, r * 0.96f), Wood);
            for (int i = -1; i <= 1; i += 2) k.Box(shield, new Vector3(0.11f * i, -0.066f, 0), new Vector3(0.018f, 0.014f, r * 0.84f), WoodDark);
            k.Box(shield, new Vector3(0, -0.072f, 0), new Vector3(r * 0.86f, 0.024f, 0.075f), WoodDark);
            k.Box(shield, new Vector3(0, -0.085f, 0), new Vector3(0.1f, 0.03f, 0.3f), Leather);
            f.ShieldPivot = k.Pivot(shield, "Face", new Vector3(0, 0.07f, 0));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, under);
                k.Can(leg, new Vector3(0, -f.Hip * 0.64f, 0), new Vector3(f.LegT * 1.24f, 0.15f, f.LegT * 1.24f), Steel);
                k.Ball(leg, new Vector3(0, -f.Hip * 0.42f, 0.04f), new Vector3(f.LegT * 1.15f, 0.12f, f.LegT * 1.0f), SteelLight);
                k.Can(leg, new Vector3(0, -f.Hip * 0.2f, 0), new Vector3(f.LegT * 1.18f, 0.1f, f.LegT * 1.18f), Steel);
                Boot(f, leg, BootBrown, 0.07f, LeatherDark);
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
            // One flaring cloth, parted from the middle down, with a dark lining and a gold hem. Its folds open towards the hem.
            var whole = new Vector3(cw * 1.16f, len, 1f);
            var hang = new Vector3(0, 0.02f, -0.005f);
            k.Custom(cape, HeroShapes.Cape(true), hang, whole, f.Crest);
            k.Custom(cape, HeroShapes.CapeLining(true), hang, whole, f.CrestDark);
            bool ragged = f.T.Cape == CapeStyle.Tattered || f.T.Cape == CapeStyle.Torn;
            if (!ragged) k.Custom(cape, HeroShapes.CapeHem(true), hang, whole, Gold, default, 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = new Vector3(4, 5f * s, -2.5f * s);
                float px = (cw * 0.29f + 0.012f) * s;
                var hem = new Vector3(px, -len + 0.05f, -0.03f - HeroShapes.CapeDepth(1f) * -0.4f);
                Hem(f, cape, hem, cw * 0.5f, turn, f.Crest);
            }

            // Two gold clasps hold it to the shoulders.
            for (int s = -1; s <= 1; s += 2) k.Ball(cape, new Vector3(cw * 0.44f * s, -0.01f, 0.0f), new Vector3(0.09f, 0.09f, 0.06f), Gold, emission: 0.15f);

            GrandCollar(f, f.Body, new Vector3(0, f.NeckY - 0.04f, -d * 0.36f));

            // The family mark sits above the split, a gold ring round the bloodline's device.
            FamilyMark(f, cape, new Vector3(0, -len * 0.27f, HeroShapes.CapeDepth(0.29f) - 0.016f), 1.12f);
            k.Ball(cape, new Vector3(0, 0.005f, 0.03f), new Vector3(0.6f * CapeWidth(f), 0.1f, 0.15f), f.Crest);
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
            // Dome, a studded band, a wide turned-down brim and below it a neck guard that wraps the back of the head.
            k.Custom(h, DomeMesh, new Vector3(0, 0.25f, -0.04f), new Vector3(0.57f, 0.52f, 0.6f), Steel);
            k.Can(h, new Vector3(0, 0.285f, -0.038f), new Vector3(0.592f, 0.026f, 0.622f), SteelDark, new Vector3(-6, 0, 0));
            k.Custom(h, BrimMesh, new Vector3(0, 0.25f, -0.035f), new Vector3(0.585f, 0.75f, 0.61f), SteelLight, new Vector3(-6, 0, 0));
            k.Custom(h, NeckGuard, new Vector3(0, 0, -0.03f), Vector3.one, Steel);
            k.Custom(h, NeckGuardLip, new Vector3(0, 0, -0.03f), Vector3.one, SteelDark);
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 38f * Mathf.Deg2Rad;
                k.Ball(h, new Vector3(Mathf.Sin(a) * 0.298f, 0.285f - Mathf.Cos(a) * 0.03f, -0.038f - Mathf.Cos(a) * 0.313f), Vector3.one * 0.036f, Gold, emission: 0.15f);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(h, new Vector3(0.24f * s, 0.07f, 0.06f), new Vector3(0.05f, 0.24f, 0.15f), Steel, new Vector3(0, 0, 8f * s));
                k.Ball(h, new Vector3(0.275f * s, 0.16f, 0.02f), new Vector3(0.06f, 0.09f, 0.09f), Gold, emission: 0.2f);
            }

            // A gold diamond over the brow.
            k.Box(h, new Vector3(0, 0.3f, 0.262f), new Vector3(0.07f, 0.07f, 0.03f), Gold, new Vector3(-6, 0, 45), 0.2f);

            // A gold cup for the plume on the crown.
            k.Layer = HideLayer.Topper;
            k.Can(h, new Vector3(0, 0.5f, -0.05f), new Vector3(0.1f, 0.03f, 0.1f), Gold, emission: 0.15f);
            if (!f.PlumeOff)
            {
                PlumeColors(f, out var a0, out var b, out float glow);
                float big = f.T.Cape == CapeStyle.Grand ? 1.3f : 1f;
                if (glow <= 0f)
                {
                    // Horsehair takes the light better than the cape's wool: the same family colour, a step brighter.
                    a0 = Color.Lerp(f.Crest, Palette.Hex(0xFF6A8E), 0.16f);
                    b = f.CrestShade;
                }

                // Upright and curling back at the top; Sleepy's flops over to the shield side.
                var plume = k.Pivot(h, "Plume", new Vector3(0, 0.51f, -0.05f), Droop(f, new Vector3(-40, 0, 80)));
                // A crest of horsehair that rises from the cup and curls over backwards, narrower and darker towards the tip.
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f;
                    float a = Mathf.Lerp(80f, 232f, t) * Mathf.Deg2Rad;
                    var at = new Vector3(0, 0.105f + Mathf.Sin(a) * 0.1f, -0.085f + Mathf.Cos(a) * 0.12f + 0.02f);
                    if (i == 0) at = new Vector3(0, 0.05f, 0f);
                    float wide = Mathf.Lerp(0.15f, 0.08f, t);
                    k.Ball(plume, at * big, new Vector3(wide * 1.05f, wide * 1.15f, wide * 1.3f) * big, i % 2 == 0 ? a0 : b, new Vector3(-150f * t, 0, 0), glow);
                }

                for (int s = -1; s <= 1; s += 2)
                    k.Ball(plume, new Vector3(0.06f * s, 0.09f, -0.03f) * big, new Vector3(0.08f, 0.17f, 0.12f) * big, b, new Vector3(-24, 0, -18f * s), glow);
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
