using GaliosDen.Game.Art;
using GaliosDen.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// Full-window layers over the den: the red edge flash of a failed answer
    /// (DESIGN, "Combat juice"), a soft gold rim on a Perfect, and the
    /// interface stand-ins for the perception pass when the shader cannot
    /// run: a dark rim for Night-Blind and a haze over the far hall for
    /// Nearsighted.
    /// </summary>
    public sealed class ScreenOverlay : MonoBehaviour
    {
        private Image _flash;
        private Image _night;
        private Image _haze;
        private float _flashAge = -1f;
        private float _flashLife = 0.35f;
        private Color _flashColor;
        private float _flashStrength;

        public static ScreenOverlay Create(RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "Screen Overlay");
            var overlay = root.gameObject.AddComponent<ScreenOverlay>();
            overlay._night = Stretch(root, "Night", SpriteFactory.Vignette, Color.clear);
            var haze = UiKit.Stretch(root, "Haze");
            haze.anchorMin = new Vector2(0f, 0.5f);
            haze.localScale = new Vector3(1f, -1f, 1f);
            overlay._haze = haze.gameObject.AddComponent<Image>();
            overlay._haze.sprite = ChallengeSprites.Gradient;
            overlay._haze.raycastTarget = false;
            overlay._haze.color = Color.clear;
            overlay._flash = Stretch(root, "Edge Flash", ChallengeSprites.EdgeGlow, Color.clear);
            return overlay;
        }

        private static Image Stretch(RectTransform parent, string name, Sprite sprite, Color color)
        {
            var rt = UiKit.Stretch(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>The interface stand-ins for the perception pass; pass false when the shader handles them.</summary>
        public void SetFallback(bool nightBlind, bool nearsighted, Color haze)
        {
            _night.color = nightBlind ? new Color(0f, 0f, 0f, 0.92f) : Color.clear;
            haze.a = nearsighted ? 0.55f : 0f;
            _haze.color = haze;
        }

        /// <summary>A flash of colour around the edges that fades over <paramref name="seconds"/>.</summary>
        public void Flash(Color color, float strength = 1f, float seconds = 0.35f)
        {
            _flashColor = color;
            _flashStrength = Mathf.Clamp01(strength);
            _flashLife = Mathf.Max(0.05f, seconds);
            _flashAge = 0f;
        }

        public void Clear()
        {
            _flashAge = -1f;
            _flash.color = Color.clear;
        }

        private void Update()
        {
            if (_flashAge < 0f) return;
            _flashAge += Time.unscaledDeltaTime;
            float k = _flashAge / _flashLife;
            if (k >= 1f)
            {
                Clear();
                return;
            }

            float a = _flashStrength * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
            _flash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, a * 0.85f);
        }
    }
}
