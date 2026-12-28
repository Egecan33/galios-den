using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The five armors. Each goes over the class outfit as a shell a little
    /// larger than the class torso, with its own shoulders, sleeves, collar
    /// and skirt, because the class cape or pack hides the back itself: the
    /// fight camera tells them apart by the shoulders, the skirt and the
    /// colour. Leather is smooth brown caps, straps and hanging tabs with
    /// pale stitches; mail is open rings over a dark lining; plate is cut
    /// facets with lames, ridges and rivets; the robe falls in deep folds
    /// under a sash; scale is rows of ridged points. A dark undersuit shows
    /// between chest and skirt on all but the robe, so the body never melts
    /// into one lump. Rarity climbs: the hem is always trimmed, and of the
    /// five studs along each shoulder one more is lit for every step.
    /// </summary>
    internal static partial class HeroGearForge
    {
        // Mail is grey whatever the base: a cold steel, a dark iron, a warm tin.
        private static readonly Color[] MailRing = { Palette.Hex(0xA9AFC4), Palette.Hex(0x8890A8), Palette.Hex(0xBCB096) };
        private static readonly Color[] MailUnder = { Palette.Hex(0x3C4156), Palette.Hex(0x2F3346), Palette.Hex(0x463F38) };
        private static readonly Color[] MailLight = { Palette.Hex(0xCDD2E2), Palette.Hex(0xADB4CA), Palette.Hex(0xDACFB4) };

        private static readonly Color[] ScaleA = { Palette.Hex(0xD6C8A0), Palette.Hex(0x74AE94), Palette.Hex(0xD0903C) };
        private static readonly Color[] ScaleB = { Palette.Hex(0x9E8E66), Palette.Hex(0x447464), Palette.Hex(0x8E5A26) };
        private static readonly Color[] ScaleUnder = { Palette.Hex(0x4E4434), Palette.Hex(0x223C3A), Palette.Hex(0x452A1C) };

        // Plate: the face of a lame, its shaded neighbour, the polished ridge and the dark of a seam.
        private static readonly Color[] PlateFace = { Palette.Hex(0xBDB4CC), Palette.Hex(0x8F96B0), Palette.Hex(0xCDB680) };
        private static readonly Color[] PlateShade = { Palette.Hex(0x857D99), Palette.Hex(0x626A86), Palette.Hex(0x957E50) };
        private static readonly Color[] PlateLight = { Palette.Hex(0xDFD9E8), Palette.Hex(0xBAC1D6), Palette.Hex(0xEAD9A8) };
        private static readonly Color[] PlateSeam = { Palette.Hex(0x3B3548), Palette.Hex(0x2B2E40), Palette.Hex(0x463826) };

        private static readonly Color[] RobeCloth = { Palette.Hex(0x5148A6), Palette.Hex(0x77739A), Palette.Hex(0x8A3A5E) };
        private static readonly Color[] RobeDark = { Palette.Hex(0x352D74), Palette.Hex(0x504C6C), Palette.Hex(0x5A2440) };
        private static readonly Color[] RobeSash = { Palette.Hex(0xC9A25A), Palette.Hex(0x8E3F5A), Palette.Hex(0xD0B98C) };

        private static readonly Color Stitch = Palette.Hex(0xE6D2A4);

        /// <summary>Plate catches the light like the steel of the other gear.</summary>
        private static readonly bool Polished = Polish();

        private static bool Polish()
        {
            HeroKit.Shine(1f, PlateFace);
            HeroKit.Shine(0.8f, PlateShade);
            HeroKit.Shine(1f, PlateLight);
            return true;
        }

        /// <summary>The quilted coat under every armor of leather or metal.</summary>
        private static readonly Color Undersuit = Palette.Hex(0x2A2130);

        private const float ChestY = 0.45f;
        private const float ChestHalf = 0.315f;

        private static void Armor(GearBuild b)
        {
            if (b.Fit.Body == null || !Polished) return;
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

        /// <summary>The furthest back a skirt may reach: the knight's cape hangs just behind it.</summary>
        private static float BackLimit(HeroFit fit) => fit.TorsoD * 0.5f + (fit.ClassHelmet ? 0.045f : 0.13f);

        private static bool OffShoulderGone(GearBuild b, int side) => b.Look.Broken && side < 0;

        /// <summary>The waist under the chest: narrower and dark, so chest and skirt stay two shapes.</summary>
        private static void Waist(GearBuild b, Color c)
        {
            var fit = b.Fit;
            b.Pill(fit.Body, V(0, 0.215f, 0), V(fit.TorsoW * 0.97f, 0.2f, fit.TorsoD * 0.99f), c);
        }

        /// <summary>The chest and waist, a little larger than any class torso; the class belt stays on top.</summary>
        private static void Shell(GearBuild b, Color chest, Color waist)
        {
            var fit = b.Fit;
            b.Ball(fit.Body, V(0, ChestY, Fore(fit)), V(fit.TorsoW * 1.2f, ChestHalf * 2f, Deep(fit)), chest);
            Waist(b, waist);
            Paunch(b, chest);
        }

        /// <summary>What a belly or a brute's back needs over the plain shell.</summary>
        private static void Paunch(GearBuild b, Color c)
        {
            var fit = b.Fit;
            if (fit.Belly > 0f) b.Ball(fit.Body, V(0, 0.27f, 0.06f), V(fit.TorsoW * 1.03f, 0.45f, fit.TorsoD + fit.Belly * 1.8f + 0.03f), c);
            if (fit.Class != HeroClassId.Brute) return;
            // The brute's shoulder blades stand out behind any shell his size.
            for (int s = -1; s <= 1; s += 2) b.Ball(fit.Body, V(0.27f * s, 0.5f, -fit.TorsoD * 0.3f), V(0.38f, 0.4f, 0.275f), c, new Vector3(0, 0, 14f * s));
        }

        /// <summary>A strip down the breastbone, over the laces and buttons of the class shirt and under its straps.</summary>
        private static void Placket(GearBuild b, Color c, float width, float top = 0.65f)
        {
            var fit = b.Fit;
            float front = fit.TorsoD * 0.5f + fit.Belly * 0.5f;
            b.Box(fit.Body, V(0, (0.23f + top) * 0.5f, front + 0.013f), V(width, top - 0.23f, 0.05f), c);
        }

        /// <summary>
        /// Where a mantle lies: from the neck over both shoulders, high and wide
        /// enough for the brute's arms, its back inside the cape or the hide plate.
        /// </summary>
        private static void MantleFit(HeroFit fit, float drop, out Vector3 centre, out Vector3 size)
        {
            float bulk = Mathf.Max(0f, fit.ArmT - 0.19f);
            float edge = fit.ShoulderY - drop;
            float top = fit.NeckY - 0.045f + bulk * 1.3f;
            float front = fit.TorsoD * 0.7f;
            float back = fit.TorsoD * 0.5f + (fit.ClassHelmet || fit.Class == HeroClassId.Brute ? 0.035f : fit.Class == HeroClassId.Duelist ? 0.05f : 0.09f);
            centre = V(0, (edge + top) * 0.5f, (front - back) * 0.5f);
            size = V((fit.ShoulderX + 0.2f + bulk * 0.8f) * 2f, top - edge, front + back);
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
        private static void Hoop(GearBuild b, Transform p, Vector3 centre, float rx, float rz, float height, Color c, float emission = 0f, Vector3 euler = default) =>
            b.Shape(p, ArmorShapes.Band, centre, V(rx * 2f, height, rz * 2f), c, euler, emission);

        /// <summary>Thick arms rise through a mantle: they get its colour round the shoulder.</summary>
        private static void ShoulderPads(GearBuild b, Color c)
        {
            var fit = b.Fit;
            if (fit.ArmT < 0.2f) return;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm != null) b.Ball(arm, V(0, -0.02f, 0), V(fit.ArmT * 1.62f), c);
            }
        }

        /// <summary>A stiff collar with a line of the rarity's colour along its top.</summary>
        private static void Collar(GearBuild b, Color c, float height, float width)
        {
            var fit = b.Fit;
            float y = fit.NeckY - 0.13f + height;
            b.Can(fit.Body, V(0, y, 0), V(width, height, width * 0.94f), c);
            Hoop(b, fit.Body, V(0, y + height, 0), width * 0.52f, width * 0.49f, 0.032f, b.Trim, TrimGlow(b));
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
                Hoop(b, arm, V(0, -fit.ArmLen * length + 0.02f, 0), s * 0.54f, s * 0.54f, 0.045f, b.Trim, TrimGlow(b));
            }
        }

        /// <summary>A skirt from the belt down, round the hips; on the knight its back stays inside the cape.</summary>
        private static void Skirt(GearBuild b, Mesh mesh, float bottom, float width, float depth, Color c)
        {
            float top = b.Fit.BeltY - 0.02f;
            SkirtPiece(b, mesh, bottom, top, width, depth, 1f, c, 0f);
        }

        /// <summary>A piece of a skirt between two heights, all of them round one middle line.</summary>
        private static void SkirtPiece(GearBuild b, Mesh mesh, float bottom, float top, float width, float depth, float grow, Color c, float emission)
        {
            var fit = b.Fit;
            float half = fit.TorsoD * depth * 0.5f;
            float shift = fit.ClassHelmet ? Mathf.Max(0f, half - BackLimit(fit)) : 0f;
            b.Shape(fit.Body, mesh, V(0, (top + bottom) * 0.5f, fit.Belly * 0.3f + shift),
                V(fit.TorsoW * width * grow, top - bottom, (half * 2f + fit.Belly) * grow), c, default, emission);
        }

        /// <summary>Where a point hangs off the belt line: degrees round from the front and how far out.</summary>
        private static Vector3 OnHips(HeroFit fit, float degrees, float y, float off)
        {
            float a = degrees * Mathf.Deg2Rad;
            float z = Mathf.Cos(a) * (fit.BeltRz + off) + fit.Belly * 0.35f;
            if (fit.ClassHelmet) z = Mathf.Max(z, 0.02f - BackLimit(fit));
            return V(Mathf.Sin(a) * (fit.BeltRx + off), y, z);
        }

        /// <summary>
        /// A point on a shoulder's ellipsoid: degrees round from straight out
        /// toward the back, and up from level. Gives the turn that lays a
        /// shape on it, its +Z out and its +Y up the slope.
        /// </summary>
        private static Vector3 OnShoulder(Vector3 centre, Vector3 radii, int side, float round, float up, float off, out Vector3 euler)
        {
            float a = round * Mathf.Deg2Rad;
            float e = up * Mathf.Deg2Rad;
            var unit = V(Mathf.Cos(a) * Mathf.Cos(e) * side, Mathf.Sin(e), -Mathf.Sin(a) * Mathf.Cos(e));
            var normal = V(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
            var along = Vector3.ProjectOnPlane(Vector3.up, normal);
            euler = GearBuild.Face(normal, along.sqrMagnitude > 0.0001f ? along : V(-side, 0, 0));
            return centre + V(unit.x * radii.x, unit.y * radii.y, unit.z * radii.z) + normal * off;
        }

        /// <summary>
        /// The rank of an armor, told without colour: five studs along the back
        /// of each shoulder and one more of them raised and lit for each rarity,
        /// and a stone on top that a Common wears as a plain rivet.
        /// </summary>
        private static void Rank(GearBuild b, Vector3 centre, Vector3 radii, int side, float up, Color plain)
        {
            var body = b.Fit.Body;
            int rarity = (int)b.Look.Rarity;
            for (int i = 0; i < 5; i++)
            {
                bool lit = i <= rarity;
                var at = OnShoulder(centre, radii, side, 18f + i * 24f, up, 0.004f, out var turn);
                b.Ball(body, at, lit ? V(0.062f, 0.062f, 0.05f) : V(0.036f, 0.036f, 0.02f), lit ? b.Trim : plain, turn, lit ? TrimGlow(b) : 0f);
            }

            RankStone(b, centre + V(0, radii.y, 0), plain);
        }

        /// <summary>The stone on a shoulder: a flat rivet on a Common, larger and taller for every rarity above.</summary>
        private static void RankStone(GearBuild b, Vector3 at, Color plain)
        {
            int rarity = (int)b.Look.Rarity;
            float size = 0.05f + 0.013f * rarity;
            Hoop(b, b.Fit.Body, at, size * 0.68f, size * 0.68f, 0.024f, plain);
            b.Shape(b.Fit.Body, ShapeMeshes.Gem, at + V(0, 0.004f + size * 0.1f * rarity, 0), V(size, size * (0.8f + 0.12f * rarity), size),
                rarity > 0 ? b.Trim : plain, default, rarity > 0 ? TrimGlow(b) : 0f);
        }

        /// <summary>The same rank on a mantle, the studs sewn above its edge.</summary>
        private static void MantleRank(GearBuild b, Vector3 centre, Vector3 size, int side, Color plain)
        {
            int rarity = (int)b.Look.Rarity;
            for (int i = 0; i < 5; i++)
            {
                bool lit = i <= rarity;
                float a = (12f + i * 13f) * Mathf.Deg2Rad;
                var dir = V(Mathf.Cos(a) * side, 0, -Mathf.Sin(a));
                var at = centre + V(dir.x * size.x * 0.489f, size.y * -0.22f, dir.z * size.z * 0.489f);
                b.Ball(b.Fit.Body, at, lit ? V(0.062f, 0.062f, 0.05f) : V(0.036f, 0.036f, 0.02f), lit ? b.Trim : plain,
                    GearBuild.Face(V(dir.x / size.x, 0, dir.z / size.z), Vector3.up), lit ? TrimGlow(b) : 0f);
            }

            RankStone(b, centre + V(size.x * 0.37f * side, size.y * 0.23f, 0), plain);
        }

        /// <summary>A dent beaten into a broken piece: a dark hollow with one bright lip below it.</summary>
        private static void Dent(GearBuild b, Vector3 at, float size, Vector3 euler)
        {
            var turn = Quaternion.Euler(euler);
            b.Ball(b.Fit.Body, at, V(size, size * 0.78f, 0.03f), Undersuit, euler);
            b.Ball(b.Fit.Body, at + turn * V(size * 0.08f, -size * 0.36f, 0.002f), V(size * 0.8f, size * 0.2f, 0.035f), MailLight[0], euler);
        }

        /// <summary>
        /// What breaks on every armor: the off shoulder is torn away to a stub,
        /// and the other shoulder, the chest and the hips are dented and
        /// cracked on the side the fight camera sees.
        /// </summary>
        private static void Damage(GearBuild b, Vector3 shoulder, Vector3 radii)
        {
            if (!b.Look.Broken) return;
            var fit = b.Fit;
            var body = fit.Body;
            b.Crack(body, OnChest(fit, 14f, 0.5f, 0.02f), 0.26f);
            // The knight's cape lies on his back, and a crack there would come through it.
            if (!fit.ClassHelmet)
            {
                b.Crack(body, OnChest(fit, 150f, 0.36f, 0.03f), 0.24f, new Vector3(0, 150, 0));
                b.Crack(body, OnChest(fit, 205f, 0.52f, 0.03f), 0.22f, new Vector3(0, 205, 40));
            }


            var at = OnShoulder(shoulder, radii, 1, 62f, 34f, 0.012f, out var turn);
            b.Crack(body, at, 0.3f, turn);
            at = OnShoulder(shoulder, radii, 1, 22f, 12f, 0f, out turn);
            Dent(b, at, 0.13f, turn);
            at = OnHips(fit, 122f, fit.BeltY - 0.16f, 0.1f);
            b.Crack(body, at, 0.2f, new Vector3(0, 122, 30));

            // Torn straps where the off shoulder was.
            for (int i = 0; i < 3; i++)
            {
                b.Shape(body, ArmorShapes.Point, V(-fit.ShoulderX * (0.72f + i * 0.1f), fit.ShoulderY + 0.12f - i * 0.03f, 0.08f - i * 0.09f), V(0.1f, 0.13f, 0.04f),
                    HideDark[b.Look.Tone], new Vector3(-50f + i * 14f, -90f - i * 22f, 0));
            }
        }

        private static void ArmorGlints(GearBuild b)
        {
            var fit = b.Fit;
            for (int s = -1; s <= 1; s += 2) b.Glint(fit.Body, V((fit.ShoulderX + 0.05f) * s, fit.ShoulderY + 0.2f, 0), 0.1f);
            b.Glint(fit.Body, OnChest(fit, 0f, 0.5f, 0.03f), 0.12f);
            b.Glint(fit.Body, OnChest(fit, 180f, 0.6f, 0.03f), 0.12f);
        }

        // ---------- Leather: a brown jerkin of stitched panels, capped shoulders, straps, a skirt of hanging tabs ----------

        private static void Leather(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, Hide[t], Undersuit);
            Placket(b, HideDark[t], 0.2f);
            for (int i = 0; i < 4; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                    b.Box(body, V(0, 0.3f + i * 0.085f, fit.TorsoD * 0.5f + fit.Belly * 0.5f + 0.041f), V(0.12f, 0.014f, 0.012f), Stitch, new Vector3(0, 0, 28f * s));
            }

            // Two straps over the shoulders and down the back, a buckle on each where it crosses the blade.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = fit.TorsoW * 0.27f * s;
                float k = Mathf.Sqrt(1f - 0.27f * 0.27f / 0.36f);
                b.Arc(body, V(x, ChestY, Fore(fit)), new Vector2(Deep(fit) * 0.5f * k + 0.008f, ChestHalf * k + 0.008f), -30f, 210f, 10,
                    new Vector2(0.03f, 0.062f), HideDark[t], new Vector3(0, -90, 0));
                float back = Fore(fit) - Deep(fit) * 0.5f * k * ChestShare(0.55f) - 0.026f;
                b.Box(body, V(x, 0.55f, back), V(0.09f, 0.062f, 0.024f), Fitting[t], new Vector3(18, 0, 0), 0.1f);
                b.Box(body, V(x, 0.55f, back - 0.006f), V(0.05f, 0.028f, 0.024f), HideDark[t], new Vector3(18, 0, 0));
            }

            // The lower edge is a dark band with a row of pale stitches over it.
            const int stitches = 14;
            float band = ChestShare(0.32f);
            Hoop(b, body, V(0, 0.32f, Fore(fit)), fit.TorsoW * 0.6f * band + 0.012f, Deep(fit) * 0.5f * band + 0.012f, 0.07f, HideDark[t]);
            for (int i = 0; i < stitches; i++)
            {
                float a = (i + 0.5f) * 360f / stitches;
                b.Box(body, OnChest(fit, a, 0.385f, 0.004f), V(0.055f, 0.016f, 0.016f), Stitch, new Vector3(-10, a, 0));
            }

            Collar(b, HideDark[t], 0.05f, 0.36f);

            var radii = V(0.19f, 0.15f, 0.215f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (OffShoulderGone(b, s)) continue;
                var centre = V((sx + 0.035f) * s, sy + 0.03f, 0);
                var roll = new Vector3(0, 0, -14f * s);
                // Two flaps under the cap, each showing its dark cut edge.
                b.Shape(body, ArmorShapes.Skirt, V((sx + 0.085f) * s, sy - 0.05f, 0), V(0.37f, 0.17f, 0.42f), HideDark[t], roll);
                b.Shape(body, ArmorShapes.Skirt, V((sx + 0.075f) * s, sy + 0.005f, 0), V(0.4f, 0.13f, 0.45f), HideLight[t], roll);
                b.Shape(body, ArmorShapes.Cap, centre + V(0, 0.065f, 0), V(0.4f, 0.22f, 0.45f), Hide[t], roll);
                for (int i = 0; i < 7; i++)
                {
                    var at = OnShoulder(centre, V(0.196f, 0.15f, 0.222f), s, -30f + i * 25f, 10f, 0f, out var turn);
                    b.Box(body, at, V(0.045f, 0.015f, 0.014f), Stitch, turn);
                }

                Rank(b, centre, radii, s, 40f, HideDark[t]);
            }

            Sleeves(b, HideDark[t], 1.1f);

            Skirt(b, ArmorShapes.Skirt, fit.BeltY - 0.25f, 1.24f, 1.24f, Undersuit);
            const int tabs = 10;
            float width = (fit.BeltRx + fit.BeltRz) * Mathf.PI / tabs * 1.0f;
            for (int i = 0; i < tabs; i++)
            {
                float a = (i + 0.5f) * 360f / tabs;
                if (b.Look.Broken && (i == 3 || i == 6)) continue;
                var turn = new Vector3(-9, a, 0);
                bool longer = i % 2 == 0;
                b.Shape(body, ArmorShapes.Tab, OnHips(fit, a, fit.BeltY - (longer ? 0.175f : 0.155f), longer ? 0.065f : 0.05f), V(width, longer ? 0.29f : 0.25f, 0.035f),
                    longer ? Hide[t] : HideLight[t], turn);
                b.Box(body, OnHips(fit, a, fit.BeltY - 0.075f, 0.076f), V(width * 0.62f, 0.016f, 0.02f), Stitch, turn);
                if (longer) b.Box(body, OnHips(fit, a, fit.BeltY - 0.27f, 0.092f), V(width * 0.72f, 0.04f, 0.03f), b.Trim, turn, TrimGlow(b));
            }

            Damage(b, V(sx + 0.035f, sy + 0.05f, 0), radii);
            ArmorGlints(b);
        }

        // ---------- Mail: open rings over a dark lining, a mantle over the shoulders, a long skirt with a dagged hem ----------

        private static void Mail(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, MailUnder[t], Undersuit);
            Placket(b, MailUnder[t], 0.22f, 0.5f);
            b.Shape(body, ArmorShapes.ShellRings, V(0, 0.4f, Fore(fit)), V(fit.TorsoW * 1.2f, 0.3f, Deep(fit)), MailRing[t], default, 0.05f);

            // The mantle falls from the neck over both shoulders, dags of mail along its edge.
            MantleFit(fit, 0.1f, out var middle, out var size);
            ShoulderPads(b, MailRing[t]);
            b.Shape(body, ArmorShapes.Drape, middle, size, MailUnder[t]);
            b.Shape(body, ArmorShapes.DrapeRings, middle, size, MailLight[t], default, 0.05f);
            const int dags = 14;
            for (int i = 0; i < dags; i++)
            {
                float turn = (i + 0.5f) * 360f / dags;
                float a = turn * Mathf.Deg2Rad;
                if (b.Look.Broken && Mathf.Sin(a) < -0.45f) continue;
                if (fit.ClassHelmet && Mathf.Abs(turn - 180f) < 50f) continue;
                b.Shape(body, ArmorShapes.Point, middle + V(Mathf.Sin(a) * size.x * 0.49f, -size.y * 0.5f - 0.045f, Mathf.Cos(a) * size.z * 0.49f), V(0.14f, 0.13f, 0.035f),
                    i % 2 == 0 ? MailRing[t] : MailLight[t], new Vector3(-6, turn, 0));
            }

            for (int s = -1; s <= 1; s += 2)
            {
                if (!OffShoulderGone(b, s)) MantleRank(b, middle, size, s, MailUnder[t]);
            }

            Collar(b, MailRing[t], 0.055f, 0.37f);
            Sleeves(b, MailUnder[t], 1.25f);
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                float w = fit.Sleeve + 0.012f;
                b.Shape(arm, ArmorShapes.SleeveRings, V(0, -fit.ArmLen * 0.68f, 0), V(w, fit.ArmLen * 0.92f, w), MailRing[t], default, 0.05f);
            }

            float hem = -0.3f;
            float waist = fit.BeltY - 0.02f;
            Skirt(b, ArmorShapes.Skirt, hem, 1.4f, 1.46f, MailUnder[t]);
            SkirtPiece(b, ArmorShapes.SkirtRings, hem, waist, 1.4f, 1.46f, 1f, MailRing[t], 0.05f);
            SkirtPiece(b, ArmorShapes.Band, hem - 0.012f, hem + 0.036f, 1.4f, 1.46f, 1.03f, b.Trim, TrimGlow(b));

            Damage(b, V(sx + 0.03f, sy + 0.01f, middle.z), V(size.x * 0.5f - sx - 0.02f, 0.15f, size.z * 0.46f));
            ArmorGlints(b);
        }

        // ---------- Plate: cut steel, a keel down breast and back, lamed pauldrons, a stepped fauld and ridged tassets ----------

        private static void Plate(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            float deep = Deep(fit) * 1.03f;
            b.Shape(body, ArmorShapes.Cuirass, V(0, 0.485f, Fore(fit)), V(fit.TorsoW * 1.24f, 0.56f, deep), PlateFace[t], default, 0.04f);
            Waist(b, Undersuit);
            Paunch(b, PlateFace[t]);
            // The keel: one raised spine in front and one behind.
            b.Shape(body, ArmorShapes.Point, V(0, 0.44f, Fore(fit) + deep * 0.5f + fit.Belly * 0.35f), V(0.2f, 0.44f, 0.07f), PlateLight[t], default, 0.05f);
            b.Shape(body, ArmorShapes.Point, V(0, 0.46f, Fore(fit) - deep * 0.47f), V(0.15f, 0.46f, 0.07f), PlateLight[t], new Vector3(0, 180, 0), 0.05f);
            Hoop(b, body, V(0, 0.262f, Fore(fit)), fit.TorsoW * 0.515f, deep * 0.43f, 0.055f, b.Trim, TrimGlow(b));
            Hoop(b, body, V(0, 0.305f, Fore(fit)), fit.TorsoW * 0.535f, deep * 0.447f, 0.03f, PlateSeam[t]);
            const int rivets = 10;
            for (int i = 0; i < rivets; i++)
            {
                float a = (i + 0.5f) * 360f / rivets * Mathf.Deg2Rad;
                b.Ball(body, V(Mathf.Sin(a) * fit.TorsoW * 0.565f, 0.345f, Fore(fit) + Mathf.Cos(a) * deep * 0.47f), V(0.036f), Fitting[t], default, 0.12f);
            }

            var radii = V(0.225f, 0.17f, 0.245f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (OffShoulderGone(b, s)) continue;
                var roll = new Vector3(0, 0, -15f * s);
                var turned = Quaternion.Euler(roll);
                var centre = V((sx + 0.055f) * s, sy + 0.09f, 0);
                // Two lames down the arm, a dark seam over each, then the cop with its ridge.
                b.Shape(body, ArmorShapes.Lame, centre + turned * V(0.075f * s, -0.225f, 0), V(0.42f, 0.13f, 0.46f), PlateShade[t], roll);
                Hoop(b, body, centre + turned * V(0.06f * s, -0.165f, 0), 0.196f, 0.216f, 0.03f, PlateSeam[t], 0f, roll);
                b.Shape(body, ArmorShapes.Lame, centre + turned * V(0.045f * s, -0.135f, 0), V(0.47f, 0.13f, 0.51f), PlateFace[t], roll, 0.03f);
                Hoop(b, body, centre + turned * V(0.02f * s, -0.082f, 0), 0.222f, 0.24f, 0.03f, PlateSeam[t], 0f, roll);
                Hoop(b, body, centre + turned * V(0.012f * s, -0.045f, 0), 0.25f, 0.27f, 0.04f, b.Trim, TrimGlow(b), roll);
                b.Shape(body, ArmorShapes.Cop, centre + turned * V(0, 0.08f, 0), V(0.47f, 0.26f, 0.51f), PlateFace[t], roll, 0.04f);
                b.Shape(body, ArmorShapes.Ridge, centre + turned * V(0.05f * s, 0.085f, 0), V(0.5f, 0.275f, 0.045f), PlateLight[t],
                    (turned * Quaternion.Euler(0, 90, 0)).eulerAngles, 0.06f);
                for (int i = 0; i < 3; i++)
                {
                    float a = (20f + i * 40f) * Mathf.Deg2Rad;
                    b.Ball(body, centre + turned * V((0.045f + Mathf.Cos(a) * 0.226f) * s, -0.155f, -Mathf.Sin(a) * 0.245f), V(0.034f), Fitting[t], default, 0.12f);
                }

                Rank(b, centre + V(0, 0.02f, 0), radii, s, 27f, PlateShade[t]);
            }

            Collar(b, PlateFace[t], 0.075f, 0.42f);

            float sl = fit.Sleeve;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                b.Can(arm, V(0, -fit.ArmLen * 0.55f, 0), V(sl * 0.96f, fit.ArmLen * 0.45f, sl * 0.96f), PlateShade[t]);
                b.Shape(arm, ArmorShapes.Lame, V(0, -fit.ArmLen * 0.72f, 0), V(sl * 1.14f, fit.ArmLen * 0.4f, sl * 1.14f), PlateFace[t]);
                // The couter: a pointed cup over the elbow.
                b.Ball(arm, V(0, -fit.ArmLen * 1.06f, -0.005f), V(sl * 1.12f, sl * 0.86f, sl * 1.2f), PlateShade[t]);
                b.Shape(arm, ArmorShapes.Point, V(0, -fit.ArmLen * 1.06f, -sl * 0.56f), V(sl * 0.7f, sl * 0.72f, 0.07f), PlateLight[t], new Vector3(0, 180, 0), 0.05f);
                Hoop(b, arm, V(0, -fit.ArmLen * 0.94f, 0), sl * 0.585f, sl * 0.585f, 0.03f, b.Trim, TrimGlow(b));
            }

            // A fauld of three lames under the belt, and ridged tassets hanging over the thighs.
            Skirt(b, ArmorShapes.Fauld, fit.BeltY - 0.24f, 1.36f, 1.34f, PlateFace[t]);
            float width = (fit.BeltRx + fit.BeltRz) * 0.46f;
            for (int i = 0; i < 6; i++)
            {
                if (b.Look.Broken && (i == 2 || i == 4)) continue;
                float a = 30f + i * 60f;
                bool behind = fit.ClassHelmet && Mathf.Abs(a - 180f) < 60f;
                var turn = new Vector3(behind ? 0f : -10f, a, 0);
                b.Shape(body, ArmorShapes.Point, OnHips(fit, a, fit.BeltY - 0.29f, 0.085f), V(width, 0.31f, 0.07f), PlateShade[t], turn, 0.03f);
                b.Shape(body, ArmorShapes.Point, OnHips(fit, a, fit.BeltY - 0.335f, 0.088f), V(width * 1.06f, 0.27f, 0.045f), b.Trim, turn, TrimGlow(b));
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Ball(body, OnHips(fit, a, fit.BeltY - 0.2f, 0.085f) + Quaternion.Euler(turn) * V(width * 0.36f * s, 0, 0.012f), V(0.034f), Fitting[t], default, 0.12f);
                }
            }

            Damage(b, V(sx + 0.055f, sy + 0.11f, 0), V(0.235f, 0.18f, 0.255f));
            ArmorGlints(b);
        }

        // ---------- Robe: cloth in deep folds to the shins, bell sleeves, a short cape and a sash knotted on the hip ----------

        private static void Robe(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            float d = fit.TorsoD;
            Shell(b, RobeCloth[t], RobeCloth[t]);
            Placket(b, RobeDark[t], 0.22f, 0.5f);

            float hem = Mathf.Min(-0.3f, 0.17f - fit.Hip);
            float top = fit.BeltY - 0.02f;
            float wide = fit.Class == HeroClassId.Duelist ? 1.95f : 1.7f;
            float deep = fit.Class == HeroClassId.Duelist ? 2.1f : 1.8f;
            Skirt(b, ArmorShapes.RobeSkirt, hem, wide, deep, RobeCloth[t]);
            SkirtPiece(b, ArmorShapes.RobeHem, hem - 0.01f, hem + 0.06f, wide, deep, 1.03f, b.Trim, TrimGlow(b));

            // The sash over the waist, its knot and two tails on the weapon hip.
            Hoop(b, body, V(0, fit.BeltY + 0.075f, fit.Belly * 0.35f), fit.BeltRx + 0.035f, fit.BeltRz + 0.03f + fit.Belly * 0.2f, 0.09f, RobeSash[t]);
            const float hip = 118f;
            b.Ball(body, OnHips(fit, hip, fit.BeltY + 0.06f, 0.05f), V(0.13f, 0.11f, 0.09f), RobeSash[t], new Vector3(0, hip, 0));
            for (int i = 0; i < 2; i++)
            {
                float a = hip - 8f + i * 18f;
                float length = i == 0 ? 0.34f : 0.27f;
                var turn = new Vector3(-13, a, i == 0 ? 6 : -7);
                var at = OnHips(fit, a, fit.BeltY + 0.03f - length * 0.5f, 0.1f + length * 0.06f);
                b.Shape(body, ArmorShapes.Tab, at, V(0.09f, length, 0.03f), RobeSash[t], turn);
                b.Box(body, at + Quaternion.Euler(turn) * V(0, -length * 0.42f, 0), V(0.096f, 0.035f, 0.04f), b.Trim, turn, TrimGlow(b));
            }

            // A short cape over both shoulders, darker than the robe, with its own border.
            MantleFit(fit, 0.14f, out var middle, out var size);
            ShoulderPads(b, RobeDark[t]);
            b.Shape(body, ArmorShapes.Capelet, middle, size, RobeDark[t]);
            b.Shape(body, ArmorShapes.CapeletHem, middle - V(0, size.y * 0.5f - 0.015f, 0), V(size.x * 1.03f, 0.045f, size.z * 1.03f), b.Trim, default, TrimGlow(b));
            for (int s = -1; s <= 1; s += 2)
            {
                if (!OffShoulderGone(b, s)) MantleRank(b, middle, size, s, RobeCloth[t]);
            }

            // The hood lies rolled round the neck; on a bare back its point hangs down.
            b.Ring(body, V(0, fit.NeckY - 0.1f, 0.01f), V(0.42f, 0.55f, 0.42f), RobeCloth[t], new Vector3(-8, 0, 0));
            float back = fit.Class == HeroClassId.Brute ? -d * 0.36f : -d * 0.5f;
            b.Ball(body, V(0, fit.NeckY - 0.11f, back - 0.01f), V(0.36f, 0.2f, 0.22f), RobeCloth[t]);
            b.Ball(body, V(0, fit.NeckY - 0.045f, back + 0.03f), V(0.26f, 0.09f, 0.17f), RobeDark[t]);
            if (fit.Prop || fit.Class == HeroClassId.Duelist)
            {
                b.Cone(body, V(0, fit.NeckY - 0.3f, back - 0.05f), V(0.22f, 0.28f, 0.13f), RobeCloth[t], new Vector3(170, 0, 0));
                b.Ball(body, V(0, fit.NeckY - 0.45f, back - 0.07f), V(0.07f), b.Trim, default, TrimGlow(b));
            }

            float sl = fit.Sleeve;
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                float open = -fit.ArmLen * 1.5f;
                b.Shape(arm, ArmorShapes.BellSleeve, V(0, open * 0.5f + 0.02f, 0), V(sl * 1.9f, -open + 0.04f, sl * 1.9f), RobeCloth[t]);
                b.Can(arm, V(0, open + 0.004f, 0), V(sl * 1.6f, 0.01f, sl * 1.6f), Undersuit);
                b.Shape(arm, ArmorShapes.BellHem, V(0, open + 0.018f, 0), V(sl * 1.96f, 0.045f, sl * 1.96f), b.Trim, default, TrimGlow(b));
            }

            Damage(b, V(sx + 0.03f, sy, middle.z), V(size.x * 0.5f - sx - 0.02f, 0.15f, size.z * 0.46f));
            ArmorGlints(b);
        }

        // ---------- Scale: rows of ridged points in two tones, laid like tiles over chest, shoulders and hips ----------

        private static void Scale(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            int t = b.Look.Tone;
            float sx = fit.ShoulderX;
            float sy = fit.ShoulderY;
            Shell(b, ScaleUnder[t], Undersuit);
            Placket(b, ScaleUnder[t], 0.18f);

            // Upper rows lie over lower ones, so each stands a little further out at its point.
            const int around = 12;
            for (int row = 0; row < 5; row++)
            {
                float y = 0.63f - row * 0.082f;
                float k = ChestShare(y);
                float width = (fit.TorsoW * 0.6f + Deep(fit) * 0.5f) * k * Mathf.PI / around * 1.12f;
                for (int i = 0; i < around; i++)
                {
                    float a = (i + (row % 2) * 0.5f) * 360f / around;
                    b.Shape(body, ArmorShapes.Point, OnChest(fit, a, y, 0.022f), V(width, 0.15f, 0.045f), row % 2 == 0 ? ScaleA[t] : ScaleB[t],
                        new Vector3(-10, a, 0), 0.04f);
                }
            }

            var radii = V(0.2f, 0.16f, 0.225f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (OffShoulderGone(b, s)) continue;
                var centre = V((sx + 0.05f) * s, sy + 0.05f, 0);
                b.Ball(body, centre, radii * 2f, ScaleUnder[t]);
                for (int row = 0; row < 3; row++)
                {
                    float up = -4f + row * 27f;
                    int count = 7 - row;
                    for (int i = 0; i < count; i++)
                    {
                        float round = Mathf.Lerp(-95f, 95f, count > 1 ? i / (count - 1f) : 0.5f) + 8f;
                        var at = OnShoulder(centre, radii, s, round, up, 0.022f, out var turn);
                        // Lifted at the point, so the row below tucks under it.
                        turn = (Quaternion.Euler(turn) * Quaternion.Euler(-14, 0, 0)).eulerAngles;
                        b.Shape(body, ArmorShapes.Point, at, V(0.15f, 0.17f, 0.045f), row == 1 ? ScaleB[t] : ScaleA[t], turn, 0.04f);
                    }
                }

                Rank(b, centre, radii + V(0.03f, 0.035f, 0.03f), s, 44f, ScaleUnder[t]);
            }

            Collar(b, ScaleB[t], 0.055f, 0.38f);
            Sleeves(b, ScaleUnder[t], 1.15f);
            for (int a = 0; a < 2; a++)
            {
                var arm = a == 0 ? fit.WeaponArm : fit.OffArm;
                if (arm == null) continue;
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f;
                    float r = fit.Sleeve * 0.5f + 0.016f;
                    b.Shape(arm, ArmorShapes.Point, V(Mathf.Sin(angle * Mathf.Deg2Rad) * r, -fit.ArmLen * 0.74f, Mathf.Cos(angle * Mathf.Deg2Rad) * r),
                        V(fit.Sleeve * 0.54f, 0.16f, 0.04f), ScaleB[t], new Vector3(-8, angle, 0), 0.04f);
                }
            }

            // Three rows for a skirt; every other point of the last carries the rarity's colour.
            Skirt(b, ArmorShapes.Skirt, fit.BeltY - 0.3f, 1.2f, 1.2f, ScaleUnder[t]);
            const int hips = 10;
            float wide = (fit.BeltRx + fit.BeltRz) * Mathf.PI / hips * 1.14f;
            for (int row = 2; row >= 0; row--)
            {
                for (int i = 0; i < hips; i++)
                {
                    if (b.Look.Broken && row > 0 && (i == 3 || i == 6 || i == 7)) continue;
                    float a = (i + (row % 2) * 0.5f) * 360f / hips;
                    bool trim = row == 2 && i % 2 == 0;
                    b.Shape(body, ArmorShapes.Point, OnHips(fit, a, fit.BeltY - 0.1f - row * 0.095f, 0.062f + row * 0.012f), V(wide * (1f + row * 0.05f), 0.18f, 0.045f),
                        trim ? b.Trim : row == 1 ? ScaleB[t] : ScaleA[t], new Vector3(-11, a, 0), trim ? TrimGlow(b) : 0.04f);
                }
            }

            Damage(b, V(sx + 0.05f, sy + 0.05f, 0), radii + V(0.04f, 0.045f, 0.04f));
            ArmorGlints(b);
        }
    }
}
