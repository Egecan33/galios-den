using GaliosDen.Game.Platform;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// The last pass over the 3D picture, on High only: bloom from bright
    /// things, the place's grade, a soft vignette, and for a moment at a time
    /// two blurs, a smear along a heavy blow and a soft picture outside a
    /// scene's focus. Everything but the bloom's small copies happens in one
    /// draw. It works on the camera's picture, before the interface is drawn,
    /// so no word is ever softened; the senses' screen pass
    /// (<see cref="Challenges.SenseScreenPass"/>) comes after both and only
    /// for an heir who has one.
    /// <para>
    /// Hits and scenes call the statics; on Standard, with Reduced motion or
    /// with <c>?gfx=noblur</c> they do nothing. Whoever calls <see cref="Smear"/>
    /// does it on a blow that has landed, never while a cue is still to be read.
    /// </para>
    /// </summary>
    public sealed class SceneGrade : MonoBehaviour
    {
        /// <summary>The longest smear, as a share of the picture's height, and the longest it may last.</summary>
        public const float MaxSmear = 0.06f, MaxSmearSeconds = 0.22f;

        private const int Levels = 5;
        private const int BrightPass = 0, DownPass = 1, UpPass = 2, SoftPass = 3, FinalPass = 4;

        private static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");
        private static readonly int SoftTexId = Shader.PropertyToID("_SoftTex");
        private static readonly int StepId = Shader.PropertyToID("_Step");
        private static readonly int DarksId = Shader.PropertyToID("_Darks");
        private static readonly int LightsId = Shader.PropertyToID("_Lights");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int SmearId = Shader.PropertyToID("_Smear");
        private static readonly int FocusId = Shader.PropertyToID("_Focus");
        private static readonly int FocusShapeId = Shader.PropertyToID("_FocusShape");

        private static Material _material;
        private static bool _looked;

        private static Vector2 _smear;
        private static float _rush;
        private static Vector3 _rushAt;
        private static float _smearLeft, _smearSeconds;
        private static Vector3 _focusAt;
        private static float _focusRadius, _focusAmount, _focusTarget, _focusSpeed;
        private static Grade? _scene;
        private static float _sceneAmount, _sceneTarget, _sceneSpeed;
        private static Grade _sceneShown;

        private readonly RenderTexture[] _small = new RenderTexture[Levels];
        private Camera _camera;

        /// <summary>True while a pass is on a camera: on High with the shader there.</summary>
        public static bool Active { get; private set; }

        /// <summary>Set with the Reduced motion switch: no blur of any kind.</summary>
        public static bool Calm { get; set; }

        /// <summary>How much of a smear is on the picture now, 0 to 1.</summary>
        public static float SmearNow => _smearSeconds <= 0f ? 0f : Mathf.Clamp01(_smearLeft / _smearSeconds);

        /// <summary>How far the picture outside the focus is softened now, 0 to 1.</summary>
        public static float FocusNow => _focusAmount;

        private static bool Blurs => !Calm && !GfxSwitches.On(GfxSwitch.NoBlur);

        /// <summary>
        /// A short smear along a blow: the picture is drawn out along
        /// <paramref name="along"/> (x right, y up on the screen; its length is
        /// the strength, 1 the most) and comes back within
        /// <paramref name="seconds"/>.
        /// </summary>
        public static void Smear(Vector2 along, float seconds = 0.14f)
        {
            if (!Blurs || along.sqrMagnitude < 1e-4f) return;
            _smear = Vector2.ClampMagnitude(along, 1f) * MaxSmear;
            _rush = 0f;
            _smearSeconds = _smearLeft = Mathf.Clamp(seconds, 0f, MaxSmearSeconds);
        }

        /// <summary>The same, out from a point in the world: a slam, a boss's last fall.</summary>
        public static void Burst(Vector3 at, float strength = 1f, float seconds = 0.18f)
        {
            if (!Blurs || strength <= 0f) return;
            _smear = Vector2.zero;
            _rush = Mathf.Clamp01(strength) * MaxSmear * 2f;
            _rushAt = at;
            _smearSeconds = _smearLeft = Mathf.Clamp(seconds, 0f, MaxSmearSeconds);
        }

        /// <summary>A heavy blow that landed at a point, by how hard it was (0 to 1): what a hit effect's event calls.</summary>
        public static void Blow(Vector3 at, float power) => Burst(at, Mathf.Clamp01(power) * 0.8f, 0.1f + 0.08f * Mathf.Clamp01(power));

        /// <summary>
        /// Pulls a scene's focus to a point of the world: what lies further than
        /// <paramref name="radius"/> metres from it on the picture goes soft, up to
        /// <paramref name="amount"/> (0 to 1), over <paramref name="seconds"/>.
        /// On Standard the haze closes in a little instead.
        /// </summary>
        public static void Focus(Vector3 at, float radius, float amount, float seconds)
        {
            _focusAt = at;
            _focusRadius = Mathf.Max(0.1f, radius);
            _focusTarget = Mathf.Clamp01(amount);
            _focusSpeed = seconds <= 0f ? 1000f : 1f / seconds;
        }

        public static void ClearFocus(float seconds) => Focus(_focusAt, _focusRadius, 0f, seconds);

        /// <summary>A scene's own finish over the place's, eased in; null eases back to the place's.</summary>
        public static void Scene(Grade? grade, float seconds)
        {
            if (grade.HasValue) _scene = grade.Value.OrPlain;
            _sceneTarget = grade.HasValue ? 1f : 0f;
            _sceneSpeed = seconds <= 0f ? 1000f : 1f / seconds;
        }

        /// <summary>Forgets every blur and scene (a run ends, a test starts).</summary>
        public static void Clear()
        {
            _smearLeft = _focusAmount = _focusTarget = _sceneAmount = _sceneTarget = 0f;
            _scene = null;
        }

        /// <summary>Moves the blurs and the scene's grade on by one frame; the atmosphere calls it on every level.</summary>
        public static void Tick(float seconds)
        {
            _smearLeft = Mathf.Max(0f, _smearLeft - seconds);
            _focusAmount = Mathf.MoveTowards(_focusAmount, _focusTarget, _focusSpeed * seconds);
            _sceneAmount = Mathf.MoveTowards(_sceneAmount, _sceneTarget, _sceneSpeed * seconds);
            if (_scene.HasValue) _sceneShown = _scene.Value;
            if (_sceneAmount <= 0f && _sceneTarget <= 0f) _scene = null;
        }

        private static Material Material
        {
            get
            {
                if (_material != null || _looked) return _material;
                _looked = true;
                var shader = Resources.Load<Shader>("GaliosDenGrade");
                if (shader == null || !shader.isSupported) return null;
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                return _material;
            }
        }

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            Active = Material != null;
        }

        private void OnDisable() => Active = false;

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            var material = Material;
            // A camera that clears to nothing draws a cut-out: shade and vignette would fill the empty part.
            bool cutOut = _camera.clearFlags == CameraClearFlags.SolidColor && _camera.backgroundColor.a <= 0f;
            if (material == null || cutOut)
            {
                Graphics.Blit(source, destination);
                return;
            }

            var grade = WorldAtmosphere.Current.Shown.Grade.OrPlain;
            if (_sceneAmount > 0f) grade = Grade.Lerp(grade, _sceneShown, Mathf.SmoothStep(0f, 1f, _sceneAmount));
            if (GfxSwitches.On(GfxSwitch.NoGrade))
            {
                float bloomOnly = grade.Bloom;
                grade = Grade.Plain;
                grade.Bloom = bloomOnly;
                grade.Vignette = 0f;
            }

            source.filterMode = FilterMode.Bilinear;
            source.wrapMode = TextureWrapMode.Clamp;
            bool blooms = grade.Bloom > 0.001f && !GfxSwitches.On(GfxSwitch.NoBloom);
            var bloom = blooms ? Bloom(source, material) : null;
            bool focused = _focusAmount > 0.01f && Blurs;
            var soft = focused ? Soft(source, material) : null;

            float aspect = source.width / (float)Mathf.Max(1, source.height);
            float smear = Blurs ? SmearNow : 0f;
            smear *= smear;
            var middle = new Vector2(0.5f, 0.5f);
            if (_rush > 0f && smear > 0f) middle = OnPicture(_rushAt);
            material.SetTexture(BloomTexId, bloom != null ? bloom : (Texture)Texture2D.blackTexture);
            material.SetTexture(SoftTexId, soft != null ? soft : (Texture)Texture2D.blackTexture);
            material.SetColor(DarksId, grade.Darks);
            material.SetColor(LightsId, grade.Lights);
            material.SetVector(ShapeId, new Vector4(grade.Saturation, grade.Contrast, blooms ? grade.Bloom : 0f, grade.Vignette));
            material.SetVector(SmearId, new Vector4(_smear.x * smear / aspect, _smear.y * smear, _rush * smear, aspect));
            if (focused)
            {
                var at = OnPicture(_focusAt);
                // The focus is as wide on the picture as so many metres are at that distance.
                float distance = Mathf.Max(0.5f, Vector3.Dot(_focusAt - _camera.transform.position, _camera.transform.forward));
                float half = _focusRadius / (distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f);
                material.SetVector(FocusId, new Vector4(at.x, at.y, half, _focusAmount));
            }
            else
            {
                material.SetVector(FocusId, new Vector4(0.5f, 0.5f, 1f, 0f));
            }

            material.SetVector(FocusShapeId, new Vector4(middle.x, middle.y, 0f, 0f));
            Graphics.Blit(source, destination, material, FinalPass);
            if (bloom != null) RenderTexture.ReleaseTemporary(bloom);
            if (soft != null) RenderTexture.ReleaseTemporary(soft);
        }

        private Vector2 OnPicture(Vector3 at)
        {
            var p = _camera.WorldToViewportPoint(at);
            return p.z > 0f ? new Vector2(p.x, p.y) : new Vector2(0.5f, 0.5f);
        }

        /// <summary>Bright things only, in ever smaller copies, then back up, each step adding its own width of glow.</summary>
        private RenderTexture Bloom(RenderTexture source, Material material)
        {
            // Sized by rows, so the glow is as wide on every screen.
            int rows = Mathf.Clamp(source.height / 2, 64, 540);
            int columns = Mathf.Max(1, Mathf.RoundToInt(rows * (source.width / (float)source.height)));
            int made = 0;
            for (int i = 0; i < Levels && rows >= 8 && columns >= 8; i++, rows /= 2, columns /= 2)
            {
                var next = Small(columns, rows);
                var from = i == 0 ? source : _small[i - 1];
                material.SetVector(StepId, new Vector4(1f / from.width, 1f / from.height, 0f, 0f));
                Graphics.Blit(from, next, material, i == 0 ? BrightPass : DownPass);
                _small[i] = next;
                made++;
            }

            for (int i = made - 1; i > 0; i--)
            {
                material.SetVector(StepId, new Vector4(1f / _small[i].width, 1f / _small[i].height, 0f, 0f));
                Graphics.Blit(_small[i], _small[i - 1], material, UpPass);
                RenderTexture.ReleaseTemporary(_small[i]);
                _small[i] = null;
            }

            var result = _small[0];
            _small[0] = null;
            return result;
        }

        /// <summary>The whole picture gone soft, for what lies outside a scene's focus.</summary>
        private static RenderTexture Soft(RenderTexture source, Material material)
        {
            int rows = Mathf.Clamp(source.height / 4, 64, 300);
            int columns = Mathf.Max(1, Mathf.RoundToInt(rows * (source.width / (float)source.height)));
            var small = Small(columns, rows);
            material.SetVector(StepId, new Vector4(1f / source.width, 1f / source.height, 0f, 0f));
            Graphics.Blit(source, small, material, DownPass);
            var across = Small(columns, rows);
            material.SetVector(StepId, new Vector4(1.4f / columns, 0f, 0f, 0f));
            Graphics.Blit(small, across, material, SoftPass);
            material.SetVector(StepId, new Vector4(0f, 1.4f / rows, 0f, 0f));
            Graphics.Blit(across, small, material, SoftPass);
            RenderTexture.ReleaseTemporary(across);
            return small;
        }

        private static RenderTexture Small(int columns, int rows)
        {
            var t = RenderTexture.GetTemporary(columns, rows, 0, RenderTextureFormat.ARGB32);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
