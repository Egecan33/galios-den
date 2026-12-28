using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Alchemist's outfit: a robe and apron, goggles, and a pack with a copper retort. The shared parts are in HeroOutfits.cs.</summary>
    public sealed partial class HeroModelFactory
    {
        // ---------- Alchemist: robe, apron, goggles, teal focus vials, a pack with a copper retort, short staff ----------

        private static readonly Color Amber = Palette.Hex(0xFF9A2E);
        private static readonly Color CapFelt = Palette.Hex(0x744836);
        private static readonly Color PackSide = Palette.Hex(0x855645);
        private static readonly Color PackDark = Palette.Hex(0x573630);
        private static readonly Color LampWood = Palette.Hex(0xCB8C3E);

        /// <summary>The robe's skirt: twelve pressed pleats that fall from the waist and swing out to the hem, one unit wide and tall.</summary>
        private static Mesh SkirtMesh => SculptMeshes.Skirt("GD_AlchemistSkirt", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.405f, -0.16f), new Vector2(0.33f, 0.16f), new Vector2(0.27f, 0.5f),
        }, 12, 0.07f);

        /// <summary>The apron in the skirt's own measure (radius against height), so it lies on the pleats: bib, waist, long front.</summary>
        private static Mesh ApronMesh => SculptMeshes.Plate("GD_AlchemistApron", new[]
        {
            new Vector2(0.52f, -0.4f), new Vector2(0.475f, -0.28f), new Vector2(0.42f, -0.14f), new Vector2(0.365f, 0.02f), new Vector2(0.325f, 0.14f), new Vector2(0.325f, 0.28f), new Vector2(0.332f, 0.42f), new Vector2(0.318f, 0.56f),
        }, new[] { new Vector2(38, 38), new Vector2(38, 38), new Vector2(38, 38), new Vector2(38, 38), new Vector2(36, 36), new Vector2(30, 30), new Vector2(28, 28), new Vector2(25, 25) }, 0.03f, 10);

        private static Mesh ApronHem => SculptMeshes.Plate("GD_AlchemistApronHem", new[] { new Vector2(0.534f, -0.415f), new Vector2(0.522f, -0.36f) }, new[] { new Vector2(38.6f, 38.6f), new Vector2(38.6f, 38.6f) }, 0.03f, 10);

        private static Mesh ApronPocket => SculptMeshes.Plate("GD_AlchemistApronPocket", new[] { new Vector2(0.425f, -0.11f), new Vector2(0.4f, -0.04f), new Vector2(0.382f, 0.01f) }, new[] { new Vector2(19, 19), new Vector2(20, 20), new Vector2(20, 20) }, 0.03f, 6);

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
            k.Custom(b, BodiceMesh, new Vector3(0, 0.38f, 0), new Vector3(w * 1.04f, 0.76f, d * 1.0f), robe);
            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.26f, 0.06f), new Vector3(w * 0.95f, 0.42f, d + f.Belly * 1.6f), robe);
            k.Custom(b, SkirtMesh, new Vector3(0, -0.11f, 0), new Vector3(w * 1.52f, 0.68f, d * 1.66f), robe);
            k.Ring(b, new Vector3(0, -0.44f, 0), new Vector3(w * 1.47f, 0.3f, d * 1.6f), Gold, emission: 0.15f);
            Hem(f, b, new Vector3(0, -0.42f, -d * 0.8f), w * 0.9f, new Vector3(0, 180, 0), robe);

            // The apron in the family colour, bent round the front from the chest to the shins, tied at the back.
            Yoke(f, robe);
            float front = d * 0.5f + f.Belly;
            var round = new Vector3(w * 1.52f + f.Belly * 1.2f, 1f, d * 1.66f + f.Belly * 2.4f);
            var turned = new Vector3(0, 180, 0);
            k.Custom(b, ApronMesh, Vector3.zero, round, apron, turned);
            k.Custom(b, ApronHem, Vector3.zero, round, apronDark, turned);
            k.Custom(b, ApronPocket, Vector3.zero, round, apronDark, turned);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Stroke(b, new[] { new Vector4(0.1f * s, 0.55f, d * 0.5f, 0.035f), new Vector4(0.13f * s, 0.66f, d * 0.4f, 0.035f), new Vector4(0.14f * s, 0.725f, d * 0.1f, 0.035f), new Vector4(0.13f * s, 0.7f, -d * 0.2f, 0.035f) },
                    0.5f, Vector3.forward, apronDark, 0f, 2, 6);
            }

            Belt(f, apronDark, brass, 0.05f);
            k.Ball(b, new Vector3(0, f.BeltY, -f.BeltRz - 0.02f), new Vector3(0.12f, 0.08f, 0.06f), apron);

            // Bandolier from the weapon shoulder to the off hip, with amber and teal vials by turns that sway on their own.
            const float strapTilt = 38f;
            var dir = new Vector3(-Mathf.Sin(strapTilt * Mathf.Deg2Rad), Mathf.Cos(strapTilt * Mathf.Deg2Rad), 0);
            float strapZ = d * 0.5f + 0.04f + f.Belly * 0.6f;
            Strap(f, -1, 0.08f, strapZ, LeatherDark);
            // All four vials hang from one bone, so the bandolier is one mesh that jiggles as one.
            var bandolier = k.Pivot(b, "Bandolier", new Vector3(0, 0.4f, strapZ + 0.03f));
            for (int i = 0; i < 4; i++)
            {
                float t = -0.24f + i * 0.16f;
                var at = dir * t;
                k.Can(bandolier, at + new Vector3(0, 0.0f, 0), new Vector3(0.03f, 0.03f, 0.03f), Ivory);
                k.Can(bandolier, at + new Vector3(0, -0.04f, 0.01f), new Vector3(0.035f, 0.025f, 0.035f), Palette.Hex(0xBFE8F2));
                k.Ball(bandolier, at + new Vector3(0, -0.1f, 0.02f), new Vector3(0.1f, 0.11f, 0.09f), i % 2 == 0 ? Amber : Teal, emission: 0.55f);
                k.Ball(bandolier, at + new Vector3(0.018f, -0.08f, 0.055f), new Vector3(0.02f, 0.03f, 0.01f), Color.white, emission: 1.5f);
            }

            Sway(f, bandolier, 3f, 0.8f, 0.9f);

            AlchemistPack(f, brass);

            // A soft felt cap with a rolled brim, goggles pushed up on it.
            var h = f.Head;
            k.Layer = HideLayer.HairTop;
            k.Ball(h, new Vector3(0, 0.285f, -0.055f), new Vector3(0.59f, 0.37f, 0.59f), CapFelt, new Vector3(-10, 0, 0));
            k.Ring(h, new Vector3(0, 0.27f, -0.02f), new Vector3(0.57f, 0.36f, 0.57f), PackDark, new Vector3(-14, 0, 0));
            k.Ball(h, new Vector3(0, 0.467f, -0.087f), new Vector3(0.09f, 0.035f, 0.09f), PackDark);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(h, new Vector3(0.09f * s, 0.388f, 0.208f), new Vector3(0.145f, 0.035f, 0.145f), brass, new Vector3(56, 0, 0), 0.15f);
                k.Can(h, new Vector3(0.09f * s, 0.406f, 0.235f), new Vector3(0.105f, 0.01f, 0.105f), Palette.Hex(0x8FC8D8), new Vector3(56, 0, 0), 0.3f);
                k.Ball(h, new Vector3(0.09f * s - 0.02f, 0.426f, 0.238f), new Vector3(0.03f, 0.022f, 0.02f), Color.white, emission: 0.4f);
            }

            k.Box(h, new Vector3(0, 0.394f, 0.218f), new Vector3(0.05f, 0.03f, 0.03f), LeatherDark, new Vector3(-34, 0, 0));

            k.Layer = 0;
            f.HeadTop = 0.46f;
            f.FeatherAt = new Vector3(-0.22f, 0.33f, -0.05f);

            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? f.WeaponArm : f.OffArm;
                UpperArm(f, arm, robe, f.ArmT * 1.05f);
                // A gathered shoulder over a dark seam, a band at the elbow and a bell cuff.
                k.Ball(arm, new Vector3(0, -0.01f, 0), new Vector3(f.ArmT * 1.55f, f.ArmT * 1.3f, f.ArmT * 1.5f), robe);
                k.Can(arm, new Vector3(0, -f.ArmT * 0.62f, 0), new Vector3(f.ArmT * 1.2f, 0.012f, f.ArmT * 1.2f), robeDark);
                k.Can(arm, new Vector3(0, -f.ArmLen * 1.2f, 0), new Vector3(f.ArmT * 1.14f, 0.02f, f.ArmT * 1.14f), robeDark);
                k.Cone(arm, new Vector3(0, -f.ArmLen * 1.8f, 0), new Vector3(f.ArmT * 1.9f, 0.18f, f.ArmT * 1.9f), robe);
                k.Ring(arm, new Vector3(0, -f.ArmLen * 1.8f - 0.08f, 0), new Vector3(f.ArmT * 1.85f, 0.25f, f.ArmT * 1.85f), Gold, emission: 0.15f);
            }

            Hand(f, f.WeaponHand, f.Skin, 90f);
            Hand(f, f.OffHand, f.Skin);

            // A short staff: a brass head like a lantern's cap with a teal light at its end.
            var staff = k.Pivot(f.WeaponHand, "Staff", new Vector3(0.03f, 0, 0.02f), new Vector3(90, 0, 0));
            k.Layer = HideLayer.Weapon;
            k.Can(staff, new Vector3(0, 0, 0.4f), new Vector3(0.055f, 0.46f, 0.055f), Wood, new Vector3(90, 0, 0));
            k.Can(staff, new Vector3(0, 0, 0.36f), new Vector3(0.066f, 0.02f, 0.066f), LeatherDark, new Vector3(90, 0, 0));
            k.Can(staff, new Vector3(0, 0, 0.81f), new Vector3(0.085f, 0.018f, 0.085f), brass, new Vector3(90, 0, 0));
            k.Can(staff, new Vector3(0, 0, 0.88f), new Vector3(0.13f, 0.055f, 0.13f), LampWood, new Vector3(90, 0, 0));
            k.Can(staff, new Vector3(0, 0, 0.93f), new Vector3(0.145f, 0.014f, 0.145f), brass, new Vector3(90, 0, 0));
            k.Ball(staff, new Vector3(0, 0, 0.965f), new Vector3(0.1f, 0.1f, 0.11f), Teal, emission: 0.9f);
            k.Can(staff, new Vector3(0, 0, -0.05f), new Vector3(0.07f, 0.03f, 0.07f), brass, new Vector3(90, 0, 0));
            k.Layer = 0;
            f.SparkPivot = k.Pivot(staff, "Spark", new Vector3(0, 0, 0.5f));
            f.TipPivot = k.Pivot(staff, "Tip", new Vector3(0, 0, 0.98f));

            // A flask ready in the off hand.
            k.Ball(f.OffHand, new Vector3(0, -0.07f, 0.05f), new Vector3(0.11f, 0.12f, 0.11f), Amber, emission: 0.5f);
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
        /// A square pack with an overhanging lid, a flap and a brass knob; on
        /// the lid a copper retort, amber draught glowing in it, its neck bent
        /// toward the weapon side (it puffs now and then); and a wooden lamp
        /// on an arm beside the head with a teal light under it. Everything
        /// sits behind the head and clear of the hands.
        /// </summary>
        private static void AlchemistPack(Frame f, Color brass)
        {
            var k = f.Kit;
            var b = f.Body;
            float back = -f.TorsoD * 0.5f - 0.15f;
            k.Box(b, new Vector3(0, 0.38f, back), new Vector3(0.45f, 0.5f, 0.26f), PackSide);
            k.Box(b, new Vector3(0, 0.15f, back), new Vector3(0.465f, 0.05f, 0.275f), PackDark);
            k.Box(b, new Vector3(0, 0.655f, back - 0.005f), new Vector3(0.52f, 0.085f, 0.32f), PackSide);
            k.Box(b, new Vector3(0, 0.605f, back - 0.002f), new Vector3(0.475f, 0.025f, 0.285f), PackDark);
            k.Box(b, new Vector3(0, 0.39f, back - 0.132f), new Vector3(0.3f, 0.22f, 0.025f), PackDark);
            k.Box(b, new Vector3(0, 0.395f, back - 0.145f), new Vector3(0.255f, 0.175f, 0.03f), PackSide);
            k.Can(b, new Vector3(0, 0.39f, back - 0.16f), new Vector3(0.075f, 0.01f, 0.075f), PackDark, new Vector3(90, 0, 0));
            k.Ball(b, new Vector3(0, 0.39f, back - 0.178f), Vector3.one * 0.06f, brass, emission: 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                // A pouch on each side, with its own button.
                k.Ball(b, new Vector3(0.235f * s, 0.33f, back - 0.01f), new Vector3(0.12f, 0.2f, 0.19f), PackDark);
                k.Ball(b, new Vector3(0.292f * s, 0.34f, back - 0.02f), Vector3.one * 0.03f, brass);
            }

            // The retort stands on a brass dish in the middle of the lid.
            var bulb = new Vector3(0, 0.83f, back - 0.075f);
            k.Can(b, bulb + new Vector3(0, -0.12f, 0), new Vector3(0.16f, 0.018f, 0.16f), brass);
            k.Can(b, bulb + new Vector3(0, -0.095f, 0), new Vector3(0.34f, 0.014f, 0.34f), brass, emission: 0.1f);
            k.Ball(b, bulb, new Vector3(0.29f, 0.24f, 0.29f), Copper, emission: 0.06f);
            k.Ball(b, bulb + new Vector3(0, -0.035f, 0), new Vector3(0.306f, 0.16f, 0.306f), Amber, emission: 0.5f);
            k.Cone(b, bulb + new Vector3(0, 0.15f, 0), new Vector3(0.2f, 0.17f, 0.2f), Copper);
            k.Ball(b, bulb + new Vector3(-0.055f, 0.07f, -0.105f), new Vector3(0.05f, 0.05f, 0.03f), Color.Lerp(Copper, Color.white, 0.5f), emission: 0.15f);
            var elbow = bulb + new Vector3(0, 0.275f, 0);
            var spout = bulb + new Vector3(0.235f, 0.36f, -0.01f);
            Strut(k, b, bulb + new Vector3(0, 0.15f, 0), elbow, 0.055f, Copper);
            k.Ball(b, elbow, Vector3.one * 0.08f, Copper);
            Strut(k, b, elbow, spout, 0.045f, Copper);
            Strut(k, b, Vector3.Lerp(elbow, spout, 0.88f), Vector3.Lerp(elbow, spout, 1.06f), 0.062f, brass);
            f.StillTop = spout + new Vector3(0.02f, 0.01f, 0);

            // The lamp hangs on a brass arm beside the head, on the weapon side.
            var lamp = new Vector3(0.36f, 0.89f, back + 0.03f);
            Strut(k, b, new Vector3(0.21f, 0.66f, back + 0.02f), new Vector3(0.33f, 0.76f, back + 0.03f), 0.03f, brass);
            Strut(k, b, new Vector3(0.33f, 0.75f, back + 0.03f), lamp, 0.03f, brass);
            k.Box(b, lamp, new Vector3(0.17f, 0.15f, 0.17f), LampWood);
            k.Box(b, lamp + new Vector3(0, 0.068f, 0), new Vector3(0.185f, 0.03f, 0.185f), brass);
            k.Box(b, lamp + new Vector3(0, -0.005f, 0), new Vector3(0.176f, 0.014f, 0.176f), PackDark);
            k.Can(b, lamp + new Vector3(0, -0.082f, -0.02f), new Vector3(0.08f, 0.014f, 0.08f), brass);
            k.Ball(b, lamp + new Vector3(0, -0.125f, -0.02f), new Vector3(0.105f, 0.105f, 0.105f), Teal, emission: 0.8f);
        }

        /// <summary>A round bar between two points.</summary>
        private static void Strut(HeroKit k, Transform pivot, Vector3 from, Vector3 to, float thick, Color color)
        {
            var along = to - from;
            k.Can(pivot, (from + to) * 0.5f, new Vector3(thick, along.magnitude * 0.5f, thick), color, Quaternion.FromToRotation(Vector3.up, along).eulerAngles);
        }
    }
}
