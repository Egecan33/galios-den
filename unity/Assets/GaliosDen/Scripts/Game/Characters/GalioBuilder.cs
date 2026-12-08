using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds Gatekeeper Galio: a colossal winged gargoyle raised from the
    /// den's own masonry and bound to guard its gate.
    ///
    /// The look, from the outline in: a hunched mass of shoulders and long
    /// arms over short crouched legs with taloned stone feet; a heavy head
    /// thrust forward under an angry brow cornice, with an underbite, two
    /// tusks and a portcullis of teeth round a lantern of ember light; one
    /// curled ram's horn, the other broken off. Stone wings fold shut like a
    /// fan behind his shoulders and open in the later phases. A pointed gate
    /// arch is cut into his chest, its portcullis barring an ember core. A
    /// giant iron key is turned in a lock in his back, its bow rising over his
    /// left shoulder: the den is locked through him. Iron manacles with broken
    /// chains on both wrists and one ankle; moss on every ledge; old candles
    /// and wax runs on his shoulder and brow; ember light leaking through his
    /// cracks. Grey crypt stone, black iron and warm ember; no gold, no blue.
    ///
    /// Shapes are recorded on pivots and baked into one vertex-coloured mesh
    /// per moving part (EnemyKit); with his loose stone, his orbit, his light
    /// and his shadow that is 18 renderers for a few hundred shapes.
    /// </summary>
    public static class GalioBuilder
    {
        public const string Name = "GatekeeperGalio";

        /// <summary>World scale of the rig: about 4.6 m to the top of his folded wings.</summary>
        public const float Scale = 1.9f;

        public static GalioModel Build(ModelKit kit, Transform parent) => new Builder(kit).Build(parent);

        private sealed class Builder
        {
            private static readonly Color Stone = Palette.GalioStone;
            private static readonly Color Light = Palette.GalioStoneLight;
            private static readonly Color Dark = Palette.GalioStoneDark;
            private static readonly Color Deep = Palette.GalioStoneDeep;
            private static readonly Color Moss = Palette.GalioMoss;
            private static readonly Color MossDark = Palette.GalioMossDark;
            private static readonly Color Wax = Palette.GalioWax;
            private static readonly Color Iron = Palette.GalioIron;
            private static readonly Color IronLight = Palette.GalioIronLight;
            private static readonly Color Rust = Palette.GalioRust;
            private static readonly Color Glow = Palette.GalioGlow;
            private static readonly Color Hot = Palette.GalioGlowHot;
            private static readonly Color Ember = Palette.GalioGlowDeep;
            private static readonly Color Ivory = Palette.Hex(0xD9CFBF);
            private static readonly Color Membrane = Palette.Hex(0x716970);
            private static readonly Color MembraneDark = Palette.Hex(0x5F575F);
            private static readonly Color Worked = Color.Lerp(Palette.GalioStone, Palette.GalioStoneLight, 0.4f);

            // The toon shader adds colour * emission, so ember stays ember below
            // about 1; higher it burns to yellow and white.
            private const float CrackGlow = 0.75f;
            private const float RuneGlow = 0.45f;
            private const float HotGlow = 0.9f;

            private readonly ModelKit _kit;
            private readonly EnemyKit k = new EnemyKit();
            private readonly HashSet<Transform> _groups = new HashSet<Transform>();
            private readonly List<Transform> _runes = new List<Transform>();
            private readonly List<float> _runeSizes = new List<float>();
            private readonly List<Transform> _shoulders = new List<Transform>();
            private readonly List<Transform> _candles = new List<Transform>();
            private readonly List<Vector3> _floorCandles = new List<Vector3>();
            private readonly List<Matrix4x4> _fragments = new List<Matrix4x4>();
            private readonly List<Mesh> _fragmentMeshes = new List<Mesh>();
            private readonly List<Vector3> _fragmentSizes = new List<Vector3>();
            private readonly List<Color> _fragmentColors = new List<Color>();
            private CharacterRig _rig;
            private GalioModel _model;
            private Transform _root;
            private int _jitter = 7;

            public Builder(ModelKit kit)
            {
                _kit = kit;
            }

            public GalioModel Build(Transform parent)
            {
                var go = new GameObject(Name);
                go.transform.SetParent(parent, false);
                _root = go.transform;
                _rig = go.AddComponent<CharacterRig>();
                _rig.facing = -1f;
                _model = go.AddComponent<GalioModel>();
                _model.rig = _rig;

                Rubble();
                Legs();
                var body = Body();
                Plates(body);
                Key(body);
                Head(body);
                Arms(body);
                Wings(body);

                var renderers = k.Bake(_root, _groups, _kit.Art.toonBaked);
                Collect(renderers);
                LoosePieces();
                _model.sprites = new GalioSprites(_root, _kit.Art.glowAdditive, GalioModel.SpriteSlots);
                _kit.BlobShadow(_root, 1.0f);

                _rig.focus = k.Pivot(_root, "Focus", new Vector3(0, 1.5f, -0.3f));
                _rig.ringScale = 1.35f;
                _rig.hunch = 6f;
                _rig.bobSpeed = 0.22f;
                _rig.bobAmplitude = 0.012f;
                _rig.breathRate = 0.22f;
                _rig.breathDepth = 0.02f;
                _rig.lookAround = 6f;
                _rig.weightShift = 0.008f;
                _rig.weaponRest = new Vector3(16f, 0, -10f);
                _rig.weaponRaised = new Vector3(196f, 0, -16f);
                _rig.weaponStruck = new Vector3(72f, 0, -4f);
                _root.localScale = Vector3.one * Scale;

                _model.restElbow = 26f;
                _model.runes = _runes.ToArray();
                _model.runeSizes = _runeSizes.ToArray();
                _model.shoulders = _shoulders.ToArray();
                _model.candles = _candles.ToArray();
                _model.floorCandles = _floorCandles.ToArray();
                _model.fragmentPoses = _fragments.ToArray();
                _model.Seal();
                _rig.Initialise();
                _rig.Tick(1f / 120f);
                _model.Tick(1f / 120f);
                return _model;
            }

            // ---------- Shape helpers ----------

            private Transform Group(Transform parent, string name, Vector3 position, Vector3 euler = default)
            {
                var t = k.Pivot(parent, name, position, euler);
                _groups.Add(t);
                return t;
            }

            private void Block(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default, float emission = 0f) =>
                k.Custom(t, GalioShapes.Block, at, size, color, euler, emission);

            private void Worn(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default) =>
                k.Custom(t, GalioShapes.Worn, at, size, color, euler);

            private void Lump(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default, float emission = 0f) =>
                k.Custom(t, GalioShapes.Lump, at, size, color, euler, emission);

            private void Ring(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default) =>
                k.Custom(t, GalioShapes.Ring, at, size, color, euler);

            private void Rock(Transform t, int variant, Vector3 at, Vector3 size, Color color, Vector3 euler = default) =>
                k.Custom(t, WorldMeshes.Rock(variant), at, size, color, euler);

            private float Jitter()
            {
                _jitter = (_jitter * 1103515245 + 12345) & 0x7FFFFFFF;
                return (_jitter % 2000) / 1000f - 1f;
            }

            /// <summary>
            /// A glowing fissure along <paramref name="points"/> on a surface
            /// facing <paramref name="normal"/>: each run is split once with a
            /// sideways kink, a dark split with an ember seam inside it.
            /// </summary>
            private void Crack(Transform t, Vector3 normal, float width, bool sprite, params Vector3[] points)
            {
                for (int i = 0; i < points.Length - 1; i++)
                {
                    var a = points[i];
                    var b = points[i + 1];
                    var side = Vector3.Cross(normal, b - a).normalized;
                    var mid = (a + b) * 0.5f + side * (Jitter() * 0.22f * (b - a).magnitude);
                    Seam(t, normal, width, a, mid);
                    Seam(t, normal, width * 0.8f, mid, b);
                }

                if (sprite) Rune(t, points[points.Length / 2] + normal * 0.03f, 0.14f);
            }

            private void Seam(Transform t, Vector3 normal, float width, Vector3 a, Vector3 b)
            {
                var dir = b - a;
                var turn = Quaternion.LookRotation(normal, dir).eulerAngles;
                var mid = (a + b) * 0.5f;
                float length = dir.magnitude;
                k.Box(t, mid, new Vector3(width * 2.4f, length + width * 2f, 0.02f), Deep, turn);
                k.Box(t, mid + normal * 0.006f, new Vector3(width, length + width, 0.022f), Ember, turn, CrackGlow);
            }

            /// <summary>A light anchor for the model's rune pulse.</summary>
            private void Rune(Transform t, Vector3 at, float size)
            {
                _runes.Add(k.Pivot(t, "Rune", at));
                _runeSizes.Add(size);
            }

            /// <summary>
            /// The gate rune, Galio's mark: two posts under a pointed arch with
            /// a keyhole between them, cut into a dark recess and lit from
            /// within. <paramref name="euler"/> turns its face (-Z) onto the surface.
            /// </summary>
            private void GateRune(Transform t, Vector3 at, float s, Vector3 euler, bool sprite = true)
            {
                var turn = Quaternion.Euler(euler);
                k.Box(t, at, new Vector3(0.8f * s, 1.0f * s, 0.02f), Deep, euler);
                var face = at + turn * new Vector3(0, 0, -0.012f);
                k.Box(t, face + turn * new Vector3(-0.27f * s, -0.12f * s, 0), new Vector3(0.11f * s, 0.56f * s, 0.02f), Glow, euler, RuneGlow);
                k.Box(t, face + turn * new Vector3(0.27f * s, -0.12f * s, 0), new Vector3(0.11f * s, 0.56f * s, 0.02f), Glow, euler, RuneGlow);
                k.Box(t, face + turn * new Vector3(-0.14f * s, 0.27f * s, 0), new Vector3(0.11f * s, 0.4f * s, 0.02f), Glow, (turn * Quaternion.Euler(0, 0, -42f)).eulerAngles, RuneGlow);
                k.Box(t, face + turn * new Vector3(0.14f * s, 0.27f * s, 0), new Vector3(0.11f * s, 0.4f * s, 0.02f), Glow, (turn * Quaternion.Euler(0, 0, 42f)).eulerAngles, RuneGlow);
                k.Box(t, face + turn * new Vector3(0, -0.02f * s, 0), new Vector3(0.13f * s, 0.13f * s, 0.02f), Hot, (turn * Quaternion.Euler(0, 0, 45f)).eulerAngles, HotGlow);
                k.Box(t, face + turn * new Vector3(0, -0.22f * s, 0), new Vector3(0.07f * s, 0.2f * s, 0.02f), Hot, euler, HotGlow);
                if (sprite) Rune(t, face + turn * new Vector3(0, 0, -0.03f), s * 1.4f);
            }

            /// <summary>A cushion of moss on a ledge: dark underneath, bright on top, a strand over the edge.</summary>
            private void MossPatch(Transform t, Vector3 at, float size, float yaw = 0f)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                Lump(t, at, new Vector3(size, size * 0.28f, size * 0.75f), MossDark, new Vector3(0, yaw, 0));
                Lump(t, at + turn * new Vector3(size * 0.12f, size * 0.08f, -size * 0.05f), new Vector3(size * 0.7f, size * 0.24f, size * 0.55f), Moss, new Vector3(0, yaw + 20f, 0));
                Lump(t, at + turn * new Vector3(-size * 0.36f, size * 0.03f, size * 0.12f), new Vector3(size * 0.38f, size * 0.2f, size * 0.32f), Moss, new Vector3(0, yaw, 0));
                Lump(t, at + turn * new Vector3(size * 0.2f, -size * 0.16f, -size * 0.36f), new Vector3(size * 0.14f, size * 0.36f, size * 0.1f), MossDark);
            }

            /// <summary>Old wax run down a face from a ledge's edge at <paramref name="edge"/> (the face looks along -Z): a long drip and a short one beside it, rooted in the ledge.</summary>
            private void WaxRun(Transform t, Vector3 edge, float length, float width = 0.045f)
            {
                k.Custom(t, GalioShapes.Drip, edge + new Vector3(0, width - length * 0.5f, -width * 0.1f), new Vector3(width, length + width, width * 0.8f), Wax);
                k.Custom(t, GalioShapes.Drip, edge + new Vector3(width * 0.95f, width - length * 0.3f, -width * 0.05f), new Vector3(width * 0.75f, length * 0.6f + width, width * 0.6f), Wax);
            }

            /// <summary>A candle stub in a pool of its own wax; returns the flame's anchor.</summary>
            private Transform Candle(Transform t, Vector3 at, float height, float radius)
            {
                Lump(t, at, new Vector3(radius * 3.4f, radius * 0.8f, radius * 3f), Wax);
                k.Can(t, at + new Vector3(0, height * 0.5f, 0), new Vector3(radius * 2f, height * 0.5f, radius * 2f), Wax);
                Lump(t, at + new Vector3(radius * 0.7f, height * 0.6f, -radius * 0.8f), new Vector3(radius * 0.7f, height * 0.7f, radius * 0.7f), Wax);
                k.Box(t, at + new Vector3(0, height + 0.012f, 0), new Vector3(0.008f, 0.025f, 0.008f), Deep);
                return k.Pivot(t, "Flame", at + new Vector3(0, height + 0.05f, 0));
            }

            /// <summary>Chain links from <paramref name="from"/>, one every <paramref name="step"/>, each turned a quarter from the last; the end link is rusted through.</summary>
            private void Chain(Transform t, Vector3 from, Vector3 step, int links, float size, Color color)
            {
                var along = Quaternion.FromToRotation(Vector3.down, step.normalized);
                for (int i = 0; i < links; i++)
                {
                    var turn = along * Quaternion.Euler(90, i % 2 == 0 ? 0 : 90, 0);
                    Ring(t, from + step * i, new Vector3(size * 0.7f, size * 1.4f, size * 1.2f), i == links - 1 ? Rust : color, turn.eulerAngles);
                }
            }

            /// <summary>A plate that breaks away in phase 3: baked with the plates, and recorded as a loose fragment of the same shape.</summary>
            private void Plate(Transform plates, Mesh mesh, Vector3 at, Vector3 size, Color color, Vector3 euler)
            {
                k.Custom(plates, mesh, at, size, color, euler);
                _fragments.Add(Matrix4x4.TRS(at, Quaternion.Euler(euler), Vector3.one));
                _fragmentMeshes.Add(mesh);
                _fragmentSizes.Add(size);
                _fragmentColors.Add(color);
            }

            /// <summary>A mortar joint between courses of stone: a thin dark line from <paramref name="a"/> to <paramref name="b"/> on a face looking along <paramref name="normal"/>.</summary>
            private void Joint(Transform t, Vector3 normal, Vector3 a, Vector3 b)
            {
                var dir = b - a;
                var turn = Quaternion.LookRotation(normal, Vector3.Cross(dir, normal)).eulerAngles;
                k.Box(t, (a + b) * 0.5f, new Vector3(dir.magnitude, 0.014f, 0.012f), Deep, turn);
            }

            // ---------- Rubble ----------

            /// <summary>The broken masonry he stands in: rocks, cut blocks, a fallen column drum, a skull, two candles.</summary>
            private void Rubble()
            {
                var t = _root;
                float[] rocks =
                {
                    // x, z, size, variant
                    -0.74f, -0.2f, 0.26f, 0, 0.8f, -0.06f, 0.3f, 1, -0.52f, 0.44f, 0.22f, 2, 0.6f, 0.48f, 0.24f, 3,
                    -0.18f, 0.64f, 0.2f, 4, 0.94f, -0.44f, 0.16f, 5, -0.96f, -0.52f, 0.14f, 1, 0.32f, -0.66f, 0.12f, 2,
                    -0.4f, -0.66f, 0.11f, 3, 1.04f, 0.2f, 0.18f, 4,
                };
                for (int i = 0; i < rocks.Length; i += 4)
                {
                    float size = rocks[i + 2];
                    var tone = i % 8 == 0 ? Dark : i % 12 == 0 ? Light : Stone;
                    Rock(t, (int)rocks[i + 3], new Vector3(rocks[i], size * 0.32f, rocks[i + 1]), new Vector3(size * 1.2f, size * 0.8f, size), tone, new Vector3(0, i * 37f, 0));
                }

                Block(t, new Vector3(-0.88f, 0.07f, 0.12f), new Vector3(0.3f, 0.15f, 0.2f), Light, new Vector3(4f, 28f, 8f));
                Block(t, new Vector3(0.72f, 0.06f, 0.32f), new Vector3(0.26f, 0.13f, 0.18f), Stone, new Vector3(-6f, -18f, 0));
                Block(t, new Vector3(0.64f, 0.17f, 0.36f), new Vector3(0.2f, 0.1f, 0.15f), Dark, new Vector3(0, 12f, -10f));
                k.Custom(t, GalioShapes.Column, new Vector3(-0.68f, 0.11f, 0.74f), new Vector3(0.24f, 0.36f, 0.24f), Stone, new Vector3(0, 30f, 90f));
                MossPatch(t, new Vector3(-0.76f, 0.2f, -0.18f), 0.18f, 30f);
                MossPatch(t, new Vector3(0.82f, 0.22f, -0.05f), 0.2f, -20f);

                // A skull, and two candles left at his feet like offerings.
                var skull = new Vector3(0.52f, 0.07f, -0.7f);
                Lump(t, skull, new Vector3(0.12f, 0.11f, 0.13f), Ivory, new Vector3(0, -25f, 0));
                k.Box(t, skull + new Vector3(-0.01f, -0.04f, -0.05f), new Vector3(0.08f, 0.05f, 0.06f), Ivory, new Vector3(0, -25f, 0));
                Lump(t, skull + new Vector3(-0.04f, 0.01f, -0.055f), Vector3.one * 0.035f, Deep);
                Lump(t, skull + new Vector3(0.015f, 0.01f, -0.06f), Vector3.one * 0.035f, Deep);
                var c1 = Candle(t, new Vector3(-0.58f, 0f, -0.66f), 0.1f, 0.025f);
                var c2 = Candle(t, new Vector3(-0.46f, 0f, -0.74f), 0.06f, 0.022f);
                _floorCandles.Add(c1.localPosition);
                _floorCandles.Add(c2.localPosition);
            }

            // ---------- Legs: crouched, on taloned feet ----------

            private void Legs()
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var leg = Group(_root, s < 0 ? "RightLeg" : "LeftLeg", new Vector3(0.36f * s, 0.84f, 0.04f));
                    if (s < 0) _rig.rightLeg = _model.legRight = leg;
                    else _rig.leftLeg = _model.legLeft = leg;

                    // A heavy thigh thrust forward to the knee, a dressed block strapped on its front.
                    k.Custom(leg, GalioShapes.Barrel, new Vector3(0.02f * s, -0.16f, -0.07f), new Vector3(0.46f, 0.44f, 0.5f), Stone, new Vector3(-24f, 15f * s, 0));
                    Block(leg, new Vector3(0.02f * s, -0.14f, -0.3f), new Vector3(0.28f, 0.22f, 0.1f), Worked, new Vector3(-30f, 6f * s, 0));
                    Crack(leg, new Vector3(0.3f * s, 0, -1f).normalized, 0.012f, s > 0, new Vector3(0.14f * s, -0.04f, -0.25f), new Vector3(0.18f * s, -0.16f, -0.27f), new Vector3(0.15f * s, -0.28f, -0.25f));
                    // The knee, the shin leaning back to the ankle, a calf stone behind.
                    Joint(leg, new Vector3(-0.4f * s, 0, -0.9f).normalized, new Vector3(-0.16f * s, -0.1f, -0.22f), new Vector3(-0.04f * s, -0.12f, -0.3f));
                    Worn(leg, new Vector3(0, -0.38f, -0.17f), new Vector3(0.3f, 0.28f, 0.3f), Light, new Vector3(0, 12f * s, 0));
                    Block(leg, new Vector3(0, -0.57f, -0.06f), new Vector3(0.27f, 0.34f, 0.27f), Stone, new Vector3(16f, 0, 0));
                    Worn(leg, new Vector3(0, -0.5f, 0.08f), new Vector3(0.22f, 0.24f, 0.2f), Dark);
                    Worn(leg, new Vector3(0, -0.72f, 0.0f), new Vector3(0.26f, 0.14f, 0.26f), Dark);
                    // The foot: a splayed stone pad, three toes with ivory talons, a spur at the heel.
                    Block(leg, new Vector3(0, -0.775f, -0.1f), new Vector3(0.36f, 0.13f, 0.42f), Dark);
                    for (int c = -1; c <= 1; c++)
                    {
                        var toe = new Vector3(c * 0.12f, -0.79f, -0.33f + Mathf.Abs(c) * 0.03f);
                        Worn(leg, toe, new Vector3(0.11f, 0.1f, 0.16f), Stone, new Vector3(0, c * 14f, 0));
                        k.Custom(leg, GalioShapes.Fang, toe + new Vector3(c * 0.015f, -0.01f, -0.1f), new Vector3(0.07f, 0.13f, 0.06f), Ivory, new Vector3(70f, c * 14f, 0));
                    }

                    k.Custom(leg, GalioShapes.Horn, new Vector3(0, -0.74f, 0.15f), new Vector3(0.07f, 0.16f, 0.07f), Ivory, new Vector3(120f, 0, 0));

                    if (s > 0)
                    {
                        // A shackle on the left ankle, its broken chain trailing on the floor.
                        k.Can(leg, new Vector3(0, -0.71f, 0), new Vector3(0.33f, 0.05f, 0.33f), Iron);
                        Ring(leg, new Vector3(0, -0.71f, 0), new Vector3(0.4f, 0.5f, 0.4f), IronLight);
                        Chain(leg, new Vector3(0.17f, -0.77f, 0.1f), new Vector3(0.04f, -0.012f, 0.075f), 4, 0.075f, Iron);
                    }
                    else
                    {
                        MossPatch(leg, new Vector3(0.03f, -0.7f, -0.2f), 0.13f, 10f);
                    }
                }
            }

            // ---------- Torso ----------

            private Transform Body()
            {
                var body = Group(_root, "Body", new Vector3(0, 0.84f, 0));
                _rig.body = _model.body = body;

                // Pelvis and a belt of arch stones with a great keystone in front.
                Block(body, new Vector3(0, 0.06f, 0.03f), new Vector3(0.7f, 0.28f, 0.48f), Dark);
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f) * 30f;
                    if (a > 345f || a < 15f) continue;
                    float r = a * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(r) * 0.39f, 0.22f, -Mathf.Cos(r) * 0.29f + 0.03f);
                    k.Custom(body, GalioShapes.Voussoir, at, new Vector3(0.21f, 0.15f, 0.09f), i % 2 == 0 ? Worked : Stone, new Vector3(0, -a, 0));
                }

                k.Custom(body, GalioShapes.Keystone, new Vector3(0, 0.2f, -0.28f), new Vector3(0.22f, 0.26f, 0.12f), Light);
                GateRune(body, new Vector3(0, 0.22f, -0.345f), 0.1f, Vector3.zero);

                // The waist, the hunched chest and the hump of his back with a ridge of spine stones.
                k.Custom(body, GalioShapes.Barrel, new Vector3(0, 0.42f, 0.02f), new Vector3(0.64f, 0.38f, 0.5f), Stone);
                Block(body, new Vector3(0, 0.8f, 0.0f), new Vector3(1.04f, 0.6f, 0.66f), Stone, new Vector3(-10f, 0, 0));
                Block(body, new Vector3(0, 1.02f, 0.12f), new Vector3(1.1f, 0.3f, 0.56f), Dark);
                Block(body, new Vector3(0, 0.94f, 0.3f), new Vector3(0.94f, 0.52f, 0.44f), Dark, new Vector3(20f, 0, 0));
                for (int i = 0; i < 5; i++)
                {
                    var at = new Vector3(0, 0.44f + i * 0.15f, 0.42f + Mathf.Sin(i * 0.7f) * 0.06f);
                    Worn(body, at, new Vector3(0.13f, 0.11f, 0.12f), i % 2 == 0 ? Light : Stone, new Vector3(20f, 45f, 0));
                }

                // Mortar joints: he is laid in courses like the den's own walls.
                for (int s = -1; s <= 1; s += 2)
                {
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.525f * s, 0.62f, -0.3f), new Vector3(0.525f * s, 0.6f, 0.3f));
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.53f * s, 0.86f, -0.32f), new Vector3(0.53f * s, 0.84f, 0.2f));
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.528f * s, 0.86f, -0.05f), new Vector3(0.522f * s, 0.62f, -0.07f));
                    Joint(body, new Vector3(0, 0.34f, 0.94f).normalized, new Vector3(0.12f * s, 0.79f, 0.56f), new Vector3(0.46f * s, 0.79f, 0.52f));
                }

                Joint(body, new Vector3(0, 0.34f, 0.94f).normalized, new Vector3(-0.46f, 1.0f, 0.5f), new Vector3(0.46f, 1.0f, 0.5f));
                Joint(body, new Vector3(0, 0.34f, 0.94f).normalized, new Vector3(-0.02f, 0.8f, 0.56f), new Vector3(0.02f, 0.99f, 0.51f));

                // The gate arch: a dressed frame, a dark recess, the core behind a portcullis.
                k.Custom(body, GalioShapes.Arch, new Vector3(0, 0.72f, -0.34f), new Vector3(0.48f, 0.5f, 0.06f), Light);
                k.Custom(body, GalioShapes.Arch, new Vector3(0, 0.7f, -0.36f), new Vector3(0.34f, 0.4f, 0.04f), Deep);
                for (int i = -1; i <= 1; i += 2)
                {
                    k.Box(body, new Vector3(i * 0.197f, 0.74f, -0.374f), new Vector3(0.014f, 0.045f, 0.012f), Deep, new Vector3(0, 0, -i * 30f));
                    k.Box(body, new Vector3(i * 0.13f, 0.89f, -0.374f), new Vector3(0.014f, 0.045f, 0.012f), Deep, new Vector3(0, 0, -i * 55f));
                }

                k.Custom(body, GalioShapes.Keystone, new Vector3(0, 0.98f, -0.38f), new Vector3(0.11f, 0.13f, 0.08f), Light);
                Lump(body, new Vector3(0, 0.67f, -0.36f), new Vector3(0.24f, 0.28f, 0.05f), Glow, default, 0.5f);
                k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.67f, -0.37f), new Vector3(0.13f, 0.17f, 0.08f), Hot, new Vector3(-90f, 0, 0), 1.1f);
                for (int i = -1; i <= 1; i++)
                {
                    k.Box(body, new Vector3(i * 0.08f, 0.67f, -0.392f), new Vector3(0.024f, 0.34f, 0.03f), Iron);
                    k.Custom(body, GalioShapes.Fang, new Vector3(i * 0.08f, 0.49f, -0.392f), new Vector3(0.03f, 0.05f, 0.03f), IronLight);
                }

                k.Box(body, new Vector3(0, 0.77f, -0.395f), new Vector3(0.28f, 0.022f, 0.026f), Iron);
                k.Box(body, new Vector3(0, 0.6f, -0.395f), new Vector3(0.26f, 0.022f, 0.026f), Iron);
                _model.core = k.Pivot(body, "Core", new Vector3(0, 0.67f, -0.41f));
                _rig.castOrigin = _model.core;
                _rig.weakSpot = _model.core;

                // Cracks: two on the chest (most of them under the plates until phase 3), one on the waist, one across the back.
                Crack(body, new Vector3(0, 0.17f, -1f).normalized, 0.014f, true, new Vector3(0.24f, 0.98f, -0.39f), new Vector3(0.3f, 0.84f, -0.37f), new Vector3(0.36f, 0.66f, -0.35f));
                Crack(body, new Vector3(0, 0.17f, -1f).normalized, 0.012f, true, new Vector3(-0.24f, 0.62f, -0.35f), new Vector3(-0.34f, 0.74f, -0.37f), new Vector3(-0.44f, 0.72f, -0.36f));
                Crack(body, new Vector3(0, 0, -1f), 0.011f, false, new Vector3(-0.1f, 0.52f, -0.245f), new Vector3(-0.17f, 0.42f, -0.255f), new Vector3(-0.12f, 0.32f, -0.245f));
                Crack(body, new Vector3(0, 0.34f, 0.94f).normalized, 0.014f, true, new Vector3(-0.34f, 1.08f, 0.47f), new Vector3(-0.22f, 0.92f, 0.53f), new Vector3(-0.3f, 0.76f, 0.58f));

                // Shoulders: worn boulders under a lower mantle (the upper layer is armour).
                for (int s = -1; s <= 1; s += 2)
                {
                    Worn(body, new Vector3(0.64f * s, 0.98f, 0.04f), new Vector3(0.54f, 0.5f, 0.6f), Dark, new Vector3(0, 0, 10f * s));
                    Block(body, new Vector3(0.66f * s, 1.17f, 0.04f), new Vector3(0.6f, 0.15f, 0.66f), Stone, new Vector3(0, 0, -16f * s));
                    _shoulders.Add(k.Pivot(body, "Shoulder", new Vector3(0.66f * s, 1.38f, -0.05f)));
                }

                // The lock in his back, where the key is turned.
                Block(body, new Vector3(0.1f, 0.9f, 0.52f), new Vector3(0.34f, 0.4f, 0.07f), Iron, new Vector3(20f, 0, 0));
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int y = -1; y <= 1; y += 2)
                    {
                        Lump(body, new Vector3(0.1f + x * 0.13f, 0.9f + y * 0.15f, 0.55f - y * 0.05f), Vector3.one * 0.045f, IronLight);
                    }
                }

                k.Custom(body, GalioShapes.Arch, new Vector3(0.1f, 0.92f, 0.556f), new Vector3(0.1f, 0.16f, 0.02f), Ember, new Vector3(20f, 180f, 0), 0.8f);
                _model.keyhole = k.Pivot(body, "Keyhole", new Vector3(0.1f, 0.92f, 0.59f));
                return body;
            }

            /// <summary>The armour that breaks away in phase 3: the upper shoulder mantles with their moss and candles, the pectorals, the belly plates.</summary>
            private void Plates(Transform body)
            {
                var plates = Group(body, "Plates", Vector3.zero);
                _model.plates = plates;
                for (int s = -1; s <= 1; s += 2)
                {
                    // Shoulder mantles laid like roof stones: a rounded cap, a lip over the arm.
                    Plate(plates, GalioShapes.Worn, new Vector3(0.64f * s, 1.3f, 0.04f), new Vector3(0.58f, 0.17f, 0.62f), Light, new Vector3(0, 0, -14f * s));
                    Plate(plates, GalioShapes.Worn, new Vector3(0.88f * s, 1.14f, 0.02f), new Vector3(0.2f, 0.32f, 0.6f), Stone, new Vector3(0, 0, -50f * s));
                    Plate(plates, GalioShapes.Block, new Vector3(0.37f * s, 0.8f, -0.38f), new Vector3(0.3f, 0.42f, 0.14f), Stone, new Vector3(-10f, 12f * s, 3f * s));
                    Plate(plates, GalioShapes.Block, new Vector3(0.15f * s, 0.44f, -0.27f), new Vector3(0.2f, 0.13f, 0.1f), Worked, new Vector3(-6f, 8f * s, 0));
                    MossPatch(plates, new Vector3(0.58f * s, 1.4f, 0.14f), 0.26f, 20f * s);
                    WaxRun(plates, new Vector3(0.5f * s, 1.33f, -0.27f), 0.15f);
                    WaxRun(plates, new Vector3(0.76f * s, 1.29f, -0.26f), 0.09f, 0.035f);
                    Crack(plates, new Vector3(0.2f * s, 0.17f, -1f).normalized, 0.01f, false, new Vector3(0.32f * s, 0.96f, -0.46f), new Vector3(0.4f * s, 0.82f, -0.46f), new Vector3(0.36f * s, 0.68f, -0.45f));
                }

                // Candles on his left shoulder, left by those who prayed to him.
                _candles.Add(Candle(plates, new Vector3(0.53f, 1.405f, -0.12f), 0.11f, 0.026f));
                _candles.Add(Candle(plates, new Vector3(0.66f, 1.37f, -0.15f), 0.07f, 0.024f));
                _candles.Add(Candle(plates, new Vector3(0.76f, 1.345f, -0.03f), 0.13f, 0.028f));
                WaxRun(plates, new Vector3(0.63f, 1.32f, -0.27f), 0.2f, 0.05f);
            }

            /// <summary>The great iron key turned in his back, its bow rising over his left shoulder.</summary>
            private void Key(Transform body)
            {
                var dir = new Vector3(0.4f, 0.82f, 0.42f).normalized;
                var key = Group(body, "Key", new Vector3(0.1f, 0.92f, 0.56f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                _model.key = key;
                // The shaft runs from the bit inside him out to the bow.
                k.Can(key, new Vector3(0, 0.5f, 0), new Vector3(0.09f, 0.6f, 0.09f), Iron);
                Ring(key, new Vector3(0, 0.08f, 0), new Vector3(0.18f, 0.32f, 0.18f), IronLight);
                k.Can(key, new Vector3(0, 0.86f, 0), new Vector3(0.11f, 0.05f, 0.11f), Rust);
                Ring(key, new Vector3(0, 1.0f, 0), new Vector3(0.18f, 0.32f, 0.18f), IronLight);
                // The bit, buried in the lock until he falls.
                Block(key, new Vector3(0.07f, -0.14f, 0), new Vector3(0.16f, 0.16f, 0.05f), Iron);
                Block(key, new Vector3(0.15f, -0.2f, 0), new Vector3(0.06f, 0.07f, 0.05f), Rust);
                Block(key, new Vector3(0.15f, -0.09f, 0), new Vector3(0.06f, 0.05f, 0.05f), Iron);
                // The bow: an iron gate arch pierced through, a keyhole of ember in it, two lobes and a finial.
                var bow = new Vector3(0, 1.36f, 0);
                k.Custom(key, GalioShapes.Arch, bow, new Vector3(0.5f, 0.6f, 0.07f), IronLight);
                k.Custom(key, GalioShapes.Arch, bow + new Vector3(0, -0.04f, 0), new Vector3(0.3f, 0.38f, 0.08f), Deep);
                k.Custom(key, GalioShapes.Arch, bow + new Vector3(0, -0.08f, 0), new Vector3(0.08f, 0.13f, 0.09f), Ember, default, HotGlow);
                for (int s = -1; s <= 1; s += 2)
                {
                    Worn(key, bow + new Vector3(0.28f * s, -0.14f, 0), new Vector3(0.15f, 0.15f, 0.08f), Iron);
                }

                Worn(key, bow + new Vector3(0, -0.32f, 0), new Vector3(0.16f, 0.1f, 0.1f), Iron);
                k.Custom(key, GalioShapes.Horn, bow + new Vector3(0, 0.36f, 0), new Vector3(0.08f, 0.16f, 0.06f), Iron);
                Lump(key, bow + new Vector3(0.14f, 0.08f, -0.03f), new Vector3(0.09f, 0.07f, 0.02f), Rust);
                _model.keyBow = k.Pivot(key, "Bow", bow + new Vector3(0, -0.08f, -0.06f));
            }

            // ---------- Head ----------

            private void Head(Transform body)
            {
                var head = Group(body, "Head", new Vector3(0, 1.24f, -0.32f));
                head.localScale = Vector3.one * 1.22f;
                _rig.head = _model.head = head;

                // A skull of worn stone thrust forward from between the shoulders.
                Worn(head, new Vector3(0, 0.1f, 0.04f), new Vector3(0.42f, 0.36f, 0.42f), Stone);
                Worn(head, new Vector3(0, 0.22f, 0.12f), new Vector3(0.32f, 0.16f, 0.3f), Dark);

                // The brow: a heavy cornice in two angry halves, a keystone between them, a step above.
                for (int s = -1; s <= 1; s += 2)
                {
                    Block(head, new Vector3(0.13f * s, 0.18f, -0.17f), new Vector3(0.3f, 0.12f, 0.22f), Light, new Vector3(-6f, -8f * s, 13f * s));
                    // Deep sockets and the ember slits of his eyes.
                    k.Box(head, new Vector3(0.105f * s, 0.095f, -0.2f), new Vector3(0.13f, 0.075f, 0.06f), Deep, new Vector3(0, 0, 8f * s));
                    k.Box(head, new Vector3(0.105f * s, 0.098f, -0.228f), new Vector3(0.09f, 0.026f, 0.02f), Glow, new Vector3(0, 0, 10f * s), 1.0f);
                    var eye = k.Pivot(head, s < 0 ? "EyeRight" : "EyeLeft", new Vector3(0.105f * s, 0.098f, -0.245f));
                    _rig.eyes.Add(eye);
                    if (s < 0) _model.eyeRight = eye;
                    else _model.eyeLeft = eye;
                    // Cheekbones and swept-back ears.
                    Worn(head, new Vector3(0.17f * s, 0.02f, -0.15f), new Vector3(0.14f, 0.11f, 0.15f), Stone, new Vector3(0, 20f * s, 0));
                    k.Custom(head, GalioShapes.Horn, new Vector3(0.22f * s, 0.12f, 0.06f), new Vector3(0.07f, 0.2f, 0.05f), Stone, new Vector3(-62f, 0, -62f * s));
                }

                Block(head, new Vector3(0, 0.26f, -0.13f), new Vector3(0.5f, 0.06f, 0.16f), Dark);
                k.Custom(head, GalioShapes.Keystone, new Vector3(0, 0.15f, -0.255f), new Vector3(0.075f, 0.09f, 0.06f), Light, new Vector3(0, 0, 180f));
                k.Box(head, new Vector3(0, 0.155f, -0.29f), new Vector3(0.018f, 0.018f, 0.01f), Hot, new Vector3(0, 0, 45f), HotGlow);
                MossPatch(head, new Vector3(-0.08f, 0.29f, -0.1f), 0.18f, -15f);
                WaxRun(head, new Vector3(0.21f, 0.15f, -0.27f), 0.08f, 0.026f);
                WaxRun(head, new Vector3(-0.17f, 0.14f, -0.275f), 0.05f, 0.022f);

                // A broad flat nose over a muzzle; a portcullis of square teeth.
                Block(head, new Vector3(0, 0.025f, -0.245f), new Vector3(0.17f, 0.11f, 0.12f), Light);
                Lump(head, new Vector3(-0.04f, -0.005f, -0.3f), new Vector3(0.04f, 0.03f, 0.03f), Deep);
                Lump(head, new Vector3(0.04f, -0.005f, -0.3f), new Vector3(0.04f, 0.03f, 0.03f), Deep);
                Block(head, new Vector3(0, -0.055f, -0.2f), new Vector3(0.34f, 0.08f, 0.2f), Stone);
                for (int i = -2; i <= 2; i++)
                {
                    k.Custom(head, GalioShapes.Fang, new Vector3(i * 0.05f, -0.112f, -0.27f), new Vector3(0.038f, 0.07f, 0.03f), Ivory);
                }

                // The lantern in his mouth.
                k.Box(head, new Vector3(0, -0.12f, -0.19f), new Vector3(0.28f, 0.09f, 0.12f), Deep);
                Lump(head, new Vector3(0, -0.12f, -0.215f), new Vector3(0.2f, 0.07f, 0.06f), Glow, default, 0.6f);
                Lump(head, new Vector3(0, -0.12f, -0.225f), new Vector3(0.1f, 0.045f, 0.04f), Hot, default, HotGlow);
                _model.mouth = k.Pivot(head, "Mouth", new Vector3(0, -0.12f, -0.3f));

                Horns(head);
                Jaw(head);
            }

            /// <summary>A ram's horn curling back on his left; on his right only a broken stump.</summary>
            private void Horns(Transform head)
            {
                var curl = new[]
                {
                    new Vector3(0.15f, 0.24f, 0.02f), new Vector3(0.24f, 0.34f, 0.1f), new Vector3(0.32f, 0.36f, 0.22f),
                    new Vector3(0.37f, 0.26f, 0.3f), new Vector3(0.36f, 0.14f, 0.26f),
                };
                float[] widths = { 0.12f, 0.1f, 0.085f, 0.07f, 0.05f };
                for (int i = 0; i < curl.Length - 1; i++)
                {
                    var a = curl[i];
                    var b = curl[i + 1];
                    var turn = Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles;
                    k.Custom(head, GalioShapes.Horn, (a + b) * 0.5f, new Vector3(widths[i], (b - a).magnitude * 1.35f, widths[i]), i % 2 == 0 ? Dark : Stone, turn);
                }

                // The broken one: a short thick stub and a pale break.
                var stubFrom = new Vector3(-0.15f, 0.24f, 0.02f);
                var stubTo = new Vector3(-0.23f, 0.33f, 0.09f);
                var stubTurn = Quaternion.FromToRotation(Vector3.up, stubTo - stubFrom).eulerAngles;
                k.Can(head, (stubFrom + stubTo) * 0.5f, new Vector3(0.11f, 0.07f, 0.11f), Dark, stubTurn);
                Worn(head, stubTo, new Vector3(0.1f, 0.04f, 0.1f), Light, stubTurn);
            }

            /// <summary>The underbite: a jutting jaw with two tusks and a glow under the tongue.</summary>
            private void Jaw(Transform head)
            {
                var jaw = Group(head, "Jaw", new Vector3(0, -0.12f, -0.02f));
                _model.jaw = jaw;
                Block(jaw, new Vector3(0, -0.05f, -0.12f), new Vector3(0.4f, 0.12f, 0.34f), Dark);
                Worn(jaw, new Vector3(0, -0.075f, -0.27f), new Vector3(0.24f, 0.11f, 0.11f), Stone);
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Custom(jaw, GalioShapes.Horn, new Vector3(0.13f * s, 0.04f, -0.28f), new Vector3(0.06f, 0.17f, 0.06f), Ivory, new Vector3(-10f, 0, -12f * s));
                }

                for (int i = -1; i <= 1; i++)
                {
                    k.Custom(jaw, GalioShapes.Fang, new Vector3(i * 0.05f, 0.01f, -0.29f), new Vector3(0.03f, 0.05f, 0.025f), Ivory, new Vector3(0, 0, 180f));
                }

                k.Box(jaw, new Vector3(0, 0.0f, -0.16f), new Vector3(0.22f, 0.03f, 0.14f), Glow, default, 0.5f);
                MossPatch(jaw, new Vector3(0.06f, -0.12f, -0.2f), 0.1f, 0f);
            }

            // ---------- Arms ----------

            private void Arms(Transform body)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    bool weapon = s < 0;
                    var arm = Group(body, weapon ? "RightArm" : "LeftArm", new Vector3(0.8f * s, 1.02f, 0.02f), new Vector3(16f, 0, 10f * s));
                    // Shoulder ball, a bicep of rough stone, a worn elbow.
                    Worn(arm, new Vector3(0, -0.04f, 0), new Vector3(0.36f, 0.34f, 0.38f), Dark);
                    k.Custom(arm, GalioShapes.Barrel, new Vector3(0, -0.28f, 0), new Vector3(0.34f, 0.46f, 0.34f), Stone, new Vector3(0, 25f, 0));
                    Worn(arm, new Vector3(0, -0.53f, 0.03f), new Vector3(0.25f, 0.22f, 0.26f), Dark);
                    Joint(arm, new Vector3(-0.3f * s, 0, -0.95f).normalized, new Vector3(-0.1f * s, -0.33f, -0.155f), new Vector3(0.12f * s, -0.31f, -0.15f));
                    Crack(arm, new Vector3(0.5f * s, 0, -0.86f).normalized, 0.011f, weapon, new Vector3(0.07f * s, -0.14f, -0.15f), new Vector3(0.1f * s, -0.27f, -0.14f), new Vector3(0.06f * s, -0.4f, -0.15f));

                    var fore = Group(arm, weapon ? "RightForearm" : "LeftForearm", new Vector3(0, -0.56f, 0.02f));
                    // A forearm that swells to the wrist, cut with his rune.
                    k.Custom(fore, GalioShapes.Forearm, new Vector3(0, -0.24f, 0), new Vector3(0.44f, 0.5f, 0.42f), Stone, new Vector3(0, 20f, 0));
                    GateRune(fore, new Vector3(0, -0.24f, -0.212f), 0.085f, new Vector3(8f, 0, 0));

                    // The manacle: a thick riveted iron cuff, its chain snapped five links down.
                    k.Can(fore, new Vector3(0, -0.49f, 0), new Vector3(0.48f, 0.075f, 0.46f), Iron);
                    Ring(fore, new Vector3(0, -0.44f, 0), new Vector3(0.52f, 0.45f, 0.5f), IronLight);
                    Ring(fore, new Vector3(0, -0.54f, 0), new Vector3(0.52f, 0.45f, 0.5f), IronLight);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i + 0.5f) * Mathf.PI / 2f;
                        Lump(fore, new Vector3(Mathf.Sin(a) * 0.24f, -0.49f, -Mathf.Cos(a) * 0.23f), Vector3.one * 0.045f, IronLight);
                    }

                    Ring(fore, new Vector3(0.25f * s, -0.52f, 0.02f), new Vector3(0.09f, 0.4f, 0.13f), Iron, new Vector3(0, 0, 90f));
                    Chain(fore, new Vector3(0.28f * s, -0.6f, 0.03f), new Vector3(0.012f * s, -0.075f, 0.014f), 5, 0.075f, Iron);

                    // The fist: a block with dressed knuckles and a thumb.
                    Block(fore, new Vector3(0, -0.7f, -0.02f), new Vector3(0.4f, 0.34f, 0.38f), Stone);
                    for (int i = 0; i < 4; i++)
                    {
                        Worn(fore, new Vector3(-0.14f + i * 0.093f, -0.84f, -0.15f), new Vector3(0.095f, 0.085f, 0.1f), Light);
                    }

                    Worn(fore, new Vector3(-0.18f * s, -0.66f, -0.15f), new Vector3(0.1f, 0.16f, 0.1f), Light, new Vector3(0, 0, 10f * s));
                    Crack(fore, Vector3.back, 0.009f, false, new Vector3(0.06f * s, -0.6f, -0.212f), new Vector3(0.11f * s, -0.68f, -0.212f), new Vector3(0.07f * s, -0.77f, -0.212f));
                    var fist = k.Pivot(fore, "Fist", new Vector3(0, -0.76f, -0.06f));
                    if (weapon)
                    {
                        _rig.weaponArm = arm;
                        _rig.weaponTip = fist;
                        _model.armRight = arm;
                        _model.forearmRight = fore;
                        _model.fistRight = fist;
                    }
                    else
                    {
                        _rig.offArm = arm;
                        _model.armLeft = arm;
                        _model.forearmLeft = fore;
                        _model.fistLeft = fist;
                    }
                }
            }

            // ---------- Wings ----------

            /// <summary>
            /// Bat-like wings of thin stone: an arm bone to the wrist, four
            /// finger bones, membrane panels between them, built open in the
            /// wing's XY plane. The model closes them like a fan (squeezing the
            /// wing along its X) behind his shoulders, and opens them out.
            /// </summary>
            private void Wings(Transform body)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var wing = Group(body, s < 0 ? "RightWing" : "LeftWing", new Vector3(0.24f * s, 1.08f, 0.42f));
                    var w = new Vector3(0.5f * s, 0.5f, 0);
                    var tips = new[]
                    {
                        new Vector3(0.66f * s, 1.12f, 0), new Vector3(1.22f * s, 0.86f, 0), new Vector3(1.36f * s, 0.26f, 0), new Vector3(1.0f * s, -0.4f, 0),
                    };
                    var inner = new Vector3(0.12f * s, -0.52f, 0);

                    // Membrane panels: the inner panel down to the body and three fans from the wrist.
                    Panel(wing, s, "A", Dark, Vector3.zero, w, tips[3], inner);
                    Panel(wing, s, "B", Membrane, w, tips[0], tips[1]);
                    Panel(wing, s, "C", MembraneDark, w, tips[1], tips[2]);
                    Panel(wing, s, "D", Membrane, w, tips[2], tips[3]);

                    // Bones: the arm to the wrist, the fingers to the tips, claws on the tips and the wrist.
                    WingBone(wing, Vector3.zero, w, 0.13f, Dark);
                    for (int i = 0; i < tips.Length; i++) WingBone(wing, w, tips[i], 0.075f, Stone);
                    Worn(wing, Vector3.zero, new Vector3(0.18f, 0.18f, 0.16f), Dark);
                    Worn(wing, w, new Vector3(0.14f, 0.14f, 0.13f), Light);
                    k.Custom(wing, GalioShapes.Horn, w + new Vector3(0.02f * s, 0.13f, 0), new Vector3(0.07f, 0.22f, 0.06f), Ivory, new Vector3(0, 0, -14f * s));
                    k.Custom(wing, GalioShapes.Horn, tips[0] + new Vector3(0.01f * s, 0.06f, 0), new Vector3(0.05f, 0.12f, 0.04f), Ivory, new Vector3(0, 0, -20f * s));
                    MossPatch(wing, w + new Vector3(-0.08f * s, 0.07f, 0), 0.12f, 0f);
                    Crack(wing, Vector3.back, 0.011f, true, new Vector3(0.34f * s, -0.2f, -0.03f), new Vector3(0.52f * s, -0.06f, -0.03f), new Vector3(0.7f * s, -0.14f, -0.03f));
                    if (s < 0) _model.wingRight = wing;
                    else _model.wingLeft = wing;
                }

                // Folded: closed up behind the shoulders, tops leaning out and back; open: spread, raised, swept back.
                _model.wingLeftClosed = Quaternion.Euler(24f, 14f, -16f);
                _model.wingLeftOpen = Quaternion.Euler(-6f, -20f, 10f);
                _model.wingRightClosed = Quaternion.Euler(24f, -14f, 16f);
                _model.wingRightOpen = Quaternion.Euler(-6f, 20f, -10f);
                _model.wingRightSwept = Quaternion.Euler(24f, -62f, 24f);
            }

            private void Panel(Transform wing, int side, string name, Color color, params Vector3[] points)
            {
                var outline = new Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) outline[i] = new Vector2(points[i].x, points[i].y);
                var mesh = ShapeMeshes.Slab("GD_GalioWing" + name + (side < 0 ? "R" : "L"), outline);
                k.Custom(wing, mesh, new Vector3(0, 0, 0.01f), new Vector3(1f, 1f, 0.035f), color);
            }

            private void WingBone(Transform t, Vector3 from, Vector3 to, float thick, Color color)
            {
                var dir = to - from;
                var turn = Quaternion.FromToRotation(Vector3.up, dir).eulerAngles;
                k.Custom(t, GalioShapes.Horn, (from + to) * 0.5f, new Vector3(thick, dir.magnitude, thick * 0.8f), color, turn);
            }

            // ---------- Baked parts and loose stone ----------

            private void Collect(List<Renderer> renderers)
            {
                var plates = new List<Renderer>();
                var wings = new List<Renderer>();
                var heads = new List<Renderer>();
                var arms = new List<Renderer>();
                var bodies = new List<Renderer>();
                var legs = new List<Renderer>();
                var lit = new List<Mesh>();
                foreach (var r in renderers)
                {
                    var part = r.transform.parent;
                    var filter = r.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null) lit.Add(filter.sharedMesh);
                    if (part == _model.plates) plates.Add(r);
                    else if (part == _model.wingLeft || part == _model.wingRight) wings.Add(r);
                    else if (part == _rig.head || part == _model.jaw) heads.Add(r);
                    else if (part == _model.armLeft || part == _model.armRight || part == _model.forearmLeft || part == _model.forearmRight) arms.Add(r);
                    else if (part == _rig.body) bodies.Add(r);
                    else if (part == _rig.leftLeg || part == _rig.rightLeg) legs.Add(r);
                }

                // The key is not in any list: it falls out of him on its own.
                _model.plateRenderers = plates.ToArray();
                _model.wingRenderers = wings.ToArray();
                _model.headRenderers = heads.ToArray();
                _model.armRenderers = arms.ToArray();
                _model.bodyRenderers = bodies.ToArray();
                _model.legRenderers = legs.ToArray();
                _model.litMeshes = lit.ToArray();
            }

            private void LoosePieces()
            {
                var stones = new[] { Stone, Light, Dark, Stone };
                var pieces = new GalioPieces();
                pieces.Add(GalioPieces.Kind.Chip, WorldMeshes.Rock(1), 22, new Vector3(0.075f, 0.06f, 0.07f), stones, 0.35f);
                pieces.Add(GalioPieces.Kind.Grit, MeshFactory.Primitive(PrimitiveType.Cube), 22, new Vector3(0.03f, 0.028f, 0.03f), new[] { Light, Stone, MossDark }, 0.4f);
                for (int i = 0; i < _fragments.Count; i++)
                {
                    pieces.AddShaped(GalioPieces.Kind.Fragment, _fragmentMeshes[i], Matrix4x4.Scale(_fragmentSizes[i]), _fragmentColors[i]);
                }

                pieces.Add(GalioPieces.Kind.Rubble, WorldMeshes.Rock(3), 18, new Vector3(0.2f, 0.15f, 0.18f), new[] { Stone, Dark, Light, Stone, MossDark }, 0.3f);
                pieces.Add(GalioPieces.Kind.Rubble, GalioShapes.Worn, 8, new Vector3(0.2f, 0.13f, 0.16f), new[] { Light, Stone, Dark }, 0.25f);
                pieces.Seal(_root, _kit.Art.toonBaked).name = "Pieces";
                _model.pieces = pieces;

                var orbit = new GalioPieces();
                orbit.Add(GalioPieces.Kind.Orbit, WorldMeshes.Rock(4), 8, new Vector3(0.14f, 0.11f, 0.12f), new[] { Dark, Stone, Light }, 0.35f);
                orbit.Seal(_root, _kit.Art.toonBaked).name = "Orbit";
                _model.orbit = orbit;
            }
        }
    }
}
