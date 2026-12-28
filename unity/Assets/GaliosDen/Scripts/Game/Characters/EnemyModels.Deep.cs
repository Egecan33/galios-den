using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Deep's three (and the Mirror Shade): dark crystal and violet light.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color DeepViolet = Palette.Hex(0x32204E);
        private static readonly Color DeepVioletSoft = Palette.Hex(0x6A3FA0);
        private static readonly Color DeepCrystal = Palette.Hex(0x7A3CFF);
        private static readonly Color DeepCrystalDark = Palette.Hex(0x4A1E9E);
        private static readonly Color DeepGlow = Palette.Hex(0xC596FF);
        private static readonly Color DeepCrystalRoot = Palette.Hex(0x2E1268);
        private static readonly Color Patina = Palette.Hex(0x5E8C7C);
        private static readonly Color OldSteel = Palette.Hex(0x8E8A94);
        private static readonly Color Rust = Palette.Hex(0x9A5430);
        private static readonly Color RustDark = Palette.Hex(0x4E2A20);
        private static readonly Color RustLight = Palette.Hex(0xC98250);

        // ---------- Abyss Eye: a floating eye in violet lids, trailing tendrils ----------

        private CharacterRig AbyssEye(Transform parent)
        {
            var f = Begin(parent, "AbyssEye");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var white = Palette.Hex(0xD9CBD8);
            var vein = Palette.Hex(0xA0244A);

            var body = Part(f, f.Root, "Body", new Vector3(0, 1.3f, 0));
            rig.body = body;
            k.Ball(body, Vector3.zero, Vector3.one * 0.9f, white);
            // Wet red corners and a dark line where the lids press on the ball.
            for (int s = -1; s <= 1; s += 2) k.Ball(body, new Vector3(0.31f * s, 0, -0.24f), new Vector3(0.24f, 0.2f, 0.24f), Palette.Hex(0xB0506E));
            // Lids: two shells that leave a slit across the front.
            k.Custom(body, DomeMesh, Vector3.zero, Vector3.one * 0.98f, DeepViolet, new Vector3(36, 0, 0));
            k.Custom(body, DomeMesh, Vector3.zero, Vector3.one * 0.98f, DeepViolet, new Vector3(144, 0, 0));
            // Rims along the front edges of the lids (the arcs lie in the lids' base planes).
            k.Arc(body, Vector3.zero, new Vector2(0.49f, 0.49f), 180f, 360f, 12, new Vector2(0.07f, 0.075f), DeepVioletSoft, new Vector3(126, 0, 0));
            k.Arc(body, Vector3.zero, new Vector2(0.49f, 0.49f), 0f, 180f, 12, new Vector2(0.07f, 0.075f), DeepVioletSoft, new Vector3(234, 0, 0));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.32f;
                k.Cone(body, new Vector3(Mathf.Sin(a) * 0.4f, 0.32f - Mathf.Abs(i - 2) * 0.04f, -0.24f), new Vector3(0.06f, 0.17f, 0.045f), DeepVioletSoft,
                    new Vector3(-50, 0, -a * 50f));
            }

            // Wrinkles and warts on the lids, so they read as hide.
            for (int i = 0; i < 9; i++)
            {
                float lon = -70f + i * 40f;
                OnSphere(k, body, DomeMesh, Vector3.zero, Vector3.one * 0.47f, i % 2 == 0 ? 52f : -50f, lon, Vector3.one * (0.12f + 0.03f * (i % 3)), i % 3 == 0 ? DeepVioletSoft : Palette.Hex(0x452C6A), i * 31f);
            }

            // The lids fold over themselves when they open: three creases follow each rim round to the back of the ball.
            for (int i = 0; i < 3; i++)
            {
                var tone = Color.Lerp(DeepVioletSoft, DeepViolet, 0.35f + 0.22f * i);
                k.Arc(body, Vector3.zero, new Vector2(0.488f, 0.488f), 180f, 360f, 16, new Vector2(0.05f - 0.009f * i, 0.045f), tone, new Vector3(143f + 18f * i, 0, 0));
                k.Arc(body, Vector3.zero, new Vector2(0.488f, 0.488f), 0f, 180f, 16, new Vector2(0.05f - 0.009f * i, 0.045f), tone, new Vector3(217f - 18f * i, 0, 0));
            }

            // Behind, the nerve comes out in a bundle and runs down into the tendrils.
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.62f;
                float fan = (i - 2) * 0.075f;
                k.Stroke(body, new[]
                {
                    new Vector4(fan * 0.6f, 0.1f - 0.03f * Mathf.Abs(i - 2), 0.42f, 0.1f), new Vector4(fan * 1.5f, -0.03f, 0.52f, 0.17f), new Vector4(fan * 2.1f, -0.2f, 0.46f, 0.16f), new Vector4(Mathf.Sin(a) * 0.3f, -0.26f - Mathf.Cos(a) * 0.08f, 0.24f, 0.13f),
                }, 0.9f, new Vector3(0, 0.4f, 1), i % 2 == 0 ? DeepVioletSoft : Palette.Hex(0x4C3078), DeepViolet, steps: 3, sides: 7);
            }

            // Veins running out from the iris to either side.
            foreach (float turn in new[] { 72f, 98f, 262f, 288f })
            {
                var onFront = (Quaternion.Euler(0, 0, turn) * Quaternion.Euler(0, 90, 0)).eulerAngles;
                k.Arc(body, Vector3.zero, new Vector2(0.452f, 0.452f), 28f, 56f, 5, new Vector2(0.014f, 0.014f), vein, onFront);
                k.Arc(body, Vector3.zero, new Vector2(0.4515f, 0.4515f), 38f, 54f, 3, new Vector2(0.009f, 0.013f), vein, (Quaternion.Euler(0, 0, turn + (turn > 180f ? -9f : 9f)) * Quaternion.Euler(0, 90, 0)).eulerAngles);
            }

            // Crystals grow out of the upper lid.
            k.Fade(body, ShapeMeshes.Shard, new Vector3(0.04f, 0.5f, 0.12f), new Vector3(0.16f, 0.36f, 0.16f), DeepCrystalRoot, DeepCrystal, new Vector3(20, 0, -8), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(-0.2f, 0.43f, 0.14f), new Vector3(0.12f, 0.26f, 0.12f), DeepCrystalRoot, DeepCrystalDark, new Vector3(20, 0, 30), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(0.24f, 0.41f, 0.1f), new Vector3(0.1f, 0.22f, 0.1f), DeepCrystalRoot, DeepGlow, new Vector3(10, 0, -34), 0f, 0.6f);

            // The iris turns about the eyeball's centre, so it rolls across the surface.
            var iris = Part(f, body, "Iris", Vector3.zero);
            k.Can(iris, new Vector3(0, 0, -0.43f), new Vector3(0.5f, 0.018f, 0.5f), Palette.Hex(0x2A0A52), new Vector3(90, 0, 0));
            k.Can(iris, new Vector3(0, 0, -0.436f), new Vector3(0.43f, 0.018f, 0.43f), Palette.Hex(0x7A2AD8), new Vector3(90, 0, 0), 0.35f);
            for (int i = 0; i < 12; i++)
            {
                // Spokes in the iris, light between dark.
                var spoke = Quaternion.Euler(0, 0, i * 30f + 15f);
                k.Box(iris, spoke * new Vector3(0, 0.165f, 0) + new Vector3(0, 0, -0.456f), new Vector3(0.022f, 0.085f, 0.006f), Palette.Hex(0xE09CFF), spoke.eulerAngles, 0.5f);
            }

            k.Can(iris, new Vector3(0, 0, -0.44f), new Vector3(0.25f, 0.026f, 0.25f), Palette.Hex(0xC060FF), new Vector3(90, 0, 0), 0.7f);
            k.Ball(iris, new Vector3(0, 0, -0.462f), new Vector3(0.085f, 0.3f, 0.045f), Palette.Hex(0x08040E));
            k.Ball(iris, new Vector3(0.09f, 0.1f, -0.47f), Vector3.one * 0.06f, Color.white, emission: 1.2f);
            f.Life.Swing(iris, new Vector3(9f, 18f, 0), 0.27f);
            rig.eyes.Add(iris);
            rig.weakSpot = Anchor(f, iris, "Pupil", new Vector3(0, 0, -0.46f));
            rig.castOrigin = rig.weakSpot;
            rig.weaponTip = rig.weakSpot;

            // Tendrils trail from the back and the underside, each waving on its own beat.
            for (int t = 0; t < 5; t++)
            {
                float a = (t - 2) * 0.62f;
                var root = new Vector3(Mathf.Sin(a) * 0.3f, -0.22f - Mathf.Cos(a) * 0.08f, 0.22f);
                var tendril = Part(f, body, "Tendril" + t, root, new Vector3(-30 + Mathf.Abs(t - 2) * 6f, 0, -a * 40f));
                k.Stroke(tendril, new[]
                {
                    new Vector4(0, 0.05f, 0, 0.14f), new Vector4(0, -0.12f, 0f, 0.125f), new Vector4(0, -0.3f, 0.035f, 0.1f), new Vector4(0, -0.48f, 0.11f, 0.075f), new Vector4(0, -0.64f, 0.215f, 0.05f), new Vector4(0, -0.72f, 0.28f, 0.03f),
                }, 1f, Vector3.right, t % 2 == 0 ? DeepViolet : Palette.Hex(0x452C6A), DeepVioletSoft, steps: 3, sides: 7);
                // Pale suckers down the front of each.
                for (int i = 0; i < 4; i++) k.Ball(tendril, new Vector3(0, -0.14f - i * 0.13f, -0.055f + 0.016f * i * i + 0.004f * i), new Vector3(0.06f, 0.06f, 0.03f) * (1f - 0.16f * i), Palette.Hex(0xA884D0), new Vector3(-10f * i, 0, 0));
                k.Ball(tendril, new Vector3(0, -0.72f, 0.28f), Vector3.one * 0.07f, DeepGlow, emission: 0.9f);
                f.Life.Swing(tendril, new Vector3(14f, 0, 10f), 0.7f + t * 0.07f, t * 0.21f);
            }

            var orbit = Part(f, body, "Crystals", Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                k.Fade(orbit, ShapeMeshes.Shard, new Vector3(Mathf.Cos(a) * 0.82f, 0.15f * (i - 1), Mathf.Sin(a) * 0.7f), new Vector3(0.1f, 0.22f, 0.1f),
                    DeepCrystalRoot, i == 0 ? DeepGlow : DeepCrystal, new Vector3(i * 30f, 0, 20f - i * 20f), 0f, 0.6f);
            }

            f.Life.Spin(orbit, new Vector3(0, -28f, 0));
            Halo(f, body, new Vector3(0, 0, 0.35f), 2.2f, new Color(0.55f, 0.25f, 1f, 0.32f), 0.25f, 0.45f);
            rig.ringScale = 1f;
            rig.bobSpeed = 1.1f;
            return Finish(f, 0.55f, new Vector3(0, 1.3f, 0));
        }

        // ---------- Rust Sentinel: an old knight's armour, grown through with crystal ----------

        /// <summary>The upper breastplate, bent round the chest, its lower edge standing proud of the belly.</summary>
        private static Mesh SentinelChest => SculptMeshes.Plate("GD_SentinelChest", new[]
        {
            new Vector2(0.545f, -0.5f), new Vector2(0.55f, -0.3f), new Vector2(0.535f, 0.1f), new Vector2(0.45f, 0.4f), new Vector2(0.36f, 0.5f),
        }, new[] { new Vector2(70, 70), new Vector2(76, 76), new Vector2(66, 66), new Vector2(50, 50), new Vector2(38, 38) }, 0.05f, 16);

        private static Mesh LameEdge => SculptMeshes.Hoop("GD_EnemyLameEdge", new[] { new Vector2(0.555f, -0.5f), new Vector2(0.562f, 0f), new Vector2(0.55f, 0.5f) }, 0.045f, 22);

        private CharacterRig RustSentinel(Transform parent)
        {
            var f = Begin(parent, "RustSentinel");
            var k = f.Kit;
            var rig = f.Rig;
            var wood = Palette.Hex(0x3A2A22);

            Legs(f, 0.66f, 0.2f, 0.22f, Rust, RustDark, Palette.Hex(0x2E1A10));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.66f, 0));
            rig.body = body;
            k.Custom(body, CuirassMesh, new Vector3(0, 0.42f, 0), new Vector3(0.9f, 0.86f, 0.66f), Rust);
            k.Custom(body, SentinelChest, new Vector3(0, 0.56f, 0), new Vector3(0.9f, 0.4f, 0.68f), RustLight);
            k.Custom(body, SculptMeshes.Hoop("GD_SentinelBelly", new[] { new Vector2(0.52f, -0.5f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f) }, 0.04f, 22), new Vector3(0, 0.27f, 0), new Vector3(0.82f, 0.13f, 0.62f), RustDark);
            // The breastplate comes to a ridge: worn steel shows on the high places, green in the seams.
            k.Stroke(body, new[] { new Vector4(0, 0.74f, -0.27f, 0.02f), new Vector4(0, 0.6f, -0.366f, 0.05f), new Vector4(0, 0.37f, -0.385f, 0.055f), new Vector4(0, 0.16f, -0.325f, 0.03f) }, 0.8f, Vector3.back, OldSteel, steps: 2);
            for (int s = -1; s <= 1; s += 2)
            {
                // Verdigris runs along the lower edge of the plate; the high places are worn to bare steel.
                k.Stroke(body, new[] { new Vector4(0.02f * s, 0.375f, -0.383f, 0.03f), new Vector4(0.2f * s, 0.375f, -0.345f, 0.034f), new Vector4(0.36f * s, 0.38f, -0.245f, 0.03f), new Vector4(0.47f * s, 0.385f, -0.08f, 0.012f) }, 0.8f, new Vector3(s, 0, -1), Patina, steps: 2);
                k.Stroke(body, new[] { new Vector4(0.1f * s, 0.69f, -0.31f, 0.01f), new Vector4(0.2f * s, 0.665f, -0.315f, 0.05f), new Vector4(0.33f * s, 0.6f, -0.265f, 0.045f), new Vector4(0.41f * s, 0.52f, -0.19f, 0.008f) }, 0.4f, new Vector3(0.6f * s, 0, -1), OldSteel, steps: 2);
                for (int i = 0; i < 3; i++) k.Ball(body, new Vector3((0.12f + 0.125f * i) * s, 0.42f, -0.372f + 0.018f * i + 0.022f * i * i), Vector3.one * 0.042f, RustDark);
                // Knee cops and shin plates on the legs.
                var leg = s < 0 ? rig.leftLeg : rig.rightLeg;
                k.Block(leg, new Vector3(0, -0.28f, -0.1f), new Vector3(0.2f, 0.16f, 0.11f), RustLight, bevel: 0.04f);
                k.Block(leg, new Vector3(0, -0.44f, -0.09f), new Vector3(0.18f, 0.18f, 0.1f), Rust, bevel: 0.03f);
                k.Box(leg, new Vector3(0, -0.365f, -0.12f), new Vector3(0.19f, 0.024f, 0.08f), Patina);
            }

            k.Ring(body, new Vector3(0, 0.08f, 0), new Vector3(0.86f, 0.3f, 0.66f), RustDark);
            for (int i = 0; i < 3; i++)
            {
                k.Custom(body, LameMesh, new Vector3(0, -0.035f - i * 0.095f, -0.03f), new Vector3(0.79f - i * 0.02f, 0.13f, 0.63f - i * 0.01f), i % 2 == 0 ? Rust : RustDark);
                k.Custom(body, LameEdge, new Vector3(0, -0.092f - i * 0.095f, -0.03f), new Vector3(0.79f - i * 0.02f, 0.02f, 0.63f - i * 0.01f), i == 1 ? Patina : RustLight);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Pauldron(k, body, new Vector3(0.475f * s, 0.7f, 0), new Vector3(0.5f, 0.38f, 0.56f), s, s < 0 ? RustLight : Rust, RustDark, s < 0 ? OldSteel : Patina, 28f);
                for (int r = 0; r < 3; r++) k.Ball(body, new Vector3((0.3f + r * 0.1f) * s, 0.84f - r * 0.07f, -0.22f), Vector3.one * 0.055f, OldSteel);
            }

            // Violet crystal bursting from the right shoulder, the chest and the back.
            k.Fade(body, ShapeMeshes.Shard, new Vector3(-0.5f, 0.92f, 0.06f), new Vector3(0.22f, 0.5f, 0.22f), DeepCrystalRoot, DeepCrystal, new Vector3(10, 0, 22), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(-0.38f, 0.96f, 0.16f), new Vector3(0.15f, 0.36f, 0.15f), DeepCrystalRoot, DeepGlow, new Vector3(25, 0, 6), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(-0.64f, 0.82f, -0.02f), new Vector3(0.13f, 0.3f, 0.13f), DeepCrystalRoot, DeepCrystalDark, new Vector3(0, 0, 55), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(0.18f, 0.3f, -0.32f), new Vector3(0.14f, 0.28f, 0.12f), DeepCrystalRoot, DeepCrystal, new Vector3(-60, 0, -30), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(0.1f, 0.24f, -0.3f), new Vector3(0.09f, 0.18f, 0.08f), DeepCrystalRoot, DeepGlow, new Vector3(-70, 0, 20), 0f, 0.6f);
            k.Fade(body, ShapeMeshes.Shard, new Vector3(0.12f, 0.7f, 0.34f), new Vector3(0.2f, 0.44f, 0.2f), DeepCrystalRoot, DeepCrystalDark, new Vector3(50, 0, -20), 0f, 0.6f);

            // A great helm with a T-shaped visor glowing violet.
            var head = Part(f, body, "Head", new Vector3(0, 0.94f, -0.06f));
            rig.head = head;
            k.Can(head, new Vector3(0, 0.1f, 0), new Vector3(0.38f, 0.17f, 0.36f), Rust);
            k.Custom(head, DomeMesh, new Vector3(0, 0.25f, 0), new Vector3(0.4f, 0.28f, 0.38f), RustLight);
            k.Can(head, new Vector3(0, 0.25f, 0), new Vector3(0.4f, 0.02f, 0.38f), OldSteel);
            k.Arc(head, new Vector3(0, 0.24f, 0), new Vector2(0.195f, 0.155f), 10f, 170f, 9, new Vector2(0.035f, 0.05f), OldSteel, new Vector3(0, 90, 0));
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) k.Box(head, new Vector3((0.075f + 0.035f * i) * s, 0.0f, -0.172f + 0.017f * i), new Vector3(0.014f, 0.07f, 0.02f), Palette.Hex(0x120A1C));
            k.Box(head, new Vector3(0, 0.12f, -0.17f), new Vector3(0.06f, 0.3f, 0.05f), OldSteel);
            k.Can(head, new Vector3(0, -0.06f, 0), new Vector3(0.45f, 0.035f, 0.43f), Patina);
            k.Box(head, new Vector3(0, 0.15f, -0.185f), new Vector3(0.3f, 0.07f, 0.02f), Palette.Hex(0x120A1C));
            k.Box(head, new Vector3(0, 0.2f, -0.192f), new Vector3(0.34f, 0.03f, 0.04f), OldSteel);
            k.Box(head, new Vector3(0, 0.05f, -0.19f), new Vector3(0.09f, 0.17f, 0.02f), Palette.Hex(0x120A1C));
            k.Fade(head, ShapeMeshes.Shard, new Vector3(0.15f, 0.34f, 0.05f), new Vector3(0.1f, 0.24f, 0.1f), DeepCrystalRoot, DeepCrystal, new Vector3(0, 0, -30), 0f, 0.6f);
            var visor = Part(f, head, "Eyes", new Vector3(0, 0.12f, -0.205f));
            k.Box(visor, new Vector3(0, 0.03f, 0), new Vector3(0.26f, 0.04f, 0.02f), Palette.Hex(0xB07CFF), emission: 0.7f);
            k.Box(visor, new Vector3(0, -0.06f, 0), new Vector3(0.04f, 0.13f, 0.02f), Palette.Hex(0xB07CFF), emission: 0.6f);
            rig.eyes.Add(visor);
            Halo(f, head, new Vector3(0, 0.12f, -0.24f), 0.6f, new Color(0.6f, 0.35f, 1f, 0.28f), 0.3f, 0.9f);

            // A rusted halberd held upright.
            var arm = Arm(f, body, "HalberdArm", new Vector3(-0.56f, 0.68f, 0), Rust, 0.2f, 0.27f);
            k.Custom(arm, BossCuff, new Vector3(0, -0.41f, 0), new Vector3(0.3f, 0.2f, 0.3f), RustLight);
            k.Can(arm, new Vector3(0, -0.32f, 0), new Vector3(0.31f, 0.012f, 0.31f), Patina);
            Fist(k, arm, new Vector3(0, -0.6f, 0), 0.2f, RustDark, -1, new Vector3(90, 0, 0));
            var halberd = Pivot(f, arm, "Halberd", new Vector3(0, -0.6f, -0.02f), new Vector3(-14, 0, 0));
            k.Can(halberd, new Vector3(0, 0.45f, 0), new Vector3(0.06f, 1.05f, 0.06f), wood);
            k.Custom(halberd, AxeBladeMesh, new Vector3(-0.04f, 1.22f, 0), new Vector3(0.9f, 0.8f, 0.035f), OldSteel, new Vector3(0, 180, 0));
            k.Custom(halberd, AxeBladeMesh, new Vector3(-0.035f, 1.22f, 0), new Vector3(0.68f, 0.62f, 0.06f), Rust, new Vector3(0, 180, 0));
            k.Cone(halberd, new Vector3(0, 1.62f, 0), new Vector3(0.1f, 0.42f, 0.07f), OldSteel);
            k.Cone(halberd, new Vector3(0.14f, 1.22f, 0), new Vector3(0.06f, 0.2f, 0.04f), Rust, new Vector3(0, 0, -100));
            k.Ring(halberd, new Vector3(0, 1.38f, 0), new Vector3(0.11f, 0.4f, 0.11f), Patina);
            for (int i = 0; i < 4; i++) k.Ring(halberd, new Vector3(0, -0.12f + i * 0.07f, 0), new Vector3(0.09f, 0.3f, 0.09f), Palette.Hex(0x6A4A34), new Vector3(0, 0, i % 2 == 0 ? 12 : -12));
            k.Fade(halberd, ShapeMeshes.Shard, new Vector3(-0.2f, 1.05f, 0.02f), new Vector3(0.09f, 0.18f, 0.09f), DeepCrystalRoot, DeepCrystal, new Vector3(0, 0, 30), 0f, 0.6f);
            rig.weaponArm = arm;
            rig.weaponRest = new Vector3(14, 0, 0);
            rig.weaponTip = Anchor(f, halberd, "Tip", new Vector3(0, 1.82f, 0));

            var offArm = Arm(f, body, "OffArm", new Vector3(0.56f, 0.68f, 0), Rust, 0.2f, 0.27f, new Vector3(8, 0, 8));
            k.Custom(offArm, BossCuff, new Vector3(0, -0.41f, 0), new Vector3(0.3f, 0.2f, 0.3f), RustLight);
            k.Can(offArm, new Vector3(0, -0.32f, 0), new Vector3(0.31f, 0.012f, 0.31f), Patina);
            Fist(k, offArm, new Vector3(0, -0.6f, 0), 0.2f, RustDark, 1);
            k.Fade(offArm, ShapeMeshes.Shard, new Vector3(0.1f, -0.5f, 0.06f), new Vector3(0.1f, 0.22f, 0.1f), DeepCrystalRoot, DeepGlow, new Vector3(0, 0, -40), 0f, 0.6f);
            rig.offArm = offArm;

            // A tattered violet cloak.
            var cloak = Hang(f, body, "Cloak", new Vector3(0, 0.84f, 0.3f), 6f, 0.7f, 0.5f);
            // Torn to strips at the hem, the lining a shade lighter where it turns.
            k.Custom(cloak, SculptMeshes.Drape("GD_SentinelCloak", 4f, 0.1f, 0.74f, 0.12f, 0.34f, 28, 9), Vector3.zero, new Vector3(0.94f, 1.16f, 1f), Palette.Hex(0x43296E));

            rig.castOrigin = Anchor(f, head, "Cast", new Vector3(0, 0.12f, -0.26f));
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.3f;
            return Finish(f, 0.65f, new Vector3(0, 1.25f, 0), 1.12f);
        }

        // ---------- Den Leech: a rearing segmented leech with a lamprey mouth ----------

        /// <summary>The leech's mouth: a puckered funnel of flesh whose rim rolls in towards the teeth.</summary>
        private static Mesh LeechLip => SculptMeshes.Skirt("GD_LeechLip", new[]
        {
            new Vector2(0.3f, -0.55f), new Vector2(0.4f, -0.2f), new Vector2(0.485f, 0.12f), new Vector2(0.5f, 0.32f), new Vector2(0.455f, 0.47f), new Vector2(0.375f, 0.5f), new Vector2(0.32f, 0.38f),
        }, 13, 0.11f, 0f, 4, true);

        private CharacterRig DenLeech(Transform parent)
        {
            var f = Begin(parent, "DenLeech");
            var k = f.Kit;
            var rig = f.Rig;
            var hide = Palette.Hex(0x43305A);
            var band = Palette.Hex(0x2A1C3A);
            var belly = Palette.Hex(0xA67A9C);
            var throat = Palette.Hex(0xFF4A9A);
            var lip = Palette.Hex(0xB2386E);
            var teeth = Palette.Hex(0xEDE4D4);
            var spot = Palette.Hex(0x7AF0FF);

            // The tail coils behind and curls up towards its end, so it clears the floor when the leech leans back.
            var body = Part(f, f.Root, "Body", new Vector3(0, 0, 0.3f));
            rig.body = body;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.55f;
                float r = 0.3f - i * 0.03f;
                var at = new Vector3(Mathf.Sin(a) * 0.32f, r * 0.8f + (i == 0 ? 0f : 0.02f + 0.03f * i), 0.1f + i * 0.1f + Mathf.Cos(a) * 0.08f);
                k.Ball(body, at, new Vector3(r * 2f, r * 1.6f, r * 2f), i % 2 == 0 ? hide : Palette.Hex(0x573E72));
                if (i % 2 == 0) k.Ball(body, at + new Vector3(r * 0.8f, r * 0.4f, 0), Vector3.one * 0.045f, spot, emission: 0.6f);
            }

            k.Ball(body, new Vector3(0, 0.24f, -0.05f), new Vector3(0.68f, 0.5f, 0.64f), hide);
            k.Ball(body, new Vector3(0, 0.23f, -0.2f), new Vector3(0.46f, 0.38f, 0.38f), belly);
            k.Ring(body, new Vector3(0, 0.38f, -0.06f), new Vector3(0.575f, 0.22f, 0.545f), band);
            // Slime where it rests, and wet lights along the back.
            k.Can(f.Root, new Vector3(0, 0.012f, 0.25f), new Vector3(1.0f, 0.008f, 0.86f), Palette.Hex(0x5A3A78));
            k.Ball(body, new Vector3(-0.2f, 0.37f, -0.24f), new Vector3(0.12f, 0.05f, 0.05f), Palette.Hex(0xE6C8F0), new Vector3(0, 0, 32), 0.1f);

            // The rearing column: each segment sways a little behind the one below.
            var seg = Part(f, body, "Rise", new Vector3(0, 0.36f, -0.08f));
            k.Ball(seg, new Vector3(0, 0.12f, 0), new Vector3(0.56f, 0.42f, 0.52f), hide);
            k.Ball(seg, new Vector3(0, 0.12f, -0.15f), new Vector3(0.4f, 0.32f, 0.26f), belly);
            k.Ring(seg, new Vector3(0, 0.285f, 0), new Vector3(0.455f, 0.2f, 0.425f), band);
            for (int i = 0; i < 2; i++) k.Box(seg, new Vector3(0, 0.07f + 0.09f * i, -0.277f + 0.012f * i), new Vector3(0.26f, 0.016f, 0.03f), Palette.Hex(0x7A4E78));
            k.Ball(seg, new Vector3(-0.17f, 0.23f, -0.17f), new Vector3(0.1f, 0.045f, 0.05f), Palette.Hex(0xE6C8F0), new Vector3(0, 0, 34), 0.1f);
            for (int s = -1; s <= 1; s += 2) k.Ball(seg, new Vector3(0.25f * s, 0.16f, -0.05f), Vector3.one * 0.05f, spot, emission: 0.6f);
            // Soft spines down the back.
            for (int i = 0; i < 2; i++) k.Stroke(seg, new[] { new Vector4(0, 0.04f + 0.14f * i, 0.22f, 0.11f), new Vector4(0, 0.075f + 0.14f * i, 0.29f, 0.07f), new Vector4(0, 0.06f + 0.14f * i, 0.37f, 0.008f) }, 0.6f, Vector3.right, hide, lip, steps: 2);
            f.Life.Swing(seg, new Vector3(4f, 0, 6f), 0.5f);

            var neck = Part(f, seg, "Neck", new Vector3(0, 0.3f, 0));
            rig.weaponArm = neck;
            rig.weaponRest = Vector3.zero;
            rig.weaponRaised = new Vector3(28, 0, 0);
            rig.weaponStruck = new Vector3(-42, 0, 0);
            k.Ball(neck, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.38f, 0.46f), Palette.Hex(0x573E72));
            k.Ball(neck, new Vector3(0, 0.12f, -0.14f), new Vector3(0.36f, 0.28f, 0.24f), belly);
            k.Ball(neck, new Vector3(0, 0.36f, -0.02f), new Vector3(0.46f, 0.36f, 0.44f), hide);
            k.Ball(neck, new Vector3(0, 0.36f, -0.14f), new Vector3(0.32f, 0.26f, 0.22f), belly);
            k.Ring(neck, new Vector3(0, 0.245f, -0.01f), new Vector3(0.415f, 0.2f, 0.395f), band);
            k.Ring(neck, new Vector3(0, -0.02f, 0), new Vector3(0.415f, 0.19f, 0.395f), band);
            k.Ball(neck, new Vector3(-0.15f, 0.22f, -0.15f), new Vector3(0.09f, 0.04f, 0.05f), Palette.Hex(0xE6C8F0), new Vector3(0, 0, 34), 0.1f);
            k.Ball(neck, new Vector3(-0.14f, 0.45f, -0.14f), new Vector3(0.08f, 0.04f, 0.05f), Palette.Hex(0xE6C8F0), new Vector3(0, 0, 34), 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(neck, new Vector3(0.23f * s, 0.14f, -0.04f), Vector3.one * 0.045f, spot, emission: 0.6f);
                k.Ball(neck, new Vector3(0.21f * s, 0.38f, -0.04f), Vector3.one * 0.04f, spot, emission: 0.6f);
            }

            for (int i = 0; i < 3; i++) k.Stroke(neck, new[] { new Vector4(0, 0.08f + 0.14f * i, 0.19f, 0.1f), new Vector4(0, 0.115f + 0.14f * i, 0.255f, 0.065f), new Vector4(0, 0.1f + 0.14f * i, 0.33f, 0.008f) }, 0.6f, Vector3.right, hide, lip, steps: 2);

            // The head turns to face forward: a round mouth ringed with teeth.
            var head = Part(f, neck, "Head", new Vector3(0, 0.55f, -0.04f), new Vector3(-62, 0, 0));
            rig.head = head;
            k.Pill(head, new Vector3(0, 0.08f, 0), new Vector3(0.48f, 0.16f, 0.44f), hide);
            k.Custom(head, LeechLip, new Vector3(0, 0.13f, 0), new Vector3(0.76f, 0.3f, 0.76f), lip);
            k.Ring(head, new Vector3(0, 0.245f, 0), new Vector3(0.5f, 0.3f, 0.5f), Palette.Hex(0xE06A94));
            // Feelers round the mouth taste the air; the two lower ones are longest.
            for (int i = 0; i < 6; i++)
            {
                var out1 = Quaternion.Euler(0, 30f + i * 60f, 0) * Vector3.back;
                float len = out1.z < -0.3f ? 1.35f : 1f;
                k.Stroke(head, new[] { Key(out1 * 0.33f + Vector3.up * 0.12f, 0.085f), Key(out1 * (0.33f + 0.1f * len) + Vector3.up * 0.17f, 0.06f), Key(out1 * (0.33f + 0.19f * len) + Vector3.up * 0.28f, 0.042f), Key(out1 * (0.33f + 0.23f * len) + Vector3.up * (0.4f + 0.05f * len), 0.008f) }, 1f, Vector3.up, lip, throat, steps: 2);
            }

            k.Can(head, new Vector3(0, 0.2f, 0), new Vector3(0.42f, 0.03f, 0.42f), Palette.Hex(0x3A0620));
            k.Can(head, new Vector3(0, 0.21f, 0), new Vector3(0.28f, 0.026f, 0.28f), Palette.Hex(0x8E1450), emission: 0.2f);
            k.Can(head, new Vector3(0, 0.222f, 0), new Vector3(0.15f, 0.02f, 0.15f), throat, emission: 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 2; i++) k.Ball(head, new Vector3(0.16f * s + 0.05f * i * s, 0.12f, 0.2f + i * 0.04f), Vector3.one * 0.045f, spot, emission: 0.6f);
            }

            var outer = Part(f, head, "OuterTeeth", new Vector3(0, 0.24f, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                k.Cone(outer, dir * 0.26f, new Vector3(0.07f, 0.15f, 0.055f), teeth, Quaternion.LookRotation(Vector3.up, -dir).eulerAngles);
            }

            f.Life.Spin(outer, new Vector3(0, 22f, 0));
            var inner = Part(f, head, "InnerTeeth", new Vector3(0, 0.23f, 0));
            for (int ring = 0; ring < 2; ring++)
            {
                int count = ring == 0 ? 9 : 6;
                float radius = ring == 0 ? 0.17f : 0.1f;
                for (int i = 0; i < count; i++)
                {
                    float a = (i + ring * 0.5f) * Mathf.PI * 2f / count;
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    k.Cone(inner, dir * radius, new Vector3(0.045f, 0.095f, 0.036f), teeth, Quaternion.LookRotation(Vector3.up, -dir).eulerAngles);
                }
            }

            f.Life.Spin(inner, new Vector3(0, -40f, 0));
            Halo(f, head, new Vector3(0, 0.3f, 0), 0.8f, new Color(1f, 0.25f, 0.65f, 0.26f), 0.3f, 1.1f);
            rig.weaponTip = Anchor(f, head, "Tip", new Vector3(0, 0.3f, 0));
            rig.castOrigin = rig.weaponTip;
            rig.ringScale = 1.05f;
            rig.bobAmplitude = 0.02f;
            rig.breathRate = 0.45f;
            rig.breathDepth = 0.04f;
            // It lies on the floor: only a breath of sway, or it would sink into the stone.
            rig.bobAmplitude = 0.012f;
            return Finish(f, 0.6f, new Vector3(0, 0.95f, 0));
        }
    }
}
