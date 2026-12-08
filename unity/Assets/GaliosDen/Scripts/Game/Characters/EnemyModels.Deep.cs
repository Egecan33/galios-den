using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>The Deep's three (and the Mirror Shade): dark crystal and violet light.</summary>
    public sealed partial class EnemyModels
    {
        private static readonly Color DeepViolet = Palette.Hex(0x2A1840);
        private static readonly Color DeepVioletSoft = Palette.Hex(0x45286A);
        private static readonly Color DeepCrystal = Palette.Hex(0x7A3CFF);
        private static readonly Color DeepCrystalDark = Palette.Hex(0x4A1E9E);
        private static readonly Color DeepGlow = Palette.Hex(0xB07CFF);
        private static readonly Color Rust = Palette.Hex(0x8A4A2A);
        private static readonly Color RustDark = Palette.Hex(0x5E3420);
        private static readonly Color RustLight = Palette.Hex(0xA8643A);

        // ---------- Abyss Eye: a floating eye in violet lids, trailing tendrils ----------

        private CharacterRig AbyssEye(Transform parent)
        {
            var f = Begin(parent, "AbyssEye");
            var k = f.Kit;
            var rig = f.Rig;
            rig.floating = true;
            var white = Palette.Hex(0xE6DEEE);
            var vein = Palette.Hex(0xA0244A);

            var body = Part(f, f.Root, "Body", new Vector3(0, 1.3f, 0));
            rig.body = body;
            k.Ball(body, Vector3.zero, Vector3.one * 0.9f, white);
            // Lids: two shells that leave a slit across the front.
            k.Custom(body, DomeMesh, Vector3.zero, Vector3.one * 0.98f, DeepViolet, new Vector3(36, 0, 0));
            k.Custom(body, DomeMesh, Vector3.zero, Vector3.one * 0.98f, DeepViolet, new Vector3(144, 0, 0));
            // Rims along the front edges of the lids (the arcs lie in the lids' base planes).
            k.Arc(body, Vector3.zero, new Vector2(0.49f, 0.49f), 180f, 360f, 12, new Vector2(0.04f, 0.05f), DeepVioletSoft, new Vector3(126, 0, 0));
            k.Arc(body, Vector3.zero, new Vector2(0.49f, 0.49f), 0f, 180f, 12, new Vector2(0.04f, 0.05f), DeepVioletSoft, new Vector3(234, 0, 0));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.32f;
                k.Cone(body, new Vector3(Mathf.Sin(a) * 0.4f, 0.32f - Mathf.Abs(i - 2) * 0.04f, -0.24f), new Vector3(0.04f, 0.12f, 0.03f), DeepViolet,
                    new Vector3(-50, 0, -a * 50f));
            }

            // Veins running out from the iris to either side.
            foreach (float turn in new[] { 72f, 98f, 262f, 288f })
            {
                var onFront = (Quaternion.Euler(0, 0, turn) * Quaternion.Euler(0, 90, 0)).eulerAngles;
                k.Arc(body, Vector3.zero, new Vector2(0.452f, 0.452f), 30f, 52f, 3, new Vector2(0.01f, 0.012f), vein, onFront);
            }

            // Crystals grow out of the upper lid.
            k.Custom(body, ShapeMeshes.Shard, new Vector3(0.04f, 0.5f, 0.12f), new Vector3(0.16f, 0.36f, 0.16f), DeepCrystal, new Vector3(20, 0, -8), 0.6f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(-0.2f, 0.43f, 0.14f), new Vector3(0.12f, 0.26f, 0.12f), DeepCrystalDark, new Vector3(20, 0, 30), 0.5f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(0.24f, 0.41f, 0.1f), new Vector3(0.1f, 0.22f, 0.1f), DeepGlow, new Vector3(10, 0, -34), 0.7f);

            // The iris turns about the eyeball's centre, so it rolls across the surface.
            var iris = Part(f, body, "Iris", Vector3.zero);
            k.Can(iris, new Vector3(0, 0, -0.43f), new Vector3(0.44f, 0.02f, 0.44f), Palette.Hex(0x6A1EC8), new Vector3(90, 0, 0), 0.9f);
            k.Can(iris, new Vector3(0, 0, -0.44f), new Vector3(0.3f, 0.02f, 0.3f), Palette.Hex(0xC060FF), new Vector3(90, 0, 0), 1.4f);
            k.Ball(iris, new Vector3(0, 0, -0.45f), new Vector3(0.07f, 0.26f, 0.04f), Palette.Hex(0x08040E));
            k.Ball(iris, new Vector3(0.07f, 0.08f, -0.455f), Vector3.one * 0.04f, Color.white, emission: 2.5f);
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
                for (int i = 0; i < 4; i++)
                {
                    float r = 0.1f - i * 0.02f;
                    k.Pill(tendril, new Vector3(0, -0.12f - i * 0.17f, 0.03f * i * i), new Vector3(r, 0.1f, r), DeepViolet, new Vector3(-8 * i, 0, 0));
                }

                k.Ball(tendril, new Vector3(0, -0.72f, 0.28f), Vector3.one * 0.06f, DeepGlow, emission: 2f);
                f.Life.Swing(tendril, new Vector3(14f, 0, 10f), 0.7f + t * 0.07f, t * 0.21f);
            }

            var orbit = Part(f, body, "Crystals", Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                k.Custom(orbit, ShapeMeshes.Shard, new Vector3(Mathf.Cos(a) * 0.82f, 0.15f * (i - 1), Mathf.Sin(a) * 0.7f), new Vector3(0.1f, 0.22f, 0.1f),
                    i == 0 ? DeepGlow : DeepCrystal, new Vector3(i * 30f, 0, 20f - i * 20f), 0.7f);
            }

            f.Life.Spin(orbit, new Vector3(0, -28f, 0));
            Halo(f, body, new Vector3(0, 0, 0.35f), 2.2f, new Color(0.55f, 0.25f, 1f, 0.45f), 0.25f, 0.45f);
            rig.ringScale = 1f;
            rig.bobSpeed = 1.1f;
            return Finish(f, 0.55f, new Vector3(0, 1.3f, 0));
        }

        // ---------- Rust Sentinel: an old knight's armour, grown through with crystal ----------

        private CharacterRig RustSentinel(Transform parent)
        {
            var f = Begin(parent, "RustSentinel");
            var k = f.Kit;
            var rig = f.Rig;
            var wood = Palette.Hex(0x3A2A22);

            Legs(f, 0.66f, 0.2f, 0.22f, Rust, RustDark, Palette.Hex(0x2E1A10));

            var body = Part(f, f.Root, "Body", new Vector3(0, 0.66f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.42f, 0), new Vector3(0.94f, 0.84f, 0.66f), Rust);
            k.Box(body, new Vector3(0, 0.44f, -0.3f), new Vector3(0.05f, 0.5f, 0.06f), RustLight);
            k.Ring(body, new Vector3(0, 0.08f, 0), new Vector3(0.86f, 0.3f, 0.66f), RustDark);
            for (int i = 0; i < 3; i++)
            {
                k.Box(body, new Vector3(0, -0.04f - i * 0.1f, -0.06f), new Vector3(0.84f - i * 0.06f, 0.1f, 0.62f - i * 0.04f), i % 2 == 0 ? Rust : RustDark);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                k.Custom(body, DomeMesh, new Vector3(0.44f * s, 0.66f, 0), new Vector3(0.5f, 0.44f, 0.52f), Rust, new Vector3(0, 0, -24 * s));
                k.Custom(body, DomeMesh, new Vector3(0.47f * s, 0.6f, 0), new Vector3(0.56f, 0.3f, 0.58f), RustDark, new Vector3(0, 0, -30 * s));
                for (int r = 0; r < 3; r++) k.Ball(body, new Vector3((0.3f + r * 0.1f) * s, 0.84f - r * 0.07f, -0.22f), Vector3.one * 0.05f, RustLight);
            }

            // Violet crystal bursting from the right shoulder, the chest and the back.
            k.Custom(body, ShapeMeshes.Shard, new Vector3(-0.5f, 0.92f, 0.06f), new Vector3(0.22f, 0.5f, 0.22f), DeepCrystal, new Vector3(10, 0, 22), 0.55f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(-0.38f, 0.96f, 0.16f), new Vector3(0.15f, 0.36f, 0.15f), DeepGlow, new Vector3(25, 0, 6), 0.7f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(-0.64f, 0.82f, -0.02f), new Vector3(0.13f, 0.3f, 0.13f), DeepCrystalDark, new Vector3(0, 0, 55), 0.5f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(0.18f, 0.3f, -0.32f), new Vector3(0.14f, 0.28f, 0.12f), DeepCrystal, new Vector3(-60, 0, -30), 0.6f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(0.1f, 0.24f, -0.3f), new Vector3(0.09f, 0.18f, 0.08f), DeepGlow, new Vector3(-70, 0, 20), 0.7f);
            k.Custom(body, ShapeMeshes.Shard, new Vector3(0.12f, 0.7f, 0.34f), new Vector3(0.2f, 0.44f, 0.2f), DeepCrystalDark, new Vector3(50, 0, -20), 0.5f);

            // A great helm with a T-shaped visor glowing violet.
            var head = Part(f, body, "Head", new Vector3(0, 0.94f, -0.06f));
            rig.head = head;
            k.Can(head, new Vector3(0, 0.1f, 0), new Vector3(0.38f, 0.17f, 0.36f), Rust);
            k.Custom(head, DomeMesh, new Vector3(0, 0.25f, 0), new Vector3(0.39f, 0.26f, 0.37f), RustDark);
            k.Box(head, new Vector3(0, 0.12f, -0.17f), new Vector3(0.06f, 0.34f, 0.05f), RustLight);
            k.Can(head, new Vector3(0, -0.06f, 0), new Vector3(0.44f, 0.03f, 0.42f), RustDark);
            k.Box(head, new Vector3(0, 0.15f, -0.185f), new Vector3(0.3f, 0.07f, 0.02f), Palette.Hex(0x120A1C));
            k.Box(head, new Vector3(0, 0.05f, -0.185f), new Vector3(0.08f, 0.16f, 0.02f), Palette.Hex(0x120A1C));
            k.Custom(head, ShapeMeshes.Shard, new Vector3(0.15f, 0.34f, 0.05f), new Vector3(0.1f, 0.24f, 0.1f), DeepCrystal, new Vector3(0, 0, -30), 0.6f);
            var visor = Part(f, head, "Eyes", new Vector3(0, 0.12f, -0.19f));
            k.Box(visor, new Vector3(0, 0.03f, 0), new Vector3(0.26f, 0.04f, 0.02f), Palette.Hex(0x9A5CFF), emission: 1.7f);
            k.Box(visor, new Vector3(0, -0.06f, 0), new Vector3(0.04f, 0.13f, 0.02f), Palette.Hex(0x9A5CFF), emission: 1.5f);
            rig.eyes.Add(visor);
            Halo(f, head, new Vector3(0, 0.12f, -0.24f), 0.6f, new Color(0.6f, 0.35f, 1f, 0.5f), 0.3f, 0.9f);

            // A rusted halberd held upright.
            var arm = Arm(f, body, "HalberdArm", new Vector3(-0.56f, 0.68f, 0), Rust, 0.2f, 0.27f);
            k.Ring(arm, new Vector3(0, -0.36f, 0), new Vector3(0.28f, 0.5f, 0.28f), RustDark);
            k.Box(arm, new Vector3(0, -0.6f, 0), new Vector3(0.2f, 0.2f, 0.22f), RustDark);
            var halberd = Pivot(f, arm, "Halberd", new Vector3(0, -0.6f, -0.02f), new Vector3(-14, 0, 0));
            k.Can(halberd, new Vector3(0, 0.45f, 0), new Vector3(0.06f, 1.05f, 0.06f), wood);
            k.Custom(halberd, AxeBladeMesh, new Vector3(-0.04f, 1.22f, 0), new Vector3(0.85f, 0.75f, 0.04f), RustLight, new Vector3(0, 180, 0));
            k.Cone(halberd, new Vector3(0, 1.62f, 0), new Vector3(0.09f, 0.42f, 0.06f), RustLight);
            k.Cone(halberd, new Vector3(0.14f, 1.22f, 0), new Vector3(0.06f, 0.2f, 0.04f), Rust, new Vector3(0, 0, -100));
            k.Ring(halberd, new Vector3(0, 1.38f, 0), new Vector3(0.11f, 0.4f, 0.11f), RustDark);
            k.Custom(halberd, ShapeMeshes.Shard, new Vector3(-0.2f, 1.05f, 0.02f), new Vector3(0.09f, 0.18f, 0.09f), DeepCrystal, new Vector3(0, 0, 30), 0.6f);
            rig.weaponArm = arm;
            rig.weaponRest = new Vector3(14, 0, 0);
            rig.weaponTip = Anchor(f, halberd, "Tip", new Vector3(0, 1.82f, 0));

            var offArm = Arm(f, body, "OffArm", new Vector3(0.56f, 0.68f, 0), Rust, 0.2f, 0.27f, new Vector3(8, 0, 8));
            k.Ring(offArm, new Vector3(0, -0.36f, 0), new Vector3(0.28f, 0.5f, 0.28f), RustDark);
            k.Box(offArm, new Vector3(0, -0.6f, 0), new Vector3(0.2f, 0.2f, 0.22f), RustDark);
            k.Custom(offArm, ShapeMeshes.Shard, new Vector3(0.1f, -0.5f, 0.06f), new Vector3(0.1f, 0.22f, 0.1f), DeepGlow, new Vector3(0, 0, -40), 0.7f);
            rig.offArm = offArm;

            // A tattered violet cloak.
            var cloak = Hang(f, body, "Cloak", new Vector3(0, 0.84f, 0.3f), 6f, 0.7f, 0.5f);
            k.Box(cloak, new Vector3(0, -0.5f, 0.02f), new Vector3(0.84f, 1.0f, 0.03f), DeepViolet, new Vector3(6, 0, 0));
            for (int i = 0; i < 5; i++)
            {
                float x = -0.34f + i * 0.17f;
                k.Custom(cloak, ShapeMeshes.Wedge, new Vector3(x, -1.04f - (i % 2) * 0.05f, 0.07f), new Vector3(0.16f, 0.18f + (i % 2) * 0.08f, 0.03f),
                    DeepViolet, new Vector3(6, 0, 180));
            }

            rig.castOrigin = Anchor(f, head, "Cast", new Vector3(0, 0.12f, -0.26f));
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.3f;
            return Finish(f, 0.65f, new Vector3(0, 1.25f, 0), 1.12f);
        }

        // ---------- Den Leech: a rearing segmented leech with a lamprey mouth ----------

        private CharacterRig DenLeech(Transform parent)
        {
            var f = Begin(parent, "DenLeech");
            var k = f.Kit;
            var rig = f.Rig;
            var hide = Palette.Hex(0x30253C);
            var belly = Palette.Hex(0x5C4A6E);
            var throat = Palette.Hex(0xFF3CA0);
            var lip = Palette.Hex(0x9A3A6A);
            var teeth = Palette.Hex(0xEDE4D4);
            var spot = Palette.Hex(0x7AF0FF);

            // The tail coils on the floor behind.
            var body = Part(f, f.Root, "Body", new Vector3(0, 0, 0.3f));
            rig.body = body;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.55f;
                float r = 0.3f - i * 0.03f;
                var at = new Vector3(Mathf.Sin(a) * 0.32f, r * 0.8f, 0.1f + i * 0.1f + Mathf.Cos(a) * 0.08f);
                k.Ball(body, at, new Vector3(r * 2f, r * 1.6f, r * 2f), i % 2 == 0 ? hide : Palette.Hex(0x3A2E48));
                if (i % 2 == 0) k.Ball(body, at + new Vector3(r * 0.8f, r * 0.4f, 0), Vector3.one * 0.045f, spot, emission: 2f);
            }

            k.Ball(body, new Vector3(0, 0.24f, -0.05f), new Vector3(0.66f, 0.5f, 0.62f), hide);

            // The rearing column: each segment sways a little behind the one below.
            var seg = Part(f, body, "Rise", new Vector3(0, 0.36f, -0.08f));
            k.Ball(seg, new Vector3(0, 0.12f, 0), new Vector3(0.56f, 0.42f, 0.52f), hide);
            k.Ball(seg, new Vector3(0, 0.12f, -0.15f), new Vector3(0.4f, 0.32f, 0.26f), belly);
            for (int s = -1; s <= 1; s += 2) k.Ball(seg, new Vector3(0.25f * s, 0.16f, -0.05f), Vector3.one * 0.05f, spot, emission: 2f);
            f.Life.Swing(seg, new Vector3(4f, 0, 6f), 0.5f);

            var neck = Part(f, seg, "Neck", new Vector3(0, 0.3f, 0));
            rig.weaponArm = neck;
            rig.weaponRest = Vector3.zero;
            rig.weaponRaised = new Vector3(28, 0, 0);
            rig.weaponStruck = new Vector3(-42, 0, 0);
            k.Ball(neck, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.38f, 0.46f), Palette.Hex(0x3A2E48));
            k.Ball(neck, new Vector3(0, 0.12f, -0.14f), new Vector3(0.36f, 0.28f, 0.24f), belly);
            k.Ball(neck, new Vector3(0, 0.36f, -0.02f), new Vector3(0.46f, 0.36f, 0.44f), hide);
            k.Ball(neck, new Vector3(0, 0.36f, -0.14f), new Vector3(0.32f, 0.26f, 0.22f), belly);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(neck, new Vector3(0.23f * s, 0.14f, -0.04f), Vector3.one * 0.045f, spot, emission: 2f);
                k.Ball(neck, new Vector3(0.21f * s, 0.38f, -0.04f), Vector3.one * 0.04f, spot, emission: 2f);
            }

            // The head turns to face forward: a round mouth ringed with teeth.
            var head = Part(f, neck, "Head", new Vector3(0, 0.55f, -0.04f), new Vector3(-62, 0, 0));
            rig.head = head;
            k.Pill(head, new Vector3(0, 0.08f, 0), new Vector3(0.48f, 0.16f, 0.44f), hide);
            k.Ring(head, new Vector3(0, 0.22f, 0), new Vector3(0.62f, 0.9f, 0.62f), lip);
            k.Can(head, new Vector3(0, 0.2f, 0), new Vector3(0.36f, 0.03f, 0.36f), Palette.Hex(0x4A0A2A));
            k.Can(head, new Vector3(0, 0.215f, 0), new Vector3(0.18f, 0.02f, 0.18f), throat, emission: 2.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 2; i++) k.Ball(head, new Vector3(0.16f * s + 0.05f * i * s, 0.12f, 0.2f + i * 0.04f), Vector3.one * 0.045f, spot, emission: 2.2f);
            }

            var outer = Part(f, head, "OuterTeeth", new Vector3(0, 0.24f, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                k.Cone(outer, dir * 0.26f, new Vector3(0.05f, 0.11f, 0.04f), teeth, Quaternion.LookRotation(Vector3.up, -dir).eulerAngles);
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
                    k.Cone(inner, dir * radius, new Vector3(0.035f, 0.08f, 0.03f), teeth, Quaternion.LookRotation(Vector3.up, -dir).eulerAngles);
                }
            }

            f.Life.Spin(inner, new Vector3(0, -40f, 0));
            Halo(f, head, new Vector3(0, 0.3f, 0), 0.8f, new Color(1f, 0.25f, 0.65f, 0.55f), 0.3f, 1.1f);
            rig.weaponTip = Anchor(f, head, "Tip", new Vector3(0, 0.3f, 0));
            rig.castOrigin = rig.weaponTip;
            rig.ringScale = 1.05f;
            rig.bobAmplitude = 0.02f;
            rig.breathRate = 0.45f;
            rig.breathDepth = 0.04f;
            return Finish(f, 0.6f, new Vector3(0, 0.95f, 0));
        }
    }
}
