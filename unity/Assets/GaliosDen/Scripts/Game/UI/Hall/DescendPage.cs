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
        private const float CardHeight = 440f;
        private const float ModeHeight = 150f;
        private const float ModeWidth = 238f;

        /// <summary>The pact's control: a full-width bar directly above DESCEND, tall enough for a thumb.</summary>
        private const float PactHeight = 104f;
        private const float PactGap = 14f;

        /// <summary>The card of a descent that waits below, where the mode strip stands.</summary>
        private const float ResumeHeight = 300f;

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
        private RectTransform _confirm;
        private CanvasGroup _confirmGroup;
        private TextMeshProUGUI _confirmBody;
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
        public bool AbandonAsking => _confirm != null && _confirm.gameObject.activeSelf;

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
            _card = Ui.Chrome.Panel(Root, "HeirCard", new Vector2(0.5f, 0f), new Vector2(0, 18 + CardHeight * 0.5f), new Vector2(1000, CardHeight));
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
            _kicker = Ui.Type.Text(_card, "Kicker", "GENERATION I", TextStyle.Label, topLeft, new Vector2(255 + 340, -64), new Vector2(680, 36), TextAlignmentOptions.Left);
            _kicker.color = UiColors.Gold;
            _name = Ui.Type.Text(_card, "Name", "", TextStyle.Heading, topLeft, new Vector2(255 + 340, -118), new Vector2(680, 70), TextAlignmentOptions.Left);
            _name.fontSize = 54;
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 36;
            _name.fontSizeMax = 54;
            _line = Ui.Type.Text(_card, "ClassLine", "", TextStyle.Body, topLeft, new Vector2(255 + 340, -172), new Vector2(680, 44), TextAlignmentOptions.Left);
            _line.fontSize = 32;
            _line.textWrappingMode = TextWrappingModes.NoWrap;
            _line.overflowMode = TextOverflowModes.Ellipsis;
            _chips = UiKit.Rect(_card, "Chips", topLeft, new Vector2(255, -232), new Vector2(700, 50), new Vector2(0, 0.5f));

            _descend = Ui.Chrome.Button(_card, "Descend", "DESCEND", new Vector2(0.5f, 0f), new Vector2(0, 96), new Vector2(920, 136), ButtonKind.Primary, Press, IconId.Descend);
            _descend.LockedTap += Ui.Deny;

            _pact = Ui.Chrome.Button(_card, "Pact", "PACT OF DAMNATION", new Vector2(0.5f, 0f), new Vector2(0, 96 + 68 + PactGap + PactHeight * 0.5f), new Vector2(920, PactHeight),
                ButtonKind.Secondary, OpenPact, IconId.Blight);
            _pact.gameObject.SetActive(false);

            // Daily Den only: today's board against the rival houses.
            _boardButton = Ui.Chrome.Button(_card, "Board", "BOARD", new Vector2(1f, 1f), new Vector2(-136, -62), new Vector2(232, 76), ButtonKind.Secondary, OpenBoard, IconId.Feats);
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
            _resume = Ui.Chrome.Panel(Root, "Resume", new Vector2(0.5f, 0f), new Vector2(0, 18 + CardHeight + 20 + ResumeHeight * 0.5f), new Vector2(1000, ResumeHeight));
            _resumeGroup = _resume.gameObject.AddComponent<CanvasGroup>();
            var topLeft = new Vector2(0, 1);
            _resumeIcon = Ui.Chrome.Medallion(_resume, "Icon", topLeft, new Vector2(92, -96), 116, IconId.Descend, Palette.Hex(0x2C2337), UiColors.Gold);
            _resumeKicker = Ui.Type.Text(_resume, "Kicker", "IN THE DEN", TextStyle.Label, topLeft, new Vector2(176 + 380, -50), new Vector2(760, 36), TextAlignmentOptions.Left);
            _resumeKicker.color = UiColors.Gold;
            _resumeName = Ui.Type.Text(_resume, "Name", "", TextStyle.Heading, topLeft, new Vector2(176 + 380, -98), new Vector2(760, 56), TextAlignmentOptions.Left);
            _resumeName.textWrappingMode = TextWrappingModes.NoWrap;
            _resumeName.enableAutoSizing = true;
            _resumeName.fontSizeMin = 30;
            _resumeName.fontSizeMax = 44;
            _resumeWhere = Ui.Type.Text(_resume, "Where", "", TextStyle.Body, topLeft, new Vector2(176 + 380, -146), new Vector2(760, 40), TextAlignmentOptions.Left);
            _resumeWhere.fontSize = 30;
            _resumeWhere.color = TypeKit.Parchment;
            _resumeWhere.textWrappingMode = TextWrappingModes.NoWrap;
            _resumeWhere.overflowMode = TextOverflowModes.Ellipsis;

            // CONTINUE wide and bright; ABANDON smaller and to the side, and it asks first.
            _continue = Ui.Chrome.Button(_resume, "Continue", "CONTINUE", new Vector2(0, 0f), new Vector2(40 + 310, 70), new Vector2(620, 112), ButtonKind.Primary, PressContinue, IconId.Descend);
            _abandon = Ui.Chrome.Button(_resume, "Abandon", "ABANDON", new Vector2(1, 0f), new Vector2(-40 - 145, 70), new Vector2(290, 96), ButtonKind.Danger, AskAbandon, IconId.Close);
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
            if (snapshot == null && AbandonAsking) _confirm.gameObject.SetActive(false);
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
            _resume.anchoredPosition = new Vector2(0, 18 + _cardHeight + 20 + ResumeHeight * 0.5f);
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
            Ui.Play(UiCue.Click);
            if (_confirm == null) BuildConfirm();
            var heir = _waitingHeir ?? Family?.Bloodline.Current;
            _confirmBody.text = (heir != null ? heir.Name + " comes home" : "The heir comes home") + " with nothing.\nThe gold and gear found below are lost.";
            _confirm.gameObject.SetActive(true);
            _confirm.SetAsLastSibling();
            Motion.Fade(_confirmGroup, 0f, 1f, 0.16f);
        }

        /// <summary>The player said yes: the descent is dropped, as the pause menu's ABANDON RUN drops one.</summary>
        public void ConfirmAbandon()
        {
            if (!AbandonAsking) return;
            _confirm.gameObject.SetActive(false);
            Ui.Play(UiCue.Click);
            AbandonRun?.Invoke();
        }

        public void CancelAbandon()
        {
            if (!AbandonAsking) return;
            Ui.Play(UiCue.Click);
            _confirm.gameObject.SetActive(false);
        }

        private void BuildConfirm()
        {
            _confirm = UiKit.Stretch(Ui.Overlay, "Abandon descent");
            _confirmGroup = _confirm.gameObject.AddComponent<CanvasGroup>();
            var scrim = Ui.Chrome.Scrim(_confirm, "Scrim", 0.66f);
            var cancel = scrim.gameObject.AddComponent<Button>();
            cancel.transition = Selectable.Transition.None;
            cancel.onClick.AddListener(CancelAbandon);

            var panel = Ui.Chrome.Panel(_confirm, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(880, 600));
            var block = panel.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = Ui.Type.Text(panel, "Title", "ABANDON THE DESCENT?", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -84), new Vector2(780, 64));
            Ui.Type.Gold(title, glow: false);
            title.characterSpacing = 4f;
            Ui.Chrome.Divider(panel, new Vector2(0.5f, 1f), new Vector2(0, -136), 520f, 0.6f);
            _confirmBody = Ui.Type.Text(panel, "Body", "", TextStyle.Body, new Vector2(0.5f, 1f), new Vector2(0, -236), new Vector2(760, 160));
            _confirmBody.fontSize = 30;
            _confirmBody.color = TypeKit.Parchment;
            Ui.Chrome.Button(panel, "Yes", "ABANDON", new Vector2(0.5f, 0f), new Vector2(0, 204), new Vector2(600, 112), ButtonKind.Danger, ConfirmAbandon, IconId.Close);
            Ui.Chrome.Button(panel, "No", "KEEP IT", new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(600, 104), ButtonKind.Secondary, CancelAbandon, IconId.Descend);
            _confirm.gameObject.SetActive(false);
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
            var strip = UiKit.Rect(Root, "Modes", new Vector2(0.5f, 0f), new Vector2(0, 18 + CardHeight + 20 + ModeHeight * 0.5f), new Vector2(1080, ModeHeight + 24));
            _modeStrip = strip;
            strip.gameObject.AddComponent<RectMask2D>().padding = new Vector4(0, -20, 0, -20);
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

            float x = 40f;
            foreach (var info in ModeCatalog.All)
            {
                var card = ModeCard.Create(Ui, _modeContent, info, new Vector2(x + ModeWidth * 0.5f, 0), new Vector2(ModeWidth, ModeHeight), Pick);
                _modes.Add(card);
                x += ModeWidth + 16f;
            }

            _modeContent.sizeDelta = new Vector2(x + 24f, ModeHeight);
        }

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
            float width = daily ? 480f : 680f;
            foreach (var text in new[] { _kicker, _name })
            {
                var rt = text.rectTransform;
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
                rt.anchoredPosition = new Vector2(255f + width * 0.5f, rt.anchoredPosition.y);
            }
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
                _card.anchoredPosition = new Vector2(0, 18 + height * 0.5f);
                _modeStrip.anchoredPosition = new Vector2(0, 18 + height + 20 + ModeHeight * 0.5f);
            }

            if (!show) return;
            var pact = Family.SwornPact;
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

            _pactSheet.Show(Family);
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
            const float height = 48f;
            const float limit = 700f;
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

            if (_selected != GameModeId.DailyDen && Family.Curses.Active.Count > 0)
            {
                int bonus = Family.Curses.TotalGoldBonusPercent;
                var chip = Ui.Chrome.Chip(_chips, "Curses", $"{Family.Curses.Active.Count} {(Family.Curses.Active.Count == 1 ? "curse" : "curses")} {Lexicon.Signed(bonus)} gold", IconId.Curses, UiColors.Danger, new Vector2(0, 0.5f), Vector2.zero, height);
                Place(chip, ref x, limit);
            }

            // The family's pact title, a quiet trophy on the heir's card.
            string title = Family.Pact.Title;
            if (title != null && ModeCatalog.RulesFor(_selected).PactApplies)
            {
                var chip = Ui.Chrome.Chip(_chips, "PactTitle", title, IconId.Feats, PactArt.Blight, new Vector2(0, 0.5f), Vector2.zero, height);
                Place(chip, ref x, limit);
            }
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
            Motion.Move(_card, new Vector2(0, 18 + _cardHeight * 0.5f - 60f), new Vector2(0, 18 + _cardHeight * 0.5f), 0.4f, Ease.OutBackSoft);
            Motion.Fade(_cardGroup, 0f, 1f, 0.25f);
            for (int i = 0; i < _modes.Count; i++) _modes[i].Enter(0.06f + i * 0.035f);
            Motion.Scale(_portrait.GetComponent<RectTransform>(), 0.7f, 1f, 0.45f, Ease.OutBack, 0.12f);
        }

        private Heir CardHeir()
        {
            if (_waiting != null && _waitingHeir != null) return _waitingHeir;
            if (_selected == GameModeId.DailyDen)
            {
                var today = DailyDen.Today(Family.Clock);
                return DailyDen.HeirFor(DailyDen.SeedFor(today.Year, today.Month, today.Day), Family.Names);
            }

            return Family.Bloodline.Current;
        }

        /// <summary>Today's Daily Den key: the UTC day, the same one the live side counts.</summary>
        public static int TodayKey(Progression family) => DailyDen.TodayKey(family?.Clock);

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
            private Image _lock;
            private ModeInfo _info;
            private bool _selected;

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
                card._medallion = ui.Chrome.Medallion(rt, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -50), 76, Lexicon.ModeIcon(info.Id), Palette.Hex(0x2C2337), UiColors.Gold);
                card._name = ui.Type.Text(rt, "Name", info.Name, TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(size.x - 20, 36));
                card._name.fontSize = 28;
                card._name.textWrappingMode = TextWrappingModes.NoWrap;
                card._hint = ui.Type.Text(rt, "Hint", info.UnlockText, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(size.x - 16, 28));
                card._hint.fontSize = 20;
                card._hint.textWrappingMode = TextWrappingModes.NoWrap;
                card._hint.overflowMode = TextOverflowModes.Ellipsis;
                card._lock = ui.Chrome.Icon(rt, "Lock", IconId.Lock, new Vector2(1, 1), new Vector2(-30, -30), 30, TypeKit.Parchment);
                return card;
            }

            public void Refresh(bool unlocked, bool selected)
            {
                _selected = selected;
                _lock.enabled = !unlocked;
                _hint.gameObject.SetActive(!unlocked);
                _name.rectTransform.anchoredPosition = new Vector2(0, unlocked ? 30 : 46);
                _group.alpha = unlocked ? 1f : 0.62f;
                _trim.color = selected ? UiColors.Gold.WithAlpha(0.95f) : UiColors.Gold.WithAlpha(0.25f);
                _name.color = selected ? TypeKit.Ivory : TypeKit.Parchment;
                _medallion.Face.color = selected ? Palette.Hex(0x4A3A22) : Palette.Hex(0x2C2337);
                _medallion.SetGlow(UiColors.Gold, selected ? 0.25f : 0f);
                Motion.ScaleTo(_rt, selected ? 1.05f : 1f, 0.22f, Ease.OutBack);
            }

            public void Enter(float delay)
            {
                Motion.Fade(_group, 0f, _group.alpha <= 0f ? 1f : _group.alpha, 0.2f, Ease.OutCubic, delay);
                Motion.Scale(_rt, 0.85f, _selected ? 1.05f : 1f, 0.3f, Ease.OutBack, delay);
            }

            public void Shake() => Motion.Shake(_rt, 12f, 0.32f);
        }
    }
}
