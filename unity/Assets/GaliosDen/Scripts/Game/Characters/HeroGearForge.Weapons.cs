using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The six weapons. Each is drawn in the class weapon's own frame: the
    /// hand at the origin, the weapon along +Z and its flat across X, which
    /// is the side the fight camera looks at. So every class swings a worn
    /// weapon with the moves it already has.
    /// </summary>
    internal static partial class HeroGearForge
    {
        /// <summary>
        /// A piece of forged metal: thick in the middle, ground down to an edge.
        /// The flats and the ground faces are two meshes with one outline, so
        /// the flat can be the darker colour and the bevel the lighter one.
        /// </summary>
        private sealed class Forged
        {
            private readonly string _name;
            private readonly Vector2[] _outer;
            private readonly Vector2[] _inner;
            private readonly int _groundFrom;
            private readonly int _groundTo;
            private Mesh _flat;
            private Mesh _ground;

            /// <summary>
            /// <paramref name="inner"/> is the outline of the flat, point for point with
            /// <paramref name="outer"/>. Sides from <paramref name="groundFrom"/> up to
            /// <paramref name="groundTo"/> are ground faces, the others belong to the flat.
            /// </summary>
            public Forged(string name, Vector2[] outer, Vector2[] inner, int groundFrom, int groundTo)
            {
                _name = name;
                _outer = outer;
                _inner = inner;
                _groundFrom = groundFrom;
                _groundTo = groundTo;
            }

            public Mesh Flat => _flat != null ? _flat : _flat = Cut(true);

            public Mesh Ground => _ground != null ? _ground : _ground = Cut(false);

            private Mesh Cut(bool flat)
            {
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var triangles = new List<int>();
                int n = _outer.Length;
                var centre = Vector2.zero;
                for (int i = 0; i < n; i++) centre += _inner[i] / n;
                for (int face = -1; face <= 1; face += 2)
                {
                    float z = face * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        int next = (i + 1) % n;
                        if (flat) Side(vertices, normals, triangles, new Vector3(0, 0, face), At(centre, z), At(_inner[i], z), At(_inner[next], z));
                        if (flat == (i >= _groundFrom && i < _groundTo)) continue;
                        var edge = _outer[next] - _outer[i];
                        var outward = new Vector3(edge.y, -edge.x, face * 0.01f);
                        if (Vector2.Dot(outward, (_outer[i] + _outer[next]) * 0.5f - centre) < 0f) outward = new Vector3(-edge.y, edge.x, face * 0.01f);
                        Side(vertices, normals, triangles, outward, At(_outer[i], 0f), At(_outer[next], 0f), At(_inner[next], z), At(_inner[i], z));
                    }
                }

                var mesh = new Mesh { name = _name + (flat ? "Flat" : "Ground") };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            private static Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);

            /// <summary>One flat-shaded facet, wound to be seen from the side <paramref name="facing"/> points to.</summary>
            private static void Side(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, Vector3 facing, params Vector3[] corners)
            {
                var normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
                bool turned = Vector3.Dot(normal, facing) < 0f;
                if (turned) normal = -normal;
                int start = vertices.Count;
                for (int i = 0; i < corners.Length; i++)
                {
                    vertices.Add(corners[i]);
                    normals.Add(normal);
                }

                for (int i = 2; i < corners.Length; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + (turned ? i : i - 1));
                    triangles.Add(start + (turned ? i - 1 : i));
                }
            }
        }

        /// <summary>A straight blade pointing up +Y: broad to the last quarter, then a point.</summary>
        private static readonly Forged Blade = new Forged("GD_GearBlade", new[]
        {
            new Vector2(0.44f, -0.5f), new Vector2(0.5f, 0.2f), new Vector2(0f, 0.5f), new Vector2(-0.5f, 0.2f), new Vector2(-0.44f, -0.5f),
        }, new[]
        {
            new Vector2(0.2f, -0.5f), new Vector2(0.23f, 0.15f), new Vector2(0f, 0.34f), new Vector2(-0.23f, 0.15f), new Vector2(-0.2f, -0.5f),
        }, 0, 4);

        /// <summary>A leaf: narrow at the socket, widest a third of the way up, a long point.</summary>
        private static readonly Forged LeafBlade = new Forged("GD_GearLeaf", new[]
        {
            new Vector2(0.2f, -0.5f), new Vector2(0.5f, -0.18f), new Vector2(0.34f, 0.18f), new Vector2(0f, 0.5f),
            new Vector2(-0.34f, 0.18f), new Vector2(-0.5f, -0.18f), new Vector2(-0.2f, -0.5f),
        }, new[]
        {
            new Vector2(0.09f, -0.5f), new Vector2(0.21f, -0.17f), new Vector2(0.14f, 0.1f), new Vector2(0f, 0.3f),
            new Vector2(-0.14f, 0.1f), new Vector2(-0.21f, -0.17f), new Vector2(-0.09f, -0.5f),
        }, 0, 6);

        /// <summary>An axe bit: a narrow neck at the socket below, two horns and a curved, ground edge above.</summary>
        private static readonly Forged Bit = new Forged("GD_GearBit", new[]
        {
            new Vector2(0.19f, -0.5f), new Vector2(0.2f, -0.2f), new Vector2(0.5f, 0.2f), new Vector2(0.4f, 0.36f), new Vector2(0.2f, 0.47f),
            new Vector2(-0.2f, 0.47f), new Vector2(-0.4f, 0.36f), new Vector2(-0.5f, 0.2f), new Vector2(-0.2f, -0.2f), new Vector2(-0.19f, -0.5f),
        }, new[]
        {
            new Vector2(0.17f, -0.5f), new Vector2(0.18f, -0.18f), new Vector2(0.36f, 0.06f), new Vector2(0.28f, 0.16f), new Vector2(0.13f, 0.22f),
            new Vector2(-0.13f, 0.22f), new Vector2(-0.28f, 0.16f), new Vector2(-0.36f, 0.06f), new Vector2(-0.18f, -0.18f), new Vector2(-0.17f, -0.5f),
        }, 2, 7);

        /// <summary>What is left of a snapped blade: ground sides, a jagged break above.</summary>
        private static readonly Forged Stub = new Forged("GD_GearStub", new[]
        {
            new Vector2(0.46f, -0.5f), new Vector2(0.5f, 0.08f), new Vector2(0.2f, 0.3f), new Vector2(0.06f, 0.1f),
            new Vector2(-0.24f, 0.5f), new Vector2(-0.5f, 0.24f), new Vector2(-0.46f, -0.5f),
        }, new[]
        {
            new Vector2(0.2f, -0.5f), new Vector2(0.22f, 0.02f), new Vector2(0.17f, 0.24f), new Vector2(0.05f, 0.05f),
            new Vector2(-0.21f, 0.4f), new Vector2(-0.23f, 0.16f), new Vector2(-0.2f, -0.5f),
        }, 0, 6);

        /// <summary>A square plate with every corner and edge taken off: hammer faces, sockets and guards.</summary>
        private static readonly Forged Cast = new Forged("GD_GearPlate", new[]
        {
            new Vector2(0.5f, -0.34f), new Vector2(0.5f, 0.34f), new Vector2(0.34f, 0.5f), new Vector2(-0.34f, 0.5f),
            new Vector2(-0.5f, 0.34f), new Vector2(-0.5f, -0.34f), new Vector2(-0.34f, -0.5f), new Vector2(0.34f, -0.5f),
        }, new[]
        {
            new Vector2(0.38f, -0.26f), new Vector2(0.38f, 0.26f), new Vector2(0.26f, 0.38f), new Vector2(-0.26f, 0.38f),
            new Vector2(-0.38f, 0.26f), new Vector2(-0.38f, -0.26f), new Vector2(-0.26f, -0.38f), new Vector2(0.26f, -0.38f),
        }, 0, 8);

        /// <summary>An eight-sided bar with bevelled ends: hafts' collars and wound grips.</summary>
        private static Mesh CollarMesh => ShapeMeshes.Lathe("GD_GearCollar", new[]
        {
            new Vector2(0.4f, -0.5f), new Vector2(0.5f, -0.28f), new Vector2(0.5f, 0.28f), new Vector2(0.4f, 0.5f),
        }, 8, true);

        /// <summary>A grip wound with cord: four swells along an eight-sided bar.</summary>
        private static Mesh WrapMesh => ShapeMeshes.Lathe("GD_GearWrap", new[]
        {
            new Vector2(0.4f, -0.5f), new Vector2(0.5f, -0.38f), new Vector2(0.4f, -0.25f), new Vector2(0.5f, -0.12f), new Vector2(0.4f, 0f),
            new Vector2(0.5f, 0.12f), new Vector2(0.4f, 0.25f), new Vector2(0.5f, 0.38f), new Vector2(0.4f, 0.5f),
        }, 8, true);

        /// <summary>A cut stone or a cast knob: the same eight facets above and below.</summary>
        private static Mesh KnobMesh => ShapeMeshes.Lathe("GD_GearKnob", new[]
        {
            new Vector2(0.2f, -0.5f), new Vector2(0.5f, -0.16f), new Vector2(0.5f, 0.16f), new Vector2(0.2f, 0.5f),
        }, 8, true);

        /// <summary>A four-sided spike on a square foot.</summary>
        private static Mesh SpikeMesh => ShapeMeshes.Lathe("GD_GearSpike", new[]
        {
            new Vector2(0.4f, -0.5f), new Vector2(0.5f, -0.3f), new Vector2(0f, 0.5f),
        }, 4, true);

        // Worked steel, crypt iron and pale brass for the weapons: the flat a middle tone and the ground edge light,
        // so a blade has a shape in the brightest room and only the glow of its trim is the lightest thing on it.
        private static readonly Color[] Flat = { Palette.Hex(0x7F7896), Palette.Hex(0x5C617C), Palette.Hex(0xB49650) };
        private static readonly Color[] Ground = { Palette.Hex(0xE6E0F0), Palette.Hex(0xB9C1D8), Palette.Hex(0xF6E2A4) };
        private static readonly Color[] Under = { Palette.Hex(0x4B455C), Palette.Hex(0x363A50), Palette.Hex(0x70582C) };

        /// <summary>Turns a slab so its outline's +Y runs out along +X and its flat lies across the weapon.</summary>
        private static readonly Vector3 OutX = GearBuild.Face(Vector3.up, Vector3.right);

        private static void Weapon(GearBuild b)
        {
            var fit = b.Fit;
            var p = fit.Weapon;
            if (p == null) return;
            // A worn weapon keeps its own shape; it is only a little longer in a long-armed class's hand.
            float size = Mathf.Clamp(fit.Reach / 1.05f, 0.84f, 1.06f);
            bool dagger = b.Look.Key == "dagger";
            if (fit.Prop)
            {
                b.Mount(Vector3.zero);
            }
            else if (fit.DownGrip)
            {
                // The brute and the alchemist rest the class weapon's end on the floor: a longer one is held further up its haft,
                // and a dagger, too short to show past the leg, is turned out from it.
                b.Mount(V(0, 0, Mathf.Min(0f, fit.Reach - Length(b.Look) * size)), new Vector3(0, dagger ? DaggerTurn : 0f, 0), size);
            }
            else
            {
                // Held forward the fight camera sees a weapon end on, so a worn one is carried point up, at the ready.
                b.Mount(Vector3.zero, new Vector3(-ReadyTilt, dagger ? DaggerTurn : ReadyTurn, 0), size);
            }

            float tip;
            switch (b.Look.Key)
            {
                case "axe": tip = Axe(b, p); break;
                case "spear": tip = Spear(b, p); break;
                case "dagger": tip = Dagger(b, p); break;
                case "hammer": tip = Hammer(b, p); break;
                case "whip": tip = Whip(b, p); break;
                default: tip = Sword(b, p); break;
            }

            if (b.Look.Key != "whip")
            {
                b.Tip = b.P(0, 0, tip);
                b.Spark = b.P(0, 0, tip * 0.55f);
            }

            b.HasWeapon = true;
            b.Middle(p, V(0, 0, tip * 0.5f));
        }

        /// <summary>How far a worn weapon is tipped up from the line the class weapon is held along.</summary>
        private const float ReadyTilt = 28f;

        /// <summary>How far it is turned out from the body, so a heavy head does not sit in front of the face.</summary>
        private const float ReadyTurn = 18f;

        /// <summary>A dagger is short enough to vanish behind the arm that holds it, so it is held well out to the side.</summary>
        private const float DaggerTurn = 52f;

        /// <summary>How far each weapon reaches past the hand, before it is sized to the class.</summary>
        private static float Length(GearLook look)
        {
            switch (look.Key)
            {
                case "axe": return 0.92f;
                case "spear": return look.Broken ? 1.31f : 1.71f;
                case "dagger": return look.Broken ? 0.31f : 0.49f;
                case "hammer": return 1.02f;
                case "whip": return 1.08f;
                default: return look.Broken ? 0.59f : 1.07f;
            }
        }

        private static float TrimGlow(GearBuild b) => b.Glow;

        /// <summary>
        /// Rarity climbs a weapon. The parts are the same on every one, but the
        /// trim takes one more of them each step: the pommel on a Common, then
        /// the collar, the guard and fittings, the stone, and on a Legendary
        /// the inlay down the blade. So it is told by how far up the trim
        /// reaches, not by its colour alone.
        /// </summary>
        private static bool Trimmed(GearBuild b, GearRarity from) => b.Look.Rarity >= from;

        private static Color TrimOr(GearBuild b, GearRarity from, Color plain) => Trimmed(b, from) ? b.Trim : plain;

        private static float GlowOr(GearBuild b, GearRarity from, float strength = 1f) => Trimmed(b, from) ? TrimGlow(b) * strength : 0f;

        /// <summary>Both halves of a forged piece: the darker flat and the light ground edge.</summary>
        private static void Forge(GearBuild b, Transform p, Forged piece, Vector3 at, Vector3 size, Color flat, Color ground, Vector3 euler, float shine = 0f)
        {
            b.Shape(p, piece.Flat, at, size, flat, euler);
            b.Shape(p, piece.Ground, at, size, ground, euler, shine);
        }

        /// <summary>A wound grip from behind the fist to in front of it, with a cast pommel in the rarity's colour.</summary>
        private static void Grip(GearBuild b, Transform p, int tone, float back, float front, float thick, float pommel)
        {
            float mid = (front + back) * 0.5f;
            b.Shape(p, WrapMesh, V(0, 0, mid), V(thick, front - back, thick), HideDark[tone], AlongZ);
            b.Shape(p, KnobMesh, V(0, 0, back - pommel * 0.36f), V(pommel, pommel * 0.9f, pommel), b.Trim, AlongZ, TrimGlow(b));
        }

        /// <summary>A band around a haft.</summary>
        private static void Collar(GearBuild b, Transform p, float z, float across, float length, Color c, float glow = 0f) =>
            b.Shape(p, CollarMesh, V(0, 0, z), V(across, length, across), c, AlongZ, glow);

        /// <summary>The stone of a weapon, cut to show on both flats: dull metal until an Epic sets a lit one.</summary>
        private static void Stone(GearBuild b, Transform p, Vector3 at, float across, float deep, int tone) =>
            b.Shape(p, KnobMesh, at, V(across, deep, across), TrimOr(b, GearRarity.Epic, Under[tone]), default, GlowOr(b, GearRarity.Epic, 1.7f));

        /// <summary>
        /// The groove down a blade, in two lengths: the one at the root is lit
        /// on an Epic already, the long one only on a Legendary.
        /// </summary>
        private static void Inlay(GearBuild b, Transform p, float from, float length, float across, float deep, int tone)
        {
            float root = length * 0.3f;
            b.Box(p, V(0, 0, from + root * 0.5f), V(across, deep, root), TrimOr(b, GearRarity.Epic, Under[tone]), default, GlowOr(b, GearRarity.Epic, 1.4f));
            b.Box(p, V(0, 0, from + root + (length - root) * 0.5f + 0.012f), V(across, deep, length - root), TrimOr(b, GearRarity.Legendary, Under[tone]), default,
                GlowOr(b, GearRarity.Legendary, 1.5f));
        }

        // A broad bevelled blade with a fuller, a swept cross-guard with cast ends, a heavy pommel.
        private static float Sword(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float length = broken ? 0.46f : 0.94f;
            float tip = 0.13f + length;
            Grip(b, p, t, -0.11f, 0.07f, 0.075f, 0.13f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(p, V(0.135f * s, 0, 0.105f), V(0.21f, 0.075f, 0.075f), TrimOr(b, GearRarity.Rare, Fitting[t]), new Vector3(0, -10f * s, 0), GlowOr(b, GearRarity.Rare, 0.7f));
                b.Shape(p, KnobMesh, V(0.24f * s, 0, 0.13f), V(0.11f, 0.11f, 0.11f), Fitting[t], AlongZ);
            }

            Forge(b, p, Cast, V(0, 0, 0.11f), V(0.16f, 0.13f, 0.11f), TrimOr(b, GearRarity.Uncommon, Under[t]), Fitting[t], AlongZ);
            Stone(b, p, V(0, 0, 0.11f), 0.085f, 0.15f, t);

            Forge(b, p, broken ? Stub : Blade, V(0, 0, 0.13f + length * 0.5f), V(0.215f, length, 0.075f), Flat[t], Ground[t], AlongZ, 0.05f);
            Inlay(b, p, 0.17f, broken ? 0.2f : 0.56f, 0.056f, 0.086f, t);
            if (broken) b.Crack(p, V(0, 0.047f, 0.13f + length * 0.42f), 0.2f, AlongZ);
            b.Glint(p, V(0, 0, 0.13f + length * 0.3f), 0.05f);
            b.Glint(p, V(0, 0, 0.13f + length * 0.85f), 0.05f);
            return tip;
        }

        // A stout haft and one wide horned bit out to the side, its curved edge ground bright, a spike behind it.
        private static float Axe(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            const float head = 0.74f;
            b.Can(p, V(0, 0, 0.36f), V(0.078f, 0.52f, 0.078f), Wood, AlongZ);
            Grip(b, p, t, -0.13f, 0.12f, 0.11f, 0.135f);

            b.Shape(p, Cast.Flat, V(0, 0, head), V(0.17f, 0.28f, 0.15f), Under[t], AlongZ);
            b.Shape(p, Cast.Ground, V(0, 0, head), V(0.17f, 0.28f, 0.15f), Flat[t], AlongZ);
            Forge(b, p, Bit, V(0.29f, 0, head), V(0.7f, 0.46f, 0.1f), Flat[t], Ground[t], OutX, 0.06f);
            b.Shape(p, SpikeMesh, V(-0.15f, 0, head), V(0.13f, 0.19f, 0.13f), Flat[t], new Vector3(0, 0, 90));
            Stone(b, p, V(0, 0, head), 0.1f, 0.18f, t);
            // The inlay across the cheek, and the bands that hold the head.
            b.Shape(p, ShapeMeshes.Wedge, V(0.215f, 0, head), V(0.17f, 0.17f, 0.112f), TrimOr(b, GearRarity.Legendary, Under[t]), OutX, GlowOr(b, GearRarity.Legendary, 1.5f));
            Collar(b, p, head - 0.19f, 0.125f, 0.07f, TrimOr(b, GearRarity.Uncommon, Fitting[t]), GlowOr(b, GearRarity.Uncommon));
            Collar(b, p, head + 0.16f, 0.115f, 0.06f, TrimOr(b, GearRarity.Rare, Fitting[t]), GlowOr(b, GearRarity.Rare));
            if (broken)
            {
                // A bite out of the edge.
                b.Shape(p, SpikeMesh, V(0.45f, 0, head + 0.07f), V(0.17f, 0.2f, 0.14f), Palette.Night, new Vector3(0, 0, 90));
                b.Crack(p, V(0.25f, 0.06f, head - 0.05f), 0.26f, AlongZ);
            }

            b.Glint(p, V(0.42f, 0, head), 0.1f);
            b.Glint(p, V(0.1f, 0, head), 0.06f);
            return head + 0.18f;
        }

        // A long shaft and a broad leaf-shaped head over two swept lugs; a ribbon in the rarity's colour under it.
        private static float Spear(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float neck = broken ? 1.0f : 1.18f;
            b.Can(p, V(0, 0, (neck - 0.42f) * 0.5f), V(0.062f, (neck + 0.42f) * 0.5f, 0.062f), Wood, AlongZ);
            b.Shape(p, SpikeMesh, V(0, 0, -0.47f), V(0.1f, 0.16f, 0.1f), Flat[t], new Vector3(-90, 0, 0));
            b.Shape(p, WrapMesh, V(0, 0, 0), V(0.085f, 0.24f, 0.085f), HideDark[t], AlongZ);

            Collar(b, p, neck, 0.115f, 0.11f, TrimOr(b, GearRarity.Uncommon, Fitting[t]), GlowOr(b, GearRarity.Uncommon));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Shape(p, SpikeMesh, V(0.115f * s, 0, neck + 0.05f), V(0.08f, 0.2f, 0.08f), TrimOr(b, GearRarity.Rare, Fitting[t]),
                    GearBuild.Face(Vector3.up, V(s, 0, 0.55f)), GlowOr(b, GearRarity.Rare));
            }

            float length = broken ? 0.28f : 0.5f;
            Forge(b, p, broken ? Stub : LeafBlade, V(0, 0, neck + 0.03f + length * 0.5f), V(broken ? 0.25f : 0.31f, length, 0.1f), Flat[t], Ground[t], AlongZ, 0.05f);
            Inlay(b, p, neck + 0.06f, length * 0.52f, 0.044f, 0.111f, t);
            Stone(b, p, V(0, 0, neck), 0.075f, 0.14f, t);

            // The ribbon tied under the lugs, hanging to one side; a broken spear has lost half of it.
            Collar(b, p, neck - 0.1f, 0.095f, 0.05f, b.Trim, TrimGlow(b));
            b.Box(p, V(0.09f, 0, neck - 0.18f), V(0.11f, 0.024f, 0.2f), b.Trim, new Vector3(0, -24, 0), TrimGlow(b));
            if (broken) b.Crack(p, V(0, 0.058f, neck + 0.12f), 0.16f, AlongZ);
            else b.Box(p, V(0.15f, 0, neck - 0.31f), V(0.08f, 0.024f, 0.13f), b.Trim, new Vector3(0, -32, 0), TrimGlow(b));
            b.Glint(p, V(0, 0, neck + 0.28f), 0.07f);
            b.Glint(p, V(0, 0, neck + 0.45f), 0.03f);
            return neck + 0.03f + length;
        }

        // Short and wide, quillons bent toward the point and a ring for a pommel: half a sword's reach.
        private static float Dagger(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            float length = broken ? 0.2f : 0.38f;
            b.Shape(p, WrapMesh, V(0, 0, -0.01f), V(0.07f, 0.15f, 0.07f), HideDark[t], AlongZ);
            b.Ring(p, V(0, 0, -0.145f), V(0.14f, 0.4f, 0.14f), b.Trim, default, TrimGlow(b));
            Forge(b, p, Cast, V(0, 0, 0.085f), V(0.2f, 0.09f, 0.09f), TrimOr(b, GearRarity.Uncommon, Under[t]), Fitting[t], AlongZ);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Shape(p, SpikeMesh, V(0.125f * s, 0, 0.115f), V(0.075f, 0.15f, 0.075f), TrimOr(b, GearRarity.Rare, Fitting[t]),
                    GearBuild.Face(Vector3.up, V(s, 0, 1.1f)), GlowOr(b, GearRarity.Rare));
            }

            Stone(b, p, V(0, 0, 0.085f), 0.07f, 0.12f, t);
            Forge(b, p, broken ? Stub : LeafBlade, V(0, 0, 0.11f + length * 0.5f), V(broken ? 0.17f : 0.22f, length, 0.075f), Flat[t], Ground[t], AlongZ, 0.05f);
            Inlay(b, p, 0.13f, length * 0.48f, 0.042f, 0.086f, t);
            if (broken) b.Crack(p, V(0, 0.046f, 0.11f + length * 0.5f), 0.14f, AlongZ);
            b.Glint(p, V(0, 0, 0.11f + length * 0.6f), 0.04f);
            return 0.11f + length;
        }

        // A block of a head across the haft with two chamfered striking faces, banded in the middle.
        private static float Hammer(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            const float head = 0.76f;
            b.Can(p, V(0, 0, 0.33f), V(0.082f, 0.5f, 0.082f), Wood, AlongZ);
            Grip(b, p, t, -0.14f, 0.16f, 0.118f, 0.145f);

            b.Box(p, V(0, 0, head), V(0.46f, 0.22f, 0.25f), Under[t]);
            for (int s = -1; s <= 1; s += 2)
            {
                if (broken && s > 0)
                {
                    // One face has broken away.
                    b.Shape(p, Cast.Flat, V(0.235f, 0.02f, head + 0.02f), V(0.2f, 0.17f, 0.08f), Palette.Night, new Vector3(0, 90, 14));
                    continue;
                }

                Forge(b, p, Cast, V(0.27f * s, 0, head), V(0.35f, 0.31f, 0.17f), Ground[t], Flat[t], new Vector3(0, 90, 0), 0f);
                // The inlay, a bar on each side of the band.
                b.Box(p, V(0.115f * s, 0, head), V(0.04f, 0.232f, 0.262f), TrimOr(b, GearRarity.Legendary, Flat[t]), default, GlowOr(b, GearRarity.Legendary, 1.5f));
            }

            b.Box(p, V(0, 0, head), V(0.11f, 0.26f, 0.29f), TrimOr(b, GearRarity.Uncommon, Fitting[t]), default, GlowOr(b, GearRarity.Uncommon));
            Stone(b, p, V(0, 0, head), 0.12f, 0.31f, t);
            b.Shape(p, SpikeMesh, V(0, 0, head + 0.2f), V(0.15f, 0.14f, 0.15f), TrimOr(b, GearRarity.Rare, Fitting[t]), AlongZ, GlowOr(b, GearRarity.Rare));
            Collar(b, p, head - 0.18f, 0.12f, 0.06f, Fitting[t]);
            if (broken) b.Crack(p, V(-0.12f, 0.135f, head), 0.24f, AlongZ);
            b.Glint(p, V(0.28f, 0, head), 0.08f);
            b.Glint(p, V(-0.28f, 0, head), 0.08f);
            return head + 0.26f;
        }

        // A stiff handle and a lash that runs out, bends and curls back on itself, a barb at its end.
        private static float Whip(GearBuild b, Transform p)
        {
            int t = b.Look.Tone;
            bool broken = b.Look.Broken;
            Grip(b, p, t, -0.11f, 0.11f, 0.09f, 0.125f);
            Collar(b, p, 0.13f, 0.125f, 0.06f, TrimOr(b, GearRarity.Uncommon, Fitting[t]), GlowOr(b, GearRarity.Uncommon));

            int count = broken ? 6 : LashPath.Length;
            for (int i = 1; i < count; i++)
            {
                float thick = Mathf.Lerp(0.092f, 0.046f, (i - 1f) / (LashPath.Length - 2f));
                b.Rod(p, LashPath[i - 1], LashPath[i], new Vector2(thick, thick), i % 2 == 0 ? Hide[t] : HideLight[t]);
            }

            // Bands along the lash: the two nearest the hand first, then the one in the bend, then the last before the barb.
            for (int i = 1; i < count - 1; i += 2)
            {
                var from = i < 5 ? GearRarity.Rare : i < 7 ? GearRarity.Epic : GearRarity.Legendary;
                float thick = Mathf.Lerp(0.122f, 0.078f, i / (LashPath.Length - 2f));
                b.Shape(p, CollarMesh, LashPath[i], V(thick, 0.055f, thick), TrimOr(b, from, HideDark[t]),
                    GearBuild.Face(Vector3.up, LashPath[i + 1] - LashPath[i - 1]), GlowOr(b, from, 1.3f));
            }

            var end = LashPath[count - 1];
            if (broken)
            {
                b.Shape(p, SpikeMesh, end + V(0.0f, 0, 0.02f), V(0.05f, 0.1f, 0.05f), HideDark[t], new Vector3(70, -40, 0));
            }
            else
            {
                b.Shape(p, ShapeMeshes.Shard, end + V(0.03f, 0, -0.05f), V(0.095f, 0.19f, 0.095f), b.Trim, new Vector3(-120, 30, 0), 0.25f + TrimGlow(b));
                b.Glint(p, end, 0.05f);
                b.Glint(p, LashPath[4], 0.04f);
            }

            b.Tip = b.P(end);
            b.Spark = b.P(LashPath[4]);
            return end.z;
        }

        /// <summary>The lash, as points across the weapon's flat: out, a bend to one side, a curl back at the end.</summary>
        private static readonly Vector3[] LashPath =
        {
            new Vector3(0f, 0, 0.13f), new Vector3(0.06f, 0, 0.3f), new Vector3(0.16f, 0, 0.45f), new Vector3(0.23f, 0, 0.62f),
            new Vector3(0.21f, 0, 0.8f), new Vector3(0.11f, 0, 0.95f), new Vector3(-0.03f, 0, 1.05f), new Vector3(-0.17f, 0, 1.08f),
            new Vector3(-0.28f, 0, 1.01f), new Vector3(-0.31f, 0, 0.89f), new Vector3(-0.24f, 0, 0.8f),
        };
    }
}
