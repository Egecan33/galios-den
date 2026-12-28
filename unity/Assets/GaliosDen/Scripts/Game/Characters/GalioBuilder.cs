using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds Gatekeeper Galio: a living gatehouse of violet masonry, raised
    /// from the den's own stone and bound to guard its door.
    ///
    /// The look, from the outline in: a wide pier of a torso on two short,
    /// square-footed legs, every leading edge bevelled. A blocky head under two
    /// brow lintels that slope inward over pale teal eye slots, a stepped
    /// crown with two small brass finials, and a tiny lantern hanging in the
    /// slot of his mouth. Across his chest, stepped arches recede one inside
    /// the other to a dark door, amber seams burning along their inner
    /// reveals, with a gate sigil of three teal bars on either side; behind
    /// the door, out of sight until the shell breaks, a round yellow core in a
    /// dark ten-sided collar. Three broad masonry slabs hinge from each
    /// shoulder blade as wings, tucked behind him when he is bound and fanned
    /// open later. One long iron gate key is fused down his spine between
    /// them: two box wards at his waist, two brass collars, and an eight-sided
    /// ring for a bow above his head. Low iron cuffs on both wrists with two
    /// thick links hanging from each; taupe lichen on the ledges; an ivory cap
    /// of wax with short drips and a candle on his left shoulder.
    ///
    /// Shapes are recorded on pivots and baked into one vertex-coloured mesh
    /// per moving part (EnemyKit); with his chains, his loose stone, his light
    /// and his shadow that is 18 renderers.
    /// </summary>
    public static class GalioBuilder
    {
        public const string Name = "GatekeeperGalio";

        /// <summary>World scale of the rig: about 5 m to the crown of his head, 6.4 m to the top of the key's bow.</summary>
        public const float Scale = 1.9f;

        /// <summary>Hip height in model units: the legs are this long, the body pivot sits here.</summary>
        internal const float HipHeight = 0.64f;

        public static GalioModel Build(ModelKit kit, Transform parent) => new Builder(kit).Build(parent);

        private sealed class Builder
        {
            // His stone stands a step below the den's own (Palette.GalioStone, the Hall's gate), so his lights are the brightest thing in the room.
            private static readonly Color Stone = Palette.Hex(0x6B5670);
            private static readonly Color Light = Palette.Hex(0x877089);
            private static readonly Color Dark = Palette.Hex(0x4D3D57);
            private static readonly Color Deep = Palette.Hex(0x2C1D30);
            private static readonly Color Shadow = Palette.Hex(0x3A2840);
            private static readonly Color Lichen = Palette.GalioMoss;
            private static readonly Color LichenDark = Palette.GalioMossDark;
            private static readonly Color Wax = Palette.GalioWax;
            private static readonly Color Iron = Palette.GalioIron;
            private static readonly Color IronLight = Palette.GalioIronLight;
            private static readonly Color Rust = Palette.GalioRust;
            private static readonly Color Brass = Palette.GalioBrass;
            private static readonly Color Glow = Palette.GalioGlow;
            private static readonly Color Seam = Palette.GalioGlowDeep;
            private static readonly Color Core = Palette.GalioCore;
            private static readonly Color Sigil = Palette.GalioSigil;

            // The toon shader adds colour * emission: amber stays amber below
            // about 1, the core and the lantern burn past it.
            private const float SeamGlow = 0.7f;
            private const float SigilGlow = 0.6f;
            private const float EyeGlow = 0.5f;
            private const float LanternGlow = 0.95f;
            private const float CoreGlow = 0.7f;

            private readonly ModelKit _kit;
            private readonly EnemyKit k = new EnemyKit();
            private readonly HashSet<Transform> _groups = new HashSet<Transform>();
            private readonly List<Transform> _runes = new List<Transform>();
            private readonly List<float> _runeSizes = new List<float>();
            private readonly List<bool> _runeTeal = new List<bool>();
            private readonly List<Transform> _shoulders = new List<Transform>();
            private readonly List<Transform> _candles = new List<Transform>();
            private readonly List<Transform> _chainAnchors = new List<Transform>();

            // The arch shell: each section's vertex range in the baked shell
            // mesh, its pose in the shell's space and the one-piece copy that
            // orbits in its place.
            private readonly List<Vector2Int> _shellRanges = new List<Vector2Int>();
            private readonly List<Matrix4x4> _shellPoses = new List<Matrix4x4>();
            private readonly List<Mesh> _shellMeshes = new List<Mesh>();
            private readonly List<Color> _shellColors = new List<Color>();

            // The shoulder stones that fall when he is beaten.
            private readonly List<Matrix4x4> _stonePoses = new List<Matrix4x4>();
            private readonly List<Vector3> _stoneSizes = new List<Vector3>();
            private readonly List<Color> _stoneColors = new List<Color>();

            private CharacterRig _rig;
            private GalioModel _model;
            private Transform _root;
            private Transform _plates;
            private int _plateVertices;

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

                Legs();
                var body = Body();
                Shell(body);
                ShoulderStones(body);
                Key(body);
                Head(body);
                Arms(body);
                Wings(body);

                var renderers = k.Bake(_root, _groups, _kit.Art.toonBaked);
                Collect(renderers);
                LoosePieces();
                _model.chains = new GalioChains(_root, _kit.Art.toonBaked, _chainAnchors.ToArray(), 0.33f, Iron, Rust);
                _model.sprites = new GalioSprites(_root, _kit.Art.glowAdditive, GalioModel.SpriteSlots);
                _kit.BlobShadow(_root, 1.1f);

                _rig.focus = k.Pivot(_root, "Focus", new Vector3(0, 1.45f, -0.3f));
                _rig.ringScale = 1.35f;
                _rig.hunch = 4f;
                _rig.bobSpeed = 0.22f;
                _rig.bobAmplitude = 0.012f;
                _rig.breathRate = 0.22f;
                _rig.breathDepth = 0.018f;
                _rig.lookAround = 6f;
                _rig.weightShift = 0.006f;
                _rig.weaponRest = new Vector3(6f, 0, -6f);
                _rig.weaponRaised = new Vector3(196f, 0, -14f);
                _rig.weaponStruck = new Vector3(72f, 0, -4f);
                _root.localScale = Vector3.one * Scale;

                _model.restElbow = 12f;
                _model.offRest = new Vector3(6f, 0, 6f);
                _model.runes = _runes.ToArray();
                _model.runeSizes = _runeSizes.ToArray();
                _model.runeTeal = _runeTeal.ToArray();
                _model.shoulders = _shoulders.ToArray();
                _model.candles = _candles.ToArray();
                _model.shellRanges = _shellRanges.ToArray();
                _model.shellPoses = _shellPoses.ToArray();
                _model.stonePoses = _stonePoses.ToArray();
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
                k.Custom(t, GalioShapes.Block, at, size, emission > 0f ? color : Cut(color, at), euler, emission);

            /// <summary>No two stones of a wall are cut from the same block: a small, fixed difference in value, never in hue.</summary>
            private static Color Cut(Color color, Vector3 at)
            {
                float n = Mathf.Sin(at.x * 91.7f + at.y * 47.3f + at.z * 63.1f) * 0.075f;
                return new Color(color.r * (1f + n), color.g * (1f + n), color.b * (1f + n * 0.8f), color.a);
            }

            private void Worn(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default) =>
                k.Custom(t, GalioShapes.Worn, at, size, color, euler);

            private void Lump(Transform t, Vector3 at, Vector3 size, Color color, Vector3 euler = default, float emission = 0f) =>
                k.Custom(t, GalioShapes.Lump, at, size, color, euler, emission);

            /// <summary>A light anchor for the model's sigil and seam pulse.</summary>
            private void Rune(Transform t, Vector3 at, float size, bool teal)
            {
                _runes.Add(k.Pivot(t, "Rune", at));
                _runeSizes.Add(size);
                _runeTeal.Add(teal);
            }

            /// <summary>A mortar joint: a thin dark line from <paramref name="a"/> to <paramref name="b"/> on a face looking along <paramref name="normal"/>.</summary>
            private void Joint(Transform t, Vector3 normal, Vector3 a, Vector3 b)
            {
                var dir = b - a;
                var turn = Quaternion.LookRotation(normal, Vector3.Cross(dir, normal)).eulerAngles;
                k.Box(t, (a + b) * 0.5f, new Vector3(dir.magnitude, 0.016f, 0.012f), Shadow, turn);
            }

            /// <summary>A flattened pad of taupe lichen on a ledge: a darker underside, a lighter top, a small second pad beside it.</summary>
            private void LichenPad(Transform t, Vector3 at, float size, float yaw = 0f)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                Lump(t, at, new Vector3(size, size * 0.2f, size * 0.7f), LichenDark, new Vector3(0, yaw, 0));
                Lump(t, at + turn * new Vector3(size * 0.06f, size * 0.06f, -size * 0.04f), new Vector3(size * 0.78f, size * 0.16f, size * 0.52f), Lichen, new Vector3(0, yaw + 15f, 0));
                Lump(t, at + turn * new Vector3(size * 0.52f, size * 0.02f, size * 0.12f), new Vector3(size * 0.4f, size * 0.15f, size * 0.32f), Lichen, new Vector3(0, yaw, 0));
            }

            /// <summary>
            /// The gate sigil: two posts and a lintel of thin teal bars on a dark
            /// sunk plate, facing -Z at <paramref name="at"/>. Original to the den,
            /// it reads as a doorway at any size.
            /// </summary>
            private void GateSigil(Transform t, Vector3 at, float s)
            {
                k.Box(t, at, new Vector3(0.15f * s, 0.18f * s, 0.016f), Deep);
                var face = at + new Vector3(0, 0, -0.01f);
                k.Box(t, face + new Vector3(-0.038f * s, -0.016f * s, 0), new Vector3(0.022f * s, 0.11f * s, 0.016f), Sigil, default, SigilGlow);
                k.Box(t, face + new Vector3(0.038f * s, -0.016f * s, 0), new Vector3(0.022f * s, 0.11f * s, 0.016f), Sigil, default, SigilGlow);
                k.Box(t, face + new Vector3(0, 0.05f * s, 0), new Vector3(0.11f * s, 0.022f * s, 0.016f), Sigil, default, SigilGlow);
                Rune(t, face + new Vector3(0, 0, -0.03f), 0.22f * s, true);
            }

            // ---------- Legs: short piers on square feet ----------

            private void Legs()
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var leg = Group(_root, s < 0 ? "RightLeg" : "LeftLeg", new Vector3(0.3f * s, HipHeight, 0.02f));
                    if (s < 0) _rig.rightLeg = _model.legRight = leg;
                    else _rig.leftLeg = _model.legLeft = leg;

                    // Two courses of stone over an ankle course, then the square foot with a dressed toe lip.
                    Block(leg, new Vector3(0, -0.13f, 0.01f), new Vector3(0.4f, 0.28f, 0.42f), Stone);
                    Block(leg, new Vector3(0, -0.36f, 0f), new Vector3(0.38f, 0.2f, 0.41f), Light);
                    Block(leg, new Vector3(0, -0.5f, 0.02f), new Vector3(0.35f, 0.1f, 0.38f), Dark);
                    Block(leg, new Vector3(0, -0.575f, -0.06f), new Vector3(0.48f, 0.13f, 0.58f), Stone);
                    Block(leg, new Vector3(0, -0.605f, -0.33f), new Vector3(0.45f, 0.07f, 0.1f), Light);
                    Joint(leg, Vector3.back, new Vector3(-0.18f, -0.258f, -0.212f), new Vector3(0.18f, -0.258f, -0.212f));
                    Joint(leg, Vector3.back, new Vector3(0.06f * s, -0.02f, -0.212f), new Vector3(0.06f * s, -0.25f, -0.212f));
                    Joint(leg, Vector3.back, new Vector3(-0.05f * s, -0.27f, -0.207f), new Vector3(-0.05f * s, -0.45f, -0.207f));
                    if (s > 0) LichenPad(leg, new Vector3(0.08f, -0.5f, -0.3f), 0.12f, 10f);
                }
            }

            // ---------- Torso: a wide pier ----------

            private Transform Body()
            {
                var body = Group(_root, "Body", new Vector3(0, HipHeight, 0));
                _rig.body = _model.body = body;

                // Hips, a waist course, the chest pier, a capping course and the collar the head sits on.
                Block(body, new Vector3(0, 0.04f, 0.02f), new Vector3(0.94f, 0.22f, 0.62f), Dark);
                Block(body, new Vector3(0, 0.2f, 0.02f), new Vector3(1.06f, 0.2f, 0.68f), Stone);
                Block(body, new Vector3(0, 0.69f, 0.02f), new Vector3(1.24f, 0.78f, 0.78f), Stone);
                Block(body, new Vector3(0, 1.12f, 0.04f), new Vector3(1.16f, 0.16f, 0.72f), Light);
                Block(body, new Vector3(0, 1.22f, 0.06f), new Vector3(0.52f, 0.12f, 0.42f), Dark);

                // Courses and joints: he is laid like the den's own walls.
                for (int s = -1; s <= 1; s += 2)
                {
                    float x0 = 0.4f * s;
                    float x1 = 0.6f * s;
                    Joint(body, Vector3.back, new Vector3(x0, 0.52f, -0.373f), new Vector3(x1, 0.52f, -0.373f));
                    Joint(body, Vector3.back, new Vector3(x0, 0.76f, -0.373f), new Vector3(x1, 0.76f, -0.373f));
                    Joint(body, Vector3.back, new Vector3(0.5f * s, 0.32f, -0.373f), new Vector3(0.5f * s, 0.52f, -0.373f));
                    Joint(body, Vector3.back, new Vector3(0.46f * s, 0.52f, -0.373f), new Vector3(0.46f * s, 0.76f, -0.373f));
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.623f * s, 0.52f, -0.35f), new Vector3(0.623f * s, 0.52f, 0.38f));
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.623f * s, 0.8f, -0.35f), new Vector3(0.623f * s, 0.8f, 0.38f));
                    Joint(body, new Vector3(s, 0, 0), new Vector3(0.623f * s, 0.52f, 0.05f), new Vector3(0.623f * s, 0.8f, 0.05f));
                    // A few stones set proud at the corners catch the light on their bevels.
                    Block(body, new Vector3(0.57f * s, 0.42f, -0.33f), new Vector3(0.16f, 0.18f, 0.12f), Light);
                    Block(body, new Vector3(0.58f * s, 0.92f, 0.33f), new Vector3(0.14f, 0.2f, 0.14f), Light);
                    Block(body, new Vector3(0.36f * s, 0.62f, 0.4f), new Vector3(0.3f, 0.22f, 0.04f), Dark);
                    GateSigil(body, new Vector3(0.49f * s, 0.92f, -0.38f), 1f);
                }

                Joint(body, Vector3.back, new Vector3(-0.53f, 0.31f, -0.36f), new Vector3(0.53f, 0.31f, -0.36f));
                Joint(body, Vector3.forward, new Vector3(-0.6f, 0.52f, 0.413f), new Vector3(0.6f, 0.52f, 0.413f));
                Joint(body, Vector3.forward, new Vector3(-0.6f, 0.8f, 0.413f), new Vector3(0.6f, 0.8f, 0.413f));

                // The recess behind the arch shell, and in it the core: a round yellow sun in a dark ten-sided collar.
                Zig(body, 0, 0.37f, 0.74f, 0.075f, new Vector3(0, 0.31f, -0.37f), 0.03f, Shadow, 0f, false);
                k.Custom(body, GalioShapes.CoreRing, new Vector3(0, 0.57f, -0.395f), new Vector3(0.5f, 0.5f, 0.03f), Dark);
                k.Custom(body, GalioShapes.CoreRing, new Vector3(0, 0.57f, -0.402f), new Vector3(0.4f, 0.4f, 0.03f), Seam, default, SeamGlow);
                for (int i = 0; i < 12; i++)
                {
                    // Cog stones round the sun, with the fire showing between them.
                    float turn = i * 30f;
                    var spoke = Quaternion.Euler(0, 0, turn) * Vector3.up;
                    k.Box(body, new Vector3(0, 0.57f, -0.408f) + spoke * 0.172f, new Vector3(0.062f, 0.085f, 0.03f), i % 2 == 0 ? Iron : Dark, new Vector3(0, 0, turn));
                }

                Lump(body, new Vector3(0, 0.57f, -0.4f), new Vector3(0.26f, 0.26f, 0.05f), Core, default, CoreGlow);
                _model.core = k.Pivot(body, "Core", new Vector3(0, 0.57f, -0.44f));
                _rig.castOrigin = _model.core;
                _rig.weakSpot = _model.core;

                // An iron saddle down his back where the key is fused to him.
                Block(body, new Vector3(0, 0.7f, 0.42f), new Vector3(0.2f, 0.9f, 0.05f), Iron);
                for (int y = 0; y < 3; y++) Lump(body, new Vector3(0, 0.38f + y * 0.32f, 0.45f), Vector3.one * 0.05f, IronLight);

                // Where grit sheds from (on the body, so it outlives the shoulder stones).
                for (int s = -1; s <= 1; s += 2) _shoulders.Add(k.Pivot(body, "Shoulder", new Vector3(0.62f * s, 1.28f, -0.05f)));
                return body;
            }

            /// <summary>
            /// Half of a stepped arch, filled: a base course, then two courses
            /// each stepped in by <paramref name="step"/>. <paramref name="side"/>
            /// is +1 for his left half, -1 for his right, 0 for both halves as one.
            /// </summary>
            private void Zig(Transform t, int side, float w, float h, float step, Vector3 at, float depth, Color color, float emission, bool bevel)
            {
                var mesh = bevel ? GalioShapes.Block : MeshFactory.Primitive(PrimitiveType.Cube);
                float[] widths = { w, w - step, w - 2f * step };
                float[] bottoms = { 0f, h - 2f * step, h - step };
                float[] heights = { h - 2f * step, step, step };
                for (int i = 0; i < 3; i++)
                {
                    float x = side == 0 ? 0f : side * widths[i] * 0.5f;
                    float width = side == 0 ? widths[i] * 2f : widths[i];
                    var size = new Vector3(width, heights[i], depth);
                    var centre = at + new Vector3(x, bottoms[i] + heights[i] * 0.5f, 0);
                    k.Custom(t, mesh, centre, size, color, default, emission);
                    if (t == _plates) _plateVertices += mesh.vertexCount;
                }
            }

            /// <summary>
            /// The stepped arches across his chest, the shell that breaks away in
            /// the last phase: an outer frame of dressed stone with an amber seam
            /// at its inner reveal, a band of shadow, an inner frame with a hotter
            /// seam, and the dark door. Each is split down the middle, so the shell
            /// comes apart in six sections.
            /// </summary>
            private void Shell(Transform body)
            {
                _plates = Group(body, "Plates", new Vector3(0, 0.31f, -0.37f));
                _model.plates = _plates;
                for (int s = -1; s <= 1; s += 2)
                {
                    int start = _plateVertices;
                    Zig(_plates, s, 0.37f, 0.74f, 0.075f, new Vector3(0, 0, -0.03f), 0.05f, Light, 0f, true);
                    Zig(_plates, s, 0.335f, 0.705f, 0.07f, new Vector3(0, 0, -0.035f), 0.05f, Seam, SeamGlow, false);
                    Zig(_plates, s, 0.315f, 0.685f, 0.068f, new Vector3(0, 0, -0.038f), 0.05f, Shadow, 0f, false);
                    EndSection("Outer", s, start, 0.37f, 0.74f, 0.075f, -0.03f, Light);
                }

                for (int s = -1; s <= 1; s += 2)
                {
                    int start = _plateVertices;
                    Zig(_plates, s, 0.265f, 0.61f, 0.062f, new Vector3(0, 0, -0.043f), 0.05f, Stone, 0f, true);
                    Zig(_plates, s, 0.225f, 0.565f, 0.056f, new Vector3(0, 0, -0.047f), 0.05f, Glow, SeamGlow, false);
                    EndSection("Inner", s, start, 0.265f, 0.61f, 0.062f, -0.043f, Stone);
                }

                for (int s = -1; s <= 1; s += 2)
                {
                    int start = _plateVertices;
                    Zig(_plates, s, 0.2f, 0.535f, 0.052f, new Vector3(0, 0, -0.05f), 0.05f, Deep, 0f, true);
                    EndSection("Door", s, start, 0.2f, 0.535f, 0.052f, -0.05f, Dark);
                }

                // Seam light anchors along the inner reveals.
                for (int s = -1; s <= 1; s += 2)
                {
                    Rune(_plates, new Vector3(0.32f * s, 0.3f, -0.07f), 0.16f, false);
                    Rune(_plates, new Vector3(0.21f * s, 0.42f, -0.08f), 0.14f, false);
                }

                Rune(_plates, new Vector3(0, 0.62f, -0.07f), 0.18f, false);
            }

            /// <summary>
            /// Closes one shell section: its vertex range, its pose and the piece
            /// that orbits once it breaks off. That piece is masonry, not a card:
            /// thick stones in courses, none quite straight, with the seam still
            /// hot in the joints between them.
            /// </summary>
            private void EndSection(string name, int side, int start, float w, float h, float step, float z, Color color)
            {
                _shellRanges.Add(new Vector2Int(start, _plateVertices - start));
                var centre = new Vector3(side * w * 0.5f, h * 0.42f, z);
                float low = h - 2f * step;
                var stone = color == Light ? Light : Stone;
                var worn = color == Dark ? Deep : Dark;
                var hot = new Color(Seam.r, Seam.g, Seam.b, SeamGlow);
                // Each stone: left edge and width as a share of the section, bottom and height, how far it stands proud, its lean, its colour.
                var stones = new (float x, float width, float y, float height, float proud, float lean, Color color)[]
                {
                    (0f, 1f, 0f, low * 0.27f, 0.012f, 1.5f, stone),
                    (0f, 0.56f, low * 0.27f, low * 0.3f, -0.01f, -2f, worn),
                    (0.56f, 0.44f, low * 0.27f, low * 0.3f, 0.016f, 2.5f, stone),
                    (0f, 0.4f, low * 0.57f, low * 0.43f, 0.014f, 1f, stone),
                    (0.4f, 0.6f, low * 0.57f, low * 0.43f, -0.006f, -1.5f, stone),
                    (0f, 1f - step / w, low, step, 0.01f, -1f, worn),
                    (0f, 1f - 2f * step / w, low + step, step, -0.004f, 2f, stone),
                };
                const float joint = 0.02f;
                const float depth = 0.17f;
                var meshes = new Mesh[stones.Length + 1];
                var poses = new Matrix4x4[stones.Length + 1];
                var colors = new Color[stones.Length + 1];

                // Plain blocks: the pieces are re-posed every frame while they orbit, so they stay light.
                for (int i = 0; i < meshes.Length; i++) meshes[i] = MeshFactory.Primitive(PrimitiveType.Cube);
                for (int i = 0; i < stones.Length; i++)
                {
                    var part = stones[i];
                    var at = new Vector3(side * w * (part.x + part.width * 0.5f), part.y + part.height * 0.5f, z - part.proud) - centre;
                    poses[i] = Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, part.lean * side), new Vector3(w * part.width - joint, part.height - joint, depth));
                    colors[i] = new Color(part.color.r, part.color.g, part.color.b, 0f);
                }

                poses[stones.Length] = Matrix4x4.TRS(new Vector3(side * w * 0.48f, low * 0.5f + step * 0.4f, z) - centre, Quaternion.identity, new Vector3(w * 0.8f, low + step * 0.5f, depth * 0.72f));
                colors[stones.Length] = hot;
                _shellMeshes.Add(GalioShapes.Combine("GD_GalioShellStone" + name + (side < 0 ? "R" : "L"), meshes, poses, colors));
                _shellPoses.Add(Matrix4x4.TRS(centre, Quaternion.identity, Vector3.one));
                _shellColors.Add(color);
            }

            /// <summary>The shoulder stones with their lichen, wax and candle: a part of their own, because they fall when he is beaten.</summary>
            private void ShoulderStones(Transform body)
            {
                var stones = Group(body, "Shoulders", Vector3.zero);
                _model.shoulderStones = stones;
                for (int s = -1; s <= 1; s += 2)
                {
                    Fallen(stones, new Vector3(0.6f * s, 1.14f, 0.02f), new Vector3(0.5f, 0.24f, 0.64f), Light);
                    Fallen(stones, new Vector3(0.85f * s, 1.0f, 0.02f), new Vector3(0.22f, 0.3f, 0.58f), Stone);
                    Joint(stones, Vector3.back, new Vector3(0.6f * s, 1.03f, -0.305f), new Vector3(0.6f * s, 1.25f, -0.305f));
                    LichenPad(stones, new Vector3(0.48f * s, 1.265f, 0.1f), 0.24f, 20f * s);
                    LichenPad(stones, new Vector3(0.9f * s, 1.15f, -0.14f), 0.17f, -30f * s);
                }

                // His left shoulder: an ivory cap of old wax, short rounded drips over the edge, a candle.
                Lump(stones, new Vector3(0.66f, 1.27f, -0.1f), new Vector3(0.32f, 0.07f, 0.3f), Wax);
                float[] drips = { 0.52f, 0.1f, 0.62f, 0.16f, 0.72f, 0.08f, 0.8f, 0.12f };
                for (int i = 0; i < drips.Length; i += 2)
                {
                    float length = drips[i + 1];
                    k.Custom(stones, GalioShapes.Drip, new Vector3(drips[i], 1.255f - length * 0.5f, -0.3f), new Vector3(0.055f, length + 0.05f, 0.05f), Wax);
                }

                k.Can(stones, new Vector3(0.66f, 1.36f, -0.12f), new Vector3(0.08f, 0.075f, 0.08f), Wax);
                k.Box(stones, new Vector3(0.66f, 1.445f, -0.12f), new Vector3(0.01f, 0.025f, 0.01f), Deep);
                _candles.Add(k.Pivot(stones, "Flame", new Vector3(0.66f, 1.48f, -0.12f)));
                k.Can(stones, new Vector3(0.77f, 1.32f, -0.02f), new Vector3(0.06f, 0.04f, 0.06f), Wax);
                _candles.Add(k.Pivot(stones, "Flame", new Vector3(0.77f, 1.39f, -0.02f)));
            }

            private void Fallen(Transform t, Vector3 at, Vector3 size, Color color)
            {
                Block(t, at, size, color);
                _stonePoses.Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one));
                _stoneSizes.Add(size);
                _stoneColors.Add(color);
            }

            /// <summary>The iron gate key fused down his spine: box wards at the waist, brass collars, an eight-sided ring for a bow over his head.</summary>
            private void Key(Transform body)
            {
                // The pivot is the back socket at the waist, where the wards are: the key falls wards-first from here.
                var key = Group(body, "Key", new Vector3(0, 0.16f, 0.47f));
                _model.key = key;
                Block(key, new Vector3(-0.11f, 0.0f, 0), new Vector3(0.22f, 0.1f, 0.09f), Iron);
                Block(key, new Vector3(-0.16f, 0.11f, 0), new Vector3(0.12f, 0.09f, 0.09f), Iron);
                Block(key, new Vector3(-0.07f, 0.1f, 0), new Vector3(0.05f, 0.07f, 0.095f), IronLight);
                Block(key, new Vector3(0, 1.04f, 0), new Vector3(0.11f, 2.12f, 0.1f), Iron);
                for (int i = 0; i < 2; i++)
                {
                    float y = 0.6f + i * 0.58f;
                    Block(key, new Vector3(0, y, 0), new Vector3(0.21f, 0.09f, 0.15f), Brass);
                    Lump(key, new Vector3(0, y, 0.08f), Vector3.one * 0.045f, IronLight);
                    Lump(key, new Vector3(0, y, -0.08f), Vector3.one * 0.045f, IronLight);
                }

                Block(key, new Vector3(0, 2.1f, 0), new Vector3(0.17f, 0.12f, 0.13f), Iron);
                k.Custom(key, GalioShapes.Octagon, new Vector3(0, 2.42f, 0), new Vector3(0.56f, 0.56f, 0.11f), Iron);
                k.Custom(key, GalioShapes.Octagon, new Vector3(0, 2.42f, 0), new Vector3(0.5f, 0.5f, 0.115f), IronLight);
            }

            // ---------- Head ----------

            private void Head(Transform body)
            {
                var head = Group(body, "Head", new Vector3(0, 1.26f, -0.1f));
                _rig.head = _model.head = head;

                // A block of a skull under a stepped crown with two brass finials.
                Block(head, new Vector3(0, 0.25f, 0.02f), new Vector3(0.66f, 0.5f, 0.6f), Stone);
                Block(head, new Vector3(0, 0.55f, 0.04f), new Vector3(0.56f, 0.1f, 0.5f), Light);
                Block(head, new Vector3(0, 0.645f, 0.06f), new Vector3(0.36f, 0.09f, 0.36f), Stone);
                for (int s = -1; s <= 1; s += 2)
                {
                    // Tall enough to read as horns from the fight camera, leaning out over the brow.
                    k.Custom(head, GalioShapes.Finial, new Vector3(0.265f * s, 0.735f, 0.0f), new Vector3(0.14f, 0.3f, 0.14f), Brass, new Vector3(-6f, 45f, -13f * s));

                    // The brow: two lintels sloping down toward the middle, over the eye slots.
                    Block(head, new Vector3(0.18f * s, 0.455f, -0.29f), new Vector3(0.4f, 0.16f, 0.26f), Light, new Vector3(-8f, 0, 16f * s));
                    k.Box(head, new Vector3(0.15f * s, 0.34f, -0.29f), new Vector3(0.19f, 0.085f, 0.05f), Deep);
                    k.Box(head, new Vector3(0.15f * s, 0.34f, -0.31f), new Vector3(0.145f, 0.044f, 0.02f), Sigil, default, EyeGlow);
                    var eye = k.Pivot(head, s < 0 ? "EyeRight" : "EyeLeft", new Vector3(0.15f * s, 0.34f, -0.33f));
                    _rig.eyes.Add(eye);
                    if (s < 0) _model.eyeRight = eye;
                    else _model.eyeLeft = eye;

                    // Cheek stones and the side courses.
                    Block(head, new Vector3(0.22f * s, 0.215f, -0.29f), new Vector3(0.2f, 0.14f, 0.1f), Stone);
                    Joint(head, new Vector3(s, 0, 0), new Vector3(0.333f * s, 0.3f, -0.25f), new Vector3(0.333f * s, 0.3f, 0.3f));
                }

                // A square nose and an upper lip ledge over the slot of the mouth.
                Block(head, new Vector3(0, 0.27f, -0.33f), new Vector3(0.13f, 0.17f, 0.12f), Light);
                Block(head, new Vector3(0, 0.165f, -0.27f), new Vector3(0.52f, 0.06f, 0.14f), Light);
                k.Box(head, new Vector3(0, 0.11f, -0.27f), new Vector3(0.38f, 0.09f, 0.05f), Deep);
                LichenPad(head, new Vector3(-0.15f, 0.61f, -0.1f), 0.14f, -15f);

                // The tiny lantern hanging in his mouth: a ring, a cap, six sides of amber glass.
                Lump(head, new Vector3(0, 0.165f, -0.36f), new Vector3(0.045f, 0.045f, 0.014f), Iron);
                k.Custom(head, GalioShapes.Cuff, new Vector3(0, 0.137f, -0.36f), new Vector3(0.14f, 0.026f, 0.14f), Iron);
                k.Custom(head, GalioShapes.Lantern, new Vector3(0, 0.068f, -0.36f), new Vector3(0.12f, 0.13f, 0.12f), Glow, default, LanternGlow);
                k.Custom(head, GalioShapes.Cuff, new Vector3(0, -0.004f, -0.36f), new Vector3(0.12f, 0.022f, 0.12f), Iron);
                for (int s = -1; s <= 1; s += 2) k.Box(head, new Vector3(0.036f * s, 0.066f, -0.417f), new Vector3(0.011f, 0.13f, 0.011f), Iron);
                _model.mouth = k.Pivot(head, "Mouth", new Vector3(0, 0.07f, -0.43f));

                Jaw(head);
            }

            /// <summary>The jaw under the mouth slot, hinged at the back so a roar drops it.</summary>
            private void Jaw(Transform head)
            {
                var jaw = Group(head, "Jaw", new Vector3(0, 0.08f, 0.2f));
                _model.jaw = jaw;
                Block(jaw, new Vector3(0, -0.06f, -0.22f), new Vector3(0.54f, 0.12f, 0.5f), Stone);
                Block(jaw, new Vector3(0, -0.07f, -0.46f), new Vector3(0.3f, 0.08f, 0.06f), Light);
                k.Box(jaw, new Vector3(0, 0.005f, -0.3f), new Vector3(0.34f, 0.02f, 0.3f), Seam, default, 0.4f);
            }

            // ---------- Arms ----------

            private void Arms(Transform body)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    bool weapon = s < 0;
                    var arm = Group(body, weapon ? "RightArm" : "LeftArm", new Vector3(0.76f * s, 0.96f, 0.02f), new Vector3(6f, 0, 6f * s));
                    // A shoulder knuckle under the stones, the upper arm, an elbow course.
                    Worn(arm, new Vector3(0, -0.02f, 0), new Vector3(0.36f, 0.3f, 0.42f), Dark);
                    Block(arm, new Vector3(0, -0.22f, 0), new Vector3(0.42f, 0.34f, 0.46f), Stone);
                    Block(arm, new Vector3(0, -0.41f, 0.01f), new Vector3(0.38f, 0.07f, 0.42f), Dark);
                    Joint(arm, Vector3.back, new Vector3(-0.19f, -0.2f, -0.232f), new Vector3(0.19f, -0.2f, -0.232f));
                    Joint(arm, Vector3.back, new Vector3(0.05f * s, -0.2f, -0.232f), new Vector3(0.05f * s, -0.38f, -0.232f));
                    if (!weapon) LichenPad(arm, new Vector3(0.18f, -0.1f, -0.1f), 0.12f, 70f);

                    var fore = Group(arm, weapon ? "RightForearm" : "LeftForearm", new Vector3(0, -0.44f, 0.01f));
                    Block(fore, new Vector3(0, -0.13f, 0), new Vector3(0.46f, 0.28f, 0.5f), Stone);
                    Joint(fore, Vector3.back, new Vector3(-0.07f * s, -0.01f, -0.252f), new Vector3(-0.07f * s, -0.26f, -0.252f));

                    // The cuff: a heavy eight-sided drum of iron, cracked, riveted.
                    k.Custom(fore, GalioShapes.Cuff, new Vector3(0, -0.32f, 0), new Vector3(0.7f, 0.23f, 0.7f), Iron);
                    k.Box(fore, new Vector3(0.06f * s, -0.32f, -0.344f), new Vector3(0.018f, 0.18f, 0.02f), Deep, new Vector3(0, 0, 18f * s));
                    k.Box(fore, new Vector3(-0.12f * s, -0.28f, -0.34f), new Vector3(0.014f, 0.1f, 0.02f), Deep, new Vector3(0, 0, -25f * s));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i + 0.5f) * Mathf.PI / 2f;
                        Lump(fore, new Vector3(Mathf.Sin(a) * 0.34f, -0.32f, -Mathf.Cos(a) * 0.34f), Vector3.one * 0.055f, IronLight);
                    }

                    // The fist: a palm block, four squared fingers curled under, a thumb.
                    Block(fore, new Vector3(0, -0.49f, -0.01f), new Vector3(0.42f, 0.18f, 0.44f), Stone);
                    for (int i = 0; i < 4; i++)
                    {
                        Block(fore, new Vector3(-0.15f + i * 0.1f, -0.62f, -0.1f), new Vector3(0.095f, 0.15f, 0.22f), Light);
                    }

                    Block(fore, new Vector3(-0.2f * s, -0.52f, -0.17f), new Vector3(0.11f, 0.15f, 0.13f), Light);
                    var fist = k.Pivot(fore, "Fist", new Vector3(0, -0.64f, -0.06f));
                    _chainAnchors.Add(k.Pivot(fore, "ChainAnchor", new Vector3(0.17f * s, -0.36f, -0.35f)));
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

            // ---------- Wings: three masonry slabs a side ----------

            /// <summary>
            /// Three broad slabs hinged to each shoulder blade, built open in the
            /// wing's XY plane and fanned with a gap between their ends. The
            /// model tucks them behind his shoulders (bound) and fans them out.
            /// </summary>
            private void Wings(Transform body)
            {
                float[] angles = { 45f, 17f, -11f };
                float[] lengths = { 1.1f, 1.16f, 1.02f };
                float[] widths = { 0.33f, 0.35f, 0.32f };
                for (int s = -1; s <= 1; s += 2)
                {
                    var wing = Group(body, s < 0 ? "RightWing" : "LeftWing", new Vector3(0.25f * s, 1.02f, 0.4f));
                    Block(wing, new Vector3(0.05f * s, 0, 0.02f), new Vector3(0.24f, 0.44f, 0.2f), Dark);
                    for (int i = 0; i < 3; i++)
                    {
                        var dir = new Vector3(Mathf.Cos(angles[i] * Mathf.Deg2Rad) * s, Mathf.Sin(angles[i] * Mathf.Deg2Rad), 0);
                        var root = new Vector3(0.05f * s, 0.15f - i * 0.16f, 0.02f + i * 0.045f);
                        var turn = Quaternion.FromToRotation(Vector3.right, dir).eulerAngles;
                        float length = lengths[i];
                        Block(wing, root + dir * (length * 0.5f), new Vector3(length, widths[i], 0.13f), i == 1 ? Dark : Stone, turn);
                        Block(wing, root + dir * (length - 0.07f), new Vector3(0.16f, widths[i] * 1.07f, 0.145f), i == 1 ? Stone : Light, turn);
                        var normal = Vector3.back;
                        var across = Vector3.Cross(normal, dir).normalized * (widths[i] * 0.48f);
                        var at = root + dir * (length * 0.55f) + new Vector3(0, 0, -0.067f);
                        Joint(wing, normal, at - across, at + across);
                    }

                    LichenPad(wing, new Vector3(0.45f * s, 0.06f, -0.02f), 0.13f, 0f);
                    if (s < 0) _model.wingRight = wing;
                    else _model.wingLeft = wing;
                }

                // Bound: tucked up and back behind the shoulders. Open: fanned out wide. Swept: the near wing laid flat and swung forward.
                _model.wingLeftClosed = Quaternion.Euler(8f, -58f, 36f);
                _model.wingLeftOpen = Quaternion.Euler(-4f, -12f, 0f);
                _model.wingRightClosed = Quaternion.Euler(8f, 58f, -36f);
                _model.wingRightOpen = Quaternion.Euler(-4f, 12f, 0f);
                _model.wingRightSwept = Quaternion.Euler(78f, -40f, 0f);
                _model.wingFold = 0.72f;
            }

            // ---------- Baked parts and loose stone ----------

            private void Collect(List<Renderer> renderers)
            {
                var plates = new List<Renderer>();
                var stones = new List<Renderer>();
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
                    else if (part == _model.shoulderStones) stones.Add(r);
                    else if (part == _model.wingLeft || part == _model.wingRight) wings.Add(r);
                    else if (part == _rig.head || part == _model.jaw) heads.Add(r);
                    else if (part == _model.armLeft || part == _model.armRight || part == _model.forearmLeft || part == _model.forearmRight) arms.Add(r);
                    else if (part == _rig.body) bodies.Add(r);
                    else if (part == _rig.leftLeg || part == _rig.rightLeg) legs.Add(r);
                }

                // The key is not in any list: it falls out of him on its own.
                _model.plateRenderers = plates.ToArray();
                _model.shoulderRenderers = stones.ToArray();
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
                pieces.Add(GalioPieces.Kind.Chip, WorldMeshes.Rock(1), 18, new Vector3(0.075f, 0.06f, 0.07f), stones, 0.35f);
                pieces.Add(GalioPieces.Kind.Grit, MeshFactory.Primitive(PrimitiveType.Cube), 18, new Vector3(0.03f, 0.028f, 0.03f), new[] { Light, Stone, Lichen }, 0.4f);
                // Fragments: the six shell sections first, then the shoulder stones.
                for (int i = 0; i < _shellMeshes.Count; i++)
                {
                    pieces.AddShaped(GalioPieces.Kind.Fragment, _shellMeshes[i], Matrix4x4.identity, _shellColors[i]);
                }

                for (int i = 0; i < _stonePoses.Count; i++)
                {
                    pieces.AddShaped(GalioPieces.Kind.Fragment, GalioShapes.Block, Matrix4x4.Scale(_stoneSizes[i]), _stoneColors[i]);
                }

                pieces.Add(GalioPieces.Kind.Rubble, WorldMeshes.Rock(3), 10, new Vector3(0.16f, 0.12f, 0.14f), new[] { Stone, Dark, Light }, 0.3f);
                pieces.Add(GalioPieces.Kind.Block, GalioShapes.Block, 8, new Vector3(0.12f, 0.1f, 0.11f), new[] { Stone, Light, Dark }, 0.25f);
                pieces.Add(GalioPieces.Kind.Dust, GalioShapes.Lump, 10, new Vector3(0.24f, 0.07f, 0.2f), new[] { Palette.GalioDust }, 0.3f);
                pieces.Seal(_root, _kit.Art.toonBaked).name = "Pieces";
                _model.pieces = pieces;
            }
        }
    }
}
