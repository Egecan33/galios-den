using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GaliosDen.Game.Challenges;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Puts the <c>?gfx=</c> switches into force (see <see cref="GfxSwitches"/>):
    /// settings once at start, then a sweep twice a second for what the game
    /// makes later (lights, materials, the fog its atmosphere sets). With
    /// <c>info</c> it draws a plain line of graphics facts over the top of the
    /// screen after everything else, the senses' screen pass included, so no
    /// sense ever blurs or turns it. Nothing here touches the save.
    /// </summary>
    public sealed class GfxDiagnostics : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string GaliosDen_GfxInfo();
#endif

        private const float SweepSeconds = 0.5f;

        /// <summary>
        /// Per-pixel lights per object. The Hall alone has eight besides the moon; with a limit of four Unity
        /// picked four by brightness and distance every frame and lit the rest per vertex, so a flickering
        /// torch could swap which lights an object got from one frame to the next and pop its shading.
        /// </summary>
        public const int PixelLights = 8;

        /// <summary>The limit before, kept for <c>oldlights</c> and <c>oldgfx</c>.</summary>
        public const int OldPixelLights = 4;

        /// <summary>The near plane under <c>near</c>: three times the default 0.1 m, so three times the depth precision.</summary>
        public const float NearPlane = 0.3f;

        private static readonly int UnlitId = Shader.PropertyToID("_GD_Unlit");

        private static GfxDiagnostics _live;
        private string _photos;

        private float _nextSweep;
        private string _stamp;
        private string _page = string.Empty;
        private float _nextPage;
        private Font _font;
        private Material _textMaterial;
        private Material _boxMaterial;
        private readonly List<string> _lines = new List<string>();
        private string _counts = "counting lights and materials";

        /// <summary>
        /// Applies <paramref name="switches"/> for this session; none resets
        /// to the plain game (tests start every scene from here).
        /// </summary>
        public static void Apply(GfxSwitch switches)
        {
            GfxSwitches.Current = switches;
            if (_live != null)
            {
                if (Application.isPlaying) Destroy(_live.gameObject);
                else DestroyImmediate(_live.gameObject);
            }

            _live = null;
            // Set both ways, so a test that ends with None leaves the default picture.
            Art.FaceSeparation.Enabled = !GfxSwitches.On(GfxSwitch.OldGfx);
            QualitySettings.pixelLightCount = GfxSwitches.On(GfxSwitch.OldGfx) || GfxSwitches.On(GfxSwitch.OldLights) ? OldPixelLights : PixelLights;
            Shader.SetGlobalFloat(UnlitId, GfxSwitches.On(GfxSwitch.Unlit) ? 1f : 0f);
            if (switches == GfxSwitch.None) return;

            if (GfxSwitches.On(GfxSwitch.NoAntiAliasing)) QualitySettings.antiAliasing = 0;
            if (GfxSwitches.On(GfxSwitch.NoAdd)) QualitySettings.pixelLightCount = 0;
            if (GfxSwitches.On(GfxSwitch.NoFog)) RenderSettings.fog = false;
            Debug.Log("Galio's Den: graphics switches " + GfxSwitches.Describe(switches));

            var go = new GameObject("GfxDiagnostics");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _live = go.AddComponent<GfxDiagnostics>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SenseScreenPass.Drawn += DrawInfo;
            StartCoroutine(EndOfFrame());
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SenseScreenPass.Drawn -= DrawInfo;
        }

        private void OnDestroy()
        {
            if (_textMaterial != null) Destroy(_textMaterial);
            if (_boxMaterial != null) Destroy(_boxMaterial);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _nextSweep = 0f;

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextSweep) return;
            _nextSweep = Time.unscaledTime + SweepSeconds;
            Sweep();
        }

        /// <summary>Switches the suspects off again on whatever was made since the last sweep.</summary>
        private void Sweep()
        {
            if (GfxSwitches.On(GfxSwitch.NoFog)) RenderSettings.fog = false;
            if (GfxSwitches.On(GfxSwitch.NoAntiAliasing) && QualitySettings.antiAliasing != 0) QualitySettings.antiAliasing = 0;

            if (GfxSwitches.On(GfxSwitch.NoAdd))
            {
                QualitySettings.pixelLightCount = 0;
                var lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Light main = RenderSettings.sun;
                if (main == null)
                {
                    foreach (var light in lights)
                    {
                        if (light.type == LightType.Directional && light.isActiveAndEnabled && (main == null || light.intensity > main.intensity)) main = light;
                    }
                }

                // The main directional light is drawn in the base pass; every other light goes per vertex, never through ForwardAdd.
                foreach (var light in lights)
                {
                    if (light != main && light.renderMode != LightRenderMode.ForceVertex) light.renderMode = LightRenderMode.ForceVertex;
                }
            }

            if (GfxSwitches.On(GfxSwitch.NoInstancing))
            {
                foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material != null && material.enableInstancing) material.enableInstancing = false;
                    }
                }
            }

            if (GfxSwitches.On(GfxSwitch.Near))
            {
                foreach (var camera in Camera.allCameras)
                {
                    if (camera.targetTexture == null && camera.nearClipPlane < NearPlane) camera.nearClipPlane = NearPlane;
                }
            }

            if (GfxSwitches.On(GfxSwitch.NoDust))
            {
                foreach (var particles in FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (particles.enabled) particles.enabled = false;
                }
            }

            if (!GfxSwitches.On(GfxSwitch.Info)) return;
            Count();
            // The photographer's figures go to the console, a line whenever they change, so a run can be measured from outside.
            var p = UI.CodexPhotos.Existing;
            if (p == null) return;
            string photos = "taken " + p.Taken + ", waiting " + p.Pending + ", cells " + p.CellsInUse + ", memory " + (p.Bytes / 1048576f).ToString("0.0") + " MB, worst frame "
                + p.WorstMs.ToString("0.0") + " ms (" + p.WorstKind + (p.WorstBuilt ? " built" : " drawn") + "), all " + p.TotalMs.ToString("0") + " ms" + (UI.CodexPhotos.Busy != null && UI.CodexPhotos.Busy() ? ", resting" : string.Empty);
            if (photos == _photos) return;
            _photos = photos;
            Debug.Log("[Photos] " + photos);
        }

        /// <summary>
        /// What the info line reports so the switches can be checked on the device: the lights that may
        /// still be drawn per pixel (a ForwardAdd pass each, beyond the main light) and the materials in
        /// use with instancing on. noadd should leave 0 per-pixel extras, noinst 0 instanced materials.
        /// </summary>
        private void Count()
        {
            int lights = 0, extras = 0;
            Light main = RenderSettings.sun;
            foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!light.isActiveAndEnabled) continue;
                lights++;
                if (main == null && light.type == LightType.Directional) main = light;
                // An Important light is always per pixel; an Auto one only while the quality level allows pixel lights.
                bool perPixel = light.renderMode == LightRenderMode.ForcePixel
                    || (light.renderMode == LightRenderMode.Auto && QualitySettings.pixelLightCount > 0);
                if (light != main && perPixel) extras++;
            }

            var seen = new HashSet<Material>();
            int instanced = 0;
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !seen.Add(material)) continue;
                    if (material.enableInstancing) instanced++;
                }
            }

            _counts = "lights " + lights + ", per-pixel extras " + extras
                + " (pixel light limit " + QualitySettings.pixelLightCount + ") | materials " + seen.Count + ", instanced " + instanced;
        }

        private IEnumerator EndOfFrame()
        {
            var wait = new WaitForEndOfFrame();
            while (true)
            {
                yield return wait;

                // When a sense pass draws this frame it raises Drawn afterwards; drawing here too would leave a turned or blurred copy under it.
                if (SenseScreenPass.Drawing == null) DrawInfo();
            }
        }

        // ---------- The info line ----------

        /// <summary>The page's facts about its WebGL context, as "key=value;..." text; empty off the web.</summary>
        private static string PageInfo()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return GaliosDen_GfxInfo() ?? string.Empty;
