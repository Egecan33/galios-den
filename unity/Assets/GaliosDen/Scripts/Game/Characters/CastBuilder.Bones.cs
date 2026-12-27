using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The rank and file of the Crypt: a skeleton who hits you with his own left arm, and has corked his spikes for safety.</summary>
    public sealed partial class CastBuilder
    {
        private static readonly Color BoneLight = Palette.Hex(0xF3E8C6);
        private static readonly Color BoneShade = Palette.Hex(0xC4B189);
        private static readonly Color BoneJoint = Palette.Hex(0xA08C6A);
        private static readonly Color BoneHollow = Palette.Hex(0x22143A);

        // ---------- Skeleton: armed, in a manner of speaking ----------

        private CharacterRig Skeleton(Transform parent)
        {
            var ribbon = Palette.Hex(0xE0483E);
            var ribbonDark = Palette.Hex(0x9C2A34);
            var belt = Palette.Hex(0x8A4B2E);
            var f = Begin(parent, "Undead");
            var k = f.Kit;
            var rig = f.Rig;

            var body = f.Part(f.Root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;

            // The hip bone: two flared wings, the arch below them with dark in between, and a tail bone.
            k.Custom(body, DotMesh, new Vector3(0, 0.02f, 0f), new Vector3(0.24f, 0.13f, 0.1f), BoneHollow);
            for (int s = -1; s <= 1; s += 2)
            {
                Lump(k, body, new Vector3(0.135f * s, 0.1f, 0.01f), new Vector3(0.15f, 0.25f, 0.17f), BoneLight, new Vector3(-10, 0, -38f * s));
                k.Custom(body, DotMesh, new Vector3(0.115f * s, 0.1f, -0.05f), new Vector3(0.085f, 0.16f, 0.08f), BoneShade, new Vector3(-10, 0, -38f * s));
                k.Custom(body, DotMesh, new Vector3(0.155f * s, -0.01f, 0f), new Vector3(0.13f, 0.13f, 0.13f), BoneShade);
                Between(k, body, DigitMesh, new Vector3(0.155f * s, 0.01f, -0.05f), new Vector3(0, -0.055f, -0.065f), 0.062f, BoneLight);
            }

            Between(k, body, ClawMesh, new Vector3(0, 0.12f, -0.02f), new Vector3(0, -0.02f, -0.05f), 0.12f, BoneShade);

            // The spine, a knob at a time.
            for (int i = 0; i < 10; i++)
            {
                float y = 0.12f + i * 0.075f;
                float z = i < 3 ? 0.01f + i * 0.03f : i < 7 ? 0.125f : 0.09f - (i - 7) * 0.03f;
                k.Custom(body, DotMesh, new Vector3(0, y, z), new Vector3(0.135f, 0.078f, 0.125f), i % 2 == 0 ? BoneLight : BoneShade);
                if (i > 1 && i < 7) k.Cone(body, new Vector3(0, y, z + 0.07f), new Vector3(0.05f, 0.08f, 0.05f), BoneShade, new Vector3(110, 0, 0));
            }

            // Four pairs of ribs round the dark; the last pair floats.
            Lump(k, body, new Vector3(0, 0.47f, 0.015f), new Vector3(0.4f, 0.46f, 0.27f), BoneHollow);
            for (int i = 0; i < 4; i++)
            {
                float wide = i == 0 ? 0.215f : i == 1 ? 0.262f : i == 2 ? 0.268f : 0.235f;
                float y = 0.645f - i * 0.098f;
                for (int s = -1; s <= 1; s += 2) k.Custom(body, RibMesh(i, s, wide), new Vector3(0, y, 0), Vector3.one, i % 2 == 0 ? BoneLight : Palette.Hex(0xE6D8B2));
            }

            k.Block(body, new Vector3(0, 0.59f, -0.185f), new Vector3(0.12f, 0.1f, 0.05f), BoneLight, new Vector3(-8, 0, 0), 0f, 0.016f);
            for (int i = 0; i < 3; i++) Lump(k, body, new Vector3(0, 0.51f - i * 0.062f, -0.196f), new Vector3(0.088f, 0.078f, 0.055f), i % 2 == 0 ? BoneShade : BoneLight);
            Between(k, body, ClawMesh, new Vector3(0, 0.37f, -0.2f), new Vector3(0, 0.28f, -0.185f), 0.065f, BoneLight);
            for (int s = -1; s <= 1; s += 2)
            {
                // Collar bones and shoulder blades.
                Between(k, body, BoneMesh, new Vector3(0.035f * s, 0.655f, -0.17f), new Vector3(0.31f * s, 0.69f, -0.02f), 0.085f, BoneLight);
                k.Custom(body, DotMesh, new Vector3(0.18f * s, 0.56f, 0.165f), new Vector3(0.21f, 0.27f, 0.06f), BoneShade, new Vector3(0, 0, 14f * s));
            }

            // The belt is on its last hole and still too big: the spare end hangs to the knee.
            k.Custom(body, BandMesh, new Vector3(0, 0.205f, 0.03f), new Vector3(0.205f, 0.085f, 0.21f), belt, new Vector3(0, 0, -5));
            k.Block(body, new Vector3(-0.005f, 0.205f, -0.08f), new Vector3(0.12f, 0.12f, 0.036f), Brass, new Vector3(0, 0, -5), 0.1f, 0.012f);
            k.Box(body, new Vector3(-0.005f, 0.205f, -0.095f), new Vector3(0.062f, 0.062f, 0.02f), LeatherDark, new Vector3(0, 0, -5));
            var strap = f.Hang(body, "Strap", new Vector3(0.075f, 0.2f, -0.095f), 7f, 0.9f, 0.7f, new Vector3(5, 0, 10));
            k.Box(strap, new Vector3(0, -0.21f, 0), new Vector3(0.07f, 0.42f, 0.022f), belt);
            k.Custom(strap, ShapeMeshes.Wedge, new Vector3(0, -0.45f, 0), new Vector3(0.07f, 0.06f, 0.022f), belt, new Vector3(0, 0, 180));
            for (int i = 0; i < 5; i++) k.Custom(strap, DotMesh, new Vector3(0, -0.09f - i * 0.07f, -0.011f), new Vector3(0.024f, 0.024f, 0.012f), LeatherDark);

            SkeletonHead(f, body);

            // The right arm holds the left one by the elbow, the grip wound with the ribbon that ties off the stump.
            var arm = f.Part(body, "Arm", new Vector3(-0.4f, 0.6f, 0));
            rig.weaponArm = arm;
            Lump(k, arm, new Vector3(0.02f, 0.02f, 0), Vector3.one * 0.165f, BoneShade);
            Between(k, arm, BoneMesh, new Vector3(0, 0.01f, 0), new Vector3(0, -0.29f, 0), 0.125f, BoneLight);
            Forearm(k, arm, new Vector3(0, -0.3f, 0), new Vector3(0, -0.53f, 0), 1f);
            var hand = k.Pivot(arm, "Hand", new Vector3(0, -0.6f, 0));
            Fist(k, hand, -1, 0.165f, BoneLight, BoneShade);
            for (int i = -1; i <= 1; i++) k.Custom(hand, DotMesh, new Vector3(0.052f * i, 0.065f, -0.075f), new Vector3(0.062f, 0.055f, 0.06f), BoneLight);

            // Turned a little, so its flat side faces the hero.
            var club = k.Pivot(k.Pivot(hand, "Club", Vector3.zero, new Vector3(122, 0, 0)), "Turn", Vector3.zero, new Vector3(0, 38, 0));
            Forearm(k, club, new Vector3(0, 0.15f, 0), new Vector3(0, -0.42f, 0), 1.4f);
            for (int i = 0; i < 3; i++) k.Custom(club, BandMesh, new Vector3(0, -0.1f - i * 0.042f, 0), new Vector3(0.17f, 0.052f, 0.115f), i == 1 ? ribbonDark : ribbon, new Vector3(0, 0, i == 1 ? -8 : 9));
            BoneHand(k, k.Pivot(club, "Palm", new Vector3(0, -0.45f, 0), new Vector3(0, 180, 0)), 1, 0.28f);
            rig.weaponTip = k.Pivot(club, "Tip", new Vector3(0, -0.78f, 0));
            rig.weaponRest = new Vector3(40, 0, -26);
            rig.weaponRaised = new Vector3(112, 0, -34);
            rig.weaponStruck = new Vector3(-12, 0, 12);
            Spikes(k, arm, -1, rig.weaponRest, false);

            // What is left of the left: a knob, tied off with a bow so nobody worries.
            arm = f.Part(body, "Arm", new Vector3(0.4f, 0.6f, 0), new Vector3(10, 0, 20));
            rig.offArm = arm;
            Spikes(k, arm, 1, new Vector3(10, 0, 20), true);
            Lump(k, arm, new Vector3(-0.02f, 0.02f, 0), Vector3.one * 0.165f, BoneShade);
            Between(k, arm, BoneMesh, new Vector3(0, 0.01f, 0), new Vector3(0, -0.32f, 0), 0.14f, BoneLight);
            k.Custom(arm, BandMesh, new Vector3(0, -0.23f, 0), new Vector3(0.105f, 0.06f, 0.105f), ribbon, new Vector3(0, 0, 6));
            Lump(k, arm, new Vector3(0, -0.23f, -0.065f), new Vector3(0.062f, 0.062f, 0.05f), ribbonDark);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(arm, LockMesh, new Vector3(0.135f * s, -0.2f, -0.07f), new Vector3(0.12f, 0.13f, 0.05f), ribbon, new Vector3(0, 0, -72f * s));
                k.Box(arm, new Vector3(0.04f * s, -0.32f, -0.075f), new Vector3(0.05f, 0.14f, 0.016f), s < 0 ? ribbon : ribbonDark, new Vector3(0, 0, 16f * s));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = f.Part(f.Root, "Leg", new Vector3(0.15f * side, 0.7f, 0));
                Between(k, leg, BoneMesh, new Vector3(0, 0.01f, 0), new Vector3(0.01f * side, -0.32f, -0.015f), 0.14f, BoneLight);
                k.Custom(leg, DotMesh, new Vector3(0.01f * side, -0.335f, -0.045f), new Vector3(0.12f, 0.12f, 0.1f), BoneShade);
                Between(k, leg, BoneMesh, new Vector3(-0.012f * side, -0.35f, -0.01f), new Vector3(0, -0.62f, 0.01f), 0.12f, BoneLight);
                Between(k, leg, DigitMesh, new Vector3(0.05f * side, -0.37f, 0.02f), new Vector3(0.04f * side, -0.62f, 0.02f), 0.045f, BoneShade);
                BoneFoot(k, leg, -0.7f, side);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            rig.lookAround = 10f;
            return Finish(f, 0.55f, new Vector3(0, 1.2f, 0));
        }

        /// <summary>A round skull with cheekbones, big sockets, and a jaw on a slack hinge that chatters.</summary>
        private void SkeletonHead(Figure f, Transform body)
        {
            var k = f.Kit;
            var head = f.Part(body, "Head", new Vector3(0, 0.93f, -0.01f), new Vector3(0, 0, 4));
            f.Rig.head = head;
            k.Ball(head, new Vector3(0, 0.175f, 0.02f), new Vector3(0.51f, 0.47f, 0.51f), BoneLight);
            Lump(k, head, new Vector3(0, 0.07f, -0.05f), new Vector3(0.42f, 0.32f, 0.4f), BoneLight);
            // The upper jaw, narrower than the crown, with a gap where a tooth was.
            Lump(k, head, new Vector3(0, -0.02f, -0.13f), new Vector3(0.3f, 0.19f, 0.28f), BoneLight);
            for (int i = 0; i < 6; i++)
            {
                if (i == 4) continue;
                float a = -50f + i * 20f;
                k.Block(head, Around(a, 0.115f, 0.1f, -0.1f) + new Vector3(0, 0, -0.145f), new Vector3(0.036f, 0.07f, 0.034f), Tooth, new Vector3(0, -a, 0), 0f, 0.012f);
            }

            k.Custom(head, DotMesh, new Vector3(0, -0.125f, -0.1f), new Vector3(0.25f, 0.17f, 0.24f), Palette.Hex(0x1A0F22));
            for (int s = -1; s <= 1; s += 2)
            {
                // Sockets the size of saucers; one brow up, one down; cheekbones that run back to the ear holes.
                Lump(k, head, new Vector3(0.118f * s, 0.105f, -0.185f), new Vector3(0.2f, 0.205f, 0.13f), BoneHollow, new Vector3(0, 0, -10f * s));
                Between(k, head, DigitMesh, new Vector3(0.022f * s, 0.2f - (s < 0 ? 0.016f : -0.006f), -0.232f), new Vector3(0.225f * s, 0.235f + (s < 0 ? 0f : 0.026f), -0.17f), 0.075f, Palette.Hex(0xE0D0A6));
                Between(k, head, DigitMesh, new Vector3(0.1f * s, -0.012f, -0.225f), new Vector3(0.225f * s, 0.045f, -0.04f), 0.085f, BoneLight);
                k.Custom(head, DotMesh, new Vector3(0.234f * s, 0.12f, -0.03f), new Vector3(0.05f, 0.15f, 0.17f), BoneShade);
                Between(k, head, ClawMesh, new Vector3(0.018f * s, 0f, -0.246f), new Vector3(0.006f * s, 0.075f, -0.25f), 0.05f, BoneHollow);
            }

            Lights(f, head, new Vector3(0, 0.1f, -0.25f), 0.112f, new Vector3(0.082f, 0.086f, 0.04f), Palette.Hex(0xFF2F3F), 0.7f);

            var jaw = f.Part(head, "Jaw", new Vector3(0, -0.055f, 0f), new Vector3(-12, 0, -5));
            k.Custom(jaw, Sweep("GD_SkeletonJaw", new[]
            {
                new Vector3(-0.172f, 0.06f, 0f), new Vector3(-0.169f, -0.04f, -0.03f), new Vector3(-0.146f, -0.105f, -0.12f), new Vector3(-0.09f, -0.125f, -0.235f), new Vector3(0, -0.13f, -0.27f),
                new Vector3(0.09f, -0.125f, -0.235f), new Vector3(0.146f, -0.105f, -0.12f), new Vector3(0.169f, -0.04f, -0.03f), new Vector3(0.172f, 0.06f, 0f),
            }, 0.08f, 0.08f, 7), Vector3.zero, Vector3.one, BoneLight);
            k.Custom(jaw, DotMesh, new Vector3(0, -0.145f, -0.265f), new Vector3(0.16f, 0.09f, 0.085f), BoneShade);
            for (int i = 0; i < 5; i++)
            {
                float a = -44f + i * 22f;
                k.Block(jaw, Around(a, 0.115f, 0.1f, -0.078f) + new Vector3(0, 0, -0.16f), new Vector3(0.036f, 0.055f, 0.032f), Tooth, new Vector3(0, -a, 0), 0f, 0.012f);
            }

            f.Life.Swing(jaw, new Vector3(3.5f, 0, 0), 1.3f);
        }

        /// <summary>
        /// Two bone spurs on a shoulder, upright while the arm hangs at
        /// <paramref name="rest"/>. They ride on the arm, so the body stays as
        /// narrow as a skeleton should be beside the hero. Safety first: most
        /// of them wear a cork.
        /// </summary>
        private static void Spikes(EnemyKit k, Transform arm, int side, Vector3 rest, bool both)
        {
            var spurs = k.Pivot(arm, "Spurs", Vector3.zero, Quaternion.Inverse(Quaternion.Euler(rest)).eulerAngles);
            Spike(k, spurs, new Vector3(-0.02f * side, 0.07f, 0), new Vector3(0.16f * side, 0.26f, 0.02f), 0.1f, true);
            // The bare one on the weapon side is short and set back, clear of the face from where the hero stands.
            if (both) Spike(k, spurs, new Vector3(-0.09f * side, 0.07f, 0.03f), new Vector3(-0.005f * side, 0.35f, 0.08f), 0.09f, true);
            else Spike(k, spurs, new Vector3(-0.02f * side, 0.06f, 0.06f), new Vector3(0.08f * side, 0.24f, 0.17f), 0.09f, false);
        }

        /// <summary>A bone spur, and the cork on it.</summary>
        private static void Spike(EnemyKit k, Transform pivot, Vector3 from, Vector3 to, float thick, bool corked)
        {
            Between(k, pivot, ClawMesh, from, to, thick, BoneLight);
            if (!corked) return;
            var along = (to - from).normalized;
            Between(k, pivot, CorkMesh, to + along * 0.045f, to - along * 0.065f, 0.105f, Palette.Hex(0xD0843F));
        }

        /// <summary>The two thin bones below an elbow, with a knob at each end.</summary>
        private static void Forearm(EnemyKit k, Transform pivot, Vector3 from, Vector3 to, float size)
        {
            k.Custom(pivot, DotMesh, from, Vector3.one * (0.115f * size), BoneShade);
            for (int s = -1; s <= 1; s += 2)
            {
                var off = new Vector3(0.031f * s * size, 0, 0);
                Between(k, pivot, BoneMesh, from + off, to + off * 0.9f, 0.066f * size, s < 0 ? BoneLight : Palette.Hex(0xE6D8B2));
            }

            k.Custom(pivot, DotMesh, to, new Vector3(0.105f, 0.07f, 0.08f) * size, BoneShade);
        }

        /// <summary>An open hand of bare bones, hanging from the wrist: long fingers in two joints with a knuckle at each.</summary>
        private static void BoneHand(EnemyKit k, Transform wrist, int side, float size)
        {
            k.Block(wrist, new Vector3(0, -0.2f * size, 0), new Vector3(0.6f, 0.44f, 0.34f) * size, BoneLight, default, 0f, 0.1f * size);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f - 0.5f;
                var root = new Vector3(t * 0.52f, -0.3f, 0) * size;
                var knuckle = root + Quaternion.Euler(4, 0, t * 34f) * Vector3.down * (0.2f * size);
                float reach = i == 0 || i == 3 ? 0.62f : 0.78f;
                var bend = knuckle + Quaternion.Euler(2, 0, t * 48f) * Vector3.down * (reach * 0.55f * size);
                var tip = bend + Quaternion.Euler(14, 0, t * 46f) * Vector3.down * (reach * 0.5f * size);
                Between(k, wrist, DigitMesh, knuckle, bend, 0.19f * size, BoneLight);
                Between(k, wrist, DigitMesh, bend, tip, 0.17f * size, BoneLight);
                k.Custom(wrist, DotMesh, knuckle, Vector3.one * (0.25f * size), BoneShade);
                k.Custom(wrist, DotMesh, bend, Vector3.one * (0.22f * size), BoneShade);
            }

            var thumb = new Vector3(-0.26f * side, -0.14f, -0.06f) * size;
            var joint = thumb + new Vector3(-0.36f * side, -0.22f, -0.1f) * size;
            Between(k, wrist, DigitMesh, thumb, joint, 0.2f * size, BoneLight);
            Between(k, wrist, DigitMesh, joint, joint + new Vector3(-0.12f * side, -0.32f, -0.08f) * size, 0.18f * size, BoneLight);
            k.Custom(wrist, DotMesh, joint, Vector3.one * (0.23f * size), BoneShade);
        }

        /// <summary>A bare foot of bones: a heel, an ankle, and four long toes fanned out.</summary>
        private static void BoneFoot(EnemyKit k, Transform leg, float floor, int side)
        {
            k.Custom(leg, DotMesh, new Vector3(0, floor + 0.075f, 0.01f), new Vector3(0.13f, 0.11f, 0.13f), BoneShade);
            k.Custom(leg, DotMesh, new Vector3(0, floor + 0.045f, 0.065f), new Vector3(0.11f, 0.09f, 0.12f), BoneLight);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f - 0.4f;
                float thick = i == 0 ? 0.07f : 0.056f;
                var knuckle = new Vector3(t * 0.17f * side, floor + 0.045f, -0.135f + i * 0.012f);
                Between(k, leg, DigitMesh, new Vector3(t * 0.08f * side, floor + 0.075f, -0.02f), knuckle, thick, BoneLight);
                Between(k, leg, DigitMesh, knuckle, new Vector3(t * 0.24f * side, floor + 0.02f, -0.245f + i * 0.022f), thick * 1.1f, BoneShade);
            }
        }

        // ---------- Meshes ----------

        /// <summary>A long bone hanging from 0 to -1: a slim shaft between two knobs.</summary>
        private static Mesh BoneMesh => ShapeMeshes.Lathe("GD_CastBone", new[]
        {
            new Vector2(0f, -1.05f), new Vector2(0.42f, -1f), new Vector2(0.5f, -0.92f), new Vector2(0.3f, -0.76f), new Vector2(0.25f, -0.45f),
            new Vector2(0.32f, -0.2f), new Vector2(0.5f, -0.04f), new Vector2(0.38f, 0.05f), new Vector2(0f, 0.08f),
        }, 8, false);

        /// <summary>A bottle cork from 0 to -1, a little wider at the top.</summary>
        private static Mesh CorkMesh => ShapeMeshes.Lathe("GD_CastCork", new[]
        {
            new Vector2(0f, -1f), new Vector2(0.38f, -1f), new Vector2(0.42f, -0.94f), new Vector2(0.5f, -0.08f), new Vector2(0.45f, 0f), new Vector2(0f, 0.01f),
        }, 9, false);

        /// <summary>
        /// One rib, from the spine round the side to the breast bone: it drops
        /// as it comes forward and rises again at the end. The last pair stops
        /// short of the middle, in a point.
        /// </summary>
        private static Mesh RibMesh(int row, int side, float wide)
        {
            const int Steps = 9;
            float end = row == 3 ? 44f : 12f;
            float deep = wide * 0.74f;
            var path = new Vector3[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                float drop = row == 3 ? -0.09f * t : -0.085f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.02f) * 0.86f);
                path[i] = Around(Mathf.Lerp(172f, end, t) * side, wide, deep, drop) + new Vector3(0, 0, 0.005f);
            }

            return Sweep("GD_SkeletonRib" + row + (side < 0 ? "L" : "R"), path, 0.058f, row == 3 ? 0.03f : 0.05f, 6);
        }
    }
}
