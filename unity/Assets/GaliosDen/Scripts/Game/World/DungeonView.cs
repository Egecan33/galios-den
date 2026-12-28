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
    /// vista (a carved gate, a dark doorway) that closes the view, so
    /// segments past it are never built. During a floor it stands where the
    /// floor ends (<see cref="SetExit"/>): in sight from the first round, a
    /// stride nearer after each, and the gate the heir walks up to when the
    /// floor is cleared. Without an exit it rides a fixed distance ahead. A biome change pulls the fog in, swaps the geometry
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

        /// <summary>How far the gate's steps and posts stand out from it towards the hero.</summary>
        private const float VistaDepth = 5f;

        private const float CameraBehindHero = 4.9f;
        private const int Behind = 2;
        private const int Ahead = 7;
        private const float CloseSeconds = 0.45f;
        private const float HoldSeconds = 0.12f;
        private const float OpenSeconds = 0.85f;
        private const float AmbienceDepth = 26f;

        /// <summary>How fast the gate slides when the floor's end is planned again mid-floor (units a second).</summary>
        private const float ExitSlide = 5f;

        /// <summary>The vista's sealing wall ends this far behind its face: nothing past it is ever seen.</summary>
        private const float ExitWallDepth = 1.6f;
        private const float ExitOpenSeconds = 0.7f;
        private const float ExitLight = 2.4f;

        /// <summary>The middle of the light in the gate's doorway, above the floor.</summary>
        private const float FarLightHeight = 1.5f;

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

        /// <summary>The Deep's water: one sheet as long as the corridor, ending where its last segment ends.</summary>
        private Transform _water;
        private Mesh _waterMesh;

        /// <summary>The upside-down solids in that water, each with how far it reaches towards the eye from its root.</summary>
        private readonly List<(Renderer Image, float Depth)> _images = new List<(Renderer, float)>();
        private float _followZ;
        private bool _hasExit;
        private float _exitTarget;
        private float _exitZ;
        private Transform _exitGlow;
        private Light _exitLamp;
        private float _exitAge = -1f;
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

        /// <summary>The floor's look. <paramref name="instant"/> when nobody sees it change (behind the black of the stairs).</summary>
        public void ApplyTheme(FloorTheme theme, bool instant = false) => SetBiome(theme.Biome, theme.Floor, instant);

        /// <summary>True while the far end stands at the floor's end instead of riding ahead.</summary>
        public bool HasExit => _hasExit && _vista != null;

        /// <summary>Where the face of the floor's gate stands (or will, once it has slid there).</summary>
        public float ExitZ => _exitTarget;

        /// <summary>
        /// Stands the far end at <paramref name="z"/>, the end of this floor.
        /// Planned again mid-floor it slides there; <paramref name="instant"/>
        /// places it at once (a new floor, under the fade).
        /// </summary>
        public void SetExit(float z, bool instant = false)
        {
            if (!_hasExit || instant) _exitZ = z;
            _hasExit = true;
            _exitTarget = z;
            Follow(_followZ);
        }

        /// <summary>The far end rides ahead again (the yard, the Gauntlet, the lab).</summary>
        public void ClearExit()
        {
            CloseExit();
            if (!_hasExit) return;
            _hasExit = false;
            Follow(_followZ);
        }

        /// <summary>The floor is cleared: light floods the gate's doorway, widening from a slit as it opens.</summary>
        public void OpenExit()
        {
            CloseExit();
            if (_vista == null || _dresser == null) return;
            _dresser.VistaDoor(out var at, out var size);
            var t = _biome;
            var hot = Color.Lerp(t.Fire, Color.white, 0.45f);
            _exitGlow = new GameObject("ExitGlow").transform;
            _exitGlow.SetParent(_vista, false);
            _exitGlow.localPosition = at;
            var k = _kit;
            // The doorway's fill is unlit: in the biome's own fire colour, kept deep, with a door-shaped soft light over
            // it brightest at the middle, so it reads as light coming through and not as a flat pale panel (the Hex
            // Library's cyan was one).
            k.Kit.Glow(_exitGlow, new Vector3(0, size.y * 0.5f, 0), new Vector3(size.x, size.y, 0.03f), Color.Lerp(t.Fire, Color.black, 0.45f), PrimitiveType.Cube);
            var door = k.Halo(_exitGlow, new Vector3(0, size.y * 0.5f, -0.04f), 1f, hot.WithAlpha(0.85f));
            door.localScale = new Vector3(size.x * 1.25f, size.y * 1.15f, 1f);
            k.Halo(_exitGlow, new Vector3(0, size.y * 0.55f, -0.2f), Mathf.Max(3.2f, size.y * 1.5f), t.Fire.WithAlpha(0.4f));
            k.Pool(_exitGlow, new Vector3(0, 0.02f - at.y, -1.6f), 3.6f, t.Fire.WithAlpha(0.3f));
            _exitLamp = k.Lamp(_exitGlow, new Vector3(0, size.y * 0.5f, -0.8f), t.Fire, 7f, 0f);
            _exitGlow.localScale = new Vector3(0.04f, 1f, 1f);
            _exitAge = 0f;
            _fx?.Sparkle(_exitGlow.position + new Vector3(0, 0.5f, -0.4f), t.Fire, 1.2f, 24);
        }

        /// <summary>Puts the gate's light out (a new floor begins).</summary>
        public void CloseExit()
        {
            if (_exitGlow != null) WorldKit.Discard(_exitGlow.gameObject);
            _exitGlow = null;
            _exitLamp = null;
            _exitAge = -1f;
        }

        private void AnimateExit()
        {
            if (_exitAge < 0f || _exitGlow == null) return;
            _exitAge += Time.deltaTime;
            float k = Mathf.Clamp01(_exitAge / ExitOpenSeconds);
            float open = 1f - (1f - k) * (1f - k) * (1f - k);
            _exitGlow.localScale = new Vector3(Mathf.Lerp(0.04f, 1f, open), 1f, 1f);
            if (_exitLamp != null) _exitLamp.intensity = ExitLight * open * (1f + 0.07f * Mathf.Sin(_exitAge * 9f));
        }

        /// <summary>Where the vista stands: riding <paramref name="ride"/> ahead, or held at the floor's end when that is nearer.</summary>
        private float VistaZ(float ride) => _hasExit ? Mathf.Min(ride, _exitZ) : ride;

        /// <summary>Builds segments around the given z and drops the ones far behind.</summary>
        public void Follow(float z)
        {
            _followZ = z;
            if (_dresser == null) return;
            int current = Mathf.FloorToInt(z / SegmentLength);
            int last = current + Ahead;
            // Nothing is built behind the wall that seals the floor's end.
            if (HasExit) last = Mathf.Min(last, Mathf.FloorToInt((_exitTarget + ExitWallDepth) / SegmentLength));
            for (int i = current - Behind; i <= last; i++)
            {
                if (!_segments.ContainsKey(i)) _segments[i] = BuildSegment(i);
            }

            _stale.Clear();
            foreach (var key in _segments.Keys)
            {
                if (key < current - Behind - 1 || key > current + Ahead + 2 || (HasExit && key > last)) _stale.Add(key);
            }

            foreach (var key in _stale)
            {
                WorldKit.Discard(_segments[key]);
                _segments.Remove(key);
            }

            if (_water != null) _water.localPosition = new Vector3(0, 0, (last + 1) * SegmentLength);
            _ambience.localPosition = new Vector3(0, 0, z);
            if (_vista != null) _vista.localPosition = new Vector3(0, 0, VistaZ(z + VistaAhead));
            CarryFarLight();
        }

        /// <summary>The vista's root while one is built (for tests and galleries).</summary>
        public Transform Vista => _vista;

        /// <summary>
        /// Keeps the vista a fixed distance ahead of the camera as it walks,
        /// until the floor's end is nearer than that: then it stands there and
        /// the heir closes on it.
        /// </summary>
        private void LateUpdate()
        {
            HideFarImages();
            if (_vista == null) return;
            if (_hasExit) _exitZ = Mathf.MoveTowards(_exitZ, _exitTarget, ExitSlide * Time.deltaTime);
            var camera = Camera.main;
            if (camera == null) return;
            float z = camera.transform.position.z - transform.position.z + CameraBehindHero + VistaAhead;
            _vista.localPosition = new Vector3(0, 0, VistaZ(z));
            CarryFarLight();
        }

        /// <summary>The haze glows around the gate at the far end, wherever that stands.</summary>
        private void CarryFarLight()
        {
            if (_vista != null) _atmosphere.MoveFarLight(_vista.position + new Vector3(0, FarLightHeight, 0));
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
            AnimateExit();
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
            DrainWater();
            if (_dresser != null) _dresser.Release();

            _biome = theme;
            _dresser = _dressers[(int)theme.Id];
            _dresser.Prepare(theme);
            BuildAmbience(theme);
            Follow(_followZ);
            BakeRest();
        }

        /// <summary>
        /// Bakes the variants the first stretch does not show yet, while the curtain is down: met on a walk each of
        /// them would cost a long frame (a cached one is only put up).
        /// </summary>
        private void BakeRest()
        {
            int first = Mathf.FloorToInt(_followZ / SegmentLength);
            for (int i = first; i < first + Variants; i++)
            {
                if (_cache.ContainsKey(((i % Variants) + Variants) % Variants)) continue;
                var spare = BuildSegment(i);
                spare.SetActive(false);
                WorldKit.Discard(spare);
            }
        }

        /// <summary>Corridor variants baked and ready.</summary>
        public int Baked => _cache.Count;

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
            // The gate's light is the old vista's child: it goes with it.
            CloseExit();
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

            // In the Deep the gate stands over the same water as the corridor that leads to it.
            _vistaBaked = WorldBaker.Bake(still, _kit.Art, over: theme.Id == BiomeId.Deep ? WorldAtmosphere.WaterLevel : (float?)null);
            _vista = root;
            KeepImage(still, VistaDepth);
            _vista.localPosition = new Vector3(0, 0, VistaZ(_followZ + VistaAhead));
        }

        private GameObject BuildSegment(int index)
        {
            var root = new GameObject("Segment " + index).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, 0, index * SegmentLength);
            // Walls and floors reach a little past a segment's end and lie on the same planes as the next
            // segment's: every other segment sits half a millimetre over and up so the two never fight.
            if (Art.FaceSeparation.Enabled && (index & 1) != 0) root.localPosition += new Vector3(Art.FaceSeparation.SeamShift, Art.FaceSeparation.SeamShift, 0f);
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
            if (!cached) _dresser.Paints(_biome);
            try
            {
                _dresser.Dress(segment);
            }
            finally
            {
                _kit.Muted = false;
            }

            if (cached) WorldBaker.Attach(staticRoot, baked, _kit.Art, false);
            else _cache[variant] = baked = WorldBaker.Bake(staticRoot, _kit.Art, sheet: false);
            if (_water == null && baked.Mirror.HasValue) FillWater(baked);
            KeepImage(staticRoot, 0f);
            foreach (var mesh in segment.Scratch) WorldKit.Discard(mesh);

            // The segment's baked glow breathes as one, out of step with its neighbours.
            if (baked.Glow != null && _biome.GlowPulse > 0f)
            {
                var glow = staticRoot.Find("BakedGlow");
                if (glow != null) segment.Motion.Pulse(glow.GetComponent<Renderer>(), Color.white, _biome.GlowPulse, 1.3f, index * 2.17f);
            }

            return root.gameObject;
        }

        /// <summary>Lays the water under the whole corridor: it is the same in every segment, so one sheet serves them all.</summary>
        private void FillWater(WorldBaker.Baked baked)
        {
            _waterMesh = WorldBaker.Sheet(baked, Behind + Ahead + 3, SegmentLength);
            _water = WorldBaker.Renderer(transform, "Water", _waterMesh, _kit.Art.Water).transform;
        }

        private void KeepImage(Transform still, float depth)
        {
            _images.RemoveAll(i => i.Image == null);
            var image = still.Find(WorldBaker.ImageName);
            if (image != null) _images.Add((image.GetComponent<Renderer>(), depth));
        }

        /// <summary>Beyond its reach the water shows only the haze (the shader sees to that), so those images need not be drawn.</summary>
        private void HideFarImages()
        {
            if (_images.Count == 0) return;
            var camera = Camera.main;
            if (camera == null) return;
            float end = camera.transform.position.z + WorldAtmosphere.ImageReach;
            foreach (var (image, depth) in _images)
            {
                if (image != null) image.enabled = image.transform.position.z - depth < end;
            }
        }

        private void DrainWater()
        {
            if (_water != null) WorldKit.Discard(_water.gameObject);
            WorldKit.Discard(_waterMesh);
            _water = null;
            _waterMesh = null;
        }

        private void OnDestroy()
        {
            foreach (var baked in _cache.Values) baked.Release();
            _cache.Clear();
            WorldKit.Discard(_waterMesh);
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