#else
            return string.Empty;
#endif
        }

        /// <summary>The build's commit and date, written by the build; "editor" when run from the project.</summary>
        private static string Stamp()
        {
            var text = Resources.Load<TextAsset>("BuildStamp");
            return text != null ? text.text.Trim() : "editor " + Application.version;
        }

        private static string Value(string page, string key)
        {
            foreach (var part in page.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && part.Substring(0, eq) == key) return part.Substring(eq + 1);
            }

            return "?";
        }

        /// <summary>The lines of facts, wrapped later to the screen's width.</summary>
        private string Text()
        {
            if (_stamp == null) _stamp = Stamp();
            if (Time.unscaledTime >= _nextPage)
            {
                _nextPage = Time.unscaledTime + 1f;
                _page = PageInfo();
            }

            return _stamp + " | " + SystemInfo.graphicsDeviceName
                + "\n" + SystemInfo.graphicsDeviceVersion + Renderer()
                + "\n" + Screen.width + "x" + Screen.height + "px | dpr " + Value(_page, "dpr") + " backing " + Value(_page, "backing")
                // The page's own context never has MSAA (Unity asks for none and draws the scene into its own
                // multisampled target); the samples really in use are on the canvas line below.
                + " | MSAA asked " + QualitySettings.antiAliasing
                + "\nprec v " + Value(_page, "vprec") + " | f " + Value(_page, "fprec")
                + "\ndepth screen " + Value(_page, "screenbits") + " | scene " + (QualitySettings.antiAliasing > 1 ? "offscreen " : "screen ") + Value(_page, "targetbits")
                + " | shadows " + (QualitySettings.shadows == ShadowQuality.Disable ? "off" : "on")
                + "\ncanvas " + Value(_page, "canvas") + " size " + Value(_page, "size") + " | " + Value(_page, "fps") + " fps"
                + " | MSAA samples " + SceneAntialias.SamplesSeen + ", smoothing " + (SceneAntialias.FxaaOn ? "on" : "off")
                + " | gfx " + GfxSwitches.Describe(GfxSwitches.Current)
                + "\n" + _counts;
        }

        /// <summary>The GPU as the browser names it, when that says more than Unity's device name.</summary>
        private string Renderer()
        {
            string renderer = Value(_page, "renderer");
            return renderer == "?" || renderer == SystemInfo.graphicsDeviceName ? string.Empty : " | " + renderer;
        }

        private bool Ready()
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) return false;
            if (_textMaterial == null)
            {
                // The interface's own shader: alpha from the font texture, colour from the vertices.
                var ui = UnityEngine.UI.Graphic.defaultGraphicMaterial;
                if (ui == null) return false;
                _textMaterial = new Material(ui) { hideFlags = HideFlags.HideAndDontSave };
                _textMaterial.SetVector("_TextureSampleAdd", new Vector4(1f, 1f, 1f, 0f));
                _boxMaterial = new Material(ui) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };
                _boxMaterial.SetVector("_TextureSampleAdd", Vector4.zero);
            }

            return _font.material != null;
        }

        /// <summary>Draws the info line straight to the screen: after the senses' pass when one draws, else at the end of the frame.</summary>
        private void DrawInfo()
        {
            if (!GfxSwitches.On(GfxSwitch.Info) || this == null) return;
            int width = Screen.width, height = Screen.height;
            if (width < 16 || height < 16) return;
            int size = Mathf.Clamp(Mathf.RoundToInt(width / 30f), 12, 40);
            string text = Text();
            if (!Ready()) return;
            _font.RequestCharactersInTexture(text, size);
            _textMaterial.mainTexture = _font.material.mainTexture;
            if (_textMaterial.mainTexture == null) return;

            Wrap(text, size, width - size);
            float lineHeight = size * 1.25f;
            float top = height - Mathf.Max(0f, height - Screen.safeArea.yMax);
            float boxHeight = lineHeight * _lines.Count + size * 0.5f;

            RenderTexture.active = null;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, width, 0f, height);
            _boxMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(new Color(0f, 0f, 0f, 0.8f));
            GL.Vertex3(0f, top - boxHeight, 0f);
            GL.Vertex3(0f, top, 0f);
            GL.Vertex3(width, top, 0f);
            GL.Vertex3(width, top - boxHeight, 0f);
            GL.End();

            _textMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            float baseline = top - size;
            foreach (var line in _lines)
            {
                float x = size * 0.5f;
                foreach (char c in line)
                {
                    if (!_font.GetCharacterInfo(c, out var ch, size)) continue;
                    GL.TexCoord(ch.uvBottomLeft);
                    GL.Vertex3(x + ch.minX, baseline + ch.minY, 0f);
                    GL.TexCoord(ch.uvTopLeft);
                    GL.Vertex3(x + ch.minX, baseline + ch.maxY, 0f);
                    GL.TexCoord(ch.uvTopRight);
                    GL.Vertex3(x + ch.maxX, baseline + ch.maxY, 0f);
                    GL.TexCoord(ch.uvBottomRight);
                    GL.Vertex3(x + ch.maxX, baseline + ch.minY, 0f);
                    x += ch.advance;
                }

                baseline -= lineHeight;
            }

            GL.End();
            GL.PopMatrix();
        }

        /// <summary>Breaks <paramref name="text"/> into lines no wider than <paramref name="room"/> pixels, at spaces where it can.</summary>
        private void Wrap(string text, int size, float room)
        {
            _lines.Clear();
            foreach (var paragraph in text.Split('\n'))
            {
                string line = string.Empty;
                foreach (var word in paragraph.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(next, size) > room)
                    {
                        _lines.Add(line);
                        line = word;
                    }
                    else line = next;
                }

                _lines.Add(line);
            }
        }

        private float Width(string text, int size)
        {
            float w = 0f;
            foreach (char c in text)
            {
                if (_font.GetCharacterInfo(c, out var ch, size)) w += ch.advance;
            }

            return w;
        }
    }
}
