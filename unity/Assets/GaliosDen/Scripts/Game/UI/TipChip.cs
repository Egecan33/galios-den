using System.Collections;
using GaliosDen.Core.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The small "New tip" chip of a good-to-know lesson (unity/DESIGN.md, "Pacing the lessons"): it slides in at
    /// the right edge for a few seconds, never pauses the game and never shows while a fight is on screen. A tap
    /// opens the lesson's card (with its spotlight, when the moment that offered it had one); left alone, the lesson
    /// stays unread and new in the Codex, and its chip may come back once at its next moment.
    /// </summary>
    public sealed class TipChip : MonoBehaviour
    {
        /// <summary>Chip size on the 1080-wide canvas.</summary>
        public static readonly Vector2 Size = new Vector2(560f, 116f);

        /// <summary>Height of the chip's centre as a share of the screen from the bottom: over the scene, clear of the header, the Hall's tabs and a fight's prompts.</summary>
        public const float Height = 0.6f;

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _chip;
        private CanvasGroup _group;
        private TextMeshProUGUI _title;
        private LessonCard _card;
        private Lesson _lesson;
        private Rect? _spot;
        private float _until;
        private Progression _family;

        /// <summary>The lesson on the chip now, or null.</summary>
        public Lesson Current => _lesson;

        /// <summary>The chip's rect (layout tests read it).</summary>
        public RectTransform Rect => _chip;

        /// <summary>True while a chip is up.</summary>
        public bool Visible => _lesson != null;

        /// <summary>Raised as any chip shows, with its lesson (the lesson timeline reads it).</summary>
        public static event System.Action<Lesson> Opened;

        /// <summary>Chips shown so far.</summary>
        public int Shown { get; private set; }

        /// <summary>
        /// Where the chip sits instead of its own spot, when the screen under it has a strip free of cards and
        /// controls (the Hall's open page gives its heading strip); null keeps the chip's own spot. The strip's own
        /// drawing (a heading) steps aside while the chip covers it.
        /// </summary>
        public System.Func<RectTransform> Lane;

        private RectTransform _laneTaken;
        private Vector2 _home;

        /// <summary>The card a tapped chip opened (tests read it).</summary>
        public LessonCard Card => _card;

        public static TipChip Create(UiContext ui, Progression family)
        {
            // Beside the overlay, not in it: raised over everything when it shows (the run summary raises itself over the overlay).
            var root = UiKit.Stretch(ui.Overlay.parent != null ? ui.Overlay.parent : ui.Overlay, "TipChip");
            var chip = root.gameObject.AddComponent<TipChip>();
            chip._ui = ui;
            chip._root = root;
            chip._family = family;
            chip.Build();
            LessonCard.TipOffered += chip.Offer;
            LessonCard.Opened += chip.CardOpened;
            return chip;
        }

        private void OnDestroy()
        {
            LessonCard.TipOffered -= Offer;
            LessonCard.Opened -= CardOpened;
        }

        /// <summary>A card took the screen: the chip steps aside (its lesson keeps its tip count; it may come back once).</summary>
        private void CardOpened(Lesson lesson)
        {
            if (!Visible) return;
            StopSlide();
            Hide();
        }

        private void Build()
        {
            _chip = _ui.Chrome.Panel(_root, "Chip", new Vector2(1f, Height), new Vector2(-Size.x * 0.5f - 24f, 0f), Size, PanelStyle.Row);
            _group = _chip.gameObject.AddComponent<CanvasGroup>();
            var kicker = _ui.Type.Text(_chip, "Kicker", "NEW TIP  ·  TAP TO READ", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(Size.x - 48f, 34f));
            kicker.color = UiColors.Gold;
            _title = _ui.Type.Text(_chip, "Title", "", TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(Size.x - 48f, 50f));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 26f;
            _title.fontSizeMax = _title.fontSize;
            var hit = _chip.GetComponent<Image>();
            if (hit == null) hit = _chip.gameObject.AddComponent<Image>();
            hit.raycastTarget = true;
            var button = _chip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Open);
            _home = _chip.anchoredPosition;
            _chip.gameObject.SetActive(false);
        }

        /// <summary>Puts the chip in the lane the screen gives now, or back on its own spot.</summary>
        private void Place()
        {
            var lane = Visible && Lane != null ? Lane() : null;
            if (lane != _laneTaken)
            {
                Uncover();
                _laneTaken = lane;
                if (lane != null) SetLaneAlpha(lane, 0f);
            }

            if (lane == null)
            {
                _chip.anchoredPosition = _home;
                return;
            }

            // Centred in the lane, kept to the lane's height (it is a strip above the cards).
            _chip.position = lane.TransformPoint(lane.rect.center);
        }

        private void Uncover()
        {
            if (_laneTaken != null) SetLaneAlpha(_laneTaken, 1f);
            _laneTaken = null;
        }

        private static void SetLaneAlpha(RectTransform lane, float alpha)
        {
            var group = lane.GetComponent<CanvasGroup>();
            if (group == null) group = lane.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;
        }

        private void LateUpdate()
        {
            if (Visible) Place();
        }

        /// <summary>A lesson held back at its moment: show its chip now (it is not a fight: the pacer queues those).</summary>
        public void Offer(Lesson lesson, Rect? spot)
        {
            if (lesson == null || _family == null || !_family.Tips || _family.Codex.HasLearned(lesson.Id)) return;
            if (Visible)
            {
                // One chip at a time: the newcomer waits its turn in the pacer's queue.
                if (lesson != _lesson) LessonCard.Pacer?.Requeue(lesson);
                return;
            }

            _lesson = lesson;
            _spot = spot;
            _until = Time.unscaledTime + (float)LessonPacer.TipSeconds;
            _title.text = lesson.Title;
            _family.TipShown(lesson);
            LessonCard.Pacer?.TipShown(lesson, LessonCard.PlayClock);
            Shown++;
            Opened?.Invoke(lesson);
            _chip.gameObject.SetActive(true);
            Place();
            _root.SetAsLastSibling();
            StopSlide();
            _slide = StartCoroutine(Slide());
        }

        private Coroutine _slide;

        private void StopSlide()
        {
            if (_slide != null) StopCoroutine(_slide);
            _slide = null;
        }

        private IEnumerator Slide()
        {
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                _group.alpha = t / 0.25f;
                yield return null;
            }

            _group.alpha = 1f;
            while (Time.unscaledTime < _until && _lesson != null)
            {
                // A fight starting under the chip takes it away: tips never share the screen with timing.
                if (LessonCard.MomentNow == LessonMoment.Fight) break;
                yield return null;
            }

            for (float t = 0f; t < 0.3f && _lesson != null; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / 0.3f;
                yield return null;
            }

            Hide();
        }

        private void Hide()
        {
            _lesson = null;
            _spot = null;
            Uncover();
            _chip.gameObject.SetActive(false);
        }

        /// <summary>The chip tapped: the lesson's card, read now.</summary>
        public void Open()
        {
            var lesson = _lesson;
            if (lesson == null) return;
            var spot = _spot;
            StopSlide();
            Hide();
            if (_card == null) _card = LessonCard.Create(_ui);
            // Read by choice: past the pacing gate, which would only hold a good-to-know card back again.
            var admit = _family.Admit;
            _family.Admit = null;
            _family.MarkLearned(lesson);
            _family.Admit = admit;
            StartCoroutine(ReadOnTop(lesson, spot));
        }

        /// <summary>The card over whatever is up (the run summary raises itself over the overlay the card lives in).</summary>
        private IEnumerator ReadOnTop(Lesson lesson, Rect? spot)
        {
            var overlay = _ui.Overlay;
            _restoreTo = overlay.GetSiblingIndex();
            overlay.SetAsLastSibling();
            StartCoroutine(KeepOnTop(overlay));
            yield return _card.Read(lesson, spot);
            if (overlay != null) overlay.SetSiblingIndex(Mathf.Min(_restoreTo, overlay.parent.childCount - 1));
        }

        private int _restoreTo;

        /// <summary>
        /// While the card is up, anything that puts the overlay back (a summary's own lesson step ending, a sheet coming
        /// forward) is undone, and where it was put is where the overlay goes back after the card.
        /// </summary>
        private IEnumerator KeepOnTop(Transform overlay)
        {
            yield return null;
            while (_card != null && _card.Showing && overlay != null)
            {
                int last = overlay.parent.childCount - 1;
                int at = overlay.GetSiblingIndex();
                if (at != last)
                {
                    _restoreTo = at;
                    overlay.SetAsLastSibling();
                }

                yield return null;
            }
        }

        /// <summary>Each frame: a queued tip goes out at the next calm moment.</summary>
        private void Update()
        {
            var pacer = LessonCard.Pacer;
            if (pacer == null || Visible || _family == null) return;
            var moment = LessonCard.MomentNow;
            var next = pacer.NextTip(moment, LessonCard.PlayClock);
            if (next == null) return;
            if (!_family.Tips || _family.Codex.HasLearned(next.Id) || _family.TipsShown(next) >= LessonPacer.TipShows)
            {
                pacer.Drop(next);
                return;
            }

            // A card up, or a sheet that must be answered, keeps the queue waiting.
            if (Time.timeScale == 0f) return;
            Offer(next, null);
        }
    }
}
