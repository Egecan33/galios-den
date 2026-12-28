using UnityEngine;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The heir's eyes on the 3D den only, added to the world camera: a pass
    /// that greys (Colorblind), blurs the far hall (Nearsighted) and darkens
    /// the edges (Night-Blind). The interface draws after it and is not
    /// touched, which is why <see cref="SenseScreenPass"/> does the job now,
    /// over the whole picture. This one is the stand-in for a device where
    /// that pass cannot run; <see cref="HeirSenses"/> never runs both.
    /// Disabled when nothing is set, so it costs nothing then.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PerceptionImageFx : MonoBehaviour
    {
        private static readonly int DesaturateId = Shader.PropertyToID("_Desaturate");
        private static readonly int BlurId = Shader.PropertyToID("_Blur");
        private static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        private static readonly int SidesId = Shader.PropertyToID("_Sides");
        private Material _material;
        private float _desaturate;
        private float _blur;
        private float _vignette;
        private float _weight = 1f;

        /// <summary>False when the shader is missing (it lives in Resources); the UI overlays stand in then.</summary>
        public bool Available => !GaliosDen.Game.Platform.GfxSwitches.On(GaliosDen.Game.Platform.GfxSwitch.NoPost) && Material != null;

        private Material Material
        {
            get
            {
                if (_material != null) return _material;
                var shader = Resources.Load<Shader>("GaliosDenPerception");
                if (shader == null || !shader.isSupported) return null;
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                return _material;
            }
        }

        public void Configure(PerceptionState state)
        {
            Configure(state.Colorblind ? 1f : 0f, state.Nearsighted ? 1f : 0f, state.NightBlind ? 1f : 0f);
        }

        /// <summary>
        /// The same by strength, 0 to 1 for each sense, so one can ease in while
        /// another eases out. With all three at zero the pass is switched off.
        /// </summary>
        public void Configure(float colorblind, float nearsighted, float nightBlind)
        {
            _desaturate = 0.92f * Mathf.Clamp01(colorblind);
            _blur = 3.2f * Mathf.Clamp01(nearsighted);
            _vignette = 0.78f * Mathf.Clamp01(nightBlind);
            enabled = (_desaturate > 0f || _blur > 0f || _vignette > 0f) && Available;
        }

        /// <summary>How grey the den is drawn right now, 0 to 0.92.</summary>
        public float Desaturate => _desaturate * _weight;

        /// <summary>The far blur's radius right now, in pixels at 1080p.</summary>
        public float Blur => _blur * _weight;

        /// <summary>How dark the edges are drawn right now, 0 to 0.78.</summary>
        public float Vignette => _vignette * _weight;

        /// <summary>0 to 1: eases the effect in and out between challenges.</summary>
        public float Weight
        {
            get => _weight;
            set => _weight = Mathf.Clamp01(value);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            var material = Material;
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            material.SetFloat(DesaturateId, _desaturate * _weight);
            material.SetFloat(BlurId, _blur * _weight * Mathf.Max(1f, source.height / 1080f));
            material.SetFloat(VignetteId, _vignette * _weight);
            material.SetFloat(SidesId, SenseScreenPass.Sides(source.width, source.height));
            Graphics.Blit(source, destination, material);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }

    /// <summary>
    /// Seasick: the den sways gently. The world camera is tilted just for the
    /// render and put back afterwards, so the camera rig never sees it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PerceptionSway : MonoBehaviour
    {
        private Vector3 _position;
        private Quaternion _rotation;
        private bool _moved;

        public float Amount { get; set; }

        private void OnPreCull()
        {
            if (Amount <= 0f) return;
            float t = Time.unscaledTime;
            _position = transform.position;
            _rotation = transform.rotation;
            _moved = true;
            float roll = Mathf.Sin(t * 0.61f) * 1.3f * Amount;
            float pitch = Mathf.Sin(t * 0.43f + 1.1f) * 0.6f * Amount;
            transform.rotation = _rotation * Quaternion.Euler(pitch, 0f, roll);
            transform.position = _position + transform.up * (Mathf.Sin(t * 0.83f) * 0.05f * Amount);
        }

        private void OnPostRender()
        {
            if (!_moved) return;
            transform.SetPositionAndRotation(_position, _rotation);
            _moved = false;
        }
    }
}
