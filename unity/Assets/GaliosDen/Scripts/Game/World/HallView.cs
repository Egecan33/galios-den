using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The Hall: the den's mouth at dusk, where the bloodline camps between
    /// runs. Galio's own face, carved huge into the cliff, opens onto the
    /// dungeon: the way down is his mouth, its eyes and throat lit with his
    /// ember light; in front of it the family's campfire, tent
    /// and banner hold the warm side of the frame. The scene stands far off to
    /// the side of the corridor so the two never share a frame, and it
    /// overrides the corridor's atmosphere while shown.
    /// Anchors: <see cref="HeirSpot"/> beside the fire (the current heir) and
    /// <see cref="ChildSpots"/>, five places in a gentle arc for the picker,
    /// left to right as seen from <see cref="PickerPose"/>.
    /// </summary>
    public sealed class HallView : MonoBehaviour
    {
        /// <summary>Where the Hall stands, far enough from the corridor that the camera's far plane hides each from the other.</summary>
        public static readonly Vector3 Offset = new Vector3(-500f, 0f, 0f);

        public const int ChildCount = 5;

        private const float GlowEase = 7f;
        /// <summary>Keeps the whole sky band inside the camera's 60-unit far plane even when the Hall shot looks up.</summary>
        private const float SkyRadius = 44f;

        private static readonly Vector3 FireAt = new Vector3(-0.75f, 0f, 1.1f);
        private static readonly Vector3 DenAt = new Vector3(0f, 0f, 9f);
        private static readonly Color Canvas = Palette.Hex(0xC9B48A);
        private static readonly Color Grass = Palette.Hex(0x34402F);
        private static readonly Color Earth = Palette.Hex(0x5A4636);
        private static readonly Color Rock = Palette.Hex(0x575068);
        private static readonly Color Mountain = Palette.Hex(0x34284A);
        private static readonly Color Pine = Palette.Hex(0x1F2E2E);

        private WorldKit _kit;
        private WorldFx _fx;
        private Transform _root;
        private WorldMotion _motion;
        private WorldBaker.Baked _baked;
        private Mesh _sky;
        private Atmosphere _atmosphere;
        private Renderer[] _crestParts;
        private Color _crest = Palette.Cape;
        private Renderer _lining;
        private Transform _glow;
        private Vector3 _glowTarget;
        private bool _built;

        /// <summary>Where the current heir stands: just right of the fire, facing the camera.</summary>
        public Transform HeirSpot { get; private set; }

        /// <summary>Five places for the heir's children, left to right; the middle one stands nearest.</summary>
        public Transform[] ChildSpots { get; private set; }

        /// <summary>The establishing shot: fire and heir in front, the guardian's mouth behind, sky above.</summary>
        public CameraPose HallPose { get; private set; }

        /// <summary>A closer, higher shot that frames all five children for choosing the next heir.</summary>
        public CameraPose PickerPose { get; private set; }

        public bool Showing => _root != null && _root.gameObject.activeSelf;

        public void Initialise(WorldKit kit, WorldFx fx)
        {
            _kit = kit;
            _fx = fx;
            transform.localPosition = Offset;
            _atmosphere = Dusk();

            HeirSpot = Spot("HeirSpot", new Vector3(0.45f, 0f, 0.7f), 200f);
            ChildSpots = new Transform[ChildCount];
            for (int i = 0; i < ChildCount; i++)
            {
                float side = i - 2;
                var at = new Vector3(0.25f + side * 0.75f, 0f, 2.7f + Mathf.Abs(side) * Mathf.Abs(side) * 0.14f + Mathf.Abs(side) * 0.1f);
                ChildSpots[i] = Spot("Child" + i, at, 180f - side * 7f);
            }

            HallPose = new CameraPose(transform.TransformPoint(new Vector3(0.55f, 2.3f, -5.6f)), transform.TransformPoint(new Vector3(-0.1f, 3.6f, 6f)), 56f);
            PickerPose = new CameraPose(transform.TransformPoint(new Vector3(0.25f, 4.6f, -5.0f)), transform.TransformPoint(new Vector3(0.25f, 0.9f, 3.0f)), 52f);
            RegisterPoses();
        }

        /// <summary>Builds the Hall on first use, shows it and lays its dusk over the corridor's atmosphere.</summary>
        public void Show(bool instant = false)
        {
            if (!_built) Build();
            _root.gameObject.SetActive(true);
            RegisterPoses();
            WorldAtmosphere.Current.SetOverride(_atmosphere, instant);
        }

        public void Hide(bool instant = false)
        {
            if (_root != null) _root.gameObject.SetActive(false);
            LightChild(-1);
            WorldAtmosphere.Current.ClearOverride(instant);
        }

        /// <summary>Recolours the family banner and the tent's trim to the bloodline's crest.</summary>
        public void SetCrestColor(Color color)
        {
            _crest = color;
            if (_crestParts == null) return;
            foreach (var part in _crestParts) _kit.Tint(part, color);
            if (_lining != null) _kit.Tint(_lining, Color.Lerp(color, Color.black, 0.3f));
        }

        /// <summary>
        /// Lights the chosen child's place with a warm turning circle and a
        /// lamp; the glow glides from one child to the next. Pass -1 to clear.
        /// </summary>
        public void LightChild(int index)
        {
            if (_glow == null) return;
            bool show = ChildSpots != null && index >= 0 && index < ChildSpots.Length;
            if (!show)
            {
                _glow.gameObject.SetActive(false);
                return;
            }

            _glowTarget = transform.InverseTransformPoint(ChildSpots[index].position);
            if (!_glow.gameObject.activeSelf) _glow.localPosition = _glowTarget;
            _glow.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_glow == null || !_glow.gameObject.activeSelf) return;
            _glow.localPosition = Vector3.Lerp(_glow.localPosition, _glowTarget, 1f - Mathf.Exp(-GlowEase * Time.deltaTime));
        }

        private void OnDestroy()
        {
            if (_baked != null) _baked.Release();
            WorldKit.Discard(_sky);
        }

        private void RegisterPoses()
        {
            var camera = Camera.main;
            var rig = camera != null ? camera.GetComponent<CameraRig>() : null;
            if (rig == null) return;
            rig.HallPose = HallPose;
            rig.PickerPose = PickerPose;
        }

        private Transform Spot(string name, Vector3 at, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>Violet dusk: a cool moon key from the left, a rose horizon in the fog, long sight lines.</summary>
        private static Atmosphere Dusk() => new Atmosphere
        {
            Fog = Palette.Hex(0x4A3156),
            FogStart = 20f,
            FogEnd = 140f,
            AmbientTop = Palette.Hex(0x5A4A82),
            AmbientBottom = Palette.Hex(0x2E2238),
            Rim = Palette.Hex(0xFF9A6B),
            Key = new Color(0.62f, 0.68f, 0.95f),
            KeyIntensity = 0.55f,
            KeyRotation = Quaternion.Euler(38f, 30f, 0f),
        };

        // ---------- Building ----------

        private void Build()
        {
            _built = true;
            _root = new GameObject("Dusk").transform;
            _root.SetParent(transform, false);
            var statics = new GameObject("Static").transform;
            statics.SetParent(_root, false);
            _motion = _root.gameObject.AddComponent<WorldMotion>();

            Sky(statics);
            Backdrop(statics);
            Ground(statics);
            Den(statics);
            Campfire(statics);
            Tent(statics);
            Banner(statics);
            Glow();
            _baked = WorldBaker.Bake(statics, _kit.Art);
            SetCrestColor(_crest);
        }

        /// <summary>A curved band of vertex-coloured sky, indigo overhead to a warm horizon.</summary>
        private void Sky(Transform s)
        {
            var b = new WorldMeshBuilder();
            float[] heights = { -6f, 11f, 19f, 29f, 46f };
            Color[] colors =
            {
                Palette.Hex(0xF08A5D), Palette.Hex(0xE0707A), Palette.Hex(0x9A4F86), Palette.Hex(0x4A3270), Palette.Hex(0x1C1838),
            };
            const int columns = 14;
            const float arc = 150f;
            for (int c = 0; c < columns; c++)
            {
                float a0 = (-arc * 0.5f + arc * c / columns) * Mathf.Deg2Rad;
                float a1 = (-arc * 0.5f + arc * (c + 1) / columns) * Mathf.Deg2Rad;
                var d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0)) * SkyRadius;
                var d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1)) * SkyRadius;
                for (int r = 0; r < heights.Length - 1; r++)
                {
                    var lo = Vector3.up * heights[r];
                    var hi = Vector3.up * heights[r + 1];
                    b.Quad(d0 + lo, d0 + hi, d1 + hi, d1 + lo, colors[r], colors[r + 1], colors[r + 1], colors[r]);
                }
            }

            _sky = b.ToMesh("GD_HallSky");
            _kit.LiveHaze(_root, _sky, new Vector3(0, 0, 2f), Vector3.one, Color.white);

            // The moon, low over the left shoulder of the cliff, and a few early stars.
            var moon = new Vector3(-6f, 19f, 42f);
            _kit.Kit.Glow(_root, moon, new Vector3(3.2f, 3.2f, 0.2f), Palette.Hex(0xFFF4E0));
            _kit.LiveShine(_root, MeshFactory.Quad, moon + new Vector3(0, 0, 0.5f), Vector3.one * 11f, Palette.Hex(0xFFE9C9).WithAlpha(0.35f));
            var random = new System.Random(77);
            for (int i = 0; i < 16; i++)
            {
                float x = -16f + 32f * (float)random.NextDouble();
                float y = 17f + 20f * (float)random.NextDouble();
                var at = new Vector3(x, y, 43f);
                var size = Vector3.one * (0.5f + (float)random.NextDouble() * 0.6f);
                if (i % 5 != 0)
                {
                    _kit.Shine(s, MeshFactory.Quad, at, size, Color.white.WithAlpha(0.8f));
                    continue;
                }

                // A few twinkle on their own renderers; the rest bake into one mesh.
                var star = _kit.LiveShine(_root, MeshFactory.Quad, at, size * 1.3f, Color.white.WithAlpha(0.8f));
                _motion.Pulse(star.GetComponent<Renderer>(), Color.white.WithAlpha(0.8f), 0.6f, 1.3f + i * 0.2f, i);
            }
        }

        /// <summary>Layered mountains and pines that fade into the dusk fog.</summary>
        private void Backdrop(Transform s)
        {
            var k = _kit;
            Peak(s, new Vector3(-14f, -1f, 30f), new Vector3(20f, 15f, 20f), 0.1f);
            Peak(s, new Vector3(4f, -1f, 33f), new Vector3(22f, 18f, 22f), 0f);
            Peak(s, new Vector3(18f, -1f, 28f), new Vector3(17f, 12f, 17f), 0.15f);
            Peak(s, new Vector3(-5f, -1f, 25f), new Vector3(13f, 9f, 13f), 0.3f);
            Peak(s, new Vector3(10f, -1f, 22f), new Vector3(12f, 7f, 12f), 0.35f);

            var random = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * (3.6f + (float)random.NextDouble() * 6f), 0, 4f + (float)random.NextDouble() * 12f);
                float h = 2.2f + (float)random.NextDouble() * 2.2f;
                k.Can(s, at + Vector3.up * h * 0.15f, new Vector3(0.18f, h * 0.15f, 0.18f), Palette.Hex(0x2A1E1A));
                for (int t = 0; t < 3; t++)
                {
                    float w = h * (0.5f - t * 0.12f);
                    k.Cone(s, at + Vector3.up * (h * (0.45f + t * 0.24f)), new Vector3(w, h * 0.42f, w), Color.Lerp(Pine, Palette.Hex(0x2C4038), t * 0.3f));
                }
            }
        }

        private void Peak(Transform s, Vector3 at, Vector3 size, float light)
        {
            _kit.Cone(s, at + Vector3.up * size.y * 0.5f, size, Color.Lerp(Mountain, Palette.Hex(0x6A4E7A), light), new Vector3(0, at.x * 7f, 0));
            _kit.Cone(s, at + Vector3.up * size.y * 0.86f, new Vector3(size.x * 0.28f, size.y * 0.28f, size.z * 0.28f), Palette.Hex(0xB9AFCF), new Vector3(0, at.x * 7f, 0));
        }

        private void Ground(Transform s)
        {
            var k = _kit;
            k.Prism(s, 14, new Vector3(0, -0.1f, 8f), new Vector3(60f, 0.2f, 60f), Grass);
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(Mathf.Sin(i * 0.9f) * 0.35f, 0.01f, -1.6f + i * 1.15f);
                k.Prism(s, 6, at, new Vector3(0.9f, 0.04f, 0.7f), Color.Lerp(Earth, Rock, (i % 3) * 0.25f), new Vector3(0, i * 37f, 0));
            }

            k.Prism(s, 10, new Vector3(-0.4f, 0.005f, 2f), new Vector3(5.4f, 0.01f, 4.2f), Earth);

            var random = new System.Random(9);
            for (int i = 0; i < 26; i++)
            {
                var at = new Vector3(-5.5f + 11f * (float)random.NextDouble(), 0, -2f + 10f * (float)random.NextDouble());
                if (Mathf.Abs(at.x - FireAt.x) < 2.2f && Mathf.Abs(at.z - 2.2f) < 2.4f) continue;
                float h = 0.2f + 0.25f * (float)random.NextDouble();
                for (int b = 0; b < 3; b++)
                {
                    k.Cone(s, at + new Vector3((b - 1) * 0.08f, h * 0.5f, (b & 1) * 0.06f), new Vector3(0.08f, h, 0.08f), Color.Lerp(Grass, Palette.Hex(0x5E7A48), 0.6f), new Vector3((b - 1) * 14f, 0, (b - 1) * 18f));
                }
            }

            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-5f + 10f * (float)random.NextDouble(), 0.12f, -1f + 7f * (float)random.NextDouble());
                if (Mathf.Abs(at.x) < 2.6f && at.z < 5f) at.x += Mathf.Sign(at.x + 0.01f) * 2.6f;
                k.Rock(s, i, at, new Vector3(0.9f, 0.55f, 0.8f) * (0.6f + (float)random.NextDouble() * 0.8f), Rock, new Vector3(0, i * 53f, 0));
            }

            _fx.Motes(_root, new Vector3(0, 1.4f, 3f), new Vector3(9f, 2.4f, 7f), Palette.Hex(0xD8FF7A).WithAlpha(0.7f), 5f, 0.07f);
        }

        /// <summary>The guardian's head carved into the cliff; its open mouth is the way down.</summary>
        private void Den(Transform s)
        {
            var k = _kit;
            var stone = Palette.GalioStone;
            var dark = Palette.GalioStoneDark;
            var glow = Palette.GalioGlow;
            var d = DenAt;

            // The cliff the head is cut from.
            var random = new System.Random(3);
            float[] cliff =
            {
                -4.4f, 1.3f, 0.8f, 4f, -6f, 2.8f, 2f, 4.6f, -3.6f, 4.2f, 1.6f, 2.6f, -3f, 0.6f, -0.6f, 1.8f,
                4.3f, 1.4f, 0.8f, 4f, 6f, 3.2f, 2f, 4.8f, 3.5f, 4.4f, 1.6f, 2.4f, 3.1f, 0.6f, -0.7f, 1.7f,
                0f, 5.6f, 1.6f, 3.4f, -1.6f, 5.2f, 1.5f, 2.4f, 1.7f, 5.3f, 1.5f, 2.4f,
            };
            for (int i = 0; i < cliff.Length; i += 4)
            {
                var at = d + new Vector3(cliff[i], cliff[i + 1], cliff[i + 2]);
                var tone = Color.Lerp(Rock, Palette.Hex(0x7A6E8A), (float)random.NextDouble() * 0.6f);
                k.Rock(s, i / 4, at, new Vector3(1f, 0.9f, 0.8f) * cliff[i + 3], tone, new Vector3(0, (float)random.NextDouble() * 360f, 0));
            }

            // The face is Galio's own, carved huge: the same angry brow cornice
            // with its keystone notch, deep ember eyes, flat nose, cheekbones,
            // swept ears, the curled horn and the broken one, moss and wax on
            // the ledges. His jaw has dropped to the ground, so the way down is
            // his open mouth: the portcullis of his upper teeth hangs over the
            // door and his tusks rise either side of it.
            var light = Palette.GalioStoneLight;
            var deep = Palette.GalioStoneDeep;
            var ivory = Palette.Hex(0xD9D3C4);
            var moss = Palette.GalioMoss;
            var wax = Palette.GalioWax;
            var ember = Palette.GalioGlowDeep;
            var hot = Palette.GalioGlowHot;
            k.Solid(s, GalioShapes.Worn, d + new Vector3(0, 4.3f, 0.3f), new Vector3(4.6f, 3.4f, 1.6f), stone);
            k.Solid(s, GalioShapes.Worn, d + new Vector3(0, 5.85f, 0.15f), new Vector3(3.7f, 0.9f, 1.4f), dark);
            for (int side = -1; side <= 1; side += 2)
            {
                // Brow cornice, socket, cheekbone, swept ear.
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 1.08f, 5.02f, -0.55f), new Vector3(2.35f, 0.72f, 1.05f), light, new Vector3(-6f, -8f * side, 13f * side));
                k.Box(s, d + new Vector3(side * 0.95f, 4.3f, -0.62f), new Vector3(1.1f, 0.58f, 0.42f), deep, new Vector3(0, 0, 8f * side));
                k.Solid(s, GalioShapes.Worn, d + new Vector3(side * 1.6f, 3.55f, -0.5f), new Vector3(1.15f, 0.85f, 1.0f), stone, new Vector3(0, 20f * side, 0));
                k.Solid(s, GalioShapes.Horn, d + new Vector3(side * 2.45f, 4.5f, 0.5f), new Vector3(0.6f, 1.7f, 0.42f), stone, new Vector3(-62f, 0, -62f * side));

                // The jaw's hinges frame the door; the tusks rise from its corners.
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 1.9f, 1.4f, 0.25f), new Vector3(0.95f, 2.9f, 1.55f), stone);
                k.Solid(s, GalioShapes.Horn, d + new Vector3(side * 1.72f, 1.0f, -1.2f), new Vector3(0.5f, 1.8f, 0.5f), ivory, new Vector3(-12f, 0, -12f * side));
                k.Solid(s, GalioShapes.Fang, d + new Vector3(side * 1.22f, 0.42f, -1.32f), new Vector3(0.28f, 0.4f, 0.22f), ivory, new Vector3(0, 0, 180f));

                // His gate rune on each hinge, lit from within.
                var rune = d + new Vector3(side * 1.9f, 1.55f, -0.54f);
                k.Box(s, rune, new Vector3(0.62f, 0.78f, 0.04f), deep);
                k.Box(s, rune + new Vector3(-0.21f, -0.09f, -0.03f), new Vector3(0.09f, 0.44f, 0.04f), glow, default, 0.5f);
                k.Box(s, rune + new Vector3(0.21f, -0.09f, -0.03f), new Vector3(0.09f, 0.44f, 0.04f), glow, default, 0.5f);
                k.Box(s, rune + new Vector3(-0.11f, 0.21f, -0.03f), new Vector3(0.09f, 0.32f, 0.04f), glow, new Vector3(0, 0, -42f), 0.5f);
                k.Box(s, rune + new Vector3(0.11f, 0.21f, -0.03f), new Vector3(0.09f, 0.32f, 0.04f), glow, new Vector3(0, 0, 42f), 0.5f);
                k.Box(s, rune + new Vector3(0, -0.02f, -0.04f), new Vector3(0.1f, 0.1f, 0.04f), hot, new Vector3(0, 0, 45f), 0.9f);
                k.Box(s, rune + new Vector3(0, -0.17f, -0.04f), new Vector3(0.055f, 0.16f, 0.04f), hot, default, 0.9f);

                // Mortar courses across the cheeks: he is built like the den.
                k.Box(s, d + new Vector3(side * 1.25f, 3.05f, -0.48f), new Vector3(1.6f, 0.05f, 0.05f), deep);
                k.Box(s, d + new Vector3(side * 1.9f, 2.45f, -0.53f), new Vector3(0.95f, 0.05f, 0.05f), deep);
                k.Box(s, d + new Vector3(side * 1.9f, 0.75f, -0.53f), new Vector3(0.95f, 0.05f, 0.05f), deep);
            }

            k.Box(s, d + new Vector3(0, 3.85f, -0.48f), new Vector3(0.05f, 0.5f, 0.05f), deep);
            k.Box(s, d + new Vector3(-1.7f, 4.75f, -0.48f), new Vector3(0.05f, 0.4f, 0.05f), deep);

            // The keystone notch between the brows, an ember set in it.
            k.Solid(s, GalioShapes.Keystone, d + new Vector3(0, 4.72f, -1.0f), new Vector3(0.52f, 0.66f, 0.42f), light, new Vector3(0, 0, 180f));
            k.Box(s, d + new Vector3(0, 4.76f, -1.22f), new Vector3(0.14f, 0.14f, 0.06f), hot, new Vector3(0, 0, 45f), 0.9f);

            // A broad flat nose over the muzzle; the portcullis of his teeth over the door.
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 3.62f, -0.9f), new Vector3(1.2f, 0.82f, 0.85f), light);
            k.Solid(s, GalioShapes.Lump, d + new Vector3(-0.3f, 3.32f, -1.3f), new Vector3(0.32f, 0.22f, 0.2f), deep);
            k.Solid(s, GalioShapes.Lump, d + new Vector3(0.3f, 3.32f, -1.3f), new Vector3(0.32f, 0.22f, 0.2f), deep);
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 3.02f, -0.6f), new Vector3(3.5f, 0.6f, 1.35f), stone);
            for (int i = -2; i <= 2; i++)
            {
                k.Solid(s, GalioShapes.Fang, d + new Vector3(i * 0.56f, 2.42f, -0.98f), new Vector3(0.36f, i == 0 ? 0.62f : 0.78f, 0.28f), ivory);
            }

            // The dropped jaw: a jutting chin as the threshold, lower teeth at its corners.
            k.Solid(s, GalioShapes.Worn, d + new Vector3(0, 0.12f, -1.42f), new Vector3(3.1f, 0.38f, 0.75f), stone);

            // A ram's horn curling back on his left; a broken stump on his right.
            var curl = new[]
            {
                new Vector3(1.45f, 5.8f, 0.2f), new Vector3(2.25f, 6.6f, 0.6f), new Vector3(2.95f, 6.75f, 1.4f),
                new Vector3(3.35f, 6.05f, 1.95f), new Vector3(3.25f, 5.15f, 1.65f),
            };
            float[] widths = { 1.05f, 0.88f, 0.72f, 0.56f };
            for (int i = 0; i < curl.Length - 1; i++)
            {
                var a = curl[i];
                var b = curl[i + 1];
                k.Solid(s, GalioShapes.Horn, d + (a + b) * 0.5f, new Vector3(widths[i], (b - a).magnitude * 1.35f, widths[i]), i % 2 == 0 ? dark : stone, Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles);
            }

            var stubFrom = new Vector3(-1.45f, 5.8f, 0.2f);
            var stubTo = new Vector3(-2.05f, 6.45f, 0.62f);
            var stubTurn = Quaternion.FromToRotation(Vector3.up, stubTo - stubFrom).eulerAngles;
            k.Can(s, d + (stubFrom + stubTo) * 0.5f, new Vector3(0.95f, 0.5f, 0.95f), dark, stubTurn);
            k.Solid(s, GalioShapes.Worn, d + stubTo, new Vector3(0.9f, 0.32f, 0.9f), light, stubTurn);

            // Moss on the crown and the brow, wax run down from candles long burnt out.
            k.Solid(s, GalioShapes.Lump, d + new Vector3(-0.6f, 6.3f, -0.15f), new Vector3(1.7f, 0.42f, 1.1f), Palette.GalioMossDark);
            k.Solid(s, GalioShapes.Lump, d + new Vector3(-0.45f, 6.4f, -0.25f), new Vector3(1.1f, 0.34f, 0.8f), moss);
            k.Solid(s, GalioShapes.Lump, d + new Vector3(1.4f, 5.42f, -0.6f), new Vector3(0.9f, 0.26f, 0.6f), moss, new Vector3(0, 0, -13f));
            k.Solid(s, GalioShapes.Lump, d + new Vector3(-1.85f, 3.98f, -0.7f), new Vector3(0.7f, 0.22f, 0.5f), moss);
            // Runs of wax hang from the brow's lower edge, which climbs outward with the angry slope.
            float[] drips = { 1.78f, 0.46f, 1.62f, 0.26f, 1.5f, 0.34f, -1.48f, 0.38f, -1.34f, 0.2f, -0.62f, 0.24f };
            for (int i = 0; i < drips.Length; i += 2)
            {
                float x = drips[i];
                float edge = 4.65f + (Mathf.Abs(x) - 1.08f) * 0.23f;
                float length = drips[i + 1];
                k.Solid(s, GalioShapes.Drip, d + new Vector3(x, edge + 0.08f - length * 0.5f, -1.07f), new Vector3(0.15f, length + 0.16f, 0.15f), wax);
            }

            // Ember light leaking through cracks in his face.
            Seam(s, d + new Vector3(1.35f, 3.9f, -0.98f), d + new Vector3(1.55f, 3.55f, -0.98f), ember);
            Seam(s, d + new Vector3(1.55f, 3.55f, -0.98f), d + new Vector3(1.42f, 3.2f, -0.98f), ember);
            Seam(s, d + new Vector3(-0.7f, 5.95f, -0.62f), d + new Vector3(-0.45f, 5.65f, -0.75f), ember);
            Seam(s, d + new Vector3(-2.0f, 2.1f, -0.56f), d + new Vector3(-1.82f, 1.75f, -0.56f), ember);
            Seam(s, d + new Vector3(-1.82f, 1.75f, -0.56f), d + new Vector3(-1.95f, 1.35f, -0.56f), ember);

            // The throat: dark, with his ember light far inside and mist on the step.
            k.Box(s, d + new Vector3(0, 1.4f, 1.0f), new Vector3(2.9f, 2.9f, 0.3f), Palette.Night);
            k.Box(s, d + new Vector3(0, 0.06f, -0.75f), new Vector3(3.4f, 0.12f, 0.7f), Color.Lerp(stone, dark, 0.5f));
            k.Box(s, d + new Vector3(0, 0.15f, -0.2f), new Vector3(3.0f, 0.12f, 0.6f), stone);
            k.Halo(s, d + new Vector3(0, 1.3f, 0.6f), 3.4f, glow.WithAlpha(0.3f));
            k.Pool(s, d + new Vector3(0, 0.05f, -1.2f), 4.2f, glow.WithAlpha(0.22f));
            var mist = _kit.LiveHaze(_root, MeshFactory.Quad, d + new Vector3(0, 0.55f, -0.9f), new Vector3(4.4f, 1.3f, 1f), glow.WithAlpha(0.2f));
            _motion.Breathe(mist, 0.08f, 0.7f, 0f);
            var lamp = k.Lamp(_root, d + new Vector3(0, 1.6f, -1.3f), glow, 6.5f, 1.7f);
            _motion.Flicker(lamp, 0.06f, 21f);

            // The eyes: ember slits under the brow, slowly breathing light.
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = k.Kit.Glow(_root, d + new Vector3(side * 0.95f, 4.32f, -0.85f), new Vector3(0.78f, 0.2f, 0.08f), glow);
                eye.localEulerAngles = new Vector3(0, 0, 10f * side);
                _motion.Pulse(eye.GetComponent<Renderer>(), glow, 0.35f, 0.9f, side);
                var halo = k.LiveShine(_root, MeshFactory.Quad, d + new Vector3(side * 0.95f, 4.32f, -0.95f), new Vector3(1.9f, 1.0f, 1f), glow.WithAlpha(0.5f));
                _motion.Pulse(halo.GetComponent<Renderer>(), glow.WithAlpha(0.5f), 0.45f, 0.9f, side);
            }

            // Two warm torches flank the mouth so the den does not read as hostile.
            for (int side = -1; side <= 1; side += 2)
            {
                var at = d + new Vector3(side * 2.75f, 0, -1.3f);
                k.Can(s, at + Vector3.up * 0.75f, new Vector3(0.09f, 0.75f, 0.09f), Palette.Wood);
                k.Can(s, at + Vector3.up * 1.55f, new Vector3(0.2f, 0.1f, 0.2f), Palette.Hex(0x3A3740));
                Flame(at + Vector3.up * 1.62f, 0.5f, null);
                k.Halo(s, at + new Vector3(0, 1.9f, -0.2f), 1.6f, Palette.Torch.WithAlpha(0.35f));
            }
        }

        /// <summary>A crack in the den's face with ember light in it.</summary>
        private void Seam(Transform s, Vector3 a, Vector3 b, Color ember)
        {
            var dir = b - a;
            var turn = Quaternion.LookRotation(Vector3.back, dir).eulerAngles;
            _kit.Box(s, (a + b) * 0.5f, new Vector3(0.16f, dir.magnitude + 0.08f, 0.04f), Palette.GalioStoneDeep, turn);
            _kit.Box(s, (a + b) * 0.5f + new Vector3(0, 0, -0.02f), new Vector3(0.06f, dir.magnitude + 0.04f, 0.04f), ember, turn, 0.75f);
        }

        private void Campfire(Transform s)
        {
            var k = _kit;
            var f = FireAt;
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                k.Rock(s, i, f + new Vector3(Mathf.Cos(a) * 0.58f, 0.08f, Mathf.Sin(a) * 0.58f), new Vector3(0.3f, 0.22f, 0.26f), Color.Lerp(Rock, Palette.Hex(0x3A3346), (i % 3) * 0.3f), new Vector3(0, i * 40f, 0));
            }

            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 45f + 20f;
                k.Can(s, f + new Vector3(0, 0.12f, 0), new Vector3(0.12f, 0.42f, 0.12f), Palette.Hex(0x4A3020), new Vector3(70f, yaw, 0));
            }

            for (int i = 0; i < 5; i++)
            {
                k.Ball(s, f + new Vector3(Mathf.Cos(i * 1.3f) * 0.22f, 0.05f, Mathf.Sin(i * 1.3f) * 0.22f), Vector3.one * 0.13f, Palette.Flame, default, 2f);
            }

            // A spit across the fire on two forked sticks.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Can(s, f + new Vector3(side * 0.7f, 0.45f, 0), new Vector3(0.05f, 0.45f, 0.05f), Palette.Wood, new Vector3(0, 0, side * -6f));
            }

            k.Can(s, f + new Vector3(0, 0.86f, 0), new Vector3(0.04f, 0.78f, 0.04f), Palette.Wood, new Vector3(0, 0, 90f));
            k.Ball(s, f + new Vector3(0.05f, 0.82f, 0), new Vector3(0.3f, 0.2f, 0.22f), Palette.Hex(0x8A4A2A));

            var light = k.Lamp(_root, f + new Vector3(0.2f, 1.3f, -0.6f), Palette.Flame, 9f, 2.3f);
            Flame(f + new Vector3(0, 0.08f, 0), 1.0f, light);
            Flame(f + new Vector3(0.16f, 0.06f, 0.1f), 0.7f, null);
            Flame(f + new Vector3(-0.15f, 0.06f, -0.06f), 0.75f, null);
            _fx.Fire(_root, f + new Vector3(0, 0.15f, 0), Palette.Flame, Palette.Ember, 0.4f, 14f);
            _fx.Sparks(_root, f + new Vector3(0, 0.4f, 0), Palette.Ember, 7f, 0.35f);
            _fx.Smoke(_root, f + new Vector3(0, 1.1f, 0), new Color(0.55f, 0.5f, 0.6f, 0.14f), 0.25f, 2.5f, 0.8f);
            k.Halo(s, f + new Vector3(0, 0.7f, -0.3f), 3.2f, Palette.Flame.WithAlpha(0.3f));
            k.Pool(s, f + new Vector3(0, 0.02f, 0), 5.2f, Palette.Torch.WithAlpha(0.28f));

            // A log to sit on and a pack left against it.
            k.Can(s, f + new Vector3(-1.45f, 0.2f, 0.4f), new Vector3(0.38f, 0.65f, 0.38f), Palette.Wood, new Vector3(0, 30f, 90f));
            k.Box(s, f + new Vector3(-1.2f, 0.25f, -0.3f), new Vector3(0.42f, 0.5f, 0.3f), Palette.Leather, new Vector3(0, 20f, 0));
            k.Box(s, f + new Vector3(-1.2f, 0.53f, -0.3f), new Vector3(0.44f, 0.08f, 0.32f), Palette.Hex(0x7A5236), new Vector3(0, 20f, 0));
        }

        private void Tent(Transform s)
        {
            var k = _kit;
            var root = k.Pivot(s, "Tent", new Vector3(-2.3f, 0, 5.2f), new Vector3(0, 28f, 0));
            const float ridge = 1.7f;
            const float half = 1.05f;
            float slope = Mathf.Sqrt(ridge * ridge + half * half);
            float tilt = Mathf.Atan2(half, ridge) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(root, new Vector3(side * half * 0.5f, ridge * 0.5f, 0), new Vector3(0.05f, slope, 2.2f), Color.Lerp(Canvas, Palette.Hex(0x8A7A5A), side > 0 ? 0.35f : 0f), new Vector3(0, 0, side * tilt));
                k.Can(root, new Vector3(0, ridge * 0.5f, side * 1.1f), new Vector3(0.06f, ridge * 0.5f + 0.1f, 0.06f), Palette.Wood);
            }

            k.Box(root, new Vector3(0, 0.75f, 0.9f), new Vector3(1.6f, 1.5f, 0.05f), Palette.Hex(0x3A2A22));
            k.Halo(root, new Vector3(0, 0.6f, -1.0f), 1.6f, Palette.Torch.WithAlpha(0.4f));
            k.Pool(root, new Vector3(0, 0.02f, -1.3f), 1.8f, Palette.Torch.WithAlpha(0.2f));

            // Live parts: the flap and the crest pennant move in the breeze.
            var live = _kit.Pivot(_root, "TentLive", root.localPosition, root.localEulerAngles);
            var flap = _kit.Pivot(live, "Flap", new Vector3(-0.08f, ridge - 0.05f, -1.12f), new Vector3(0, 0, -tilt - 6f));
            _kit.LiveSolid(flap, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -slope * 0.42f, 0), new Vector3(0.6f, slope * 0.84f, 0.03f), Canvas);
            _motion.Sway(flap, Vector3.up, 9f, 0.9f, 0.3f);
            var stripe = _kit.LiveSolid(live, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(-half * 0.9f, 0.18f, 0), new Vector3(0.06f, 0.16f, 2.24f), _crest, new Vector3(0, 0, -tilt));
            var stripe2 = _kit.LiveSolid(live, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(half * 0.9f, 0.18f, 0), new Vector3(0.06f, 0.16f, 2.24f), _crest, new Vector3(0, 0, tilt));
            k.Can(root, new Vector3(0, ridge + 0.4f, -1.1f), new Vector3(0.03f, 0.4f, 0.03f), Palette.Wood);
            var pennant = _kit.Pivot(live, "Pennant", new Vector3(0, ridge + 0.75f, -1.1f), new Vector3(0, -90f, 0));
            var flag = _kit.LiveSolid(pennant, WorldMeshes.Pennant, new Vector3(0.02f, 0, 0), new Vector3(0.4f, 0.32f, 1f), _crest, new Vector3(0, 0, 90f));
            _motion.Sway(pennant, Vector3.up, 16f, 1.3f, 1.1f);

            var lamp = _kit.Lamp(live, new Vector3(0, 0.9f, -1.5f), Palette.Torch, 3.2f, 1.0f);
            _motion.Flicker(lamp, 0.15f, 4f);
            AddCrest(stripe, stripe2, flag);
        }

        private void Banner(Transform s)
        {
            var k = _kit;
            var at = new Vector3(2.4f, 0, 4.3f);
            k.Can(s, at + Vector3.up * 1.7f, new Vector3(0.09f, 1.7f, 0.09f), Palette.Wood);
            k.Box(s, at + new Vector3(0, 3.2f, -0.05f), new Vector3(1.2f, 0.07f, 0.07f), Palette.Wood);
            k.Ball(s, at + Vector3.up * 3.48f, Vector3.one * 0.18f, Palette.Gold, default, 0.4f);
            k.Rock(s, 2, at + new Vector3(0.1f, 0.1f, 0.05f), new Vector3(0.6f, 0.35f, 0.55f), Rock);

            var hang = _kit.Pivot(_root, "Banner", at + new Vector3(0, 3.16f, -0.1f));
            var cloth = _kit.LiveSolid(hang, WorldMeshes.Pennant, Vector3.zero, new Vector3(1.05f, 1.35f, 1f), _crest);
            var lining = _kit.LiveSolid(hang, WorldMeshes.Pennant, new Vector3(0, -0.06f, -0.012f), new Vector3(0.84f, 1.24f, 0.6f), Color.Lerp(_crest, Color.black, 0.3f));
            _kit.LiveSolid(hang, MeshFactory.Torus, new Vector3(0, -0.8f, -0.03f), new Vector3(0.42f, 0.42f, 0.42f), Palette.Gold, new Vector3(90f, 0, 0), 0.3f);
            _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -0.8f, -0.03f), new Vector3(0.08f, 0.34f, 0.02f), Palette.Gold, default, 0.3f);
            _motion.Sway(hang, Vector3.right, 7f, 0.8f, 0.6f);
            _motion.Sway(hang, Vector3.up, 6f, 0.55f, 2.1f);
            AddCrest(cloth, null, null);
            _lining = lining.GetComponent<Renderer>();
        }

        private void AddCrest(Transform a, Transform b, Transform c)
        {
            int count = (_crestParts == null ? 0 : _crestParts.Length) + (a != null ? 1 : 0) + (b != null ? 1 : 0) + (c != null ? 1 : 0);
            var parts = new Renderer[count];
            int n = 0;
            if (_crestParts != null)
            {
                foreach (var p in _crestParts) parts[n++] = p;
            }

            if (a != null) parts[n++] = a.GetComponent<Renderer>();
            if (b != null) parts[n++] = b.GetComponent<Renderer>();
            if (c != null) parts[n++] = c.GetComponent<Renderer>();
            _crestParts = parts;
        }

        /// <summary>The picker's highlight: a warm turning circle, a ground glow and a lamp, moved between children.</summary>
        private void Glow()
        {
            _glow = _kit.Pivot(_root, "ChosenGlow", Vector3.zero);
            var circle = _kit.Pivot(_glow, "Circle", new Vector3(0, 0.03f, 0));
            _kit.LiveShine(circle, WorldMeshes.RuneCircle, Vector3.zero, new Vector3(1.3f, 1f, 1.3f), Palette.Gold.WithAlpha(0.8f));
            _motion.Spin(circle, Vector3.up, 25f);
            var pool = _kit.LiveShine(_glow, MeshFactory.Quad, new Vector3(0, 0.02f, 0), new Vector3(2.2f, 2.2f, 1f), Palette.Torch.WithAlpha(0.4f), new Vector3(90f, 0, 0));
            _motion.Pulse(pool.GetComponent<Renderer>(), Palette.Torch.WithAlpha(0.4f), 0.3f, 2f, 0f);
            _kit.Lamp(_glow, new Vector3(0, 1.7f, -0.6f), Palette.Ember, 3.2f, 1.5f);
            _glow.gameObject.SetActive(false);
        }

        private void Flame(Vector3 at, float size, Light light)
        {
            var pivot = _kit.Pivot(_root, "Flame", at);
            _kit.Flame(pivot, Vector3.zero, new Vector3(0.45f, 1f, 0.45f) * size, Palette.Flame);
            _kit.Flame(pivot, new Vector3(0, 0.02f * size, 0), new Vector3(0.24f, 0.6f, 0.24f) * size, Palette.Ember);
            _motion.Fire(pivot, light, 0.32f, at.x * 2.3f + at.z * 1.1f);
        }
    }
}
