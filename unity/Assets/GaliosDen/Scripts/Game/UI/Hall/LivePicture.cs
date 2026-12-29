using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small animated picture for a live lesson (the Hearth, deeds, House
    /// Rank, the rule of the day, fair and open boards, the wardrobe), in the
    /// style of <see cref="GestureDemo"/>: a dark disc with one icon and a
    /// moving detail. The lesson card and the Codex both show it. It runs on
    /// unscaled time (the lesson card pauses the game) and allocates nothing
    /// per frame.
    /// </summary>
    public sealed class LivePicture : MonoBehaviour
    {
        public const float DefaultSize = 120f;

        private static readonly Color[] Swatches =
        {
            HeroLooks.CrestColors[0], HeroLooks.CrestColors[1], HeroLooks.CrestColors[2], HeroLooks.CrestColors[3], HouseStyle.Hex(0xF1E9D2), HouseStyle.Hex(0xE8B23A),
        };

        private LiveLesson _kind;
        private float _size;
        private Image _icon, _ring, _bar, _barTrack, _check;
        private readonly Image[] _dots = new Image[7];
        private float _phase;

        public LiveLesson Showing => _kind;

        public static IconId IconFor(LiveLesson kind)
        {
            switch (kind)
            {
                case LiveLesson.Hearth: return IconId.Flame;
                case LiveLesson.Deeds: return IconId.Scroll;
                case LiveLesson.Rank: return IconId.Laurel;
                case LiveLesson.Mutator: return IconId.Twist;
                case LiveLesson.Boards: return IconId.Podium;
                case LiveLesson.Wardrobe: return IconId.Shield;
                case LiveLesson.HouseKey: return IconId.Globe;
                default: return IconId.Daily;
            }
        }

        /// <summary>The live lesson a lesson id names, or null.</summary>
        public static LiveLesson? KindOf(Lesson lesson)
        {
            if (lesson == null || lesson.Kind != LessonKind.Live) return null;
            foreach (LiveLesson kind in System.Enum.GetValues(typeof(LiveLesson)))
            {
                if (LessonCatalog.LiveId(kind) == lesson.Id) return kind;
            }

            return null;
        }

        public static LivePicture Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, LiveLesson kind, float size = DefaultSize)
        {
            var rt = UiKit.Rect(parent, "LivePicture", anchor, position, new Vector2(size, size));
            var picture = rt.gameObject.AddComponent<LivePicture>();
            picture._kind = kind;
            picture._size = size;
            picture._phase = Random.value * 2f;
            float k = size / DefaultSize;
            var plate = ui.Chrome.Sprite(rt, "Plate", UiArt.Disc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Color(0.08f, 0.06f, 0.11f, 0.92f));
            plate.raycastTarget = false;
            picture._ring = picture.Piece(ui, rt, UiArt.RingThick, Vector2.zero, new Vector2(size * 0.94f, size * 0.94f), UiColors.Gold);
            picture._ring.type = Image.Type.Filled;
            picture._ring.fillMethod = Image.FillMethod.Radial360;
            picture._ring.fillOrigin = (int)Image.Origin360.Top;
            picture._ring.fillAmount = 0f;
            picture._icon = ui.Chrome.Icon(rt, "Icon", IconFor(kind), new Vector2(0.5f, 0.5f), new Vector2(0, 8 * k), 58 * k, UiColors.Gold);
            picture._icon.raycastTarget = false;
            picture._barTrack = picture.Piece(ui, rt, UiArt.Pill, new Vector2(0, -34 * k), new Vector2(64 * k, 10 * k), new Color(1f, 1f, 1f, 0f));
            picture._bar = picture.Piece(ui, rt, UiArt.Pill, new Vector2(-32 * k, -34 * k), new Vector2(0, 10 * k), new Color(1f, 1f, 1f, 0f));
            picture._bar.rectTransform.pivot = new Vector2(0, 0.5f);
            picture._check = ui.Chrome.Icon(rt, "Check", IconId.Check, new Vector2(0.5f, 0.5f), new Vector2(30 * k, 30 * k), 30 * k, UiColors.Heal.WithAlpha(0f));
            picture._check.raycastTarget = false;
            for (int i = 0; i < picture._dots.Length; i++)
            {
                picture._dots[i] = picture.Piece(ui, rt, UiArt.Disc, new Vector2((i - 3) * 11f * k, -38 * k), new Vector2(8 * k, 8 * k), new Color(1f, 1f, 1f, 0f));
            }

            picture.Draw(0f);
            return picture;
        }

        private Image Piece(UiContext ui, RectTransform parent, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            var image = ui.Chrome.Sprite(parent, "Piece", sprite, new Vector2(0.5f, 0.5f), position, size, color);
            image.raycastTarget = false;
            return image;
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            bool still = Motion.Reduced;
            float k = _size / DefaultSize;
            var iconRt = _icon.rectTransform;
            iconRt.localScale = Vector3.one;
            iconRt.localRotation = Quaternion.identity;
            switch (_kind)
            {
                case LiveLesson.Hearth:
                {
                    // The flame flickers; seven days light one by one, the seventh brightest.
                    float flicker = still ? 1f : 1f + 0.06f * Mathf.Sin(time * 11f) + 0.04f * Mathf.Sin(time * 17.3f);
                    iconRt.localScale = new Vector3(1f, flicker, 1f);
                    _icon.color = Color.Lerp(UiColors.Gold, Palette.Flame, 0.5f + 0.5f * Mathf.Sin(time * 3f));
                    int lit = still ? 4 : Mathf.FloorToInt(time * 2.2f % 9f);
                    for (int i = 0; i < _dots.Length; i++)
                    {
                        bool on = i < lit;
                        _dots[i].color = on ? (i == 6 ? UiColors.Gold : Palette.Flame) : UiColors.Ivory.WithAlpha(0.18f);
                    }

                    break;
                }

                case LiveLesson.Deeds:
                {
                    // A bar fills, then a check pops beside the scroll.
                    float t = still ? 1f : time % 2.4f / 2.4f;
                    float fill = Mathf.Clamp01(t / 0.7f);
                    _barTrack.color = UiColors.Ivory.WithAlpha(0.18f);
                    _bar.color = fill >= 1f ? UiColors.Heal : UiColors.Gold;
                    _bar.rectTransform.sizeDelta = new Vector2(64 * k * fill, 10 * k);
                    float pop = fill >= 1f ? Mathf.Clamp01((t - 0.7f) / 0.1f) : 0f;
                    _check.color = UiColors.Heal.WithAlpha(pop);
                    _check.rectTransform.localScale = Vector3.one * (0.6f + 0.4f * pop);
                    break;
                }

                case LiveLesson.Rank:
                {
                    // The ring fills around the laurel, flashes, and starts again.
                    float t = still ? 0.75f : time % 2.6f / 2.6f;
                    _ring.fillAmount = Mathf.Clamp01(t / 0.8f);
                    _ring.color = t > 0.8f ? Color.Lerp(UiColors.Gold, Color.white, Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI)) : UiColors.Gold.WithAlpha(0.85f);
                    if (t > 0.8f && !still) iconRt.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI));
                    break;
                }

                case LiveLesson.Mutator:
                {
                    // The twist turns; its colour walks round the day's rules.
                    if (!still) iconRt.localRotation = Quaternion.Euler(0, 0, -time * 60f);
                    _icon.color = Color.Lerp(UiColors.Magic, UiColors.Gold, 0.5f + 0.5f * Mathf.Sin(time * 1.3f));
                    break;
                }

                case LiveLesson.Boards:
                {
                    // Two marks swap places on the podium: fair (gold) and open (teal).
                    float t = still ? 0f : Mathf.PingPong(time * 0.6f, 1f);
                    _dots[0].color = UiColors.Gold;
                    _dots[6].color = UiColors.Magic;
                    _dots[0].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-24f, 24f, t) * k, -40 * k);
                    _dots[6].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(24f, -24f, t) * k, -40 * k);
                    for (int i = 1; i < 6; i++) _dots[i].color = new Color(1f, 1f, 1f, 0f);
                    break;
                }

                case LiveLesson.Wardrobe:
                {
                    // The shield tries on colours.
                    float t = still ? 0f : time * 0.7f;
                    int a = Mathf.FloorToInt(t) % Swatches.Length;
                    int b = (a + 1) % Swatches.Length;
                    _icon.color = Color.Lerp(Swatches[a], Swatches[b], Mathf.SmoothStep(0f, 1f, t - Mathf.Floor(t)));
                    break;
                }

                case LiveLesson.HouseKey:
                {
                    // The key's four groups light up one after the other under the globe.
                    int written = still ? 4 : Mathf.FloorToInt(time * 1.6f % 6f);
                    for (int i = 0; i < _dots.Length; i++)
                    {
                        if (i < 4) _dots[i].rectTransform.anchoredPosition = new Vector2((i - 1.5f) * 15f * k, -38 * k);
                        _dots[i].color = i >= 4 ? new Color(1f, 1f, 1f, 0f) : i < written ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.18f);
                    }

                    break;
                }

                default:
                {
                    // Today: the sun turns slowly over three dots (gift, deeds, boards) that light in turn.
                    if (!still) iconRt.localRotation = Quaternion.Euler(0, 0, -time * 20f);
                    int on = still ? 3 : Mathf.FloorToInt(time * 1.5f % 4f);
                    for (int i = 0; i < _dots.Length; i++)
                    {
                        bool used = i >= 2 && i <= 4;
                        _dots[i].color = !used ? new Color(1f, 1f, 1f, 0f) : (i - 2 < on ? UiColors.Gold : UiColors.Ivory.WithAlpha(0.2f));
                    }

                    break;
                }
            }
        }
    }
}
