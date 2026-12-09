using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small framed picture of what a sensory gene does to the heir, for
    /// lesson cards and the Codex. It shows the effect instead of naming it:
    /// gems that drain to grey (Colorblind), a sharp mark beside a soft one
    /// (Nearsighted), a room going dark from the edges (Night-Blind), a
    /// rocking horizon (Seasick) and a speaker going dull (Tone-Deaf).
    /// Drawn with the kit's own sprites at any size; runs on unscaled time,
    /// so it keeps moving while a lesson card holds the game.
    /// </summary>
    public sealed class SensePreview : MonoBehaviour
    {
        private const float Pad = 8f;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Color PlateColor = new Color(0.08f, 0.06f, 0.11f, 0.95f);
        private static readonly Color Dusk = new Color(0.33f, 0.28f, 0.46f, 1f);
        private static readonly Color Dull = new Color(0.5f, 0.48f, 0.46f, 1f);

        private GeneId _gene;
        private float _phase;
        private float _w, _h;

        // Colorblind
        private Image[] _gems;
        private Color[] _hues;

        // Nearsighted
        private Image[] _soft;
        private Vector2 _softAt;
        private float _softSize;

        // Night-Blind
        private Image[] _night;

        // Seasick
        private RectTransform _deck;

        // Tone-Deaf
        private Image _speaker, _strike;
        private Image[] _bars;
        private float _barWidth;

        /// <summary>The gene this picture shows.</summary>
        public GeneId Gene => _gene;

        /// <summary>True for the genes that have a picture: the five that change what the heir sees or hears.</summary>
        public static bool Shows(GeneId gene) =>
            gene == GeneId.Colorblind || gene == GeneId.Nearsighted || gene == GeneId.NightBlind || gene == GeneId.Seasick || gene == GeneId.ToneDeaf;

        /// <summary>
        /// Builds the picture for <paramref name="gene"/> under <paramref name="parent"/>,
        /// centred on <paramref name="anchoredPosition"/> from the parent's middle,
        /// <paramref name="size"/> wide and tall (about 2:1 reads best). Returns null
        /// for a gene that is not sensory.
        /// </summary>
        public static RectTransform Build(UiContext ui, RectTransform parent, GeneId gene, Vector2 anchoredPosition, Vector2 size)
        {
            if (ui == null || parent == null || !Shows(gene)) return null;
            var chrome = ui.Chrome;
            var root = UiKit.Rect(parent, "SensePreview", Mid, anchoredPosition, size);

            // Its own canvas: the picture moves every frame and should not re-batch the card or the list around it.
            UiKit.SubCanvas(root, false);

            var plate = chrome.Sprite(root, "Plate", UiArt.FillSmall, Mid, Vector2.zero, Vector2.zero, PlateColor, true);
            Chrome.Stretch(plate.rectTransform, 0f);

            var window = UiKit.Stretch(root, "Window");
            window.offsetMin = new Vector2(Pad, Pad);
            window.offsetMax = new Vector2(-Pad, -Pad);
            window.gameObject.AddComponent<RectMask2D>();

            var preview = root.gameObject.AddComponent<SensePreview>();
            preview._gene = gene;
            preview._phase = Random.value * 2f;
            preview._w = Mathf.Max(8f, size.x - Pad * 2f);
            preview._h = Mathf.Max(8f, size.y - Pad * 2f);
            switch (gene)
            {
                case GeneId.Colorblind: preview.BuildGems(chrome, window); break;
                case GeneId.Nearsighted: preview.BuildMarks(chrome, window); break;
                case GeneId.NightBlind: preview.BuildNight(chrome, window); break;
                case GeneId.Seasick: preview.BuildDeck(chrome, window); break;
                default: preview.BuildSound(chrome, window); break;
            }

            var trim = chrome.Sprite(root, "Trim", UiArt.TrimSmall, Mid, Vector2.zero, Vector2.zero, UiColors.Gold.WithAlpha(0.55f), true);
            Chrome.Stretch(trim.rectTransform, 1f);
            preview.Draw(preview._phase);
            return root;
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            switch (_gene)
            {
                case GeneId.Colorblind: DrawGems(time); break;
                case GeneId.Nearsighted: DrawMarks(time); break;
                case GeneId.NightBlind: DrawNight(time); break;
                case GeneId.Seasick: DrawDeck(time); break;
                default: DrawSound(time); break;
            }
        }

        // ---------- Colorblind: four gems lose their colour one after another, then get it back ----------

        private void BuildGems(Chrome chrome, RectTransform window)
        {
            _hues = new[] { UiColors.Danger, UiColors.Gold, UiColors.Heal, UiColors.Magic };
            int count = _hues.Length;
            float step = _w / (count + 0.4f);
            float size = Mathf.Min(_h * 0.62f, step * 0.86f);
            _gems = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var at = new Vector2((i - (count - 1) * 0.5f) * step, 0f);
                chrome.Sprite(window, "Shine", UiArt.Glow, Mid, at, new Vector2(size * 1.6f, size * 1.6f), Color.white.WithAlpha(0.08f));
                _gems[i] = chrome.Sprite(window, "Gem", UiArt.Diamond, Mid, at, new Vector2(size, size), _hues[i]);
            }
        }

        private void DrawGems(float time)
        {
            const float Cycle = 4.2f;
            float p = time % Cycle;
            for (int i = 0; i < _gems.Length; i++)
            {
                float u = p - i * 0.14f;
                float drained = u < 0.9f ? 0f : u < 1.5f ? (u - 0.9f) / 0.6f : u < 3.0f ? 1f : u < 3.6f ? 1f - (u - 3.0f) / 0.6f : 0f;
                var hue = _hues[i];
                float grey = hue.r * 0.3f + hue.g * 0.59f + hue.b * 0.11f;
                _gems[i].color = Color.Lerp(hue, new Color(grey, grey, grey, 1f), Mathf.SmoothStep(0f, 1f, drained));
            }
        }

        // ---------- Nearsighted: the same mark twice, sharp up close and smeared far off ----------

        private void BuildMarks(Chrome chrome, RectTransform window)
        {
            float size = Mathf.Min(_h * 0.74f, _w * 0.36f);
            var near = new Vector2(-_w * 0.24f, 0f);
            chrome.Sprite(window, "Near", UiArt.RingThick, Mid, near, new Vector2(size, size), UiColors.Gold);
            chrome.Sprite(window, "NearCore", UiArt.Diamond, Mid, near, new Vector2(size * 0.3f, size * 0.3f), UiColors.Ivory);

            _softAt = new Vector2(_w * 0.24f, 0f);
            _softSize = size * 0.9f;
            chrome.Sprite(window, "Haze", UiArt.Glow, Mid, _softAt, new Vector2(_softSize * 1.5f, _softSize * 1.5f), UiColors.Gold.WithAlpha(0.22f));
            _soft = new Image[6];
            for (int i = 0; i < _soft.Length; i++)
            {
                _soft[i] = chrome.Sprite(window, "Far", UiArt.RingThick, Mid, _softAt, new Vector2(_softSize, _softSize), UiColors.Gold.WithAlpha(0.2f));
            }

            chrome.Sprite(window, "FarCore", UiArt.Glow, Mid, _softAt, new Vector2(_softSize * 0.55f, _softSize * 0.55f), UiColors.Ivory.WithAlpha(0.7f));
        }

        /// <summary>Six faint copies of the far ring sit a little apart, which reads as a blur; the gap breathes.</summary>
        private void DrawMarks(float time)
        {
            float spread = _softSize * (0.075f + 0.03f * Mathf.Sin(time * 1.7f));
            for (int i = 0; i < _soft.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _soft.Length + 0.4f;
                _soft[i].rectTransform.anchoredPosition = _softAt + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
            }
        }

        // ---------- Night-Blind: a lit row of lamps; the dark comes in from the edges and takes the outer ones ----------

        private void BuildNight(Chrome chrome, RectTransform window)
        {
            var room = chrome.Sprite(window, "Room", null, Mid, Vector2.zero, Vector2.zero, Dusk);
            Chrome.Stretch(room.rectTransform, 0f);

            float lamp = Mathf.Min(_h * 0.2f, _w * 0.085f);
            for (int i = 0; i < 5; i++)
            {
                chrome.Sprite(window, "Lamp", UiArt.Disc, Mid, new Vector2((i - 2) * _w * 0.22f, 0f), new Vector2(lamp, lamp), UiColors.Ivory);
            }

            float ring = Mathf.Min(_h * 0.66f, _w * 0.3f);
            chrome.Sprite(window, "Cue", UiArt.Ring, Mid, Vector2.zero, new Vector2(ring, ring), UiColors.Gold);

            // The vignette sprite is soft; four of them stacked are dark enough to take the outer lamps.
            _night = new Image[4];
            for (int i = 0; i < _night.Length; i++)
            {
                _night[i] = chrome.Sprite(window, "Dark", SpriteFactory.Vignette, Mid, Vector2.zero, Vector2.zero, Color.black);
                Chrome.Stretch(_night[i].rectTransform, 0f);
            }
        }

        private void DrawNight(float time)
        {
            var dark = new Color(0f, 0f, 0f, 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(time * 1.5f)));
            for (int i = 0; i < _night.Length; i++) _night[i].color = dark;
        }

        // ---------- Seasick: the horizon rocks, and the lantern with it ----------

        private void BuildDeck(Chrome chrome, RectTransform window)
        {
            _deck = UiKit.Rect(window, "Deck", Mid, Vector2.zero, Vector2.zero);
            float wide = _w * 1.7f;
            float line = Mathf.Max(2f, _h * 0.02f);
            chrome.Sprite(_deck, "Sea", null, Mid, new Vector2(0f, -_h * 0.75f), new Vector2(wide, _h * 1.5f), UiColors.Magic.WithAlpha(0.2f));
            chrome.Sprite(_deck, "Horizon", null, Mid, Vector2.zero, new Vector2(wide, Mathf.Max(3f, _h * 0.035f)), UiColors.Ivory);
            chrome.Sprite(_deck, "Swell", null, Mid, new Vector2(-_w * 0.12f, -_h * 0.2f), new Vector2(_w * 0.42f, line), UiColors.Ivory.WithAlpha(0.35f));
            chrome.Sprite(_deck, "Swell", null, Mid, new Vector2(_w * 0.16f, -_h * 0.34f), new Vector2(_w * 0.26f, line), UiColors.Ivory.WithAlpha(0.22f));

            float lantern = Mathf.Min(_h * 0.26f, _w * 0.14f);
            var at = new Vector2(_w * 0.2f, _h * 0.24f);
            chrome.Sprite(_deck, "Glow", UiArt.Glow, Mid, at, new Vector2(lantern * 2.4f, lantern * 2.4f), UiColors.Gold.WithAlpha(0.3f));
            chrome.Sprite(_deck, "Lantern", UiArt.Disc, Mid, at, new Vector2(lantern, lantern), UiColors.Gold);
        }

        /// <summary>Reduced Motion keeps about a third of the rocking, as the den itself does.</summary>
        private void DrawDeck(float time)
        {
            float amount = Motion.Reduced ? 0.35f : 1f;
            _deck.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 1.3f) * 9f * amount);
            _deck.anchoredPosition = new Vector2(0f, Mathf.Sin(time * 0.9f + 1.1f) * _h * 0.07f * amount);
        }

        // ---------- Tone-Deaf: a speaker and its sound; the sound sinks and a line goes through the speaker ----------

        private void BuildSound(Chrome chrome, RectTransform window)
        {
            float icon = Mathf.Min(_h * 0.74f, _w * 0.34f);
            var at = new Vector2(-_w * 0.24f, 0f);
            _speaker = chrome.Icon(window, "Speaker", IconId.SoundOn, Mid, at, icon, UiColors.Ivory);

            _bars = new Image[4];
            _barWidth = Mathf.Max(4f, _w * 0.045f);
            for (int i = 0; i < _bars.Length; i++)
            {
                var barAt = new Vector2(_w * 0.1f + i * _w * 0.095f, 0f);
                _bars[i] = chrome.Sprite(window, "Bar", null, Mid, barAt, new Vector2(_barWidth, _h * 0.2f), UiColors.Gold);
            }

            _strike = chrome.Sprite(window, "Strike", null, Mid, at, new Vector2(icon * 1.25f, Mathf.Max(4f, icon * 0.09f)), UiColors.Burden.WithAlpha(0f));
            _strike.rectTransform.localEulerAngles = new Vector3(0f, 0f, -38f);
        }

        private void DrawSound(float time)
        {
            const float Cycle = 3.6f;
            float p = time % Cycle;
            float dull = p < 0.9f ? 0f : p < 1.3f ? (p - 0.9f) / 0.4f : p < 3.2f ? 1f : 1f - (p - 3.2f) / 0.4f;
            dull = Mathf.SmoothStep(0f, 1f, dull);
            for (int i = 0; i < _bars.Length; i++)
            {
                float loud = 0.2f + 0.46f * Mathf.Abs(Mathf.Sin(time * 7f + i * 1.3f));
                float quiet = 0.1f + 0.03f * Mathf.Abs(Mathf.Sin(time * 2f + i));
                _bars[i].rectTransform.sizeDelta = new Vector2(_barWidth, _h * Mathf.Lerp(loud, quiet, dull));
                _bars[i].color = Color.Lerp(UiColors.Gold, Dull.WithAlpha(0.6f), dull);
            }

            _speaker.color = Color.Lerp(UiColors.Ivory, Dull, dull);
            _strike.color = UiColors.Burden.WithAlpha(dull);
        }
    }
}
