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
        };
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

        private static readonly int AmbientTopId = Shader.PropertyToID("_GD_AmbientTop");
        private static readonly int AmbientBottomId = Shader.PropertyToID("_GD_AmbientBottom");
        private static readonly int RimId = Shader.PropertyToID("_GD_RimColor");
        private static readonly int DepthId = Shader.PropertyToID("_GD_Depth");

        private static WorldAtmosphere _current;

        private Atmosphere _base;
        private Atmosphere _override;
        private bool _hasOverride;
        private Atmosphere _shown;
        private bool _initialised;
        private Light _key;
        private bool _searchedKey;
        private float _rate = BaseRate;

        /// <summary>0 for open air, 1 for fog pressed up against the camera.</summary>
        public float Dip { get; set; }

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
            _base = atmosphere;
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
            if (!_initialised) return;
            float k = 1f - Mathf.Exp(-_rate * Time.unscaledDeltaTime);
            _shown = Atmosphere.Lerp(_shown, Target, k);
            Apply();
        }

        private void Apply()
        {
            var a = _shown;
            float dip = Mathf.Clamp01(Dip);
            RenderSettings.fog = !GaliosDen.Game.Platform.GfxSwitches.On(GaliosDen.Game.Platform.GfxSwitch.NoFog);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = a.Fog;
            RenderSettings.fogStartDistance = Mathf.Lerp(a.FogStart, 0f, dip);
            RenderSettings.fogEndDistance = Mathf.Lerp(a.FogEnd, DipFogEnd, dip);
            Shader.SetGlobalColor(AmbientTopId, a.AmbientTop);
            Shader.SetGlobalColor(AmbientBottomId, a.AmbientBottom);
            Shader.SetGlobalColor(RimId, a.Rim);
            Shader.SetGlobalVector(DepthId, a.Depth);
            var camera = Camera.main;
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
