using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Hex Library's four: teal and gold, parchment and ink, green fire.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Ink = Palette.Hex(0x2A2C66);
        private static readonly Color InkDark = Palette.Hex(0x15163A);
        private static readonly Color Parchment = Palette.Hex(0xE6D8B4);
        private static readonly Color ParchmentShade = Palette.Hex(0xB59C6C);
        private static readonly Color LibraryTeal = Palette.Hex(0x24686A);
        private static readonly Color LibraryTealDark = Palette.Hex(0x113438);
        private static readonly Color LibraryGold = Palette.Hex(0xDFA63A);
        private static readonly Color Crimson = Palette.Hex(0x8E2234);
        private static readonly Color GreenFire = Palette.Hex(0x3CEB78);

        // ---------- Ink Imp: small, inky, quill horns ----------

        private static Mesh VaneMesh => ShapeMeshes.Slab("GD_Vane", new[]
        {
            new Vector2(0f, 0f), new Vector2(0.07f, 0.08f), new Vector2(0.085f, 0.25f), new Vector2(0.055f, 0.4f),
            new Vector2(0f, 0.47f), new Vector2(-0.04f, 0.38f), new Vector2(-0.05f, 0.2f), new Vector2(-0.04f, 0.06f),
        });

        private static Mesh BatWingMesh => ShapeMeshes.Slab("GD_BatWing", new[]
        {
            new Vector2(0f, 0.06f), new Vector2(0.3f, 0.16f), new Vector2(0.5f, 0.1f), new Vector2(0.46f, -0.04f),
            new Vector2(0.3f, -0.14f), new Vector2(0.12f, -0.14f), new Vector2(0f, -0.06f),
        });

        private static Mesh BottleMesh => ShapeMeshes.Lathe("GD_Bottle", new[]
        {
            new Vector2(0.1f, 0f), new Vector2(0.125f, 0.05f), new Vector2(0.12f, 0.14f), new Vector2(0.06f, 0.2f),
            new Vector2(0.04f, 0.26f), new Vector2(0.045f, 0.28f),
        }, 12, false);

        private CharacterRig InkImp(Transform parent)
        {
            var f = Begin(parent, "InkImp");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var sheen = Palette.Hex(0x7FE8DA);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.82f, 0));
            rig.body = body;
            k.Ball(body, Vector3.zero, new Vector3(0.48f, 0.46f, 0.44f), Ink);
            k.Ball(body, new Vector3(0, -0.03f, -0.14f), new Vector3(0.36f, 0.34f, 0.22f), Palette.Hex(0x5A62B4));
            for (int i = 0; i < 3; i++) k.Ball(body, new Vector3(0, 0.05f - i * 0.075f, -0.245f + 0.012f * i), new Vector3(0.2f - 0.03f * i, 0.022f, 0.03f), Palette.Hex(0x3C4290));
            k.Cone(body, new Vector3(0, -0.3f, 0.02f), new Vector3(0.3f, 0.32f, 0.28f), Ink, new Vector3(180, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + 0.4f;
                k.Pill(body, new Vector3(Mathf.Sin(a) * 0.17f, -0.22f, -Mathf.Cos(a) * 0.15f), new Vector3(0.06f, 0.1f, 0.06f), InkDark);
            }

            var head = Part(f, body, "Head", new Vector3(0, 0.4f, 0));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.64f, 0.56f, 0.56f), Ink);
            k.Ball(head, new Vector3(-0.18f, 0.19f, -0.165f), new Vector3(0.13f, 0.07f, 0.05f), sheen, new Vector3(0, 0, 25), 0.15f);
            k.Ball(head, new Vector3(-0.255f, 0.115f, -0.155f), new Vector3(0.05f, 0.05f, 0.04f), sheen, default, 0.15f);
            // Heavy ink brows and a paler muzzle.
            for (int s = -1; s <= 1; s += 2) k.Pill(head, new Vector3(0.135f * s, 0.155f, -0.262f), new Vector3(0.05f, 0.09f, 0.05f), InkDark, new Vector3(0, 0, 90f + 17f * s));
            k.Ball(head, new Vector3(0, -0.13f, -0.15f), new Vector3(0.42f, 0.22f, 0.24f), Palette.Hex(0x3C4290));
            CartoonEyes(f, head, new Vector3(0, 0.04f, -0.22f), 0.13f, 0.18f, Palette.Hex(0x2FC9A4), 0.3f);
            k.Box(head, new Vector3(0, -0.14f, -0.262f), new Vector3(0.28f, 0.085f, 0.03f), Palette.Hex(0x07071A), new Vector3(0, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(head, new Vector3(0.15f * s, -0.115f, -0.248f), new Vector3(0.08f, 0.04f, 0.03f), Palette.Hex(0x07071A), new Vector3(0, 0, 30 * s));
                k.Cone(head, new Vector3(0.3f * s, 0.06f, 0.02f), new Vector3(0.1f, 0.2f, 0.06f), Ink, new Vector3(0, 0, -70 * s));
            }

            Teeth(k, head, new Vector3(-0.105f, -0.125f, -0.282f), new Vector3(0.105f, -0.125f, -0.282f), 5, new Vector3(0.046f, 0.066f, 0.03f), Palette.Hex(0xF6EED6), Vector3.down);
            Teeth(k, head, new Vector3(-0.075f, -0.165f, -0.28f), new Vector3(0.075f, -0.165f, -0.28f), 4, new Vector3(0.036f, 0.04f, 0.026f), ParchmentShade, Vector3.up);
            // Quill ears: two long feathers set well apart, nib first, their tips dipped in ink,
            // with clear air between them so each reads on its own.
            for (int s = -1; s <= 1; s += 2)
            {
                var quill = Pivot(f, head, "Quill", new Vector3(0.21f * s, 0.19f, 0.03f), new Vector3(-10, 0, -15 * s));
                k.Can(quill, new Vector3(0, 0.03f, 0), new Vector3(0.085f, 0.04f, 0.085f), LibraryGold);
                k.Can(quill, new Vector3(0, 0.12f, 0), new Vector3(0.028f, 0.1f, 0.028f), Parchment);
                k.Custom(quill, VaneMesh, new Vector3(0, 0.12f, 0), new Vector3(1.25f * s, 1.4f, 0.03f), Parchment);
                k.Box(quill, new Vector3(0, 0.44f, 0), new Vector3(0.018f, 0.62f, 0.045f), Palette.Hex(0x8A7248));
                // Barbs cut into the vane, and the ink climbing up it.
                for (int i = 0; i < 4; i++) k.Box(quill, new Vector3(0.05f * s, 0.27f + i * 0.095f, 0), new Vector3(0.075f, 0.014f, 0.04f), ParchmentShade, new Vector3(0, 0, 38f * s));
                k.Custom(quill, VaneMesh, new Vector3(0, 0.555f, 0), new Vector3(0.95f * s, 0.5f, 0.036f), Ink);
                k.Cone(quill, new Vector3(0.01f * s, 0.76f, 0), new Vector3(0.09f, 0.16f, 0.035f), InkDark);
            }

            var bottleArm = Arm(f, body, "BottleArm", new Vector3(-0.24f, 0.08f, -0.02f), Ink, 0.1f, 0.12f, new Vector3(30, 0, -30));
            rig.weaponArm = bottleArm;
            k.Ball(bottleArm, new Vector3(0, -0.26f, 0), Vector3.one * 0.11f, Ink);
            var bottle = Pivot(f, bottleArm, "Bottle", new Vector3(0, -0.3f, -0.04f), new Vector3(-30, 0, 30));
            k.Custom(bottle, BottleMesh, new Vector3(0, -0.06f, 0), Vector3.one * 0.95f, Palette.Hex(0x9ED8CC));
            k.Custom(bottle, BottleMesh, new Vector3(0, -0.068f, 0), new Vector3(1.02f, 0.62f, 1.02f), Palette.Hex(0x1FA48E), emission: 0.35f);
            k.Ring(bottle, new Vector3(0, 0.185f, 0), new Vector3(0.1f, 0.18f, 0.1f), LibraryGold);
            k.Can(bottle, new Vector3(0, 0.21f, 0), new Vector3(0.066f, 0.034f, 0.066f), Palette.Hex(0xA8703E));
            k.Box(bottle, new Vector3(0, 0.02f, -0.11f), new Vector3(0.12f, 0.07f, 0.01f), Parchment);
            rig.weaponTip = Anchor(f, bottle, "Tip", new Vector3(0, 0.1f, 0));
            rig.castOrigin = rig.weaponTip;
            rig.weaponRest = new Vector3(30, 0, -30);
            var claw = Arm(f, body, "ClawArm", new Vector3(0.24f, 0.08f, -0.02f), Ink, 0.1f, 0.12f, new Vector3(20, 0, 30));
            rig.offArm = claw;
            k.Ball(claw, new Vector3(0, -0.26f, 0), Vector3.one * 0.11f, Ink);
            for (int t = -1; t <= 1; t++) k.Cone(claw, new Vector3(0.035f * t, -0.33f, -0.03f), new Vector3(0.03f, 0.07f, 0.03f), InkDark, new Vector3(-160, 0, 0));

            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Part(f, body, s < 0 ? "RightWing" : "LeftWing", new Vector3(0.18f * s, 0.12f, 0.16f), new Vector3(0, -20 * s, 15 * s));
                k.Custom(wing, BatWingMesh, Vector3.zero, new Vector3(0.82f * s, 0.88f, 0.02f), Palette.Hex(0x4A3F98));
                for (int i = 0; i < 3; i++)
                {
                    float turn = (13f - 27f * i) * s;
                    float len = 0.38f - 0.06f * i;
                    k.Box(wing, new Vector3(0, 0.03f, 0) + Quaternion.Euler(0, 0, turn) * new Vector3(len * 0.5f * s, 0, 0), new Vector3(len, 0.024f, 0.04f), InkDark, new Vector3(0, 0, turn));
                }

                f.Life.Swing(wing, new Vector3(0, 0, 28f * s), 3.2f);
            }

            var tail = Hang(f, body, "Tail", new Vector3(0, -0.12f, 0.2f), 12f, 0.9f, 0.5f);
            for (int i = 0; i < 4; i++) k.Ball(tail, new Vector3(0, -0.03f * i + 0.02f * i * i, 0.08f * i), Vector3.one * (0.075f - i * 0.01f), Ink);
            k.Cone(tail, new Vector3(0, 0.12f, 0.36f), new Vector3(0.07f, 0.13f, 0.025f), LibraryGold, new Vector3(-50, 0, 0));

            var drop = Part(f, body, "Drip", new Vector3(0.02f, -0.48f, 0.02f));
            k.Ball(drop, Vector3.zero, new Vector3(0.07f, 0.09f, 0.07f), InkDark);
            f.Life.Drip(drop, 0.35f, 0.6f);

            rig.bobSpeed = 2.2f;
            rig.ringScale = 0.85f;
            return Finish(f, 0.36f, new Vector3(0, 1.05f, 0), 0.85f);
        }

        // ---------- Librarian Lich: robed skeleton, spectacles, floating tome ----------

        private static Mesh RobeMesh => SculptMeshes.Skirt("GD_Robe", new[]
        {
            new Vector2(0.49f, 0f), new Vector2(0.44f, 0.2f), new Vector2(0.36f, 0.55f), new Vector2(0.3f, 0.86f),
            new Vector2(0.28f, 1.08f), new Vector2(0.32f, 1.22f), new Vector2(0.2f, 1.32f), new Vector2(0.01f, 1.36f),
        }, 11, 0.15f);

        /// <summary>A gold line sewn along the robe's folds, one unit wide.</summary>
        private static Mesh RobeTrim => SculptMeshes.Skirt("GD_RobeTrim", new[] { new Vector2(0.5f, -0.5f), new Vector2(0.515f, 0f), new Vector2(0.49f, 0.5f) }, 11, 0.14f, 0f, 4, true);

        /// <summary>A scholar's hanging sleeve, from the shoulder down.</summary>
        private static Mesh ScholarSleeve => SculptMeshes.Skirt("GD_ScholarSleeve", new[] { new Vector2(0.135f, -0.46f), new Vector2(0.11f, -0.3f), new Vector2(0.085f, -0.12f), new Vector2(0.09f, 0f), new Vector2(0.01f, 0.06f) }, 6, 0.16f);

        private static Mesh CollarMesh
        {
            get
            {
                var points = new List<Vector2>();
                ShapeMeshes.Arc(points, Vector2.zero, new Vector2(0.46f, 0.42f), -8f, 188f, 12);
                return ShapeMeshes.Slab("GD_HighCollar", points.ToArray());
            }
        }

        private CharacterRig LibrarianLich(Transform parent)
        {
            var f = Begin(parent, "LibrarianLich");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.12f, 0));
            rig.body = body;
            k.Custom(body, RobeMesh, Vector3.zero, new Vector3(1f, 1f, 0.9f), LibraryTeal);
            k.Ring(body, new Vector3(0, 0.07f, 0), new Vector3(0.95f, 0.3f, 0.86f), LibraryGold);
            // A second gold line above the hem, following the folds.
            k.Custom(body, RobeTrim, new Vector3(0, 0.2f, 0), new Vector3(0.905f, 0.035f, 0.815f), Palette.Hex(0xB87F2C));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                k.Cone(body, new Vector3(Mathf.Sin(a) * 0.45f, 0.0f, -Mathf.Cos(a) * 0.41f), new Vector3(0.12f, 0.12f, 0.08f), LibraryTealDark,
                    new Vector3(180, a * Mathf.Rad2Deg, 0));
            }

            k.Box(body, new Vector3(0, 0.64f, -0.3f), new Vector3(0.13f, 0.95f, 0.07f), LibraryGold, new Vector3(-6, 0, 0));
            k.Box(body, new Vector3(0, 0.64f, -0.312f), new Vector3(0.08f, 0.93f, 0.07f), Palette.Hex(0x9C6A22), new Vector3(-6, 0, 0));
            for (int i = 0; i < 5; i++) k.Box(body, new Vector3(0, 0.3f + i * 0.16f, -0.386f + i * 0.0168f), new Vector3(0.052f, 0.052f, 0.02f), GreenFire, new Vector3(-6, 0, 45), 0.4f);
            k.Ring(body, new Vector3(0, 0.84f, 0), new Vector3(0.63f, 0.4f, 0.57f), Crimson);
            k.Can(body, new Vector3(0, 0.845f, -0.37f), new Vector3(0.13f, 0.02f, 0.13f), LibraryGold, new Vector3(90, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.27f * s, 0.7f, -0.1f), new Vector3(0.07f, 0.12f, 0.07f), Parchment, new Vector3(0, 0, 80 * s));
                k.Box(body, new Vector3(0.27f * s, 0.78f, -0.1f), new Vector3(0.02f, 0.1f, 0.02f), Crimson);
            }

            // Stole and the stiff high collar: the outline of an old scholar.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(body, new Vector3(0.22f * s, 1.24f, 0), new Vector3(0.3f, 0.16f, 0.36f), Crimson);
                k.Box(body, new Vector3(0.1f * s, 1.0f, -0.25f), new Vector3(0.1f, 0.42f, 0.04f), Crimson, new Vector3(-10, 0, -6 * s));
                k.Box(body, new Vector3(0.12f * s, 0.8f, -0.292f), new Vector3(0.104f, 0.03f, 0.045f), LibraryGold, new Vector3(-10, 0, -6 * s));
                k.Ring(body, new Vector3(0.22f * s, 1.2f, 0), new Vector3(0.29f, 0.16f, 0.35f), LibraryGold);
            }

            k.Custom(body, CollarMesh, new Vector3(0, 1.28f, 0.16f), new Vector3(1.06f, 1.1f, 0.04f), LibraryGold, new Vector3(-14, 0, 0));
            k.Custom(body, CollarMesh, new Vector3(0, 1.29f, 0.13f), new Vector3(0.98f, 1.02f, 0.04f), LibraryTealDark, new Vector3(-14, 0, 0));

            var head = Part(f, body, "Head", new Vector3(0, 1.5f, -0.04f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.05f, 0.15f), new Vector3(0.5f, 0.52f, 0.48f), LibraryTeal);
            k.Arc(head, new Vector3(0, 0.04f, -0.03f), new Vector2(0.225f, 0.24f), -30f, 210f, 13, new Vector2(0.045f, 0.09f), Palette.Hex(0x35888A));
            k.Stroke(head, new[] { new Vector4(0, 0.2f, 0.16f, 0.36f), new Vector4(0, 0.31f, 0.24f, 0.25f), new Vector4(0, 0.38f, 0.34f, 0.13f), new Vector4(0, 0.38f, 0.44f, 0.02f) }, 1f, Vector3.right, LibraryTeal, steps: 3, sides: 12);
            // Folds where the hood falls to the shoulders.
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 0.5f;
                var out1 = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                k.Stroke(head, new[] { Key(new Vector3(0, 0.12f, 0.15f) + out1 * 0.235f, 0.02f), Key(new Vector3(0, -0.04f, 0.15f) + out1 * 0.25f, 0.075f), Key(new Vector3(0, -0.2f, 0.13f) + out1 * 0.215f, 0.09f), Key(new Vector3(0, -0.3f, 0.11f) + out1 * 0.2f, 0.03f) }, 0.6f, out1, i % 2 == 0 ? Palette.Hex(0x35888A) : LibraryTeal, LibraryTealDark, steps: 2);
            }

            k.Ball(head, new Vector3(0, 0.03f, 0), new Vector3(0.36f, 0.38f, 0.38f), Bone);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.12f * s, -0.07f, -0.08f), new Vector3(0.12f, 0.08f, 0.13f), Palette.Hex(0xD2C096));
                k.Ball(head, new Vector3(0.082f * s, 0.03f, -0.148f), new Vector3(0.125f, 0.12f, 0.07f), Soot);
                k.Block(head, new Vector3(0.085f * s, 0.105f, -0.155f), new Vector3(0.13f, 0.035f, 0.06f), Bone, new Vector3(0, 0, 13f * s), bevel: 0.012f);
            }

            // One big gold monocle over the left socket, a glint on the glass and a chain down to the stole.
            k.Ring(head, new Vector3(-0.085f, 0.035f, -0.205f), new Vector3(0.2f, 0.46f, 0.2f), LibraryGold, new Vector3(90, 0, 0));
            k.Ball(head, new Vector3(-0.05f, 0.075f, -0.215f), new Vector3(0.04f, 0.025f, 0.01f), Color.white, new Vector3(0, 0, 35), 0.9f);
            Chain(k, head, new Vector3(-0.17f, -0.03f, -0.19f), new Vector3(-0.012f, -0.055f, 0.01f), 5, 0.045f, LibraryGold);
            k.Cone(head, new Vector3(0, -0.05f, -0.17f), new Vector3(0.05f, 0.06f, 0.03f), Soot, new Vector3(180, 0, 0));
            k.Box(head, new Vector3(0, -0.16f, -0.08f), new Vector3(0.22f, 0.07f, 0.16f), BoneShade);
            for (int i = -2; i <= 2; i++) k.Block(head, new Vector3(i * 0.04f, -0.125f, -0.165f), new Vector3(0.034f, 0.048f, 0.036f), Palette.Hex(0xF2E8CC), bevel: 0.01f);
            GlowEyes(f, head, new Vector3(0, 0.03f, -0.165f), 0.08f, new Vector3(0.068f, 0.068f, 0.04f), GreenFire, 0.9f);

            // The staff hand: a dark staff crowned with green fire.
            var staffArm = Pivot(f, body, "StaffArm", new Vector3(-0.3f, 1.16f, 0));
            f.Groups.Add(staffArm);
            rig.weaponArm = staffArm;
            k.Custom(staffArm, ScholarSleeve, Vector3.zero, Vector3.one, LibraryTeal);
            k.Can(staffArm, new Vector3(0, -0.452f, 0), new Vector3(0.21f, 0.008f, 0.21f), LibraryTealDark);
            k.Ring(staffArm, new Vector3(0, -0.44f, 0), new Vector3(0.26f, 0.3f, 0.26f), LibraryGold);
            k.Ball(staffArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.1f, Bone);
            var staff = Pivot(f, staffArm, "Staff", new Vector3(0, -0.53f, -0.02f), new Vector3(-12, 0, 0));
            k.Can(staff, new Vector3(0, 0.0f, 0), new Vector3(0.04f, 0.68f, 0.04f), Palette.Hex(0x3A2A22));
            k.Ring(staff, new Vector3(0, 0.72f, 0), new Vector3(0.24f, 0.4f, 0.24f), LibraryGold, new Vector3(90, 0, 0));
            k.Ball(staff, new Vector3(0, 0.6f, 0), Vector3.one * 0.08f, LibraryGold);
            var staffFlame = Flame(f, staff, "StaffFlame", new Vector3(0, 0.64f, 0), 0.2f, FlameColors.GreenFire, 0.8f);
            rig.weaponTip = staffFlame;
            rig.weaponRest = new Vector3(18, 0, 0);

            var castArm = Pivot(f, body, "CastArm", new Vector3(0.3f, 1.16f, 0), new Vector3(55, 0, 12));
            f.Groups.Add(castArm);
            rig.offArm = castArm;
            k.Custom(castArm, ScholarSleeve, Vector3.zero, Vector3.one, LibraryTeal);
            k.Can(castArm, new Vector3(0, -0.452f, 0), new Vector3(0.21f, 0.008f, 0.21f), LibraryTealDark);
            k.Ring(castArm, new Vector3(0, -0.44f, 0), new Vector3(0.26f, 0.3f, 0.26f), LibraryGold);
            k.Ball(castArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.1f, Bone);
            for (int t = -1; t <= 1; t++) k.Pill(castArm, new Vector3(0.035f * t, -0.6f, -0.02f), new Vector3(0.025f, 0.05f, 0.025f), Bone);
            var palm = Pivot(f, castArm, "Palm", new Vector3(0, -0.6f, -0.08f), new Vector3(-55, 0, -12));
            Flame(f, palm, "PalmFlame", Vector3.zero, 0.16f, FlameColors.GreenFire, 0f, 0.3f);

            // The tome floats at its side, pages turning by themselves.
            var tome = Part(f, f.Root, "Tome", new Vector3(0.66f, 1.2f, -0.28f), new Vector3(-40, -20, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(tome, new Vector3(0.16f * s, 0, 0), new Vector3(0.32f, 0.025f, 0.42f), Crimson, new Vector3(0, 0, 10 * s));
                k.Box(tome, new Vector3(0.15f * s, 0.035f, 0), new Vector3(0.28f, 0.05f, 0.38f), Parchment, new Vector3(0, 0, 10 * s));
                k.Box(tome, new Vector3(0.3f * s, 0.06f, 0.19f), new Vector3(0.05f, 0.03f, 0.05f), LibraryGold);
                k.Box(tome, new Vector3(0.3f * s, 0.06f, -0.19f), new Vector3(0.05f, 0.03f, 0.05f), LibraryGold);
                for (int line = 0; line < 4; line++)
                {
                    k.Box(tome, new Vector3(0.15f * s, 0.064f + line * 0.0f, -0.12f + line * 0.07f), new Vector3(0.2f, 0.005f, 0.015f), Palette.Hex(0x2A6E5A), new Vector3(0, 0, 10 * s));
                }
            }

            k.Can(tome, new Vector3(0, -0.01f, 0), new Vector3(0.05f, 0.21f, 0.05f), Palette.Hex(0x5A1222), new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++) k.Box(tome, new Vector3(-0.12f + i * 0.12f, 0.28f + (i % 2) * 0.07f, 0.02f), new Vector3(0.05f, 0.05f, 0.01f), GreenFire, new Vector3(0, 0, 45), 0.6f);
            var page = Part(f, tome, "Page", new Vector3(0, 0.07f, 0), new Vector3(0, 0, 90));
            k.Box(page, new Vector3(0.13f, 0, 0), new Vector3(0.26f, 0.006f, 0.36f), Parchment);
            f.Life.Swing(page, new Vector3(0, 0, 72f), 0.45f);
            f.Life.Hover(tome, new Vector3(0, 0.07f, 0), 0.5f);
            rig.castOrigin = Anchor(f, tome, "Cast", new Vector3(0, 0.25f, 0));

            rig.bobSpeed = 0.9f;
            rig.bobAmplitude = 0.03f;
            return Finish(f, 0.5f, new Vector3(0, 1.25f, 0));
        }

        // ---------- Living Tome: a flapping book with paper teeth ----------

        private CharacterRig LivingTome(Transform parent)
        {
            var f = Begin(parent, "LivingTome");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var spine = Palette.Hex(0x5A1222);
            var paperWhite = Palette.Hex(0xF4EACC);
            var leather = Palette.Hex(0x7A1C30);
            var throat = Palette.Hex(0x2A0A18);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.95f, 0));
            rig.body = body;
            k.Box(body, new Vector3(0, -0.14f, -0.02f), new Vector3(1.0f, 0.07f, 0.66f), leather);
            k.Box(body, new Vector3(0, -0.05f, -0.02f), new Vector3(0.92f, 0.12f, 0.6f), Parchment);
            // A dark throat between the leaves and a red tongue lying in it.
            k.Box(body, new Vector3(0, 0.014f, 0.03f), new Vector3(0.8f, 0.016f, 0.48f), throat);
            k.Ball(body, new Vector3(-0.08f, 0.035f, -0.06f), new Vector3(0.34f, 0.07f, 0.44f), Palette.Hex(0xC23A56), new Vector3(4, 0, 0));
            for (int i = 0; i < 3; i++) k.Box(body, new Vector3(0, -0.09f + i * 0.03f, -0.322f), new Vector3(0.9f, 0.009f, 0.012f), Palette.Hex(0x9A7F52));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.46f * s, -0.14f, -0.32f), new Vector3(0.14f, 0.09f, 0.1f), LibraryGold);
            }

            // Page teeth: fewer and bigger, with a gap between each so they read at arm's length.
            for (int i = 0; i < 7; i++)
            {
                float x = -0.39f + i * 0.13f;
                k.Custom(body, ShapeMeshes.Wedge, new Vector3(x, 0.06f, -0.29f), new Vector3(0.115f, 0.17f + 0.045f * (i % 3 == 0 ? 1 : 0), 0.026f), paperWhite, new Vector3(0, 0, (i % 2 == 0 ? 4 : -4)));
            }

            k.Can(body, new Vector3(0, -0.02f, 0.31f), new Vector3(0.22f, 0.52f, 0.22f), spine, new Vector3(0, 0, 90));
            for (int i = -1; i <= 1; i++) k.Ring(body, new Vector3(0.3f * i, -0.02f, 0.31f), new Vector3(0.25f, 0.4f, 0.25f), LibraryGold, new Vector3(0, 0, 90));
            for (int i = -1; i <= 1; i++) k.Cone(body, new Vector3(0.22f * i + 0.11f, 0.12f, 0.36f), new Vector3(0.05f, 0.14f, 0.05f), paperWhite, new Vector3(-30, 0, 0));
            var ribbon = Hang(f, body, "Ribbon", new Vector3(0.18f, -0.02f, -0.3f), 8f, 0.8f, 0.6f);
            k.Box(ribbon, new Vector3(0, -0.15f, -0.015f), new Vector3(0.06f, 0.3f, 0.01f), Palette.Hex(0xB3122E), new Vector3(-10, 0, 0));
            k.Custom(ribbon, ShapeMeshes.Wedge, new Vector3(0, -0.32f, -0.04f), new Vector3(0.06f, 0.06f, 0.01f), Palette.Hex(0xB3122E), new Vector3(-10, 0, 180));

            // The upper half is the jaw: open at rest, gaping on the wind-up, snapping shut on the strike.
            var hinge = Pivot(f, body, "Hinge", new Vector3(0, 0, 0.3f));
            rig.weaponArm = hinge;
            var cover = Part(f, hinge, "Cover", Vector3.zero);
            k.Box(cover, new Vector3(0, 0.05f, -0.32f), new Vector3(0.92f, 0.12f, 0.6f), Parchment);
            k.Box(cover, new Vector3(0, -0.014f, -0.3f), new Vector3(0.8f, 0.016f, 0.5f), throat);
            // Tooled leather: a gold frame on the cover, and heavy lids over the eyes.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(cover, new Vector3(0.36f * s, 0.176f, -0.33f), new Vector3(0.02f, 0.012f, 0.5f), LibraryGold);
                k.Box(cover, new Vector3(0, 0.176f, -0.33f + 0.25f * s), new Vector3(0.72f, 0.012f, 0.02f), LibraryGold);
                k.Ball(cover, new Vector3(0.17f * s, 0.352f, -0.548f), new Vector3(0.205f, 0.12f, 0.17f), leather, new Vector3(-8, 0, 15f * s));
            }

            k.Box(cover, new Vector3(0, 0.14f, -0.33f), new Vector3(1.0f, 0.07f, 0.66f), leather);
            for (int i = 0; i < 3; i++) k.Box(cover, new Vector3(0, 0.01f + i * 0.03f, -0.622f), new Vector3(0.9f, 0.009f, 0.012f), Palette.Hex(0x9A7F52));
            for (int s = -1; s <= 1; s += 2) k.Box(cover, new Vector3(0.46f * s, 0.14f, -0.63f), new Vector3(0.14f, 0.09f, 0.1f), LibraryGold);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.325f + i * 0.13f;
                k.Custom(cover, ShapeMeshes.Wedge, new Vector3(x, -0.06f, -0.59f), new Vector3(0.115f, 0.17f + 0.045f * (i % 3 == 0 ? 1 : 0), 0.026f), paperWhite, new Vector3(0, 0, 180 + (i % 2 == 0 ? 4 : -4)));
            }

            k.Ball(cover, new Vector3(0, 0.175f, -0.3f), new Vector3(0.32f, 0.03f, 0.22f), LibraryGold);
            k.Custom(cover, ShapeMeshes.Gem, new Vector3(0, 0.2f, -0.3f), new Vector3(0.12f, 0.06f, 0.12f), GreenFire, emission: 0.5f);
            // The eyes sit up on two short stalks at the front edge of the cover.
            for (int s = -1; s <= 1; s += 2) k.Pill(cover, new Vector3(0.17f * s, 0.21f, -0.55f), new Vector3(0.045f, 0.06f, 0.045f), Crimson);
            CartoonEyes(f, cover, new Vector3(0, 0.31f, -0.56f), 0.17f, 0.18f, Palette.Hex(0x2FC97A), 0.3f);
            f.Life.Swing(cover, new Vector3(4f, 0, 0), 1.4f);
            rig.weaponTip = Anchor(f, cover, "Tip", new Vector3(0, 0, -0.62f));
            rig.castOrigin = Anchor(f, body, "Cast", new Vector3(0, 0.05f, -0.36f));
            rig.weaponRest = new Vector3(20, 0, 0);
            rig.weaponRaised = new Vector3(52, 0, 0);
            rig.weaponStruck = new Vector3(-2, 0, 0);

            // Loose pages fanned out like wings, flapping.
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Part(f, body, s < 0 ? "RightPages" : "LeftPages", new Vector3(0.48f * s, -0.04f, 0.05f));
                for (int i = 0; i < 4; i++)
                {
                    k.Box(wing, new Vector3(0.17f * s, 0.02f * i, 0.02f * i), new Vector3(0.36f, 0.006f, 0.32f), i % 2 == 0 ? Parchment : paperWhite,
                        new Vector3(0, 6f * i * s, (12f + i * 11f) * s));
                }

                f.Life.Swing(wing, new Vector3(0, 0, 32f * s), 2.1f);
            }

            var leaves = Part(f, body, "Leaves", new Vector3(0, 0.05f, 0));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                k.Box(leaves, new Vector3(Mathf.Cos(a) * 0.78f, 0.1f * (i - 1), Mathf.Sin(a) * 0.6f), new Vector3(0.16f, 0.005f, 0.2f), paperWhite,
                    new Vector3(30 * i, a * Mathf.Rad2Deg, 25));
            }

            f.Life.Spin(leaves, new Vector3(0, 40f, 0));
            Halo(f, body, new Vector3(0, -0.05f, 0.15f), 1.7f, new Color(0.3f, 1f, 0.55f, 0.2f), 0.25f, 0.6f);
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.45f, new Vector3(0, 1.0f, -0.1f));
        }

        // ---------- Crystal Golem: teal crystal body, glowing core ----------

        private CharacterRig CrystalGolem(Transform parent)
        {
            var f = Begin(parent, "CrystalGolem");
            var k = f.Kit;
            var rig = f.Rig;
            var slate = Palette.Hex(0x2C5A5C);
            var slateDark = Palette.Hex(0x173438);
            var slateLight = Palette.Hex(0x4A8482);
            var root = Palette.Hex(0x12665F);
            var crystal = Palette.Hex(0x38C2AE);
            var crystalDark = Palette.Hex(0x1F8C82);
            var crystalLight = Palette.Hex(0x8CEFD6);
            var sigil = Palette.Hex(0x7FF0DC);
            var core = Palette.Hex(0xFFC83A);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.27f * side, 0.6f, 0));
                k.Pill(leg, new Vector3(0, -0.28f, 0), new Vector3(0.3f, 0.28f, 0.3f), slate);
                k.Fade(leg, ShapeMeshes.Shard, new Vector3(0, -0.3f, -0.15f), new Vector3(0.18f, 0.3f, 0.14f), root, crystal, new Vector3(-25, 0, 0), 0f, 0.35f);
                k.Block(leg, new Vector3(0, -0.52f, -0.06f), new Vector3(0.38f, 0.16f, 0.46f), slateDark, bevel: 0.04f);
                k.Block(leg, new Vector3(0, -0.12f, -0.02f), new Vector3(0.36f, 0.2f, 0.34f), slate, bevel: 0.05f);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.62f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.5f, 0.02f), new Vector3(1.08f, 0.92f, 0.76f), slate);
            k.Block(body, new Vector3(0, 0.12f, 0), new Vector3(0.78f, 0.3f, 0.6f), slateDark, bevel: 0.06f);
            // Carved stones over the chest and belly: he is built, not blown up.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(body, new Vector3(0.3f * s, 0.73f, -0.24f), new Vector3(0.4f, 0.24f, 0.24f), slateLight, new Vector3(-14, -24f * s, 7f * s), bevel: 0.05f);
                k.Block(body, new Vector3(0.4f * s, 0.43f, -0.16f), new Vector3(0.24f, 0.3f, 0.3f), slate, new Vector3(0, -30f * s, -8f * s), bevel: 0.05f);
                k.Block(body, new Vector3(0.21f * s, 0.12f, -0.27f), new Vector3(0.3f, 0.2f, 0.12f), slate, new Vector3(6, -8f * s, 0), bevel: 0.04f);
            }

            // A few large sigil crystals seated in shoulder sockets, and a ridge down the back.
            // Their glow stays on the body: emissive faces and a small halo each, no scene light.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.54f * s, 0.9f, 0f), new Vector3(0.44f, 0.08f, 0.4f), slateDark, new Vector3(0, 0, -14 * s));
                k.Ring(body, new Vector3(0.54f * s, 0.94f, 0f), new Vector3(0.46f, 0.3f, 0.42f), slate, new Vector3(0, 0, -14 * s));
                k.Fade(body, ShapeMeshes.Shard, new Vector3(0.56f * s, 1.2f, 0f), new Vector3(0.38f, 0.68f, 0.38f), root, sigil, new Vector3(0, 0, -16 * s), 0f, 0.35f);
                k.Fade(body, ShapeMeshes.Shard, new Vector3(0.38f * s, 1.12f, 0.12f), new Vector3(0.24f, 0.52f, 0.24f), root, crystalDark, new Vector3(18, 0, -6 * s), 0f, 0.35f);
                k.Fade(body, ShapeMeshes.Shard, new Vector3(0.74f * s, 1.06f, -0.04f), new Vector3(0.2f, 0.44f, 0.2f), root, crystalLight, new Vector3(0, 0, -48 * s), 0f, 0.35f);
                Halo(f, body, new Vector3(0.56f * s, 1.2f, -0.2f), 0.8f, new Color(0.38f, 0.87f, 0.87f, 0.18f), 0.25f, 0.7f);
            }

            k.Fade(body, ShapeMeshes.Shard, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.26f, 0.6f, 0.26f), root, crystal, new Vector3(35, 0, 0), 0f, 0.35f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Fade(body, ShapeMeshes.Shard, new Vector3(0.18f * s, 0.7f, 0.38f), new Vector3(0.2f, 0.45f, 0.2f), root, crystalDark, new Vector3(55, 0, -20 * s), 0f, 0.35f);
            }

            // The core: a gold heart in a stone ring, the Weak Spot.
            k.Ring(body, new Vector3(0, 0.48f, -0.36f), new Vector3(0.48f, 0.7f, 0.48f), slateDark, new Vector3(90, 0, 0));
            k.Ring(body, new Vector3(0, 0.48f, -0.4f), new Vector3(0.4f, 0.34f, 0.4f), Palette.Hex(0xC98A2E), new Vector3(90, 0, 0));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                k.Fade(body, ShapeMeshes.Shard, new Vector3(0, 0.48f, -0.38f) + dir * 0.28f, new Vector3(0.07f, 0.16f, 0.07f), root, crystalLight,
                    Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, 0f, 0.35f);
            }

            var heart = Part(f, body, "Core", new Vector3(0, 0.48f, -0.38f));
            k.Custom(heart, ShapeMeshes.Gem, Vector3.zero, new Vector3(0.32f, 0.34f, 0.32f), core, new Vector3(-90, 0, 0), 0.6f);
            k.Ball(heart, new Vector3(0, 0, -0.06f), Vector3.one * 0.12f, Palette.Hex(0xFFF0B8), emission: 1.2f);
            f.Life.Pulse(heart, 0.12f, 0.8f);
            Halo(f, body, new Vector3(0, 0.48f, -0.46f), 1.0f, new Color(1f, 0.78f, 0.3f, 0.36f), 0.3f, 0.8f);
            rig.weakSpot = heart;

            var head = Part(f, body, "Head", new Vector3(0, 1.0f, -0.16f));
            rig.head = head;
            k.Block(head, new Vector3(0, 0.08f, 0), new Vector3(0.4f, 0.3f, 0.34f), slate, bevel: 0.045f);
            k.Block(head, new Vector3(0, -0.04f, -0.05f), new Vector3(0.33f, 0.12f, 0.3f), slateDark, bevel: 0.03f);
            k.Box(head, new Vector3(0, 0.07f, -0.168f), new Vector3(0.32f, 0.075f, 0.02f), Palette.Hex(0x081A1C));
            for (int s = -1; s <= 1; s += 2) k.Block(head, new Vector3(0.11f * s, 0.155f, -0.14f), new Vector3(0.25f, 0.085f, 0.14f), slateLight, new Vector3(-12, 0, 9f * s), bevel: 0.024f);
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.09f * s, 0.07f, -0.18f), new Vector3(0.11f, 0.045f, 0.02f), core, new Vector3(0, 0, 8 * s), 0.8f);
            k.Fade(head, ShapeMeshes.Shard, new Vector3(0, 0.36f, 0.02f), new Vector3(0.16f, 0.36f, 0.16f), root, crystalLight, Vector3.zero, 0f, 0.35f);
            k.Fade(head, ShapeMeshes.Shard, new Vector3(-0.13f, 0.3f, 0.02f), new Vector3(0.12f, 0.26f, 0.12f), root, crystal, new Vector3(0, 0, 25), 0f, 0.35f);
            k.Fade(head, ShapeMeshes.Shard, new Vector3(0.13f, 0.3f, 0.02f), new Vector3(0.12f, 0.26f, 0.12f), root, crystal, new Vector3(0, 0, -25), 0f, 0.35f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Arm(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.66f * side, 0.78f, 0), slate, 0.28f, 0.28f);
                // A wrist socket holding one big sigil crystal that juts outward, over a heavy stone fist.
                k.Ring(arm, new Vector3(0, -0.48f, 0), new Vector3(0.38f, 0.45f, 0.38f), slateDark);
                k.Fade(arm, ShapeMeshes.Shard, new Vector3(0.2f * side, -0.44f, -0.02f), new Vector3(0.24f, 0.56f, 0.24f), root, sigil,
                    new Vector3(0, 0, -62 * side), 0f, 0.35f);
                k.Block(arm, new Vector3(0, -0.66f, 0), new Vector3(0.36f, 0.3f, 0.38f), slateDark, bevel: 0.07f);
                k.Block(arm, new Vector3(0, -0.24f, 0), new Vector3(0.33f, 0.26f, 0.33f), slate, bevel: 0.05f);
                for (int i = -1; i <= 1; i++) k.Block(arm, new Vector3(0.11f * i, -0.72f, -0.19f), new Vector3(0.1f, 0.14f, 0.09f), slate, bevel: 0.026f);
                k.Fade(arm, ShapeMeshes.Shard, new Vector3(0, -0.82f, -0.04f), new Vector3(0.26f, 0.38f, 0.26f), root, crystal, new Vector3(180, 0, 0), 0f, 0.35f);
                if (side < 0)
                {
                    rig.weaponArm = arm;
                    rig.weaponTip = Anchor(f, arm, "Tip", new Vector3(0, -0.92f, 0));
                }
                else
                {
                    rig.offArm = arm;
                }
            }

            rig.bobSpeed = 1.2f;
            rig.ringScale = 1.2f;
            // Taller than the Knight's helmet, as golems should be.
            return Finish(f, 0.85f, new Vector3(0, 1.3f, 0), 1.22f);
        }
    }
}
