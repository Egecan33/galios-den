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
    /// gorilla arms over short legs that are carved columns on square plinths;
    /// a small head sunk between the shoulders under a heavy brow cornice,
    /// with an underbite, two tusks and a portcullis of teeth round a lantern
    /// of ember light; one curled horn, the other broken off. Bat-like stone
    /// wings fold back along his spine and open in the later phases. A pointed
    /// gate arch is cut into his chest, its portcullis barring an ember core.
    /// A giant iron key is turned in a lock in his back, its bow rising over
    /// his left shoulder: the den is locked through him. Iron manacles with
    /// broken chains on both wrists and one ankle; moss on every ledge; old
    /// candle stubs and wax runs on his shoulder and brow; rune light leaking
    /// through his cracks. Violet-grey crypt stone, black iron and warm ember,
    /// no gold.
    ///
    /// Shapes are recorded on pivots and baked into one vertex-coloured mesh
    /// per moving part (EnemyKit); with his loose stone, his orbit, his light
    /// and his shadow that is 18 renderers for a few hundred shapes.
    /// </summary>
    public static class GalioBuilder
    {
        public const string Name = "GatekeeperGalio";

        /// <summary>World scale of the rig: about 4.5 m tall, the den's tallest common boss.</summary>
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
            private static readonly Color Bone = Palette.Hex(0xD9CFBF);
            private static readonly Color Membrane = Palette.Hex(0x6C6280);

            private readonly ModelKit _kit;
            private readonly EnemyKit k = new EnemyKit();
            private readonly HashSet<Transform> _groups = new HashSet<Transform>();
            private readonly List<Transform> _runes = new List<Transform>();
            private readonly List<float> _runeSizes = new List<float>();
            private readonly List<Transform> _shoulders = new List<Transform>();
            private readonly List<Transform> _candles = new List<Transform>();
            private readonly List<Vector3> _floorCandles = new List<Vector3>();
            private readonly List<Matrix4x4> _fragments = new List<Matrix4x4>();
            private readonly List<Vector3> _fragmentSizes = new List<Vector3>();
            private readonly List<Color> _fragmentColors = new List<Color>();
            private CharacterRig _rig;
            private GalioModel _model;
            private Transform _root;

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
                _rig.hunch = 8f;
                _rig.bobSpeed = 0.22f;
                _rig.bobAmplitude = 0.012f;
                _rig.breathRate = 0.22f;
                _rig.breathDepth = 0.02f;
                _rig.lookAround = 6f;
                _rig.weightShift = 0.008f;
                _rig.weaponRest = new Vector3(8f, 0, -8f);
                _rig.weaponRaised = new Vector3(196f, 0, -16f);
                _rig.weaponStruck = new Vector3(72f, 0, -4f);
                _root.localScale = Vector3.one * Scale;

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

            private void Rock(Transform t, int variant, Vector3 at, Vector3 size, Color color, Vector3 euler = default) =>
                k.Custom(t, WorldMeshes.Rock(variant), at, size, color, euler);

            /// <summary>A glowing fissure: a dark split with ember light at its bottom, following <paramref name="points"/> on a surface facing <paramref name="normal"/>.</summary>
            private void Crack(Transform t, Vector3 normal, float width, bool sprite, params Vector3[] points)
            {
                for (int i = 0; i < points.Length - 1; i++)
                {
                    var a = points[i];
                    var b = points[i + 1];
                    var dir = b - a;
                    var turn = Quaternion.LookRotation(normal, dir).eulerAngles;
                    var mid = (a + b) * 0.5f;
                    k.Box(t, mid, new Vector3(width * 2.6f, dir.magnitude * 1.08f, 0.02f), Deep, turn);
                    k.Box(t, mid + normal * 0.008f, new Vector3(width, dir.magnitude, 0.022f), Ember, turn, 2.2f);
                }

                if (sprite) Rune(t, points[points.Length / 2] + normal * 0.03f, 0.16f);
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
                k.Box(t, face + turn * new Vector3(-0.27f * s, -0.12f * s, 0), new Vector3(0.11f * s, 0.56f * s, 0.02f), Glow, euler, 2.4f);
                k.Box(t, face + turn * new Vector3(0.27f * s, -0.12f * s, 0), new Vector3(0.11f * s, 0.56f * s, 0.02f), Glow, euler, 2.4f);
                k.Box(t, face + turn * new Vector3(-0.14f * s, 0.27f * s, 0), new Vector3(0.11f * s, 0.4f * s, 0.02f), Glow, (turn * Quaternion.Euler(0, 0, -42f)).eulerAngles, 2.4f);
                k.Box(t, face + turn * new Vector3(0.14f * s, 0.27f * s, 0), new Vector3(0.11f * s, 0.4f * s, 0.02f), Glow, (turn * Quaternion.Euler(0, 0, 42f)).eulerAngles, 2.4f);
                k.Box(t, face + turn * new Vector3(0, -0.02f * s, 0), new Vector3(0.13f * s, 0.13f * s, 0.02f), Hot, (turn * Quaternion.Euler(0, 0, 45f)).eulerAngles, 3f);
                k.Box(t, face + turn * new Vector3(0, -0.22f * s, 0), new Vector3(0.07f * s, 0.2f * s, 0.02f), Hot, euler, 3f);
                if (sprite) Rune(t, face + turn * new Vector3(0, 0, -0.03f), s * 1.5f);
            }

            /// <summary>A cushion of moss on a ledge: dark underneath, bright on top, a few loose tufts.</summary>
            private void MossPatch(Transform t, Vector3 at, float size, float yaw = 0f)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                k.Ball(t, at, new Vector3(size, size * 0.3f, size * 0.75f), MossDark, new Vector3(0, yaw, 0));
                k.Ball(t, at + turn * new Vector3(size * 0.12f, size * 0.08f, -size * 0.05f), new Vector3(size * 0.7f, size * 0.26f, size * 0.55f), Moss, new Vector3(0, yaw + 20f, 0));
                k.Ball(t, at + turn * new Vector3(-size * 0.38f, size * 0.02f, size * 0.12f), new Vector3(size * 0.38f, size * 0.2f, size * 0.32f), Moss, new Vector3(0, yaw, 0));
                // A strand hanging over the edge.
                k.Ball(t, at + turn * new Vector3(size * 0.2f, -size * 0.18f, -size * 0.36f), new Vector3(size * 0.16f, size * 0.38f, size * 0.12f), MossDark);
            }

            /// <summary>A run of old wax hanging from <paramref name="at"/>, <paramref name="length"/> long.</summary>
            private void WaxRun(Transform t, Vector3 at, float length, float width = 0.045f)
            {
                k.Ball(t, at, new Vector3(width * 1.8f, width * 0.6f, width * 1.4f), Wax);
                k.Custom(t, GalioShapes.Drip, at - new Vector3(0, length * 0.5f, 0), new Vector3(width, length, width), Wax);
            }

            /// <summary>A candle stub in a pool of its own wax; returns the flame's anchor.</summary>
            private Transform Candle(Transform t, Vector3 at, float height, float radius)
            {
                k.Ball(t, at, new Vector3(radius * 3.2f, radius * 0.7f, radius * 2.8f), Wax);
                k.Can(t, at + new Vector3(0, height * 0.5f, 0), new Vector3(radius * 2f, height * 0.5f, radius * 2f), Wax);
                k.Ball(t, at + new Vector3(radius * 0.6f, height * 0.7f, -radius), new Vector3(radius * 0.7f, height * 0.6f, radius * 0.7f), Wax);
                k.Box(t, at + new Vector3(0, height + 0.012f, 0), new Vector3(0.008f, 0.025f, 0.008f), Deep);
                return k.Pivot(t, "Flame", at + new Vector3(0, height + 0.05f, 0));
            }

            /// <summary>Chain links from <paramref name="from"/>, one every <paramref name="step"/>, alternating their turn.</summary>
            private void Chain(Transform t, Vector3 from, Vector3 step, int links, float size, Color color)
            {
                var along = Quaternion.FromToRotation(Vector3.down, step.normalized);
                for (int i = 0; i < links; i++)
                {
                    var turn = along * Quaternion.Euler(90, i % 2 == 0 ? 0 : 90, 0);
                    k.Ring(t, from + step * i, new Vector3(size * 0.7f, size * 1.3f, size * 1.15f), i == links - 1 ? Rust : color, turn.eulerAngles);
                }
            }

            /// <summary>A plate that breaks away in phase 3: baked with the plates, and recorded as a loose fragment of the same shape.</summary>
            private void Plate(Transform plates, Vector3 at, Vector3 size, Color color, Vector3 euler)
            {
                Block(plates, at, size, color, euler);
                _fragments.Add(Matrix4x4.TRS(at, Quaternion.Euler(euler), Vector3.one));
                _fragmentSizes.Add(size);
                _fragmentColors.Add(color);
            }

            // ---------- Rubble ----------

            /// <summary>The broken masonry he stands in: rocks, cut blocks, a fallen column drum, a skull, two candles.</summary>
            private void Rubble()
            {
                var t = _root;
                float[] rocks =
                {
                    // x, z, size, variant
                    -0.72f, -0.18f, 0.26f, 0, 0.78f, -0.05f, 0.3f, 1, -0.5f, 0.42f, 0.22f, 2, 0.58f, 0.46f, 0.24f, 3,
                    -0.18f, 0.62f, 0.2f, 4, 0.92f, -0.42f, 0.16f, 5, -0.95f, -0.5f, 0.14f, 1, 0.3f, -0.62f, 0.12f, 2,
                    -0.42f, -0.62f, 0.11f, 3, 1.02f, 0.2f, 0.18f, 4,
                };
                for (int i = 0; i < rocks.Length; i += 4)
                {
                    float size = rocks[i + 2];
                    var tone = i % 8 == 0 ? Dark : i % 12 == 0 ? Light : Stone;
                    Rock(t, (int)rocks[i + 3], new Vector3(rocks[i], size * 0.32f, rocks[i + 1]), new Vector3(size * 1.2f, size * 0.8f, size), tone, new Vector3(0, i * 37f, 0));
                }

                Block(t, new Vector3(-0.86f, 0.07f, 0.12f), new Vector3(0.3f, 0.15f, 0.2f), Light, new Vector3(4f, 28f, 8f));
                Block(t, new Vector3(0.7f, 0.06f, 0.3f), new Vector3(0.26f, 0.13f, 0.18f), Stone, new Vector3(-6f, -18f, 0));
                Block(t, new Vector3(0.62f, 0.17f, 0.34f), new Vector3(0.2f, 0.1f, 0.15f), Dark, new Vector3(0, 12f, -10f));
                // A fallen column drum.
                k.Custom(t, GalioShapes.Column, new Vector3(-0.66f, 0.11f, 0.72f), new Vector3(0.24f, 0.36f, 0.24f), Stone, new Vector3(0, 30f, 90f));
                MossPatch(t, new Vector3(-0.74f, 0.2f, -0.16f), 0.18f, 30f);
                MossPatch(t, new Vector3(0.8f, 0.22f, -0.04f), 0.2f, -20f);

                // A skull, and two candles left at his feet like offerings.
                var skull = new Vector3(0.5f, 0.07f, -0.66f);
                k.Ball(t, skull, new Vector3(0.12f, 0.11f, 0.13f), Bone, new Vector3(0, -25f, 0));
                k.Box(t, skull + new Vector3(-0.01f, -0.04f, -0.05f), new Vector3(0.08f, 0.05f, 0.06f), Bone, new Vector3(0, -25f, 0));
                k.Ball(t, skull + new Vector3(-0.04f, 0.01f, -0.055f), Vector3.one * 0.035f, Deep);
                k.Ball(t, skull + new Vector3(0.015f, 0.01f, -0.06f), Vector3.one * 0.035f, Deep);
                var c1 = Candle(t, new Vector3(-0.56f, 0f, -0.62f), 0.1f, 0.025f);
                var c2 = Candle(t, new Vector3(-0.44f, 0f, -0.7f), 0.06f, 0.022f);
                _floorCandles.Add(c1.localPosition);
                _floorCandles.Add(c2.localPosition);
            }

            // ---------- Legs: carved columns on plinths ----------

            private void Legs()
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var leg = Group(_root, s < 0 ? "RightLeg" : "LeftLeg", new Vector3(0.34f * s, 0.92f, 0.02f));
                    if (s < 0) _rig.rightLeg = _model.legRight = leg;
                    else _rig.leftLeg = _model.legLeft = leg;

                    // A thigh of rough stone with a dressed block strapped on its front.
                    k.Custom(leg, GalioShapes.Barrel, new Vector3(0, -0.15f, 0), new Vector3(0.44f, 0.4f, 0.46f), Stone, new Vector3(0, 18f * s, 0));
                    Block(leg, new Vector3(0.02f * s, -0.1f, -0.2f), new Vector3(0.3f, 0.24f, 0.1f), Light, new Vector3(-8f, 6f * s, 0));
                    Crack(leg, Vector3.back, 0.016f, s > 0, new Vector3(0.1f * s, -0.04f, -0.252f), new Vector3(0.04f * s, -0.12f, -0.256f), new Vector3(0.08f * s, -0.2f, -0.254f));
                    // The knee: a worn boulder.
                    Worn(leg, new Vector3(0, -0.42f, -0.04f), new Vector3(0.3f, 0.24f, 0.32f), Dark, new Vector3(0, 10f * s, 0));
                    // The shin is a fluted column between a capital and a base.
                    k.Custom(leg, GalioShapes.Torus, new Vector3(0, -0.52f, 0), new Vector3(0.34f, 0.07f, 0.34f), Light);
                    k.Custom(leg, GalioShapes.Column, new Vector3(0, -0.665f, 0), new Vector3(0.27f, 0.23f, 0.27f), Stone);
                    k.Custom(leg, GalioShapes.Torus, new Vector3(0, -0.79f, 0), new Vector3(0.36f, 0.06f, 0.36f), Light);
                    // The foot is a square plinth with three claws over its front edge.
                    Block(leg, new Vector3(0, -0.86f, -0.05f), new Vector3(0.44f, 0.13f, 0.52f), Dark);
                    for (int c = -1; c <= 1; c++)
                    {
                        k.Custom(leg, GalioShapes.Fang, new Vector3(c * 0.13f, -0.87f, -0.34f), new Vector3(0.08f, 0.14f, 0.07f), Bone, new Vector3(100f, 0, 0));
                    }

                    if (s > 0)
                    {
                        // A shackle on the left ankle, its chain broken on the floor.
                        k.Can(leg, new Vector3(0, -0.74f, 0), new Vector3(0.34f, 0.04f, 0.34f), Iron);
                        k.Ring(leg, new Vector3(0, -0.715f, 0), new Vector3(0.36f, 0.3f, 0.36f), IronLight);
                        Chain(leg, new Vector3(0.14f, -0.79f, 0.12f), new Vector3(0.05f, -0.035f, 0.075f), 3, 0.07f, Iron);
                    }
                    else
                    {
                        MossPatch(leg, new Vector3(0.02f, -0.79f, -0.17f), 0.12f, 10f);
                    }
                }
            }

            // ---------- Torso ----------

            private Transform Body()
            {
                var body = Group(_root, "Body", new Vector3(0, 0.92f, 0));
                _rig.body = _model.body = body;

                // Pelvis and a belt of arch stones with a great keystone in front.
                Block(body, new Vector3(0, 0.07f, 0.02f), new Vector3(0.74f, 0.3f, 0.5f), Dark);
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f) * 30f;
                    if (a > 345f || a < 15f) continue;
                    float r = a * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(r) * 0.4f, 0.24f, -Mathf.Cos(r) * 0.3f + 0.03f);
                    k.Custom(body, GalioShapes.Voussoir, at, new Vector3(0.21f, 0.15f, 0.09f), i % 2 == 0 ? Light : Stone, new Vector3(0, -a, 0));
                }

                k.Custom(body, GalioShapes.Keystone, new Vector3(0, 0.2f, -0.29f), new Vector3(0.22f, 0.26f, 0.12f), Light);
                GateRune(body, new Vector3(0, 0.22f, -0.355f), 0.1f, Vector3.zero);

                // The waist, the hunched chest and the hump of his back with a ridge of spine stones.
                k.Custom(body, GalioShapes.Barrel, new Vector3(0, 0.44f, 0.03f), new Vector3(0.66f, 0.38f, 0.5f), Stone);
                Block(body, new Vector3(0, 0.78f, 0.04f), new Vector3(1.0f, 0.56f, 0.62f), Stone, new Vector3(-4f, 0, 0));
                Block(body, new Vector3(0, 0.98f, 0.1f), new Vector3(1.12f, 0.3f, 0.56f), Dark);
                Block(body, new Vector3(0, 0.9f, 0.28f), new Vector3(0.94f, 0.52f, 0.42f), Dark, new Vector3(14f, 0, 0));
                for (int i = 0; i < 5; i++)
                {
                    var at = new Vector3(0, 0.42f + i * 0.15f, 0.44f + Mathf.Sin(i * 0.7f) * 0.05f);
                    Worn(body, at, new Vector3(0.13f, 0.11f, 0.12f), i % 2 == 0 ? Light : Stone, new Vector3(20f, 45f, 0));
                }

                // The gate arch: a dressed frame, a dark recess, the core behind a portcullis.
                k.Custom(body, GalioShapes.Arch, new Vector3(0, 0.8f, -0.29f), new Vector3(0.5f, 0.54f, 0.06f), Light);
                k.Custom(body, GalioShapes.Arch, new Vector3(0, 0.78f, -0.31f), new Vector3(0.36f, 0.42f, 0.04f), Deep);
                for (int i = -1; i <= 1; i += 2)
                {
                    k.Box(body, new Vector3(i * 0.205f, 0.82f, -0.325f), new Vector3(0.014f, 0.05f, 0.012f), Deep, new Vector3(0, 0, -i * 30f));
                    k.Box(body, new Vector3(i * 0.135f, 0.98f, -0.325f), new Vector3(0.014f, 0.05f, 0.012f), Deep, new Vector3(0, 0, -i * 55f));
                }

                k.Custom(body, GalioShapes.Keystone, new Vector3(0, 1.06f, -0.33f), new Vector3(0.11f, 0.13f, 0.08f), Light);
                k.Ball(body, new Vector3(0, 0.75f, -0.31f), new Vector3(0.26f, 0.3f, 0.05f), Glow, default, 2.4f);
                k.Custom(body, ShapeMeshes.Gem, new Vector3(0, 0.75f, -0.32f), new Vector3(0.14f, 0.18f, 0.08f), Hot, new Vector3(-90f, 0, 0), 3f);
                for (int i = -1; i <= 1; i++)
                {
                    k.Box(body, new Vector3(i * 0.085f, 0.75f, -0.345f), new Vector3(0.024f, 0.36f, 0.03f), Iron);
                    k.Custom(body, GalioShapes.Fang, new Vector3(i * 0.085f, 0.56f, -0.345f), new Vector3(0.03f, 0.05f, 0.03f), IronLight);
                }

                k.Box(body, new Vector3(0, 0.84f, -0.348f), new Vector3(0.3f, 0.022f, 0.026f), Iron);
                k.Box(body, new Vector3(0, 0.67f, -0.348f), new Vector3(0.28f, 0.022f, 0.026f), Iron);
                _model.core = k.Pivot(body, "Core", new Vector3(0, 0.75f, -0.36f));
                _rig.castOrigin = _model.core;
                _rig.weakSpot = _model.core;

                // Cracks across the chest, most of them under the plates until phase 3.
                Crack(body, Vector3.back, 0.018f, true, new Vector3(0.22f, 0.96f, -0.315f), new Vector3(0.3f, 0.86f, -0.315f), new Vector3(0.27f, 0.72f, -0.315f), new Vector3(0.36f, 0.6f, -0.315f));
                Crack(body, Vector3.back, 0.016f, true, new Vector3(-0.22f, 0.66f, -0.315f), new Vector3(-0.31f, 0.78f, -0.315f), new Vector3(-0.42f, 0.74f, -0.315f));
                Crack(body, Vector3.back, 0.014f, false, new Vector3(-0.12f, 0.5f, -0.255f), new Vector3(-0.2f, 0.42f, -0.24f), new Vector3(-0.15f, 0.32f, -0.24f));
                Crack(body, Vector3.forward, 0.018f, true, new Vector3(-0.3f, 1.0f, 0.5f), new Vector3(-0.2f, 0.86f, 0.5f), new Vector3(-0.28f, 0.72f, 0.5f));

                // Shoulders: worn boulders under a lower mantle of slabs (the upper layer is armour).
                for (int s = -1; s <= 1; s += 2)
                {
                    Worn(body, new Vector3(0.62f * s, 0.92f, 0.06f), new Vector3(0.5f, 0.48f, 0.58f), Dark, new Vector3(0, 0, 10f * s));
                    Block(body, new Vector3(0.66f * s, 1.12f, 0.06f), new Vector3(0.6f, 0.15f, 0.66f), Stone, new Vector3(0, 0, -16f * s));
                    _shoulders.Add(k.Pivot(body, "Shoulder", new Vector3(0.66f * s, 1.3f, -0.05f)));
                }

                // The lock in his back, where the key is turned.
                Block(body, new Vector3(0.08f, 0.88f, 0.5f), new Vector3(0.34f, 0.4f, 0.07f), Iron, new Vector3(14f, 0, 0));
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int y = -1; y <= 1; y += 2)
                    {
                        k.Ball(body, new Vector3(0.08f + x * 0.13f, 0.88f + y * 0.16f, 0.53f - y * 0.04f), Vector3.one * 0.04f, IronLight);
                    }
                }

                k.Custom(body, GalioShapes.Arch, new Vector3(0.08f, 0.9f, 0.535f), new Vector3(0.1f, 0.16f, 0.02f), Ember, new Vector3(14f, 180f, 0), 2.6f);
                _model.keyhole = k.Pivot(body, "Keyhole", new Vector3(0.08f, 0.9f, 0.57f));
                return body;
            }

            /// <summary>The armour that breaks away in phase 3: the upper shoulder mantles with their moss and candles, the pectorals, the belly plates.</summary>
            private void Plates(Transform body)
            {
                var plates = Group(body, "Plates", Vector3.zero);
                _model.plates = plates;
                for (int s = -1; s <= 1; s += 2)
                {
                    Plate(plates, new Vector3(0.64f * s, 1.25f, 0.04f), new Vector3(0.58f, 0.14f, 0.62f), Light, new Vector3(0, 0, -12f * s));
                    Plate(plates, new Vector3(0.84f * s, 1.12f, 0.02f), new Vector3(0.2f, 0.3f, 0.6f), Stone, new Vector3(0, 0, -40f * s));
                    Plate(plates, new Vector3(0.36f * s, 0.84f, -0.3f), new Vector3(0.3f, 0.44f, 0.16f), Stone, new Vector3(4f, 12f * s, 3f * s));
                    Plate(plates, new Vector3(0.14f * s, 0.46f, -0.27f), new Vector3(0.22f, 0.14f, 0.1f), Light, new Vector3(-6f, 8f * s, 0));
                    MossPatch(plates, new Vector3(0.6f * s, 1.33f, 0.1f), 0.26f, 20f * s);
                    WaxRun(plates, new Vector3(0.52f * s, 1.2f, -0.3f), 0.12f);
                    WaxRun(plates, new Vector3(0.72f * s, 1.17f, -0.27f), 0.08f, 0.035f);
                    Crack(plates, Vector3.back, 0.012f, false, new Vector3(0.3f * s, 0.98f, -0.385f), new Vector3(0.38f * s, 0.86f, -0.388f), new Vector3(0.34f * s, 0.74f, -0.386f));
                }

                // Candles on his left shoulder, left by those who prayed to him.
                _candles.Add(Candle(plates, new Vector3(0.52f, 1.31f, -0.14f), 0.11f, 0.026f));
                _candles.Add(Candle(plates, new Vector3(0.66f, 1.3f, -0.18f), 0.07f, 0.024f));
                _candles.Add(Candle(plates, new Vector3(0.75f, 1.29f, -0.04f), 0.13f, 0.028f));
                WaxRun(plates, new Vector3(0.6f, 1.22f, -0.31f), 0.16f, 0.05f);
            }

            /// <summary>The great iron key turned in his back, its bow over his left shoulder.</summary>
            private void Key(Transform body)
            {
                var dir = new Vector3(0.42f, 0.78f, 0.46f).normalized;
                var key = Group(body, "Key", new Vector3(0.08f, 0.9f, 0.55f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                _model.key = key;
                // The shaft runs from the bit inside him out to the bow.
                k.Can(key, new Vector3(0, 0.36f, 0), new Vector3(0.075f, 0.56f, 0.075f), Iron);
                k.Can(key, new Vector3(0, 0.05f, 0), new Vector3(0.11f, 0.03f, 0.11f), IronLight);
                k.Can(key, new Vector3(0, 0.78f, 0), new Vector3(0.12f, 0.035f, 0.12f), IronLight);
                k.Ring(key, new Vector3(0, 0.66f, 0), new Vector3(0.12f, 0.25f, 0.12f), Rust);
                // The bit, buried in the lock until he falls.
                Block(key, new Vector3(0.07f, -0.14f, 0), new Vector3(0.16f, 0.16f, 0.05f), Iron);
                Block(key, new Vector3(0.15f, -0.2f, 0), new Vector3(0.06f, 0.07f, 0.05f), Rust);
                Block(key, new Vector3(0.15f, -0.09f, 0), new Vector3(0.06f, 0.05f, 0.05f), Iron);
                // The bow: an iron ring around a gate arch, its keyhole lit.
                var bowAt = new Vector3(0, 1.02f, 0);
                k.Ring(key, bowAt, new Vector3(0.44f, 0.5f, 0.44f), Iron, new Vector3(90f, 0, 0));
                k.Ring(key, bowAt, new Vector3(0.36f, 0.35f, 0.36f), IronLight, new Vector3(90f, 0, 0));
                k.Custom(key, GalioShapes.Arch, bowAt + new Vector3(0, -0.01f, 0), new Vector3(0.2f, 0.24f, 0.045f), Iron);
                k.Custom(key, GalioShapes.Arch, bowAt + new Vector3(0, -0.03f, 0), new Vector3(0.09f, 0.12f, 0.05f), Ember, default, 2.4f);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                    k.Ball(key, bowAt + new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0), new Vector3(0.07f, 0.07f, 0.06f), IronLight);
                }

                k.Cone(key, bowAt + new Vector3(0, 0.27f, 0), new Vector3(0.08f, 0.1f, 0.05f), Iron);
                _model.keyBow = k.Pivot(key, "Bow", bowAt + new Vector3(0, -0.03f, -0.04f));
            }

            // ---------- Head ----------

            private void Head(Transform body)
            {
                var head = Group(body, "Head", new Vector3(0, 1.08f, -0.22f));
                _rig.head = _model.head = head;

                // A small skull of worn stone, sunk between the shoulders.
                Worn(head, new Vector3(0, 0.1f, 0.04f), new Vector3(0.42f, 0.36f, 0.42f), Stone);
                Worn(head, new Vector3(0, 0.22f, 0.12f), new Vector3(0.32f, 0.16f, 0.3f), Dark);

                // The brow: a heavy cornice in two angry halves, a keystone between them, a step above.
                for (int s = -1; s <= 1; s += 2)
                {
                    Block(head, new Vector3(0.13f * s, 0.18f, -0.17f), new Vector3(0.3f, 0.12f, 0.22f), Light, new Vector3(-6f, -8f * s, 13f * s));
                    // Deep sockets and the ember slits of his eyes.
                    k.Box(head, new Vector3(0.105f * s, 0.095f, -0.2f), new Vector3(0.13f, 0.075f, 0.06f), Deep, new Vector3(0, 0, 8f * s));
                    k.Box(head, new Vector3(0.105f * s, 0.098f, -0.228f), new Vector3(0.09f, 0.026f, 0.02f), Hot, new Vector3(0, 0, 10f * s), 3f);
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
                k.Box(head, new Vector3(0, 0.155f, -0.29f), new Vector3(0.018f, 0.018f, 0.01f), Hot, new Vector3(0, 0, 45f), 3f);
                MossPatch(head, new Vector3(-0.08f, 0.29f, -0.1f), 0.18f, -15f);
                WaxRun(head, new Vector3(0.21f, 0.13f, -0.27f), 0.09f, 0.03f);
                WaxRun(head, new Vector3(-0.17f, 0.12f, -0.275f), 0.06f, 0.026f);

                // A broad flat nose over a muzzle; a portcullis of square teeth.
                Block(head, new Vector3(0, 0.025f, -0.245f), new Vector3(0.17f, 0.11f, 0.12f), Light);
                k.Ball(head, new Vector3(-0.04f, -0.005f, -0.3f), new Vector3(0.04f, 0.03f, 0.03f), Deep);
                k.Ball(head, new Vector3(0.04f, -0.005f, -0.3f), new Vector3(0.04f, 0.03f, 0.03f), Deep);
                Block(head, new Vector3(0, -0.055f, -0.2f), new Vector3(0.34f, 0.08f, 0.2f), Stone);
                for (int i = -2; i <= 2; i++)
                {
                    k.Custom(head, GalioShapes.Fang, new Vector3(i * 0.05f, -0.112f, -0.27f), new Vector3(0.038f, 0.07f, 0.03f), Bone);
                }

                // The lantern in his mouth.
                k.Box(head, new Vector3(0, -0.12f, -0.19f), new Vector3(0.28f, 0.09f, 0.12f), Deep);
                k.Ball(head, new Vector3(0, -0.12f, -0.215f), new Vector3(0.2f, 0.07f, 0.06f), Glow, default, 2.6f);
                k.Ball(head, new Vector3(0, -0.12f, -0.225f), new Vector3(0.1f, 0.045f, 0.04f), Hot, default, 3f);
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
                    k.Custom(jaw, GalioShapes.Horn, new Vector3(0.13f * s, 0.04f, -0.28f), new Vector3(0.06f, 0.17f, 0.06f), Bone, new Vector3(-10f, 0, -12f * s));
                }

                for (int i = -1; i <= 1; i++)
                {
                    k.Custom(jaw, GalioShapes.Fang, new Vector3(i * 0.05f, 0.01f, -0.29f), new Vector3(0.03f, 0.05f, 0.025f), Bone, new Vector3(0, 0, 180f));
                }

                k.Box(jaw, new Vector3(0, 0.0f, -0.16f), new Vector3(0.22f, 0.03f, 0.14f), Glow, default, 2f);
                MossPatch(jaw, new Vector3(0.06f, -0.12f, -0.2f), 0.1f, 0f);
            }

            // ---------- Arms ----------

            private void Arms(Transform body)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    bool weapon = s < 0;
                    var arm = Group(body, weapon ? "RightArm" : "LeftArm", new Vector3(0.76f * s, 0.96f, 0.04f), new Vector3(8f, 0, 8f * s));
                    // Shoulder ball, a bicep of rough stone, a worn elbow.
                    Worn(arm, new Vector3(0, -0.04f, 0), new Vector3(0.34f, 0.32f, 0.36f), Dark);
                    k.Custom(arm, GalioShapes.Barrel, new Vector3(0, -0.27f, 0), new Vector3(0.32f, 0.42f, 0.32f), Stone, new Vector3(0, 25f, 0));
                    Worn(arm, new Vector3(0, -0.5f, 0.02f), new Vector3(0.23f, 0.2f, 0.24f), Dark);
                    Crack(arm, new Vector3(0.6f * s, 0, -0.8f), 0.012f, weapon, new Vector3(0.06f * s, -0.16f, -0.15f), new Vector3(0.1f * s, -0.26f, -0.13f), new Vector3(0.07f * s, -0.36f, -0.14f));

                    var fore = Group(arm, weapon ? "RightForearm" : "LeftForearm", new Vector3(0, -0.52f, 0.02f));
                    // A forearm that swells to the wrist, banded like a bracer and cut with his rune.
                    k.Custom(fore, GalioShapes.Forearm, new Vector3(0, -0.24f, 0), new Vector3(0.42f, 0.48f, 0.4f), Stone, new Vector3(0, 20f, 0));
                    k.Custom(fore, GalioShapes.Torus, new Vector3(0, -0.08f, 0), new Vector3(0.36f, 0.08f, 0.35f), Light);
                    GateRune(fore, new Vector3(0, -0.27f, -0.205f), 0.085f, new Vector3(8f, 0, 0), weapon || s > 0);

                    // The manacle: a thick iron cuff, riveted, its chain snapped three links down.
                    k.Can(fore, new Vector3(0, -0.47f, 0), new Vector3(0.47f, 0.075f, 0.45f), Iron);
                    k.Ring(fore, new Vector3(0, -0.41f, 0), new Vector3(0.48f, 0.3f, 0.46f), IronLight);
                    k.Ring(fore, new Vector3(0, -0.53f, 0), new Vector3(0.48f, 0.3f, 0.46f), IronLight);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        k.Ball(fore, new Vector3(Mathf.Sin(a) * 0.235f, -0.47f, -Mathf.Cos(a) * 0.225f), Vector3.one * 0.035f, IronLight);
                    }

                    k.Ring(fore, new Vector3(0.24f * s, -0.5f, 0.02f), new Vector3(0.08f, 0.15f, 0.12f), Iron, new Vector3(0, 0, 90f));
                    Chain(fore, new Vector3(0.27f * s, -0.58f, 0.03f), new Vector3(0.015f * s, -0.075f, 0.02f), 3, 0.075f, Iron);

                    // The fist: a block with dressed knuckles and a thumb.
                    Block(fore, new Vector3(0, -0.68f, -0.02f), new Vector3(0.38f, 0.32f, 0.36f), Stone);
                    for (int i = 0; i < 4; i++)
                    {
                        Worn(fore, new Vector3(-0.135f + i * 0.09f, -0.81f, -0.15f), new Vector3(0.09f, 0.08f, 0.1f), Light);
                    }

                    Worn(fore, new Vector3(-0.17f * s, -0.66f, -0.14f), new Vector3(0.1f, 0.16f, 0.1f), Light, new Vector3(0, 0, 10f * s));
                    Crack(fore, Vector3.back, 0.01f, false, new Vector3(0.05f * s, -0.58f, -0.2f), new Vector3(0.1f * s, -0.66f, -0.2f), new Vector3(0.06f * s, -0.74f, -0.2f));
                    var fist = k.Pivot(fore, "Fist", new Vector3(0, -0.74f, -0.06f));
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
            /// finger bones, membrane panels between them. Built open in the
            /// wing's XY plane; the model turns them between folded (swept back
            /// along his spine) and spread.
            /// </summary>
            private void Wings(Transform body)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var wing = Group(body, s < 0 ? "RightWing" : "LeftWing", new Vector3(0.26f * s, 1.02f, 0.38f));
                    var w = new Vector3(0.5f * s, 0.5f, 0);
                    var tips = new[]
                    {
                        new Vector3(0.66f * s, 1.12f, 0), new Vector3(1.22f * s, 0.86f, 0), new Vector3(1.36f * s, 0.26f, 0), new Vector3(1.0f * s, -0.4f, 0),
                    };
                    var inner = new Vector3(0.12f * s, -0.52f, 0);

                    // Membrane panels: three fans from the wrist and the inner panel down to the body.
                    Panel(wing, s, "A", Vector3.zero, w, tips[3], inner);
                    Panel(wing, s, "B", w, tips[0], tips[1]);
                    Panel(wing, s, "C", w, tips[1], tips[2]);
                    Panel(wing, s, "D", w, tips[2], tips[3]);

                    // Bones: the arm to the wrist, the fingers to the tips, claws on the tips and the wrist.
                    WingBone(wing, Vector3.zero, w, 0.13f, 0.1f, Dark);
                    for (int i = 0; i < tips.Length; i++) WingBone(wing, w, tips[i], 0.075f, 0.04f, Stone);
                    Worn(wing, Vector3.zero, new Vector3(0.18f, 0.18f, 0.16f), Dark);
                    Worn(wing, w, new Vector3(0.13f, 0.13f, 0.12f), Light);
                    k.Custom(wing, GalioShapes.Horn, w + new Vector3(0.02f * s, 0.12f, 0), new Vector3(0.07f, 0.2f, 0.06f), Bone, new Vector3(0, 0, -14f * s));
                    k.Custom(wing, GalioShapes.Horn, tips[0] + new Vector3(0.01f * s, 0.06f, 0), new Vector3(0.05f, 0.12f, 0.04f), Bone, new Vector3(0, 0, -20f * s));
                    MossPatch(wing, w + new Vector3(-0.08f * s, 0.06f, 0), 0.12f, 0f);
                    WaxRun(wing, new Vector3(0.36f * s, 0.34f, -0.04f), 0.08f, 0.03f);
                    Crack(wing, Vector3.back, 0.012f, true, new Vector3(0.36f * s, -0.18f, -0.03f), new Vector3(0.5f * s, -0.04f, -0.03f), new Vector3(0.62f * s, -0.16f, -0.03f), new Vector3(0.78f * s, -0.08f, -0.03f));
                    if (s < 0) _model.wingRight = wing;
                    else _model.wingLeft = wing;
                }

                // Folded: swept back along the spine, edge-on from the front; open: spread and raised.
                _model.wingLeftClosed = Quaternion.Euler(10f, -82f, 22f);
                _model.wingLeftOpen = Quaternion.Euler(-4f, -16f, 8f);
                _model.wingRightClosed = Quaternion.Euler(10f, 82f, -22f);
                _model.wingRightOpen = Quaternion.Euler(-4f, 16f, -8f);
                _model.wingRightSwept = Quaternion.Euler(24f, -62f, 24f);
            }

            private void Panel(Transform wing, int side, string name, params Vector3[] points)
            {
                var outline = new Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) outline[i] = new Vector2(points[i].x, points[i].y);
                var mesh = ShapeMeshes.Slab("GD_GalioWing" + name + (side < 0 ? "R" : "L"), outline);
                k.Custom(wing, mesh, new Vector3(0, 0, 0.01f), new Vector3(1f, 1f, 0.035f), name == "A" ? Dark : Membrane);
            }

            private void WingBone(Transform t, Vector3 from, Vector3 to, float thick, float thin, Color color)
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
                    pieces.AddShaped(GalioPieces.Kind.Fragment, GalioShapes.Block, Matrix4x4.Scale(_fragmentSizes[i]), _fragmentColors[i]);
                }

                pieces.Add(GalioPieces.Kind.Rubble, WorldMeshes.Rock(3), 18, new Vector3(0.2f, 0.15f, 0.18f), new[] { Stone, Dark, Light, Stone, MossDark }, 0.3f);
                pieces.Add(GalioPieces.Kind.Rubble, GalioShapes.Worn, 12, new Vector3(0.2f, 0.13f, 0.16f), new[] { Light, Stone, Dark }, 0.25f);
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
