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
            new Vector2(0.49f, -0.1f), new Vector2(0.5f, 0.06f), new Vector2(0.485f, 0.19f), new Vector2(0.44f, 0.31f), new Vector2(0.36f, 0.415f),
            new Vector2(0.25f, 0.49f), new Vector2(0.13f, 0.53f), new Vector2(0f, 0.545f),
        }, 30, false);

        /// <summary>The helmet's brim: a thick rolled band that slopes out a little, no wider than the shoulders' inner edge.</summary>
        private static Mesh BrimMesh => ShapeMeshes.Lathe("GD_HeroBrim", new[]
        {
            new Vector2(0.46f, -0.1f), new Vector2(0.56f, -0.125f), new Vector2(0.605f, -0.105f), new Vector2(0.622f, -0.06f),
            new Vector2(0.605f, -0.015f), new Vector2(0.56f, 0.015f), new Vector2(0.5f, 0.05f),
        }, 30, false);

        private static Mesh PlumeCup => ShapeMeshes.Lathe("GD_HeroPlumeCup", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.44f, -0.3f), new Vector2(0.3f, 0f), new Vector2(0.38f, 0.35f), new Vector2(0.44f, 0.5f), new Vector2(0.2f, 0.45f),
        }, 14, false);

        /// <summary>One of the three lames that guard the neck, each lapping over the next one down.</summary>
        private static Mesh NeckLame(int i) => i == 0
            ? SculptMeshes.Plate("GD_HeroNeckLame0", new[] { new Vector2(0.292f, 0.075f), new Vector2(0.284f, 0.13f), new Vector2(0.272f, 0.24f) }, new[] { new Vector2(104, 104), new Vector2(110, 110) }, 0.026f, 16)
            : i == 1
                ? SculptMeshes.Plate("GD_HeroNeckLame1", new[] { new Vector2(0.283f, -0.005f), new Vector2(0.272f, 0.04f), new Vector2(0.262f, 0.12f) }, new[] { new Vector2(94, 94), new Vector2(102, 102) }, 0.026f, 16)
                : SculptMeshes.Plate("GD_HeroNeckLame2", new[] { new Vector2(0.318f, -0.095f), new Vector2(0.283f, -0.05f), new Vector2(0.256f, 0.03f) }, new[] { new Vector2(78, 78), new Vector2(92, 92) }, 0.026f, 16);

        /// <summary>A cheek plate bent round the side of the face, narrowing to a rounded end by the jaw.</summary>
        private static Mesh CheekPlate => SculptMeshes.Plate("GD_HeroCheekPlate", new[]
        {
            new Vector2(0.243f, -0.105f), new Vector2(0.256f, -0.085f), new Vector2(0.268f, -0.02f), new Vector2(0.276f, 0.08f), new Vector2(0.282f, 0.21f),
        }, new[] { new Vector2(4, 4), new Vector2(13, 13), new Vector2(18, 18), new Vector2(17, 17), new Vector2(21, 21) }, 0.022f, 8);

        /// <summary>The cuirass: a broad chest over a narrow waist, flaring over the hips.</summary>
        private static Mesh CuirassMesh => SculptMeshes.Trunk("GD_HeroCuirass",
            new[] { 0.44f, 0.41f, 0.45f, 0.5f, 0.52f, 0.49f, 0.4f, 0.24f }, new[] { 0.45f, 0.42f, 0.46f, 0.52f, 0.54f, 0.48f, 0.36f, 0.22f }, 2.4f, 26);

        /// <summary>A coat, a robe's bodice or a vest: square shoulders over a waist.</summary>
        private static Mesh BodiceMesh => SculptMeshes.Trunk("GD_HeroBodice",
            new[] { 0.42f, 0.39f, 0.42f, 0.48f, 0.51f, 0.5f, 0.42f, 0.22f }, new[] { 0.44f, 0.41f, 0.44f, 0.5f, 0.52f, 0.46f, 0.36f, 0.22f }, 2.5f, 24);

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

        // ---------- Knight: plate, open helmet with a swept plume, sword and round shield ----------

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
            k.Custom(b, CuirassMesh, new Vector3(0, 0.44f, 0), new Vector3(w * 1.06f, 0.58f, d * 1.06f), Steel);
            // The tabard falls from the gorget over the chest to the belt, with a gold pin on it.
            float chest = d * 0.53f * 1.06f;
            k.Stroke(b, new[]
            {
                new Vector4(0, 0.7f, chest * 0.62f, w * 0.3f), new Vector4(0, 0.62f, chest * 0.9f, w * 0.31f), new Vector4(0, 0.5f, chest * 1.05f, w * 0.32f),
                new Vector4(0, 0.36f, chest * 1.0f, w * 0.33f), new Vector4(0, 0.2f, chest * 0.88f, w * 0.34f),
            }, 0.2f, Vector3.forward, f.Crest, 0f, 2, 8, 5f);
            k.Ball(b, new Vector3(0, 0.5f, chest * 1.05f + w * 0.03f), new Vector3(0.075f, 0.075f, 0.04f), Gold, emission: 0.25f);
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
            // Dome with a raised comb, a studded band over a thick rolled brim, and three lames that guard the neck.
            k.Custom(h, DomeMesh, new Vector3(0, 0.25f, -0.04f), new Vector3(0.57f, 0.52f, 0.6f), Steel);
            k.Stroke(h, new[]
            {
                new Vector4(0, 0.33f, 0.246f, 0.05f), new Vector4(0, 0.42f, 0.205f, 0.09f), new Vector4(0, 0.502f, 0.1f, 0.11f), new Vector4(0, 0.532f, -0.04f, 0.12f),
                new Vector4(0, 0.502f, -0.185f, 0.12f), new Vector4(0, 0.42f, -0.292f, 0.11f), new Vector4(0, 0.325f, -0.336f, 0.06f),
            }, 0.42f, Vector3.right, SteelLight, 0f, 2, 6);
            k.Custom(h, BrimMesh, new Vector3(0, 0.262f, -0.035f), new Vector3(0.585f, 0.62f, 0.61f), SteelLight, new Vector3(-8, 0, 0));
            k.Can(h, new Vector3(0, 0.3f, -0.038f), new Vector3(0.592f, 0.016f, 0.622f), SteelDark, new Vector3(-8, 0, 0));
            for (int i = 2; i >= 0; i--) k.Custom(h, NeckLame(i), new Vector3(0, 0, -0.03f), Vector3.one, i == 1 ? SteelDark : Steel);
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 38f * Mathf.Deg2Rad;
                k.Ball(h, new Vector3(Mathf.Sin(a) * 0.3f, 0.3f - Mathf.Cos(a) * 0.042f, -0.038f - Mathf.Cos(a) * 0.315f), new Vector3(0.04f, 0.04f, 0.034f), Gold, emission: 0.15f);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(h, CheekPlate, new Vector3(0, 0, 0.012f), Vector3.one, Steel, new Vector3(0, -113f * s, 0));
                // The roundel over the ear holds the cheek plate; its edge shows from behind.
                k.Can(h, new Vector3(0.288f * s, 0.135f, -0.012f), new Vector3(0.125f, 0.02f, 0.125f), Gold, new Vector3(0, 0, 90), 0.12f);
                k.Ball(h, new Vector3(0.31f * s, 0.135f, -0.012f), new Vector3(0.04f, 0.07f, 0.07f), SteelLight);
            }

            // A gold diamond over the brow.
            k.Box(h, new Vector3(0, 0.336f, 0.266f), new Vector3(0.075f, 0.075f, 0.03f), Gold, new Vector3(-8, 0, 45), 0.2f);

            // A gold cup for the plume on the crown.
            k.Layer = HideLayer.Topper;
            k.Custom(h, PlumeCup, new Vector3(0, 0.535f, -0.045f), new Vector3(0.13f, 0.07f, 0.13f), Gold, default, 0.15f);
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

                // Up out of the cup and swept back over the crown; Sleepy's flops over to the shield side.
                var plume = k.Pivot(h, "Plume", new Vector3(0, 0.555f, -0.045f), Droop(f, new Vector3(-10, 0, 62)));
                // Horsehair in five thick locks that part from the cup: seen from behind it is one crimson fall down the pale
                // dome, narrow enough to leave the enemy's face in the open. Each lock darkens towards its tip.
                var tipShade = Color.Lerp(b, Palette.Night, glow > 0f ? 0f : 0.3f);
                Vector4 P(float x, float y, float z, float wide) => new Vector4(x * big, y * big, z * big, wide * big);
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Fade(plume, new[] { P(0.012f * s, -0.01f, -0.005f, 0.06f), P(0.036f * s, 0.085f, -0.02f, 0.105f), P(0.068f * s, 0.12f, -0.12f, 0.13f), P(0.088f * s, 0.06f, -0.23f, 0.12f), P(0.092f * s, -0.055f, -0.3f, 0.085f), P(0.074f * s, -0.15f, -0.315f, 0.015f) },
                        0.8f, new Vector3(1, 0.4f * s, 0), b, tipShade, glow, 3, 7);
                    k.Fade(plume, new[] { P(0.01f * s, 0f, 0.01f, 0.055f), P(0.026f * s, 0.085f, 0.035f, 0.095f), P(0.042f * s, 0.13f, 0.075f, 0.085f), P(0.05f * s, 0.1f, 0.12f, 0.016f) },
                        0.85f, Vector3.right, a0, b, glow, 3, 7);
                }

                k.Fade(plume, new[] { P(0, -0.02f, 0, 0.07f), P(0, 0.11f, 0.004f, 0.14f), P(0, 0.175f, -0.095f, 0.17f), P(0, 0.125f, -0.225f, 0.165f), P(0, 0.0f, -0.325f, 0.135f), P(0.01f, -0.13f, -0.365f, 0.08f), P(0.02f, -0.21f, -0.355f, 0.015f) },
                    0.8f, Vector3.right, a0, tipShade, glow, 3, 8);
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
            k.Arc(pivot, at, Vector2.one * (0.108f * size), 0f, 360f, 22, new Vector2(0.027f, 0.03f) * size, Gold, default, 0.2f);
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

        /// <summary>The cloth over the shoulders: it runs from arm to arm over the root of the neck, so the sleeves hang from the coat.</summary>
        private static void Yoke(Frame f, Color cloth)
        {
            float x = f.ShoulderX;
            float y = f.ShoulderY;
            f.Kit.Stroke(f.Body, new[]
            {
                new Vector4(-x * 1.06f, y - 0.02f, 0, f.ArmT * 1.2f), new Vector4(-x * 0.62f, y + 0.055f, -0.005f, f.TorsoD * 0.66f), new Vector4(0, y + 0.1f, -0.01f, f.TorsoD * 0.76f),
                new Vector4(x * 0.62f, y + 0.055f, -0.005f, f.TorsoD * 0.66f), new Vector4(x * 1.06f, y - 0.02f, 0, f.ArmT * 1.2f),
            }, 0.62f, Vector3.up, cloth, 0f, 2, 10);
        }

        /// <summary>
        /// A strap over one shoulder and under the other arm, lying on the chest and on the back.
        /// <paramref name="side"/> is the shoulder it crosses, <paramref name="front"/> how far out it lies on the breastbone.
        /// </summary>
        private static void Strap(Frame f, int side, float wide, float front, Color color)
        {
            float x = f.TorsoW / 0.56f * side;
            float d = f.TorsoD;
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s > 0 ? front : d * 0.5f + 0.025f;
                f.Kit.Stroke(f.Body, new[]
                {
                    new Vector4(-0.27f * x, 0.07f, d * 0.2f * s, wide), new Vector4(-0.2f * x, 0.15f, d * 0.43f * s, wide), new Vector4(-0.06f * x, 0.33f, z * s, wide), new Vector4(0.07f * x, 0.49f, z * s, wide),
                    new Vector4(0.165f * x, 0.62f, d * 0.41f * s, wide), new Vector4(0.2f * x, 0.7f, d * 0.12f * s, wide), new Vector4(0.2f * x, 0.71f, -0.01f * s, wide),
                }, 0.34f, Vector3.forward * s, color, 0f, 2, 8, 4f);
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
