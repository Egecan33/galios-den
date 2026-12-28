using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Hall's first tab: the heir's card ("Generation 7, Selin the Bard")
    /// with one big DESCEND, and a row of mode cards above it with lock hints.
    /// It leaves the middle of the screen to the heir standing by the fire.
    /// </summary>
    public sealed class DescendPage : HallPage
    {
        /// <summary>Every card and the tile row keep the same side edges.</summary>
        private const float PageWidth = 1080f - UiSpace.Edge * 2f;

        /// <summary>The air under the lowest card, and between the cards.</summary>
        private const float Foot = 18f;
        private const float CardGap = 20f;

        private const float CardHeight = 500f;
        private const float ModeHeight = 168f;

        /// <summary>Four tiles fill the row from edge to edge; the next one peeks in from the right.</summary>
        private const float ModeWidth = (PageWidth - UiSpace.Gap * 3f) / 4f;

        /// <summary>The heir card's text column: right of the portrait, to the card's inner edge.</summary>
        private const float TextLeft = 256f;
        private const float TextWidth = PageWidth - TextLeft - UiSpace.Edge;
        private const float ChipHeight = 56f;

        /// <summary>The chips may shrink this far before one is left out.</summary>
        private const float ChipShrink = 0.9f;

        /// <summary>DESCEND's middle above the card's lower edge: the same air under it as beside it.</summary>
        private const float DescendY = 104f;

        /// <summary>The pact's control: a full-width bar directly above DESCEND, tall enough for a thumb.</summary>
        private const float PactHeight = 104f;
        private const float PactGap = 14f;

        /// <summary>The card of a descent that waits below, where the mode strip stands.</summary>
        private const float ResumeHeight = 318f;

        /// <summary>DESCEND's words while a descent waits: no other run starts until it is continued or abandoned.</summary>
        public const string WaitingLock = "Continue or abandon the descent below first";

        private RectTransform _card;
        private CanvasGroup _cardGroup;
        private Portrait _portrait;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _line;
        private RectTransform _chips;
        private readonly List<GameObject> _chipObjects = new List<GameObject>();
        private RectTransform _curseChip;
        private CarvedButton _descend;
        private CarvedButton _boardButton;
        private DailyBoardView _board;
        private TodayBanner _today;
        private TodaySheet _sheet;
        private readonly List<ModeCard> _modes = new List<ModeCard>();
        private RectTransform _modeContent;
        private GameModeId _selected = GameModeId.Bloodline;
        private RectTransform _modeStrip;
        private CarvedButton _pact;
        private PactSheet _pactSheet;
        private float _cardHeight = CardHeight;

        private RectTransform _resume;
        private CanvasGroup _resumeGroup;
        private Medallion _resumeIcon;
        private TextMeshProUGUI _resumeKicker;
        private TextMeshProUGUI _resumeName;
        private TextMeshProUGUI _resumeWhere;
        private CarvedButton _continue;
        private CarvedButton _abandon;
        private AbandonQuestion _question;
        private RunSnapshot _waiting;
        private Heir _waitingHeir;

        /// <summary>The descent that waits below (saved when the game closed mid-run), or null.</summary>
        public RunSnapshot Waiting => _waiting;

        /// <summary>The card offering to continue it (hidden when nothing waits).</summary>
        public RectTransform ResumeCard => _resume;

        public CarvedButton ContinueButton => _continue;

        public CarvedButton AbandonButton => _abandon;

        /// <summary>The "where" line on the card: "Bloodline · Floor 3 · Room 2 of 5".</summary>
        public string WhereLine => _resumeWhere != null ? _resumeWhere.text : string.Empty;

        /// <summary>True while "Abandon this descent?" is asked.</summary>
        public bool AbandonAsking => _question != null && _question.Asking;

        /// <summary>CONTINUE pressed: the director takes the descent up again.</summary>
        public event Action ContinueRun;

        /// <summary>ABANDON pressed and confirmed: the director drops the descent.</summary>
        public event Action AbandonRun;

        public GameModeId Selected => _selected;

        /// <summary>Explain each mode the first time it is chosen (off for the autopilot).</summary>
        public bool LessonsOn { get; set; } = true;

        private LessonCard _lessonCard;

        /// <summary>The card that explains a mode, once one has been shown.</summary>
        public LessonCard LessonCard => _lessonCard;

        public CarvedButton DescendButton => _descend;

        /// <summary>The small line over the heir's name ("GENERATION I · BAYRAK" in the Bloodline mode).</summary>
        public string KickerLine => _kicker.text;

        /// <summary>The heir's name as the card shows it.</summary>
        public string HeirLine => _name.text;

        /// <summary>The Today banner at the top of the page.</summary>
        public TodayBanner TodayBanner => _today;

        /// <summary>The Today sheet, once it has been opened.</summary>
        public TodaySheet TodaySheet => _sheet;

        /// <summary>The "Pact of Damnation" bar above DESCEND (hidden where the pact does not apply).</summary>
        public CarvedButton PactButton => _pact;

        /// <summary>The pact's sheet, once it has been opened.</summary>
        public PactSheet PactSheet => _pactSheet;

        /// <summary>True when the selected mode takes the pact and the family has opened it.</summary>
        public bool PactShown => _pact != null && _pact.gameObject.activeSelf;

        /// <summary>Today's board, once it has been opened.</summary>
        public DailyBoardView Board => _board;

        /// <summary>Tapped the heir's card: the director opens the story card.</summary>
        public event Action<Heir> HeirTapped;

        protected override void Build()
        {
            UiKit.SubCanvas(Root, true);
            _card = Ui.Chrome.Panel(Root, "HeirCard", new Vector2(0.5f, 0f), new Vector2(0, Foot + CardHeight * 0.5f), new Vector2(PageWidth, CardHeight));
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            var tap = _card.gameObject.AddComponent<Button>();
            var hit = _card.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            tap.targetGraphic = hit;
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() =>
            {
                if (Family == null) return;
                Ui.Play(UiCue.Click);
                HeirTapped?.Invoke(CardHeir());
            });

            var topLeft = new Vector2(0, 1);
            _portrait = Ui.Chrome.Portrait(_card, "Portrait", topLeft, new Vector2(132, -138), 184);
            _kicker = Ui.Type.Text(_card, "Kicker", "GENERATION I", TextStyle.Label, topLeft, new Vector2(TextLeft, -76), new Vector2(TextWidth, 40), TextAlignmentOptions.Left);
            _kicker.color = UiColors.Gold;
            _kicker.fontSize = UiSpace.MinText;
            _kicker.characterSpacing = 4f;
            _kicker.textWrappingMode = TextWrappingModes.NoWrap;
            _kicker.overflowMode = TextOverflowModes.Ellipsis;
            _name = Ui.Type.Text(_card, "Name", "", TextStyle.Heading, topLeft, new Vector2(TextLeft, -132), new Vector2(TextWidth, 70), TextAlignmentOptions.Left);
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 36;
            _name.fontSizeMax = 58;
            _line = Ui.Type.Text(_card, "ClassLine", "", TextStyle.Body, topLeft, new Vector2(TextLeft, -188), new Vector2(TextWidth, 48), TextAlignmentOptions.Left);
            _line.overflowMode = TextOverflowModes.Ellipsis;
            foreach (var text in new[] { _kicker, _name, _line }) text.rectTransform.pivot = new Vector2(0, 0.5f);

            // The chips have the card's whole width, under the portrait, in line with DESCEND's edges.
            _chips = UiKit.Rect(_card, "Chips", topLeft, new Vector2(UiSpace.Edge, -284), new Vector2(PageWidth - UiSpace.Edge * 2f, ChipHeight), new Vector2(0, 0.5f));

            _descend = Ui.Chrome.Button(_card, "Descend", "DESCEND", new Vector2(0.5f, 0f), new Vector2(0, DescendY), new Vector2(PageWidth - UiSpace.Edge * 2f, 136), ButtonKind.Primary, Press, IconId.Descend);
            _descend.LockedTap += Ui.Deny;

            _pact = Ui.Chrome.Button(_card, "Pact", "PACT OF DAMNATION", new Vector2(0.5f, 0f), new Vector2(0, DescendY + 68 + PactGap + PactHeight * 0.5f), new Vector2(PageWidth - UiSpace.Edge * 2f, PactHeight),
                ButtonKind.Secondary, OpenPact, IconId.Blight);
            _pact.gameObject.SetActive(false);

            // Daily Den only: today's board against the rival houses.
            _boardButton = Ui.Chrome.Button(_card, "Board", "BOARD", new Vector2(1f, 1f), new Vector2(-UiSpace.Edge - 116, -84), new Vector2(232, 88), ButtonKind.Secondary, OpenBoard);
            _boardButton.gameObject.SetActive(false);

            BuildModes();
            BuildResume();

            // The live side's door: a banner at the very top, under the header, far from DESCEND.
            _today = TodayBanner.Create(Ui, Root);
            _today.Tapped += () => OpenToday();
        }

        // ---------- A descent that waits below ----------

        private void BuildResume()
        {
            _resume = Ui.Chrome.Panel(Root, "Resume", new Vector2(0.5f, 0f), new Vector2(0, Foot + CardHeight + CardGap + ResumeHeight * 0.5f), new Vector2(PageWidth, ResumeHeight));
            _resumeGroup = _resume.gameObject.AddComponent<CanvasGroup>();
            var topLeft = new Vector2(0, 1);
            _resumeIcon = Ui.Chrome.Medallion(_resume, "Icon", topLeft, new Vector2(98, -100), 116, IconId.Descend, Palette.Hex(0x2C2337), UiColors.Gold);
            _resumeKicker = Ui.Type.Text(_resume, "Kicker", "IN THE DEN", TextStyle.Label, topLeft, new Vector2(176 + 380, -52), new Vector2(760, 40), TextAlignmentOptions.Left);
            _resumeKicker.color = UiColors.Gold;
            _resumeKicker.fontSize = UiSpace.MinText;
            _resumeKicker.characterSpacing = 4f;
            _resumeName = Ui.Type.Text(_resume, "Name", "", TextStyle.Heading, topLeft, new Vector2(176 + 380, -102), new Vector2(760, 56), TextAlignmentOptions.Left);
            _resumeName.textWrappingMode = TextWrappingModes.NoWrap;
            _resumeName.enableAutoSizing = true;
            _resumeName.fontSizeMin = 30;
            _resumeName.fontSizeMax = 44;
            _resumeWhere = Ui.Type.Text(_resume, "Where", "", TextStyle.Body, topLeft, new Vector2(176 + 380, -150), new Vector2(760, 40), TextAlignmentOptions.Left);
            _resumeWhere.fontSize = 32;
            _resumeWhere.color = TypeKit.Parchment;
            _resumeWhere.textWrappingMode = TextWrappingModes.NoWrap;
            _resumeWhere.overflowMode = TextOverflowModes.Ellipsis;

            // CONTINUE wide and bright; ABANDON smaller and to the side, and it asks first.
            _continue = Ui.Chrome.Button(_resume, "Continue", "CONTINUE", new Vector2(0, 0f), new Vector2(40 + 310, 86), new Vector2(620, 112), ButtonKind.Primary, PressContinue, IconId.Descend);
            _abandon = Ui.Chrome.Button(_resume, "Abandon", "ABANDON", new Vector2(1, 0f), new Vector2(-40 - 143, 86), new Vector2(286, 112), ButtonKind.Danger, AskAbandon, IconId.Close);
            _resume.gameObject.SetActive(false);
        }

        /// <summary>
        /// Shows the card for a descent that waits below (<paramref name="snapshot"/>
        /// with its heir), or takes it away with null. While it shows, the mode
        /// strip and the pact step aside and DESCEND is locked.
        /// </summary>
        public void SetWaiting(RunSnapshot snapshot, Heir heir)
        {
            _waiting = snapshot;
            _waitingHeir = snapshot != null ? heir : null;
            if (snapshot == null && _question != null) _question.Dismiss();
            if (Family != null) Refresh();
        }

        /// <summary>Where the waiting descent stands, in the card's words: "Bloodline · Floor 3 · Room 2 of 5".</summary>
        public static string WhereOf(RunSnapshot snapshot)
        {
            if (snapshot == null) return string.Empty;
            if (!Enum.TryParse(snapshot.mode, out GameModeId mode) || !Enum.IsDefined(typeof(GameModeId), mode)) mode = GameModeId.Bloodline;
            var rules = ModeCatalog.RulesFor(mode);
            string name = ModeCatalog.Get(mode).Name;
            var pending = snapshot.PendingAction();
            int floor;
            int room;
            bool gate = false;
            if (pending == RunPending.Start)
            {
                floor = Math.Max(1, snapshot.startFloor);
                room = 1;
            }
            else if (pending == RunPending.Descend)
            {
                floor = snapshot.floor + 1;
                room = 1;
            }
            else if (snapshot.phase == nameof(RunPhase.FloorCleared))
            {
                floor = snapshot.floor;
                room = 0;
                gate = true;
            }
            else
            {
                floor = snapshot.floor;
                room = snapshot.slot + 1;
            }

            string where = $"{name}  ·  Floor {floor}";
            if (gate) return where + "  ·  At the gate";
            if (mode == GameModeId.BossRush) return where;
            return rules.Endless ? where + $"  ·  Room {room}" : where + $"  ·  Room {room} of {Balance.FloorSize}";
        }

        private void RefreshResume()
        {
            bool show = _waiting != null;
            _resume.gameObject.SetActive(show);
            _modeStrip.gameObject.SetActive(!show);
            _descend.SetLocked(show ? WaitingLock : null);
            if (!show) return;

            var heir = _waitingHeir ?? Family.Bloodline.Current;
            _resumeName.text = heir != null ? heir.Title : string.Empty;
            Ui.Type.Gold(_resumeName, glow: false);
            _resumeWhere.text = WhereOf(_waiting);
            _resumeKicker.text = _waiting.resumes > 0 ? $"IN THE DEN  ·  RESUMED {_waiting.resumes}" : "IN THE DEN";
            if (Enum.TryParse(_waiting.mode, out GameModeId mode)) _resumeIcon.Set(Lexicon.ModeIcon(mode), Palette.Hex(0x2C2337), UiColors.Gold);
            _resume.anchoredPosition = new Vector2(0, Foot + _cardHeight + CardGap + ResumeHeight * 0.5f);
            var lesson = LessonCatalog.For(BasicLesson.Continue);
            if (NeedsLesson(lesson) && isActiveAndEnabled) StartCoroutine(TeachResume(lesson));
        }

        private System.Collections.IEnumerator TeachResume(Lesson lesson)
        {
            if (_lessonCard == null) _lessonCard = LessonCard.Create(Ui);
            Family.MarkLearned(lesson);
            yield return new WaitForSecondsRealtime(0.45f);
            if (_waiting == null) yield break;
            yield return _lessonCard.Show(lesson, LessonCard.AroundUi(_resume, 14f));
        }

        /// <summary>CONTINUE: the descent is taken up where it was saved.</summary>
        public void PressContinue()
        {
            if (_waiting == null || AbandonAsking || (_lessonCard != null && _lessonCard.Showing)) return;
            if (_sheet != null && _sheet.Showing) _sheet.Hide();
            Ui.Play(UiCue.Click);
            ContinueRun?.Invoke();
        }

        /// <summary>ABANDON: asks first; nothing is dropped until <see cref="ConfirmAbandon"/>.</summary>
        public void AskAbandon()
        {
            if (_waiting == null) return;
            if (_question == null)
            {
                _question = AbandonQuestion.Create(Ui, Ui.Overlay);
                _question.Confirmed += () => AbandonRun?.Invoke();
            }

            _question.Ask((_waitingHeir ?? Family?.Bloodline.Current)?.Name);
        }

        /// <summary>The player said yes: the descent is dropped, as the pause menu's ABANDON RUN drops one.</summary>
        public void ConfirmAbandon()
        {
            if (AbandonAsking) _question.Yes();
        }

        public void CancelAbandon()
        {
            if (AbandonAsking) _question.No();
        }

        /// <summary>Opens the Today sheet over the Hall.</summary>
        public void OpenToday(TodaySheet.Page page = TodaySheet.Page.Today)
        {
            if (Family == null) return;
            if (_sheet == null) _sheet = TodaySheet.Create(Ui);
            _sheet.LessonsOn = LessonsOn;
            _sheet.Show(Family, page);
        }

        private void BuildModes()
        {
            // The strip runs from one side of the screen to the other, however wide; its tiles start on the card's edge.
            var strip = UiKit.Rect(Root, "Modes", new Vector2(0.5f, 0f), new Vector2(0, Foot + CardHeight + CardGap + ModeHeight * 0.5f), new Vector2(0, ModeHeight + 24));
            strip.anchorMin = Vector2.zero;
            strip.anchorMax = new Vector2(1f, 0f);
            _modeStrip = strip;
            var mask = strip.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(0, -20, 0, -20);
            mask.softness = new Vector2Int((int)(UiSpace.Edge - UiSpace.Gap), 0); // the peeking tile fades out at the screen's edge
            var hit = strip.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            _modeContent = UiKit.Rect(strip, "Content", new Vector2(0, 0.5f), Vector2.zero, new Vector2(100, ModeHeight), new Vector2(0, 0.5f));
            var scroll = strip.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = strip;
            scroll.content = _modeContent;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.decelerationRate = 0.1f;

            foreach (var info in ModeCatalog.All) _modes.Add(ModeCard.Create(Ui, _modeContent, info, Vector2.zero, new Vector2(ModeWidth, ModeHeight), Pick));
            LayoutModes();
        }

        /// <summary>Puts the first tile on the card's left edge: screens squarer than the reference are wider than 1080 units.</summary>
        private void LayoutModes()
        {
            if (_modeContent == null) return;
            float side = Mathf.Max(UiSpace.Edge, (Root.rect.width - PageWidth) * 0.5f);
            float x = side;
            foreach (var card in _modes)
            {
                ((RectTransform)card.transform).anchoredPosition = new Vector2(x + ModeWidth * 0.5f, 0f);
                x += ModeWidth + UiSpace.Gap;
            }

            _modeContent.sizeDelta = new Vector2(x - UiSpace.Gap + side, ModeHeight);
        }

        private void OnRectTransformDimensionsChange() => LayoutModes();

        public override void Refresh()
        {
            if (Family == null) return;
            _today.Refresh(Family);
            if (_sheet != null && _sheet.Showing) _sheet.Refresh();
            if (!Family.IsModeUnlocked(_selected)) _selected = GameModeId.Bloodline;
            foreach (var mode in _modes) mode.Refresh(Family.IsModeUnlocked(mode.Id), mode.Id == _selected);

            var heir = CardHeir();
            bool daily = _selected == GameModeId.DailyDen;
            bool waiting = Family.NeedsHeir && !daily;
            var bloodline = Family.Bloodline;
            var crest = HeroLooks.Crest(bloodline.Current.Look);

            Lexicon.Paint(_portrait, heir);
            _portrait.SetGlow(crest, 0.35f);
            _portrait.SetDim(waiting ? 0.45f : 1f);

            var info = ModeCatalog.Get(_selected);
            if (daily)
            {
                int best = Family.DailyBest(TodayKey(Family));
                _kicker.text = best > 0 ? $"TODAY'S DEN  ·  BEST {best}" : "TODAY'S DEN";
            }
            else if (_selected != GameModeId.Bloodline)
            {
                _kicker.text = info.Name.ToUpperInvariant() + "  ·  GENERATION " + Lexicon.Roman(heir.Generation);
            }
            else
            {
                _kicker.text = "GENERATION " + Lexicon.Roman(heir.Generation) + "  ·  " + Names.Upper(bloodline.FamilyName, Family.Language);
            }

            if (waiting)
            {
                _name.text = "The family waits";
                Ui.Type.Solid(_name, TypeKit.Ivory);
                _line.text = "Choose who goes down next";
            }
            else
            {
                _name.text = heir.Title;
                Ui.Type.Gold(_name, glow: false);
                var cls = heir.ClassInfo;
                string might = daily || !Family.Bloodline.TryGet(heir.Id, out var member) || member != heir ? null : FamilyWords.Might(Family.Might(heir));
                _line.text = _selected == GameModeId.Bloodline || daily
                    ? $"{cls.Name}  ·  Ability: {cls.AbilityName}" + (might != null ? "  ·  " + might : string.Empty)
                    : info.Description;
            }

            // A mode other than the family's own says its rules here: three readable lines rather than one cut short.
            bool rules = !waiting && !daily && _selected != GameModeId.Bloodline;
            _kicker.rectTransform.anchoredPosition = new Vector2(TextLeft, rules ? -58f : -76f);
            _name.rectTransform.anchoredPosition = new Vector2(TextLeft, rules ? -108f : -132f);
            _line.rectTransform.anchoredPosition = new Vector2(TextLeft, rules ? -194f : -188f);
            _line.rectTransform.sizeDelta = new Vector2(TextWidth, rules ? 114f : 48f);
            _line.textWrappingMode = rules ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            _line.enableAutoSizing = true;
            _line.fontSizeMin = UiSpace.MinText;
            _line.fontSizeMax = rules ? 32f : 34f;

            BuildChips(heir, waiting);

            string label;
            IconId icon;
            if (waiting)
            {
                label = "WHO GOES DOWN?";
                icon = IconId.Nursery;
            }
            else if (daily)
            {
                label = "ENTER TODAY'S DEN";
                icon = IconId.Daily;
            }
            else if (_selected == GameModeId.Bloodline)
            {
                label = "DESCEND";
                icon = IconId.Descend;
            }
            else
            {
                label = "BEGIN " + info.Name.ToUpperInvariant();
                icon = Lexicon.ModeIcon(_selected);
            }

            _descend.SetIcon(icon);
            _descend.SetLabel(label);
            _boardButton.gameObject.SetActive(daily && _waiting == null);
            RefreshPact(waiting || _waiting != null);
            RefreshResume();
            // The BOARD button takes the card's top-right corner, so the heading narrows beside it.
            float width = _boardButton.gameObject.activeSelf ? TextWidth - 232f - UiSpace.Gap : TextWidth;
            _kicker.rectTransform.sizeDelta = new Vector2(width, _kicker.rectTransform.sizeDelta.y);
            _name.rectTransform.sizeDelta = new Vector2(width, _name.rectTransform.sizeDelta.y);
        }

        /// <summary>
        /// Shows the pact's bar where the pact applies (Bloodline, Boss Rush,
        /// the Gauntlet) once the Bone Colossus has fallen in a Bloodline run, and grows the card to make
        /// room for it so DESCEND stays at the bottom.
        /// </summary>
        private void RefreshPact(bool waiting)
        {
            bool show = Family.PactOpen && ModeCatalog.RulesFor(_selected).PactApplies && !waiting;
            _pact.gameObject.SetActive(show);
            float height = show ? CardHeight + PactHeight + PactGap : CardHeight;
            if (!Mathf.Approximately(height, _cardHeight))
            {
                _cardHeight = height;
                _card.sizeDelta = new Vector2(_card.sizeDelta.x, height);
                _card.anchoredPosition = new Vector2(0, Foot + height * 0.5f);
                _modeStrip.anchoredPosition = new Vector2(0, Foot + height + CardGap + ModeHeight * 0.5f);
            }

            if (!show) return;
            var pact = PactRules.InMode(Family.SwornPact, ModeCatalog.RulesFor(_selected));
            int blight = pact.Blight;
            _pact.SetLabel(blight > 0 ? $"PACT OF DAMNATION  ·  {PactArt.BlightLabel(blight)}" : "PACT OF DAMNATION");
            _pact.SetFace(blight > 0 ? Color.Lerp(PactArt.Face, PactArt.BlightColor(blight), 0.25f) : Palette.Hex(0x2C2337));
            var lesson = LessonCatalog.For(PactLesson.Opened);
            if (NeedsLesson(lesson) && isActiveAndEnabled) StartCoroutine(TeachPact(lesson));
        }

        /// <summary>Opens the pact's sheet over the Hall.</summary>
        public void OpenPact()
        {
            if (Family == null || !Family.PactOpen) return;
            Ui.Play(UiCue.Click);
            if (_pactSheet == null)
            {
                _pactSheet = PactSheet.Create(Ui);
                _pactSheet.Changed += Refresh;
                _pactSheet.Closed += () => Motion.Punch(_pact.Rect, 0.04f, 0.22f);
            }

            _pactSheet.Show(Family, _selected);
        }

        private System.Collections.IEnumerator TeachPact(Lesson lesson)
        {
            if (_lessonCard == null) _lessonCard = LessonCard.Create(Ui);
            Family.MarkLearned(lesson);
            // A beat for the card's entrance, so the spotlight finds the bar where it settles.
            yield return new WaitForSecondsRealtime(0.45f);
            yield return _lessonCard.Show(lesson, LessonCard.AroundUi(_pact.Rect, 14f));
        }

        /// <summary>Opens today's board over the Hall.</summary>
        public void OpenBoard()
        {
            if (Family == null) return;
            Ui.Play(UiCue.Click);
            if (_board == null) _board = DailyBoardView.Create(Ui);
            _board.Show(Family, "House " + Family.Bloodline.FamilyName);
        }

        private void BuildChips(Heir heir, bool waiting)
        {
            foreach (var go in _chipObjects) Destroy(go);
            _chipObjects.Clear();
            if (waiting) return;

            float x = 0f;
            const float height = ChipHeight;
            float whole = _chips.sizeDelta.x;

            // The curse chip keeps its place at the end of the row however many genes the heir has.
            RectTransform cursed = null;
            int curses = _selected != GameModeId.DailyDen ? Family.Curses.Active.Count : 0;
            string bonus = curses > 0 ? Lexicon.Signed(Family.Curses.TotalGoldBonusPercent) + " gold" : null;
            if (curses > 0) cursed = Ui.Chrome.Chip(_chips, "Curses", bonus, IconId.Curses, UiColors.Danger, new Vector2(0, 0.5f), Vector2.zero, height);
            float most = whole / ChipShrink;
            float limit = cursed != null ? most - cursed.sizeDelta.x - 12f : most;
            int shown = 0;
            var genes = heir.Genes;
            for (int i = 0; i < genes.Count; i++)
            {
                var gene = GeneCatalog.Get(genes[i]);
                var chip = Ui.Chrome.Chip(_chips, "Gene", gene.Name, Lexicon.KindIcon(gene.Kind), Lexicon.KindColor(gene.Kind), new Vector2(0, 0.5f), Vector2.zero, height);
                if (!Place(chip, ref x, limit)) break;
                shown++;
            }

            foreach (var combo in heir.Combos)
            {
                var info = GeneComboCatalog.Get(combo);
                var chip = Ui.Chrome.Chip(_chips, "Combo", info.Name, IconId.Combo, UiColors.Magic, new Vector2(0, 0.5f), Vector2.zero, height);
                if (!Place(chip, ref x, limit)) break;
                shown++;
            }

            if (shown == 0)
            {
                var chip = Ui.Chrome.Chip(_chips, "Plain", "No genes: a clean slate", IconId.Star, TypeKit.Parchment, new Vector2(0, 0.5f), Vector2.zero, height);
                Place(chip, ref x, limit);
            }

            if (cursed != null)
            {
                // With room to spare the chip also says how many curses are on.
                float brief = cursed.sizeDelta.x;
                Ui.Chrome.SetChip(cursed, $"{curses} {(curses == 1 ? "curse" : "curses")} {bonus}", IconId.Curses, UiColors.Danger);
                if (x + cursed.sizeDelta.x > whole) Ui.Chrome.SetChip(cursed, bonus, IconId.Curses, UiColors.Danger);
                Place(cursed, ref x, Mathf.Max(most, x + brief));
            }

            // The family's pact title, a quiet trophy on the heir's card.
            string title = Family.Pact.Title;
            if (title != null && ModeCatalog.RulesFor(_selected).PactApplies)
            {
                var chip = Ui.Chrome.Chip(_chips, "PactTitle", title, IconId.Feats, PactArt.Blight, new Vector2(0, 0.5f), Vector2.zero, height);
                Place(chip, ref x, whole);
            }

            float row = x - 12f;
            _chips.localScale = Vector3.one * (row > whole ? whole / row : 1f);
        }

        private bool Place(RectTransform chip, ref float x, float limit)
        {
            float width = chip.sizeDelta.x;
            if (x + width > limit && x > 0f)
            {
                Destroy(chip.gameObject);
                return false;
            }

            chip.pivot = new Vector2(0, 0.5f);
            chip.anchoredPosition = new Vector2(x, 0);
            _chipObjects.Add(chip.gameObject);
            x += width + 12f;
            return true;
        }

        public override void Shown()
        {
            Motion.Move(_card, new Vector2(0, Foot + _cardHeight * 0.5f - 60f), new Vector2(0, Foot + _cardHeight * 0.5f), 0.4f, Ease.OutBackSoft);
            Motion.Fade(_cardGroup, 0f, 1f, 0.25f);
            for (int i = 0; i < _modes.Count; i++) _modes[i].Enter(0.06f + i * 0.035f);
            Motion.Scale(_portrait.GetComponent<RectTransform>(), 0.7f, 1f, 0.45f, Ease.OutBack, 0.12f);
        }

        private Heir CardHeir()
        {
            if (_waiting != null && _waitingHeir != null) return _waitingHeir;
            if (_selected == GameModeId.DailyDen)
            {
                var today = Family.Live.Today;
                return DailyDen.HeirFor(DailyDen.SeedFor(today.Year, today.Month, today.Day), Family.Names);
            }

            return Family.Bloodline.Current;
        }

        /// <summary>Today's Daily Den key: the UTC day, the same one the live side counts.</summary>
        public static int TodayKey(Progression family) => family != null ? family.Live.TodayKey : DailyDen.TodayKey(null);

        private void Pick(GameModeId mode)
        {
            if (Family == null || _waiting != null) return;
            if (!Family.IsModeUnlocked(mode))
            {
                var card = _modes.Find(m => m.Id == mode);
                if (card != null) card.Shake();
                Ui.Deny("Locked: " + ModeCatalog.Get(mode).UnlockText);
                return;
            }

            if (mode == _selected) return;
            Ui.Play(UiCue.Click);
            _selected = mode;
            Refresh();
            var picked = _modes.Find(m => m.Id == mode);
            if (picked != null) Motion.Punch((RectTransform)picked.transform, 0.05f, 0.2f);
            Motion.Punch(_card, 0.02f, 0.2f);
            var lesson = LessonCatalog.For(mode);
            if (NeedsLesson(lesson)) StartCoroutine(Teach(lesson, mode, null));
        }

        private bool NeedsLesson(Lesson lesson) =>
            LessonsOn && Family != null && lesson != null && !Family.HasLearned(lesson) && (_lessonCard == null || !_lessonCard.Showing);

        /// <summary>Shows a mode's lesson with its card in the spotlight, then runs <paramref name="then"/>.</summary>
        private System.Collections.IEnumerator Teach(Lesson lesson, GameModeId mode, Action then)
        {
            if (_lessonCard == null) _lessonCard = LessonCard.Create(Ui);
            Family.MarkLearned(lesson);
            var modeCard = _modes.Find(m => m.Id == mode);
            var spot = modeCard != null ? LessonCard.AroundUi((RectTransform)modeCard.transform, 14f) : (Rect?)null;
            yield return _lessonCard.Show(lesson, spot);
            then?.Invoke();
        }

        /// <summary>Selects a mode from code (tests, the autopilot).</summary>
        public void Choose(GameModeId mode)
        {
            _selected = mode;
            Refresh();
        }

        private void Press()
        {
            if (Family == null || _waiting != null) return;
            if (_sheet != null && _sheet.Showing) _sheet.Hide();
            if (Family.NeedsHeir && _selected != GameModeId.DailyDen)
            {
                Ui.Play(UiCue.Click);
                Hall.RaiseChooseHeir();
                return;
            }

            Ui.Play(UiCue.Click);
            var lesson = LessonCatalog.For(_selected);
            var mode = _selected;
            if (NeedsLesson(lesson))
            {
                StartCoroutine(Teach(lesson, mode, () => Hall.RaiseDescend(mode)));
                return;
            }

            if (_lessonCard != null && _lessonCard.Showing) return;
            Hall.RaiseDescend(_selected);
        }

        private sealed class ModeCard : MonoBehaviour
        {
            private RectTransform _rt;
            private CanvasGroup _group;
            private Medallion _medallion;
            private TextMeshProUGUI _name;
            private TextMeshProUGUI _hint;
            private Image _trim;
            private Image _lit;
            private Image _lock;
            private ModeInfo _info;

            public GameModeId Id => _info.Id;

            public static ModeCard Create(UiContext ui, RectTransform parent, ModeInfo info, Vector2 at, Vector2 size, Action<GameModeId> pick)
            {
                var rt = ui.Chrome.Panel(parent, "Mode " + info.Name, new Vector2(0, 0.5f), at, size, PanelStyle.Row);
                var card = rt.gameObject.AddComponent<ModeCard>();
                card._rt = rt;
                card._info = info;
                card._group = rt.gameObject.AddComponent<CanvasGroup>();
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() => pick(info.Id));
                card._trim = rt.Find("Trim").GetComponent<Image>();
                // The chosen tile is lit from above and wears a bright trim; all four keep one size, so the row stays even.
                card._lit = ui.Chrome.Sprite(rt, "Lit", UiArt.FillSmall, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(8, 8), Color.white, true);
                card._lit.gameObject.AddComponent<VerticalGradient>().Set(UiColors.Gold.WithAlpha(0.34f), UiColors.Gold.WithAlpha(0.06f));
                card._medallion = ui.Chrome.Medallion(rt, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -60), 88, Lexicon.ModeIcon(info.Id), Palette.Hex(0x2C2337), UiColors.Gold);
                card._name = ui.Type.Text(rt, "Name", info.Name, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(size.x - 14, 44));
                card._name.enableAutoSizing = true;
                card._name.fontSizeMin = 25;
                card._name.fontSizeMax = 32;
                card._name.textWrappingMode = TextWrappingModes.NoWrap;
                card._hint = ui.Type.Text(rt, "Hint", info.UnlockText, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(size.x - 24, 74));
                card._hint.lineSpacing = -8f;
                card._hint.overflowMode = TextOverflowModes.Ellipsis;
                card._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, new Vector2(0.5f, 1f), new Vector2(0, -30), 38, TypeKit.Parchment);
                return card;
            }

            public void Refresh(bool unlocked, bool selected)
            {
                _lock.enabled = !unlocked;
                _hint.gameObject.SetActive(!unlocked);
                // A locked tile trades its emblem for a lock and says what opens it.
                _medallion.gameObject.SetActive(unlocked);
                _name.rectTransform.anchoredPosition = new Vector2(0, unlocked ? 36 : 102);
                _lit.enabled = selected;
                _trim.color = selected ? UiColors.Gold : UiColors.Gold.WithAlpha(0.4f);
                _name.color = selected ? TypeKit.Ivory : TypeKit.Parchment.WithAlpha(unlocked ? 1f : 0.8f);
                _hint.color = TypeKit.Parchment.WithAlpha(0.8f);
                _medallion.Face.color = selected ? Palette.Hex(0x4A3A22) : Palette.Hex(0x2C2337);
                _medallion.SetGlow(UiColors.Gold, selected ? 0.25f : 0f);
            }

            public void Enter(float delay)
            {
                Motion.Fade(_group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
                Motion.Scale(_rt, 0.85f, 1f, 0.3f, Ease.OutBack, delay);
            }

            public void Shake() => Motion.Shake(_rt, 12f, 0.32f);
        }
    }
}
