using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The mark of a shiny item on a card or sheet: a pale sheen that sweeps
    /// across the frame every few seconds, three small stars that twinkle, and
    /// a star in the corner that always stays. Reduced Motion keeps the corner
    /// star and the stars still, and drops the sweep and the twinkle. Runs on
    /// unscaled time and allocates nothing while it plays.
    /// </summary>
    public sealed class ShinyGleam : MonoBehaviour
    {
        /// <summary>Seconds between two sweeps of the sheen.</summary>
        public const float Period = 2.8f;

        /// <summary>The pale gold every shiny mark is drawn in.</summary>
        public static readonly Color Colour = new Color(1f, 0.93f, 0.66f);

        private RectTransform _rect;
        private RectTransform _sheen;
        private Image _sheenImage;
        private Image[] _stars;
        private Vector2[] _starAt;
        private float _phase;
        private float _strength = 1f;

        /// <summary>The corner star: the mark that never moves.</summary>
        public Image Mark { get; private set; }

        /// <summary>True while the item shown is shiny.</summary>
        public bool On => gameObject.activeSelf;

        /// <summary>True while the sheen sweeps (off under Reduced Motion).</summary>
        public bool Moving => On && _sheen.gameObject.activeSelf;

        /// <summary>
        /// Lays a gleam over <paramref name="size"/> at the centre of
        /// <paramref name="parent"/>; <paramref name="mark"/> is where the
        /// corner star sits, from the centre. Starts hidden.
        /// </summary>
        public static ShinyGleam Create(Chrome chrome, RectTransform parent, Vector2 size, Vector2 mark, float markSize = 34f) =>
            Create(chrome, parent, Vector2.zero, size, mark, markSize);

        /// <summary>As above, with the gleam centred on <paramref name="at"/> (from the parent's centre) instead of the centre.</summary>
        public static ShinyGleam Create(Chrome chrome, RectTransform parent, Vector2 at, Vector2 size, Vector2 mark, float markSize)
        {
            var centre = new Vector2(0.5f, 0.5f);
            var rt = UiKit.Rect(parent, "Shiny", centre, at, size);
            var gleam = rt.gameObject.AddComponent<ShinyGleam>();
            gleam._rect = rt;
            // A feathered mask, so the sheen fades at the frame's edge instead of cutting a square of light.
            var mask = rt.gameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(Mathf.RoundToInt(size.x * 0.18f), Mathf.RoundToInt(size.y * 0.18f));

            var sheen = chrome.Sprite(rt, "Sheen", UiArt.Glow, centre, Vector2.zero, new Vector2(size.y * 0.5f, size.y * 2.2f), Colour.WithAlpha(0f));
            sheen.raycastTarget = false;
            sheen.rectTransform.localEulerAngles = new Vector3(0, 0, -24f);
            gleam._sheen = sheen.rectTransform;
            gleam._sheenImage = sheen;

            gleam._starAt = new[]
            {
                new Vector2(-0.38f * size.x, 0.3f * size.y),
                new Vector2(0.12f * size.x, -0.32f * size.y),
                new Vector2(0.4f * size.x, 0.12f * size.y),
            };
            gleam._stars = new Image[gleam._starAt.Length];
            float star = Mathf.Clamp(size.y * 0.13f, 14f, 40f);
            for (int i = 0; i < gleam._stars.Length; i++)
            {
                var image = chrome.Icon(rt, "Star" + i, IconId.Star, centre, gleam._starAt[i], star, Colour.WithAlpha(0.6f));
                image.raycastTarget = false;
                gleam._stars[i] = image;
            }

            gleam.Mark = chrome.Icon(parent, "ShinyMark", IconId.Star, centre, mark, markSize, Colour);
            gleam.Mark.raycastTarget = false;
            gleam._phase = Random.value * Period;
            gleam.Show(false);
            return gleam;
        }

        /// <summary>Shows or hides the gleam; <paramref name="strength"/> scales the sweep (a Legendary shiny shines hardest).</summary>
        public void Show(bool shiny, float strength = 1f)
        {
            _strength = Mathf.Clamp(strength, 0.5f, 1.6f);
            gameObject.SetActive(shiny);
            Mark.gameObject.SetActive(shiny);
            if (shiny) Draw(Time.unscaledTime + _phase);
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            bool still = Motion.Reduced;
            _sheen.gameObject.SetActive(!still);
            if (still)
            {
                for (int i = 0; i < _stars.Length; i++)
                {
                    _stars[i].color = Colour.WithAlpha(0.55f);
                    _stars[i].rectTransform.localScale = Vector3.one;
                    _stars[i].rectTransform.localEulerAngles = Vector3.zero;
                }

                Mark.rectTransform.localScale = Vector3.one;
                return;
            }

            // The sheen crosses in the first 40% of each period, then rests.
            float t = time % Period / Period;
            float sweep = Mathf.Clamp01(t / 0.4f);
            float width = _rect.rect.width;
            _sheen.anchoredPosition = new Vector2(Mathf.Lerp(-0.75f, 0.75f, sweep) * width, 0f);
            _sheenImage.color = Colour.WithAlpha(0.42f * _strength * Mathf.Sin(sweep * Mathf.PI));

            for (int i = 0; i < _stars.Length; i++)
            {
                float s = Mathf.Repeat(time * 0.9f + i * 0.37f, 1f);
                float twinkle = Mathf.Max(0f, Mathf.Sin(s * Mathf.PI * 2f));
                _stars[i].color = Colour.WithAlpha(0.15f + 0.85f * twinkle);
                _stars[i].rectTransform.localScale = Vector3.one * (0.5f + 0.7f * twinkle);
                _stars[i].rectTransform.localEulerAngles = new Vector3(0, 0, s * 90f);
            }

            Mark.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(time * 3.1f));
        }
    }
}
