using System.Collections.Generic;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The Hall: the den's mouth at dusk, where the bloodline camps between
    /// runs. Galio's own face, carved as a stepped gatehouse at the foot of the
    /// mountains, opens onto the dungeon: the way down is his mouth, his eye
    /// slots lit pale teal, lanterns hanging in the corners of the mouth and
    /// amber light deep in its stepped doorways. The family's campfire and tent
    /// sit in front of it on the left and the banner on the right; the menu
    /// camera keeps the sky above the crown clear and the heir, fire and tent
    /// above the bottom of the screen. The scene stands far off to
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

        /// <summary>Where the sun went down, in degrees from straight ahead: behind the left shoulder of the den.</summary>
        private const float SunsetBearing = -30f;

        /// <summary>The camp and the den, in the Hall's own frame: what gets baked shade and firelight. The country beyond is too far to show it.</summary>
        private static readonly Bounds ShadeBox = new Bounds(new Vector3(-0.8f, 4.2f, 4.6f), new Vector3(16f, 9.4f, 17f));

        private static readonly Vector3 FireAt = new Vector3(-0.75f, 0f, 1.1f);
        /// <summary>
        /// The den's face, at the foot of its mouth. Set left of the heir so the
        /// menu camera sees the eyes and the near side of the mouth beside him,
        /// and low enough that the crown stays under the top fifth of the frame.
        /// </summary>
        private static readonly Vector3 DenAt = new Vector3(-1.45f, 0f, 8.8f);
        private static readonly Vector3 TentAt = new Vector3(-2.95f, 0f, 4.3f);
        private static readonly Color Ivory = Palette.Hex(0xE8D9C6);
        private static readonly Color Canvas = Palette.Hex(0xD9B294);
        private static readonly Color Grass = Palette.Hex(0x453252);
        private static readonly Color Earth = Palette.Hex(0x5E4252);
        private static readonly Color Rock = Palette.Hex(0x575068);
        private static readonly Color Mountain = Palette.Hex(0x4A3069);
        private static readonly Color Pine = Palette.Hex(0x2B2146);

        private WorldKit _kit;
        private WorldFx _fx;
        private Transform _root;
        private WorldMotion _motion;
        private WorldBaker.Baked _baked;
        private HallLights _lights;
        private readonly Dictionary<Transform, int> _lit = new Dictionary<Transform, int>();
        private readonly List<LiveLight> _liveLights = new List<LiveLight>();
        private Renderer _skyBand;
        private Transform _key;
        private bool _kept;
        private float _night;
        private Mesh _sky;
        private readonly Mesh[] _clouds = new Mesh[2];

        /// <summary>Shapes made for one use, thrown away once they are baked.</summary>
        private readonly System.Collections.Generic.List<Mesh> _scratch = new System.Collections.Generic.List<Mesh>();
        private Atmosphere _atmosphere;
        private Renderer[] _crestParts;
        private Color _crest = Palette.Cape;
        private Mesh _folds;
        private Renderer _nearStripe;
        private Transform _glow;
        private Transform[] _decor;
        private int _decorShown = -1;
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

        /// <summary>The den's face square on, for galleries.</summary>
        public CameraPose DenPose { get; private set; }

        public bool Showing => _root != null && _root.gameObject.activeSelf;

        /// <summary>The forest left and right of the clearing, standing only in a window wider than a phone.</summary>
        public HallSides Sides { get; private set; }

        /// <summary>The lights a scene can put out and light again. Null before the Hall is built.</summary>
        public HallLights Lights => _lights;

        /// <summary>How far the dusk has turned to night, 0 to 1 (<see cref="SetNight"/>).</summary>
        public float Night => _night;

        /// <summary>The middle of the doorway in his mouth, in the world.</summary>
        public Vector3 MouthPoint => transform.TransformPoint(DenAt + new Vector3(0f, 0.75f, 0.9f));

        /// <summary>Between the stone eyes, in the world.</summary>
        public Vector3 EyePoint => transform.TransformPoint(DenAt + new Vector3(0f, 2.86f, -0.1f));

        /// <summary>The key by the gate while it hangs there, else null.</summary>
        public Transform Key => _key != null && _key.gameObject.activeSelf ? _key : null;

        /// <summary>His eyes since he gave up the key.</summary>
        public static readonly Color GoldEyes = Palette.Hex(0xFF9A2C);

        /// <summary>His eyes while the secret boss is awake below.</summary>
        public static readonly Color RedEyes = Palette.Hex(0xFF2A1F);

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

            HallPose = new CameraPose(transform.TransformPoint(new Vector3(0.3f, 2.3f, -5.6f)), transform.TransformPoint(new Vector3(-0.7f, 2.9f, 6f)), 56f);
            DenPose = new CameraPose(transform.TransformPoint(DenAt + new Vector3(0.7f, 1.8f, -8.6f)), transform.TransformPoint(DenAt + new Vector3(0f, 2.0f, 0f)), 46f);
            PickerPose = new CameraPose(transform.TransformPoint(new Vector3(0.25f, 4.6f, -5.0f)), transform.TransformPoint(new Vector3(0.25f, 0.9f, 3.0f)), 52f);
            RegisterPoses();
        }

        /// <summary>Builds the Hall on first use, shows it and lays its dusk over the corridor's atmosphere.</summary>
        public void Show(bool instant = false)
        {
            if (!_built) Build();
            _root.gameObject.SetActive(true);
            RegisterPoses();
            Usual();
            WorldAtmosphere.Current.SetOverride(_atmosphere, instant);
        }

        /// <summary>
        /// The lasting mark of the last scene: once the family holds the gate
        /// key, the stone eyes are gold instead of teal and the key hangs on
        /// the wall beside the gate.
        /// </summary>
        public void SetKeyTaken(bool taken)
        {
            _kept = taken;
            if (!_built) return;
            EyesTo(taken ? GoldEyes : Color.clear);
            if (taken && _key == null) _key = HangKey();
            if (_key != null) _key.gameObject.SetActive(taken);
        }

        /// <summary>Gives the stone eyes and the gate sigils a colour; clear for their own teal.</summary>
        public void EyesTo(Color color)
        {
            if (_lights == null) return;
            _lights.Recolor(HallLight.Eyes, color, EyeTeal);
            _lights.Recolor(HallLight.Sigils, color, EyeTeal);
        }

        /// <summary>Hides the key on its hook while a scene shows it in a hand.</summary>
        public void ShowKey(bool shown)
        {
            if (_key == null && shown) _key = HangKey();
            if (_key != null) _key.gameObject.SetActive(shown);
        }

        /// <summary>
        /// Turns the dusk to night (1) or back (0): the fog, the light and the
        /// sky band go together. Only the scenes do this.
        /// </summary>
        public void SetNight(float night, bool instant = false)
        {
            night = Mathf.Clamp01(night);
            if (!instant && Mathf.Abs(night - _night) < 0.001f) return;
            _night = night;
            WorldAtmosphere.Current.SetOverride(Atmosphere.Lerp(_atmosphere, Midnight(), night), instant);
            if (_skyBand != null) _kit.Tint(_skyBand, Color.Lerp(Color.white, NightSky, night));
        }

        /// <summary>Every light as the Hall has it between runs, whatever a scene left behind.</summary>
        public void Usual()
        {
            if (!_built) return;
            _lights.SetAll(1f);
            SetKeyTaken(_kept);
            if (_night > 0f) SetNight(0f, true);
            Shine();
        }

        /// <summary>
        /// Draws every light as it has just been set, in this frame: behind a
        /// cut there must be no picture of the Hall as it was before it.
        /// </summary>
        public void Settle()
        {
            if (!_built) return;
            Shine();
            WorldAtmosphere.Current.Refresh();
            _motion.Sample(Time.time);
        }

        public void Hide(bool instant = false)
        {
            if (_root != null) _root.gameObject.SetActive(false);
            LightChild(-1);
            WorldAtmosphere.BakedLight = 1f;
            WorldAtmosphere.Current.ClearOverride(instant);
        }

        /// <summary>Recolours the family banner and the tent's trim to the bloodline's crest.</summary>
        public void SetCrestColor(Color color)
        {
            _crest = color;
            if (_crestParts == null) return;
            // Cloth at dusk: a step darker than the crest on the interface.
            foreach (var part in _crestParts) _kit.Tint(part, Color.Lerp(color, Palette.Hex(0x4A1838), 0.42f));
            // The hem beside the fire takes its light full on: darker still, or it burns neon.
            if (_nearStripe != null) _kit.Tint(_nearStripe, Color.Lerp(color, Palette.Hex(0x2E1026), 0.72f));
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

        /// <summary>The light the lanterns, the mouth and the fire throw on the stone goes with them.</summary>
        private void Shine()
        {
            _lights.Commit();
            WorldAtmosphere.BakedLight = _lights.Burning;
        }

        private void Update()
        {
            if (_lights != null) Shine();
            if (_glow == null || !_glow.gameObject.activeSelf) return;
            _glow.localPosition = Vector3.Lerp(_glow.localPosition, _glowTarget, 1f - Mathf.Exp(-GlowEase * Time.deltaTime));
        }

        private void OnDestroy()
        {
            if (_baked != null) _baked.Release();
            WorldKit.Discard(_sky);
            foreach (var cloud in _clouds) WorldKit.Discard(cloud);
            WorldKit.Discard(_folds);
        }

        private void RegisterPoses()
        {
            var camera = Camera.main;
            var rig = camera != null ? camera.GetComponent<CameraRig>() : null;
            if (rig == null) return;
            rig.HallPose = HallPose;
            rig.PickerPose = PickerPose;
        }

        private static Vector4 WithFull(Vector3 place) => new Vector4(place.x, place.y, place.z, 1f);

        private Transform Spot(string name, Vector3 at, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>Violet dusk after the key art: a rose key from the left, plum shade, a dark foreground round the fire.</summary>
        private static Atmosphere Dusk() => new Atmosphere
        {
            Fog = Palette.Hex(0x54307A),
            FogStart = 16f,
            FogEnd = 105f,
            AmbientTop = Palette.Hex(0x5E4686),
            AmbientBottom = Palette.Hex(0x3A2344),
            Rim = Palette.Hex(0xFF9A6B),
            Key = new Color(0.98f, 0.74f, 0.82f),
            KeyIntensity = 0.66f,
            KeyRotation = Quaternion.Euler(38f, 42f, 0f),
            Depth = new Vector4(0.3f, 0f, 0.3f, 0.3f),
            Shade = Palette.Hex(0x5C3C86).WithAlpha(0.85f),
            // The last of the sun, low behind the den: the haze burns there and the feet of the mountains sink into it.
            HazeGlow = Palette.Hex(0xFF8A66).WithAlpha(0.55f),
            HazeWidth = 13f,
            HazeAt = Offset + Quaternion.Euler(0, SunsetBearing, 0) * new Vector3(0, 0, 38f) + new Vector3(0, 2.5f, 0),
            Mist = Palette.Hex(0x7A4A92).WithAlpha(0.7f),
            // Behind the den, from the menu's far camera as from the picker's near one: the den stands clear of it.
            MistShape = new Vector2(0.3f, 3f),
            MistFrom = WithFull(Offset + DenAt),
            Grade = new Grade
            {
                Darks = Palette.Hex(0x6A4696).WithAlpha(0.32f), Lights = Palette.Hex(0x9A8268).WithAlpha(0.14f),
                Saturation = 1.06f, Contrast = 1.05f, Bloom = 0.6f, Vignette = 0.2f,
            },
        };

        private static readonly Color EyeTeal = Palette.GalioSigil.WithAlpha(0.42f);
        private static readonly Color NightSky = new Color(0.2f, 0.24f, 0.5f, 1f);

        /// <summary>The same place after midnight: blue, close and still, the moon the only light that is not ours.</summary>
        private static Atmosphere Midnight() => new Atmosphere
        {
            Fog = Palette.Hex(0x141536),
            FogStart = 12f,
            FogEnd = 90f,
            AmbientTop = Palette.Hex(0x27305E),
            AmbientBottom = Palette.Hex(0x110F26),
            Rim = Palette.Hex(0x7E96E6),
            Key = new Color(0.55f, 0.66f, 1f),
            KeyIntensity = 0.3f,
            KeyRotation = Quaternion.Euler(38f, 42f, 0f),
            Depth = new Vector4(0.3f, 0f, 0.3f, 0.3f),
        };

        // ---------- Building ----------

        /// <summary>A light's moving part, remembered until the switchboard exists.</summary>
        private struct LiveLight
        {
            public HallLight Light;
            public int Entry;
            public ParticleSystem Particles;
        }

        /// <summary>Marks a baked part as belonging to a light.</summary>
        private Transform Lit(HallLight light, Transform part)
        {
            if (part != null) _lit[part] = (int)light;
            return part;
        }

        private void Lit(HallLight light, int entry) => _liveLights.Add(new LiveLight { Light = light, Entry = entry });

        private void Lit(HallLight light, ParticleSystem particles) => _liveLights.Add(new LiveLight { Light = light, Entry = -1, Particles = particles });

        private void Build()
        {
            _built = true;
            WorldSurface.Begin();
            WorldSurface.Declare(SurfaceKind.Cloth, Ivory);
            WorldSurface.DeclareMix(SurfaceKind.Cloth, Canvas, Palette.Hex(0x8A7A5A));
            WorldSurface.DeclareMix(SurfaceKind.Stone, Earth, Grass);
            WorldSurface.DeclareMix(SurfaceKind.Stone, Rock, Grass);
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
            _baked = WorldBaker.Bake(statics, _kit.Art, ShadeBox, _lit);
            foreach (var mesh in _scratch) WorldKit.Discard(mesh);
            _scratch.Clear();
            Sides = HallSides.Create(_root, _kit, _fx);
            _lit.Clear();
            _lights = new HallLights(_baked, _motion);
            foreach (var live in _liveLights)
            {
                if (live.Entry >= 0) _lights.Add(live.Light, live.Entry);
                else _lights.Add(live.Light, live.Particles);
            }

            _liveLights.Clear();
            SetCrestColor(_crest);
        }

        /// <summary>
        /// The dusk sky, a full ring of vertex colour: plum overhead, rose at the
        /// horizon, and one side of it still burning where the sun went down.
        /// </summary>
        private void Sky(Transform s)
        {
            var b = new WorldMeshBuilder();
            float[] heights = { -8f, 2f, 6f, 10f, 14.5f, 20f, 28f, 38f, 60f };
            Color[] cool =
            {
                Palette.Hex(0xA8456E), Palette.Hex(0xA04276), Palette.Hex(0x8A3A7A), Palette.Hex(0x713479), Palette.Hex(0x592C73),
                Palette.Hex(0x442563), Palette.Hex(0x341D51), Palette.Hex(0x281742), Palette.Hex(0x1D1134),
            };
            Color[] warm =
            {
                Palette.Hex(0xFFA060), Palette.Hex(0xFF9562), Palette.Hex(0xF27C6C), Palette.Hex(0xD0607A), Palette.Hex(0x9C4680),
                Palette.Hex(0x643072), Palette.Hex(0x402257), Palette.Hex(0x2B1845), Palette.Hex(0x1D1134),
            };
            const int columns = 48;
            Color Paint(int row, float angle)
            {
                float off = Mathf.DeltaAngle(angle, SunsetBearing) / 46f;
                return Color.Lerp(cool[row], warm[row], Mathf.Exp(-off * off));
            }

            for (int c = 0; c < columns; c++)
            {
                float g0 = 360f * c / columns, g1 = 360f * (c + 1) / columns;
                var d0 = Bearing(g0) * SkyRadius;
                var d1 = Bearing(g1) * SkyRadius;
                for (int r = 0; r < heights.Length - 1; r++)
                {
                    var lo = Vector3.up * heights[r];
                    var hi = Vector3.up * heights[r + 1];
                    b.Quad(d0 + lo, d0 + hi, d1 + hi, d1 + lo, Paint(r, g0), Paint(r + 1, g0), Paint(r + 1, g1), Paint(r, g1));
                }
            }

            _sky = b.ToMesh("GD_HallSky");
            _skyBand = _kit.Sky(_root, _sky, new Vector3(0, 0, 2f), 0).GetComponent<Renderer>();
            Clouds();

            // The moon, low over the left shoulder of the cliff, and a few early stars.
            var moon = new Vector3(-13.5f, 12f, 42f);
            _kit.Kit.Glow(_root, moon, new Vector3(3.4f, 3.4f, 0.2f), Palette.Hex(0xFFE0BC));
            _kit.LiveShine(_root, MeshFactory.Quad, moon + new Vector3(0, 0, 0.5f), Vector3.one * 11f, Palette.Hex(0xFFE9C9).WithAlpha(0.3f));
            // The haze greys the far disc; a second soft one on top gives it back its cream.
            _kit.LiveShine(_root, MeshFactory.Quad, moon - new Vector3(0, 0, 0.4f), Vector3.one * 4.2f, Palette.Hex(0xFFDDB0).WithAlpha(0.62f));
            var random = new System.Random(77);
            for (int i = 0; i < 16; i++)
            {
                float x = -16f + 32f * (float)random.NextDouble();
                float y = 11f + 20f * (float)random.NextDouble();
                var at = new Vector3(x, y, 43f);
                var size = Vector3.one * (0.24f + (float)random.NextDouble() * 0.3f);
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

        private static Vector3 Bearing(float degrees) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0, Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>
        /// Two rings of long evening cloud that turn very slowly behind the
        /// peaks. Each cloud is a soft lens: clear at its rim, thickest along its
        /// belly, rose underneath where the dusk still reaches it and plum on top.
        /// </summary>
        private void Clouds()
        {
            for (int ring = 0; ring < 2; ring++)
            {
                var b = new WorldMeshBuilder();
                float radius = SkyRadius - 1.5f - ring * 1.5f;
                int count = ring == 0 ? 13 : 10;
                for (int i = 0; i < count; i++)
                {
                    float at = 360f * (i + WorldNoise.Hash(i, 3, 90 + ring) * 0.7f) / count;
                    float y = (ring == 0 ? 11f : 15f) + WorldNoise.Hash(i, 4, 90 + ring) * 8f;
                    float half = 9f + WorldNoise.Hash(i, 5, 90 + ring) * 12f;
                    float thick = 1.2f + WorldNoise.Hash(i, 6, 90 + ring) * 1.9f;
                    float alpha = 0.24f + WorldNoise.Hash(i, 7, 90 + ring) * 0.24f;
                    const int steps = 14;
                    for (int n = 0; n < steps; n++)
                    {
                        float u0 = n / (float)steps, u1 = (n + 1) / (float)steps;
                        Slice(b, radius, at, half, y, thick, alpha, u0, u1, i + ring * 40);
                    }
                }

                var mesh = b.ToMesh("GD_Clouds");
                _clouds[ring] = mesh;
                var t = _kit.Sky(_root, mesh, new Vector3(0, 0, 2f), ring + 1);
                _motion.Spin(t, Vector3.up, ring == 0 ? 0.22f : 0.38f);
            }
        }

        private static void Slice(WorldMeshBuilder b, float radius, float at, float half, float y, float thick, float alpha, float u0, float u1, int seed)
        {
            // Rim, belly, middle, top rim: heights in units of the cloud's thickness, and how solid each row is.
            float[] rows = { -0.7f, -0.05f, 0.4f, 1.1f };
            float[] solid = { 0f, 1f, 0.62f, 0f };
            Vector3 At(float u, float row)
            {
                float swell = Swell(u);
                float ragged = (WorldNoise.Layers(u * 7f, seed * 3.1f, seed, 3) - 0.5f) * 1.3f;
                return Bearing(at + (u * 2f - 1f) * half) * radius + Vector3.up * (y + (row * (1f + Mathf.Max(0f, row) * ragged * 1.6f) + ragged * 0.35f) * thick * swell);
            }

            float Swell(float u) => Mathf.Sqrt(Mathf.Max(0f, 1f - (u * 2f - 1f) * (u * 2f - 1f)));
            Color Paint(float u, int r)
            {
                float off = Mathf.DeltaAngle(at + (u * 2f - 1f) * half, SunsetBearing) / 60f;
                float glow = Mathf.Exp(-off * off);
                var belly = Color.Lerp(Palette.Hex(0xA04C80), Palette.Hex(0xFF9A74), glow);
                var back = Color.Lerp(Palette.Hex(0x3E2360), Palette.Hex(0x7A3A72), glow);
                var c = Color.Lerp(belly, back, r <= 1 ? 0f : r == 2 ? 0.7f : 1f);
                c.a = alpha * solid[r] * Mathf.Clamp01(Swell(u) * 1.3f);
                return c;
            }

            for (int r = 0; r < 3; r++)
            {
                b.Quad(At(u0, rows[r]), At(u0, rows[r + 1]), At(u1, rows[r + 1]), At(u1, rows[r]), Paint(u0, r), Paint(u0, r + 1), Paint(u1, r + 1), Paint(u1, r));
            }
        }

        /// <summary>
        /// Two ranges of weathered mountains (<see cref="WorldTerrain"/>), the
        /// far one paler and higher, and a stand of pines in front of them.
        /// </summary>
        private void Backdrop(Transform s)
        {
            var k = _kit;
            // Kept low: from the menu camera the upper third of the frame is sky.
            Range(s, new Rect(-46f, 0f, 92f, 16f), 88, 14, 26.5f, 4117, 3400, 1f, 1.9f, new WorldTerrain.Paints
            {
                Rock = Palette.Hex(0x7A4C92), Steep = Palette.Hex(0x4A2C6C), Scree = Palette.Hex(0x7E4F88), Snow = Palette.Hex(0xF0CCDE), SnowLine = 9f, ScreeLine = 4.5f,
            },
                new WorldTerrain.Summit(-15f, 8f, 19f, 13f), new WorldTerrain.Summit(4.5f, 9f, 20f, 13f), new WorldTerrain.Summit(18f, 7f, 16f, 12f),
                new WorldTerrain.Summit(-32f, 8f, 16f, 14f), new WorldTerrain.Summit(33f, 8f, 18f, 14f), new WorldTerrain.Summit(-5f, 10f, 14f, 10f));
            Range(s, new Rect(-40f, 0f, 80f, 9f), 84, 9, 18.5f, 733, 2200, 0.7f, 1.7f, new WorldTerrain.Paints
            {
                Rock = Palette.Hex(0x573470), Steep = Palette.Hex(0x38214F), Scree = Palette.Hex(0x5E3C6C), Snow = Palette.Hex(0xCFA6C8), SnowLine = 30f, ScreeLine = 3f,
            },
                new WorldTerrain.Summit(-12f, 5f, 8f, 8f), new WorldTerrain.Summit(9.5f, 5f, 7.6f, 7.5f), new WorldTerrain.Summit(-24f, 5f, 8f, 9f),
                new WorldTerrain.Summit(22f, 5f, 8.6f, 9f), new WorldTerrain.Summit(-37f, 5f, 8f, 8f), new WorldTerrain.Summit(36f, 5f, 7f, 8f));

            Beyond(s);
            var random = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * (3.6f + (float)random.NextDouble() * 6f), 0, 4f + (float)random.NextDouble() * 12f);
                float h = 2.2f + (float)random.NextDouble() * 2.2f;
                if (Mathf.Abs(at.x - DenAt.x) < 3.6f && at.z > 6f) continue;
                k.Can(s, at + Vector3.up * h * 0.15f, new Vector3(0.18f, h * 0.15f, 0.18f), Palette.Hex(0x2A1E1A));
                for (int t = 0; t < 3; t++)
                {
                    float w = h * (0.5f - t * 0.12f);
                    k.Cone(s, at + Vector3.up * (h * (0.45f + t * 0.24f)), new Vector3(w, h * 0.42f, w), Color.Lerp(Pine, Palette.Hex(0x4A3A66), t * 0.3f));
                }
            }
        }

        /// <summary>
        /// The low hills behind both ranges. The plain ends before the
        /// mountains do, so between their feet the burning sky showed through
        /// as orange cracks; these stand in the gap, always under the eye's
        /// own height and so never on the skyline.
        /// </summary>
        private void Beyond(Transform s)
        {
            var b = new WorldMeshBuilder();
            const int count = 40;
            const float reach = 74f;
            float Top(int i) => 3.9f + 1.1f * WorldNoise.Hash(i, 7, 119);
            var foot = Palette.Hex(0x7E4F88);
            var crest = Palette.Hex(0x6A4280);
            for (int i = 0; i < count; i++)
            {
                float x0 = Mathf.Lerp(-reach, reach, i / (float)count), x1 = Mathf.Lerp(-reach, reach, (i + 1) / (float)count);
                b.Quad(new Vector3(x0, -4f, 43f), new Vector3(x0, Top(i), 43f), new Vector3(x1, Top(i + 1), 43f), new Vector3(x1, -4f, 43f), foot, crest, crest, foot);
            }

            var mesh = b.ToMesh("GD_Beyond");
            _kit.Solid(s, mesh, Vector3.zero, Vector3.one, Color.white);
            _scratch.Add(mesh);
        }

        private void Range(Transform s, Rect area, int columns, int rows, float z, int seed, int drops, float scale, float hold, WorldTerrain.Paints paints, params WorldTerrain.Summit[] summits)
        {
            var heights = WorldTerrain.Heights(summits, area, columns, rows, seed, drops, scale, hold);
            var b = new WorldMeshBuilder();
            WorldTerrain.Build(b, heights, area, columns, rows, Vector3.zero, paints, seed);
            var mesh = b.ToMesh("GD_Range");
            WorldSurface.Land(mesh);
            _kit.Solid(s, mesh, new Vector3(0, -0.6f, z), Vector3.one, Color.white);
            _scratch.Add(mesh);
        }

        /// <summary>
        /// The ground: flat where people stand, rolling away into the dusk.
        /// Trodden earth round the fire and up to the den's mouth, thinning
        /// into grass, all in one sheet of small facets.
        /// </summary>
        private void Field(Transform s)
        {
            var b = new WorldMeshBuilder();
            // Finest round the fire; it runs on under the menu's camera, which stands far back.
            float[] xs = Spread(-54f, 54f, 0.95f, 0.3f);
            float[] zs = Spread(-22f, 34f, 0.95f, 2.5f);
            for (int z = 0; z + 1 < zs.Length; z++)
            {
                for (int x = 0; x + 1 < xs.Length; x++)
                {
                    Vector3 p0 = Lie(xs, zs, x, z), p1 = Lie(xs, zs, x, z + 1), p2 = Lie(xs, zs, x + 1, z + 1), p3 = Lie(xs, zs, x + 1, z);
                    // Cut across the shorter way.
                    if ((p2 - p0).sqrMagnitude < (p3 - p1).sqrMagnitude)
                    {
                        b.Triangle(p0, p1, p2, Trodden((p0 + p1 + p2) / 3f));
                        b.Triangle(p0, p2, p3, Trodden((p0 + p2 + p3) / 3f));
                    }
                    else
                    {
                        b.Triangle(p0, p1, p3, Trodden((p0 + p1 + p3) / 3f));
                        b.Triangle(p1, p2, p3, Trodden((p1 + p2 + p3) / 3f));
                    }
                }
            }

            var mesh = b.ToMesh("GD_Field");
            WorldSurface.Land(mesh);
            _kit.Solid(s, mesh, Vector3.zero, Vector3.one, Color.white);
            _scratch.Add(mesh);
        }

        /// <summary>Grid lines from one side to the other, <paramref name="step"/> apart around <paramref name="centre"/> and ever wider away from it.</summary>
        private static float[] Spread(float from, float to, float step, float centre)
        {
            var lines = new System.Collections.Generic.List<float> { centre };
            for (float at = centre, d = step; at > from; d *= 1.09f) lines.Insert(0, at -= d);
            for (float at = centre, d = step; at < to; d *= 1.09f) lines.Add(at += d);
            return lines.ToArray();
        }

        private static Vector3 Lie(float[] xs, float[] zs, int x, int z)
        {
            // Every other column stands half a row further on and every corner off its place, so no row of facets shows.
            float wide = Step(xs, x), deep = Step(zs, z);
            float jx = xs[x] + (WorldNoise.Hash(x, z, 61) - 0.5f) * 0.5f * wide;
            float jz = zs[z] + ((x & 1) * 0.5f + (WorldNoise.Hash(x, z, 62) - 0.5f) * 0.42f) * deep;
            float far = Mathf.InverseLerp(9f, 26f, new Vector2(jx - 0.3f, jz - 4f).magnitude);
            float y = far * ((WorldNoise.Layers(jx * 0.11f, jz * 0.11f, 63, 3) - 0.42f) * 3.2f);
            return new Vector3(jx, y, jz);
        }

        private static float Step(float[] lines, int i) => i + 1 < lines.Length ? lines[i + 1] - lines[i] : lines[i] - lines[i - 1];

        private static Color Trodden(Vector3 at)
        {
            float wander = (WorldNoise.Layers(at.x * 0.55f, at.z * 0.55f, 71, 3) - 0.5f) * 2.4f;
            float camp = new Vector2((at.x - 0.2f) / 1.25f, at.z - 1.4f).magnitude - 2.9f + wander;
            // The path from the camp to the den's mouth.
            float along = Mathf.InverseLerp(2f, DenAt.z, at.z);
            float path = Mathf.Abs(at.x - Mathf.Lerp(0f, DenAt.x, along)) - 0.8f + wander * 0.5f + (at.z > DenAt.z || at.z < 1f ? 9f : 0f);
            float bare = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, 0.9f, Mathf.Min(camp, path)));
            var turf = Color.Lerp(Grass, Palette.Hex(0x553A62), WorldNoise.Value(at.x * 0.9f, at.z * 0.9f, 72));
            var c = Color.Lerp(turf, Color.Lerp(Earth, Rock, WorldNoise.Value(at.x * 1.3f, at.z * 1.3f, 73) * 0.35f), bare);
            c *= 0.94f + 0.12f * WorldNoise.Hash(Mathf.RoundToInt(at.x * 37f), Mathf.RoundToInt(at.z * 37f), 74);
            c.a = 1f;
            return c;
        }

        private void Ground(Transform s)
        {
            var k = _kit;
            Field(s);
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(Mathf.Lerp(0.3f, DenAt.x, i / 8f) + Mathf.Sin(i * 0.9f) * 0.3f, 0.01f, -1.6f + i * 1.12f);
                k.Prism(s, 6, at, new Vector3(0.9f, 0.04f, 0.7f), Color.Lerp(Earth, Rock, (i % 3) * 0.25f), new Vector3(0, i * 37f, 0));
            }

            var random = new System.Random(9);
            for (int i = 0; i < 26; i++)
            {
                var at = new Vector3(-5.5f + 11f * (float)random.NextDouble(), 0, -2f + 10f * (float)random.NextDouble());
                if (Mathf.Abs(at.x - FireAt.x) < 2.2f && Mathf.Abs(at.z - 2.2f) < 2.4f) continue;
                if (at.z < 0.4f) continue; // so close to the camera a tuft is only dark spikes
                float h = 0.2f + 0.25f * (float)random.NextDouble();
                for (int b = 0; b < 3; b++)
                {
                    k.Cone(s, at + new Vector3((b - 1) * 0.08f, h * 0.5f, (b & 1) * 0.06f), new Vector3(0.08f, h, 0.08f), Color.Lerp(Grass, Palette.Hex(0x7A5E86), 0.4f), new Vector3((b - 1) * 14f, 0, (b - 1) * 18f));
                }
            }

            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-5f + 10f * (float)random.NextDouble(), 0.12f, -1f + 7f * (float)random.NextDouble());
                if (Mathf.Abs(at.x) < 2.6f && at.z < 5f) at.x += Mathf.Sign(at.x + 0.01f) * 2.6f;
                float size = 0.6f + (float)random.NextDouble() * 0.8f;
                k.Rock(s, i, at, new Vector3(0.9f, 0.55f, 0.8f) * size, Rock, new Vector3(0, i * 53f, 0));
                k.Shadow(s, new Vector3(at.x, 0.02f, at.z), 1.7f * size, 0.6f);
            }

            _fx.Motes(_root, new Vector3(0, 1.4f, 3f), new Vector3(9f, 2.4f, 7f), Palette.Hex(0xD8FF7A).WithAlpha(0.7f), 5f, 0.07f);
        }

        /// <summary>
        /// The den: Galio's face carved as a stepped gatehouse, his mouth the way
        /// down. A crown of three rows of bevelled blocks against the
        /// crag it is cut from; two brow lintels sloping inward over recessed eye
        /// slots with pale teal bars; a square nose; an upper jaw with a row of
        /// teeth. In the mouth, two stepped doorways one inside the other with
        /// treads rising to amber light, a six-sided lantern hanging from a ring
        /// at each corner and his gate sigil cut in both jambs. Stepped walls
        /// run down from his cheeks into the hillside.
        /// </summary>
        private void Den(Transform s)
        {
            var k = _kit;
            // Galio's stone, cooled a step so the face stands off the rose horizon behind it.
            var dusk = Palette.Hex(0x5A4A7C);
            var stone = Color.Lerp(Palette.GalioStone, dusk, 0.32f);
            var light = Color.Lerp(Palette.GalioStoneLight, dusk, 0.26f);
            var dark = Color.Lerp(Palette.GalioStoneDark, dusk, 0.2f);
            var deep = Palette.GalioStoneDeep;
            var shade = Palette.GalioShadow;
            var glow = Palette.GalioGlow;
            var teal = Palette.GalioSigil;
            var amberMetal = Palette.Hex(0xC98A34);
            var d = DenAt;

            // The crag the face is cut from: steep rock behind the crown, and boulders where the gatehouse meets the hill.
            var crag = Color.Lerp(Mountain, Palette.Hex(0x7A5690), 0.5f);
            Range(s, new Rect(d.x - 7.2f, 1.5f, 14.4f, 5.2f), 36, 13, d.z, 91, 420, 0.32f, 3.2f, new WorldTerrain.Paints
            {
                Rock = crag, Steep = Color.Lerp(crag, Mountain, 0.75f), Scree = Color.Lerp(crag, Rock, 0.4f), Snow = Palette.Hex(0xCFA6C8), SnowLine = 40f, ScreeLine = 1.4f,
            },
                new WorldTerrain.Summit(d.x - 2.3f, 3.4f, 8.4f, 3.3f), new WorldTerrain.Summit(d.x + 1.9f, 3.2f, 9f, 3.4f), new WorldTerrain.Summit(d.x + 3.9f, 3.8f, 6.2f, 3.2f),
                new WorldTerrain.Summit(d.x - 4.2f, 3.9f, 5.6f, 3.2f), new WorldTerrain.Summit(d.x - 0.2f, 4.2f, 7f, 3f));
            var random = new System.Random(3);
            float[] boulders = { -3.4f, 0.5f, 0.6f, 1.6f, 3.4f, 0.5f, 0.8f, 1.5f, -3.1f, 0.4f, 2.4f, 1.8f, 3.2f, 0.4f, 2.6f, 1.9f, -2.2f, 0.2f, -0.6f, 0.9f };
            for (int i = 0; i < boulders.Length; i += 4)
            {
                var tone = Color.Lerp(Rock, Palette.Hex(0x7A6E8A), (float)random.NextDouble() * 0.5f);
                k.Rock(s, i / 4, d + new Vector3(boulders[i], boulders[i + 1], boulders[i + 2]), new Vector3(1f, 0.8f, 0.9f) * boulders[i + 3], tone, new Vector3(0, (float)random.NextDouble() * 360f, 0));
            }

            // The head: a block of masonry under three rows of crown.
            k.Box(s, d + new Vector3(0, 2.78f, 0.9f), new Vector3(3.32f, 1.56f, 1.8f), stone);
            float[] rowY = { 3.68f, 3.91f, 4.1f };
            float[] rowH = { 0.24f, 0.22f, 0.18f };
            float[] rowW = { 2.86f, 1.34f, 0.64f };
            int[] rowBlocks = { 4, 2, 1 };
            float[] rowDepth = { 1.5f, 1.2f, 0.9f };
            for (int r = 0; r < 3; r++)
            {
                float w = rowW[r] / rowBlocks[r];
                for (int b = 0; b < rowBlocks[r]; b++)
                {
                    float x = -rowW[r] * 0.5f + w * (b + 0.5f);
                    var tone = (r + b) % 2 == 0 ? light : Color.Lerp(stone, light, 0.45f);
                    k.Solid(s, GalioShapes.Block, d + new Vector3(x, rowY[r], 0.1f * r + rowDepth[r] * 0.5f), new Vector3(w - 0.02f, rowH[r], rowDepth[r]), tone);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                // Brow lintels sloping down toward the middle, over the eye slots.
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 0.83f, 3.25f, -0.14f), new Vector3(1.56f, 0.44f, 0.62f), light, new Vector3(-6f, 0, 11f * side));
                k.Box(s, d + new Vector3(side * 0.64f, 2.86f, -0.02f), new Vector3(0.76f, 0.27f, 0.1f), deep);
                Lit(HallLight.Eyes, k.Box(s, d + new Vector3(side * 0.64f, 2.86f, -0.08f), new Vector3(0.52f, 0.1f, 0.04f), teal, default, 0.45f));
                var eye = _kit.LiveShine(_root, MeshFactory.Quad, d + new Vector3(side * 0.64f, 2.86f, -0.16f), new Vector3(1.15f, 0.42f, 1f), teal.WithAlpha(0.42f));
                Lit(HallLight.Eyes, _motion.Pulse(eye.GetComponent<Renderer>(), EyeTeal, 0.3f, 0.8f, side));

                // Cheeks, the corner stones of the forehead, and the stepped walls running down into the hill.
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 1.2f, 2.42f, -0.1f), new Vector3(0.86f, 0.42f, 0.36f), stone);
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 1.5f, 3.3f, -0.03f), new Vector3(0.36f, 0.48f, 0.2f), Color.Lerp(stone, light, 0.4f));
                StepWall(s, d + new Vector3(side * 1.92f, 0, 0.95f), new Vector3(0.52f, 3.0f, 1.8f), stone, light);
                StepWall(s, d + new Vector3(side * 2.4f, 0, 1.05f), new Vector3(0.44f, 2.3f, 1.6f), Color.Lerp(stone, dark, 0.35f), stone);
                StepWall(s, d + new Vector3(side * 2.82f, 0, 1.15f), new Vector3(0.4f, 1.55f, 1.4f), dark, Color.Lerp(stone, dark, 0.3f));

                // The jambs either side of the mouth, each with his gate sigil: two posts and a lintel of teal.
                k.Box(s, d + new Vector3(side * 1.38f, 0.95f, 0.5f), new Vector3(0.56f, 1.9f, 1.4f), stone);
                k.Solid(s, GalioShapes.Block, d + new Vector3(side * 1.38f, 0.12f, -0.2f), new Vector3(0.68f, 0.24f, 0.36f), light);
                k.Box(s, d + new Vector3(side * 1.08f, 0.95f, 0.5f), new Vector3(0.05f, 1.9f, 1.4f), shade);
                Course(s, d + new Vector3(side * 1.38f, 0.66f, -0.205f), 0.56f);
                Course(s, d + new Vector3(side * 1.38f, 1.55f, -0.205f), 0.56f);
                var sigil = d + new Vector3(side * 1.38f, 1.12f, -0.22f);
                k.Box(s, sigil, new Vector3(0.34f, 0.42f, 0.04f), deep);
                Lit(HallLight.Sigils, k.Box(s, sigil + new Vector3(-0.085f, -0.035f, -0.025f), new Vector3(0.05f, 0.25f, 0.03f), teal, default, 0.35f));
                Lit(HallLight.Sigils, k.Box(s, sigil + new Vector3(0.085f, -0.035f, -0.025f), new Vector3(0.05f, 0.25f, 0.03f), teal, default, 0.35f));
                Lit(HallLight.Sigils, k.Box(s, sigil + new Vector3(0, 0.115f, -0.025f), new Vector3(0.24f, 0.05f, 0.03f), teal, default, 0.35f));
                Lit(HallLight.Sigils, k.Halo(s, sigil + new Vector3(0, 0, -0.06f), 0.75f, teal.WithAlpha(0.22f)));

                // A lantern on a ring under each corner of the upper jaw; its light stays on the jamb beside it.
                var hang = d + new Vector3(side * 0.8f, 1.86f, -0.3f);
                var lantern = side < 0 ? HallLight.LanternLeft : HallLight.LanternRight;
                k.Solid(s, MeshFactory.Torus, hang, new Vector3(0.15f, 0.15f, 0.15f), Palette.GalioIron, new Vector3(90f, 0, 0));
                k.Box(s, hang + new Vector3(0, -0.11f, 0), new Vector3(0.03f, 0.12f, 0.03f), Palette.GalioIron);
                Lit(lantern, k.Solid(s, GalioShapes.Cuff, hang + new Vector3(0, -0.19f, 0), new Vector3(0.24f, 0.07f, 0.24f), amberMetal, default, 0.15f));
                Lit(lantern, k.Solid(s, GalioShapes.Lantern, hang + new Vector3(0, -0.43f, 0), new Vector3(0.34f, 0.46f, 0.34f), Palette.Hex(0xFFB23E), new Vector3(0, 30f, 0), 0.75f));
                Lit(lantern, k.Solid(s, GalioShapes.Cuff, hang + new Vector3(0, -0.67f, 0), new Vector3(0.14f, 0.06f, 0.14f), amberMetal, default, 0.15f));
                Lit(lantern, k.Halo(s, d + new Vector3(side * 0.94f, 1.4f, 0.45f), 1.3f, Palette.Hex(0xFF9A3C).WithAlpha(0.3f)));
                // Lamplight on the jamb and the jaw beside it.
                Lit(lantern, k.Shine(s, MeshFactory.Quad, d + new Vector3(side * 1.3f, 1.42f, -0.24f), new Vector3(0.9f, 1.5f, 1f), Palette.Hex(0xFF8A3C).WithAlpha(0.2f)));
                var flicker = _kit.LiveShine(_root, MeshFactory.Quad, hang + new Vector3(0, -0.43f, -0.2f), new Vector3(0.9f, 1.0f, 1f), Palette.Hex(0xFFA23C).WithAlpha(0.34f));
                Lit(lantern, _motion.Pulse(flicker.GetComponent<Renderer>(), Palette.Hex(0xFFA23C).WithAlpha(0.34f), 0.25f, 3.1f, side * 2f));
            }

            // Courses across the forehead and the stepped crown: he is laid like the den's own walls.
            Course(s, d + new Vector3(0, 3.555f, -0.005f), 3.3f);
            Course(s, d + new Vector3(-1.15f, 2.65f, -0.005f), 0.9f);
            Course(s, d + new Vector3(1.15f, 2.65f, -0.005f), 0.9f);

            // Nose, upper jaw and teeth.
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 2.86f, -0.1f), new Vector3(0.36f, 0.34f, 0.36f), stone);
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 2.5f, -0.22f), new Vector3(0.6f, 0.5f, 0.52f), light);
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 2.08f, -0.16f), new Vector3(3.5f, 0.36f, 0.8f), Color.Lerp(stone, light, 0.3f));
            Course(s, d + new Vector3(0, 1.9f, -0.565f), 3.3f);
            for (int i = -2; i <= 2; i++)
            {
                Lit(HallLight.Mouth, k.Solid(s, GalioShapes.Finial, d + new Vector3(i * 0.4f, 1.7f, -0.42f), new Vector3(0.36f, 0.46f, 0.3f), Palette.Hex(0xF0CDB8), new Vector3(180f, 45f, 0), 0.22f));
            }

            // The mouth: a dark ceiling and back, then two stepped doorways, one inside the other.
            k.Box(s, d + new Vector3(0, 1.95f, 1.0f), new Vector3(2.2f, 0.14f, 1.6f), shade);
            k.Box(s, d + new Vector3(0, 0.95f, 1.75f), new Vector3(2.2f, 1.9f, 0.1f), Palette.Night);
            SteppedDoor(s, d + new Vector3(0, 0, 0.65f), 1.1f, 1.9f, new[] { 0.74f, 0.54f, 0.34f }, new[] { 0.95f, 1.2f, 1.42f }, 0.2f, Color.Lerp(stone, light, 0.25f), 0f);
            SteppedDoor(s, d + new Vector3(0, 0, 1.08f), 1.1f, 1.9f, new[] { 0.52f, 0.38f, 0.24f }, new[] { 0.72f, 0.92f, 1.1f }, 0.16f, dark, 0.45f);
            Lit(HallLight.Mouth, k.Box(s, d + new Vector3(0, 0.6f, 1.4f), new Vector3(1.2f, 1.2f, 0.05f), Palette.Hex(0xD9702A), default, 0.7f));
            Lit(HallLight.Mouth, k.Shine(s, MeshFactory.Quad, d + new Vector3(0, 0.55f, 1.36f), new Vector3(1.0f, 1.1f, 1f), Palette.Hex(0xFFA04A).WithAlpha(0.45f)));

            // Treads rising through both doorways.
            k.Solid(s, GalioShapes.Block, d + new Vector3(0, 0.05f, -0.42f), new Vector3(2.05f, 0.1f, 0.48f), light);
            k.Box(s, d + new Vector3(0, 0.1f, 0.25f), new Vector3(1.46f, 0.2f, 0.5f), stone);
            k.Box(s, d + new Vector3(0, 0.15f, 0.86f), new Vector3(1.02f, 0.3f, 0.42f), Color.Lerp(stone, light, 0.4f));
            k.Box(s, d + new Vector3(0, 0.2f, 1.25f), new Vector3(0.98f, 0.4f, 0.32f), stone);

            // Lichen on the crown and the walls.
            Lichen(s, d + new Vector3(-0.75f, 3.81f, 0.25f), 0.9f);
            Lichen(s, d + new Vector3(0.3f, 4.02f, 0.45f), 0.55f);
            Lichen(s, d + new Vector3(-1.95f, 3.05f, 0.25f), 0.6f);
            Lichen(s, d + new Vector3(2.4f, 2.35f, 0.4f), 0.55f);

            // Light from the way down, and a breath of mist on the threshold.
            Lit(HallLight.Mouth, k.Halo(s, d + new Vector3(0, 0.9f, 1.2f), 2.8f, Palette.Hex(0xFF9A3C).WithAlpha(0.34f)));
            Lit(HallLight.Mouth, k.Shine(s, MeshFactory.Quad, d + new Vector3(0, 0.05f, -1.5f), new Vector3(3.0f, 4.0f, 1f), Palette.Hex(0xFF8A3C).WithAlpha(0.3f), new Vector3(90f, 0, 0)));
            // He sits on the hill, and the hill knows it.
            for (int side = -1; side <= 1; side += 2) k.Shadow(s, d + new Vector3(side * 2.1f, 0.03f, 0.05f), 3.0f, 0.55f);
            var mist = _kit.LiveHaze(_root, MeshFactory.Quad, d + new Vector3(0, 0.45f, -0.7f), new Vector3(3.2f, 1.0f, 1f), glow.WithAlpha(0.16f));
            _motion.Breathe(mist, 0.08f, 0.7f, 0f);
            var lamp = k.Lamp(_root, d + new Vector3(0, 1.0f, -0.2f), glow, 4.5f, 1.4f);
            Lit(HallLight.Mouth, _motion.Flicker(lamp, 0.06f, 21f));
        }

        /// <summary>
        /// The gate key on an iron hook in the wall right of his face, bow up,
        /// with a little light of its own: big enough to be seen from the menu.
        /// </summary>
        private Transform HangKey()
        {
            var root = _kit.Pivot(_root, "GateKey", DenAt + KeyHook);
            _kit.Instance(root, GateKey.Mesh(_kit), new Vector3(0, -GateKey.Bow * KeyScale, -0.08f), new Vector3(0, 0, 2f), Vector3.one * KeyScale);
            var glow = _kit.LiveShine(root, MeshFactory.Quad, new Vector3(0, -0.95f, -0.2f), new Vector3(1.5f, 2.9f, 1f), GoldEyes.WithAlpha(0.2f));
            _motion.Pulse(glow.GetComponent<Renderer>(), GoldEyes.WithAlpha(0.2f), 0.2f, 0.7f, 1.4f);
            return root;
        }

        /// <summary>Where the hook is, from the foot of the mouth.</summary>
        private static readonly Vector3 KeyHook = new Vector3(1.94f, 2.86f, 0.0f);
        private const float KeyScale = 0.84f;

        /// <summary>One step of the walls beside his face: a block of masonry with a dressed cap and a course line.</summary>
        private void StepWall(Transform s, Vector3 foot, Vector3 size, Color body, Color cap)
        {
            _kit.Box(s, foot + Vector3.up * size.y * 0.5f, size, body);
            _kit.Solid(s, GalioShapes.Block, foot + new Vector3(0, size.y + 0.06f, -size.z * 0.5f + 0.25f), new Vector3(size.x + 0.06f, 0.14f, 0.5f), cap);
            Course(s, foot + new Vector3(0, size.y * 0.5f, -size.z * 0.5f - 0.005f), size.x);
        }

        /// <summary>A mortar line across a face looking at the camera.</summary>
        private void Course(Transform s, Vector3 at, float width)
        {
            _kit.Box(s, at, new Vector3(width, 0.035f, 0.02f), Palette.GalioStoneDeep);
        }

        /// <summary>
        /// A wall across the mouth at <paramref name="at"/> (its front face) with a stepped opening: the opening
        /// is <paramref name="half"/>[i] wide each side of the middle up to <paramref name="tops"/>[i]. With
        /// <paramref name="reveal"/> above zero, the opening's edges are lined with amber light.
        /// </summary>
        private void SteppedDoor(Transform s, Vector3 at, float outer, float height, float[] half, float[] tops, float depth, Color color, float reveal)
        {
            var k = _kit;
            float z = depth * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(s, at + new Vector3(side * (half[0] + outer) * 0.5f, height * 0.5f, z), new Vector3(outer - half[0], height, depth), color);
                for (int i = 1; i < half.Length; i++)
                {
                    float x = (half[i] + half[i - 1]) * 0.5f;
                    float h = height - tops[i - 1];
                    k.Box(s, at + new Vector3(side * x, tops[i - 1] + h * 0.5f, z), new Vector3(half[i - 1] - half[i], h, depth), color);
                }
            }

            float top = tops[tops.Length - 1];
            float last = half[half.Length - 1];
            k.Box(s, at + new Vector3(0, top + (height - top) * 0.5f, z), new Vector3(last * 2f, height - top, depth), color);
            if (reveal <= 0f) return;

            var amber = Palette.GalioGlowDeep;
            const float t = 0.035f;
            for (int side = -1; side <= 1; side += 2)
            {
                float bottom = 0f;
                for (int i = 0; i < half.Length; i++)
                {
                    Lit(HallLight.Mouth, k.Box(s, at + new Vector3(side * (half[i] - t * 0.5f), (bottom + tops[i]) * 0.5f, z), new Vector3(t, tops[i] - bottom, depth + 0.01f), amber, default, reveal));
                    if (i + 1 < half.Length) Lit(HallLight.Mouth, k.Box(s, at + new Vector3(side * (half[i] + half[i + 1]) * 0.5f, tops[i] - t * 0.5f, z), new Vector3(half[i] - half[i + 1], t, depth + 0.01f), amber, default, reveal));
                    bottom = tops[i];
                }
            }

            Lit(HallLight.Mouth, k.Box(s, at + new Vector3(0, top - t * 0.5f, z), new Vector3(last * 2f, t, depth + 0.01f), amber, default, reveal));
        }

        /// <summary>A flattened pad of taupe lichen on a ledge.</summary>
        private void Lichen(Transform s, Vector3 at, float size)
        {
            _kit.Solid(s, GalioShapes.Lump, at, new Vector3(size, size * 0.18f, size * 0.7f), Palette.GalioMossDark);
            _kit.Solid(s, GalioShapes.Lump, at + new Vector3(size * 0.08f, size * 0.05f, -size * 0.05f), new Vector3(size * 0.7f, size * 0.15f, size * 0.5f), Palette.GalioMoss);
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
                Lit(HallLight.Camp, k.Ball(s, f + new Vector3(Mathf.Cos(i * 1.3f) * 0.22f, 0.05f, Mathf.Sin(i * 1.3f) * 0.22f), Vector3.one * 0.13f, Palette.Flame, default, 2f));
            }

            // A spit across the fire on two forked sticks.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Can(s, f + new Vector3(side * 0.7f, 0.45f, 0), new Vector3(0.05f, 0.45f, 0.05f), Palette.Wood, new Vector3(0, 0, side * -6f));
            }

            k.Can(s, f + new Vector3(0, 0.86f, 0), new Vector3(0.04f, 0.78f, 0.04f), Palette.Wood, new Vector3(0, 0, 90f));
            k.Ball(s, f + new Vector3(0.05f, 0.82f, 0), new Vector3(0.3f, 0.2f, 0.22f), Palette.Hex(0x8A4A2A));

            var light = k.Lamp(_root, f + new Vector3(0.2f, 1.3f, -0.6f), Palette.Flame, 9f, 1.8f);
            Flame(f + new Vector3(0, 0.08f, 0), 1.0f, light);
            Flame(f + new Vector3(0.16f, 0.06f, 0.1f), 0.7f, null);
            Flame(f + new Vector3(-0.15f, 0.06f, -0.06f), 0.75f, null);
            Lit(HallLight.Camp, _fx.Fire(_root, f + new Vector3(0, 0.15f, 0), Palette.Flame, Palette.Ember, 0.4f, 14f));
            Lit(HallLight.Camp, _fx.Sparks(_root, f + new Vector3(0, 0.4f, 0), Palette.Ember, 7f, 0.35f));
            Lit(HallLight.Camp, _fx.Smoke(_root, f + new Vector3(0, 1.1f, 0), new Color(0.55f, 0.5f, 0.6f, 0.14f), 0.25f, 2.5f, 0.8f));
            // It ends where the ground begins: a halo that stands in the floor draws a hard line across it.
            Lit(HallLight.Camp, k.Halo(s, f + new Vector3(0, 1.05f, -0.3f), 2.1f, Palette.Flame.WithAlpha(0.36f)));
            Lit(HallLight.Camp, k.Pool(s, f + new Vector3(0, 0.02f, 0), 5.2f, Palette.Torch.WithAlpha(0.28f)));

            k.Shadow(s, f + new Vector3(-1.45f, 0.03f, 0.35f), 1.7f, 0.6f);
            k.Shadow(s, f + new Vector3(-1.2f, 0.035f, -0.32f), 0.95f, 0.6f);
            // A log to sit on and a pack left against it.
            k.Can(s, f + new Vector3(-1.45f, 0.2f, 0.4f), new Vector3(0.38f, 0.65f, 0.38f), Palette.Wood, new Vector3(0, 30f, 90f));
            k.Box(s, f + new Vector3(-1.2f, 0.25f, -0.3f), new Vector3(0.42f, 0.5f, 0.3f), Palette.Leather, new Vector3(0, 20f, 0));
            k.Box(s, f + new Vector3(-1.2f, 0.53f, -0.3f), new Vector3(0.44f, 0.08f, 0.32f), Palette.Hex(0x7A5236), new Vector3(0, 20f, 0));
        }

        private void Tent(Transform s)
        {
            var k = _kit;
            // Beside the fire on the left, its long side turned to the camera.
            var root = k.Pivot(s, "Tent", TentAt, new Vector3(0, 58f, 0));
            const float ridge = 1.7f;
            const float half = 1.05f;
            float slope = Mathf.Sqrt(ridge * ridge + half * half);
            float tilt = Mathf.Atan2(half, ridge) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(root, new Vector3(side * half * 0.5f, ridge * 0.5f, 0), new Vector3(0.05f, slope, 2.2f), Color.Lerp(Canvas, Palette.Hex(0x8A7A5A), side > 0 ? 0.35f : 0f), new Vector3(0, 0, side * tilt));
                k.Can(root, new Vector3(0, ridge * 0.5f, side * 1.1f), new Vector3(0.06f, ridge * 0.5f + 0.1f, 0.06f), Palette.Wood);
            }

            // The family's woven diamond on the side turned to the camera.
            var weave = k.Pivot(root, "Weave", new Vector3(half * 0.5f, ridge * 0.56f, 0.15f), new Vector3(0, 0, tilt));
            var thread = Palette.Hex(0x8A2A4C);
            for (int row = -3; row <= 3; row++)
            {
                int reach = 3 - Mathf.Abs(row);
                const float cell = 0.11f;
                float y = row * cell;
                if (reach <= 1) k.Box(weave, new Vector3(0.033f, y, 0), new Vector3(0.02f, cell, cell * (reach * 2 + 1)), thread);
                else
                {
                    k.Box(weave, new Vector3(0.033f, y, (reach - 0.25f) * cell), new Vector3(0.02f, cell, cell * 1.5f), thread);
                    k.Box(weave, new Vector3(0.033f, y, -(reach - 0.25f) * cell), new Vector3(0.02f, cell, cell * 1.5f), thread);
                }
            }

            // Both ends closed in the tent's own shape: the near one glows from the lamp inside, the far one is shade.
            k.Solid(root, WorldMeshes.Wedge, new Vector3(0, 0.02f, 1.02f), new Vector3(half * 1.86f, ridge * 0.95f, 0.05f), Palette.Hex(0x7A4A48));
            Lit(HallLight.Camp, k.Solid(root, WorldMeshes.Wedge, new Vector3(0, 0.02f, -0.7f), new Vector3(half * 1.8f, ridge * 0.92f, 0.05f), Palette.Hex(0xE8903C), default, 0.5f));
            for (int i = -1; i <= 1; i++) k.Shadow(root, new Vector3(0, 0.03f, i * 0.75f), 3.0f, 0.5f);
            Lit(HallLight.Camp, k.Halo(root, new Vector3(0, 0.6f, -1.0f), 1.6f, Palette.Torch.WithAlpha(0.4f)));
            Lit(HallLight.Camp, k.Pool(root, new Vector3(0, 0.02f, -1.3f), 1.8f, Palette.Torch.WithAlpha(0.2f)));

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
            Lit(HallLight.Camp, _motion.Flicker(lamp, 0.15f, 4f));

            // The family's diamond, stitched on the slope that faces the fire.
            var slope2 = _kit.Pivot(live, "Diamond", new Vector3(half * 0.5f + 0.04f, ridge * 0.46f, 0.1f), new Vector3(0, 0, tilt));
            var diamond = _kit.LiveSolid(slope2, MeshFactory.Primitive(PrimitiveType.Cube), Vector3.zero, new Vector3(0.03f, 0.4f, 0.4f), _crest, new Vector3(45f, 0, 0));
            _kit.LiveSolid(slope2, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0.006f, 0, 0), new Vector3(0.03f, 0.16f, 0.16f), Canvas, new Vector3(45f, 0, 0));
            AddCrest(stripe, null, flag);
            _nearStripe = stripe2.GetComponent<Renderer>();
            AddCrest(diamond, null, null);
        }

        private void Banner(Transform s)
        {
            var k = _kit;
            var at = new Vector3(2.4f, 0, 4.3f);
            k.Can(s, at + Vector3.up * 1.7f, new Vector3(0.09f, 1.7f, 0.09f), Palette.Wood);
            k.Box(s, at + new Vector3(0, 3.2f, -0.05f), new Vector3(1.2f, 0.07f, 0.07f), Palette.Wood);
            k.Ball(s, at + Vector3.up * 3.48f, Vector3.one * 0.18f, Palette.Gold, default, 0.4f);
            k.Rock(s, 2, at + new Vector3(0.1f, 0.1f, 0.05f), new Vector3(0.6f, 0.35f, 0.55f), Rock);
            k.Shadow(s, at + new Vector3(0.1f, 0.02f, 0), 1.5f, 0.6f);

            var hang = _kit.Pivot(_root, "Banner", at + new Vector3(0, 3.16f, -0.1f));
            if (_folds == null) _folds = Folds();
            var cloth = _kit.LiveSolid(hang, _folds, Vector3.zero, new Vector3(1.05f, 1.35f, 1f), _crest);
            // The family mark, a ring crossed by a bar, over a band of diamonds.
            _kit.LiveSolid(hang, MeshFactory.Torus, new Vector3(0, -0.62f, -0.03f), new Vector3(0.42f, 0.42f, 0.42f), Palette.Gold, new Vector3(90f, 0, 0), 0.3f);
            _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -0.62f, -0.03f), new Vector3(0.08f, 0.34f, 0.02f), Palette.Gold, default, 0.3f);
            _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -1.2f, -0.03f), new Vector3(0.84f, 0.035f, 0.02f), Palette.Gold, default, 0.3f);
            _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -1.2f, -0.035f), new Vector3(0.17f, 0.17f, 0.02f), Palette.Gold, new Vector3(0, 0, 45f), 0.3f);
            _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -1.2f, -0.04f), new Vector3(0.07f, 0.07f, 0.02f), Palette.Hex(0x3A2230), new Vector3(0, 0, 45f));
            for (int side = -1; side <= 1; side += 2)
            {
                _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(side * 0.27f, -1.2f, -0.035f), new Vector3(0.1f, 0.1f, 0.02f), Palette.Gold, new Vector3(0, 0, 45f), 0.3f);
            }
            _motion.Sway(hang, Vector3.right, 7f, 0.8f, 0.6f);
            _motion.Sway(hang, Vector3.up, 6f, 0.55f, 2.1f);
            AddCrest(cloth, null, null);
        }

        /// <summary>
        /// Hanging cloth with a swallowtail, one wide and 1.6 long like the pennant: folds painted light on the crest and
        /// dark in the hollow over white, so the house colour tints it.
        /// </summary>
        private static Mesh Folds()
        {
            var b = new WorldMeshBuilder();
            const int across = 14, down = 4;
            float Foot(float x) => -1.6f + 0.35f * (1f - Mathf.Abs(x) * 2f);
            float Fold(float x) => Mathf.Cos(x * Mathf.PI * 5f);
            Vector3 P(float x, float t) => new Vector3(x, Foot(x) * t, -0.012f * Fold(x) * Mathf.Clamp01(t * 2f));
            Color Tone(float x, float t)
            {
                float v = Mathf.Lerp(0.62f, 1f, 0.5f + 0.5f * Fold(x));
                v *= Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(t * 6f));
                return new Color(v, v * 0.96f, v, 1f);
            }

            for (int i = 0; i < across; i++)
            {
                float x0 = i / (float)across - 0.5f, x1 = (i + 1) / (float)across - 0.5f;
                for (int r = 0; r < down; r++)
                {
                    float t0 = r / (float)down, t1 = (r + 1) / (float)down;
                    b.Quad(P(x0, t1), P(x0, t0), P(x1, t0), P(x1, t1), Tone(x0, t1), Tone(x0, t0), Tone(x1, t0), Tone(x1, t1));
                    b.Quad(P(x0, t0), P(x0, t1), P(x1, t1), P(x1, t0), Tone(x0, t0) * 0.7f, Tone(x0, t1) * 0.7f, Tone(x1, t1) * 0.7f, Tone(x1, t0) * 0.7f);
                }
            }

            return b.ToMesh("Hall Banner");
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

        // ---------- The wardrobe's ornaments ----------

        /// <summary>Shows one of the wardrobe's Hall ornaments (0: none, 1 lanterns, 2 trophies, 3 standards, 4 brazier). Built on first use.</summary>
        public void SetDecor(int decor)
        {
            if (!_built || decor == _decorShown) return;
            _decorShown = decor;
            if (_decor == null)
            {
                _decor = new Transform[5];
                _decor[1] = Lanterns();
                _decor[2] = Trophies();
                _decor[3] = Standards();
                _decor[4] = Brazier();
                SetCrestColor(_crest);
            }

            for (int i = 1; i < _decor.Length; i++) _decor[i].gameObject.SetActive(i == decor);
        }

        /// <summary>The ornament on show, or -1 before the Hall is built.</summary>
        public int DecorShown => _decorShown;

        private Transform Lanterns()
        {
            var root = _kit.Pivot(_root, "Lanterns", Vector3.zero);
            var spots = new[] { new Vector3(1.55f, 0, 5.4f), new Vector3(3.6f, 0, 3.1f), new Vector3(-4.3f, 0, 2.7f), new Vector3(-0.2f, 0, 6.4f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var at = spots[i];
                _kit.Can(root, at + Vector3.up * 0.6f, new Vector3(0.05f, 0.6f, 0.05f), Palette.Wood);
                _kit.Box(root, at + new Vector3(0.16f, 1.18f, 0), new Vector3(0.36f, 0.04f, 0.04f), Palette.Wood);
                var hang = _kit.Pivot(root, "Lantern", at + new Vector3(0.3f, 1.1f, 0));
                _kit.Box(hang, new Vector3(0, -0.14f, 0), new Vector3(0.16f, 0.2f, 0.16f), Palette.Hex(0xFFC46A), default, 2.2f);
                _kit.Box(hang, new Vector3(0, -0.02f, 0), new Vector3(0.2f, 0.04f, 0.2f), Palette.Hex(0x3A2A22));
                _kit.Halo(hang, new Vector3(0, -0.14f, -0.1f), 0.9f, Palette.Torch.WithAlpha(0.4f));
                _motion.Sway(hang, Vector3.right, 5f, 0.7f, i * 0.9f);
            }

            return root;
        }

        private Transform Trophies()
        {
            var root = _kit.Pivot(_root, "Trophies", new Vector3(-1.75f, 0, 5.1f), new Vector3(0, 20f, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                _kit.Can(root, new Vector3(side * 0.55f, 0.6f, 0), new Vector3(0.05f, 0.6f, 0.05f), Palette.Wood, new Vector3(0, 0, side * -8f));
            }

            _kit.Box(root, new Vector3(0, 1.15f, 0), new Vector3(1.3f, 0.06f, 0.06f), Palette.Wood);
            _kit.Box(root, new Vector3(0, 0.7f, -0.04f), new Vector3(0.44f, 0.52f, 0.05f), Palette.Gold, default, 0.35f);
            _kit.Box(root, new Vector3(0, 0.7f, -0.07f), new Vector3(0.18f, 0.18f, 0.03f), Palette.Hex(0x3A2230), new Vector3(0, 0, 45f));
            for (int side = -1; side <= 1; side += 2)
            {
                _kit.Box(root, new Vector3(side * 0.36f, 0.82f, -0.02f), new Vector3(0.05f, 0.9f, 0.02f), Palette.Hex(0xC9CED8), new Vector3(0, 0, side * 32f), 0.2f);
            }

            _kit.Ball(root, new Vector3(0.62f, 1.28f, 0), new Vector3(0.22f, 0.2f, 0.2f), Palette.Hex(0xE8D9C6));
            _kit.Halo(root, new Vector3(0, 0.8f, -0.3f), 1.4f, Palette.Gold.WithAlpha(0.18f));
            return root;
        }

        private Transform Standards()
        {
            var root = _kit.Pivot(_root, "Standards", Vector3.zero);
            var spots = new[] { new Vector3(1.4f, 0, 5.9f), new Vector3(3.5f, 0, 5.5f) };
            foreach (var at in spots)
            {
                _kit.Can(root, at + Vector3.up * 1.5f, new Vector3(0.06f, 1.5f, 0.06f), Palette.Wood);
                _kit.Ball(root, at + Vector3.up * 3.05f, Vector3.one * 0.12f, Palette.Gold, default, 0.4f);
                var hang = _kit.Pivot(root, "Standard", at + new Vector3(0, 2.85f, -0.05f));
                var cloth = _kit.LiveSolid(hang, WorldMeshes.Pennant, Vector3.zero, new Vector3(0.6f, 0.95f, 1f), _crest);
                _kit.LiveSolid(hang, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, -0.45f, -0.03f), new Vector3(0.14f, 0.14f, 0.02f), Palette.Gold, new Vector3(0, 0, 45f), 0.3f);
                _motion.Sway(hang, Vector3.right, 6f, 0.75f, at.x);
                AddCrest(cloth, null, null);
            }

            return root;
        }

        private Transform Brazier()
        {
            var at = new Vector3(3.3f, 0, 2.2f);
            var root = _kit.Pivot(_root, "Brazier", at);
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f;
                _kit.Can(root, new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.18f, 0.45f, Mathf.Cos(yaw * Mathf.Deg2Rad) * 0.18f), new Vector3(0.04f, 0.48f, 0.04f), Palette.Hex(0x3A3346), new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad) * 12f, 0, -Mathf.Sin(yaw * Mathf.Deg2Rad) * 12f));
            }

            _kit.Can(root, new Vector3(0, 0.98f, 0), new Vector3(0.62f, 0.1f, 0.62f), Palette.Hex(0x4A4256));
            _kit.Ring(root, new Vector3(0, 1.06f, 0), new Vector3(0.62f, 0.62f, 0.62f), Palette.Gold, new Vector3(90f, 0, 0), 0.3f);
            var light = _kit.Lamp(root, new Vector3(0, 1.6f, -0.3f), Palette.Flame, 5f, 1.4f);
            var flame = _kit.Pivot(root, "Flame", new Vector3(0, 1.08f, 0));
            _kit.Flame(flame, Vector3.zero, new Vector3(0.34f, 0.7f, 0.34f), Palette.Flame);
            _kit.Flame(flame, new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.42f, 0.18f), Palette.Ember);
            _motion.Fire(flame, light, 0.32f, 3.7f);
            _fx.Fire(root, new Vector3(0, 1.12f, 0), Palette.Flame, Palette.Ember, 0.28f, 10f);
            _kit.Halo(root, new Vector3(0, 1.2f, -0.2f), 1.8f, Palette.Flame.WithAlpha(0.3f));
            return root;
        }

        private void Flame(Vector3 at, float size, Light light)
        {
            var pivot = _kit.Pivot(_root, "Flame", at);
            _kit.Flame(pivot, Vector3.zero, new Vector3(0.45f, 1f, 0.45f) * size, Palette.Flame);
            // The hot core stands a little towards the camera, or the outer flame would hide it.
            _kit.Flame(pivot, new Vector3(0, 0.02f * size, -0.2f * size), new Vector3(0.28f, 0.62f, 0.2f) * size, Palette.Ember);
            _kit.Flame(pivot, new Vector3(0, 0.03f * size, -0.31f * size), new Vector3(0.15f, 0.34f, 0.12f) * size, Palette.Hex(0xFFF3CC));
            Lit(HallLight.Camp, _motion.Fire(pivot, light, 0.32f, at.x * 2.3f + at.z * 1.1f));
        }
    }
}
