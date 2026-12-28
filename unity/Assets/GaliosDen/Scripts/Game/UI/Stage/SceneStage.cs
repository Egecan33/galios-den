using System;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.Flow;
using GaliosDen.Game.World;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>The light a <see cref="SceneStage"/> stands in: the same globals the world's own atmosphere sets.</summary>
    public struct StageMood
    {
        public Color Back;
        public Color AmbientTop;
        public Color AmbientBottom;
        public Color Rim;
        public Color Key;
        public float KeyIntensity;
        public Vector3 KeyEuler;

        /// <summary>How far the corners of the picture darken, 0 to 1.</summary>
        public float Corner;

        /// <summary>Violet dusk after the Hall: a rose key from the left, plum shade.</summary>
        public static StageMood Dusk => new StageMood
        {
            Back = Palette.Hex(0x2A1740),
            AmbientTop = Palette.Hex(0x5E4686),
            AmbientBottom = Palette.Hex(0x3A2344),
            Rim = Palette.Hex(0xFF9A6B),
            Key = new Color(0.98f, 0.74f, 0.82f),
            KeyIntensity = 0.72f,
            KeyEuler = new Vector3(38f, 42f, 0f),
            Corner = 0.25f,
        };

        /// <summary>Under the ground: little sky, cold shade, the lamps do the work.</summary>
        public static StageMood Den => new StageMood
        {
            Back = Palette.Hex(0x120C1C),
            AmbientTop = Palette.Hex(0x4C3F6A),
            AmbientBottom = Palette.Hex(0x2C2038),
            Rim = Palette.Hex(0xC79AE8),
            Key = new Color(0.8f, 0.74f, 0.98f),
            KeyIntensity = 0.5f,
            KeyEuler = new Vector3(48f, -34f, 0f),
            Corner = 0.35f,
        };
    }

    /// <summary>
    /// A small 3D picture inside a screen. The scene is built out of the same
    /// kit as the den, far under the world where nothing else looks, and a
    /// camera of its own draws it into a texture the size of the picture, at
    /// most thirty times a second and only while the picture can be seen. With
    /// Reduced motion it is drawn once and again when something in it changes.
    ///
    /// The still parts are baked (three draw calls), the few that move stay
    /// loose. Hiding the screen frees the texture; the scene goes with the
    /// picture or when <see cref="Clear"/> is called.
    /// </summary>
    public sealed class SceneStage : MonoBehaviour
    {
        /// <summary>The stages' own layer; the Codex photographer has 30.</summary>
        public const int Layer = 29;

        private const float FrameSeconds = 1f / 30f;
        private const int LongestSide = 1440;

        private static readonly int AmbientTopId = Shader.PropertyToID("_GD_AmbientTop");
        private static readonly int AmbientBottomId = Shader.PropertyToID("_GD_AmbientBottom");
        private static readonly int RimId = Shader.PropertyToID("_GD_RimColor");
        private static readonly int DepthId = Shader.PropertyToID("_GD_Depth");
        private static readonly bool[] Slots = new bool[8];

        private RawImage _image;
        private RenderTexture _texture;
        private Transform _root;
        private Camera _camera;
        private Light _key;
        private StageMood _mood = StageMood.Dusk;
        private int _slot = -1;
        private float _due;
        private bool _dirty = true;
        private float _clock;
        private float _checked = -10f;

        private Vector3 _eye = new Vector3(0f, 2f, -8f);
        private Vector3 _aim = Vector3.zero;
        private float _fov = 30f;
        private Vector3 _toEye, _toAim;
        private float _toFov = 30f;
        private Vector3 _eyeSpeed, _aimSpeed;
        private float _fovSpeed;
        private bool _easing;

        /// <summary>The picture on the canvas.</summary>
        public RectTransform Rect => (RectTransform)transform;

        public RawImage Image => _image;

        /// <summary>The kit scenes are built with; null when the game's art is not there.</summary>
        public WorldKit Kit { get; private set; }

        public CastBuilder Cast { get; private set; }

        public WorldMotion Moves { get; private set; }

        public WorldFx Fx { get; private set; }

        /// <summary>The scene's root: everything built goes under it.</summary>
        public Transform Root => _root;

        public bool Built => _root != null;

        /// <summary>How far the camera sways from side to side, in metres. None with Reduced motion.</summary>
        public float Drift { get; set; } = 0.12f;

        /// <summary>How many times the picture has been drawn (tests read it).</summary>
        public int Drawn { get; private set; }

        /// <summary>Memory held by the texture now, in bytes, without the multisample buffer.</summary>
        public long Bytes => _texture != null ? (long)_texture.width * _texture.height * 8 : 0;

        /// <summary>Seconds since the scene was built, on the unscaled clock; stands still with Reduced motion.</summary>
        public float Clock => _clock;

        /// <summary>Runs before every drawing with the seconds since the last one (a walk, a swinging sign).</summary>
        public event Action<float> Ticked;

        public static SceneStage Create(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var stage = rt.gameObject.AddComponent<SceneStage>();
            stage._image = rt.gameObject.AddComponent<RawImage>();
            stage._image.raycastTarget = false;
            stage._image.color = Color.white;
            stage._image.enabled = false;
            return stage;
        }

        // ---------- The scene ----------

        /// <summary>Starts an empty scene in <paramref name="mood"/>; false when there is no art to build with.</summary>
        public bool Begin(StageMood mood)
        {
            Clear();
            _mood = mood;
            var context = GameBootstrap.Current;
            if (Cast == null)
            {
                if (context != null && context.Cast != null) Cast = context.Cast;
                var art = Resources.Load<GameArt>("GameArt");
                if (art == null) return false;
                if (Cast == null) Cast = new CastBuilder(new ModelKit(art));
                Kit = new WorldKit(new ModelKit(art));
                Fx = new WorldFx(art);
            }

            _slot = 0;
            while (_slot < Slots.Length - 1 && Slots[_slot]) _slot++;
            Slots[_slot] = true;

            _root = new GameObject("Stage " + name).transform;
            _root.position = new Vector3(400f * (_slot + 1), -460f, 0f);
            Moves = _root.gameObject.AddComponent<WorldMotion>();
            Moves.enabled = false; // sampled here, on the unscaled clock, so a paused game does not stop a flame

            _camera = new GameObject("StageCamera").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.cullingMask = 1 << Layer;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 160f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.useOcclusionCulling = false;

            _key = new GameObject("StageKey").AddComponent<Light>();
            _key.transform.SetParent(_root, false);
            _key.type = LightType.Directional;
            _key.shadows = LightShadows.None;
            _key.renderMode = LightRenderMode.ForcePixel;
            _key.cullingMask = 1 << Layer;
            _key.enabled = false; // on only while this stage draws, so two stages never light each other
            SetMood(mood);
            _clock = 0f;
            _dirty = true;
            return true;
        }

        public void SetMood(StageMood mood)
        {
            _mood = mood;
            if (_camera != null) _camera.backgroundColor = mood.Back.WithAlpha(1f);
            if (_key != null)
            {
                _key.color = mood.Key;
                _key.intensity = mood.KeyIntensity;
                _key.transform.localRotation = Quaternion.Euler(mood.KeyEuler);
            }

            _dirty = true;
        }

        /// <summary>Puts everything under <paramref name="root"/> on the stage's layer and points its lights and faces at this camera only.</summary>
        public void Adopt(Transform root)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                light.cullingMask = 1 << Layer;
                light.renderMode = LightRenderMode.ForcePixel;
            }

            foreach (var life in root.GetComponentsInChildren<EnemyLife>(true)) life.Viewer = _camera;
            foreach (var model in root.GetComponentsInChildren<HeroModel>(true)) model.Viewer = _camera;
            foreach (var outline in root.GetComponentsInChildren<EliteOutline>(true)) outline.Viewer = _camera;
            foreach (var particles in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                main.useUnscaledTime = true;
            }

            _dirty = true;
        }

        /// <summary>Folds the still parts under <paramref name="root"/> into at most three draws.</summary>
        public void Bake(Transform root)
        {
            var baked = WorldBaker.Bake(root, Kit.Art);
            root.gameObject.AddComponent<StageBake>().Baked = baked;
        }

        /// <summary>Takes the scene down and frees its texture.</summary>
        public void Clear()
        {
            Release();
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
                Destroy(_root.gameObject);
                _root = null;
            }

            if (_slot >= 0) Slots[_slot] = false;
            _slot = -1;
            _camera = null;
            _key = null;
            Moves = null;
            Ticked = null;
            Shot = null;
            _sway = 0f;
            _easing = false;
        }

        // ---------- The camera ----------

        /// <summary>Puts the camera at <paramref name="eye"/> looking at <paramref name="aim"/>, both in the scene's own metres.</summary>
        public void Look(Vector3 eye, Vector3 aim, float fov)
        {
            _eye = _toEye = eye;
            _aim = _toAim = aim;
            _fov = _toFov = fov;
            _eyeSpeed = _aimSpeed = Vector3.zero;
            _fovSpeed = 0f;
            _easing = false;
            _dirty = true;
        }

        /// <summary>Eases the camera there instead (at once with Reduced motion).</summary>
        public void Ease(Vector3 eye, Vector3 aim, float fov)
        {
            if (Motion.Reduced)
            {
                Look(eye, aim, fov);
                return;
            }

            _toEye = eye;
            _toAim = aim;
            _toFov = fov;
            _easing = true;
        }

        /// <summary>Raised after every drawing, so words laid over the picture can follow it.</summary>
        public event Action Shot;

        /// <summary>Where a point of the scene lands on the picture as it was last drawn, in canvas units from the picture's middle.</summary>
        public Vector2 Place(Vector3 point)
        {
            if (_camera == null) return Vector2.zero;
            Aim();
            var v = _camera.WorldToViewportPoint(_root.TransformPoint(point));
            var size = Rect.rect.size;
            return new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
        }

        /// <summary>The scene changed: draw it again even when nothing is moving.</summary>
        public void Dirty() => _dirty = true;

        // ---------- Drawing ----------

        private void LateUpdate()
        {
            if (_root == null || !_image.canvas.isActiveAndEnabled) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool still = Motion.Reduced;
            if (_easing) StepCamera(dt);
            _due -= dt;
            if (!_dirty && (still || _due > 0f)) return;
            if (_image.canvasRenderer.GetInheritedAlpha() < 0.01f) return;
            if (_image.enabled && _image.canvasRenderer.cull) return; // scrolled out of its list
            Draw();
        }

        private void StepCamera(float dt)
        {
            const float time = 0.16f;
            _eye = Vector3.SmoothDamp(_eye, _toEye, ref _eyeSpeed, time, Mathf.Infinity, dt);
            _aim = Vector3.SmoothDamp(_aim, _toAim, ref _aimSpeed, time, Mathf.Infinity, dt);
            _fov = Mathf.SmoothDamp(_fov, _toFov, ref _fovSpeed, time, Mathf.Infinity, dt);
            _dirty = true;
            if ((_eye - _toEye).sqrMagnitude > 0.00001f || (_aim - _toAim).sqrMagnitude > 0.00001f) return;
            Look(_toEye, _toAim, _toFov);
        }

        private float _sway;

        private void Aim()
        {
            var size = Rect.rect.size;
            _camera.aspect = Mathf.Max(0.1f, size.x) / Mathf.Max(1f, size.y);
            _camera.fieldOfView = _fov;
            _camera.transform.localPosition = _eye + new Vector3(_sway, _sway * 0.18f, 0f);
            _camera.transform.localRotation = Quaternion.LookRotation(_aim - _camera.transform.localPosition, Vector3.up);
        }

        private float _drawnAt;

        /// <summary>Draws the picture now.</summary>
        public void Draw()
        {
            if (_root == null || !Fit()) return;
            float step = Mathf.Clamp(Time.unscaledTime - _drawnAt, 0f, 0.1f);
            _drawnAt = Time.unscaledTime;
            _due = FrameSeconds * 0.75f; // a little under, so a 60 Hz screen draws it every second frame
            _dirty = false;
            if (!Motion.Reduced) _clock += step;
            Ticked?.Invoke(Motion.Reduced ? 0f : step);
            Moves.Sample(_clock);
            _sway = Motion.Reduced ? 0f : Mathf.Sin(_clock * 0.42f) * Drift;
            Aim();
            Exclude();

            bool fog = RenderSettings.fog;
            var top = Shader.GetGlobalColor(AmbientTopId);
            var bottom = Shader.GetGlobalColor(AmbientBottomId);
            var rim = Shader.GetGlobalColor(RimId);
            var depth = Shader.GetGlobalVector(DepthId);
            RenderSettings.fog = false;
            Shader.SetGlobalColor(AmbientTopId, _mood.AmbientTop);
            Shader.SetGlobalColor(AmbientBottomId, _mood.AmbientBottom);
            Shader.SetGlobalColor(RimId, _mood.Rim);
            Shader.SetGlobalVector(DepthId, new Vector4(0f, 0f, 0f, _mood.Corner));
            _key.enabled = true;
            _camera.targetTexture = _texture;
            _camera.Render();
            _camera.targetTexture = null;
            _key.enabled = false;
            RenderSettings.fog = fog;
            Shader.SetGlobalColor(AmbientTopId, top);
            Shader.SetGlobalColor(AmbientBottomId, bottom);
            Shader.SetGlobalColor(RimId, rim);
            Shader.SetGlobalVector(DepthId, depth);
            _image.enabled = true;
            Drawn++;
            Shot?.Invoke();
        }

        /// <summary>Keeps the texture at the picture's own size in screen pixels.</summary>
        private bool Fit()
        {
            var canvas = _image.canvas;
            if (canvas == null) return false;
            var size = Rect.rect.size * canvas.rootCanvas.scaleFactor;
            if (size.x < 4f || size.y < 4f) return false;
            float shrink = Mathf.Min(1f, LongestSide / Mathf.Max(size.x, size.y));
            int width = Mathf.Max(8, Mathf.RoundToInt(size.x * shrink));
            int height = Mathf.Max(8, Mathf.RoundToInt(size.y * shrink));
            if (_texture != null && Mathf.Abs(_texture.width - width) < 3 && Mathf.Abs(_texture.height - height) < 3) return true;
            Release();
            _texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = "Stage " + name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 4,
                useMipMap = false,
            };
            _texture.Create();
            _image.texture = _texture;
            return true;
        }

        private void Release()
        {
            if (_image != null)
            {
                _image.texture = null;
                _image.enabled = false;
            }

            if (_texture == null) return;
            _texture.Release();
            Destroy(_texture);
            _texture = null;
        }

        /// <summary>The world's sun does not shine on the stage. Lamps are too far off to matter, so only suns are asked.</summary>
        private void Exclude()
        {
            if (Time.unscaledTime - _checked < 3f) return;
            _checked = Time.unscaledTime;
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional && !light.transform.IsChildOf(_root)) light.cullingMask &= ~(1 << Layer);
            }
        }

        private void OnEnable()
        {
            if (_root != null) _root.gameObject.SetActive(true);
            _dirty = true;
        }

        private void OnDisable()
        {
            Release();
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnDestroy() => Clear();
    }

    /// <summary>Frees a scene's baked meshes with the scene.</summary>
    internal sealed class StageBake : MonoBehaviour
    {
        internal WorldBaker.Baked Baked;

        private void OnDestroy() => Baked?.Release();
    }
}
