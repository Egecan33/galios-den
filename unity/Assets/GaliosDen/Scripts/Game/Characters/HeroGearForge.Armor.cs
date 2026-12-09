using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The five armors. Each goes over the class outfit as a shell a little
    /// larger than the class torso, with its own shoulders, sleeves, collar
    /// and skirt, because the class cape or pack hides the back itself: the
    /// fight camera tells them apart by the shoulders, the skirt and the
    /// colour. Leather is brown with hanging tabs, mail is banded grey under
    /// a mantle, plate is bright with great pauldrons, the robe is cloth to
    /// the shins with bell sleeves, and scale is rows of pointed plates.
    /// </summary>
    internal static partial class HeroGearForge
    {
        // Mail is grey whatever the base: a cold steel, a dark iron, a warm tin.
        private static readonly Color[] MailRing = { Palette.Hex(0xB4BCCC), Palette.Hex(0x98A0B4), Palette.Hex(0xB8B2A4) };
        private static readonly Color[] MailUnder = { Palette.Hex(0x6C7488), Palette.Hex(0x565E72), Palette.Hex(0x746E62) };
        private static readonly Color[] MailLight = { Palette.Hex(0xDCE2EC), Palette.Hex(0xBCC4D4), Palette.Hex(0xDAD4C6) };

        private static readonly Color[] ScaleA = { Palette.Hex(0xD6C8A0), Palette.Hex(0x74AE94), Palette.Hex(0xD0903C) };
        private static readonly Color[] ScaleB = { Palette.Hex(0x9E8E66), Palette.Hex(0x447464), Palette.Hex(0x8E5A26) };

        private const float ChestY = 0.45f;
        private const float ChestHalf = 0.315f;

        private static Mesh _frustum;
        private static Mesh _bell;
        private static Mesh _scale;

        /// <summary>A skirt: one unit tall, one across at the hem, narrower at the waist.</summary>
        private static Mesh FrustumMesh => _frustum != null ? _frustum : _frustum = ShapeMeshes.Lathe("GD_GearSkirt", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.36f, 0.5f),
        }, 14, false);

        /// <summary>A robe's skirt: it falls straight from the waist and flares at the hem.</summary>
        private static Mesh BellMesh => _bell != null ? _bell : _bell = ShapeMeshes.Lathe("GD_GearBell", new[]
        {
            new Vector2(0.5f, -0.5f), new Vector2(0.46f, -0.36f), new Vector2(0.36f, 0f), new Vector2(0.28f, 0.5f),
        }, 14, false);

        /// <summary>One scale: square above, a point below.</summary>
        private static Mesh ScaleMesh => _scale != null ? _scale : _scale = ShapeMeshes.Slab("GD_GearScale", new[]
        {
            new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.08f), new Vector2(0f, -0.5f), new Vector2(-0.5f, -0.08f),
        });

        private static void Armor(GearBuild b)
        {
            if (b.Fit.Body == null) return;
            switch (b.Look.Key)
            {
                case "mail": Mail(b); break;
                case "plate": Plate(b); break;
                case "robe": Robe(b); break;
                case "scale": Scale(b); break;
                default: Leather(b); break;
            }

            b.Middle(b.Fit.Body, V(0, 0.42f, 0));
        }

        // ---------- Shared pieces ----------

        /// <summary>How deep the shell is: the knight's breastplate stands further forward than cloth.</summary>
        private static float Deep(HeroFit fit) => fit.TorsoD * (fit.ClassHelmet ? 1.27f : 1.22f);

        /// <summary>The knight's shell sits a little forward, so it stays inside the cape.</summary>
        private static float Fore(HeroFit fit) => fit.ClassHelmet ? 0.015f : 0f;

        /// <summary>The chest and waist, a little larger than any class torso; the class belt stays on top.</summary>
        private static void Shell(GearBuild b, Color chest, Color waist)
        {
            var fit = b.Fit;
            b.Ball(fit.Body, V(0, ChestY, Fore(fit)), V(fit.TorsoW * 1.2f, ChestHalf * 2f, Deep(fit)), chest);
            b.Pill(fit.Body, V(0, 0.21f, 0), V(fit.TorsoW * 0.97f, 0.2f, fit.TorsoD * 0.99f), waist);
            if (fit.Belly > 0f) b.Ball(fit.Body, V(0, 0.27f, 0.06f), V(fit.TorsoW * 1.03f, 0.45f, fit.TorsoD + fit.Belly * 1.8f + 0.03f), chest);
        }

        /// <summary>How wide the chest shell is at a height, as a share of its widest.</summary>
        private static float ChestShare(float y)
        {
            float t = (y - ChestY) / ChestHalf;
            return Mathf.Sqrt(Mathf.Max(0.06f, 1f - t * t));
        }

        /// <summary>A point on the chest shell: degrees round from the front, a height, and how far off the surface.</summary>
        private static Vector3 OnChest(HeroFit fit, float degrees, float y, float off)
        {
            float a = degrees * Mathf.Deg2Rad;
            float k = ChestShare(y);
            return V(Mathf.Sin(a) * (fit.TorsoW * 0.6f * k + off), y, Fore(fit) + Mathf.Cos(a) * (Deep(fit) * 0.5f * k + off));
        }

        /// <summary>A flat hoop lying level: its outer edge <paramref name="rx"/> and <paramref name="rz"/> from the centre.</summary>
        private static void Hoop(GearBuild b, Transform p, Vector3 centre, float rx, float rz, Color c, float emission = 0f, float tube = 0.17f) =>
            b.Ring(p, centre, V(rx / 0.62f, tube, rz / 0.62f), c, default, emission);

        /// <summary>A hoop round the chest shell, standing just proud of it.</summary>
        private static void ChestBand(GearBuild b, float y, Color c, float emission = 0f, float tube = 0.17f)
        {
            var fit = b.Fit;
            float k = ChestShare(y);
            Hoop(b, fit.Body, V(0, y, Fore(fit)), fit.TorsoW * 0.6f * k + 0.01f, Deep(fit) * 0.5f * k + 0.01f, c, emission, tube);
        }

        /// <summary>A stiff collar with a line of the rarity's colour along its top.</summary>
        private static void Collar(GearBuild b, Color c, float height, float width)
        {
            var fit = b.Fit;
            float y = fit.NeckY - 0.13f + height;
            b.Can(fit.Body, V(0, y, 0), V(width, height, width * 0.94f), c);
            Hoop(b, fit.Body, V(0, y + height, 0), width * 0.52f, width * 0.49f, b.Trim, TrimGlow(b), 0.13f);
        }

        /// <summary>A sleeve over the upper arm, on both arms, each with a cuff in the rarity's colour.</summary>
        private static void Sleeves(GearBuild b, Color c, float length)
        {
            var fit = b.Fit;
            float s = fit.Sleeve;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                b.Pill(arm, V(0, -fit.ArmLen * length * 0.5f, 0), V(s, fit.ArmLen * length * 0.5f, s), c);
                b.Can(arm, V(0, -fit.ArmLen * length + 0.02f, 0), V(s * 1.07f, 0.024f, s * 1.07f), b.Trim, default, TrimGlow(b));
            }
        }

        /// <summary>A skirt from the belt down, round the hips.</summary>
        private static void Skirt(GearBuild b, Mesh mesh, float bottom, float width, float depth, Color c)
        {
            var fit = b.Fit;
            float top = fit.BeltY - 0.02f;
            b.Shape(fit.Body, mesh, V(0, (top + bottom) * 0.5f, fit.Belly * 0.3f), V(fit.TorsoW * width, top - bottom, fit.TorsoD * depth + fit.Belly), c);
        }

        /// <summary>Where a point hangs off the belt line: degrees round from the front and how far out.</summary>
        private static Vector3 OnHips(HeroFit fit, float degrees, float y, float off)
        {
            float a = degrees * Mathf.Deg2Rad;
            return V(Mathf.Sin(a) * (fit.BeltRx + off), y, Mathf.Cos(a) * (fit.BeltRz + off) + fit.Belly * 0.35f);
        }

        /// <summary>What breaks on every armor: the off shoulder is gone, and the chest and the other shoulder are cracked.</summary>
        private static void Damage(GearBuild b, float shoulderTop)
        {
            if (!b.Look.Broken) return;
            var fit = b.Fit;
            b.Crack(fit.Body, OnChest(fit, 14f, 0.5f, 0.02f), 0.26f);
            b.Crack(fit.Body, OnChest(fit, 150f, 0.36f, 0.02f), 0.22f, new Vector3(0, 150, 0));
            b.Crack(fit.Body, V(fit.ShoulderX + 0.05f, fit.ShoulderY + shoulderTop, 0.02f), 0.2f, new Vector3(90, 0, 0));
        }

        private static void ArmorGlints(GearBuild b)
        {
            var fit = b.Fit;
            for (int s = -1; s <= 1; s += 2) b.Glint(fit.Body, V((fit.ShoulderX + 0.05f) * s, fit.ShoulderY + 0.2f, 0), 0.1f);
            b.Glint(fit.Body, OnChest(fit, 0f, 0.5f, 0.03f), 0.12f);
            b.Glint(fit.Body, OnChest(fit, 180f, 0.6f, 0.03f), 0.12f);
        }

        // ---------- Leather: a brown jerkin, round shoulder caps, a skirt of hanging tabs ----------

        private static void Leather(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, Hide[t], HideDark[t]);
            // Two seams over the chest and down the back, and a strap across the ribs.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = fit.TorsoW * 0.26f * s;
                float k = Mathf.Sqrt(1f - 0.26f * 0.26f / 0.36f);
                b.Arc(body, V(x, ChestY, Fore(fit)), new Vector2(Deep(fit) * 0.5f * k + 0.006f, ChestHalf * k + 0.006f), -30f, 210f, 10,
                    new Vector2(0.03f, 0.035f), HideDark[t], new Vector3(0, -90, 0));
            }

            ChestBand(b, 0.34f, HideDark[t]);
            Collar(b, HideDark[t], 0.05f, 0.36f);

            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                b.Ball(body, V((sx + 0.03f) * s, sy + 0.07f, 0), V(0.36f, 0.22f, 0.42f), Hide[t]);
                b.Ball(body, V((sx + 0.07f) * s, sy + 0.0f, 0), V(0.38f, 0.12f, 0.44f), HideDark[t]);
                b.Ball(body, V((sx + 0.03f) * s, sy + 0.17f, 0), V(0.085f, 0.06f, 0.085f), b.Trim, default, TrimGlow(b));
            }

            Sleeves(b, HideDark[t], 1.1f);

            const int tabs = 10;
            float width = (fit.BeltRx + fit.BeltRz) * Mathf.PI / tabs * 1.12f;
            for (int i = 0; i < tabs; i++)
            {
                float a = (i + 0.5f) * 360f / tabs;
                var turn = new Vector3(-9, a, 0);
                b.Box(body, OnHips(fit, a, fit.BeltY - 0.17f, 0.05f), V(width, 0.27f, 0.035f), i % 2 == 0 ? Hide[t] : HideLight[t], turn);
                if (i % 2 == 0) b.Box(body, OnHips(fit, a, fit.BeltY - 0.285f, 0.07f), V(width * 0.6f, 0.035f, 0.03f), b.Trim, turn, TrimGlow(b));
            }

            Damage(b, 0.19f);
            ArmorGlints(b);
        }

        // ---------- Mail: grey rings in bands, a mantle over the shoulders, a long skirt with a dagged hem ----------

        private static void Mail(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, MailUnder[t], MailUnder[t]);
            for (int i = 0; i < 5; i++) ChestBand(b, 0.25f + i * 0.085f, MailRing[t], 0.06f, 0.3f);

            // The mantle slopes from the neck out over both shoulders, points hanging from its edge.
            float mx = sx + 0.17f;
            float mz = fit.TorsoD * 0.68f;
            float edge = sy - 0.03f;
            b.Cone(body, V(0, (edge + fit.NeckY) * 0.5f, 0), V(mx * 2f, fit.NeckY - edge, mz * 2f), MailRing[t]);
            Hoop(b, body, V(0, edge + 0.08f, 0), mx * 0.76f, mz * 0.76f, MailUnder[t], 0f, 0.16f);
            Hoop(b, body, V(0, edge + 0.01f, 0), mx + 0.008f, mz + 0.008f, MailUnder[t], 0f, 0.16f);
            const int dags = 12;
            for (int i = 0; i < dags; i++)
            {
                float a = (i + 0.5f) * 360f / dags * Mathf.Deg2Rad;
                if (b.Look.Broken && Mathf.Sin(a) < -0.5f) continue;
                b.Cone(body, V(Mathf.Sin(a) * mx * 0.92f, edge - 0.05f, Mathf.Cos(a) * mz * 0.92f), V(0.13f, 0.13f, 0.06f), i % 2 == 0 ? MailRing[t] : MailLight[t],
                    new Vector3(180, (i + 0.5f) * 360f / dags, 0));
            }

            Collar(b, MailUnder[t], 0.055f, 0.37f);
            Sleeves(b, MailUnder[t], 1.25f);
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                for (int i = 0; i < 2; i++) Hoop(b, arm, V(0, -fit.ArmLen * (0.55f + i * 0.35f), 0), fit.Sleeve * 0.5f + 0.01f, fit.Sleeve * 0.5f + 0.01f, MailRing[t], 0.06f, 0.26f);
            }

            float hem = -0.32f;
            Skirt(b, FrustumMesh, hem, 1.44f, 1.56f, MailUnder[t]);
            for (int i = 0; i < 3; i++)
            {
                float y = fit.BeltY - 0.1f - i * 0.1f;
                float share = Mathf.Lerp(0.72f, 1f, (fit.BeltY - 0.02f - y) / (fit.BeltY - 0.02f - hem));
                bool last = i == 2;
                Hoop(b, body, V(0, y, fit.Belly * 0.3f), fit.TorsoW * 0.72f * share + 0.01f, (fit.TorsoD * 0.78f + fit.Belly * 0.5f) * share + 0.01f,
                    last ? b.Trim : MailRing[t], last ? TrimGlow(b) : 0.06f, last ? 0.22f : 0.3f);
            }

            Damage(b, 0.2f);
            ArmorGlints(b);
        }

        // ---------- Plate: bright steel, a ridge down the breast, great pauldrons with neck guards, hanging tassets ----------

        private static void Plate(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, Metal[t], MetalDark[t]);
            b.Ball(body, V(0, ChestY + 0.01f, Fore(fit) + 0.02f), V(0.13f, ChestHalf * 1.7f, Deep(fit) * 1.06f), MetalLight[t], default, 0.1f);
            ChestBand(b, 0.3f, MetalDark[t], 0f, 0.22f);
            ChestBand(b, 0.25f, b.Trim, TrimGlow(b), 0.13f);

            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                b.Ball(body, V((sx + 0.06f) * s, sy + 0.09f, 0), V(0.52f, 0.38f, 0.58f), Metal[t], default, 0.06f);
                b.Ball(body, V((sx + 0.15f) * s, sy - 0.03f, 0), V(0.46f, 0.24f, 0.54f), MetalDark[t]);
                b.Ball(body, V((sx + 0.2f) * s, sy - 0.11f, 0), V(0.38f, 0.16f, 0.48f), Metal[t]);
                // A rim in the rarity's colour between the lames, and an upright guard beside the neck.
                b.Arc(body, V((sx + 0.11f) * s, sy + 0.03f, 0), new Vector2(0.25f, 0.285f), 0f, 360f, 12, new Vector2(0.03f, 0.035f), b.Trim,
                    (Quaternion.Euler(0, 0, -16f * s) * Quaternion.Euler(90, 0, 0)).eulerAngles, TrimGlow(b));
                b.Box(body, V((sx - 0.13f) * s, sy + 0.25f, 0), V(0.045f, 0.2f, 0.36f), Metal[t], new Vector3(0, 0, -20f * s));
                b.Box(body, V((sx - 0.095f) * s, sy + 0.35f, 0), V(0.055f, 0.035f, 0.38f), b.Trim, new Vector3(0, 0, -20f * s), TrimGlow(b));
            }

            Collar(b, Metal[t], 0.075f, 0.42f);

            float sl = fit.Sleeve;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                b.Can(arm, V(0, -fit.ArmLen * 0.62f, 0), V(sl, fit.ArmLen * 0.45f, sl), Metal[t]);
                b.Ball(arm, V(0, -fit.ArmLen * 1.08f, -0.01f), V(sl * 1.22f, sl * 1.05f, sl * 1.3f), MetalDark[t]);
                b.Can(arm, V(0, -fit.ArmLen * 0.28f, 0), V(sl * 1.08f, 0.022f, sl * 1.08f), b.Trim, default, TrimGlow(b));
            }

            // A short fauld under the belt and six tassets hanging from it.
            Skirt(b, FrustumMesh, fit.BeltY - 0.2f, 1.3f, 1.42f, Metal[t]);
            float width = (fit.BeltRx + fit.BeltRz) * 0.52f;
            for (int i = 0; i < 6; i++)
            {
                float a = 30f + i * 60f;
                var turn = new Vector3(-13, a, 0);
                b.Box(body, OnHips(fit, a, fit.BeltY - 0.3f, 0.1f), V(width, 0.3f, 0.05f), i % 2 == 0 ? MetalDark[t] : Metal[t], turn);
                b.Box(body, OnHips(fit, a, fit.BeltY - 0.44f, 0.13f), V(width * 1.02f, 0.04f, 0.055f), b.Trim, turn, TrimGlow(b));
            }

            Damage(b, 0.29f);
            ArmorGlints(b);
        }

        // ---------- Robe: cloth to the shins, bell sleeves, a drooping mantle and a hood down the back ----------

        private static void Robe(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            float d = fit.TorsoD;
            Shell(b, Cloth[t], Cloth[t]);
            // A lighter panel down the front, edged in the rarity's colour.
            b.Ball(body, V(0, ChestY - 0.02f, Fore(fit) + 0.02f), V(fit.TorsoW * 0.42f, ChestHalf * 1.75f, Deep(fit) * 1.03f), ClothLight[t]);

            float hem = Mathf.Min(-0.3f, 0.17f - fit.Hip);
            Skirt(b, BellMesh, hem, 1.78f, 2.05f, Cloth[t]);
            Hoop(b, body, V(0, hem + 0.03f, fit.Belly * 0.3f), fit.TorsoW * 0.89f + 0.014f, (d * 2.05f + fit.Belly) * 0.5f + 0.014f, b.Trim, TrimGlow(b), 0.3f);
            b.Box(body, V(0, (fit.BeltY + hem) * 0.5f, (d * 2.05f + fit.Belly) * 0.36f + fit.Belly * 0.3f), V(fit.TorsoW * 0.3f, (fit.BeltY - hem) * 0.94f, 0.04f),
                ClothLight[t], new Vector3(-14, 0, 0));

            // The mantle droops off both shoulders; the hood lies in a heap behind the neck with its point hanging.
            float mx = sx + 0.17f;
            float mz = d * 0.68f;
            b.Ball(body, V(0, sy + 0.02f, 0), V(mx * 2f, 0.24f, mz * 2f), ClothDark[t]);
            Hoop(b, body, V(0, sy + 0.0f, 0), mx + 0.01f, mz + 0.01f, b.Trim, TrimGlow(b), 0.16f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                b.Ball(body, V((sx + 0.1f) * s, sy - 0.04f, 0), V(0.34f, 0.3f, 0.42f), ClothDark[t]);
            }

            float back = -d * 0.5f - 0.07f;
            b.Ball(body, V(0, fit.NeckY - 0.17f, back), V(0.4f, 0.3f, 0.26f), Cloth[t]);
            b.Ball(body, V(0, fit.NeckY - 0.07f, back + 0.02f), V(0.28f, 0.12f, 0.17f), ClothDark[t]);
            b.Cone(body, V(0, fit.NeckY - 0.38f, back - 0.05f), V(0.22f, 0.26f, 0.13f), Cloth[t], new Vector3(168, 0, 0));
            b.Ball(body, V(0, fit.NeckY - 0.52f, back - 0.075f), V(0.07f), b.Trim, default, TrimGlow(b));

            float sl = fit.Sleeve;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                float open = -fit.ArmLen * 1.5f;
                b.Cone(arm, V(0, open * 0.45f, 0), V(sl * 1.95f, -open * 1.15f, sl * 1.95f), Cloth[t]);
                b.Can(arm, V(0, open - 0.005f, 0), V(sl * 1.5f, 0.012f, sl * 1.5f), ClothDark[t]);
                Hoop(b, arm, V(0, open + 0.02f, 0), sl * 0.92f, sl * 0.92f, b.Trim, TrimGlow(b), 0.18f);
            }

            Damage(b, 0.2f);
            ArmorGlints(b);
        }

        // ---------- Scale: rows of pointed plates in two tones, three great scales on each shoulder ----------

        private static void Scale(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, ScaleB[t], HideDark[t]);

            const int around = 12;
            for (int row = 0; row < 5; row++)
            {
                float y = 0.62f - row * 0.088f;
                float k = ChestShare(y);
                float width = (fit.TorsoW * 0.6f + Deep(fit) * 0.5f) * k * Mathf.PI / around * 1.3f;
                for (int i = 0; i < around; i++)
                {
                    float a = (i + (row % 2) * 0.5f) * 360f / around;
                    b.Shape(body, ScaleMesh, OnChest(fit, a, y, 0.014f), V(width, 0.14f, 0.03f), (i + row) % 2 == 0 ? ScaleA[t] : ScaleB[t],
                        new Vector3(-12, a, 0), 0.05f);
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                for (int j = 2; j >= 0; j--)
                {
                    // Each lies on the one below, pointing out and down past the arm.
                    var flat = new Vector3(0.34f * s, 1f, 0).normalized;
                    var point = new Vector3(s, -0.34f, 0).normalized;
                    var at = V((sx - 0.07f + j * 0.12f) * s, sy + 0.2f - j * 0.075f, 0);
                    bool top = j == 0;
                    b.Shape(body, ScaleMesh, at, V(0.5f - j * 0.03f, 0.34f, 0.05f), top ? b.Trim : j == 1 ? ScaleA[t] : ScaleB[t], GearBuild.Face(flat, -point),
                        top ? TrimGlow(b) : 0.05f);
                }

                b.Ball(body, V((sx + 0.03f) * s, sy + 0.03f, 0), V(0.36f, 0.24f, 0.42f), ScaleB[t]);
            }

            Collar(b, ScaleB[t], 0.055f, 0.38f);
            Sleeves(b, ScaleB[t], 1.15f);
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f;
                    float r = fit.Sleeve * 0.5f + 0.012f;
                    b.Shape(arm, ScaleMesh, V(Mathf.Sin(angle * Mathf.Deg2Rad) * r, -fit.ArmLen * 0.7f, Mathf.Cos(angle * Mathf.Deg2Rad) * r),
                        V(fit.Sleeve * 0.62f, 0.16f, 0.028f), i % 2 == 0 ? ScaleA[t] : ScaleB[t], new Vector3(-8, angle, 0), 0.05f);
                }
            }

            // Two rows of larger scales for a skirt; the lower row carries the rarity's colour on every other one.
            const int hips = 10;
            float wide = (fit.BeltRx + fit.BeltRz) * Mathf.PI / hips * 1.3f;
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < hips; i++)
                {
                    float a = (i + row * 0.5f) * 360f / hips;
                    bool trim = row == 1 && i % 2 == 0;
                    b.Shape(body, ScaleMesh, OnHips(fit, a, fit.BeltY - 0.13f - row * 0.13f, 0.05f + row * 0.035f), V(wide, 0.24f, 0.035f),
                        trim ? b.Trim : (i + row) % 2 == 0 ? ScaleA[t] : ScaleB[t], new Vector3(-12, a, 0), trim ? TrimGlow(b) : 0.05f);
                }
            }

            Damage(b, 0.26f);
            ArmorGlints(b);
        }
    }
}
