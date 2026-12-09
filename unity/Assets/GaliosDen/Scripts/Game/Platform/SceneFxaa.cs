using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>The camera's edge-smoothing pass (Resources/GaliosDenFxaa), added by <see cref="SceneAntialias"/> only when the scene has no MSAA.</summary>
    public sealed class SceneFxaa : MonoBehaviour
    {
        private static Material _material;

        /// <summary>False when the shader is missing or unsupported; the pass then copies the picture unchanged.</summary>
        public bool Ready => Material != null;

        private static Material Material
        {
            get
            {
                if (_material != null) return _material;
                var shader = Resources.Load<Shader>("GaliosDenFxaa");
                if (shader == null || !shader.isSupported) return null;
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                return _material;
            }
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            var material = Material;
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            source.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, destination, material);
        }
    }
}
