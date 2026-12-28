using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    internal static partial class HeroGearForge
    {
        private static Mesh _scale;

        /// <summary>One flat scale: square above, a point below. Helms and boots are cut from it too.</summary>
        private static Mesh ScaleMesh => _scale != null ? _scale : _scale = ShapeMeshes.Slab("GD_GearScale", new[]
        {
            new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.08f), new Vector2(0f, -0.5f), new Vector2(-0.5f, -0.08f),
        });

        /// <summary>
        /// The surfaces that make the five armors five materials: cut facets
        /// for plate, open rings for mail, ridged points for scale, deep folds
        /// for cloth and smooth domes for leather. Each is one unit across and
        /// one tall, the same on both sides of its YZ plane, and made once.
        /// </summary>
        private static class ArmorShapes
        {
            private static Mesh _shellRings;
            private static Mesh _drapeRings;
            private static Mesh _skirtRings;
            private static Mesh _sleeveRings;
            private static Mesh _robeSkirt;
            private static Mesh _robeHem;
            private static Mesh _capelet;
            private static Mesh _capeletHem;
            private static Mesh _bellSleeve;
            private static Mesh _bellHem;
            private static Mesh _point;

            /// <summary>A skirt: narrow at the waist, straight to the hem.</summary>
            public static Mesh Skirt => ShapeMeshes.Lathe("GD_ArmorSkirt", SkirtLine, 16, false);

            private static readonly Vector2[] SkirtLine = { new Vector2(0.5f, -0.5f), new Vector2(0.44f, 0f), new Vector2(0.36f, 0.5f) };

            /// <summary>A mantle from the neck over both shoulders, falling steeply at its edge.</summary>
            public static Mesh Drape => ShapeMeshes.Lathe("GD_ArmorDrape", DrapeLine, 18, false);

            private static readonly Vector2[] DrapeLine =
            {
                new Vector2(0.5f, -0.5f), new Vector2(0.49f, -0.28f), new Vector2(0.45f, 0f), new Vector2(0.36f, 0.24f),
                new Vector2(0.23f, 0.42f), new Vector2(0.15f, 0.5f),
            };

            /// <summary>A hoop of flat metal with rolled edges.</summary>
            public static Mesh Band => ShapeMeshes.Lathe("GD_ArmorBand", new[]
            {
                new Vector2(0.48f, -0.5f), new Vector2(0.5f, -0.25f), new Vector2(0.5f, 0.25f), new Vector2(0.48f, 0.5f),
            }, 16, false);

            /// <summary>A breastplate: cut flat in twelve sides, widest across the chest, drawn in at the waist and the neck.</summary>
            public static Mesh Cuirass => ShapeMeshes.Lathe("GD_ArmorCuirass", new[]
            {
                new Vector2(0.37f, -0.5f), new Vector2(0.455f, -0.22f), new Vector2(0.5f, 0.06f), new Vector2(0.47f, 0.26f),
                new Vector2(0.36f, 0.42f), new Vector2(0.24f, 0.5f),
            }, 12, true);

            /// <summary>A pauldron's cop: a cut dome with a rolled lip below.</summary>
            public static Mesh Cop => ShapeMeshes.Lathe("GD_ArmorCop", new[]
            {
                new Vector2(0.45f, -0.5f), new Vector2(0.5f, -0.4f), new Vector2(0.47f, -0.24f), new Vector2(0.42f, 0.1f),
                new Vector2(0.27f, 0.36f), new Vector2(0.08f, 0.5f),
            }, 10, true);

            /// <summary>One lame of a pauldron or a sleeve: a cut hoop, wider below.</summary>
            public static Mesh Lame => ShapeMeshes.Lathe("GD_ArmorLame", new[]
            {
                new Vector2(0.46f, -0.5f), new Vector2(0.5f, -0.38f), new Vector2(0.43f, 0.5f),
            }, 10, true);

            /// <summary>The skirt of a plate armor: three lames, each lip standing out over the next.</summary>
            public static Mesh Fauld => ShapeMeshes.Lathe("GD_ArmorFauld", new[]
            {
                new Vector2(0.48f, -0.5f), new Vector2(0.5f, -0.45f), new Vector2(0.445f, -0.15f),
                new Vector2(0.475f, -0.15f), new Vector2(0.475f, -0.1f), new Vector2(0.405f, 0.2f),
                new Vector2(0.44f, 0.2f), new Vector2(0.44f, 0.25f), new Vector2(0.385f, 0.5f),
            }, 12, true);

            /// <summary>A leather cap for a shoulder: a smooth dome with a turned-out brim.</summary>
            public static Mesh Cap => ShapeMeshes.Lathe("GD_ArmorCap", new[]
            {
                new Vector2(0.48f, -0.5f), new Vector2(0.5f, -0.4f), new Vector2(0.45f, -0.22f), new Vector2(0.41f, 0.08f),
                new Vector2(0.28f, 0.34f), new Vector2(0.1f, 0.48f), new Vector2(0f, 0.5f),
            }, 14, false);

            /// <summary>A raised half disc on edge: the ridge over a cop.</summary>
            public static Mesh Ridge => ShapeMeshes.Slab("GD_ArmorRidge", new[]
            {
                new Vector2(-0.5f, -0.5f), new Vector2(-0.45f, -0.05f), new Vector2(-0.29f, 0.33f), new Vector2(0f, 0.5f),
                new Vector2(0.29f, 0.33f), new Vector2(0.45f, -0.05f), new Vector2(0.5f, -0.5f),
            });

            /// <summary>A strip of leather with its lower corners cut.</summary>
            public static Mesh Tab => ShapeMeshes.Slab("GD_ArmorTab", new[]
            {
                new Vector2(-0.46f, 0.5f), new Vector2(0.46f, 0.5f), new Vector2(0.5f, -0.34f), new Vector2(0.3f, -0.5f),
                new Vector2(-0.3f, -0.5f), new Vector2(-0.5f, -0.34f),
            });

            /// <summary>
            /// One scale or one tasset: square above, a point below and a ridge
            /// down the middle, so half of it is always in the light.
            /// </summary>
            public static Mesh Point => _point != null ? _point : _point = MakePoint();

            public static Mesh ShellRings => _shellRings != null ? _shellRings : _shellRings = Rings("GD_ArmorShellRings", new[]
            {
                new Vector2(0.415f, -0.5f), new Vector2(0.478f, -0.2f), new Vector2(0.5f, 0.12f), new Vector2(0.49f, 0.5f),
            }, 16, 4, 1f);

            public static Mesh DrapeRings => _drapeRings != null ? _drapeRings : _drapeRings = Rings("GD_ArmorDrapeRings", DrapeLine, 20, 5, 0.8f);

            public static Mesh SkirtRings => _skirtRings != null ? _skirtRings : _skirtRings = Rings("GD_ArmorSkirtRings", SkirtLine, 18, 4, 1f);

            public static Mesh SleeveRings => _sleeveRings != null ? _sleeveRings : _sleeveRings = Rings("GD_ArmorSleeveRings", new[]
            {
                new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f),
            }, 8, 3, 1f);

            /// <summary>A robe's skirt: gathered at the waist, falling in twelve folds to a wide hem, over the pleats of the alchemist's own.</summary>
            public static Mesh RobeSkirt => _robeSkirt != null ? _robeSkirt : _robeSkirt = Folds("GD_ArmorRobe", new[]
            {
                new Vector3(0.485f, -0.5f, 0.075f), new Vector3(0.44f, -0.3f, 0.07f), new Vector3(0.385f, 0f, 0.055f),
                new Vector3(0.325f, 0.3f, 0.03f), new Vector3(0.29f, 0.5f, 0.01f),
            }, 12, true);

            /// <summary>The border along that hem, following its folds.</summary>
            public static Mesh RobeHem => _robeHem != null ? _robeHem : _robeHem = Folds("GD_ArmorRobeHem", new[]
            {
                new Vector3(0.485f, -0.5f, 0.075f), new Vector3(0.5f, -0.3f, 0.075f), new Vector3(0.496f, 0.3f, 0.075f), new Vector3(0.476f, 0.5f, 0.075f),
            }, 12, true);

            /// <summary>A short cape over both shoulders, in soft folds.</summary>
            public static Mesh Capelet => _capelet != null ? _capelet : _capelet = Folds("GD_ArmorCapelet", new[]
            {
                new Vector3(0.485f, -0.5f, 0.05f), new Vector3(0.472f, -0.2f, 0.045f), new Vector3(0.42f, 0.1f, 0.03f),
                new Vector3(0.31f, 0.33f, 0.015f), new Vector3(0.18f, 0.5f, 0f),
            }, 12);

            public static Mesh CapeletHem => _capeletHem != null ? _capeletHem : _capeletHem = Folds("GD_ArmorCapeletHem", new[]
            {
                new Vector3(0.485f, -0.5f, 0.05f), new Vector3(0.5f, -0.25f, 0.05f), new Vector3(0.498f, 0.25f, 0.05f), new Vector3(0.48f, 0.5f, 0.05f),
            }, 12);

            /// <summary>A bell sleeve: close at the shoulder, wide and folded at the wrist.</summary>
            public static Mesh BellSleeve => _bellSleeve != null ? _bellSleeve : _bellSleeve = Folds("GD_ArmorBell", new[]
            {
                new Vector3(0.485f, -0.5f, 0.07f), new Vector3(0.4f, -0.22f, 0.06f), new Vector3(0.31f, 0.1f, 0.03f), new Vector3(0.27f, 0.5f, 0f),
            }, 6);

            public static Mesh BellHem => _bellHem != null ? _bellHem : _bellHem = Folds("GD_ArmorBellHem", new[]
            {
                new Vector3(0.485f, -0.5f, 0.07f), new Vector3(0.5f, -0.25f, 0.07f), new Vector3(0.496f, 0.25f, 0.07f), new Vector3(0.47f, 0.5f, 0.07f),
            }, 6);

            /// <summary>Flat faces, each with its own corners and its own normal.</summary>
            private sealed class Faces
            {
                private readonly List<Vector3> _vertices = new List<Vector3>();
                private readonly List<Vector3> _normals = new List<Vector3>();
                private readonly List<int> _triangles = new List<int>();

                public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
                {
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    if (Vector3.Dot(n, outward) < 0f)
                    {
                        var swap = b;
                        b = d;
                        d = swap;
                        n = -n;
                    }

                    int first = _vertices.Count;
                    _vertices.Add(a);
                    _vertices.Add(b);
                    _vertices.Add(c);
                    _vertices.Add(d);
                    for (int i = 0; i < 4; i++) _normals.Add(n);
                    _triangles.Add(first);
                    _triangles.Add(first + 1);
                    _triangles.Add(first + 2);
                    _triangles.Add(first);
                    _triangles.Add(first + 2);
                    _triangles.Add(first + 3);
                }

                public Mesh Done(string name) => Finish(name, _vertices, _normals, _triangles);
            }

            private static Mesh Finish(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                if (normals != null) mesh.SetNormals(normals);
                mesh.SetTriangles(triangles, 0);
                if (normals == null) mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            private static float RadiusAt(Vector2[] line, float y)
            {
                if (y <= line[0].y) return line[0].x;
                for (int i = 1; i < line.Length; i++)
                {
                    if (y > line[i].y) continue;
                    return Mathf.Lerp(line[i - 1].x, line[i].x, Mathf.InverseLerp(line[i - 1].y, line[i].y, y));
                }

                return line[line.Length - 1].x;
            }

            /// <summary>
            /// A sheet of open links lying on a turned surface: rows of diamond
            /// rings, every other row half a link round, the dark lining showing
            /// through each. <paramref name="cover"/> is how much of the height
            /// they fill, measured from the hem.
            /// </summary>
            private static Mesh Rings(string name, Vector2[] line, int links, int rows, float cover)
            {
                var faces = new Faces();
                float half = cover / (rows + 1);
                float step = Mathf.PI * 2f / links;
                for (int row = 0; row < rows; row++)
                {
                    float y = -0.5f + half * (row + 1);
                    for (int i = 0; i < links; i++)
                    {
                        float a = (i + (row % 2) * 0.5f) * step;
                        var outward = new Vector3(Mathf.Sin(a), 0.15f, Mathf.Cos(a));
                        var outer = new Vector3[4];
                        var inner = new Vector3[4];
                        for (int c = 0; c < 4; c++)
                        {
                            float across = c == 0 ? -1f : c == 2 ? 1f : 0f;
                            float up = c == 1 ? 1f : c == 3 ? -1f : 0f;
                            outer[c] = OnLine(line, a + across * step * 0.5f, y + up * half, 0.004f);
                            inner[c] = OnLine(line, a + across * step * 0.22f, y + up * half * 0.42f, 0.032f);
                        }

                        for (int c = 0; c < 4; c++) faces.Quad(outer[c], outer[(c + 1) % 4], inner[(c + 1) % 4], inner[c], outward);
                    }
                }

                return faces.Done(name);
            }

            private static Vector3 OnLine(Vector2[] line, float angle, float y, float off)
            {
                float r = RadiusAt(line, y) + off;
                return new Vector3(Mathf.Sin(angle) * r, Mathf.Clamp(y, -0.5f, 0.5f), Mathf.Cos(angle) * r);
            }

            /// <summary>
            /// Cloth in folds: a profile of (radius, height, depth of the folds),
            /// bottom to top, turned round Y with round ridges and sharp valleys.
            /// </summary>
            private static Mesh Folds(string name, Vector3[] profile, int folds, bool pleats = false)
            {
                const int perFold = 4;
                int sides = folds * perFold;
                var vertices = new List<Vector3>();
                var colors = new List<Color>();
                var triangles = new List<int>();
                for (int r = 0; r < profile.Length; r++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * Mathf.PI * 2f / sides;
                        float wave = Mathf.Abs(pleats ? Mathf.Sin(folds * a * 0.5f) : Mathf.Cos(folds * a * 0.5f)) * 2f - 1f;
                        float radius = profile[r].x * (1f + profile[r].z * wave);
                        vertices.Add(new Vector3(Mathf.Sin(a) * radius, profile[r].y, Mathf.Cos(a) * radius));
                        colors.Add(SculptMeshes.Fold(wave * 0.5f + 0.5f, Mathf.Min(1f, profile[r].z * 14f)));
                    }
                }

                for (int r = 0; r < profile.Length - 1; r++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = r * sides + s;
                        int b = r * sides + (s + 1) % sides;
                        int c = b + sides;
                        int d = a + sides;
                        // Seen from outside: up the left side, across, down the right.
                        triangles.Add(a);
                        triangles.Add(c);
                        triangles.Add(d);
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(c);
                    }
                }

                var mesh = Finish(name, vertices, null, triangles);
                mesh.SetColors(colors);
                return mesh;
            }

            private static Mesh MakePoint()
            {
                var faces = new Faces();
                const float edge = -0.1f;
                var topLeft = new Vector3(-0.5f, 0.5f, edge);
                var topRight = new Vector3(0.5f, 0.5f, edge);
                var left = new Vector3(-0.5f, -0.1f, edge);
                var right = new Vector3(0.5f, -0.1f, edge);
                var top = new Vector3(0f, 0.5f, 0.5f);
                var tip = new Vector3(0f, -0.5f, 0.3f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var high = s < 0 ? topLeft : topRight;
                    var low = s < 0 ? left : right;
                    faces.Quad(high, low, tip, top, new Vector3(s * 0.3f, 0f, 1f));
                    // The thickness, seen along the sides and the point.
                    var back = new Vector3(0f, 0f, -0.5f - edge);
                    faces.Quad(high, low, low + back, high + back, new Vector3(s, 0f, 0f));
                    faces.Quad(low, tip, new Vector3(tip.x, tip.y, -0.5f), low + back, new Vector3(s, -1f, 0f));
                }

                faces.Quad(topLeft, topRight, topRight + new Vector3(0, 0, -0.4f), topLeft + new Vector3(0, 0, -0.4f), Vector3.up);
                faces.Quad(topLeft, top, topRight, topRight, Vector3.up);
                return faces.Done("GD_ArmorPoint");
            }
        }
    }
}
