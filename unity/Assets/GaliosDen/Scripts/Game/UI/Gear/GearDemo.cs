using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small looping picture of one thing gear does, drawn on a lesson card
    /// and again beside the lesson in the Codex, the way <see cref="GestureDemo"/>
    /// draws a gesture: an item dropping under a beam in its rarity's colour,
    /// an item sliding into its slot, the shrine's beam climbing and bursting,
    /// a pack tearing open, a durability bar wearing down and being mended, an
    /// item sinking beside a fallen heir, an item rising from a shade laid to
    /// rest. Runs on unscaled time, needs no art beyond the kit and allocates
    /// nothing while it plays.
    /// </summary>
    public sealed class GearDemo : MonoBehaviour
    {
        public enum Kind
        {
            Drop,
            Wear,
            Shrine,
            Pack,
            Durability,
            Body,
            Recovery,
            Shiny,
        }

        private const float BaseSize = 110f;

        private Kind _kind;
        private float _unit = 1f;
        private float _phase;
        private Image _beam, _ring, _a, _b, _c, _track, _fill;
        private IconId _aIcon = (IconId)(-1), _bIcon = (IconId)(-1), _cIcon = (IconId)(-1);

        public Kind Showing => _kind;

        /// <summary>The picture of a gear lesson.</summary>
        public static Kind For(GearLesson lesson)
        {
            switch (lesson)
            {
                case GearLesson.Equipping: return Kind.Wear;
                case GearLesson.Shrine: return Kind.Shrine;
                case GearLesson.Packs: return Kind.Pack;
                case GearLesson.Durability: return Kind.Durability;
                case GearLesson.Body: return Kind.Body;
                case GearLesson.Recovery: return Kind.Recovery;
                case GearLesson.Shiny: return Kind.Shiny;
                default: return Kind.Drop;
            }
        }

        /// <summary>True when <paramref name="lesson"/> is one of the gear lessons; <paramref name="kind"/> is then its picture.</summary>
        public static bool TryFor(Lesson lesson, out Kind kind)
        {
            kind = Kind.Drop;
            if (lesson == null || lesson.Kind != LessonKind.Gear) return false;
            foreach (GearLesson gear in System.Enum.GetValues(typeof(GearLesson)))
            {
                if (!ReferenceEquals(LessonCatalog.For(gear), lesson)) continue;
                kind = For(gear);
                return true;
            }

            return false;
        }

        public static GearDemo Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, float size, Kind kind)
        {
            var rt = UiKit.Rect(parent, "GearDemo", anchor, position, new Vector2(size, size));
            var demo = rt.gameObject.AddComponent<GearDemo>();
            demo._unit = size / BaseSize;
            demo._phase = Random.value * 2f;
            var chrome = ui.Chrome;
            var centre = new Vector2(0.5f, 0.5f);
            chrome.Sprite(rt, "Plate", UiArt.Disc, centre, Vector2.zero, new Vector2(size, size), new Color(0.08f, 0.06f, 0.11f, 0.9f));
            demo._beam = chrome.Sprite(rt, "Beam", UiArt.Glow, centre, Vector2.zero, new Vector2(size * 0.5f, size * 1.04f), Color.clear);
            demo._ring = chrome.Sprite(rt, "Ring", UiArt.RingThick, centre, Vector2.zero, new Vector2(size * 0.6f, size * 0.6f), Color.clear);
            demo._track = chrome.Sprite(rt, "Track", UiArt.Pill, centre, Vector2.zero, new Vector2(size * 0.66f, size * 0.1f), Color.clear, true);
            demo._track.pixelsPerUnitMultiplier = 64f / (size * 0.1f);
            demo._fill = chrome.Sprite(rt, "Fill", UiArt.Pill, centre, Vector2.zero, new Vector2(size * 0.66f, size * 0.1f), Color.clear, true);
            demo._fill.pixelsPerUnitMultiplier = 64f / (size * 0.1f);
            demo._fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            demo._b = chrome.Icon(rt, "B", IconId.GearRing, centre, Vector2.zero, size * 0.4f, Color.clear);
            demo._c = chrome.Icon(rt, "C", IconId.GearRing, centre, Vector2.zero, size * 0.3f, Color.clear);
            demo._a = chrome.Icon(rt, "A", IconId.GearSword, centre, Vector2.zero, size * 0.42f, Color.clear);
            demo.Set(kind);
            return demo;
        }

        /// <summary>Switches the picture (a lesson card reuses one demo for every gear lesson).</summary>
        public void Set(Kind kind)
        {
            _kind = kind;
            Draw(Time.unscaledTime + _phase);
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            Clear();
            switch (_kind)
            {
                case Kind.Wear: Wear(time % 2.2f / 2.2f); break;
                case Kind.Shrine: Shrine(time % 2.8f / 2.8f); break;
                case Kind.Pack: Pack(time % 2.6f / 2.6f); break;
                case Kind.Durability: Durability(time % 3.6f / 3.6f); break;
                case Kind.Body: Body(time % 2.8f / 2.8f); break;
                case Kind.Recovery: Recovery(time % 3.0f / 3.0f); break;
                case Kind.Shiny: Shiny(time % 2.6f / 2.6f, Mathf.FloorToInt(time / 2.6f)); break;
                default: Drop(time % 2.2f / 2.2f, Mathf.FloorToInt(time / 2.2f)); break;
            }
        }

        private void Clear()
        {
            _beam.color = Color.clear;
            _ring.color = Color.clear;
            _track.color = Color.clear;
            _fill.color = Color.clear;
            _a.color = Color.clear;
            _b.color = Color.clear;
            _c.color = Color.clear;
            _a.rectTransform.localScale = Vector3.one;
            _b.rectTransform.localScale = Vector3.one;
            _c.rectTransform.localScale = Vector3.one;
            _a.rectTransform.localEulerAngles = Vector3.zero;
            _ring.rectTransform.localScale = Vector3.one;
            _beam.rectTransform.localScale = Vector3.one;
            _beam.rectTransform.localEulerAngles = Vector3.zero;
            _beam.rectTransform.anchoredPosition = Vector2.zero;
            _ring.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static Color Rarity(int index) => GearUi.RarityColor((GearRarity)(((index % GearRarities.Count) + GearRarities.Count) % GearRarities.Count));

        private static Color Bright(Color colour) => Color.Lerp(colour, Color.white, 0.4f);

        private void Icon(Image image, ref IconId shown, IconId icon)
        {
            if (shown == icon) return;
            shown = icon;
            image.sprite = UiArt.Icon(icon);
        }

        private void At(Image image, float x, float y) => image.rectTransform.anchoredPosition = new Vector2(x * _unit, y * _unit);

        private static float Span(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        /// <summary>An item hops out under a beam in its rarity's colour; each loop a rarer one.</summary>
        private void Drop(float t, int loop)
        {
            var colour = Rarity(loop + 1);
            Icon(_a, ref _aIcon, loop % 2 == 0 ? IconId.GearSword : IconId.GearHelm);
            float rise = Span(t, 0.08f, 0.4f);
            float hop = Mathf.Sin(rise * Mathf.PI) * 26f;
            float settle = Span(t, 0.4f, 0.55f);
            float fade = 1f - Span(t, 0.86f, 1f);
            At(_a, 0f, -34f + rise * 30f + hop * (1f - settle));
            _a.color = Bright(colour).WithAlpha(Span(t, 0.06f, 0.16f) * fade);
            _a.rectTransform.localEulerAngles = new Vector3(0, 0, (1f - rise) * 80f);
            float beam = Span(t, 0.3f, 0.5f) * fade;
            _beam.color = colour.WithAlpha(0.75f * beam * (0.85f + 0.15f * Mathf.Sin(t * 40f)));
            _beam.rectTransform.localScale = new Vector3(0.5f + 0.5f * beam, 1f, 1f);
            At(_ring, 0f, -6f);
            float ring = Span(t, 0.4f, 0.7f);
            _ring.rectTransform.localScale = Vector3.one * (0.5f + ring);
            _ring.color = colour.WithAlpha(0.8f * (1f - ring) * (t > 0.4f ? 1f : 0f));
        }

        /// <summary>An item slides into its slot and the slot lights.</summary>
        private void Wear(float t)
        {
            Icon(_a, ref _aIcon, IconId.GearHelm);
            float move = Smooth(Span(t, 0.12f, 0.5f));
            float fade = 1f - Span(t, 0.88f, 1f);
            var colour = Rarity(2);
            At(_ring, 16f, 0f);
            _ring.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Span(t, 0.5f, 0.7f) * Mathf.PI));
            _ring.color = Color.Lerp(UiColors.Parchment.WithAlpha(0.35f), UiColors.Gold, Span(t, 0.48f, 0.58f)).WithAlpha((0.35f + 0.65f * Span(t, 0.48f, 0.58f)) * fade);
            At(_a, Mathf.Lerp(-34f, 16f, move), Mathf.Sin(move * Mathf.PI) * 10f);
            _a.rectTransform.localScale = Vector3.one * (0.8f + 0.2f * move);
            _a.color = Bright(colour).WithAlpha(Span(t, 0.04f, 0.14f) * fade);
        }

        /// <summary>The shrine's beam climbs through the rarities, bursts, and an item stands in it.</summary>
        private void Shrine(float t)
        {
            Icon(_b, ref _bIcon, IconId.Shrine);
            Icon(_a, ref _aIcon, IconId.GearRing);
            float fade = 1f - Span(t, 0.9f, 1f);
            At(_b, 0f, -26f);
            _b.color = UiColors.Gold.WithAlpha(0.9f * fade);
            float climb = Span(t, 0.1f, 0.55f);
            int step = Mathf.Min(3, Mathf.FloorToInt(climb * 4f));
            var colour = Rarity(step);
            At(_beam, 0f, 16f);
            _beam.rectTransform.localScale = new Vector3(0.3f + 0.22f * step, 1f, 1f);
            _beam.color = colour.WithAlpha((0.3f + 0.15f * step) * (t > 0.1f ? 1f : 0f) * fade);
            float burst = Span(t, 0.55f, 0.75f);
            At(_ring, 0f, 14f);
            _ring.rectTransform.localScale = Vector3.one * (0.4f + 1.4f * burst);
            _ring.color = Rarity(3).WithAlpha(t > 0.55f ? 0.9f * (1f - burst) : 0f);
            float shown = Span(t, 0.55f, 0.66f);
            At(_a, 0f, 16f);
            _a.rectTransform.localScale = new Vector3(Mathf.Lerp(0.1f, 1f, shown), 1f, 1f);
            _a.color = Bright(Rarity(3)).WithAlpha(shown * fade);
        }

        /// <summary>A pack shakes, tears and gives up what it held.</summary>
        private void Pack(float t)
        {
            Icon(_b, ref _bIcon, IconId.Pack);
            Icon(_a, ref _aIcon, IconId.GearArmor);
            Icon(_c, ref _cIcon, IconId.GearBoots);
            float fade = 1f - Span(t, 0.9f, 1f);
            float shake = t > 0.15f && t < 0.45f ? Mathf.Sin(t * 110f) * 4f * Span(t, 0.15f, 0.45f) : 0f;
            float open = Span(t, 0.45f, 0.6f);
            At(_b, shake, -12f - open * 8f);
            _b.rectTransform.localScale = Vector3.one * (1.25f + 0.15f * Mathf.Sin(open * Mathf.PI));
            _b.color = UiColors.Gold.WithAlpha((1f - 0.75f * open) * fade);
            float fly = Smooth(Span(t, 0.48f, 0.78f));
            At(_a, -20f * fly, -6f + 34f * fly);
            At(_c, 22f * fly, -6f + 22f * fly);
            _a.rectTransform.localScale = Vector3.one * (0.4f + 0.45f * fly);
            _c.rectTransform.localScale = Vector3.one * (0.5f + 0.5f * fly);
            _a.color = Bright(Rarity(3)).WithAlpha(fly * fade);
            _c.color = Bright(Rarity(1)).WithAlpha(fly * fade);
            At(_ring, 0f, -6f);
            _ring.rectTransform.localScale = Vector3.one * (0.4f + 1.2f * open);
            _ring.color = UiColors.Gold.WithAlpha(t > 0.45f ? 0.8f * (1f - Span(t, 0.45f, 0.7f)) : 0f);
        }

        /// <summary>The bar wears down to nothing and the item goes dark; the forge mends it.</summary>
        private void Durability(float t)
        {
            Icon(_a, ref _aIcon, IconId.GearArmor);
            Icon(_c, ref _cIcon, IconId.Forge);
            float wear = Span(t, 0.06f, 0.5f);
            float mend = Smooth(Span(t, 0.68f, 0.82f));
            float share = t < 0.6f ? 1f - wear : mend;
            bool broken = share <= 0.001f;
            float width = 72f * _unit;
            _track.rectTransform.anchoredPosition = new Vector2(0f, -30f * _unit);
            _track.color = new Color(0.03f, 0.02f, 0.05f, 0.95f);
            _fill.rectTransform.anchoredPosition = new Vector2(-width * 0.5f, -30f * _unit);
            _fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.001f, width * share), _fill.rectTransform.sizeDelta.y);
            _fill.color = broken ? Color.clear : GearUi.DurabilityColor(share);
            float crack = t > 0.5f && t < 0.6f ? Mathf.Sin(t * 160f) * 3f : 0f;
            At(_a, crack, 10f);
            var whole = Bright(Rarity(2));
            _a.color = broken ? Color.Lerp(UiColors.Danger, Color.black, 0.35f) : Color.Lerp(Color.Lerp(UiColors.Danger, Color.black, 0.2f), whole, Mathf.Clamp01(share * 2f));
            float tap = Span(t, 0.6f, 0.82f);
            At(_c, 30f, 26f - Mathf.Abs(Mathf.Sin(tap * Mathf.PI * 3f)) * 8f);
            _c.rectTransform.localScale = Vector3.one * 0.8f;
            _c.color = UiColors.Gold.WithAlpha(t > 0.58f && t < 0.86f ? 1f : 0f);
        }

        /// <summary>The heir falls; what they carried sinks beside them and stays there.</summary>
        private void Body(float t)
        {
            Icon(_b, ref _bIcon, IconId.Skull);
            Icon(_a, ref _aIcon, IconId.GearSword);
            Icon(_c, ref _cIcon, IconId.Satchel);
            float fade = 1f - Span(t, 0.9f, 1f);
            At(_b, -14f, -18f);
            _b.color = UiColors.Parchment.WithAlpha(Span(t, 0.05f, 0.2f) * fade);
            float sink = Smooth(Span(t, 0.2f, 0.55f));
            At(_c, 22f, 30f - 44f * sink);
            _c.color = Color.Lerp(UiColors.Gold, UiColors.Faint, sink).WithAlpha(Span(t, 0.1f, 0.2f) * fade);
            _c.rectTransform.localScale = Vector3.one * 0.9f;
            At(_a, 4f, 32f - 40f * Smooth(Span(t, 0.3f, 0.65f)));
            _a.rectTransform.localEulerAngles = new Vector3(0, 0, -70f * Smooth(Span(t, 0.3f, 0.65f)));
            _a.color = Color.Lerp(Bright(Rarity(2)), Color.Lerp(Rarity(2), Color.black, 0.45f), Span(t, 0.5f, 0.7f)).WithAlpha(Span(t, 0.1f, 0.2f) * fade);
        }

        /// <summary>An item turns, a pale sheen sweeps across it and two stars twinkle; every third loop it is a Legendary.</summary>
        private void Shiny(float t, int loop)
        {
            var colour = loop % 3 == 2 ? Rarity(4) : Rarity(2);
            var gleam = ShinyGleam.Colour;
            Icon(_a, ref _aIcon, loop % 2 == 0 ? IconId.GearSword : IconId.GearRing);
            Icon(_b, ref _bIcon, IconId.Star);
            Icon(_c, ref _cIcon, IconId.Star);
            float fade = Span(t, 0f, 0.1f) * (1f - Span(t, 0.9f, 1f));
            _a.color = Bright(colour).WithAlpha(fade);
            _a.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * Mathf.PI * 2f));
            At(_ring, 0f, 0f);
            _ring.color = colour.WithAlpha(0.45f * fade);
            if (Motion.Reduced)
            {
                // Still: the item, its ring and the two stars, no sweep.
                At(_b, 30f, 30f);
                At(_c, -32f, -24f);
                _b.color = gleam.WithAlpha(0.8f * fade);
                _c.color = gleam.WithAlpha(0.6f * fade);
                return;
            }

            float sweep = Span(t, 0.2f, 0.6f);
            At(_beam, Mathf.Lerp(-40f, 40f, sweep), 0f);
            _beam.rectTransform.localEulerAngles = new Vector3(0, 0, -24f);
            _beam.rectTransform.localScale = new Vector3(0.45f, 1f, 1f);
            _beam.color = gleam.WithAlpha(0.7f * Mathf.Sin(sweep * Mathf.PI) * fade);
            float b = Mathf.Max(0f, Mathf.Sin(Span(t, 0.45f, 0.8f) * Mathf.PI));
            float c = Mathf.Max(0f, Mathf.Sin(Span(t, 0.6f, 0.95f) * Mathf.PI));
            At(_b, 30f, 30f);
            At(_c, -32f, -24f);
            _b.color = gleam.WithAlpha(b * fade);
            _c.color = gleam.WithAlpha(c * fade);
            _b.rectTransform.localScale = Vector3.one * (0.4f + 0.6f * b);
            _c.rectTransform.localScale = Vector3.one * (0.4f + 0.5f * c);
        }

        /// <summary>A candle for the shade laid to rest: the best item rises back, another fades away.</summary>
        private void Recovery(float t)
        {
            Icon(_b, ref _bIcon, IconId.Candle);
            Icon(_a, ref _aIcon, IconId.GearSword);
            Icon(_c, ref _cIcon, IconId.GearBoots);
            float fade = 1f - Span(t, 0.9f, 1f);
            At(_b, 0f, -24f);
            _b.color = UiColors.Parchment.WithAlpha(Span(t, 0.04f, 0.16f) * fade);
            float rise = Smooth(Span(t, 0.22f, 0.6f));
            At(_a, -16f, -14f + 42f * rise);
            _a.color = Bright(Rarity(3)).WithAlpha(rise * fade);
            At(_beam, -16f, 20f);
            _beam.rectTransform.localScale = new Vector3(0.5f, 1f, 1f);
            _beam.color = Rarity(3).WithAlpha(0.5f * rise * fade);
            float half = Smooth(Span(t, 0.3f, 0.55f));
            At(_c, 24f, -14f + 22f * half);
            _c.rectTransform.localScale = Vector3.one * 0.9f;
            _c.color = Bright(Rarity(0)).WithAlpha(half * (1f - Span(t, 0.55f, 0.72f)) * fade);
        }
    }
}
