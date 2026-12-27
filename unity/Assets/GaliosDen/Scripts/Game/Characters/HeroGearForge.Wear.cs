using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The smaller pieces: four helms on the head, five pairs of boots on the
    /// legs, eight charms hanging off the weapon-side hip and the ring on the
    /// weapon hand.
    /// </summary>
    internal static partial class HeroGearForge
    {
        // Bone, iron and gold for a crown; gold, silver and iron for a ring.
        private static readonly Color[] CrownBand = { Palette.Hex(0xA89A6E), Palette.Hex(0x7C8498), Palette.Hex(0xB57E26) };
        private static readonly Color[] CrownPoint = { Palette.Hex(0xF1E9D2), Palette.Hex(0xBFC6D6), Palette.Hex(0xEDAF44) };
        private static readonly Color[] RingBand = { Palette.Hex(0xEDAF44), Palette.Hex(0xD3D8E4), Palette.Hex(0x8A93A6) };

        private static readonly Color Teal = Palette.Hex(0x47D6D6);
        private static readonly Color Glass = Palette.Hex(0xBFE3E8);
        private static readonly Color Leaf = Palette.Hex(0x5DA04A);
        private static readonly Color LeafDark = Palette.Hex(0x3C7436);
        private static readonly Color Ember = Palette.Hex(0xFF8A2E);
        private static readonly Color EmberCore = Palette.Hex(0xFFE08A);
        private static readonly Color BeadBlue = Palette.Hex(0x4A7BD6);
        private static readonly Color Sand = Palette.Hex(0xE2C27A);

        // ---------- Shapes of the smaller pieces ----------

        private static Mesh _band;
        private static Mesh _brim;
        private static Mesh _flare;
        private static Mesh _bascinet;
        private static Mesh _hoodShell;
        private static Mesh _sole;
        private static Mesh _hoop;
        private static Mesh _wire;
        private static Mesh _piping;

        /// <summary>A strap or band lying round something: a flat face with bevelled edges, one unit across and tall.</summary>
        private static Mesh BandMesh => _band != null ? _band : _band = ShapeMeshes.Lathe("GD_GearBand", new[]
        {
            new Vector2(0.46f, -0.5f), new Vector2(0.5f, -0.34f), new Vector2(0.5f, 0.34f), new Vector2(0.46f, 0.5f),
        }, 20, false);

        /// <summary>A brim turned up against a cap: it leans out and rolls in at the top.</summary>
        private static Mesh BrimMesh => _brim != null ? _brim : _brim = ShapeMeshes.Lathe("GD_GearBrim", new[]
        {
            new Vector2(0.43f, -0.5f), new Vector2(0.48f, -0.2f), new Vector2(0.5f, 0.25f), new Vector2(0.47f, 0.5f),
        }, 20, false);

        /// <summary>A flared collar: narrow above, wide at the hem. Turned over it is the cuff of a boot.</summary>
        private static Mesh FlareMesh => _flare != null ? _flare : _flare = ShapeMeshes.Lathe("GD_GearFlare", new[]
        {
            new Vector2(0.49f, -0.5f), new Vector2(0.5f, -0.4f), new Vector2(0.44f, 0.05f), new Vector2(0.41f, 0.5f),
        }, 20, false);

        /// <summary>The skull of a steel helm, drawn up to a low point.</summary>
        private static Mesh BascinetMesh => _bascinet != null ? _bascinet : _bascinet = ShapeMeshes.Lathe("GD_GearBascinet", new[]
        {
            new Vector2(0.49f, -0.5f), new Vector2(0.5f, -0.2f), new Vector2(0.46f, 0.04f), new Vector2(0.37f, 0.22f),
            new Vector2(0.23f, 0.36f), new Vector2(0.1f, 0.44f), new Vector2(0f, 0.5f),
        }, 18, false);

        /// <summary>A drawn-up hood: full at the nape, falling in to a blunt peak.</summary>
        private static Mesh HoodMesh => _hoodShell != null ? _hoodShell : _hoodShell = ShapeMeshes.Lathe("GD_GearHood", new[]
        {
            new Vector2(0.38f, -0.5f), new Vector2(0.47f, -0.3f), new Vector2(0.5f, -0.08f), new Vector2(0.46f, 0.12f),
            new Vector2(0.35f, 0.28f), new Vector2(0.21f, 0.4f), new Vector2(0.11f, 0.47f), new Vector2(0f, 0.5f),
        }, 18, false);

        /// <summary>The print of a foot: narrow at the heel, broad at the ball, blunt at the toe (+Y).</summary>
        private static Mesh SoleMesh => _sole != null ? _sole : _sole = ShapeMeshes.Slab("GD_GearSole", new[]
        {
            new Vector2(-0.24f, -0.5f), new Vector2(0.24f, -0.5f), new Vector2(0.38f, -0.38f), new Vector2(0.42f, -0.1f), new Vector2(0.5f, 0.18f),
            new Vector2(0.43f, 0.38f), new Vector2(0.22f, 0.5f), new Vector2(-0.22f, 0.5f), new Vector2(-0.43f, 0.38f), new Vector2(-0.5f, 0.18f),
            new Vector2(-0.42f, -0.1f), new Vector2(-0.38f, -0.38f),
        });

        /// <summary>An open hoop with a flat face: a circlet that shows what is inside it.</summary>
        private static Mesh HoopMesh => _hoop != null ? _hoop : _hoop = Loop("GD_GearHoop", new[]
        {
            new Vector2(0.45f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.45f, 0.5f),
        }, 24);

        /// <summary>A round wire for something as narrow as an ankle: half a unit from its centre to the middle of the wire.</summary>
        private static Mesh WireMesh => _wire != null ? _wire : _wire = Loop("GD_GearWire", Round(0.045f), 20);

        /// <summary>The same, thinner for its width: piping and hems round a head or the shoulders.</summary>
        private static Mesh PipingMesh => _piping != null ? _piping : _piping = Loop("GD_GearPiping", Round(0.028f), 28);

        private static Vector2[] Round(float tube)
        {
            var round = new Vector2[6];
            for (int i = 0; i < round.Length; i++)
            {
                float a = i * Mathf.PI * 2f / round.Length;
                round[i] = new Vector2(0.5f + Mathf.Cos(a) * tube, Mathf.Sin(a) * tube);
            }

            return round;
        }

        /// <summary>A closed outline of (radius, height) points turned round the Y axis, open through the middle; every side of it keeps a hard edge.</summary>
        private static Mesh Loop(string name, Vector2[] outline, int sides)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var middle = Vector2.zero;
            for (int i = 0; i < outline.Length; i++) middle += outline[i] / outline.Length;
            for (int i = 0; i < outline.Length; i++)
            {
                var from = outline[i];
                var to = outline[(i + 1) % outline.Length];
                var out2 = new Vector2(to.y - from.y, from.x - to.x).normalized;
                if (Vector2.Dot(out2, (from + to) * 0.5f - middle) < 0f) out2 = -out2;
                int start = vertices.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var round = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    vertices.Add(round * from.x + Vector3.up * from.y);
                    vertices.Add(round * to.x + Vector3.up * to.y);
                    var normal = round * out2.x + Vector3.up * out2.y;
                    normals.Add(normal);
                    normals.Add(normal);
                }

                for (int s = 0; s < sides; s++)
                {
                    int a = start + s * 2;
                    bool outward = Vector3.Dot(Vector3.Cross(vertices[a + 1] - vertices[a], vertices[a + 2] - vertices[a]), normals[a] + normals[a + 2]) > 0f;
                    triangles.Add(a);
                    triangles.Add(outward ? a + 1 : a + 2);
                    triangles.Add(outward ? a + 2 : a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(outward ? a + 3 : a + 2);
                    triangles.Add(outward ? a + 2 : a + 3);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat band round something: its outer edge <paramref name="rx"/> and <paramref name="rz"/> from the centre.</summary>
        private static void Band(GearBuild b, Transform p, Vector3 centre, float rx, float rz, float height, Color c, float tilt = 0f, float emission = 0f) =>
            b.Shape(p, BandMesh, centre, V(rx * 2f, height, rz * 2f), c, new Vector3(tilt, 0, 0), emission);

        /// <summary>A thin wire round something, for piping, laces and hems.</summary>
        private static void Wire(GearBuild b, Transform p, Vector3 centre, float rx, float rz, Color c, Vector3 euler = default, float emission = 0f) =>
            b.Shape(p, rx > 0.2f ? PipingMesh : WireMesh, centre, V(rx * 2f, rx + rz, rz * 2f), c, euler, emission);

        /// <summary>A cone from its foot to its point.</summary>
        private static void Spike(GearBuild b, Transform p, Vector3 foot, Vector3 point, float wide, Color c, float emission = 0f)
        {
            var along = point - foot;
            b.Cone(p, (foot + point) * 0.5f, V(wide, along.magnitude, wide), c, Quaternion.FromToRotation(Vector3.up, along).eulerAngles, emission);
        }

        /// <summary>
        /// Five studs across the back of a band, one lit for a Common and all five for a Legendary,
        /// so the rarity can be counted as well as told by its colour.
        /// </summary>
        private static void Ranks(GearBuild b, Transform p, Vector3 centre, float rx, float rz, float tilt, float size, float step, Color dark)
        {
            var turn = Quaternion.Euler(tilt, 0, 0);
            for (int i = 0; i < 5; i++)
            {
                float a = (180f + (2 - i) * step) * Mathf.Deg2Rad;
                bool lit = i <= (int)b.Look.Rarity;
                b.Ball(p, centre + turn * V(Mathf.Sin(a) * rx, 0f, Mathf.Cos(a) * rz), V(size), lit ? b.Trim : dark, default, lit ? TrimGlow(b) : 0f);
            }
        }

        // ---------- Helms ----------

        private static void Helm(GearBuild b)
        {
            var head = b.Fit.Head;
            if (head == null) return;
            switch (b.Look.Key)
            {
                case "helm": Barbute(b, head); break;
                case "hood": Hood(b, head); break;
                case "crown": Crown(b, head); break;
                default: Cap(b, head); break;
            }
        }

        /// <summary>A fringe under the brim, so a head of hair does not look shaved under a helm.</summary>
        private static void Fringe(GearBuild b, Transform head)
        {
            var fit = b.Fit;
            if (fit.Prop || fit.Shaved || fit.ClassHelmet) return;
            b.Keep = true;
            for (int i = -1; i <= 1; i++)
            {
                b.Ball(head, V(0.095f * i, 0.262f - 0.012f * Mathf.Abs(i), 0.205f), V(0.12f, 0.075f, 0.07f), fit.Hair, new Vector3(0, 0, -16f * i));
            }

            b.Keep = false;
        }

        // A soft leather cap: a turned-up brim over a dark band, six gores to a button, pointed ear flaps and a flap over the nape.
        private static void Cap(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            Fringe(b, head);
            b.Shape(head, FlareMesh, V(0, 0.075f, -0.1f), V(0.6f, 0.2f, 0.5f), Hide[t]);
            Band(b, head, V(0, -0.022f, -0.1f), 0.31f, 0.26f, 0.034f, HideLight[t]);
            b.Ball(head, V(0, 0.275f, -0.04f), V(0.575f, 0.47f, 0.6f), Hide[t]);
            Band(b, head, V(0, 0.2f, -0.035f), 0.305f, 0.318f, 0.07f, HideDark[t], -8f);
            b.Shape(head, BrimMesh, V(0, 0.262f, -0.035f), V(0.66f, 0.1f, 0.685f), HideLight[t], new Vector3(-8, 0, 0));
            Band(b, head, V(0, 0.318f, -0.04f), 0.294f, 0.306f, 0.026f, HideDark[t], -8f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (b.Look.Broken && s < 0) continue;
                var flap = (Quaternion.Euler(0, 0, 15f * s) * Quaternion.Euler(0, 90, 0)).eulerAngles;
                b.Shape(head, ScaleMesh, V(0.283f * s, 0.07f, 0.0f), V(0.2f, 0.29f, 0.045f), HideLight[t], flap);
                b.Shape(head, ScaleMesh, V(0.29f * s, 0.078f, 0.0f), V(0.15f, 0.24f, 0.05f), Hide[t], flap);
                b.Ball(head, V(0.324f * s, -0.085f, 0.0f), V(0.055f), b.Trim, default, TrimGlow(b));
            }

            for (int i = 0; i < 3; i++)
            {
                b.Arc(head, V(0, 0.275f, -0.04f), new Vector2(0.294f, 0.238f), 14f, 166f, 8, new Vector2(0.018f, 0.026f), HideDark[t], new Vector3(0, 30f + i * 60f, 0));
            }

            b.Can(head, V(0, 0.508f, -0.04f), V(0.15f, 0.012f, 0.15f), HideDark[t]);
            b.Ball(head, V(0, 0.53f, -0.04f), V(0.1f, 0.075f, 0.1f), b.Trim, default, TrimGlow(b));
            Ranks(b, head, V(0, 0.262f, -0.035f), 0.328f, 0.34f, -8f, 0.04f, 17f, HideDark[t]);
            b.Crack(head, V(0.1f, 0.47f, -0.04f), 0.2f, new Vector3(90, 0, 0));
            b.Glint(head, V(0, 0.53f, -0.04f), 0.05f);
            b.Middle(head, V(0, 0.28f, -0.04f));
        }

        // A steel helm, open over the face: a pointed skull on a dark riveted band, a comb in the rarity's colour over it, pointed cheek plates,
        // a bar down the nose and a neck guard of two flaring plates.
        private static void Barbute(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            Fringe(b, head);
            b.Shape(head, FlareMesh, V(0, -0.045f, -0.125f), V(0.7f, 0.13f, 0.55f), Metal[t]);
            Band(b, head, V(0, -0.104f, -0.125f), 0.352f, 0.278f, 0.03f, MetalDark[t]);
            Band(b, head, V(0, 0.02f, -0.11f), 0.296f, 0.248f, 0.04f, MetalDark[t]);
            b.Shape(head, FlareMesh, V(0, 0.1f, -0.1f), V(0.63f, 0.16f, 0.52f), Metal[t]);
            b.Shape(head, BascinetMesh, V(0, 0.387f, -0.05f), V(0.6f, 0.38f, 0.63f), Metal[t], new Vector3(-6, 0, 0), 0.05f);
            Band(b, head, V(0, 0.33f, -0.045f), 0.305f, 0.32f, 0.03f, MetalLight[t], -8f);
            Band(b, head, V(0, 0.255f, -0.04f), 0.325f, 0.34f, 0.105f, MetalDark[t], -8f);
            Band(b, head, V(0, 0.198f, -0.04f), 0.335f, 0.35f, 0.024f, Fitting[t], -8f, 0.08f);
            b.Box(head, V(0, 0.19f, 0.27f), V(0.05f, 0.2f, 0.045f), MetalLight[t]);
            for (int s = -1; s <= 1; s += 2)
            {
                var plate = (Quaternion.Euler(0, 0, 8f * s) * Quaternion.Euler(0, 90, 0)).eulerAngles;
                b.Shape(head, ScaleMesh, V(0.262f * s, 0.05f, 0.06f), V(0.24f, 0.3f, 0.045f), MetalDark[t], plate);
                b.Shape(head, ScaleMesh, V(0.268f * s, 0.058f, 0.06f), V(0.185f, 0.25f, 0.052f), Metal[t], plate);
                b.Ball(head, V(0.3f * s, 0.15f, 0.05f), V(0.06f), Fitting[t], default, 0.1f);
            }

            // The comb runs from above the brow over the top to the nape, on a dark strip that keeps it off the steel.
            float from = b.Look.Broken ? 95f : 24f;
            b.Arc(head, V(0, 0.3f, -0.05f), new Vector2(0.315f, 0.268f), 24f, 172f, 9, new Vector2(0.06f, 0.12f), MetalDark[t], new Vector3(0, -90, 0));
            b.Arc(head, V(0, 0.3f, -0.05f), new Vector2(0.36f, 0.313f), from, 170f, 9, new Vector2(0.075f, 0.062f), b.Trim, new Vector3(0, -90, 0), TrimGlow(b));
            Ranks(b, head, V(0, 0.255f, -0.04f), 0.327f, 0.342f, -8f, 0.044f, 16f, Metal[t]);
            b.Crack(head, V(-0.12f, 0.5f, 0.02f), 0.22f, new Vector3(90, 0, 0));
            b.Glint(head, V(0, 0.61f, -0.05f), 0.06f);
            b.Glint(head, V(0, 0.36f, -0.4f), 0.05f);
            b.Middle(head, V(0, 0.28f, -0.05f));
        }

        // A cloth hood drawn up to a peak that folds over behind, its bead at the end; a dark roll round the face with
        // piping in the rarity's colour, a dark neck band and a cowl with a cut hem on the shoulders.
        private static void Hood(GearBuild b, Transform head)
        {
            int t = b.Look.Tone;
            // The knight's cape stands off the back, so the cowl sits further back to lie over it; the chin stays clear.
            // The alchemist's retort stands right behind the head, so there the hood is cut shallower.
            bool pack = b.Fit.Class == Core.Lineage.HeroClassId.Alchemist && !b.Fit.Prop;
            float reach = pack ? 0.3f : 0.365f;
            var cowl = V(0, -0.135f, pack ? -0.03f : b.Fit.ClassHelmet ? -0.115f : -0.075f);
            var nape = V(0, -0.025f, pack ? -0.06f : -0.125f);
            float napeDeep = pack ? 0.255f : 0.325f;
            float deep = pack ? 0.52f : 0.66f;
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * 30f * Mathf.Deg2Rad;
                var at = cowl + V(Mathf.Sin(a) * 0.392f, -0.125f, Mathf.Cos(a) * (reach - 0.028f));
                b.Shape(head, ScaleMesh, at, V(0.2f, 0.12f, 0.03f), ClothDark[t], new Vector3(0, (i + 0.5f) * 30f, 0));
            }

            b.Shape(head, FlareMesh, cowl, V(0.84f, 0.17f, reach * 2f), Cloth[t]);
            Wire(b, head, cowl + V(0, -0.075f, 0), 0.42f, reach, b.Trim, default, TrimGlow(b));
            Band(b, head, nape, 0.338f, napeDeep, 0.085f, ClothDark[t]);

            var lean = new Vector3(-14, 0, 0);
            var shell = V(0, 0.27f, pack ? -0.07f : -0.125f);
            b.Shape(head, HoodMesh, shell, V(0.64f, 0.76f, deep), Cloth[t], lean);
            // The seam up the back.
            b.Arc(head, shell + V(0, -0.06f, 0.015f), new Vector2(deep * 0.505f, 0.44f), 122f, 194f, 6, new Vector2(0.022f, 0.035f), ClothDark[t],
                (Quaternion.Euler(lean) * Quaternion.Euler(0, -90, 0)).eulerAngles);

            // The peak folds over at a dark tie and its tail hangs down the off side of the back.
            var fold = V(0, 0.61f, shell.z - 0.11f);
            b.Ball(head, fold, V(0.15f, 0.12f, 0.16f), ClothLight[t]);
            var tip = V(-0.2f, 0.33f, shell.z - 0.075f - deep * 0.5f);
            Spike(b, head, fold, tip, 0.165f, ClothLight[t]);
            if (!b.Look.Broken) b.Ball(head, tip, V(0.09f), b.Trim, default, TrimGlow(b));

            // The opening: a thick roll with the piping on its front edge.
            var face = V(0, 0.1f, 0.115f);
            var open = new Vector3(100, 0, 0);
            b.Ring(head, face, V(0.55f, 0.6f, 0.5f), ClothDark[t], open);
            Wire(b, head, face + V(0, -0.012f, 0.066f), 0.262f, 0.238f, b.Trim, open, TrimGlow(b));
            Ranks(b, head, nape, 0.34f, napeDeep + 0.002f, 0f, 0.042f, 17f, Cloth[t]);
            b.Crack(head, V(0.12f, 0.49f, -0.12f), 0.2f, new Vector3(90, 0, 0));
            b.Glint(head, tip, 0.05f);
            b.Glint(head, V(0.38f, -0.2f, -0.09f), 0.05f);
            b.Middle(head, V(0, 0.27f, -0.08f));
        }

        // A circlet of eight broad points, a pearl on each, between two dark rims, stones in the rarity's colour round the band.
        // On the knight it rides the helmet; on the alchemist it clears the goggle strap.
        private static void Crown(GearBuild b, Transform head)
        {
            var fit = b.Fit;
            int t = b.Look.Tone;
            float y = fit.ClassHelmet ? 0.42f : fit.Class == Core.Lineage.HeroClassId.Alchemist && !fit.Prop ? 0.36f : 0.32f;
            bool cap = fit.Class == Core.Lineage.HeroClassId.Alchemist && !fit.Prop;
            float rx = fit.ClassHelmet ? 0.268f : cap ? 0.312f : 0.28f;
            float rz = fit.ClassHelmet ? 0.274f : cap ? 0.312f : 0.272f;
            var centre = V(0, y, -0.05f);
            var dark = Color.Lerp(CrownBand[t], Palette.Night, 0.55f);
            b.Shape(head, HoopMesh, centre, V(rx * 2f, 0.1f, rz * 2f), CrownBand[t], default, 0.05f);
            Wire(b, head, centre + V(0, -0.045f, 0), rx, rz, dark);
            Wire(b, head, centre + V(0, 0.045f, 0), rx, rz, dark);
            const int points = 8;
            for (int i = 0; i < points; i++)
            {
                float degrees = i * 360f / points;
                float a = degrees * Mathf.Deg2Rad;
                // One point has snapped off a broken crown.
                if (b.Look.Broken && i == 3) continue;
                float tall = i == 0 ? 0.24f : i % 2 == 0 ? 0.2f : 0.145f;
                var foot = centre + V(Mathf.Sin(a) * rx * 0.96f, 0.04f, Mathf.Cos(a) * rz * 0.96f);
                b.Shape(head, ShapeMeshes.Wedge, foot + V(0, tall * 0.5f, 0), V(0.2f, tall, 0.034f), CrownPoint[t], new Vector3(0, degrees, 0), 0.12f);
                b.Ball(head, foot + V(0, tall, 0), V(i % 2 == 0 ? 0.052f : 0.042f), CrownPoint[t], default, 0.2f);
                if (i % 2 == 0) b.Shape(head, ShapeMeshes.Gem, centre + V(Mathf.Sin(a) * (rx + 0.004f), 0.0f, Mathf.Cos(a) * (rz + 0.004f)), V(0.085f), b.Trim,
                    new Vector3(90, degrees, 0), 0.35f + TrimGlow(b));
            }

            b.Crack(head, centre + V(-rx * 0.6f, 0.0f, rz * 0.78f), 0.14f, new Vector3(0, -38, 0));
            b.Glint(head, centre + V(0, 0.16f, rz), 0.05f);
            b.Glint(head, centre + V(0, 0.1f, -rz), 0.05f);
            b.Middle(head, centre + V(0, 0.06f, 0));
        }

        // ---------- Boots ----------

        private static void Boots(GearBuild b)
        {
            var fit = b.Fit;
            bool any = false;
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = side < 0 ? fit.LeftLeg : fit.RightLeg;
                if (leg == null) continue;
                switch (b.Look.Key)
                {
                    case "sandals": Sandal(b, leg, side); break;
                    case "slippers": Slipper(b, leg, side); break;
                    case "greaves": Greave(b, leg, side); break;
                    case "wraps": Wrap(b, leg, side); break;
                    default: Boot(b, leg, side); break;
                }

                b.Mount(Vector3.zero);
                if (!any) b.Middle(leg, V(0, 0.12f - fit.Hip, 0.04f));
                any = true;
            }
        }

        /// <summary>Puts the pen on the foot: level, or pointed down on tiptoe and adrift. +Z is the toe, +Y the instep.</summary>
        private static void OnFoot(GearBuild b)
        {
            var fit = b.Fit;
            if (fit.FootPitch > 0f) b.Mount(V(0, 0.1f - fit.Hip, 0.06f), new Vector3(fit.FootPitch, 0, 0));
            else b.Mount(V(0, 0.075f - fit.Hip, 0.05f));
        }

        /// <summary>Puts the pen on the shin: the floor under the leg is the origin.</summary>
        private static void OnShin(GearBuild b) => b.Mount(V(0, -b.Fit.Hip, 0));

        private static void Worn(GearBuild b, Transform leg, float w)
        {
            if (!b.Look.Broken) return;
            // The toe has split open.
            b.Ball(leg, V(0, 0.02f, w * 0.72f), V(w * 0.62f, 0.07f, w * 0.5f), Palette.Night);
            b.Crack(leg, V(0, 0.085f, w * 0.1f), w * 1.2f, new Vector3(90, 0, 0));
        }

        /// <summary>How thick a shaft must be to go over the leg: the knight's own plate stays on under light footwear.</summary>
        private static float OverLeg(HeroFit fit) => fit.ClassHelmet ? 1.28f : 1.1f;

        /// <summary>A sole in the shape of a foot, its middle at a height and a distance forward.</summary>
        private static void Sole(GearBuild b, Transform leg, float wide, float length, float thick, float y, float z, Color c) =>
            b.Shape(leg, SoleMesh, V(0, y, z), V(wide, length, thick), c, new Vector3(90, 0, 0));

        // Tall leather boots: a stacked heel, a dark toe, a strap with a buckle, a seam up the back and a wide folded cuff.
        private static void Boot(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            float w = b.Fit.LegT;
            OnFoot(b);
            b.Ball(leg, V(0, 0.004f, 0), V(w * 1.36f, 0.17f, w * 1.92f), Hide[t]);
            b.Ball(leg, V(0, -0.004f, w * 0.54f), V(w * 1.26f, 0.135f, w * 0.92f), HideDark[t]);
            Sole(b, leg, w * 1.56f, w * 2.12f, 0.03f, -0.052f, 0.004f, Cord);
            b.Box(leg, V(0, -0.052f, -w * 0.7f), V(w * 1.16f, 0.044f, w * 0.52f), HideDark[t]);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.06f, w * 0.5f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, 0.21f, 0), V(w * 1.32f, 0.14f, w * 1.32f), Hide[t]);
            b.Box(leg, V(0, 0.2f, -w * 0.655f), V(0.024f, 0.25f, 0.02f), HideDark[t]);
            Band(b, leg, V(0, 0.302f, 0), w * 0.71f, w * 0.71f, 0.03f, HideDark[t]);
            b.Shape(leg, FlareMesh, V(0, 0.362f, 0), V(w * 1.86f, 0.105f, w * 1.86f), HideLight[t], new Vector3(180, 0, 0));
            Band(b, leg, V(0, 0.165f, 0), w * 0.71f, w * 0.71f, 0.05f, b.Trim, 0f, TrimGlow(b));
            b.Box(leg, V(w * 0.72f * side, 0.165f, 0.01f), V(0.03f, 0.08f, 0.085f), Fitting[t], default, 0.15f);
            Ranks(b, leg, V(0, 0.365f, 0), w * 0.89f, w * 0.89f, 0f, 0.028f, 26f, HideDark[t]);
        }

        // An open sandal: a thick two-layer sole, straps over a bare foot, a leaf of leather up the heel and laces crossed up the shin.
        private static void Sandal(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            var fit = b.Fit;
            float w = fit.LegT;
            float over = OverLeg(fit);
            OnFoot(b);
            b.Keep = true;
            b.Ball(leg, V(0, 0.005f, 0), V(w * 1.14f, 0.13f, w * 1.72f), fit.Skin);
            for (int i = -1; i <= 1; i++) b.Ball(leg, V(w * 0.3f * i, -0.022f, w * (0.9f - 0.08f * Mathf.Abs(i))), V(w * 0.3f, 0.05f, w * 0.34f), fit.Skin);
            b.Keep = false;
            Sole(b, leg, w * 1.5f, w * 2.2f, 0.034f, -0.056f, 0.004f, HideDark[t]);
            Sole(b, leg, w * 1.42f, w * 2.1f, 0.02f, -0.032f, 0.004f, HideLight[t]);
            b.Box(leg, V(0, 0.04f, w * 0.48f), V(w * 1.24f, 0.05f, 0.06f), Hide[t], new Vector3(20, 0, 0));
            b.Box(leg, V(0, 0.062f, w * 0.06f), V(w * 1.24f, 0.05f, 0.06f), Hide[t], new Vector3(6, 0, 0));
            b.Ball(leg, V(0, 0.076f, w * 0.48f), V(0.06f), b.Trim, default, TrimGlow(b));
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.08f, w * 0.44f), 0.03f);

            OnShin(b);
            b.Keep = true;
            b.Can(leg, V(0, 0.22f, 0), V(w * 1.07f, 0.11f, w * 1.07f), fit.Skin);
            b.Keep = false;
            for (int i = 0; i < 4; i++)
            {
                Wire(b, leg, V(0, 0.14f + (i / 2) * 0.12f, 0), w * over * 0.52f, w * over * 0.54f, Hide[t], new Vector3(i % 2 == 0 ? 20 : -20, 0, 0));
            }

            Band(b, leg, V(0, 0.33f, 0), w * over * 0.54f, w * over * 0.54f, 0.04f, HideDark[t]);
            // The heel leaf stands up behind the ankle, where the fight camera looks.
            b.Shape(leg, ScaleMesh, V(0, 0.13f, -w * (over * 0.5f + 0.06f)), V(w * 0.8f, 0.2f, 0.03f), Hide[t], new Vector3(0, 0, 180));
            b.Ball(leg, V(0, 0.335f, -w * over * 0.56f), V(0.055f), b.Trim, default, TrimGlow(b));
            b.Box(leg, V(0.02f * side, 0.285f, -w * over * 0.58f), V(0.024f, 0.08f, 0.016f), b.Trim, new Vector3(0, 0, 16f * side), TrimGlow(b));
        }

        // Soft cloth shoes: a toe that curls up to a bead, a ruffle round the ankle and a pompon on the heel.
        private static void Slipper(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            float w = b.Fit.LegT;
            OnFoot(b);
            b.Ball(leg, V(0, 0.002f, -0.01f), V(w * 1.36f, 0.165f, w * 1.86f), Cloth[t]);
            Sole(b, leg, w * 1.4f, w * 2f, 0.026f, -0.056f, 0.004f, ClothDark[t]);
            // The toe runs out to a long point that turns up.
            var bend = V(0, 0.03f, w * 1.5f);
            Spike(b, leg, V(0, -0.012f, w * 0.5f), bend, 0.17f, Cloth[t]);
            var curl = V(0, 0.15f, w * 1.44f);
            Spike(b, leg, V(0, 0.012f, w * 1.3f), curl, 0.062f, ClothLight[t]);
            if (!b.Look.Broken) b.Ball(leg, curl, V(0.058f), b.Trim, default, TrimGlow(b));
            b.Ball(leg, V(0, 0.055f, w * 0.3f), V(w * 0.86f, 0.065f, w * 0.72f), ClothLight[t]);
            Worn(b, leg, w);
            b.Glint(leg, curl, 0.03f);

            OnShin(b);
            Band(b, leg, V(0, 0.15f, 0), w * 0.7f, w * 0.7f, 0.05f, ClothDark[t]);
            b.Shape(leg, FlareMesh, V(0, 0.21f, 0), V(w * 1.6f, 0.09f, w * 1.6f), ClothLight[t], new Vector3(180, 0, 0));
            Wire(b, leg, V(0, 0.168f, 0), w * 0.7f, w * 0.7f, b.Trim, default, TrimGlow(b));
            b.Ball(leg, V(0, 0.13f, -w * 0.86f), V(0.095f), b.Trim, default, TrimGlow(b));
        }

        // Plate to the knee: a jointed pointed shoe, a ridged shin, two dark straps round the calf and a knee cop with a wing.
        private static void Greave(GearBuild b, Transform leg, int side)
        {
            int t = b.Look.Tone;
            var fit = b.Fit;
            float w = fit.LegT;
            float knee = Mathf.Max(0.34f, fit.Hip * 0.52f);
            float mid = 0.08f + (knee - 0.08f) * 0.5f;
            OnFoot(b);
            b.Ball(leg, V(0, 0.005f, 0), V(w * 1.4f, 0.18f, w * 1.96f), Metal[t], default, 0.05f);
            Sole(b, leg, w * 1.54f, w * 2.14f, 0.034f, -0.054f, 0.004f, MetalDark[t]);
            // Two dark joints over the instep, cut to the shoe.
            for (int i = 0; i < 2; i++)
            {
                float z = 0.28f + i * 0.3f;
                float k = Mathf.Sqrt(1f - z * z / 0.96f);
                b.Ball(leg, V(0, 0.007f, w * z), V(w * 1.4f * k + 0.014f, 0.18f * k + 0.014f, 0.03f), MetalDark[t]);
            }

            Spike(b, leg, V(0, -0.014f, w * 0.7f), V(0, -0.03f, w * 1.24f), 0.13f, MetalLight[t]);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.07f, w * 0.5f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, mid, 0), V(w * 1.36f, (knee - 0.08f) * 0.5f, w * 1.36f), Metal[t], default, 0.05f);
            b.Box(leg, V(0, mid, w * 0.67f), V(0.045f, knee - 0.1f, 0.05f), MetalLight[t]);
            Band(b, leg, V(0, 0.118f, 0), w * 0.745f, w * 0.745f, 0.05f, b.Trim, 0f, TrimGlow(b));
            Band(b, leg, V(0, mid + 0.015f, 0), w * 0.71f, w * 0.71f, 0.03f, MetalDark[t]);
            Band(b, leg, V(0, knee - 0.045f, 0), w * 0.75f, w * 0.75f, 0.045f, b.Trim, 0f, TrimGlow(b));
            b.Box(leg, V(0, mid + 0.015f, -w * 0.72f), V(0.05f, 0.055f, 0.02f), Fitting[t], default, 0.1f);
            b.Ball(leg, V(0, knee + 0.03f, w * 0.16f), V(w * 1.56f, 0.18f, w * 1.46f), MetalDark[t]);
            b.Ball(leg, V(0, knee + 0.035f, w * 0.52f), V(w * 0.86f, 0.13f, w * 0.72f), MetalLight[t], default, 0.1f);
            b.Shape(leg, ScaleMesh, V(w * 0.98f * side, knee + 0.055f, 0f), V(0.115f, 0.17f, 0.035f), MetalLight[t], new Vector3(0, 0, 118f * side));
            b.Glint(leg, V(0, knee + 0.04f, w * 0.6f), 0.04f);
        }

        // Linen wound round the foot and crossed up the shin, the toes left bare, a band of the rarity's colour on top and two loose ends behind.
        private static void Wrap(GearBuild b, Transform leg, int side)
        {
            var fit = b.Fit;
            float w = fit.LegT;
            float over = OverLeg(fit) + 0.06f;
            OnFoot(b);
            b.Ball(leg, V(0, 0.002f, -0.03f), V(w * 1.28f, 0.155f, w * 1.6f), Linen);
            b.Keep = true;
            b.Ball(leg, V(0, -0.012f, w * 0.62f), V(w * 1.08f, 0.09f, w * 0.6f), fit.Skin);
            for (int i = -1; i <= 1; i++) b.Ball(leg, V(w * 0.3f * i, -0.026f, w * (0.92f - 0.08f * Mathf.Abs(i))), V(w * 0.3f, 0.055f, w * 0.32f), fit.Skin);
            b.Keep = false;
            for (int i = 0; i < 2; i++)
            {
                b.Box(leg, V(0, 0.052f - i * 0.018f, w * (0.0f + i * 0.34f)), V(w * 1.26f, 0.055f, 0.05f), LinenDark, new Vector3(14 + i * 10, i == 0 ? 12 : -12, 0));
            }

            Sole(b, leg, w * 1.34f, w * 1.96f, 0.02f, -0.062f, -0.004f, LinenDark);
            Worn(b, leg, w);
            b.Glint(leg, V(0, 0.07f, w * 0.2f), 0.04f);

            OnShin(b);
            b.Can(leg, V(0, 0.24f, 0), V(w * over, 0.15f, w * over), Linen);
            for (int i = 0; i < 6; i++)
            {
                Wire(b, leg, V(0, 0.14f + (i / 2) * 0.095f, 0), w * over * 0.505f, w * over * 0.52f, LinenDark, new Vector3(i % 2 == 0 ? 17 : -17, 0, 0));
            }

            Band(b, leg, V(0, 0.385f, 0), w * over * 0.55f, w * over * 0.55f, 0.05f, b.Trim, 0f, TrimGlow(b));
            var knot = V(w * 0.2f * side, 0.38f, -w * over * 0.56f);
            b.Ball(leg, knot, V(0.07f), b.Trim, default, TrimGlow(b));
            b.Box(leg, knot + V(0.03f * side, -0.09f, -0.02f), V(0.045f, 0.17f, 0.016f), Linen, new Vector3(10, 0, 14f * side));
            b.Box(leg, knot + V(-0.025f * side, -0.07f, -0.016f), V(0.045f, 0.13f, 0.016f), LinenDark, new Vector3(8, 0, -12f * side));
        }

        // ---------- Charms ----------

        private static void Charm(GearBuild b)
        {
            var fit = b.Fit;
            var body = fit.Body;
            if (body == null) return;
            const float drop = 0.025f;
            const float worn = 1.6f;
            // Off the weapon-side hip toward the back, where the fight camera sees past the arm; further back when a gene's prop hangs there.
            float degrees = fit.HipTaken ? 138f : 114f;
            if (fit.Prop) b.Mount(Vector3.zero);
            else b.Mount(OnHips(fit, degrees, fit.BeltY - 0.03f, 0.095f), new Vector3(0, degrees, 0), worn);

            // A ring on the belt in the rarity's colour and a cord with five beads on it: one lit for a Common, all five for a Legendary.
            b.Ring(body, V(0, 0, 0), V(0.085f, 0.14f, 0.085f), b.Trim, new Vector3(90, 0, 0), TrimGlow(b));
            b.Box(body, V(0, -0.08f, 0), V(0.014f, 0.11f, 0.014f), Cord);
            for (int i = 0; i < 5; i++)
            {
                bool lit = i <= (int)b.Look.Rarity;
                b.Ball(body, V(0, -0.056f - i * 0.0165f, 0), V(0.034f, 0.02f, 0.034f), lit ? b.Trim : Cord, default, lit ? TrimGlow(b) : 0f);
            }

            if (fit.Prop) b.Mount(V(0, -drop, 0));
            else b.Mount(OnHips(fit, degrees, fit.BeltY - 0.03f - drop * worn, 0.095f), new Vector3(0, degrees, 0), worn);
            switch (b.Look.Key)
            {
                case "coin": Coin(b, body); break;
                case "vial": Vial(b, body); break;
                case "herb": Herb(b, body); break;
                case "flame": Flame(b, body); break;
                case "bead": Beads(b, body); break;
                case "hourglass": Hourglass(b, body); break;
                case "metronome": Metronome(b, body); break;
                default: Tooth(b, body); break;
            }

            b.Crack(body, V(0, -0.2f, 0.07f), 0.13f);
            b.Glint(body, V(0, -0.2f, 0.04f), 0.07f);
            b.Middle(body, V(0, -0.18f, 0));
        }

        // A long curved fang in a gold cap with a dark lip.
        private static void Tooth(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.115f, 0), V(0.115f, 0.026f, 0.1f), Gold, default, 0.2f);
            b.Can(p, V(0, -0.145f, 0), V(0.122f, 0.008f, 0.107f), GoldDark);
            b.Ball(p, V(0, -0.165f, 0), V(0.1f, 0.12f, 0.088f), Ivory);
            b.Ball(p, V(0.004f, -0.205f, 0), V(0.084f, 0.12f, 0.075f), Ivory, new Vector3(0, 0, 8));
            Spike(b, p, V(0.006f, -0.21f, 0), V(0.062f, -0.36f, 0), 0.077f, Ivory);
            b.Ball(p, V(-0.028f, -0.18f, 0.028f), V(0.022f, 0.075f, 0.018f), Color.white, new Vector3(0, 0, 6));
        }

        // A big coin with a raised rim, a square hole through it and four marks round the hole.
        private static void Coin(GearBuild b, Transform p)
        {
            var flat = new Vector3(90, 0, 0);
            b.Can(p, V(0, -0.21f, 0), V(0.215f, 0.012f, 0.215f), GoldDark, flat);
            b.Shape(p, HoopMesh, V(0, -0.21f, 0), V(0.235f, 0.042f, 0.235f), Gold, flat, 0.25f);
            b.Can(p, V(0, -0.21f, 0), V(0.115f, 0.018f, 0.115f), Gold, flat, 0.2f);
            b.Box(p, V(0, -0.21f, 0), V(0.048f, 0.048f, 0.044f), Palette.Night);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                b.Ball(p, V(Mathf.Sin(a) * 0.08f, -0.21f + Mathf.Cos(a) * 0.08f, 0), V(0.024f, 0.024f, 0.036f), Gold, default, 0.2f);
            }
        }

        // A corked glass vial, the draught in it glowing under an empty shoulder of glass.
        private static void Vial(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.115f, 0), V(0.052f, 0.02f, 0.052f), Wood);
            b.Can(p, V(0, -0.14f, 0), V(0.07f, 0.01f, 0.07f), Gold, default, 0.2f);
            b.Can(p, V(0, -0.16f, 0), V(0.05f, 0.016f, 0.05f), Glass);
            b.Ball(p, V(0, -0.212f, 0), V(0.115f, 0.1f, 0.115f), Glass, default, 0.1f);
            b.Pill(p, V(0, -0.262f, 0), V(0.124f, 0.066f, 0.124f), Teal, default, 0.45f);
            b.Can(p, V(0, -0.226f, 0), V(0.126f, 0.006f, 0.126f), Color.Lerp(Teal, Color.white, 0.55f), default, 0.6f);
            b.Ball(p, V(-0.03f, -0.255f, 0.05f), V(0.02f, 0.055f, 0.014f), Color.white, default, 0.4f);
            b.Can(p, V(0, -0.326f, 0), V(0.075f, 0.008f, 0.075f), GoldDark);
        }

        // A linen sachet tied shut, sprigs of thyme standing out of it and a stitched leaf on its side.
        private static void Herb(GearBuild b, Transform p)
        {
            b.Ball(p, V(0, -0.255f, 0), V(0.175f, 0.16f, 0.145f), Linen);
            b.Ball(p, V(0, -0.29f, 0), V(0.165f, 0.1f, 0.14f), LinenDark);
            b.Cone(p, V(0, -0.175f, 0), V(0.12f, 0.07f, 0.1f), Linen);
            b.Can(p, V(0, -0.17f, 0), V(0.08f, 0.014f, 0.08f), Cord);
            for (int i = -2; i <= 2; i++)
            {
                b.Cone(p, V(0.03f * i, -0.118f + 0.01f * Mathf.Abs(i), 0.006f * i), V(0.05f, 0.12f, 0.028f), i % 2 == 0 ? Leaf : LeafDark, new Vector3(0, 0, -20f * i), 0.12f);
            }

            b.Shape(p, ScaleMesh, V(0, -0.25f, 0.071f), V(0.05f, 0.075f, 0.012f), LeafDark);
        }

        // A little iron cage under a peaked lid with a live ember in it.
        private static void Flame(GearBuild b, Transform p)
        {
            b.Cone(p, V(0, -0.108f, 0), V(0.145f, 0.055f, 0.145f), MetalDark[1]);
            b.Can(p, V(0, -0.138f, 0), V(0.14f, 0.008f, 0.14f), Metal[1]);
            b.Can(p, V(0, -0.31f, 0), V(0.14f, 0.018f, 0.14f), MetalDark[1]);
            b.Can(p, V(0, -0.29f, 0), V(0.145f, 0.006f, 0.145f), Metal[1]);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                b.Box(p, V(Mathf.Sin(a) * 0.06f, -0.215f, Mathf.Cos(a) * 0.06f), V(0.014f, 0.16f, 0.014f), MetalDark[1]);
            }

            b.Ball(p, V(0, -0.255f, 0), V(0.085f, 0.075f, 0.085f), Ember, default, 0.7f);
            b.Cone(p, V(0, -0.195f, 0), V(0.078f, 0.115f, 0.078f), Ember, default, 0.7f);
            b.Ball(p, V(0, -0.262f, 0.014f), V(0.062f, 0.05f, 0.066f), EmberCore, default, 0.7f);
            b.Cone(p, V(0, -0.222f, 0.016f), V(0.056f, 0.075f, 0.056f), EmberCore, default, 0.7f);
        }

        // Three glass beads between gold rings on a wick, with a tassel below.
        private static void Beads(GearBuild b, Transform p)
        {
            b.Ball(p, V(0, -0.135f, 0), V(0.095f), BeadBlue, default, 0.15f);
            b.Can(p, V(0, -0.182f, 0), V(0.05f, 0.007f, 0.05f), Gold, default, 0.2f);
            b.Ball(p, V(0, -0.22f, 0), V(0.08f), Ivory);
            b.Can(p, V(0, -0.258f, 0), V(0.05f, 0.007f, 0.05f), Gold, default, 0.2f);
            b.Ball(p, V(0, -0.304f, 0), V(0.095f), BeadBlue, default, 0.15f);
            for (int i = 0; i < 3; i += 2) b.Ball(p, V(-0.018f, -0.12f - i * 0.0845f, 0.04f), V(0.022f), Color.white, default, 0.3f);
            b.Cone(p, V(0, -0.375f, 0), V(0.07f, 0.1f, 0.07f), Linen);
        }

        // Two glass bulbs point to point between wooden ends, sand in the lower one and a thread of it falling.
        private static void Hourglass(GearBuild b, Transform p)
        {
            b.Can(p, V(0, -0.12f, 0), V(0.16f, 0.014f, 0.16f), Wood);
            b.Can(p, V(0, -0.138f, 0), V(0.13f, 0.006f, 0.13f), GoldDark);
            b.Can(p, V(0, -0.34f, 0), V(0.16f, 0.014f, 0.16f), Wood);
            b.Can(p, V(0, -0.322f, 0), V(0.13f, 0.006f, 0.13f), GoldDark);
            b.Cone(p, V(0, -0.187f, 0), V(0.12f, 0.09f, 0.12f), Glass, new Vector3(180, 0, 0), 0.1f);
            b.Can(p, V(0, -0.23f, 0), V(0.02f, 0.03f, 0.02f), Sand, default, 0.2f);
            b.Cone(p, V(0, -0.273f, 0), V(0.12f, 0.09f, 0.12f), Sand, default, 0.15f);
            for (int i = 0; i < 3; i++)
            {
                float a = (60f + i * 120f) * Mathf.Deg2Rad;
                b.Can(p, V(Mathf.Sin(a) * 0.068f, -0.23f, Mathf.Cos(a) * 0.068f), V(0.016f, 0.1f, 0.016f), WoodDark);
            }
        }

        // A wooden pyramid with its scale and its arm stopped mid-swing, both lying on the sloping face.
        private static void Metronome(GearBuild b, Transform p)
        {
            b.Box(p, V(0, -0.335f, 0), V(0.19f, 0.03f, 0.14f), WoodDark);
            b.Cone(p, V(0, -0.215f, 0), V(0.175f, 0.22f, 0.13f), Wood);
            b.Ball(p, V(0, -0.11f, 0), V(0.04f), Gold, default, 0.2f);
            var slope = Quaternion.Euler(-16.5f, 0, 0);
            var face = V(0, -0.235f, 0.04f);
            b.Box(p, face, V(0.045f, 0.13f, 0.012f), Ivory, slope.eulerAngles);
            var swing = (slope * Quaternion.Euler(0, 0, -17)).eulerAngles;
            b.Box(p, face + slope * V(0.018f, 0.03f, 0.012f), V(0.014f, 0.2f, 0.012f), Metal[0], swing);
            b.Box(p, face + slope * V(0.034f, 0.08f, 0.018f), V(0.045f, 0.035f, 0.02f), Gold, swing, 0.25f);
        }

        // ---------- Ring ----------

        // A band round the fist of the weapon hand with a stone on the outside, where a swing shows it.
        private static void Ring(GearBuild b)
        {
            var fit = b.Fit;
            var hand = fit.WeaponHand;
            if (hand == null) return;
            int t = b.Look.Tone;
            float s = fit.Hand;
            b.Ring(hand, V(0, 0, 0.012f), V(s * 0.92f, 0.28f, s * 0.92f), RingBand[t], new Vector3(90, 0, 0), 0.12f);
            var stone = V(s * 0.6f, 0, 0.012f);
            b.Can(hand, V(s * 0.54f, 0, 0.012f), V(0.085f, 0.014f, 0.085f), RingBand[t], new Vector3(0, 0, 90), 0.12f);
            for (int i = 0; i < 4; i++)
            {
                // Four claws hold the stone.
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                b.Ball(hand, V(s * 0.585f, Mathf.Sin(a) * 0.044f, 0.012f + Mathf.Cos(a) * 0.044f), V(0.026f), RingBand[t], default, 0.12f);
            }

            if (b.Look.Broken) b.Ball(hand, stone, V(0.055f), Palette.Night);
            else b.Shape(hand, ShapeMeshes.Gem, stone, V(0.11f), b.Trim, new Vector3(0, 0, -90), 0.35f + TrimGlow(b));
            b.Glint(hand, stone, 0.03f);
            b.Middle(hand, stone);
        }
    }
}
