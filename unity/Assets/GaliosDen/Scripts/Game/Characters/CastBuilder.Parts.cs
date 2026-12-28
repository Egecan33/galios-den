using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What the common enemies are put together from: hands with fingers,
    /// boots with soles, eyes with lids, torn hems, folded cloth, curved horns
    /// and tails. Everything is recorded on an <see cref="EnemyKit"/> and bakes
    /// into one mesh per moving part, as the newer enemies do. The meshes are
    /// built once, by name, with as few corners as a phone screen can tell.
    /// </summary>
    public sealed partial class CastBuilder
    {
        // ---------- One build ----------

        /// <summary>One common enemy while it is built: the rig, the shapes, the idle life and the pivots that bake into meshes of their own.</summary>
        private sealed class Figure
        {
            public CharacterRig Rig;
            public EnemyLife Life;
            public readonly EnemyKit Kit = new EnemyKit();
            public readonly HashSet<Transform> Moving = new HashSet<Transform>();

            public Transform Root => Rig.transform;

            /// <summary>A pivot that moves on its own.</summary>
            public Transform Part(Transform parent, string name, Vector3 at, Vector3 euler = default)
            {
                var t = Kit.Pivot(parent, name, at, euler);
                Moving.Add(t);
                return t;
            }

            /// <summary>A hanging part on a spring: capes, tails, scarves, lanterns.</summary>
            public Transform Hang(Transform parent, string name, Vector3 at, float amplitude, float frequency, float inertia, Vector3 euler = default)
            {
                var t = Part(parent, name, at, euler);
                Rig.AddSway(t, amplitude, frequency, inertia);
                return t;
            }
        }

        private Figure Begin(Transform parent, string name)
        {
            var rig = NewRig(parent, name, -1);
            // The wind-up goes up and out to the side: a raised arm behind the head tells the player nothing.
            rig.weaponRaised = new Vector3(-155, 0, -36);
            return new Figure { Rig = rig, Life = rig.gameObject.AddComponent<EnemyLife>() };
        }

        /// <summary>Bakes the shapes, lays the shadow, places the focus and wakes the rig.</summary>
        private CharacterRig Finish(Figure f, float shadow, Vector3 focus, float scale = 1f)
        {
            f.Kit.Bake(f.Root, f.Moving, _kit.Art.toonBaked, FigureCache.Building);
            Shadow(f.Rig, shadow);
            f.Rig.focus = f.Kit.Pivot(f.Root, "Focus", focus);
            if (!Mathf.Approximately(scale, 1f)) f.Root.localScale = Vector3.one * scale;
            Finish(f.Rig);
            f.Life.Seal();
            return f.Rig;
        }

        /// <summary>A soft light that faces the camera and breathes. One renderer, left out of outlines and debris by its name.</summary>
        private void Halo(Figure f, Transform parent, Vector3 at, float size, Color color, float breathe = 0.18f, float hz = 0.6f)
        {
            var go = new GameObject("Halo");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _kit.Art.glowAdditive;
            Quiet(renderer);
            f.Life.Halo(go.transform, renderer, color, breathe, hz, at.x * 0.37f + at.y * 0.21f);
        }

        private static void Quiet(Renderer renderer)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // ---------- Placing ----------

        /// <summary>A round shape a third the price of a ball: cheeks, knuckles, buttons, joints.</summary>
        private static void Lump(EnemyKit k, Transform pivot, Vector3 at, Vector3 scale, Color color, Vector3 euler = default, float emission = 0f) =>
            k.Custom(pivot, Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) < 0.1f ? DotMesh : LumpMesh, at, scale, color, euler, emission);

        /// <summary>Lays a mesh that hangs from 0 to -1 along Y between two points.</summary>
        private static void Between(EnemyKit k, Transform pivot, Mesh mesh, Vector3 from, Vector3 to, float thickness, Color color, float emission = 0f, float flat = 1f)
        {
            var along = to - from;
            k.Custom(pivot, mesh, from, new Vector3(thickness, along.magnitude, thickness * flat), color, Quaternion.FromToRotation(Vector3.down, along).eulerAngles, emission);
        }

        /// <summary>A strip of board or braid laid from <paramref name="a"/> to <paramref name="b"/>, its broad side towards <paramref name="outward"/>.</summary>
        private static void Strip(EnemyKit k, Transform pivot, Vector3 a, Vector3 b, Vector3 outward, float width, float depth, Color color, float emission = 0f)
        {
            var along = b - a;
            var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(outward, along).normalized, along.normalized);
            k.Box(pivot, (a + b) * 0.5f, new Vector3(width, along.magnitude, depth), color, turn.eulerAngles, emission);
        }

        /// <summary>A point on an oval round the Y axis: <paramref name="degrees"/> from the front (-Z), positive to +X.</summary>
        private static Vector3 Around(float degrees, float radiusX, float radiusZ, float y)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radiusX, y, -Mathf.Cos(a) * radiusZ);
        }

        // ---------- Limbs ----------

        /// <summary>
        /// An open hand hanging from the wrist: palm, fingers that curl towards
        /// the front, a thumb on the inner side, and nails when they have a length.
        /// </summary>
        private static void Hand(EnemyKit k, Transform wrist, int side, float size, Color skin, Color nail, float nailLength = 0f, float curl = 22f, int fingers = 3, float reach = 0.62f)
        {
            k.Block(wrist, new Vector3(0, -0.36f * size, 0), new Vector3(size, 0.86f * size, 0.56f * size), skin);
            for (int i = 0; i < fingers; i++)
            {
                float x = (i - (fingers - 1) * 0.5f) / fingers * 1.12f;
                var root = new Vector3(x * size, -0.72f * size, 0);
                var tip = root + Quaternion.Euler(curl + i % 2 * 9f, 0, x * 26f) * Vector3.down * (reach * size);
                Between(k, wrist, DigitMesh, root, tip, 1.06f * size / fingers, skin);
                if (nailLength > 0f)
                {
                    var bend = Quaternion.Euler(curl * 1.7f + 12f, 0, x * 20f) * Vector3.down;
                    Between(k, wrist, ClawMesh, tip - bend * (0.08f * size), tip + bend * nailLength, 0.8f * size / fingers, nail);
                }
            }

            var knuckle = new Vector3(-0.42f * side * size, -0.2f * size, -0.1f * size);
            var thumb = knuckle + new Vector3(-0.3f * side, -0.42f, -0.26f) * size;
            Between(k, wrist, DigitMesh, knuckle, thumb, 0.36f * size, skin);
            if (nailLength > 0f) Between(k, wrist, ClawMesh, thumb, thumb + new Vector3(-0.1f * side, -0.6f, -0.8f) * (nailLength * 0.7f), 0.26f * size, nail);
        }

        /// <summary>A closed fist round a haft at the pivot's origin: a palm, three fingers folded over the front and a thumb.</summary>
        private static void Fist(EnemyKit k, Transform grip, int side, float size, Color skin, Color shade)
        {
            // On a brute the fist is as big as a head, so it gets a round back and proper knuckles.
            bool heavy = size > 0.25f;
            if (heavy) Lump(k, grip, new Vector3(0, 0.02f * size, 0.05f * size), new Vector3(1.24f, 1.16f, 1.14f) * size, skin);
            else k.Block(grip, new Vector3(0, 0, 0.04f * size), new Vector3(size, 0.92f * size, 0.9f * size), skin, default, 0f, 0.24f * size);
            for (int i = -1; i <= 1; i++)
            {
                Between(k, grip, DigitMesh, new Vector3(0.31f * i * size, 0.36f * size, -0.4f * size), new Vector3(0.31f * i * size, -0.42f * size, -0.4f * size), 0.36f * size, i == 0 ? skin : shade);
                if (heavy) k.Custom(grip, DotMesh, new Vector3(0.31f * i * size, 0.34f * size, -0.36f * size), new Vector3(0.4f, 0.36f, 0.4f) * size, skin);
            }

            Between(k, grip, DigitMesh, new Vector3(-0.46f * side * size, 0.3f * size, -0.1f * size), new Vector3(-0.1f * side * size, 0.12f * size, -0.62f * size), 0.34f * size, skin);
        }

        /// <summary>A boot on the floor at <paramref name="floor"/> (in the leg's space): a sole with a welt, a round toe and a shaft with a turned cuff.</summary>
        private static void Boot(EnemyKit k, Transform leg, float floor, float width, float length, Color leather, Color sole, Color cuff, float shaft = 0.2f)
        {
            float z = -length * 0.2f;
            k.Custom(leg, BandMesh, new Vector3(0, floor + 0.03f, z), new Vector3(width * 1.1f, 0.06f, length * 1.05f), sole);
            k.Custom(leg, DomeMesh, new Vector3(0, floor + 0.045f, z), new Vector3(width, 0.27f, length), leather);
            k.Custom(leg, CuffMesh, new Vector3(0, floor + 0.06f + shaft * 0.5f, 0.02f), new Vector3(width * 0.9f, shaft, width * 0.98f), leather);
            k.Custom(leg, BandMesh, new Vector3(0, floor + 0.06f + shaft, 0.02f), new Vector3(width * 1.02f, 0.06f, width * 1.08f), cuff);
        }

        /// <summary>A bare foot: a heel, a bridge and toes, the big one on the inside.</summary>
        private static void BareFoot(EnemyKit k, Transform leg, float floor, int side, float width, float length, Color skin, Color nail, int toes = 4, float claw = 0f)
        {
            float z = -length * 0.2f;
            k.Custom(leg, DomeMesh, new Vector3(0, floor, z), new Vector3(width, 0.24f, length), skin);
            for (int i = 0; i < toes; i++)
            {
                float t = toes == 1 ? 0.5f : i / (toes - 1f);
                // The big toe first, on the inner side, then the row falls back.
                float x = Mathf.Lerp(-0.4f, 0.4f, t) * side * width;
                float size = Mathf.Lerp(0.42f, 0.27f, t) * width;
                float front = z - length * (0.45f - 0.12f * t * t);
                Lump(k, leg, new Vector3(x, floor + size * 0.46f, front), new Vector3(size, size * 0.9f, size * 1.4f), skin);
                if (claw > 0f) Between(k, leg, ClawMesh, new Vector3(x, floor + size * 0.6f, front - size * 0.4f), new Vector3(x, floor + 0.01f, front - size * 0.4f - claw), size * 0.7f, nail);
                else k.Box(leg, new Vector3(x, floor + size * 0.72f, front - size * 0.44f), new Vector3(size * 0.55f, 0.012f, size * 0.4f), nail, new Vector3(-24, 0, 0));
            }
        }

        // ---------- Faces ----------

        /// <summary>
        /// Cartoon eyes on a pivot of their own, so the rig can blink them: a
        /// white, an iris, a pupil and a glint. The two may differ in size;
        /// <paramref name="look"/> moves the pupils, in shares of the eye.
        /// </summary>
        private static Transform Eyes(Figure f, Transform head, Vector3 centre, float spacing, float left, float right, Color iris, Vector2 look = default, float glow = 0f)
        {
            var eyes = f.Part(head, "Eyes", centre);
            for (int s = -1; s <= 1; s += 2)
            {
                float size = s < 0 ? left : right;
                EyeBall(f.Kit, eyes, new Vector3(spacing * s, 0, 0), size, iris, look, glow);
            }

            f.Rig.eyes.Add(eyes);
            return eyes;
        }

        private static void EyeBall(EnemyKit k, Transform eyes, Vector3 at, float size, Color iris, Vector2 look = default, float glow = 0f)
        {
            Lump(k, eyes, at, new Vector3(size, size * 1.06f, size * 0.8f), EyeWhite);
            var pupil = at + new Vector3(look.x * size, look.y * size, -size * 0.32f);
            k.Custom(eyes, DotMesh, pupil, new Vector3(size * 0.62f, size * 0.68f, size * 0.26f), iris, default, glow);
            k.Custom(eyes, DotMesh, pupil + new Vector3(0, 0, -size * 0.1f), new Vector3(size * 0.36f, size * 0.42f, size * 0.12f), Ink);
            k.Custom(eyes, DotMesh, pupil + new Vector3(size * 0.13f, size * 0.17f, -size * 0.14f), Vector3.one * (size * 0.17f), Color.white, default, 2f);
        }

        /// <summary>Two lights for eyes, on a pivot the rig can blink.</summary>
        private static Transform Lights(Figure f, Transform head, Vector3 centre, float spacing, Vector3 size, Color color, float emission, float slant = 0f)
        {
            var eyes = f.Part(head, "Eyes", centre);
            for (int s = -1; s <= 1; s += 2) f.Kit.Custom(eyes, DotMesh, new Vector3(spacing * s, 0, 0), size, color, new Vector3(0, 0, slant * s), emission);
            f.Rig.eyes.Add(eyes);
            return eyes;
        }

        /// <summary>
        /// An upper lid over an eye. <paramref name="open"/> lifts its front
        /// edge (0 half shut, 35 wide awake); a positive
        /// <paramref name="anger"/> pulls the inner corner down.
        /// </summary>
        private static void Lid(EnemyKit k, Transform head, Vector3 eye, float size, Color skin, float open, float anger = 0f)
        {
            float s = eye.x < 0f ? -1f : 1f;
            k.Custom(head, DomeMesh, eye, new Vector3(size * 1.16f, size * 1.22f, size * 1.04f), skin, new Vector3(open, 0, anger * s));
        }

        // ---------- Cloth ----------

        /// <summary>Torn points hanging from an oval hem, long and short in turn.</summary>
        private static void Tatters(EnemyKit k, Transform pivot, float y, float radiusX, float radiusZ, int count, float length, Color color, Color shade, float turn = 0f, float splay = 8f)
        {
            float width = Mathf.PI * (radiusX + radiusZ) / count * 1.12f;
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 360f / count;
                float long1 = length * (i % 3 == 0 ? 1f : i % 3 == 1 ? 0.62f : 0.82f);
                k.Custom(pivot, ShapeMeshes.Wedge, Around(a, radiusX, radiusZ, y - long1 * 0.5f + 0.012f), new Vector3(width, long1, 0.026f), i % 2 == 0 ? color : shade, new Vector3(-splay, -a, 180f));
            }
        }

        /// <summary>A sewn-on patch with a stitch over each edge.</summary>
        private static void Patch(EnemyKit k, Transform pivot, Vector3 at, float size, Color color, Color thread, Vector3 euler)
        {
            k.Box(pivot, at, new Vector3(size, size * 0.92f, 0.022f), color, euler);
            var turn = Quaternion.Euler(euler);
            for (int i = 0; i < 4; i++)
            {
                var off = Quaternion.Euler(0, 0, i * 90f) * new Vector3(size * 0.12f, size * 0.47f, 0);
                k.Box(pivot, at + turn * (off + new Vector3(0, 0, -0.012f)), new Vector3(0.012f, 0.045f, 0.012f), thread, (turn * Quaternion.Euler(0, 0, i * 90f)).eulerAngles);
            }
        }

        /// <summary>A seam with cross stitches, from <paramref name="a"/> to <paramref name="b"/>.</summary>
        private static void Stitches(EnemyKit k, Transform pivot, Vector3 a, Vector3 b, Vector3 outward, int count, Color color, float length = 0.05f)
        {
            Strip(k, pivot, a, b, outward, 0.012f, 0.014f, color);
            var along = (b - a).normalized;
            var across = Vector3.Cross(along, outward).normalized * (length * 0.5f);
            for (int i = 0; i < count; i++)
            {
                var at = Vector3.Lerp(a, b, (i + 0.5f) / count);
                Strip(k, pivot, at - across, at + across, outward, 0.012f, 0.02f, color);
            }
        }

        /// <summary>A bandage wound round a limb that hangs along Y: overlapping turns, each a little askew, and a loose end.</summary>
        private static void Bandage(EnemyKit k, Transform limb, float from, float to, float thickness, int turns, Color cloth, Color shade, int side)
        {
            for (int i = 0; i < turns; i++)
            {
                float y = Mathf.Lerp(from, to, turns == 1 ? 0.5f : i / (turns - 1f));
                k.Custom(limb, BandMesh, new Vector3(0, y, 0), new Vector3(thickness, Mathf.Abs(to - from) / turns * 1.15f + 0.02f, thickness), i % 2 == 0 ? cloth : shade, new Vector3(i % 2 == 0 ? 7 : -6, 0, i % 2 == 0 ? 8 : -9));
            }

            k.Box(limb, new Vector3(thickness * 0.5f * side, to - 0.06f, -thickness * 0.2f), new Vector3(0.05f, 0.14f, 0.014f), cloth, new Vector3(-8, 20 * side, 14 * side));
        }

        // ---------- Meshes ----------

        private static readonly Color EyeWhite = Palette.Hex(0xF7F4EE);
        private static readonly Color Ink = Palette.Hex(0x15101A);
        private static readonly Color Tooth = Palette.Hex(0xF4EBCF);

        private static readonly Dictionary<string, Mesh> Sculpted = new Dictionary<string, Mesh>();

        private static Mesh LumpMesh => ShapeMeshes.Lathe("GD_CastLump", Round(8), 12, false);
        private static Mesh DotMesh => ShapeMeshes.Lathe("GD_CastDot", Round(6), 8, false);

        private static Vector2[] Round(int rings)
        {
            var profile = new Vector2[rings + 1];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                profile[r] = new Vector2(r == 0 || r == rings ? 0f : Mathf.Sin(phi) * 0.5f, -Mathf.Cos(phi) * 0.5f);
            }

            return profile;
        }

        /// <summary>An arm or a leg, hanging from 0 to -1: full at the top, slimmer below, round at both ends.</summary>
        private static Mesh LimbMesh => ShapeMeshes.Lathe("GD_CastLimb", new[]
        {
            new Vector2(0f, -1.02f), new Vector2(0.3f, -0.98f), new Vector2(0.39f, -0.86f), new Vector2(0.42f, -0.5f),
            new Vector2(0.5f, -0.16f), new Vector2(0.44f, -0.03f), new Vector2(0.26f, 0.05f), new Vector2(0f, 0.08f),
        }, 10, false);

        /// <summary>A sleeve or a trouser leg: a round shoulder, loose cloth and a wide open end.</summary>
        private static Mesh SleeveMesh => ShapeMeshes.Lathe("GD_CastSleeve", new[]
        {
            new Vector2(0.5f, -1f), new Vector2(0.52f, -0.94f), new Vector2(0.45f, -0.7f), new Vector2(0.43f, -0.4f),
            new Vector2(0.47f, -0.14f), new Vector2(0.38f, 0.02f), new Vector2(0.2f, 0.09f), new Vector2(0f, 0.11f),
        }, 12, false);

        /// <summary>A wizard's sleeve: narrow at the shoulder, a bell at the wrist.</summary>
        private static Mesh BellMesh => ShapeMeshes.Lathe("GD_CastBell", new[]
        {
            new Vector2(0.24f, -0.9f), new Vector2(0.5f, -1f), new Vector2(0.52f, -0.95f), new Vector2(0.4f, -0.66f), new Vector2(0.33f, -0.3f),
            new Vector2(0.34f, -0.08f), new Vector2(0.24f, 0.04f), new Vector2(0f, 0.09f),
        }, 14, false);

        /// <summary>A soft hat brim one unit across, its edge drooping a little and rolled.</summary>
        private static Mesh BrimMesh => ShapeMeshes.Lathe("GD_CastBrim", new[]
        {
            new Vector2(0.18f, -0.02f), new Vector2(0.34f, -0.03f), new Vector2(0.48f, -0.065f), new Vector2(0.5f, -0.045f), new Vector2(0.47f, -0.02f),
            new Vector2(0.32f, 0.02f), new Vector2(0.2f, 0.055f),
        }, 20, false);

        private static Mesh DigitMesh => ShapeMeshes.Lathe("GD_CastDigit", new[]
        {
            new Vector2(0f, -1.04f), new Vector2(0.34f, -0.93f), new Vector2(0.44f, -0.6f), new Vector2(0.48f, -0.1f), new Vector2(0f, 0.06f),
        }, 7, false);

        private static Mesh ClawMesh => ShapeMeshes.Lathe("GD_CastClaw", new[]
        {
            new Vector2(0f, -1f), new Vector2(0.3f, -0.46f), new Vector2(0.48f, 0f), new Vector2(0f, 0.08f),
        }, 7, false);

        /// <summary>A chest from the waist (0) to the neck (1).</summary>
        private static Mesh TorsoMesh => ShapeMeshes.Lathe("GD_CastTorso", new[]
        {
            new Vector2(0.4f, 0f), new Vector2(0.425f, 0.08f), new Vector2(0.42f, 0.28f), new Vector2(0.46f, 0.5f), new Vector2(0.5f, 0.68f),
            new Vector2(0.485f, 0.8f), new Vector2(0.4f, 0.9f), new Vector2(0.24f, 0.97f), new Vector2(0.14f, 1.02f),
        }, 16, false);

        /// <summary>The top half of a ball, open below: lids, toe caps, skull caps, shells.</summary>
        private static Mesh DomeMesh => ShapeMeshes.Lathe("GD_CastDome", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.485f, 0.13f), new Vector2(0.41f, 0.29f), new Vector2(0.26f, 0.43f), new Vector2(0f, 0.5f),
        }, 14, false);

        /// <summary>A strap or belt one unit across and one tall, its edges turned in.</summary>
        private static Mesh BandMesh => ShapeMeshes.Lathe("GD_CastBand", new[]
        {
            new Vector2(0.46f, -0.5f), new Vector2(0.5f, -0.32f), new Vector2(0.5f, 0.32f), new Vector2(0.46f, 0.5f),
        }, 14, false);

        /// <summary>A short straight tube, a touch wider at the top: boot shafts, cuffs, cups.</summary>
        private static Mesh CuffMesh => ShapeMeshes.Lathe("GD_CastCuff", new[]
        {
            new Vector2(0.44f, -0.5f), new Vector2(0.46f, 0f), new Vector2(0.5f, 0.5f),
        }, 12, false);

        /// <summary>A lock of hair or beard, hanging from 0 to -1: fat at the root, drawn to a point.</summary>
        private static Mesh LockMesh => ShapeMeshes.Lathe("GD_CastLock", new[]
        {
            new Vector2(0f, -1f), new Vector2(0.17f, -0.82f), new Vector2(0.38f, -0.48f), new Vector2(0.5f, -0.16f), new Vector2(0.4f, 0.04f), new Vector2(0f, 0.14f),
        }, 9, false);

        /// <summary>An open mouth: flat along the top, round below, one unit wide.</summary>
        private static Mesh MouthMesh
        {
            get
            {
                if (Sculpted.TryGetValue("GD_CastMouth", out var cached) && cached != null) return cached;
                var outline = new List<Vector2>();
                ShapeMeshes.Arc(outline, Vector2.zero, new Vector2(0.5f, 0.5f), 180f, 360f, 8);
                return Sculpted["GD_CastMouth"] = ShapeMeshes.Slab("GD_CastMouth", outline.ToArray());
            }
        }

        /// <summary>The line of a quadratic curve, for <see cref="Sweep"/>.</summary>
        private static Vector3[] Bow(Vector3 from, Vector3 pull, Vector3 to, int steps)
        {
            var path = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                path[i] = Vector3.Lerp(Vector3.Lerp(from, pull, t), Vector3.Lerp(pull, to, t), t);
            }

            return path;
        }

        /// <summary>A path that turns sharply gets two points between every two of its own, on a curve through all of them; a gentle one stays as it is.</summary>
        private static Vector3[] Smooth(Vector3[] path)
        {
            float turn = 0f;
            for (int i = 1; i < path.Length - 1; i++) turn = Mathf.Max(turn, Vector3.Angle(path[i] - path[i - 1], path[i + 1] - path[i]));
            if (turn < 16f) return path;
            const int Steps = 3;
            var curve = new Vector3[(path.Length - 1) * Steps + 1];
            for (int i = 0; i < curve.Length; i++)
            {
                int at = Mathf.Min(i / Steps, path.Length - 2);
                float t = (i - at * Steps) / (float)Steps;
                var b = path[at];
                var c = path[at + 1];
                var a = at > 0 ? path[at - 1] : b + b - c;
                var d = at < path.Length - 2 ? path[at + 2] : c + c - b;
                curve[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }

            return curve;
        }

        /// <summary>
        /// A round bar drawn along a path: horns, tails, necks, crooks. Its
        /// width runs from <paramref name="root"/> to <paramref name="tip"/>
        /// (0 ends in a point) and both ends are closed. Sharp turns are rounded unless it is <paramref name="kinked"/>.
        /// </summary>
        private static Mesh Sweep(string name, Vector3[] path, float root, float tip, int sides = 8, bool kinked = false)
        {
            if (Sculpted.TryGetValue(name, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            if (!kinked) path = Smooth(path);
            int rows = path.Length;
            var side = Vector3.right;
            for (int r = 0; r < rows; r++)
            {
                var along = (path[Mathf.Min(rows - 1, r + 1)] - path[Mathf.Max(0, r - 1)]).normalized;
                side = Vector3.ProjectOnPlane(side, along);
                side = side.sqrMagnitude < 1e-4f ? Vector3.Cross(along, Vector3.up).normalized : side.normalized;
                var over = Vector3.Cross(along, side);
                float half = Mathf.Lerp(root, tip, r / (rows - 1f)) * 0.5f;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var dir = side * Mathf.Cos(a) + over * Mathf.Sin(a);
                    vertices.Add(path[r] + dir * half);
                    normals.Add(dir);
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s;
                    int b = a + sides + 1;
                    Face(vertices, triangles, a, a + 1, b, normals[a] + normals[a + 1]);
                    Face(vertices, triangles, b, a + 1, b + 1, normals[a] + normals[a + 1]);
                }
            }

            for (int end = 0; end < 2; end++)
            {
                if ((end == 0 ? root : tip) <= 0f) continue;
                int ring = end == 0 ? 0 : (rows - 1) * (sides + 1);
                var facing = end == 0 ? (path[0] - path[1]).normalized : (path[rows - 1] - path[rows - 2]).normalized;
                int centre = vertices.Count;
                vertices.Add(path[end == 0 ? 0 : rows - 1] + facing * ((end == 0 ? root : tip) * 0.22f));
                normals.Add(facing);
                for (int s = 0; s < sides; s++) Face(vertices, triangles, centre, ring + s, ring + s + 1, facing);
            }

            return Sculpt(name, vertices, normals, triangles);
        }

        /// <summary>
        /// Cloth hanging round the Y axis, its front at -Z: a profile of
        /// (radius, height) points, hem first, whose folds deepen towards the
        /// hem. <paramref name="torn"/> cuts the hem into uneven points that
        /// many units deep. <paramref name="from"/> and <paramref name="to"/>
        /// leave it open (degrees from the front); <paramref name="lining"/>
        /// draws the inside of the same cloth instead of the outside.
        /// </summary>
        private static Mesh Cloth(string name, Vector2[] profile, int sides, int folds, float depth, float torn = 0f, float from = -180f, float to = 180f, bool lining = false)
        {
            if (Sculpted.TryGetValue(name, out var cached) && cached != null) return cached;
            int rows = profile.Length;
            float foot = profile[0].y;
            float height = Mathf.Max(0.001f, profile[rows - 1].y - foot);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();

            Vector3 At(int r, float turn, int s)
            {
                float low = 1f - (profile[r].y - foot) / height;
                float a = turn * Mathf.Deg2Rad;
                float radius = profile[r].x * (1f + depth * low * low * Mathf.Cos(a * folds)) - (lining ? 0.012f : 0f);
                // Points of three lengths, the same whichever way round the cloth is read.
                float cut = r == 0 && torn > 0f ? torn * (s % 2 == 0 ? 0f : s % 6 == 1 ? 1f : s % 6 == 3 ? 0.6f : 0.8f) : 0f;
                return new Vector3(Mathf.Sin(a) * radius, profile[r].y + cut, -Mathf.Cos(a) * radius);
            }

            for (int r = 0; r < rows; r++)
            {
                for (int s = 0; s <= sides; s++)
                {
                    float turn = Mathf.Lerp(from, to, s / (float)sides);
                    var across = At(r, turn + 2f, 0) - At(r, turn - 2f, 0);
                    var up = At(Mathf.Min(rows - 1, r + 1), turn, 0) - At(Mathf.Max(0, r - 1), turn, 0);
                    var n = Vector3.Cross(up, across).normalized;
                    float a = turn * Mathf.Deg2Rad;
                    if (Vector3.Dot(n, new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a))) < 0f) n = -n;
                    vertices.Add(At(r, turn, s));
                    normals.Add(lining ? -n : n);
                    // The bottom of a fold lies in shade, more of it towards the hem.
                    float low = 1f - (profile[r].y - foot) / height;
                    float crest = 0.5f + 0.5f * Mathf.Cos(a * folds);
                    colors.Add(SculptMeshes.Fold(lining ? 1f - crest : crest, 0.15f + 0.7f * Mathf.Sqrt(Mathf.Max(0f, low))));
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s;
                    int b = a + sides + 1;
                    Face(vertices, triangles, a, a + 1, b, normals[a] + normals[b + 1]);
                    Face(vertices, triangles, b, a + 1, b + 1, normals[a] + normals[b + 1]);
                }
            }

            return Sculpt(name, vertices, normals, triangles, colors);
        }

        /// <summary>Adds a triangle wound so Unity draws the side <paramref name="facing"/> points to.</summary>
        private static void Face(List<Vector3> vertices, List<int> triangles, int a, int b, int c, Vector3 facing)
        {
            var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            bool turn = Vector3.Dot(n, facing) < 0f;
            triangles.Add(a);
            triangles.Add(turn ? c : b);
            triangles.Add(turn ? b : c);
        }

        private static Mesh Sculpt(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles, List<Color> colors = null)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            if (colors != null) mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Sculpted[name] = mesh;
            return mesh;
        }
    }
}
