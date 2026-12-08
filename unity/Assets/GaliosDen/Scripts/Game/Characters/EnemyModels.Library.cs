using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Hex Library's four: teal and gold, parchment and ink, green fire.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color Ink = Palette.Hex(0x1C1E44);
        private static readonly Color InkDark = Palette.Hex(0x101230);
        private static readonly Color Parchment = Palette.Hex(0xF1E9D2);
        private static readonly Color ParchmentShade = Palette.Hex(0xCDBB94);
        private static readonly Color LibraryTeal = Palette.Hex(0x1E5257);
        private static readonly Color LibraryTealDark = Palette.Hex(0x123236);
        private static readonly Color LibraryGold = Palette.Hex(0xE3B341);
        private static readonly Color Crimson = Palette.Hex(0x7A1E2E);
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
            k.Ball(body, new Vector3(0, -0.03f, -0.14f), new Vector3(0.34f, 0.32f, 0.2f), Palette.Hex(0x2C3270));
            k.Cone(body, new Vector3(0, -0.3f, 0.02f), new Vector3(0.3f, 0.32f, 0.28f), Ink, new Vector3(180, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + 0.4f;
                k.Pill(body, new Vector3(Mathf.Sin(a) * 0.17f, -0.22f, -Mathf.Cos(a) * 0.15f), new Vector3(0.06f, 0.1f, 0.06f), InkDark);
            }

            var head = Part(f, body, "Head", new Vector3(0, 0.4f, 0));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.64f, 0.56f, 0.56f), Ink);
            k.Ball(head, new Vector3(-0.17f, 0.15f, -0.2f), new Vector3(0.12f, 0.07f, 0.04f), sheen, new Vector3(0, 0, 25), 0.6f);
            CartoonEyes(f, head, new Vector3(0, 0.04f, -0.22f), 0.13f, 0.18f, GreenFire, 1.1f);
            k.Box(head, new Vector3(0, -0.14f, -0.255f), new Vector3(0.26f, 0.06f, 0.03f), Palette.Hex(0x07071A), new Vector3(0, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(head, new Vector3(0.14f * s, -0.12f, -0.25f), new Vector3(0.06f, 0.03f, 0.03f), Palette.Hex(0x07071A), new Vector3(0, 0, 30 * s));
                k.Cone(head, new Vector3(0.3f * s, 0.06f, 0.02f), new Vector3(0.1f, 0.2f, 0.06f), Ink, new Vector3(0, 0, -70 * s));
            }

            Teeth(k, head, new Vector3(-0.09f, -0.135f, -0.27f), new Vector3(0.09f, -0.135f, -0.27f), 4, new Vector3(0.035f, 0.05f, 0.02f), Parchment, Vector3.down);
            // Quill horns: feathers stuck in nib first, their tips dipped in ink.
            for (int s = -1; s <= 1; s += 2)
            {
                var quill = Pivot(f, head, "Quill", new Vector3(0.15f * s, 0.2f, 0.03f), new Vector3(-12, 0, -26 * s));
                k.Can(quill, new Vector3(0, 0.03f, 0), new Vector3(0.07f, 0.03f, 0.07f), LibraryGold, emission: 0.2f);
                k.Can(quill, new Vector3(0, 0.12f, 0), new Vector3(0.025f, 0.1f, 0.025f), Parchment);
                k.Custom(quill, VaneMesh, new Vector3(0, 0.12f, 0), new Vector3(1.2f * s, 1.1f, 0.025f), Parchment);
                k.Box(quill, new Vector3(0, 0.38f, 0), new Vector3(0.012f, 0.5f, 0.03f), ParchmentShade);
                k.Cone(quill, new Vector3(0.01f * s, 0.62f, 0), new Vector3(0.08f, 0.14f, 0.03f), InkDark);
            }

            var bottleArm = Arm(f, body, "BottleArm", new Vector3(-0.24f, 0.08f, -0.02f), Ink, 0.1f, 0.12f, new Vector3(30, 0, -30));
            rig.weaponArm = bottleArm;
            k.Ball(bottleArm, new Vector3(0, -0.26f, 0), Vector3.one * 0.11f, Ink);
            var bottle = Pivot(f, bottleArm, "Bottle", new Vector3(0, -0.3f, -0.04f), new Vector3(-30, 0, 30));
            k.Custom(bottle, BottleMesh, new Vector3(0, -0.06f, 0), Vector3.one * 0.9f, Palette.Hex(0x2F9E94), emission: 0.25f);
            k.Can(bottle, new Vector3(0, 0.21f, 0), new Vector3(0.05f, 0.025f, 0.05f), Palette.Hex(0x8A5A36));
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
                k.Custom(wing, BatWingMesh, Vector3.zero, new Vector3(0.75f * s, 0.75f, 0.02f), InkDark);
                k.Box(wing, new Vector3(0.18f * s, 0.06f, 0), new Vector3(0.36f, 0.02f, 0.03f), Ink, new Vector3(0, 0, 12 * s));
                f.Life.Swing(wing, new Vector3(0, 0, 28f * s), 3.2f);
            }

            var tail = Hang(f, body, "Tail", new Vector3(0, -0.12f, 0.2f), 12f, 0.9f, 0.5f);
            for (int i = 0; i < 4; i++) k.Ball(tail, new Vector3(0, -0.03f * i + 0.02f * i * i, 0.08f * i), Vector3.one * (0.075f - i * 0.01f), Ink);
            k.Cone(tail, new Vector3(0, 0.12f, 0.36f), new Vector3(0.07f, 0.13f, 0.025f), LibraryGold, new Vector3(-50, 0, 0), 0.3f);

            var drop = Part(f, body, "Drip", new Vector3(0.02f, -0.48f, 0.02f));
            k.Ball(drop, Vector3.zero, new Vector3(0.07f, 0.09f, 0.07f), InkDark);
            f.Life.Drip(drop, 0.35f, 0.6f);

            rig.bobSpeed = 2.2f;
            rig.ringScale = 0.85f;
            return Finish(f, 0.36f, new Vector3(0, 1.05f, 0), 0.85f);
        }

        // ---------- Librarian Lich: robed skeleton, spectacles, floating tome ----------

        private static Mesh RobeMesh => ShapeMeshes.Lathe("GD_Robe", new[]
        {
            new Vector2(0.48f, 0f), new Vector2(0.44f, 0.2f), new Vector2(0.36f, 0.55f), new Vector2(0.3f, 0.9f),
            new Vector2(0.28f, 1.1f), new Vector2(0.32f, 1.22f), new Vector2(0.2f, 1.32f), new Vector2(0.08f, 1.36f), new Vector2(0f, 1.36f),
        }, 16, false);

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
            k.Ring(body, new Vector3(0, 0.07f, 0), new Vector3(0.95f, 0.22f, 0.86f), LibraryGold, emission: 0.15f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                k.Cone(body, new Vector3(Mathf.Sin(a) * 0.45f, 0.0f, -Mathf.Cos(a) * 0.41f), new Vector3(0.12f, 0.12f, 0.08f), LibraryTealDark,
                    new Vector3(180, a * Mathf.Rad2Deg, 0));
            }

            k.Box(body, new Vector3(0, 0.64f, -0.3f), new Vector3(0.11f, 0.95f, 0.03f), LibraryGold, new Vector3(-6, 0, 0), 0.15f);
            for (int i = 0; i < 5; i++) k.Box(body, new Vector3(0, 0.3f + i * 0.16f, -0.325f + i * 0.004f), new Vector3(0.05f, 0.05f, 0.02f), GreenFire, new Vector3(0, 0, 45), 1.2f);
            k.Ring(body, new Vector3(0, 0.84f, 0), new Vector3(0.62f, 0.3f, 0.56f), Crimson);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Can(body, new Vector3(0.27f * s, 0.7f, -0.1f), new Vector3(0.07f, 0.12f, 0.07f), Parchment, new Vector3(0, 0, 80 * s));
                k.Box(body, new Vector3(0.27f * s, 0.78f, -0.1f), new Vector3(0.02f, 0.1f, 0.02f), Crimson);
            }

            // Stole and the stiff high collar: the outline of an old scholar.
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(body, new Vector3(0.22f * s, 1.24f, 0), new Vector3(0.3f, 0.16f, 0.36f), Crimson);
                k.Box(body, new Vector3(0.1f * s, 1.0f, -0.25f), new Vector3(0.09f, 0.42f, 0.03f), Crimson, new Vector3(-10, 0, -6 * s));
            }

            k.Custom(body, CollarMesh, new Vector3(0, 1.28f, 0.16f), new Vector3(1.06f, 1.1f, 0.04f), LibraryGold, new Vector3(-14, 0, 0), 0.1f);
            k.Custom(body, CollarMesh, new Vector3(0, 1.29f, 0.13f), new Vector3(0.98f, 1.02f, 0.04f), LibraryTealDark, new Vector3(-14, 0, 0));

            var head = Part(f, body, "Head", new Vector3(0, 1.5f, -0.04f));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.05f, 0.15f), new Vector3(0.5f, 0.52f, 0.48f), LibraryTeal);
            k.Cone(head, new Vector3(0, 0.3f, 0.22f), new Vector3(0.3f, 0.3f, 0.3f), LibraryTeal, new Vector3(-35, 0, 0));
            k.Ball(head, new Vector3(0, 0.03f, 0), new Vector3(0.36f, 0.38f, 0.38f), Bone);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(head, new Vector3(0.12f * s, -0.07f, -0.08f), new Vector3(0.1f, 0.09f, 0.12f), BoneShade);
                k.Ball(head, new Vector3(0.08f * s, 0.03f, -0.14f), new Vector3(0.11f, 0.1f, 0.06f), Soot);
                k.Ring(head, new Vector3(0.08f * s, 0.03f, -0.2f), new Vector3(0.14f, 0.3f, 0.14f), LibraryGold, new Vector3(90, 0, 0), 0.3f);
                k.Box(head, new Vector3(0.17f * s, 0.04f, -0.1f), new Vector3(0.015f, 0.015f, 0.2f), LibraryGold, new Vector3(0, -10 * s, 0), 0.3f);
            }

            k.Box(head, new Vector3(0, 0.045f, -0.205f), new Vector3(0.05f, 0.015f, 0.015f), LibraryGold, emission: 0.3f);
            k.Cone(head, new Vector3(0, -0.05f, -0.17f), new Vector3(0.05f, 0.06f, 0.03f), Soot, new Vector3(180, 0, 0));
            k.Box(head, new Vector3(0, -0.16f, -0.08f), new Vector3(0.22f, 0.07f, 0.16f), BoneShade);
            for (int i = -2; i <= 2; i++) k.Box(head, new Vector3(i * 0.035f, -0.125f, -0.16f), new Vector3(0.028f, 0.035f, 0.02f), Bone);
            GlowEyes(f, head, new Vector3(0, 0.03f, -0.165f), 0.08f, new Vector3(0.06f, 0.06f, 0.04f), GreenFire, 2.2f);

            // The staff hand: a dark staff crowned with green fire.
            var staffArm = Pivot(f, body, "StaffArm", new Vector3(-0.3f, 1.16f, 0));
            f.Groups.Add(staffArm);
            rig.weaponArm = staffArm;
            k.Cone(staffArm, new Vector3(0, -0.22f, 0), new Vector3(0.24f, 0.46f, 0.24f), LibraryTeal);
            k.Ring(staffArm, new Vector3(0, -0.44f, 0), new Vector3(0.26f, 0.3f, 0.26f), LibraryGold, emission: 0.15f);
            k.Ball(staffArm, new Vector3(0, -0.52f, 0), Vector3.one * 0.1f, Bone);
            var staff = Pivot(f, staffArm, "Staff", new Vector3(0, -0.53f, -0.02f), new Vector3(-12, 0, 0));
            k.Can(staff, new Vector3(0, 0.0f, 0), new Vector3(0.04f, 0.68f, 0.04f), Palette.Hex(0x3A2A22));
            k.Ring(staff, new Vector3(0, 0.72f, 0), new Vector3(0.24f, 0.4f, 0.24f), LibraryGold, new Vector3(90, 0, 0), 0.25f);
            k.Ball(staff, new Vector3(0, 0.6f, 0), Vector3.one * 0.08f, LibraryGold, emission: 0.25f);
            var staffFlame = Flame(f, staff, "StaffFlame", new Vector3(0, 0.64f, 0), 0.2f, FlameColors.GreenFire, 0.8f);
            rig.weaponTip = staffFlame;
            rig.weaponRest = new Vector3(18, 0, 0);

            var castArm = Pivot(f, body, "CastArm", new Vector3(0.3f, 1.16f, 0), new Vector3(55, 0, 12));
            f.Groups.Add(castArm);
            rig.offArm = castArm;
            k.Cone(castArm, new Vector3(0, -0.22f, 0), new Vector3(0.24f, 0.46f, 0.24f), LibraryTeal);
            k.Ring(castArm, new Vector3(0, -0.44f, 0), new Vector3(0.26f, 0.3f, 0.26f), LibraryGold, emission: 0.15f);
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
                k.Box(tome, new Vector3(0.3f * s, 0.06f, 0.19f), new Vector3(0.05f, 0.03f, 0.05f), LibraryGold, emission: 0.2f);
                k.Box(tome, new Vector3(0.3f * s, 0.06f, -0.19f), new Vector3(0.05f, 0.03f, 0.05f), LibraryGold, emission: 0.2f);
                for (int line = 0; line < 4; line++)
                {
                    k.Box(tome, new Vector3(0.15f * s, 0.064f + line * 0.0f, -0.12f + line * 0.07f), new Vector3(0.2f, 0.005f, 0.015f), Palette.Hex(0x2A6E5A), new Vector3(0, 0, 10 * s));
                }
            }

            k.Can(tome, new Vector3(0, -0.01f, 0), new Vector3(0.05f, 0.21f, 0.05f), Palette.Hex(0x5A1222), new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++) k.Box(tome, new Vector3(-0.12f + i * 0.12f, 0.28f + (i % 2) * 0.07f, 0.02f), new Vector3(0.05f, 0.05f, 0.01f), GreenFire, new Vector3(0, 0, 45), 1.6f);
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
            var paperWhite = Palette.Hex(0xFAF4E6);

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.95f, 0));
            rig.body = body;
            k.Box(body, new Vector3(0, -0.14f, -0.02f), new Vector3(1.0f, 0.06f, 0.66f), Crimson);
            k.Box(body, new Vector3(0, -0.05f, -0.02f), new Vector3(0.92f, 0.12f, 0.6f), Parchment);
            for (int i = 0; i < 3; i++) k.Box(body, new Vector3(0, -0.09f + i * 0.03f, -0.322f), new Vector3(0.9f, 0.006f, 0.01f), ParchmentShade);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(body, new Vector3(0.46f * s, -0.14f, -0.32f), new Vector3(0.12f, 0.08f, 0.07f), LibraryGold, emission: 0.2f);
            }

            for (int i = 0; i < 9; i++)
            {
                float x = -0.4f + i * 0.1f;
                k.Custom(body, ShapeMeshes.Wedge, new Vector3(x, 0.05f, -0.29f), new Vector3(0.085f, 0.13f, 0.015f), paperWhite, new Vector3(0, 0, (i % 2 == 0 ? 4 : -4)));
            }

            k.Can(body, new Vector3(0, -0.02f, 0.31f), new Vector3(0.22f, 0.52f, 0.22f), spine, new Vector3(0, 0, 90));
            for (int i = -1; i <= 1; i++) k.Ring(body, new Vector3(0.3f * i, -0.02f, 0.31f), new Vector3(0.25f, 0.4f, 0.25f), LibraryGold, new Vector3(0, 0, 90), 0.2f);
            for (int i = -1; i <= 1; i++) k.Cone(body, new Vector3(0.22f * i + 0.11f, 0.12f, 0.36f), new Vector3(0.05f, 0.14f, 0.05f), paperWhite, new Vector3(-30, 0, 0));
            var ribbon = Hang(f, body, "Ribbon", new Vector3(0.18f, -0.02f, -0.3f), 8f, 0.8f, 0.6f);
            k.Box(ribbon, new Vector3(0, -0.15f, -0.015f), new Vector3(0.06f, 0.3f, 0.01f), Palette.Hex(0xB3122E), new Vector3(-10, 0, 0));
            k.Custom(ribbon, ShapeMeshes.Wedge, new Vector3(0, -0.32f, -0.04f), new Vector3(0.06f, 0.06f, 0.01f), Palette.Hex(0xB3122E), new Vector3(-10, 0, 180));

            // The upper half is the jaw: open at rest, gaping on the wind-up, snapping shut on the strike.
            var hinge = Pivot(f, body, "Hinge", new Vector3(0, 0, 0.3f));
            rig.weaponArm = hinge;
            var cover = Part(f, hinge, "Cover", Vector3.zero);
            k.Box(cover, new Vector3(0, 0.05f, -0.32f), new Vector3(0.92f, 0.12f, 0.6f), Parchment);
            k.Box(cover, new Vector3(0, 0.14f, -0.33f), new Vector3(1.0f, 0.06f, 0.66f), Crimson);
            for (int i = 0; i < 3; i++) k.Box(cover, new Vector3(0, 0.01f + i * 0.03f, -0.622f), new Vector3(0.9f, 0.006f, 0.01f), ParchmentShade);
            for (int s = -1; s <= 1; s += 2) k.Box(cover, new Vector3(0.46f * s, 0.14f, -0.63f), new Vector3(0.12f, 0.08f, 0.07f), LibraryGold, emission: 0.2f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.4f + i * 0.1f;
                k.Custom(cover, ShapeMeshes.Wedge, new Vector3(x, -0.05f, -0.59f), new Vector3(0.085f, 0.13f, 0.015f), paperWhite, new Vector3(0, 0, 180 + (i % 2 == 0 ? 4 : -4)));
            }

            k.Ball(cover, new Vector3(0, 0.175f, -0.3f), new Vector3(0.32f, 0.03f, 0.22f), LibraryGold, emission: 0.2f);
            k.Custom(cover, ShapeMeshes.Gem, new Vector3(0, 0.2f, -0.3f), new Vector3(0.12f, 0.06f, 0.12f), GreenFire, emission: 1.2f);
            CartoonEyes(f, cover, new Vector3(0, 0.25f, -0.56f), 0.17f, 0.17f, GreenFire, 1f);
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
            Halo(f, body, new Vector3(0, -0.05f, 0.15f), 1.7f, new Color(0.3f, 1f, 0.55f, 0.3f), 0.25f, 0.6f);
            rig.bobSpeed = 1.6f;
            return Finish(f, 0.45f, new Vector3(0, 1.0f, -0.1f));
        }

        // ---------- Crystal Golem: teal crystal body, glowing core ----------

        private CharacterRig CrystalGolem(Transform parent)
        {
            var f = Begin(parent, "CrystalGolem");
            var k = f.Kit;
            var rig = f.Rig;
            var slate = Palette.Hex(0x22474B);
            var slateDark = Palette.Hex(0x163236);
            var crystal = Palette.Hex(0x3FD0BC);
            var crystalDark = Palette.Hex(0x1F8C82);
            var crystalLight = Palette.Hex(0x9FFFE0);
            var core = Palette.Hex(0xFFC83A);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(0.27f * side, 0.6f, 0));
                k.Pill(leg, new Vector3(0, -0.28f, 0), new Vector3(0.3f, 0.28f, 0.3f), slate);
                k.Custom(leg, ShapeMeshes.Shard, new Vector3(0, -0.3f, -0.15f), new Vector3(0.18f, 0.3f, 0.14f), crystal, new Vector3(-25, 0, 0), 0.25f);
                k.Box(leg, new Vector3(0, -0.52f, -0.06f), new Vector3(0.36f, 0.16f, 0.44f), slateDark);
                if (side < 0) rig.leftLeg = leg;
                else rig.rightLeg = leg;
            }

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.62f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.5f, 0.02f), new Vector3(1.08f, 0.92f, 0.76f), slate);
            k.Box(body, new Vector3(0, 0.12f, 0), new Vector3(0.78f, 0.3f, 0.6f), slateDark);
            // Crystal plates over the chest, shoulder clusters, a ridge down the back.
            var shards = new[]
            {
                (p: new Vector3(-0.3f, 0.62f, -0.3f), s: new Vector3(0.26f, 0.42f, 0.18f), e: new Vector3(-30, 0, 30), c: 0),
                (p: new Vector3(0.32f, 0.6f, -0.3f), s: new Vector3(0.24f, 0.38f, 0.18f), e: new Vector3(-30, 0, -28), c: 1),
                (p: new Vector3(-0.2f, 0.24f, -0.32f), s: new Vector3(0.2f, 0.3f, 0.14f), e: new Vector3(-50, 0, 40), c: 2),
                (p: new Vector3(0.22f, 0.22f, -0.32f), s: new Vector3(0.2f, 0.28f, 0.14f), e: new Vector3(-50, 0, -40), c: 0),
                (p: new Vector3(-0.52f, 0.95f, 0f), s: new Vector3(0.3f, 0.7f, 0.3f), e: new Vector3(0, 0, 22), c: 0),
                (p: new Vector3(-0.42f, 0.98f, 0.15f), s: new Vector3(0.22f, 0.5f, 0.22f), e: new Vector3(20, 0, 8), c: 1),
                (p: new Vector3(-0.66f, 0.84f, -0.05f), s: new Vector3(0.18f, 0.4f, 0.18f), e: new Vector3(0, 0, 50), c: 2),
                (p: new Vector3(0.52f, 0.95f, 0f), s: new Vector3(0.3f, 0.66f, 0.3f), e: new Vector3(0, 0, -22), c: 0),
                (p: new Vector3(0.42f, 1.0f, 0.15f), s: new Vector3(0.22f, 0.46f, 0.22f), e: new Vector3(20, 0, -8), c: 1),
                (p: new Vector3(0.66f, 0.84f, -0.05f), s: new Vector3(0.18f, 0.38f, 0.18f), e: new Vector3(0, 0, -50), c: 2),
                (p: new Vector3(0f, 0.95f, 0.3f), s: new Vector3(0.24f, 0.55f, 0.24f), e: new Vector3(35, 0, 0), c: 0),
                (p: new Vector3(-0.18f, 0.7f, 0.38f), s: new Vector3(0.2f, 0.45f, 0.2f), e: new Vector3(55, 0, 20), c: 1),
                (p: new Vector3(0.18f, 0.7f, 0.38f), s: new Vector3(0.2f, 0.45f, 0.2f), e: new Vector3(55, 0, -20), c: 1),
            };
            foreach (var shard in shards)
            {
                var color = shard.c == 0 ? crystal : shard.c == 1 ? crystalDark : crystalLight;
                k.Custom(body, ShapeMeshes.Shard, shard.p, shard.s, color, shard.e, shard.c == 2 ? 0.55f : 0.25f);
            }

            // The core: a gold heart in a stone ring, the Weak Spot.
            k.Ring(body, new Vector3(0, 0.48f, -0.36f), new Vector3(0.46f, 0.6f, 0.46f), slateDark, new Vector3(90, 0, 0));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                k.Custom(body, ShapeMeshes.Shard, new Vector3(0, 0.48f, -0.38f) + dir * 0.28f, new Vector3(0.07f, 0.16f, 0.07f), crystalLight,
                    Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, 0.6f);
            }

            var heart = Part(f, body, "Core", new Vector3(0, 0.48f, -0.38f));
            k.Custom(heart, ShapeMeshes.Gem, Vector3.zero, new Vector3(0.3f, 0.34f, 0.3f), core, new Vector3(-90, 0, 0), 1.6f);
            k.Ball(heart, new Vector3(0, 0, -0.06f), Vector3.one * 0.11f, Palette.Hex(0xFFF4C8), emission: 3f);
            f.Life.Pulse(heart, 0.12f, 0.8f);
            Halo(f, body, new Vector3(0, 0.48f, -0.46f), 1.0f, new Color(1f, 0.78f, 0.3f, 0.55f), 0.3f, 0.8f);
            rig.weakSpot = heart;

            var head = Part(f, body, "Head", new Vector3(0, 1.0f, -0.16f));
            rig.head = head;
            k.Box(head, new Vector3(0, 0.08f, 0), new Vector3(0.4f, 0.3f, 0.34f), slate);
            k.Box(head, new Vector3(0, 0.16f, -0.13f), new Vector3(0.46f, 0.08f, 0.12f), slateDark, new Vector3(-12, 0, 0));
            for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.09f * s, 0.07f, -0.175f), new Vector3(0.1f, 0.04f, 0.02f), core, new Vector3(0, 0, -8 * s), 2f);
            k.Custom(head, ShapeMeshes.Shard, new Vector3(0, 0.36f, 0.02f), new Vector3(0.16f, 0.36f, 0.16f), crystalLight, Vector3.zero, 0.55f);
            k.Custom(head, ShapeMeshes.Shard, new Vector3(-0.13f, 0.3f, 0.02f), new Vector3(0.12f, 0.26f, 0.12f), crystal, new Vector3(0, 0, 25), 0.25f);
            k.Custom(head, ShapeMeshes.Shard, new Vector3(0.13f, 0.3f, 0.02f), new Vector3(0.12f, 0.26f, 0.12f), crystal, new Vector3(0, 0, -25), 0.25f);

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Arm(f, body, side < 0 ? "RightArm" : "LeftArm", new Vector3(0.66f * side, 0.78f, 0), slate, 0.28f, 0.28f);
                k.Custom(arm, ShapeMeshes.Shard, new Vector3(0.05f * side, -0.36f, -0.08f), new Vector3(0.2f, 0.36f, 0.2f), crystalDark, new Vector3(-20, 0, 15 * side), 0.25f);
                // A fist of three big crystals.
                k.Ball(arm, new Vector3(0, -0.62f, 0), new Vector3(0.34f, 0.3f, 0.34f), slateDark);
                k.Custom(arm, ShapeMeshes.Shard, new Vector3(0, -0.78f, -0.04f), new Vector3(0.26f, 0.42f, 0.26f), crystal, new Vector3(180, 0, 0), 0.3f);
                k.Custom(arm, ShapeMeshes.Shard, new Vector3(0.12f, -0.72f, -0.1f), new Vector3(0.16f, 0.3f, 0.16f), crystalLight, new Vector3(160, 0, -30), 0.55f);
                k.Custom(arm, ShapeMeshes.Shard, new Vector3(-0.12f, -0.72f, 0.06f), new Vector3(0.16f, 0.28f, 0.16f), crystalDark, new Vector3(200, 0, 30), 0.25f);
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

            var orbit = Part(f, body, "Orbit", new Vector3(0, 0.5f, 0));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                k.Custom(orbit, ShapeMeshes.Shard, new Vector3(Mathf.Cos(a) * 0.98f, 0.18f * (i - 1), Mathf.Sin(a) * 0.8f), new Vector3(0.12f, 0.24f, 0.12f),
                    i == 1 ? crystalLight : crystal, new Vector3(20 * i, 0, 30 - i * 25), 0.5f);
            }

            f.Life.Spin(orbit, new Vector3(0, 32f, 0));
            rig.bobSpeed = 1.2f;
            rig.ringScale = 1.2f;
            return Finish(f, 0.85f, new Vector3(0, 1.3f, 0), 1.1f);
        }
    }
}
