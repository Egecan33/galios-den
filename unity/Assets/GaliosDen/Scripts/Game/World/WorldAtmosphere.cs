using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>The global look of a place: fog, hemisphere ambient, rim and key light.</summary>
    public struct Atmosphere
    {
        public Color Fog;
        public float FogStart;
        public float FogEnd;
        public Color AmbientTop;
        public Color AmbientBottom;
        public Color Rim;
        public Color Key;
        public float KeyIntensity;
        public Quaternion KeyRotation;

        /// <summary>How the room falls off around the fight: x contact dark at the floor, y dim vault, z dark foreground, w dark corners. Zero in the open air of the Hall.</summary>
        public Vector4 Depth;

        /// <summary>The colour the dark side of things leans to (half is neutral); alpha is how far.</summary>
        public Color Shade;

        /// <summary>What the haze glows with around the far light; alpha is how strongly.</summary>
        public Color HazeGlow;

        /// <summary>How wide that glow is, in metres at the light itself.</summary>
        public float HazeWidth;

        /// <summary>Where the far light stands: the gate at the end of a floor, the last of the dusk behind the Hall.</summary>
        public Vector3 HazeAt;

        /// <summary>Mist lying on the floor; alpha is how thick it gets.</summary>
        public Color Mist;

        /// <summary>x how fast the mist thins with height, y how many metres ahead it begins.</summary>
        public Vector2 MistShape;

        /// <summary>
        /// A place the mist is counted from instead of the camera (w 1), for scenes seen from near and far: it then
        /// begins that many metres behind the place wherever the camera stands.
        /// </summary>
        public Vector4 MistFrom;

        /// <summary>Moonlight that falls through the Court's row of windows; alpha 0 where there are none.</summary>
        public Color Moon;

        /// <summary>The colour finish of the place, on High.</summary>
        public Grade Grade;

        public static Atmosphere From(BiomeTheme theme) => new Atmosphere
        {
            Fog = theme.Fog,
            FogStart = theme.FogStart,
            FogEnd = theme.FogEnd,
            AmbientTop = theme.AmbientTop,
            AmbientBottom = theme.AmbientBottom,
            Rim = theme.Rim,
            Key = theme.Key,
            KeyIntensity = theme.KeyIntensity,
            KeyRotation = Quaternion.Euler(theme.KeyEuler),
            Depth = theme.Depth,
            Shade = theme.Shade,
            HazeGlow = theme.HazeGlow,
            HazeWidth = theme.HazeWidth,
            Mist = theme.Mist,
            MistShape = theme.MistShape,
            Moon = theme.Moon,
            Grade = theme.Grade,
        };

        public static Atmosphere Lerp(Atmosphere a, Atmosphere b, float t) => new Atmosphere
        {
            Fog = Color.Lerp(a.Fog, b.Fog, t),
            FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t),
            FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t),
            AmbientTop = Color.Lerp(a.AmbientTop, b.AmbientTop, t),
            AmbientBottom = Color.Lerp(a.AmbientBottom, b.AmbientBottom, t),
            Rim = Color.Lerp(a.Rim, b.Rim, t),
            Key = Color.Lerp(a.Key, b.Key, t),
            KeyIntensity = Mathf.Lerp(a.KeyIntensity, b.KeyIntensity, t),
            KeyRotation = Quaternion.Slerp(a.KeyRotation, b.KeyRotation, t),
            Depth = Vector4.Lerp(a.Depth, b.Depth, t),
            Shade = Color.Lerp(a.Shade, b.Shade, t),
            HazeGlow = Color.Lerp(a.HazeGlow, b.HazeGlow, t),
            HazeWidth = Mathf.Lerp(a.HazeWidth, b.HazeWidth, t),
            HazeAt = Vector3.Lerp(a.HazeAt, b.HazeAt, t),
            Mist = Color.Lerp(a.Mist, b.Mist, t),
            MistShape = Vector2.Lerp(a.MistShape, b.MistShape, t),
            MistFrom = Place(a.MistFrom, b.MistFrom, t),
            Moon = Color.Lerp(a.Moon, b.Moon, t),
            Grade = Grade.Lerp(a.Grade, b.Grade, t),
        };

        // The place itself never slides through the world; only how much it counts is eased.
        private static Vector4 Place(Vector4 a, Vector4 b, float t)
        {
            var place = b.w > 0f ? b : a;
            place.w = Mathf.Lerp(a.w, b.w, t);
            return place;
        }
    }

    /// <summary>
    /// Owns the global render settings the toon shader reads (fog, the
    /// _GD_ ambient and rim colours, the moonlight) and eases them towards a
    /// target every frame, so moving between biomes, or from the Hall into
    /// the den, never pops. The dungeon sets the base look; the Hall overrides
    /// it while shown. A "dip" pulls the fog in to almost nothing, which the
    /// dungeon uses to swap a biome's geometry out of sight.
    /// </summary>
    public sealed class WorldAtmosphere : MonoBehaviour
    {
        private const float BaseRate = 2.2f;
        private const float OverrideRate = 9f;
        private const float DipFogEnd = 1.2f;

        /// <summary>How much of a dip a scene's full focus is worth on Standard.</summary>
        private const float FocusHaze = 0.34f;

        private static readonly int AmbientTopId = Shader.PropertyToID("_GD_AmbientTop");
        private static readonly int AmbientBottomId = Shader.PropertyToID("_GD_AmbientBottom");
        private static readonly int RimId = Shader.PropertyToID("_GD_RimColor");
        private static readonly int DepthId = Shader.PropertyToID("_GD_Depth");
        private static readonly int ShadeId = Shader.PropertyToID("_GD_Shade");
        private static readonly int BeaconId = Shader.PropertyToID("_GD_Beacon");
        private static readonly int BeaconColorId = Shader.PropertyToID("_GD_BeaconColor");
        private static readonly int MistId = Shader.PropertyToID("_GD_Mist");
        private static readonly int MistShapeId = Shader.PropertyToID("_GD_MistShape");
        private static readonly int SurfaceId = Shader.PropertyToID("_GD_Surface");
        private static readonly int MoonId = Shader.PropertyToID("_GD_Moon");
        private static readonly int MoonWayId = Shader.PropertyToID("_GD_MoonWay");
        private static readonly int PanesId = Shader.PropertyToID("_GD_Panes");
        private static readonly int WaterId = Shader.PropertyToID("_GD_Water");

        /// <summary>Grain, worn edges and the flicker of baked lamplight, at full.</summary>
        private static readonly Vector4 Surface = new Vector4(1f, 1f, 0.05f, 1f);

        private static WorldAtmosphere _current;

        private Atmosphere _base;
        private Atmosphere _override;
        private bool _hasOverride;
        private Atmosphere _shown;
        private bool _initialised;
        private Light _key;
        private bool _searchedKey;
        private float _rate = BaseRate;

        /// <summary>The height of the Deep's water.</summary>
        public const float WaterLevel = -0.28f;

        /// <summary>How far down the corridor from the eye the water still holds an image (metres). It thins out over the last eight.</summary>
        public const float ImageReach = 25f;

        /// <summary>Reduced motion: water stands still and baked lamplight does not flicker.</summary>
        public static bool Calm { get; set; }

        /// <summary>How much of the lamplight baked into the stone burns: 1 always, less while a scene has the lights out.</summary>
        public static float BakedLight { get; set; } = 1f;

        /// <summary>0 for open air, 1 for fog pressed up against the camera.</summary>
        public float Dip { get; set; }

        /// <summary>True while the Hall's look is set over the den's: no roof, so everything may cast a shadow.</summary>
        public bool OpenAir => _hasOverride;

        /// <summary>The look currently on screen.</summary>
        public Atmosphere Shown => _shown;

        /// <summary>The one atmosphere in the scene, created on first use.</summary>
        public static WorldAtmosphere Current
        {
            get
            {
                if (_current != null) return _current;
                _current = FindFirstObjectByType<WorldAtmosphere>();
                if (_current == null) _current = new GameObject("Atmosphere").AddComponent<WorldAtmosphere>();
                return _current;
            }
        }

        /// <summary>The look of the den itself. Eased in over about a second unless instant.</summary>
        public void SetBase(Atmosphere atmosphere, bool instant)
        {
            var far = _base.HazeAt;
            _base = atmosphere;
            if (_base.HazeAt == Vector3.zero) _base.HazeAt = far;
            _rate = BaseRate;
            if (instant || !_initialised) Snap();
        }

        /// <summary>A look that wins over the base while set (the Hall). Cleared with <see cref="ClearOverride"/>.</summary>
        public void SetOverride(Atmosphere atmosphere, bool instant)
        {
            _override = atmosphere;
            _hasOverride = true;
            _rate = OverrideRate;
            if (instant || !_initialised) Snap();
        }

        public void ClearOverride(bool instant)
        {
            _hasOverride = false;
            _rate = OverrideRate;
            if (instant) Snap();
        }

        /// <summary>
        /// Moves the far light of the den itself, every frame, with the gate
        /// that carries it. The Hall's own look keeps its own.
        /// </summary>
        public void MoveFarLight(Vector3 at)
        {
            _base.HazeAt = at;
            if (!_hasOverride) _shown.HazeAt = at;
        }

        /// <summary>Jumps straight to the target look.</summary>
        public void Snap()
        {
            _shown = Target;
            _initialised = true;
            _searchedKey = false;
            Apply();
        }

        private Atmosphere Target => _hasOverride ? _override : _base;

        private void Update()
        {
            SceneGrade.Tick(Time.unscaledDeltaTime);
            if (!_initialised) return;
            float k = 1f - Mathf.Exp(-_rate * Time.unscaledDeltaTime);
            _shown = Atmosphere.Lerp(_shown, Target, k);
            Apply();
        }

        /// <summary>Hands what is set now to the shaders in this frame, for a picture taken behind a cut.</summary>
        public void Refresh()
        {
            if (_initialised) Apply();
        }

        private void Apply()
        {
            var a = _shown;
            float dip = Mathf.Clamp01(Dip);
            // Without the pass that blurs, a scene's focus is pulled by haze: what lies behind it sinks away.
            if (!SceneGrade.Active) dip = Mathf.Max(dip, SceneGrade.FocusNow * FocusHaze);
            RenderSettings.fog = !GaliosDen.Game.Platform.GfxSwitches.On(GaliosDen.Game.Platform.GfxSwitch.NoFog);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = a.Fog;
            RenderSettings.fogStartDistance = Mathf.Lerp(a.FogStart, 0f, dip);
            RenderSettings.fogEndDistance = Mathf.Lerp(a.FogEnd, DipFogEnd, dip);
            Shader.SetGlobalColor(AmbientTopId, a.AmbientTop);
            Shader.SetGlobalColor(AmbientBottomId, a.AmbientBottom);
            Shader.SetGlobalColor(RimId, a.Rim);
            Shader.SetGlobalVector(DepthId, a.Depth);
            Shader.SetGlobalColor(ShadeId, a.Shade);
            Shader.SetGlobalVector(BeaconId, new Vector4(a.HazeAt.x, a.HazeAt.y, a.HazeAt.z, a.HazeWidth));
            Shader.SetGlobalColor(BeaconColorId, a.HazeGlow);
            var mist = a.Mist;
            mist.a *= 1f - dip;
            Shader.SetGlobalColor(MistId, mist);
            var camera = Camera.main;
            var lie = a.MistShape;
            if (camera != null) lie.y += Vector3.Distance(camera.transform.position, a.MistFrom) * a.MistFrom.w;
            Shader.SetGlobalVector(MistShapeId, lie);
            var surface = Surface;
            if (Calm) surface.z = 0f;
            surface.w = Mathf.Max(0f, BakedLight);
            Shader.SetGlobalVector(SurfaceId, surface);
            Shader.SetGlobalColor(MoonId, a.Moon);
            Shader.SetGlobalVector(MoonWayId, CourtDresser.MoonWay);
            Shader.SetGlobalVector(PanesId, CourtDresser.Panes);
            Shader.SetGlobalVector(WaterId, new Vector4(WaterLevel, Calm ? 0f : 1f, ImageReach, 0f));
            WorldSurface.Bind();
            if (camera != null) camera.backgroundColor = a.Fog;

            if (_key == null && !_searchedKey)
            {
                // Searched once per snap, never every frame: FindObjectsByType allocates.
                _key = FindKeyLight();
                _searchedKey = true;
            }

            if (_key != null)
            {
                _key.color = a.Key;
                _key.intensity = a.KeyIntensity;
                _key.transform.rotation = a.KeyRotation;
            }
        }

        /// <summary>The scene's directional light (the bootstrap's moonlight).</summary>
        private static Light FindKeyLight()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.InstanceID))
            {
                if (light.type == LightType.Directional) return light;
            }

            return null;
        }

        private void OnDestroy()
        {
            if (_current == this) _current = null;
        }
    }
}
