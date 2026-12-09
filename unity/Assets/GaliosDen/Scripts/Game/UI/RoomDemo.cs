using GaliosDen.Core.Meta;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A looping picture of a room's game, for its lesson card and its Codex
    /// entry: the cups trading places and the tap that finds the coin, a dart
    /// knocked back by a swipe, a chest hauled up on a held chain. It is drawn
    /// from the room's own sprites and shows the fingertip making the gesture.
    /// Runs on unscaled time, because the lesson card stops the clock.
    /// </summary>
    public sealed class RoomDemo : MonoBehaviour
    {
        /// <summary>How wide the picture is on a lesson card.</summary>
        public const float CardSize = 320f;

        /// <summary>The picture is laid out in a square this wide and scaled to the size asked for.</summary>
        private const float Unit = 110f;

        private const string ObjectName = "RoomDemo";
        private const float CupSize = 36f;
        private const float CupGap = 35f;
        private static readonly Color Bone = new Color(0.93f, 0.88f, 0.76f);
        private static readonly Color Hollow = new Color(0.1f, 0.06f, 0.12f, 0.92f);
        private static readonly Color Wood = new Color(0.66f, 0.4f, 0.2f);
        private static readonly Color Iron = new Color(0.17f, 0.14f, 0.2f);
        private static readonly Color Steel = new Color(0.66f, 0.68f, 0.75f);

        private MinigameId _room;
        private UiContext _ui;
        private RectTransform _stage;
        private readonly RectTransform[] _cups = new RectTransform[3];
        private RectTransform _chest;
        private Image _coin, _ring, _flash, _fill, _trail, _chain, _dart, _finger;

        /// <summary>The room this picture is of.</summary>
        public MinigameId Room => _room;

        /// <summary>True when <paramref name="lesson"/> is a room that has a picture.</summary>
        public static bool Has(Lesson lesson) => TryRoom(lesson, out _);

        private static bool TryRoom(Lesson lesson, out MinigameId room)
        {
            room = MinigameId.SkullCups;
            if (lesson == null || lesson.Kind != LessonKind.Room) return false;
            if (lesson.Id == LessonCatalog.RoomId(MinigameId.SkullCups)) room = MinigameId.SkullCups;
            else if (lesson.Id == LessonCatalog.RoomId(MinigameId.DartHall)) room = MinigameId.DartHall;
            else if (lesson.Id == LessonCatalog.RoomId(MinigameId.ChainHaul)) room = MinigameId.ChainHaul;
            else return false;
            return true;
        }

        /// <summary>The picture for <paramref name="lesson"/>, or null when the lesson has none.</summary>
        public static RoomDemo Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, float size, Lesson lesson)
        {
            if (!TryRoom(lesson, out var room)) return null;
            var rt = UiKit.Rect(parent, ObjectName, anchor, position, new Vector2(size, size));
            var demo = rt.gameObject.AddComponent<RoomDemo>();
            demo._room = room;
            demo._ui = ui;
            var centre = new Vector2(0.5f, 0.5f);
            ui.Chrome.Sprite(rt, "Plate", UiArt.Disc, centre, Vector2.zero, new Vector2(size, size), new Color(0.08f, 0.06f, 0.11f, 0.9f));
            demo._stage = UiKit.Rect(rt, "Stage", centre, Vector2.zero, new Vector2(Unit, Unit));
            demo._stage.localScale = Vector3.one * (size / Unit);
            demo.Build();
            demo.Draw(0f);
            return demo;
        }

        /// <summary>
        /// Puts the picture for <paramref name="lesson"/> on a lesson card, <paramref name="top"/> under the card's
        /// top edge, in place of the last one. Returns the height it takes (0 when the lesson has no picture).
        /// </summary>
        public static float OnCard(UiContext ui, RectTransform card, Lesson lesson, float top)
        {
            var old = card.Find(ObjectName);
            if (old != null)
            {
                // Out of the way at once: Destroy only lands at the end of the frame.
                old.name = "Gone";
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }

            var demo = Create(ui, card, new Vector2(0.5f, 1f), new Vector2(0f, -top - CardSize * 0.5f), CardSize, lesson);
            return demo == null ? 0f : CardSize + 28f;
        }

        private Image Piece(Transform parent, Sprite sprite, Vector2 size, Color color) =>
            _ui.Chrome.Sprite(parent, "Piece", sprite, new Vector2(0.5f, 0.5f), Vector2.zero, size, color);

        private void Build()
        {
            switch (_room)
            {
                case MinigameId.SkullCups:
                    _coin = Piece(_stage, ChallengeSprites.Dot, new Vector2(14f, 11f), UiColors.Gold);
                    for (int i = 0; i < _cups.Length; i++)
                    {
                        _cups[i] = UiKit.Rect(_stage, "Cup", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CupSize, CupSize));
                        Piece(_cups[i], ChallengeSprites.SkullCup, new Vector2(CupSize, CupSize), Bone);
                        Piece(_cups[i], ChallengeSprites.SkullFace, new Vector2(CupSize, CupSize), Hollow);
                    }

                    break;
                case MinigameId.DartHall:
                    _ring = Piece(_stage, UiArt.Ring, new Vector2(48f, 48f), UiColors.Ivory);
                    Piece(_stage, ChallengeSprites.Shield, new Vector2(24f, 24f), UiColors.Ivory);
                    _trail = Piece(_stage, UiArt.Pill, new Vector2(30f, 7f), UiColors.Gold);
                    _dart = Piece(_stage, ChallengeSprites.Dart, new Vector2(17f, 34f), UiColors.Ivory);
                    break;
                default:
                    Piece(_stage, UiArt.RingThick, new Vector2(38f, 38f), UiColors.Ivory.WithAlpha(0.22f)).rectTransform.anchoredPosition = new Vector2(0f, 30f);
                    _fill = Piece(_stage, UiArt.RingThick, new Vector2(38f, 38f), UiColors.Ivory);
                    _fill.rectTransform.anchoredPosition = new Vector2(0f, 30f);
                    _fill.type = Image.Type.Filled;
                    _fill.fillMethod = Image.FillMethod.Radial360;
                    _fill.fillOrigin = (int)Image.Origin360.Top;
                    _chain = Piece(_stage, UiArt.Pill, new Vector2(3f, 10f), Steel);
                    _chest = UiKit.Rect(_stage, "Chest", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
                    Piece(_chest, ChallengeSprites.Chest, new Vector2(38f, 38f), Wood);
                    Piece(_chest, ChallengeSprites.ChestBands, new Vector2(38f, 38f), Iron);
                    _ring = Piece(_stage, UiArt.Ring, new Vector2(28f, 28f), UiColors.Gold);
                    break;
            }

            _flash = Piece(_stage, UiArt.Ring, new Vector2(30f, 30f), UiColors.Gold.WithAlpha(0f));
            _finger = Piece(_stage, UiArt.Disc, new Vector2(14f, 14f), UiColors.Ivory);
        }

        private void Update() => Draw(Time.unscaledTime);

        private void Draw(float time)
        {
            switch (_room)
            {
                case MinigameId.SkullCups: ShowCups(time % 3.4f / 3.4f); break;
                case MinigameId.DartHall: ShowDart(time % 1.9f / 1.9f); break;
                default: ShowHaul(time % 3f / 3f, time); break;
            }
        }

        /// <summary>The coin shows under the middle cup, two cups trade places, and the fingertip finds it on the right.</summary>
        private void ShowCups(float t)
        {
            const float y = 2f;
            float show = 1f - Mathf.Clamp01((t - 0.12f) / 0.08f);
            float swap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.26f) / 0.26f));
            float found = Mathf.Clamp01((t - 0.7f) / 0.08f) * (1f - Mathf.Clamp01((t - 0.95f) / 0.05f));
            float arc = Mathf.Sin(swap * Mathf.PI) * 7f;
            float lift = 16f * Mathf.Max(show, found);
            float coinX = Mathf.Lerp(0f, CupGap, swap);
            _cups[0].anchoredPosition = new Vector2(-CupGap, y);
            _cups[1].anchoredPosition = new Vector2(coinX, y - arc + lift);
            _cups[2].anchoredPosition = new Vector2(Mathf.Lerp(CupGap, 0f, swap), y + arc);
            _coin.rectTransform.anchoredPosition = new Vector2(coinX, y - 13f);
            _coin.color = UiColors.Gold.WithAlpha(Mathf.Clamp01(lift / 6f));

            bool press = t >= 0.62f && t < 0.72f;
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.5f) / 0.12f));
            _finger.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(48f, -46f), new Vector2(CupGap + 4f, -20f), reach);
            _finger.rectTransform.localScale = Vector3.one * (press ? 0.75f : 1f);
            _finger.color = (press ? UiColors.Gold : UiColors.Ivory).WithAlpha(Mathf.Clamp01((t - 0.48f) / 0.06f) * (1f - Mathf.Clamp01((t - 0.86f) / 0.08f)));

            float pop = Mathf.Clamp01((t - 0.7f) / 0.2f);
            _flash.rectTransform.anchoredPosition = new Vector2(CupGap, y - 6f);
            _flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.5f, pop);
            _flash.color = UiColors.Gold.WithAlpha(t >= 0.7f ? 1f - pop : 0f);
        }

        /// <summary>A dart flies in from the right, and a swipe toward it knocks it back out.</summary>
        private void ShowDart(float t)
        {
            const float knock = 0.58f;
            bool hit = t >= knock;
            float fly = Mathf.Clamp01((t - 0.08f) / (knock - 0.08f));
            float off = Mathf.Clamp01((t - knock) / 0.25f);
            _dart.rectTransform.anchoredPosition = hit ? new Vector2(Mathf.Lerp(30f, 46f, off), 26f * off) : new Vector2(Mathf.Lerp(54f, 30f, fly), 0f);
            _dart.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f + (hit ? 500f * off : 0f));
            _dart.color = UiColors.Ivory.WithAlpha(t < 0.08f ? 0f : hit ? 1f - off : 1f);

            float swipe = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.36f) / 0.2f));
            float seen = Mathf.Clamp01((t - 0.24f) / 0.08f) * (1f - Mathf.Clamp01((t - 0.78f) / 0.1f));
            float x = Mathf.Lerp(-16f, 16f, swipe);
            _finger.rectTransform.anchoredPosition = new Vector2(x, -36f);
            _finger.color = UiColors.Ivory.WithAlpha(seen);
            _trail.rectTransform.anchoredPosition = new Vector2((x - 16f) * 0.5f, -36f);
            _trail.rectTransform.sizeDelta = new Vector2(Mathf.Max(7f, x + 16f), 7f);
            _trail.color = UiColors.Gold.WithAlpha(0.7f * swipe * seen);

            float pop = Mathf.Clamp01((t - knock) / 0.22f);
            _ring.color = Color.Lerp(UiColors.Gold, UiColors.Ivory, hit ? pop : 1f);
            _flash.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            _flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.3f, pop);
            _flash.color = UiColors.Gold.WithAlpha(hit ? 1f - pop : 0f);
        }

        /// <summary>Held, the gauge winds up and the chest climbs; the finger lets go near the top of the gauge, then holds again.</summary>
        private void ShowHaul(float t, float time)
        {
            bool held = (t > 0.06f && t < 0.4f) || (t > 0.54f && t < 0.84f);
            float tension = t < 0.06f ? 0f
                : t < 0.4f ? Mathf.Lerp(0f, 0.9f, (t - 0.06f) / 0.34f)
                : t < 0.54f ? Mathf.Lerp(0.9f, 0.5f, (t - 0.4f) / 0.14f)
                : t < 0.84f ? Mathf.Lerp(0.5f, 0.9f, (t - 0.54f) / 0.3f)
                : Mathf.Lerp(0.9f, 0f, Mathf.Clamp01((t - 0.84f) / 0.1f));
            float rise = t < 0.06f ? 0f
                : t < 0.4f ? 0.55f * (t - 0.06f) / 0.34f
                : t < 0.54f ? 0.55f
                : t < 0.84f ? Mathf.Lerp(0.55f, 1f, (t - 0.54f) / 0.3f)
                : 1f;

            _fill.fillAmount = tension;
            _fill.color = tension >= 0.55f ? UiColors.Gold : UiColors.Ivory;
            float shiver = tension > 0.8f ? Mathf.Sin(time * 60f) * 0.7f : 0f;
            float chestY = Mathf.Lerp(-33f, -7f, rise);
            _chest.anchoredPosition = new Vector2(shiver, chestY);
            float from = chestY + 15f;
            const float to = 12f;
            _chain.rectTransform.anchoredPosition = new Vector2(shiver * 0.5f, (from + to) * 0.5f);
            _chain.rectTransform.sizeDelta = new Vector2(3f, Mathf.Max(0f, to - from));

            var thumb = new Vector2(37f, -28f);
            _finger.rectTransform.anchoredPosition = thumb;
            _finger.rectTransform.localScale = Vector3.one * (held ? 0.8f : 1f);
            _finger.color = held ? UiColors.Gold : UiColors.Ivory;
            _ring.rectTransform.anchoredPosition = thumb;
            _ring.color = UiColors.Gold.WithAlpha(held ? 0.85f : 0.2f);

            float pop = Mathf.Clamp01((t - 0.84f) / 0.14f);
            _flash.rectTransform.anchoredPosition = new Vector2(0f, chestY);
            _flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.7f, pop);
            _flash.color = UiColors.Gold.WithAlpha(t >= 0.84f ? 1f - pop : 0f);
        }
    }
}
