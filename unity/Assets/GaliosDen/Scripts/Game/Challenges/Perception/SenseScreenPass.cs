using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Topsy-Turvy on the input side. The finished picture is shown turned
    /// half round, so whatever reads a pointer turns it back first and a tap
    /// lands on what the player sees under the finger. Swipes come out right
    /// by themselves, because both of their ends are turned.
    /// </summary>
    public static class ScreenTurn
    {
        /// <summary>True while the picture on screen is the turned one.</summary>
        public static bool On
        {
            get
            {
                var pass = SenseScreenPass.Drawing;
                return pass != null && pass.Upturned;
            }
        }

        /// <summary>Where a pointer at <paramref name="screen"/> lies on the picture as the game drew it.</summary>
        public static Vector2 Point(Vector2 screen) => On ? Turned(screen, Screen.width, Screen.height) : screen;

        /// <summary>A screen point turned half round on a screen of the given size.</summary>
        public static Vector2 Turned(Vector2 screen, float width, float height) => new Vector2(width - screen.x, height - screen.y);
    }

    /// <summary>
    /// The heir's eyes over everything, interface included. The canvases are
    /// overlays and are drawn after every camera, so a camera pass cannot
    /// reach them. This waits for the end of the frame instead, copies the
    /// finished picture and draws it back to the screen through one material:
    /// grey for Colorblind, a Gaussian blur for Nearsighted (two small passes
    /// on a reduced copy first), dark edges for Night-Blind and half a turn
    /// for Topsy-Turvy.
    /// <para>
    /// With nothing set the component is disabled: no coroutine runs and no
    /// texture is held. <see cref="HeirSenses"/> drives it.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SenseScreenPass : MonoBehaviour
    {
        /// <summary>
        /// The blur is worked out on a copy this many rows tall, so it covers the
        /// same share of the screen on every device: about 3 pixels of spread on
        /// a 1080 x 1920 picture. Fewer rows is a stronger blur.
        /// </summary>
        public const int BlurRows = 1100;

        /// <summary>How dark the screen's corners get for a Night-Blind heir.</summary>
        public const float MaxDark = 0.78f;

        private const int BlurPass = 0;
        private const int FinalPass = 1;
        private const int MarkPass = 2;
        private const int ProbePass = 3;
        private const int MeasureTries = 3;

        private static readonly int BlurTexId = Shader.PropertyToID("_BlurTex");
        private static readonly int StepId = Shader.PropertyToID("_Step");
        private static readonly int SenseId = Shader.PropertyToID("_Sense");
        private static readonly int TurnId = Shader.PropertyToID("_Turn");
        private static readonly int MarkId = Shader.PropertyToID("_Mark");
        private static readonly List<SenseScreenPass> Live = new List<SenseScreenPass>();

        // Which way up the platform hands the screen copy over. Measured once, on the first frame that needs it.
        private static bool? _measuredUpsideDown;
        private static int _measureTries;
        private static int _unseen;
        private static bool _screenUnreadable;

        private Material _material;
        private Camera _camera;
        private bool _looked;
        private RenderTexture _capture;
        private Coroutine _loop;
        private float _grey, _blur, _dark, _turn;
        private int _frames;

        /// <summary>
        /// Set to say outright whether the screen copy arrives upside down;
        /// null (the default) measures it. Only for a platform where the
        /// measurement turns out wrong; with it set nothing is measured and
        /// the pass never gives up on the screen.
        /// </summary>
        public static bool? CaptureUpsideDown { get; set; }

        /// <summary>True when the screen could not be read back here and the pass has stood down for good.</summary>
        public static bool ScreenUnreadable => _screenUnreadable;

        /// <summary>Raised at the end of each frame once the pass has drawn the screen, for what must stay on top of it (the <c>?gfx=info</c> line).</summary>
        public static event System.Action Drawn;

        /// <summary>The pass that draws this frame, or null when no sense needs one.</summary>
        public static SenseScreenPass Drawing => Live.Count > 0 ? Live[0] : null;

        /// <summary>
        /// False when the shader is missing or unsupported, or when the screen
        /// turned out not to be readable here; the camera pass stands in then,
        /// for the world only.
        /// </summary>
        public bool Available => !_screenUnreadable && !GaliosDen.Game.Platform.GfxSwitches.On(GaliosDen.Game.Platform.GfxSwitch.NoPost) && Material != null;

        /// <summary>Colorblind, 0 to 1: how much of the colour is taken out.</summary>
        public float Grey => _grey;

        /// <summary>Nearsighted, 0 to 1.</summary>
        public float Blur => _blur;

        /// <summary>Night-Blind, 0 to 1.</summary>
        public float Dark => _dark;

        /// <summary>Topsy-Turvy, 0 to 1: how far round the picture is, 1 being upside down.</summary>
        public float Turn => _turn;

        /// <summary>True once the picture is more upside down than not; pointers turn with it from here.</summary>
        public bool Upturned => _turn >= 0.5f;

        /// <summary>True while the screen copy is held. Never when no sense is set.</summary>
        public bool HoldsTexture => _capture != null;

        /// <summary>How many frames this pass has drawn.</summary>
        public int Frames => _frames;

        private bool Any => _grey > 0f || _blur > 0f || _dark > 0f || _turn > 0f;

        private Material Material
        {
            get
            {
                if (_material != null || _looked) return _material;
                _looked = true;
                var shader = Resources.Load<Shader>("GaliosDenSenses");
                if (shader == null || !shader.isSupported) return null;
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                return _material;
            }
        }

        /// <summary>Each sense by strength, 0 to 1. With all four at zero the pass switches itself off.</summary>
        public void Configure(float colorblind, float nearsighted, float nightBlind, float upturned)
        {
            _grey = Mathf.Clamp01(colorblind);
            _blur = Mathf.Clamp01(nearsighted);
            _dark = Mathf.Clamp01(nightBlind);
            _turn = Mathf.Clamp01(upturned);
            bool on = Any && Available;
            if (enabled != on) enabled = on;
        }

        /// <summary>
        /// Draws <paramref name="source"/> as the heir sees it into
        /// <paramref name="destination"/> (null is the screen). The game does
        /// this itself each frame; captures and tests can run it on a texture.
        /// </summary>
        public void Render(Texture source, RenderTexture destination, bool sourceUpsideDown)
        {
            var material = Material;
            if (material == null || source == null) return;
            int width = source.width;
            int height = source.height;
            if (width <= 0 || height <= 0) return;

            RenderTexture soft = null;
            if (_blur > 0.001f)
            {
                int rows = Mathf.Min(height, BlurRows);
                int columns = Mathf.Max(1, Mathf.RoundToInt((float)width * rows / height));
                float spread = _blur * rows / BlurRows;
                var across = RenderTexture.GetTemporary(columns, rows, 0, RenderTextureFormat.ARGB32);
                soft = RenderTexture.GetTemporary(columns, rows, 0, RenderTextureFormat.ARGB32);
                across.filterMode = FilterMode.Bilinear;
                across.wrapMode = TextureWrapMode.Clamp;
                soft.filterMode = FilterMode.Bilinear;
                soft.wrapMode = TextureWrapMode.Clamp;
                material.SetVector(StepId, new Vector4(spread / columns, 0f, 0f, 0f));
                Graphics.Blit(source, across, material, BlurPass);
                material.SetVector(StepId, new Vector4(0f, spread / rows, 0f, 0f));
                Graphics.Blit(across, soft, material, BlurPass);
                RenderTexture.ReleaseTemporary(across);
                material.SetTexture(BlurTexId, soft);
            }

            // The blur comes in quickly and then widens, so the ease reads as going out of focus.
            float mix = Mathf.Clamp01(_blur * 2.5f);
            float turn = Mathf.SmoothStep(0f, 1f, _turn);
            float cos = turn >= 1f ? -1f : Mathf.Cos(turn * Mathf.PI);
            float sin = turn >= 1f ? 0f : Mathf.Sin(turn * Mathf.PI);
            material.SetVector(SenseId, new Vector4(_grey, mix, _dark * MaxDark, sourceUpsideDown ? 1f : 0f));
            material.SetVector(TurnId, new Vector4(cos, sin, (float)width / height, Sides(width, height)));
            Graphics.Blit(source, destination, material, FinalPass);

            if (soft != null)
            {
                material.SetTexture(BlurTexId, null);
                RenderTexture.ReleaseTemporary(soft);
            }
        }

        /// <summary>How much wider a picture is than the column the interface keeps to; 1 on a phone, however tall.</summary>
        public static float Sides(float width, float height) => height > 0f ? Mathf.Max(1f, width / height / UI.SafeArea.ColumnAspect) : 1f;

        /// <summary>
        /// Puts the senses on a picture that was drawn off screen (the
        /// gallery's captures), in place. Does nothing when no sense is on.
        /// </summary>
        public static void Stamp(RenderTexture picture)
        {
            var pass = Drawing;
            if (pass == null || picture == null) return;
            var copy = RenderTexture.GetTemporary(picture.width, picture.height, 0, RenderTextureFormat.ARGB32);
            copy.filterMode = FilterMode.Bilinear;
            copy.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(picture, copy);
            pass.Render(copy, picture, false);
            RenderTexture.ReleaseTemporary(copy);
        }

        private void Awake()
        {
            // Added with nothing set: stay off until a sense asks for the pass.
            if (!Any) enabled = false;
        }

        private void OnEnable()
        {
            if (!Live.Contains(this)) Live.Add(this);
            if (_loop == null) _loop = StartCoroutine(Loop());
        }

        private void OnDisable()
        {
            Live.Remove(this);
            if (_loop != null) StopCoroutine(_loop);
            _loop = null;
            Release();
        }

        private void OnDestroy()
        {
            Release();
            if (_material != null) Destroy(_material);
        }

        private void Release()
        {
            if (_capture == null) return;
            _capture.Release();
            Destroy(_capture);
            _capture = null;
        }

        private IEnumerator Loop()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return endOfFrame;

                // One pass a frame, whoever asks: a second camera with senses of its own does not draw twice.
                if (Drawing == this)
                {
                    DrawScreen();
                    Drawn?.Invoke();
                }
            }
        }

        private void DrawScreen()
        {
            var material = Material;
            int width = Screen.width;
            int height = Screen.height;
            if (material == null || width < 16 || height < 16) return;

            // A camera that draws into a texture is not on the screen (the gallery's captures); whoever owns that texture stamps it.
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera != null && _camera.targetTexture != null) return;
            if (_capture == null || _capture.width != width || _capture.height != height)
            {
                Release();
                _capture = new RenderTexture(width, height, 0)
                {
                    name = "SenseCapture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                _capture.Create();
            }

            ScreenCapture.CaptureScreenshotIntoRenderTexture(_capture);
            if (!UpsideDown(material, width, height, out bool upsideDown))
            {
                // The copy is not to be trusted this frame: leave the screen as the game drew it. After a few such
                // frames the pass stands down and the senses fall back to the camera's pass.
                if (_screenUnreadable) enabled = false;
                return;
            }

            Render(_capture, null, upsideDown);
            _frames++;
        }

        /// <summary>Says which way up the copy is. False when this frame's copy should not be drawn at all.</summary>
        private bool UpsideDown(Material material, int width, int height, out bool upsideDown)
        {
            upsideDown = SystemInfo.graphicsUVStartsAtTop;
            if (CaptureUpsideDown.HasValue)
            {
                upsideDown = CaptureUpsideDown.Value;
                return true;
            }

            if (!_measuredUpsideDown.HasValue && _measureTries < MeasureTries)
            {
                _measureTries++;
                _measuredUpsideDown = Measure(material, width, height, out bool seen);
                if (!seen)
                {
                    // A mark that never shows up in the copy means the copy is not of this screen (or nothing reaches
                    // the screen from here). Drawing it back would blank the game, so after a few tries the pass gives
                    // up for good.
                    _unseen++;
                    if (_unseen >= MeasureTries) _screenUnreadable = true;
                    return false;
                }
            }

            if (_measuredUpsideDown.HasValue) upsideDown = _measuredUpsideDown.Value;
            return !_screenUnreadable;
        }

        /// <summary>
        /// Platforms disagree on which way up the screen copy arrives (and the
        /// editor's Game view is not the player's back buffer), so ask the
        /// screen itself: mark the corner where the final pass will draw uv
        /// zero, copy again and see where the mark landed. The frame's own
        /// copy was taken before the mark and is drawn over it straight after.
        /// <paramref name="seen"/> is false when the mark is in neither corner.
        /// </summary>
        private static bool? Measure(Material material, int width, int height, out bool seen)
        {
            var screen = RenderTexture.active;
            material.SetVector(MarkId, new Vector4(8f / width, 8f / height, 0f, 0f));
            Graphics.Blit(Texture2D.whiteTexture, (RenderTexture)null, material, MarkPass);

            var marked = RenderTexture.GetTemporary(width, height, 0);
            marked.filterMode = FilterMode.Point;
            ScreenCapture.CaptureScreenshotIntoRenderTexture(marked);
            var probe = RenderTexture.GetTemporary(1, 1, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(marked, probe, material, ProbePass);
            RenderTexture.ReleaseTemporary(marked);

            var reader = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            RenderTexture.active = probe;
            reader.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            RenderTexture.active = screen;
            RenderTexture.ReleaseTemporary(probe);
            Color found = reader.GetPixel(0, 0);
            Destroy(reader);

            bool below = found.r > 0.5f;
            bool above = found.g > 0.5f;
            seen = below || above;
            if (below == above) return null;
            return above;
        }
    }
}
