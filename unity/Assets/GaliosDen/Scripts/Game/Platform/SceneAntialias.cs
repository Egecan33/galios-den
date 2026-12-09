using System.Runtime.InteropServices;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>
    /// Makes sure the 3D picture is never left without antialiasing. The game asks for 2x MSAA; whether
    /// the target the scene is really drawn into got any samples is read from the GPU for the first
    /// frames after the start. When it got none (a browser or GPU that refuses multisampling, or
    /// <c>?gfx=noaa</c>), one cheap edge-smoothing pass (<see cref="SceneFxaa"/>) is added to the camera.
    /// <c>?gfx=nofxaa</c> (and <c>oldgfx</c>) never adds it.
    /// </summary>
    public sealed class SceneAntialias : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int GaliosDen_BoundSamples();
#endif

        private const int FramesToWatch = 20;

        /// <summary>The most samples seen on the scene's target so far; -1 before the first look.</summary>
        public static int SamplesSeen { get; private set; } = -1;

        /// <summary>True while the smoothing pass is on.</summary>
        public static bool FxaaOn { get; private set; }

        private Camera _camera;
        private int _watched;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            SamplesSeen = -1;
            FxaaOn = false;
        }

        private void OnEnable() => Camera.onPostRender += Seen;

        private void OnDisable() => Camera.onPostRender -= Seen;

        private void Seen(Camera camera)
        {
            if (camera != _camera || _watched >= FramesToWatch) return;
            SamplesSeen = Mathf.Max(SamplesSeen, Samples(camera));
            if (++_watched < FramesToWatch) return;
            if (SamplesSeen < 2 && Wanted()) Switch(true);
        }

        /// <summary>Whether this session wants the smoothing pass at all (both switches turn it off).</summary>
        public static bool Wanted() => !GfxSwitches.On(GfxSwitch.NoFxaa) && !GfxSwitches.On(GfxSwitch.OldGfx);

        private void Switch(bool on)
        {
            var pass = GetComponent<SceneFxaa>();
            if (on && pass == null) pass = gameObject.AddComponent<SceneFxaa>();
            if (pass != null) pass.enabled = on;
            FxaaOn = on && pass != null && pass.Ready;
            Debug.Log($"Galio's Den: scene target samples {SamplesSeen}, edge smoothing {(FxaaOn ? "on" : "off")}");
        }

        private static int Samples(Camera camera)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return GaliosDen_BoundSamples();
#else
            return camera.allowMSAA && camera.targetTexture == null ? QualitySettings.antiAliasing : camera.targetTexture != null ? camera.targetTexture.antiAliasing : 0;
#endif
        }
    }
}
