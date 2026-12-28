using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Brute's outfit: bare arms, fur shoulders and a round hide plate on the back. The shared parts are in HeroOutfits.cs.</summary>
    public sealed partial class HeroModelFactory
    {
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
            var bracer = Palette.Hex(0x553A2B);
            var cuff = Palette.Hex(0xE2D3BE);

            // A V-shaped bare torso: big chest, narrower waist.
            k.Pill(b, new Vector3(0, 0.2f, 0), new Vector3(w * 0.8f, 0.22f, d * 0.85f), skin);
            k.Ball(b, new Vector3(0, 0.48f, 0), new Vector3(w * 1.1f, 0.56f, d * 1.02f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                // One broad, shallow muscle each side, and two flat strokes of ochre war paint lying on it.
                k.Ball(b, new Vector3(0.19f * s, 0.52f, d * 0.24f), new Vector3(0.44f, 0.3f, 0.3f), skin, new Vector3(0, 0, -8f * s));
                for (int i = 0; i < 2; i++)
                {
                    float y = 0.5f + i * 0.065f;
                    k.Box(b, new Vector3(0.2f * s, y, d * 0.24f + 0.142f - i * 0.012f), new Vector3(0.17f - i * 0.03f, 0.028f, 0.03f), Ochre, new Vector3(-10f - i * 12f, 16f * s, 16f * s));
                }

                // Shoulder blades: two soft planes that frame the hide plate from behind.
                k.Ball(b, new Vector3(0.27f * s, 0.5f, -d * 0.3f), new Vector3(0.34f, 0.36f, 0.24f), skin, new Vector3(0, 0, 14f * s));
            }

            if (f.Belly > 0f) k.Ball(b, new Vector3(0, 0.25f, 0.08f), new Vector3(w * 0.9f, 0.42f, d + f.Belly * 1.5f), skin);
            k.Pill(b, new Vector3(0, 0.03f, 0), new Vector3(w * 0.84f, 0.16f, d * 0.86f), pants);
            k.Can(b, new Vector3(0, 0.09f, 0), new Vector3(w * 0.88f, 0.05f, d * 0.9f), bracer);
            Belt(f, LeatherDark, Palette.Hex(0xE8DCC0), 0.1f);
            // The apron in front and the loin cloth behind, both in the family's colour, gathered at the belt, with a gold hem.
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(0, 0.05f, (d * 0.43f + f.Belly * 0.5f) * s);
                var cloth = new Vector3(0.36f, 0.4f, 0.55f);
                var turn = new Vector3(0, s < 0 ? 0f : 180f, 0);
                k.Custom(b, HeroShapes.Cape(false), at, cloth, f.Crest, turn);
                k.Custom(b, HeroShapes.CapeLining(false), at, cloth, f.CrestDark, turn);
                k.Custom(b, HeroShapes.CapeBand(false, 0.88f, 1.02f), at, cloth, Gold, turn, 0.1f);
            }

            // Fur over the shoulders only, in two rows of locks combed out from the neck: the chest shows in front, the hide plate behind.
            k.Layer = HideLayer.Shoulders;
            var furDark = Color.Lerp(fur, Palette.Night, 0.35f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    bool low = i >= 5;
                    float across = low ? (i - 6.5f) / 2.2f : (i - 2) / 2.2f;
                    float z = -0.02f - across * (low ? 0.2f : 0.17f);
                    float x = f.ShoulderX * s;
                    float y = f.ShoulderY + (low ? 0.115f : 0.165f) - 0.05f * across * across;
                    float reach = (low ? 1.17f : 0.98f) + 0.03f * Mathf.Sin(i * 2.7f);
                    Strand(k, b, 0.215f, 0.55f, new Vector3(0.45f * s, 1, 0), low ? fur : furLight, furDark, new Vector3(x * 0.42f, y + 0.0f, z * 0.7f), new Vector3(x * 0.66f, y + 0.045f, z), new Vector3(x * reach * 0.88f, y - 0.005f, z * 1.12f), new Vector3(x * reach * 1.0f, y - 0.15f, z * 1.26f));
                }
            }

            k.Layer = 0;
            BruteHidePlate(f);
            GrandCollar(f, b, new Vector3(0, f.NeckY - 0.02f, -d * 0.3f));

            // Topknot on every brute, whatever else the hair does.
            var h = f.Head;
            var knot = k.Pivot(h, "Topknot", new Vector3(0, 0.42f, -0.05f));
            k.Layer = HideLayer.HairTop;
            var hairDark = Color.Lerp(f.Hair, Palette.Hex(0x1C1020), 0.4f);
            var hairLight = Color.Lerp(f.Hair, Palette.Hex(0xFFD9A0), 0.19f);
            k.Ball(knot, new Vector3(0, 0.035f, 0), new Vector3(0.17f, 0.16f, 0.17f), f.Hair);
            k.Can(knot, new Vector3(0, -0.04f, 0), new Vector3(0.12f, 0.028f, 0.12f), f.Crest);
            // The ends spring out of the knot and fall back over the crown.
            for (int i = -1; i <= 1; i++)
            {
                Strand(k, knot, i == 0 ? 0.1f : 0.08f, 0.75f, new Vector3(0, 1, -0.4f), i == 0 ? hairLight : f.Hair, hairDark, new Vector3(0.02f * i, 0.09f, 0f), new Vector3(0.05f * i, 0.135f, -0.06f), new Vector3(0.085f * i, 0.105f, -0.145f), new Vector3(0.1f * i, 0.0f - 0.02f * i * i, -0.2f + 0.03f * i * i));
            }

            Sway(f, knot, 3f, 0.5f, 0.5f);
            k.Layer = 0;
            // Heavy brow ridge and face paint: two claw stripes down each cheek.
            k.Stroke(h, new[]
            {
                new Vector4(-0.185f, 0.185f, 0.15f, 0.03f), new Vector4(-0.1f, 0.213f, 0.215f, 0.058f), new Vector4(0, 0.196f, 0.238f, 0.05f), new Vector4(0.1f, 0.213f, 0.215f, 0.058f), new Vector4(0.185f, 0.185f, 0.15f, 0.03f),
            }, 0.8f, Vector3.forward, SkinDeep(f), SkinGlow, 3, 8);
            // A full beard covers the cheeks, and the paint with them.
            bool bearded = f.BeardStyle == BeardStyle.Full || f.BeardStyle == BeardStyle.Long;
            for (int s = -1; s <= 1 && !bearded; s += 2)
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
                k.Can(arm, new Vector3(0, -f.ArmLen * 0.72f, 0), new Vector3(f.ArmT * 1.12f, 0.034f, f.ArmT * 1.12f), Gold, emission: 0.08f);
                k.Can(arm, new Vector3(0, -f.ArmLen * 0.72f, 0), new Vector3(f.ArmT * 1.15f, 0.013f, f.ArmT * 1.15f), f.Crest);
                k.Can(arm, new Vector3(0, -f.ArmLen * 1.6f, 0), new Vector3(f.ArmT * 1.22f, 0.105f, f.ArmT * 1.22f), bracer);
                for (int i = -1; i <= 1; i += 2)
                {
                    // Rolled edges top and bottom, a rivet each side.
                    k.Ring(arm, new Vector3(0, -f.ArmLen * 1.6f + 0.1f * i, 0), new Vector3(f.ArmT * 1.16f, 0.13f, f.ArmT * 1.16f), LeatherDark);
                    k.Ball(arm, new Vector3(f.ArmT * 0.6f * i, -f.ArmLen * 1.6f, 0), Vector3.one * 0.05f, Steel);
                }
            }

            f.HandSize = 0.21f;
            Hand(f, f.WeaponHand, skin, 90f);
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
                // A double bit: each blade a half-moon cut from thick plate, a bright ground edge along its curve.
                var away = new Vector3(s > 0 ? 0 : 180, 0, 0);
                k.Custom(axe, AxeBit, new Vector3(0, 0.05f * s, 0.92f), new Vector3(0.056f, 1f, 1f), BladeDark, away);
                k.Custom(axe, AxeEdge, new Vector3(0, 0.05f * s, 0.92f), new Vector3(0.034f, 1f, 1f), Blade, away, 0.1f);
            }

            k.Cone(axe, new Vector3(0, 0, 1.08f), new Vector3(0.08f, 0.14f, 0.08f), BladeDark, new Vector3(90, 0, 0));
            k.Layer = 0;
            f.SparkPivot = k.Pivot(axe, "Spark", new Vector3(0, 0, 0.6f));
            f.TipPivot = k.Pivot(axe, "Tip", new Vector3(0, 0.36f, 0.92f));

            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Leg(f, s, pants);
                // A white fur cuff round the boot, its locks hanging over the ankle.
                k.Custom(leg, FurCuff, new Vector3(0, -f.Hip + 0.215f, 0), new Vector3(f.LegT * 1.62f, 0.15f, f.LegT * 1.62f), cuff);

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

        private static Mesh FurCuff => SculptMeshes.Fur("GD_HeroFurCuff", new[]
        {
            new Vector2(0.5f, -0.4f), new Vector2(0.535f, -0.1f), new Vector2(0.49f, 0.3f), new Vector2(0.36f, 0.5f),
        }, 9, 0.42f);

        /// <summary>A shallow dome lying on the XZ plane, one unit wide.</summary>
        private static Mesh HideMesh => ShapeMeshes.Lathe("GD_HeroHide", new[]
        {
            new Vector2(0.5f, -0.08f), new Vector2(0.5f, 0.04f), new Vector2(0.45f, 0.11f), new Vector2(0.34f, 0.18f),
            new Vector2(0.18f, 0.235f), new Vector2(0f, 0.255f),
        }, 26, false);

        /// <summary>Half of a double axe: narrow at the haft, flaring to a curved edge. It lies in the YZ plane, one unit thick along X.</summary>
        private static Mesh AxeBit => HeroShapes.Plate("GD_HeroAxeBit", new[]
        {
            new Vector2(-0.075f, 0f), new Vector2(-0.09f, 0.09f), new Vector2(-0.16f, 0.19f), new Vector2(-0.235f, 0.25f),
            new Vector2(-0.16f, 0.315f), new Vector2(-0.06f, 0.345f), new Vector2(0.06f, 0.345f), new Vector2(0.16f, 0.315f),
            new Vector2(0.235f, 0.25f), new Vector2(0.16f, 0.19f), new Vector2(0.09f, 0.09f), new Vector2(0.075f, 0f),
        });

        private static Mesh AxeEdge => HeroShapes.Plate("GD_HeroAxeEdge", new[]
        {
            new Vector2(-0.262f, 0.262f), new Vector2(-0.17f, 0.35f), new Vector2(-0.065f, 0.385f), new Vector2(0.065f, 0.385f),
            new Vector2(0.17f, 0.35f), new Vector2(0.262f, 0.262f), new Vector2(0.25f, 0.235f), new Vector2(0.16f, 0.3f), new Vector2(0.06f, 0.33f),
            new Vector2(-0.06f, 0.33f), new Vector2(-0.16f, 0.3f), new Vector2(-0.25f, 0.235f),
        });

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
            // Smaller than the back it hangs on: the wide shoulders make the outline, the plate sits between them.
            float size = 0.62f * CapeWidth(f) * Mathf.Lerp(1f, CapeLength(f), 0.5f);
            var plate = k.Pivot(f.Body, "Pelt", new Vector3(0, f.ShoulderY - 0.08f, -d * 0.5f - 0.05f));
            var face = new Vector3(-90, 0, 0);
            k.Custom(plate, HideMesh, new Vector3(0, 0, 0.0f), new Vector3(size, size * 0.62f, size), hide, face);
            k.Ring(plate, new Vector3(0, 0, -0.022f), new Vector3(size * 0.96f, 0.36f, size * 0.96f), hideDark, face);
            for (int i = 0; i < 12; i++)
            {
                // Stitches over the rim.
                float a = (i + 0.5f) * 30f;
                var way = Quaternion.Euler(0, 0, a) * Vector3.right;
                k.Box(plate, way * (size * 0.485f) + new Vector3(0, 0, -0.058f), new Vector3(0.05f, 0.018f, 0.018f), hideLight, new Vector3(0, 0, a));
            }

            for (int i = 0; i < 3; i++)
            {
                // Three claw strokes carved across the dome, each cut with a lit lower lip.
                float y = (0.17f - i * 0.17f) * size;
                float span = (i == 1 ? 0.66f : 0.52f) * size;
                var tilt = new Vector3(0, 0, 14f - i * 3f);
                float z = -size * (i == 1 ? 0.152f : 0.136f);
                k.Box(plate, new Vector3(0.01f, y, z), new Vector3(span, 0.036f, 0.04f), hideDark, tilt);
                k.Box(plate, new Vector3(0.012f, y - 0.03f, z + 0.002f), new Vector3(span * 0.92f, 0.016f, 0.04f), hideLight, tilt);
            }

            for (int i = -2; i <= 2; i++)
            {
                // Teeth sewn along the lower edge.
                float a = i * 17f * Mathf.Deg2Rad;
                k.Cone(plate, new Vector3(Mathf.Sin(a) * size * 0.53f, -Mathf.Cos(a) * size * 0.53f - 0.02f, -0.03f), new Vector3(0.055f, 0.1f, 0.035f), Ivory, new Vector3(0, 0, 180f + i * 17f));
            }

            // Straps from the plate's top edge over both shoulders, and a buckle in the middle.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(plate, new Vector3(0.2f * size * s, size * 0.46f, 0.05f), new Vector3(0.09f, 0.24f, 0.03f), LeatherDark, new Vector3(-40, 0, -12f * s));
            }

            k.Box(plate, new Vector3(0, size * 0.5f, -0.045f), new Vector3(0.12f, 0.07f, 0.04f), Gold, emission: 0.1f);
            Hem(f, plate, new Vector3(0, -size * 0.48f, -0.06f), size * 0.7f, Vector3.zero, hide);
            Sway(f, plate, 1.2f, 0.35f, 0.3f);
        }
    }
}
