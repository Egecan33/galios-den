using GaliosDen.Game.Platform;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Sits on the main camera and gives it what the graphics level calls for:
    /// on High the key light's shadow (<see cref="KeyShadow"/>) and the picture's
    /// last pass (<see cref="SceneGrade"/>), on Standard neither, so neither costs
    /// anything there. While Auto runs High it also watches the frames.
    /// </summary>
    public sealed class SceneLook : MonoBehaviour
    {
        private readonly LateFrames _late = new LateFrames();
        private KeyShadow _shadow;
        private SceneGrade _grade;

        private void OnEnable()
        {
            GraphicsQuality.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            GraphicsQuality.Changed -= Apply;
            if (_shadow != null) _shadow.enabled = false;
            if (_grade != null) _grade.enabled = false;
        }

        private void Apply()
        {
            bool high = GraphicsQuality.High;
            _late.Restart();
            Set(ref _shadow, high && !GfxSwitches.On(GfxSwitch.NoShadow));
            Set(ref _grade, high && !GfxSwitches.On(GfxSwitch.NoPost) && !(GfxSwitches.On(GfxSwitch.NoBloom) && GfxSwitches.On(GfxSwitch.NoGrade) && GfxSwitches.On(GfxSwitch.NoBlur)));
        }

        private void Set<T>(ref T part, bool on) where T : MonoBehaviour
        {
            if (part == null && on) part = gameObject.AddComponent<T>();
            if (part != null) part.enabled = on;
        }

        private void Update()
        {
            if (GraphicsQuality.High && GraphicsQuality.Choice == GraphicsChoice.Auto && _late.Add(Time.unscaledDeltaTime) && GraphicsQuality.StepDown())
            {
                Debug.Log("Galio's Den: frames came late on High, the picture goes on in Standard");
            }
        }
    }
}
