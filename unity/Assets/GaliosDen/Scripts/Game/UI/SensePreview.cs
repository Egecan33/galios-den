using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small framed picture of what a sense gene does to the heir, for
    /// lesson cards and the Codex. It shows the effect instead of naming it:
    /// gems that drain to grey (Colorblind), a mark beside its blurred self
    /// (Nearsighted), a room going dark from the edges (Night-Blind), a
    /// rocking horizon (Seasick), a speaker going dull (Tone-Deaf), a word
    /// beside its gibberish (Word-Blind) and a little room turning over
    /// (Topsy-Turvy). Drawn with the kit's own sprites at any size; runs on
    /// unscaled time, so it keeps moving while a lesson card holds the game.
    /// </summary>
    public sealed class SensePreview : MonoBehaviour
    {
        private const float Pad = 8f;

        /// <summary>The share of the soft mark's texture that the mark itself fills; the rest is room for the blur.</summary>
        private const float SoftFill = 0.66f;

        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Color PlateColor = new Color(0.08f, 0.06f, 0.11f, 0.95f);
        private static readonly Color Dusk = new Color(0.33f, 0.28f, 0.46f, 1f);
        private static readonly Color Dull = new Color(0.5f, 0.48f, 0.46f, 1f);
        private static readonly string[] Words = { "Potion", "Bargain", "Escape" };
        private static Sprite _softMark;

        private GeneId _gene;
        private float _phase;
        private float _w, _h;

        // Colorblind
        private Image[] _gems;
        private Color[] _hues;

        // Nearsighted
        private Image _farSharp, _farCore, _farSoft;

        // Night-Blind
        private Image[] _night;

        // Seasick
        private RectTransform _deck;

        // Tone-Deaf
        private Image _speaker, _strike;
        private Image[] _bars;
        private float _barWidth;

        // Word-Blind
        private TextMeshProUGUI _plain, _garbled;
        private int _word = -1;

        // Topsy-Turvy
        private RectTransform _room;

        /// <summary>The gene this picture shows.</summary>
        public GeneId Gene => _gene;

        /// <summary>True for the genes that have a picture: the seven that change what the heir sees, hears or reads.</summary>
        public static bool Shows(GeneId gene) =>
            gene == GeneId.Colorblind || gene == GeneId.Nearsighted || gene == GeneId.NightBlind || gene == GeneId.Seasick || gene == GeneId.ToneDeaf ||
            gene == GeneId.WordBlind || gene == GeneId.TopsyTurvy;

        /// <summary>
        /// Builds the picture for <paramref name="gene"/> under <paramref name="parent"/>,
        /// centred on <paramref name="anchoredPosition"/> from the parent's middle,
        /// <paramref name="size"/> wide and tall (about 2:1 reads best). Returns null
        /// for a gene that is not a sense.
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
                case GeneId.WordBlind: preview.BuildWords(ui, window); break;
                case GeneId.TopsyTurvy: preview.BuildRoom(chrome, window); break;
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
                case GeneId.WordBlind: DrawWords(time); break;
                case GeneId.TopsyTurvy: DrawRoom(time); break;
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

        // ---------- Nearsighted: the same mark twice, as it is and as the heir sees it ----------

        private void BuildMarks(Chrome chrome, RectTransform window)
        {
            float size = Mathf.Min(_h * 0.7f, _w * 0.32f);
            var mark = new Vector2(size, size);
            var core = new Vector2(size * 0.3f, size * 0.3f);
            var near = new Vector2(-_w * 0.24f, 0f);
            var far = new Vector2(_w * 0.24f, 0f);
            chrome.Sprite(window, "Mark", UiArt.RingThick, Mid, near, mark, UiColors.Gold);
            chrome.Sprite(window, "Core", UiArt.Diamond, Mid, near, core, UiColors.Ivory);

            // The far one goes in and out of focus: the sharp mark fades as its blurred picture comes up.
            _farSharp = chrome.Sprite(window, "Far", UiArt.RingThick, Mid, far, mark, UiColors.Gold);
            _farCore = chrome.Sprite(window, "FarCore", UiArt.Diamond, Mid, far, core, UiColors.Ivory);
            _farSoft = chrome.Sprite(window, "FarSoft", SoftMark(), Mid, far, mark / SoftFill, UiColors.Gold);
        }

        private void DrawMarks(float time)
        {
            float soft = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.5f + 0.9f * Mathf.Sin(time * 1.3f) + 0.35f));
            _farSharp.color = UiColors.Gold.WithAlpha(1f - soft);
            _farCore.color = UiColors.Ivory.WithAlpha(1f - soft);
            _farSoft.color = Color.Lerp(UiColors.Gold, UiColors.Ivory, 0.25f).WithAlpha(soft);
        }

        /// <summary>
        /// The mark through a real Gaussian blur, made once: the ring and its
        /// core are drawn into a small picture and blurred there, with room
        /// left around them for the blur to spread into.
        /// </summary>
        private static Sprite SoftMark()
        {
            if (_softMark != null) return _softMark;
            const int size = 64;
            const float sigma = 3.6f;
            const int reach = 11;
            float half = size * SoftFill * 0.5f;
            var drawn = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f - size * 0.5f) / half, (y + 0.5f - size * 0.5f) / half);
                    float distance = Sdf.Union(Sdf.Ring(p, Vector2.zero, 0.88f, 0.08f), Sdf.Diamond(p, Vector2.zero, 0.27f));
                    drawn[y * size + x] = Mathf.Clamp01(0.5f - distance * half);
                }
            }

            var weights = new float[reach + 1];
            float total = 0f;
            for (int i = 0; i <= reach; i++)
            {
                weights[i] = Mathf.Exp(-(i * i) / (2f * sigma * sigma));
                total += i == 0 ? weights[i] : weights[i] * 2f;
            }

            var across = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sum = 0f;
                    for (int k = -reach; k <= reach; k++)
                    {
                        int at = Mathf.Clamp(x + k, 0, size - 1);
                        sum += drawn[y * size + at] * weights[k < 0 ? -k : k];
                    }

                    across[y * size + x] = sum / total;
                }
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sum = 0f;
                    for (int k = -reach; k <= reach; k++)
                    {
                        int at = Mathf.Clamp(y + k, 0, size - 1);
                        sum += across[at * size + x] * weights[k < 0 ? -k : k];
                    }

                    // A blur spreads the ink thin; lift it so the soft mark is as easy to find as the sharp one.
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(sum / total * 1.7f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftMark",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _softMark = Sprite.Create(texture, new Rect(0, 0, size, size), Mid, 100f);
            _softMark.name = "SoftMark";
            _softMark.hideFlags = HideFlags.HideAndDontSave;
            return _softMark;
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

        // ---------- Word-Blind: a word, and what the heir reads in its place ----------

        private void BuildWords(UiContext ui, RectTransform window)
        {
            var size = new Vector2(_w * 0.4f, _h * 0.7f);
            _plain = Word(ui, window, "Plain", new Vector2(-_w * 0.26f, 0f), size, UiColors.Ivory);
            _garbled = Word(ui, window, "Garbled", new Vector2(_w * 0.26f, 0f), size, UiColors.Gold);
            float arrow = Mathf.Min(_h * 0.16f, _w * 0.05f);
            ui.Chrome.Sprite(window, "Shaft", null, Mid, new Vector2(-arrow * 0.3f, 0f), new Vector2(arrow * 1.6f, Mathf.Max(2f, arrow * 0.22f)), UiColors.Ivory.WithAlpha(0.5f));
            var head = ui.Chrome.Sprite(window, "Head", UiArt.Diamond, Mid, new Vector2(arrow * 0.6f, 0f), new Vector2(arrow * 0.8f, arrow * 0.8f), UiColors.Ivory.WithAlpha(0.5f));
            head.rectTransform.localScale = new Vector3(1f, 0.8f, 1f);
        }

        private static TextMeshProUGUI Word(UiContext ui, RectTransform window, string name, Vector2 at, Vector2 size, Color color)
        {
            var label = ui.Type.Text(window, name, string.Empty, TextStyle.BodyStrong, Mid, at, size);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = 44f;
            label.color = color;

            // This picture is shown to Word-Blind heirs too; its plain word has to stay plain.
            WordScramble.Keep(label);
            return label;
        }

        /// <summary>A few words take turns; each fades out and the next one in.</summary>
        private void DrawWords(float time)
        {
            const float Each = 2.6f;
            int word = Mathf.FloorToInt(time / Each) % Words.Length;
            if (word != _word)
            {
                _word = word;
                _plain.text = Words[word];
                _garbled.text = WordScramble.Garble(Words[word], 100, 0);
            }

            float p = time % Each;
            float alpha = Mathf.Clamp01(Mathf.Min(p, Each - p) / 0.3f);
            _plain.alpha = alpha;
            _garbled.alpha = alpha;
        }

        // ---------- Topsy-Turvy: a room with someone standing in it, turned over ----------

        private void BuildRoom(Chrome chrome, RectTransform window)
        {
            _room = UiKit.Rect(window, "Room", Mid, Vector2.zero, Vector2.zero);
            float floor = -_h * 0.3f;
            float line = Mathf.Max(3f, _h * 0.035f);
            chrome.Sprite(_room, "Ground", null, Mid, new Vector2(0f, floor - _h * 0.5f), new Vector2(_w * 2.4f, _h), UiColors.Magic.WithAlpha(0.16f));
            chrome.Sprite(_room, "Floor", null, Mid, new Vector2(0f, floor), new Vector2(_w * 2.4f, line), UiColors.Ivory);

            // Someone on the floor: legs, body, head.
            float tall = _h * 0.46f;
            float wide = Mathf.Min(_w * 0.07f, tall * 0.34f);
            var feet = new Vector2(-_w * 0.2f, floor + line * 0.5f);
            chrome.Sprite(_room, "Body", UiArt.Pill, Mid, feet + new Vector2(0f, tall * 0.36f), new Vector2(wide, tall * 0.72f), UiColors.Ivory, true);
            chrome.Sprite(_room, "Head", UiArt.Disc, Mid, feet + new Vector2(0f, tall * 0.86f), new Vector2(wide * 1.15f, wide * 1.15f), UiColors.Ivory);

            // A lantern on its chain from the ceiling.
            float lantern = Mathf.Min(_h * 0.2f, _w * 0.1f);
            var hook = new Vector2(_w * 0.22f, _h * 0.5f);
            float chain = _h * 0.3f;
            chrome.Sprite(_room, "Chain", null, Mid, hook - new Vector2(0f, chain * 0.5f), new Vector2(Mathf.Max(2f, line * 0.6f), chain), UiColors.Ivory.WithAlpha(0.55f));
            chrome.Sprite(_room, "Glow", UiArt.Glow, Mid, hook - new Vector2(0f, chain), new Vector2(lantern * 2.4f, lantern * 2.4f), UiColors.Gold.WithAlpha(0.3f));
            chrome.Sprite(_room, "Lantern", UiArt.Disc, Mid, hook - new Vector2(0f, chain), new Vector2(lantern, lantern), UiColors.Gold);
        }

        /// <summary>
        /// The room stands a moment, turns over and stays that way longer.
        /// Under Reduced Motion it does not spin: it is simply upside down.
        /// </summary>
        private void DrawRoom(float time)
        {
            float turned = 1f;
            if (!Motion.Reduced)
            {
                const float Cycle = 4.4f;
                float p = time % Cycle;
                turned = p < 1.0f ? 0f : p < 1.5f ? (p - 1.0f) / 0.5f : p < 3.9f ? 1f : 1f - (p - 3.9f) / 0.5f;
            }

            _room.localEulerAngles = new Vector3(0f, 0f, 180f * Mathf.SmoothStep(0f, 1f, turned));
        }
    }
}
