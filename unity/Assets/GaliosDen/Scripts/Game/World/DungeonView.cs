using System.Collections.Generic;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The look of one floor as the flow knows it: the biome's name for the HUD
    /// and its main colours. Built from <see cref="BiomeThemes"/>, so the floor
    /// label reads "The Crypt", "The Hex Library" and so on by itself.
    /// </summary>
    public readonly struct FloorTheme
    {
        public FloorTheme(BiomeTheme biome)
        {
            Biome = biome.Id;
            Floor = biome.Floor;
            Name = biome.Name;
            Subtitle = biome.Subtitle;
            Stone = biome.Stone;
            StoneLight = biome.StoneLight;
            StoneDark = biome.StoneDark;
            Banner = biome.Cloth;
            Fog = biome.Fog;
            Torch = biome.Fire;
            AmbientTop = biome.AmbientTop;
            AmbientBottom = biome.AmbientBottom;
            UiTint = biome.UiTint;
        }

        public BiomeId Biome { get; }
        public int Floor { get; }
        public string Name { get; }
        public string Subtitle { get; }
        public Color Stone { get; }
        public Color StoneLight { get; }
        public Color StoneDark { get; }
        public Color Banner { get; }
        public Color Fog { get; }
        public Color Torch { get; }
        public Color AmbientTop { get; }
        public Color AmbientBottom { get; }
        public Color UiTint { get; }

        /// <summary>The theme of a floor under the local biome rule (see <see cref="BiomeThemes.BiomeForFloor"/>).</summary>
        public static FloorTheme For(int floor) => new FloorTheme(BiomeThemes.ForFloor(floor));
    }

    /// <summary>
    /// An endless corridor built from 4-unit segments ahead of the hero and
    /// recycled behind, furnished by the current biome's dresser. Segment
    /// content is seeded by a variant of its index (twelve per biome), and
    /// each variant's stone is baked once and cached, so walking on costs a
    /// few live parts per segment rather than a rebuild. The far end is a
    /// vista (a carved gate, a dark doorway) that rides a fixed distance
    /// ahead of the camera and closes the view, so segments past it are
    /// never built. A biome change pulls the fog in, swaps the geometry
    /// while nothing is visible, and lets the new place emerge.
    /// </summary>
    public sealed class DungeonView : MonoBehaviour
    {
        public const float SegmentLength = 4f;
        public const float HalfWidth = 3f;
        public const int Variants = 12;

        /// <summary>Half the width of the fight lane down the middle: no prop stands in it.</summary>
        public const float LaneHalfWidth = 1.3f;

        /// <summary>
        /// The lowest anything may hang over the lane: above the tallest boss's
        /// crown (the First Keeper's halo, about 5.6) as the wide boss camera sees it.
        /// </summary>
        public const float HeadRoom = 5.8f;

        /// <summary>How far past the hero the vista stands (the fight camera sits 4.9 behind the hero).</summary>
        public const float VistaAhead = 27f;

        private const float CameraBehindHero = 4.9f;
        private const int Behind = 2;
        private const int Ahead = 7;
        private const float CloseSeconds = 0.45f;
        private const float HoldSeconds = 0.12f;
        private const float OpenSeconds = 0.85f;
        private const float AmbienceDepth = 26f;

        private readonly Dictionary<int, GameObject> _segments = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, WorldBaker.Baked> _cache = new Dictionary<int, WorldBaker.Baked>();
        private readonly List<int> _stale = new List<int>();
        private ModelKit _modelKit;
        private WorldKit _kit;
        private WorldFx _worldFx;
        private FxFactory _fx;
        private BiomeDresser[] _dressers;
        private BiomeDresser _dresser;
        private BiomeTheme _biome;
        private FloorTheme _theme;
        private WorldAtmosphere _atmosphere;
        private Transform _ambience;
        private ParticleSystem _motes;
        private ParticleSystem _accent;
        private Transform _stairs;
        private Transform _vista;
        private WorldBaker.Baked _vistaBaked;
        private float _followZ;
        private BiomeTheme _incoming;
        private float _transitionTime = -1f;
        private bool _swapped;

        /// <summary>The floor's theme in the shape the flow and HUD already use.</summary>
        public FloorTheme Theme => _theme;

        /// <summary>The full biome look of the current floor.</summary>
        public BiomeTheme Biome => _biome;

        /// <summary>True while a biome change is fogged out and swapping.</summary>
        public bool Transitioning => _transitionTime >= 0f;

        /// <summary>The z the corridor was last built around (the hero's).</summary>
        public float FollowZ => _followZ;

        /// <summary>The event-room setpieces, placed in this corridor.</summary>
        public EventRoomView Rooms { get; private set; }

        /// <summary>The den's mouth at dusk: the home and heir-picker backdrop. Hidden until shown.</summary>
        public HallView Hall { get; private set; }

        public WorldKit Kit => _kit;

        public void Initialise(ModelKit kit, FxFactory fx)
        {
            _modelKit = kit;
            _fx = fx;
            _kit = new WorldKit(kit);
            _worldFx = new WorldFx(kit.Art);
            _dressers = new BiomeDresser[]
            {
                new CryptDresser(_kit),
                new LibraryDresser(_kit),
                new ForgeDresser(_kit),
                new CourtDresser(_kit),
                new DeepDresser(_kit),
            };
            _atmosphere = WorldAtmosphere.Current;
            _ambience = new GameObject("Ambience").transform;
            _ambience.SetParent(transform, false);

            var parent = transform.parent != null ? transform.parent : transform;
            Rooms = new GameObject("EventRooms").AddComponent<EventRoomView>();
            Rooms.transform.SetParent(parent, false);
            Rooms.Initialise(this, _kit, _worldFx);
            Hall = new GameObject("Hall").AddComponent<HallView>();
            Hall.transform.SetParent(parent, false);
            Hall.Initialise(_kit, _worldFx);

            SetBiome(BiomeId.Crypt, 1, true);
        }

        /// <summary>
        /// Shows a biome as it looks on a floor. A new biome (or a new floor of
        /// the Deep) fogs out, swaps and fogs back in over about a second and a
        /// half; another floor of the same biome only eases the light.
        /// </summary>
        public void SetBiome(BiomeId biome, int floor, bool instant = false)
        {
            var theme = BiomeThemes.For(biome, floor);
            bool rebuild = _biome == null || _biome.Id != biome || (biome == BiomeId.Deep && _biome.Floor != floor);
            _theme = new FloorTheme(theme);
            if (instant || _biome == null || !rebuild)
            {
                _transitionTime = -1f;
                _atmosphere.Dip = 0f;
                if (rebuild) Swap(theme);
                else _biome = theme;
                _atmosphere.SetBase(Atmosphere.From(theme), instant);
                return;
            }

            _incoming = theme;
            _transitionTime = 0f;
            _swapped = false;
            _atmosphere.SetBase(Atmosphere.From(theme), false);
        }

        /// <summary>The flow's existing entry point: shows the theme's biome on its floor.</summary>
        public void ApplyTheme(FloorTheme theme) => SetBiome(theme.Biome, theme.Floor);

        /// <summary>Builds segments around the given z and drops the ones far behind.</summary>
        public void Follow(float z)
        {
            _followZ = z;
            if (_dresser == null) return;
            int current = Mathf.FloorToInt(z / SegmentLength);
            for (int i = current - Behind; i <= current + Ahead; i++)
            {
                if (!_segments.ContainsKey(i)) _segments[i] = BuildSegment(i);
            }

            _stale.Clear();
            foreach (var key in _segments.Keys)
            {
                if (key < current - Behind - 1 || key > current + Ahead + 2) _stale.Add(key);
            }

            foreach (var key in _stale)
            {
                WorldKit.Discard(_segments[key]);
                _segments.Remove(key);
            }

            _ambience.localPosition = new Vector3(0, 0, z);
            if (_vista != null) _vista.localPosition = new Vector3(0, 0, z + VistaAhead);
        }

        /// <summary>The vista's root while one is built (for tests and galleries).</summary>
        public Transform Vista => _vista;

        /// <summary>Keeps the vista a fixed distance ahead of the camera as it walks, so the far end never comes closer.</summary>
        private void LateUpdate()
        {
            if (_vista == null) return;
            var camera = Camera.main;
            if (camera == null) return;
            float z = camera.transform.position.z - transform.position.z + CameraBehindHero + VistaAhead;
            _vista.localPosition = new Vector3(0, 0, z);
        }

        /// <summary>A glowing stairway down, placed at the end of a cleared floor.</summary>
        public void ShowStairs(float z)
        {
            HideStairs();
            var t = _biome;
            _stairs = new GameObject("Stairs").transform;
            _stairs.SetParent(transform, false);
            _stairs.position = new Vector3(0, 0, z);
            var k = _kit;
            k.Box(_stairs, new Vector3(-1.5f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), t.StoneDark);
            k.Box(_stairs, new Vector3(1.5f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), t.StoneDark);
            k.Box(_stairs, new Vector3(0, 3.35f, 0), new Vector3(3.8f, 0.5f, 0.8f), t.StoneLight);
            k.Kit.Glow(_stairs, new Vector3(0, 1.45f, 0.2f), new Vector3(2.3f, 2.9f, 0.05f), Color.Lerp(t.Fog, Color.black, 0.7f), PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                k.Kit.Glow(_stairs, new Vector3(0, 0.05f - i * 0.12f, 0.6f + i * 0.45f), new Vector3(2.2f, 0.06f, 0.08f), t.Fire, PrimitiveType.Cube);
            }

            k.Kit.Glow(_stairs, new Vector3(0, 3.35f, -0.42f), new Vector3(0.5f, 0.3f, 0.05f), Palette.GalioGlow, PrimitiveType.Cube);
            k.Halo(_stairs, new Vector3(0, 1.4f, -0.1f), 3.4f, t.Fire.WithAlpha(0.35f));
            var light = k.Lamp(_stairs, new Vector3(0, 1.2f, -0.6f), t.Fire, 6f, 2.2f);
            _stairs.gameObject.AddComponent<WorldMotion>().Flicker(light, 0.15f, z);
            _fx?.Sparkle(_stairs.position + new Vector3(0, 0.4f, 0), t.Fire, 1.2f, 24);
        }

        public void HideStairs()
        {
            if (_stairs != null) WorldKit.Discard(_stairs.gameObject);
            _stairs = null;
        }

        private void Update()
        {
            if (_transitionTime < 0f) return;
            _transitionTime += Time.unscaledDeltaTime;
            float t = _transitionTime;
            if (t < CloseSeconds)
            {
                _atmosphere.Dip = Mathf.SmoothStep(0f, 1f, t / CloseSeconds);
                return;
            }

            if (!_swapped)
            {
                _atmosphere.Dip = 1f;
                Swap(_incoming);
                _swapped = true;
            }

            float open = t - CloseSeconds - HoldSeconds;
            if (open < 0f) return;
            _atmosphere.Dip = 1f - Mathf.SmoothStep(0f, 1f, open / OpenSeconds);
            if (open >= OpenSeconds)
            {
                _atmosphere.Dip = 0f;
                _transitionTime = -1f;
            }
        }

        /// <summary>Replaces every segment, the shared models and the ambient particles with a new biome's.</summary>
        private void Swap(BiomeTheme theme)
        {
            foreach (var segment in _segments.Values) WorldKit.Discard(segment);
            _segments.Clear();
            foreach (var baked in _cache.Values) baked.Release();
            _cache.Clear();
            if (_dresser != null) _dresser.Release();

            _biome = theme;
            _dresser = _dressers[(int)theme.Id];
            _dresser.Prepare(theme);
            BuildAmbience(theme);
            Follow(_followZ);
        }

        private void BuildAmbience(BiomeTheme theme)
        {
            if (_motes != null) WorldKit.Discard(_motes.gameObject);
            if (_accent != null) WorldKit.Discard(_accent.gameObject);
            _motes = null;
            _accent = null;
            BuildVista(theme);

            var centre = new Vector3(0, 2.4f, AmbienceDepth * 0.5f);
            var box = new Vector3(HalfWidth * 1.8f, 4.4f, AmbienceDepth);
            _dresser.Motes(theme, out var moteColor, out float moteRate, out float moteSize);
            if (moteRate > 0f) _motes = _worldFx.Motes(_ambience, centre, box, moteColor, moteRate, moteSize);

            _dresser.Accent(theme, out var accentColor, out float accentRate, out bool rising);
            if (accentRate > 0f)
            {
                _accent = rising
                    ? _worldFx.Embers(_ambience, new Vector3(0, 0.1f, AmbienceDepth * 0.5f), new Vector3(HalfWidth * 1.9f, 0.1f, AmbienceDepth), accentColor, accentRate)
                    : _worldFx.Motes(_ambience, centre, box, accentColor, accentRate, 0.09f);
            }
        }

        /// <summary>The biome's far end: built once, baked to a few draw calls, and moved, never rebuilt, as the hero walks.</summary>
        private void BuildVista(BiomeTheme theme)
        {
            if (_vista != null) WorldKit.Discard(_vista.gameObject);
            _vistaBaked?.Release();
            _vista = null;
            _vistaBaked = null;

            var root = new GameObject("Vista").transform;
            root.SetParent(transform, false);
            var still = new GameObject("Static").transform;
            still.SetParent(root, false);
            var live = new GameObject("Live").transform;
            live.SetParent(root, false);
            var motion = root.gameObject.AddComponent<WorldMotion>();
            _dresser.Vista(still, live, motion, theme);
            if (still.childCount == 0 && live.childCount == 0)
            {
                WorldKit.Discard(root.gameObject);
                return;
            }

            _vistaBaked = WorldBaker.Bake(still, _kit.Art);
            _vista = root;
            _vista.localPosition = new Vector3(0, 0, _followZ + VistaAhead);
        }

        private GameObject BuildSegment(int index)
        {
            var root = new GameObject("Segment " + index).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, 0, index * SegmentLength);
            var staticRoot = new GameObject("Static").transform;
            staticRoot.SetParent(root, false);
            var liveRoot = new GameObject("Live").transform;
            liveRoot.SetParent(root, false);

            int variant = ((index % Variants) + Variants) % Variants;
            var segment = new Segment
            {
                Index = index,
                Variant = variant,
                Static = staticRoot,
                Live = liveRoot,
                Random = new System.Random(variant * 7919 + 17 + (int)_biome.Id * 104729),
                Theme = _biome,
                Motion = root.gameObject.AddComponent<WorldMotion>(),
            };

            bool cached = _cache.TryGetValue(variant, out var baked);
            _kit.Muted = cached;
            try
            {
                _dresser.Dress(segment);
            }
            finally
            {
                _kit.Muted = false;
            }

            if (cached) WorldBaker.Attach(staticRoot, baked, _kit.Art);
            else _cache[variant] = baked = WorldBaker.Bake(staticRoot, _kit.Art);
            foreach (var mesh in segment.Scratch) WorldKit.Discard(mesh);

            // The segment's baked glow breathes as one, out of step with its neighbours.
            if (baked.Glow != null && _biome.GlowPulse > 0f)
            {
                var glow = staticRoot.Find("BakedGlow");
                if (glow != null) segment.Motion.Pulse(glow.GetComponent<Renderer>(), Color.white, _biome.GlowPulse, 1.3f, index * 2.17f);
            }

            return root.gameObject;
        }

        private void OnDestroy()
        {
            foreach (var baked in _cache.Values) baked.Release();
            _cache.Clear();
            _vistaBaked?.Release();
            _vistaBaked = null;
            if (_dressers == null) return;
            foreach (var dresser in _dressers) dresser.Release();
        }
    }

    /// <summary>Torchlight that breathes: two noise octaves on intensity. Kept for older callers; the world uses <see cref="WorldMotion"/>.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        private Light _light;
        private float _base;
        private float _seed;

        public void Bind(Light light)
        {
            _light = light;
            _base = light.intensity;
            _seed = Random.value * 50f;
        }

        private void Update()
        {
            if (_light == null) return;
            float t = Time.time;
            float n = Mathf.PerlinNoise(_seed, t * 3.1f) * 0.7f + Mathf.PerlinNoise(_seed + 9, t * 9.7f) * 0.3f;
            _light.intensity = _base * (0.75f + n * 0.5f);
        }
    }
}
