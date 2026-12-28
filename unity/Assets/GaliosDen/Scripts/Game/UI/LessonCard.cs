using System.Collections;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The first meeting with a mechanic: the game stops, the screen dims around the thing being taught
    /// (the enemy, a HUD button) and a card explains it in two or three lines. A tap closes it, and the
    /// family never sees that card again (the Codex keeps it to read). Runs on unscaled time.
    /// </summary>
    public sealed class LessonCard : MonoBehaviour
    {
        /// <summary>Dim around the spotlight hole.</summary>
        private static readonly Color Dim = new Color(0.02f, 0.01f, 0.04f, 0.8f);

        /// <summary>The card cannot be closed before this, so a tap meant for the fight does not skip it.</summary>
        public const float MinRead = 0.8f;

        /// <summary>The secret boss's picture at the top of his card, and the room it takes.</summary>
        private const float PictureSize = 150f;
        private const float PictureRoom = PictureSize + 22f;

        private UiContext _ui;
        private RectTransform _root;
        private SpotlightDim _dim;
        private Image _frame;
        private RectTransform _card;
        private TextMeshProUGUI _kicker, _title, _verb, _body, _next;
        private CanvasGroup _nextGroup;
        private RectTransform _verbPlate;
        private KeyRow _verbKeys, _nextKeys;
        private RectTransform _livePicture;
        private PactVisual _visual;
        private RectTransform _eventPicture;
        private bool _tapped;
        private Vector2? _tapAt;

        /// <summary>
        /// A card whose light falls on a control the player is meant to press next (a Hall tab): a closing tap
        /// inside the light also presses that control, so the tap the card invites is never swallowed.
        /// </summary>
        public bool TapThrough { get; set; }

        /// <summary>Controls pressed through the light since the card was made (tests).</summary>
        public int TappedThrough { get; private set; }
        private CanvasGroup _group;
        private WrathPortrait _picture;
        private FamilyDemo _familyPicture;
        private GearDemo _demo;

        /// <summary>Height a lesson's picture adds to the card, between the verb and the lines.</summary>
        private const float PictureBlock = 268f;

        /// <summary>True when the card up now (or the last one) carried a moving picture of what it teaches.</summary>
        public bool Pictured { get; private set; }

        /// <summary>The picture on the card: a small looping demo (gear lessons have one each); null before the first.</summary>
        public GearDemo GearPicture => _demo;

        // TimeFx owns Time.timeScale and rewrites it every frame, so the card pauses through it.
        private TimeFx _clock;

        /// <summary>True while a card is up (tests and the playtest bridge read it).</summary>
        public bool Showing { get; private set; }

        /// <summary>The title of the last card shown.</summary>
        public string LastTitle { get; private set; }

        public int Shown { get; private set; }

        /// <summary>Whether first-time cards may show (the Tips switch); the director sets it. Null: always.</summary>
        public static System.Func<bool> TipsOn { get; set; }

        /// <summary>Seconds after which a card closes by itself (the autopilot reading with <c>?lessons=1</c>); 0 waits for a tap.</summary>
        public static float AutoRead { get; set; }

        /// <summary>Raised as any card opens, with its lesson (tests and the lesson timeline read it).</summary>
        public static event System.Action<Lesson> Opened;

        // ---------- Pacing (unity/DESIGN.md, "Pacing the lessons") ----------

        /// <summary>The budget on interruptions; null (screens built alone in tests) shows every card.</summary>
        public static LessonPacer Pacer { get; set; }

        /// <summary>Where the player is now: a fight, a calm moment or the Hall (set by the director).</summary>
        public static System.Func<LessonMoment> Moment { get; set; }

        /// <summary>The family, for the tips each lesson has had.</summary>
        public static Progression Family { get; set; }

        /// <summary>A held-back good-to-know lesson's tip, with the spot its card would have lit (TipChip shows it).</summary>
        public static event System.Action<Lesson, Rect?> TipOffered;

        private static readonly System.Collections.Generic.Dictionary<string, PaceVerdict> Held = new System.Collections.Generic.Dictionary<string, PaceVerdict>();

        /// <summary>Seconds of play: game time, which stands still while a card is up.</summary>
        public static double PlayClock => Time.time;

        public static LessonMoment MomentNow => Moment?.Invoke() ?? LessonMoment.Calm;

        /// <summary>
        /// The gate <see cref="Progression.Admit"/> asks just before a card: true lets it show (counted when it opens);
        /// false holds it back and <see cref="Show"/> stands down, offering a tip for a good-to-know lesson.
        /// </summary>
        public static bool Admit(Lesson lesson)
        {
            if (Pacer == null || lesson == null || Family == null) return true;
            var verdict = Pacer.Ask(lesson, MomentNow, PlayClock, Family.TipsShown(lesson));
            if (verdict == PaceVerdict.Card)
            {
                Held.Remove(lesson.Id);
                return true;
            }

            Held[lesson.Id] = verdict;
            return false;
        }

        /// <summary>Cards held back by the pacer so far (tests read it).</summary>
        public static int HeldBack { get; private set; }

        private bool _reading;

        /// <summary>The player asked for this lesson (a tapped tip): the card shows whatever the budget says.</summary>
        public IEnumerator Read(Lesson lesson, Rect? spot)
        {
            _reading = true;
            try
            {
                var show = Show(lesson, spot);
                while (show.MoveNext()) yield return show.Current;
            }
            finally
            {
                _reading = false;
            }
        }

        /// <summary>Cards this one would have shown with the tips on (tests).</summary>
        public int Skipped { get; private set; }

        /// <summary>The moving picture on the last card, when its kind has one (the pact's cards do).</summary>
        public PactVisual Visual => _visual;

        /// <summary>The picture's size on the card, when a lesson has one.</summary>
        public static readonly Vector2 EventPictureSize = new Vector2(320f, 160f);

        /// <summary>
        /// The picture on the card being shown (or shown last), or null. Den
        /// events, genes and the later elite traits bring one
        /// (<see cref="DenPicture.ForLesson"/>); the older lessons have none
        /// and their cards are laid out as before.
        /// </summary>
        public RectTransform EventPicture => _eventPicture;

        private float _previousScale = 1f;
        private bool _holding;
        private int _tick;

        /// <summary>
        /// The card runs on its caller's coroutine. If the caller goes away while the card is up (the heir picker
        /// closed under it), nothing would ever take it down and the game would stay frozen under it: it lets go here.
        /// </summary>
        private void Update()
        {
            if (Showing && _root.rect.size != _laidOut) Layout(); // the window changed shape under the card
            // Frames, not seconds: a long frame (a hitch, a screenshot, the app coming back) must not count as the caller gone.
            if (!Showing || Time.frameCount - _tick <= 3) return;
            Down();
        }

        /// <summary>The scene goes with the card still up: nothing keeps counting it, or the clock it held.</summary>
        private void OnDestroy()
        {
            Up.Remove(this);
            LetGo();
        }

        /// <summary>Stops the game under the card, on a layer of its own: a pause that opens or closes meanwhile stays what it is.</summary>
        private void StopGame()
        {
            if (_holding) return;
            _holding = true;
            _previousScale = Time.timeScale;
            if (_clock != null) _clock.Hold();
            else Time.timeScale = 0f;
        }

        private void LetGo()
        {
            if (!_holding) return;
            _holding = false;
            if (_clock != null) _clock.Release();
            else Time.timeScale = _previousScale;
        }

        /// <summary>Takes the card off the screen and lets the game go.</summary>
        private void Down()
        {
            _root.gameObject.SetActive(false);
            LetGo();
            Showing = false;
            Up.Remove(this);
        }

        /// <summary>The cards on screen now, so asking costs nothing on the screens that ask every frame.</summary>
        private static readonly System.Collections.Generic.List<LessonCard> Up = new System.Collections.Generic.List<LessonCard>();

        /// <summary>Whether any lesson card is up (the keyboard and the autopilot leave the screen behind it alone).</summary>
        public static bool AnyShowing
        {
            get
            {
                for (int i = 0; i < Up.Count; i++)
                    if (Up[i] != null && Up[i].isActiveAndEnabled) return true;
                return false;
            }
        }

        public static LessonCard Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "LessonCard");
            var card = root.gameObject.AddComponent<LessonCard>();
            card._ui = ui;
            card._root = root;
            card._group = root.gameObject.AddComponent<CanvasGroup>();
            card._clock = FindFirstObjectByType<TimeFx>();
            card.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => card.Showing, () => card.Continue());
            return card;
        }

        private void Build()
        {
            _dim = UiKit.Rect(_root, "Dim", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<SpotlightDim>();
            _dim.color = Dim;
            _dim.raycastTarget = false; // the tap layer above covers the whole glass

            _frame = _ui.Chrome.Sprite(_root, "Spotlight", UiArt.RingThick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200), UiColors.Gold);
            _frame.raycastTarget = false;

            // The whole screen is the "continue" button once the card has been up long enough to read.
            var hit = UiKit.Image(SafeArea.BleedOut(UiKit.Stretch(_root, "Tap")), null, new Color(0, 0, 0, 0), false, true);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => _tapped = true);
            hit.gameObject.AddComponent<TapSpot>().Card = this;

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 620));
            var top = new Vector2(0.5f, 1f);
            _kicker = _ui.Type.Text(_card, "Kicker", "NEW", TextStyle.Caption, top, new Vector2(0, -56), new Vector2(880, 40));
            _kicker.color = UiColors.Gold;
            _title = _ui.Type.Text(_card, "Title", "", TextStyle.Heading, top, new Vector2(0, -122), new Vector2(900, 80));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 64;
            _verbPlate = _ui.Chrome.Sprite(_card, "VerbPlate", UiArt.Pill, top, new Vector2(0, -200), new Vector2(300, 62), Palette.Hex(0x453459), true).rectTransform;
            _verb = _ui.Type.Text(_verbPlate, "Verb", "", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 56));
            _verb.color = UiColors.Gold;
            _verb.fontSize = 34;
            _verb.textWrappingMode = TextWrappingModes.NoWrap;
            _verbKeys = KeyRow.Create(_card, "VerbKeys", 60f, LayVerb);
            _verbKeys.Rect.anchorMin = _verbKeys.Rect.anchorMax = top;
            _livePicture = UiKit.Rect(_card, "Picture", top, new Vector2(0, -330), new Vector2(150, 150));
            _body = _ui.Type.Text(_card, "Body", "", TextStyle.BodyStrong, top, new Vector2(0, -372), new Vector2(880, 280));
            TextPipe.On(_body).Tied = true;
            _body.fontSize = 36;
            _body.color = UiColors.Ivory;
            _body.lineSpacing = 6f;
            // The one thing to do, on a plate of its own: gold, once the card has been up long enough to read.
            var plate = _ui.Chrome.Sprite(_card, "NextPlate", UiArt.Pill, new Vector2(0.5f, 0f), new Vector2(0, 68), new Vector2(460, 76), UiColors.Gold, true);
            plate.raycastTarget = false;
            _nextGroup = plate.gameObject.AddComponent<CanvasGroup>();
            _nextGroup.blocksRaycasts = false;
            _next = _ui.Type.Text(plate.rectTransform, "Next", "TAP TO CONTINUE", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 56));
            _next.color = UiColors.InkDark;
            _next.fontSize = 34;
            _next.textWrappingMode = TextWrappingModes.NoWrap;
            _nextKeys = KeyRow.Create(plate.rectTransform, "NextKeys", 52f, LayNext);
            _nextKeys.Show(new[] { GaliosDen.Game.Challenges.KeySign.Confirm });
        }

        /// <summary>The verb and, while keys are in use, the keys that answer it beside it, centred together.</summary>
        private void LayVerb()
        {
            if (_verbKeys == null) return;
            float room = _verbKeys.Width > 0f ? _verbKeys.Width + 16f : 0f;
            float y = _verbPlate.anchoredPosition.y;
            _verbPlate.anchoredPosition = new Vector2(-room * 0.5f, y);
            _verbKeys.Rect.anchoredPosition = new Vector2(-room * 0.5f + _verbPlate.sizeDelta.x * 0.5f + 16f, y);
        }

        /// <summary>TAP TO CONTINUE, or the key and CONTINUE.</summary>
        private void LayNext()
        {
            if (_nextKeys == null) return;
            float room = _nextKeys.Width > 0f ? _nextKeys.Width + 16f : 0f;
            _next.text = room > 0f ? "CONTINUE" : "TAP TO CONTINUE";
            float words = TextPipe.Preferred(_next, _next.text).x;
            ((RectTransform)_nextGroup.transform).sizeDelta = new Vector2(Mathf.Max(420f, words + room + 96f), 76f);
            _next.rectTransform.anchoredPosition = new Vector2(room * 0.5f, 0f);
            _nextKeys.Rect.anchoredPosition = new Vector2(-(words + room) * 0.5f, 0f);
        }

        /// <summary>
        /// Shows <paramref name="lesson"/> with the screen dimmed around <paramref name="spot"/>
        /// (screen pixels; null dims everything) and waits for a tap. <paramref name="extra"/> is an
        /// optional last line, such as a room's stakes in this floor's numbers.
        /// </summary>
        public IEnumerator Show(Lesson lesson, Rect? spot, string extra = null)
        {
            if (lesson == null) yield break;
            // The one gate for every first-time card: with the Tips switch off nothing dims, spotlights or
            // pauses; the caller goes on at once (Progression.MarkLearned has noted the lesson as skipped).
            if (TipsOn != null && !TipsOn())
            {
                Skipped++;
                yield break;
            }

            if (!_reading && Held.TryGetValue(lesson.Id, out var held))
            {
                // The pacer held this card back at the gate (Progression.MarkLearned): no card, maybe a tip.
                Held.Remove(lesson.Id);
                HeldBack++;
                if (held == PaceVerdict.Tip) TipOffered?.Invoke(lesson, spot);
                yield break;
            }

            if (Pacer != null) Pacer.CardShown(MomentNow, PlayClock);

            // A sheet that must be answered first (the house naming at first launch) is never covered by a
            // lesson: the card waits until it closes, so neither hides the other and no reading time is lost.
            // So does a second lesson while this card still teaches the first, and any lesson under the pause sheet.
            while (Showing || UnderPause || SheetOrder.Covered(_root, SheetOrder.Layer.Lesson)) yield return null;

            Showing = true;
            Up.Add(this);
            Shown++;
            Opened?.Invoke(lesson);
            LastTitle = lesson.Title;
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Lesson);

            // The secret boss's card opens with his picture; everything else moves down to make room.
            // The living family's lessons open with their own small picture.
            bool wrath = lesson.Boss.HasValue && BossCatalog.IsSecret(lesson.Boss.Value);
            bool family = FamilyDemo.For(lesson.Picture).HasValue;
            bool pictured = wrath || family;
            float head = pictured ? PictureRoom : 0f;
            if (wrath && _picture == null) _picture = WrathPortrait.Create(_ui, _card, new Vector2(0.5f, 1f), new Vector2(0, -30f - PictureSize * 0.5f), PictureSize);
            if (_picture != null) _picture.gameObject.SetActive(wrath);
            if (_familyPicture != null) Destroy(_familyPicture.gameObject);
            _familyPicture = family ? FamilyDemo.Create(_ui, _card, new Vector2(0.5f, 1f), new Vector2(0, -30f - PictureSize * 0.5f), PictureSize, lesson) : null;
            _kicker.rectTransform.anchoredPosition = new Vector2(0, -56f - head);
            _title.rectTransform.anchoredPosition = new Vector2(0, -122f - head);
            _verbPlate.anchoredPosition = new Vector2(0, -200f - head);

            _kicker.text = KickerFor(lesson.Kind);
            _title.text = lesson.Title.ToUpperInvariant();
            _verb.text = lesson.Verb;
            _verbPlate.sizeDelta = new Vector2(Mathf.Max(220f, TextPipe.Preferred(_verb, lesson.Verb).x + 80f), 62f);
            _verbKeys.Show(KeyGuide.For(lesson));
            var body = new System.Text.StringBuilder();
            foreach (var line in lesson.Lines)
            {
                if (body.Length > 0) body.Append('\n');
                body.Append(line);
            }

            if (!string.IsNullOrEmpty(extra)) body.Append('\n').Append("<color=#E8C46A>").Append(extra).Append("</color>");
            _body.text = body.ToString();
            // Live lessons carry a small moving picture between the verb and the text.
            for (int i = _livePicture.childCount - 1; i >= 0; i--) Destroy(_livePicture.GetChild(i).gameObject);
            var live = LivePicture.KindOf(lesson);
            float pictureHeight = 0f;
            if (live.HasValue)
            {
                LivePicture.Create(_ui, _livePicture, new Vector2(0.5f, 0.5f), Vector2.zero, live.Value, 150f);
                pictureHeight = 170f;
            }

            // A lesson about something found between fights shows that thing's mark, the one its Codex shelf uses.
            bool discovery = !live.HasValue && lesson.Kind == LessonKind.Discovery;
            if (discovery)
            {
                var which = (DiscoveryLesson)System.Enum.Parse(typeof(DiscoveryLesson), lesson.Id.Substring(lesson.Id.IndexOf(':') + 1));
                _ui.Chrome.Medallion(_livePicture, "Mark", new Vector2(0.5f, 0.5f), Vector2.zero, 140f, CodexShelves.DiscoveryIcon(which), Palette.Hex(0x2A2240), UiColors.Gold);
                pictureHeight = 170f;
            }

            _livePicture.anchoredPosition = new Vector2(0, -330f - head);
            _livePicture.gameObject.SetActive(live.HasValue || discovery);
            pictureHeight += PactPicture(lesson);
            // A room with a picture of its game shows it between the verb and the words.
            pictureHeight += RoomDemo.OnCard(_ui, _card, lesson, 246f + head);

            // A gear lesson shows what it is about: the drop in its beam, a bar wearing down, a pack tearing open.
            float bodyTop = 246f + head + pictureHeight;
            Pictured = GearDemo.TryFor(lesson, out var picture);
            var demoAt = new Vector2(0, -bodyTop - PictureBlock * 0.5f + 8f);
            if (Pictured)
            {
                if (_demo == null) _demo = GearDemo.Create(_ui, _card, new Vector2(0.5f, 1f), demoAt, 240f, picture);
                else _demo.Set(picture);
                ((RectTransform)_demo.transform).anchoredPosition = demoAt;
                bodyTop += PictureBlock;
            }

            if (_demo != null) _demo.gameObject.SetActive(Pictured);

            // A den event, a later gene or a later elite trait brings its picture between the verb and the words.
            if (_eventPicture != null)
            {
                _eventPicture.gameObject.SetActive(false);
                Destroy(_eventPicture.gameObject);
                _eventPicture = null;
            }

            _eventPicture = DenPicture.ForLesson(_ui, _card, lesson, Vector2.zero, EventPictureSize);
            bool eventPictured = _eventPicture != null;
            if (eventPictured)
            {
                _eventPicture.anchorMin = _eventPicture.anchorMax = new Vector2(0.5f, 1f);
                _eventPicture.pivot = new Vector2(0.5f, 0.5f);
                _eventPicture.anchoredPosition = new Vector2(0f, -bodyTop - EventPictureSize.y * 0.5f);
                bodyTop += EventPictureSize.y + 22f;
            }

            float bodyHeight = Mathf.Max(Pictured || eventPictured ? 110f : 160f, TextPipe.Preferred(_body, _body.text, 880f, 0f).y);
            _body.rectTransform.sizeDelta = new Vector2(880f, bodyHeight);
            _body.rectTransform.anchoredPosition = new Vector2(0, -bodyTop - bodyHeight * 0.5f);
            float cardHeight = bodyTop + bodyHeight + 142f;
            LayNext();
            _card.sizeDelta = new Vector2(960f, cardHeight);

            // Kept in the column's own units: they hold when the window changes shape under an open card.
            _hole = spot.HasValue && ToLocal(spot.Value, out var hole) ? hole : (Rect?)null;
            _cardHeight = cardHeight;
            Layout();

            _tick = Time.frameCount;
            StopGame();
            _tapped = false;
            _tapAt = null;
            _nextGroup.alpha = 0f;
            var group = _group;
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / 0.2f;
                _tick = Time.frameCount;
                yield return null;
            }

            group.alpha = 1f;
            float age = 0.2f;
            while ((age < MinRead || !_tapped) && Showing)
            {
                if (age < MinRead) _tapped = false;
                age += Time.unscaledDeltaTime;
                if (AutoRead > 0f && age >= Mathf.Max(MinRead, AutoRead)) _tapped = true;
                _tick = Time.frameCount;
                // It comes in and then breathes; with Reduced Motion it only comes in, and the ring stands still.
                float shown = Mathf.Clamp01((age - MinRead) / 0.2f);
                _nextGroup.alpha = Motion.Reduced ? shown : shown * (0.92f + 0.08f * Mathf.Sin(age * 4f));
                float pulse = Motion.Reduced ? 1f : 1f + 0.04f * Mathf.Sin(age * 5f);
                _frame.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                yield return null;
            }

            // Let go by Update (a caller that stopped running it and came back is not expected, but never wait on a hidden card).
            if (!Showing) yield break;
            _ui.Play(UiCue.Tab);
            for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.15f;
                _tick = Time.frameCount;
                yield return null;
            }

            Down();
            PressThrough();
            // A beat before the game moves, so the closing tap is not read as a parry.
            yield return new WaitForSecondsRealtime(0.25f);
            // Paused while the card was up (P, or the app left): what the lesson was for waits for RESUME.
            while (UnderPause) yield return null;
        }

        /// <summary>The player paused the game; a lesson he asked for himself (a tapped tip) does not wait for that.</summary>
        private bool UnderPause => !_reading && _clock != null && _clock.Paused;

        /// <summary>With <see cref="TapThrough"/>, a closing tap inside the light presses what lies under it.</summary>
        private void PressThrough()
        {
            if (!TapThrough || !_tapAt.HasValue || !_hole.HasValue) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, _tapAt.Value, null, out var at) || !_hole.Value.Contains(at)) return;
            var events = EventSystem.current;
            if (events == null) return;
            var data = new PointerEventData(events) { position = _tapAt.Value, button = PointerEventData.InputButton.Left };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            events.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
                if (target == null) continue;
                data.pointerCurrentRaycast = hit;
                data.pointerPress = target;
                ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
                TappedThrough++;
                return;
            }
        }

        /// <summary>Where the closing tap landed (screen pixels), read before the button's click.</summary>
        private sealed class TapSpot : MonoBehaviour, IPointerDownHandler
        {
            public LessonCard Card;

            public void OnPointerDown(PointerEventData eventData) => Card._tapAt = eventData.position;
        }

        /// <summary>Escape or Android's back: the same as a tap, so it continues once the card has been up <see cref="MinRead"/>.</summary>
        public void Continue()
        {
            if (Showing) _tapped = true;
        }

        /// <summary>The picture slot of the card (tests).</summary>
        public RectTransform Picture => _livePicture;

        /// <summary>The pact's cards carry a picture under the verb: the Blight sigil, or the bounty chest. Returns the height it takes.</summary>
        private float PactPicture(Lesson lesson)
        {
            if (_visual != null) Destroy(_visual.gameObject);
            _visual = null;
            if (lesson.Kind != LessonKind.Pact) return 0f;
            var extra = lesson.Id == LessonCatalog.PactId(PactLesson.Bounty) ? PactVisual.Extra.Bounty : PactVisual.Extra.Sigil;
            _visual = PactVisual.Create(_ui, _card, new Vector2(0.5f, 1f), new Vector2(0, -246f - 72f), extra, 128f);
            return 150f;
        }

        /// <summary>The small line over a card's title, by the kind of lesson.</summary>
        public static string KickerFor(LessonKind kind)
        {
            switch (kind)
            {
                case LessonKind.Attack: return "NEW ATTACK";
                case LessonKind.Trait: return "NEW TRAIT";
                case LessonKind.Room: return "NEW ROOM";
                case LessonKind.Mode: return "NEW MODE";
                case LessonKind.Gear: return "GEAR";
                case LessonKind.Boss: return "NEW BOSS";
                case LessonKind.Live: return "GABALIO'S DEN TODAY";
                case LessonKind.Pact: return "THE PACT";
                case LessonKind.Family: return "THE FAMILY";
                case LessonKind.Event: return "NEW EVENT";
                case LessonKind.Gene: return "NEW GENE";
                case LessonKind.Discovery: return "SOMETHING NEW";
                default: return "HOW IT WORKS";
            }
        }

        private Rect? _hole;
        private float _cardHeight;
        private Vector2 _laidOut;

        /// <summary>The middle of the spotlight's hole from the middle of the screen, in canvas units; null when the card stands alone.</summary>
        public Vector2? HoleCenter => _hole?.center;

        /// <summary>Dims around the spot (a round hole with a gold ring) and puts the card in the other half of the screen.</summary>
        private void Layout()
        {
            _laidOut = _root.rect.size;
            float h = _laidOut.y;
            float cardHeight = _cardHeight;
            if (_hole.HasValue)
            {
                var hole = _hole.Value;
                float d = Mathf.Max(hole.width, hole.height) * 1.08f;
                _frame.gameObject.SetActive(true);
                _frame.rectTransform.anchoredPosition = hole.center;
                _frame.rectTransform.sizeDelta = new Vector2(d, d);
                // Light up to the inside of the ring; the dark begins under it.
                _dim.Open(hole.center, d * 0.42f, d * 0.03f);
                // The card goes to the half of the screen the spotlight is not in, clear of its ring.
                float y = hole.center.y < 0f
                    ? Mathf.Min(h / 2 - cardHeight / 2 - 180f, hole.center.y + d / 2 + cardHeight / 2 + 40f)
                    : Mathf.Max(-h / 2 + cardHeight / 2 + 420f, hole.center.y - d / 2 - cardHeight / 2 - 40f);
                _card.anchoredPosition = new Vector2(0, y);
            }
            else
            {
                _dim.Close();
                _frame.gameObject.SetActive(false);
                _card.anchoredPosition = new Vector2(0, -h * 0.05f);
            }
        }

        /// <summary>A screen-pixel rect in this overlay's local units (origin at the centre).</summary>
        private bool ToLocal(Rect screen, out Rect local)
        {
            bool a = RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.min, null, out var min);
            bool b = RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.max, null, out var max);
            local = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return a && b;
        }

        /// <summary>The screen rect of a world point seen by <paramref name="camera"/>, <paramref name="radius"/> pixels around it.</summary>
        public static Rect? AroundWorld(Camera camera, Vector3 world, float radius)
        {
            if (camera == null) return null;
            var p = camera.WorldToScreenPoint(world);
            if (p.z <= 0f) return null;
            return new Rect(p.x - radius, p.y - radius, radius * 2f, radius * 2f);
        }

        /// <summary>The screen rect of a HUD element on the overlay canvas, padded.</summary>
        public static Rect? AroundUi(RectTransform target, float pad)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return null;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x - pad, corners[0].y - pad, corners[2].x + pad, corners[2].y + pad);
        }
    }
}
