using GaliosDen.Core.Locale;
using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Story;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Who goes down? The living family stands in a row of faces that
    /// scrolls sideways: everyone of the blood who has come of age first,
    /// then those who married in and the children. The first few stand in
    /// the Hall in 3D. Each face wears its Power; the card below shows Power
    /// and Potential (<see cref="PersonScore"/>), then who they are: age, kin, might,
    /// parents and spouse, class, every gene with where it came from, and in
    /// plain words what changes for the run. People who cannot go down are
    /// shown dimmed with a lock; their button says why and refuses.
    /// </summary>
    public sealed class HeirPickerView : MonoBehaviour
    {
        private const float CardHeight = 1010f;
        private const float FaceStep = 190f;
        private const float FaceHeight = 240f;

        /// <summary>The chosen face against the others: large enough to tell without its colour.</summary>
        private const float ChosenFace = 1.16f, OtherFace = 0.9f;
        private const int MaxDeltas = 6;

        /// <summary>The pills of what changes: their height, and from one line of them to the next.</summary>
        private const float DeltaHeight = 54f, DeltaStep = DeltaHeight + UiSpace.Xs;

        /// <summary>The words of the main button: their size, and the smallest that still looks like the main button.</summary>
        private const float ChooseText = 48f, ChooseTextLeast = 36f;

        private const float CardWidth = 1032f;
        private const float ListWidth = CardWidth - UiSpace.Edge * 2f;

        /// <summary>The two scores over what changes: the height of their plates.</summary>
        private const float ScoreHeight = 88f;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;

        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _subtitle;
        private string _ofAge;
        private ScrollRect _faceScroll;
        private RectTransform _faceContent;
        private readonly List<Portrait> _faces = new List<Portrait>();
        private readonly List<TextMeshProUGUI> _faceNames = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> _faceAges = new List<TextMeshProUGUI>();
        private readonly List<RectTransform> _faceLocks = new List<RectTransform>();
        private readonly List<RectTransform> _faceHeads = new List<RectTransform>();
        private readonly List<Image> _faceRings = new List<Image>();
        private readonly List<Image> _facePlates = new List<Image>();
        private readonly List<Image> _faceEdges = new List<Image>();
        private readonly List<RectTransform> _faceSlots = new List<RectTransform>();
        private readonly List<RectTransform> _facePowers = new List<RectTransform>();
        private readonly List<TextMeshProUGUI> _facePowerNumbers = new List<TextMeshProUGUI>();
        private TextMeshProUGUI _who;
        private TextMeshProUGUI _reason;
        private RectTransform _scores;
        private Score _power;
        private Score _potential;

        /// <summary>One of the two scores of the card: a word, a number and a bar of 100.</summary>
        private sealed class Score
        {
            public TextMeshProUGUI Number;
            public RectTransform Bar;
            public Image Fill;

            public void Set(int score)
            {
                Number.text = score.ToString();
                Fill.rectTransform.sizeDelta = new Vector2(Bar.sizeDelta.x * score / 100f, Fill.rectTransform.sizeDelta.y);
            }
        }

        private RectTransform _card;
        private CanvasGroup _cardBody;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _class;
        private RectTransform _deltaRow;
        private readonly RectTransform[] _deltas = new RectTransform[MaxDeltas];
        private RectTransform _content;
        private RectTransform _listArea;
        private RectTransform _divider;
        private ScrollRect _scroll;
        private CarvedButton _reroll;
        private CarvedButton _choose;
        private float _chooseRoom;
        private CarvedButton _match;
        private MatchSheet _matchSheet;
        private LessonCard _lessonCard;

        private Progression _family;
        private IReadOnlyList<Heir> _offer;
        private int _selected = -1;
        private bool _living;

        // A crowded house (more than HeirChoice.FewCandidates of age): the row holds the suggestions, the person
        // picked from the list and an ALL tile; _entries maps each tile to an index of _offer (-1: the ALL tile).
        private bool _crowded;
        private readonly List<int> _entries = new List<int>();
        private readonly Dictionary<int, SuggestReason> _reasons = new Dictionary<int, SuggestReason>();
        private readonly List<Image> _faceDiscs = new List<Image>();
        private readonly List<TextMeshProUGUI> _faceCounts = new List<TextMeshProUGUI>();
        private CandidateList _list;

        /// <summary>Whether the row shows suggestions and ALL (a crowded house) rather than every face.</summary>
        public bool Crowded => _crowded;

        /// <summary>The people in the row of faces, in order (null for the ALL tile).</summary>
        public IEnumerable<Heir> RowPeople
        {
            get
            {
                foreach (int entry in _entries) yield return entry >= 0 ? _offer[entry] : null;
            }
        }

        /// <summary>The reason shown under a suggested face, or null.</summary>
        public SuggestReason? ReasonFor(Heir person)
        {
            if (_offer == null) return null;
            for (int i = 0; i < _offer.Count; i++)
            {
                if (_offer[i] == person && _reasons.TryGetValue(i, out var reason)) return reason;
            }

            return null;
        }

        /// <summary>The full list behind ALL, made the first time it opens (tests read it).</summary>
        public CandidateList List => _list;

        /// <summary>The tiles of the row (layout tests): faces and the ALL tile.</summary>
        public IEnumerable<RectTransform> RowTiles
        {
            get
            {
                for (int i = 0; i < _entries.Count && i < _faceSlots.Count; i++) yield return _faceSlots[i];
            }
        }

        /// <summary>A person was selected (the director lights their place in the Hall).</summary>
        public event Action<int> Selected;

        /// <summary>The button was pressed for the selected person, who may go down.</summary>
        public event Action<int> Chosen;

        public event Action Reroll;

        public bool Visible => _root.gameObject.activeSelf;
        public int SelectedIndex => _selected;
        public CarvedButton ChooseButton => _choose;

        /// <summary>Everyone shown in the row of faces, in order.</summary>
        public IReadOnlyList<Heir> People => _offer;

        /// <summary>The selected person, or null.</summary>
        public Heir SelectedPerson => _offer != null && _selected >= 0 && _selected < _offer.Count ? _offer[_selected] : null;

        /// <summary>The lock on the button: why the selected person cannot go down, or null.</summary>
        public string LockReason { get; private set; }

        /// <summary>The faces' strip (tests scroll it).</summary>
        public ScrollRect FaceScroll => _faceScroll;

        /// <summary>MATCH: arranges a match for the selected person when they may wed.</summary>
        public CarvedButton MatchButton => _match;

        /// <summary>The match sheet, made the first time it opens (tests read it).</summary>
        public MatchSheet Match => _matchSheet;

        /// <summary>Extra numbers for the scale gallery (<paramref name="pt"/> points per canvas unit).</summary>
        public IEnumerable<string> Measures(float pt)
        {
            yield return $"faceStep={FaceStep * pt:0}pt";
            yield return $"cardHeight={CardHeight * pt:0}pt";
            yield return $"crowded={_crowded}";
            yield return $"tiles={_entries.Count}";
            if (_list != null) foreach (var line in _list.Measures(pt)) yield return line;
        }

        /// <summary>The picker's states the scale gallery pictures beyond the one it opens on.</summary>
        public IEnumerable<(string name, string shot, Action go)> GallerySteps()
        {
            if (!_crowded) yield break;
            yield return ("list", "5b-list", OpenList);
            yield return ("age", "5c-age", () => _list.Sort(CandidateSort.Age));
            yield return ("picked", "5d-picked", () =>
            {
                var people = _list.People;
                if (people.Count > 0) _list.Pick(people[people.Count / 2]);
            });
        }

        /// <summary>ALL: everyone in a list over the card, sorted by Power (or Potential, age or class); a tap selects.</summary>
        public void OpenList()
        {
            if (_offer == null || _family == null) return;
            if (_list == null)
            {
                _list = CandidateList.Create(_ui, _root);
                _list.Picked += person =>
                {
                    for (int i = 0; i < _offer.Count; i++)
                    {
                        if (_offer[i] == person) Select(i, true);
                    }
                };
            }

            _list.Show(_family, _offer, _card, SelectedPerson);
        }

        /// <summary>Whether the living family's lessons are taught here (off for the autopilot).</summary>
        public bool LessonsOn { get; set; } = true;

        public static HeirPickerView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "HeirPicker");
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            var view = root.gameObject.AddComponent<HeirPickerView>();
            view._ui = ui;
            view._root = root;
            view.Build();
            root.gameObject.SetActive(false);
            return view;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var top = new Vector2(0.5f, 1f);

            var topShade = chrome.Sprite(_root, "TopShade", UiArt.Fade, top, new Vector2(0, -240), new Vector2(SafeArea.Across, 480), new Color(0.02f, 0.01f, 0.04f, 0.8f));
            topShade.rectTransform.localScale = new Vector3(1, -1, 1);
            var bottomShade = chrome.Sprite(_root, "BottomShade", UiArt.Fade, new Vector2(0.5f, 0f), new Vector2(0, 560), new Vector2(SafeArea.Across, 1120), new Color(0.02f, 0.01f, 0.04f, 0.85f));
            SafeArea.EdgeCap(_root, "TopCap", true, topShade.color);
            SafeArea.EdgeCap(_root, "BottomCap", false, bottomShade.color);

            _kicker = type.Text(_root, "Kicker", "", TextStyle.Label, top, new Vector2(0, -70), new Vector2(980, 36));
            _kicker.color = UiColors.Gold;
            _kicker.characterSpacing = 6f;
            _title = type.Text(_root, "Title", "Choose the next heir", TextStyle.Banner, top, new Vector2(0, -134), new Vector2(1020, 92));
            _title.fontSize = 70;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 70;
            _subtitle = type.Text(_root, "Subtitle", "", TextStyle.LoreItalic, top, new Vector2(0, -202), new Vector2(980, 44));
            _subtitle.color = TypeKit.Parchment;
            _subtitle.fontSize = 34;

            var strip = UiKit.Rect(_root, "Faces", top, new Vector2(0, -350), new Vector2(1080, FaceHeight));
            _faceScroll = UiKit.Scroll(strip, "Strip", Vector4.zero, out _faceContent);
            // The glow of the chosen one spills over the strip; a row that goes on fades out at the sides.
            var mask = _faceScroll.viewport.GetComponent<RectMask2D>();
            mask.padding = new Vector4(0, -UiSpace.L, 0, -UiSpace.Xl);
            mask.softness = new Vector2Int((int)UiSpace.Xl, 0);
            _faceScroll.horizontal = true;
            _faceScroll.vertical = false;
            _faceContent.anchorMin = new Vector2(0, 0);
            _faceContent.anchorMax = new Vector2(0, 1);
            _faceContent.pivot = new Vector2(0, 0.5f);
            _faceContent.sizeDelta = new Vector2(1080, 0);

            _card = chrome.Panel(_root, "Card", new Vector2(0.5f, 0f), new Vector2(0, 16 + CardHeight * 0.5f), new Vector2(CardWidth, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var body = UiKit.Stretch(_card, "Body");
            _cardBody = body.gameObject.AddComponent<CanvasGroup>();

            var left = new Vector2(0, 1);
            _name = type.Text(body, "Name", "", TextStyle.Heading, top, new Vector2(0, -66), new Vector2(900, 74));
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 36;
            _name.fontSizeMax = 58;
            _class = type.Text(body, "Class", "", TextStyle.Body, top, new Vector2(0, -122), new Vector2(940, 44));
            _class.fontSize = 34;
            _class.color = TypeKit.Ivory;
            _class.textWrappingMode = TextWrappingModes.NoWrap;
            _class.overflowMode = TextOverflowModes.Ellipsis;

            _deltaRow = UiKit.Rect(body, "Deltas", top, new Vector2(0, -192), new Vector2(ListWidth, DeltaStep * 2f));
            _deltaRow.pivot = new Vector2(0.5f, 1f);
            for (int i = 0; i < MaxDeltas; i++)
            {
                _deltas[i] = chrome.Chip(_deltaRow, "Delta", "+0", IconId.Plus, UiColors.Heal, new Vector2(0.5f, 1f), Vector2.zero, DeltaHeight);
                _deltas[i].pivot = new Vector2(0, 1);
            }

            _who = type.Text(body, "Who", "", TextStyle.Caption, top, new Vector2(0, -164), new Vector2(ListWidth, 42));
            _who.fontSize = UiSpace.MinText;
            _who.color = TypeKit.Parchment;
            _who.textWrappingMode = TextWrappingModes.NoWrap;
            _who.overflowMode = TextOverflowModes.Ellipsis;
            _who.gameObject.SetActive(false);

            _scores = UiKit.Rect(body, "Scores", top, new Vector2(0, -192), new Vector2(ListWidth, ScoreHeight));
            _scores.pivot = new Vector2(0.5f, 1f);
            _power = MakeScore("Power", "POWER", -1, UiColors.Gold);
            _potential = MakeScore("Potential", "POTENTIAL", 1, UiColors.Magic);
            _scores.gameObject.SetActive(false);

            _divider = chrome.Divider(body, top, new Vector2(0, -318), 800f, 0.5f).rectTransform;
            var listArea = UiKit.Stretch(body, "List");
            _listArea = listArea;
            listArea.offsetMin = new Vector2(UiSpace.Edge, 188);
            listArea.offsetMax = new Vector2(-UiSpace.Edge, -340);
            _scroll = UiKit.Scroll(listArea, "Genes", Vector4.zero, out _content);
            HeirCard.SoftEnds(_scroll);

            _reroll = chrome.Button(_card, "Reroll", "REROLL", new Vector2(0.5f, 0f), new Vector2(-318, 100), new Vector2(316, 124), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                Reroll?.Invoke();
            }, IconId.Reroll);
            _reroll.LockedTap += _ui.Deny;
            _choose = chrome.Button(_card, "Choose", "CHOOSE", new Vector2(0.5f, 0f), new Vector2(166, 100), new Vector2(620, 136), ButtonKind.Primary, Choose, IconId.Crown);
            _choose.LockedTap += _ui.Deny;
            // Room at both ends of the face for a long name.
            _choose.Label.fontSizeMax = ChooseText;
            _chooseRoom = _choose.Label.rectTransform.sizeDelta.x;
            _match = chrome.Button(_card, "Match", "MATCH", new Vector2(0.5f, 0f), new Vector2(-318, 100), new Vector2(316, 124), ButtonKind.Secondary, OpenMatch, IconId.Rings);
            _match.LockedTap += _ui.Deny;
            _match.gameObject.SetActive(false);
            _ = left;
        }

        private Score MakeScore(string name, string word, int side, Color color)
        {
            const float width = (ListWidth - UiSpace.S) * 0.5f, inner = width - UiSpace.M * 2f;
            var plate = _ui.Chrome.Sprite(_scores, name, UiArt.FillSmall, new Vector2(0.5f, 0.5f), new Vector2(side * (width + UiSpace.S) * 0.5f, 0), new Vector2(width, ScoreHeight), UiColors.ObsidianRowLow.WithAlpha(0.9f), true).rectTransform;
            var left = new Vector2(0, 1);
            var label = _ui.Type.Text(plate, "Word", word, TextStyle.Label, left, new Vector2(UiSpace.M, -34), new Vector2(inner - 96f, 42), TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0, 0.5f);
            label.fontSize = UiSpace.MinText;
            label.color = TypeKit.Parchment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var number = _ui.Type.Text(plate, "Number", "", TextStyle.BodyStrong, new Vector2(1, 1), new Vector2(-UiSpace.M, -34), new Vector2(96, 56), TextAlignmentOptions.Right);
            number.rectTransform.pivot = new Vector2(1, 0.5f);
            number.fontSize = 46;
            number.color = color;
            number.textWrappingMode = TextWrappingModes.NoWrap;
            var bar = _ui.Chrome.Sprite(plate, "Bar", UiArt.Pill, left, new Vector2(UiSpace.M, -70), new Vector2(inner, 10), UiColors.ObsidianBottom, true).rectTransform;
            bar.pivot = new Vector2(0, 0.5f);
            var fill = _ui.Chrome.Sprite(bar, "Fill", UiArt.Pill, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 10), color, true);
            fill.rectTransform.pivot = new Vector2(0, 0.5f);
            return new Score { Number = number, Bar = bar, Fill = fill };
        }

        // ---------- Public ----------

        /// <summary>
        /// The legacy choice among offered children (old saves mid-choice):
        /// everyone shown may be chosen, REROLL when the Nursery allows.
        /// </summary>
        public void Show(Progression family, IReadOnlyList<Heir> offer, bool founding)
        {
            _living = false;
            Open(family, offer);
            var bloodline = family.Bloodline;
            var parent = bloodline.Current;
            int generation = offer.Count > 0 ? offer[0].Generation : parent.Generation + 1;
            _kicker.text = "GENERATION " + Lexicon.Roman(generation) + "  ·  THE HOUSE OF " + Names.Upper(bloodline.FamilyName, family.Language);
            _title.text = "Choose the next heir";
            _subtitle.text = founding ? "The family begins with one of them" : $"The children of {parent.Title}";

            bool reroll = family.CanReroll;
            _reroll.gameObject.SetActive(true);
            _match.gameObject.SetActive(false);
            _reroll.SetLocked(reroll ? null : family.Manor.Level(BuildingId.Nursery) >= 2 ? "The reroll is spent for this generation" : "Nursery II gives one reroll per generation");
            _choose.Rect.anchoredPosition = new Vector2(166, 100);
            Finish(Mathf.Min(Mathf.Max(0, offer.Count / 2), offer.Count - 1));
            if (family.Heirlooms.Found.Count > 0) Teach(LessonCatalog.For(DiscoveryLesson.Heirlooms), null);
        }

        /// <summary>
        /// Who goes down? <paramref name="people"/> is the living family in
        /// the order of <see cref="HeirChoice.LineUp"/>; <paramref name="pick"/>
        /// is selected first (the strongest who may go down).
        /// </summary>
        public void ShowLiving(Progression family, IReadOnlyList<Heir> people, Heir pick)
        {
            _living = true;
            Open(family, people);
            var bloodline = family.Bloodline;
            _kicker.text = "YEAR " + bloodline.Year + "  ·  THE HOUSE OF " + Names.Upper(bloodline.FamilyName, family.Language);
            _title.text = "Who goes down?";
            int ready = family.Candidates.Count;
            _subtitle.text = ready == 1 ? "One of the blood is of age" : $"{ready} of the blood are of age";
            _ofAge = _subtitle.text;
            _reroll.gameObject.SetActive(false);
            _match.gameObject.SetActive(true);
            _choose.Rect.anchoredPosition = new Vector2(166, 100);
            int index = 0;
            for (int i = 0; i < people.Count; i++)
            {
                if (people[i] == pick) index = i;
            }

            Finish(index);
            Teach(LessonCatalog.For(FamilyLesson.WhoGoesDown), _faceScroll.transform as RectTransform);
            if (_crowded) Teach(LessonCatalog.For(FamilyLesson.TreeViews), _faceScroll.transform as RectTransform);
            if (family.Heirlooms.Found.Count > 0) Teach(LessonCatalog.For(DiscoveryLesson.Heirlooms), null);
        }

        private void Open(Progression family, IReadOnlyList<Heir> people)
        {
            _family = family;
            _offer = people;
            _root.gameObject.SetActive(true);
            // It keeps its place in the canvas: the overlay (the match sheet, lesson cards, toasts) and the fade are above it.
            _ui.Type.Gold(_title);
            _who.gameObject.SetActive(_living);
            if (_list != null) _list.Close();
            _reasons.Clear();
            _entries.Clear();
            _crowded = _living && HeirChoice.Crowded(family);
            if (_crowded)
            {
                // A crowded house: up to three suggestions, each with its reason, then ALL for everyone.
                foreach (var suggestion in HeirChoice.Suggest(family))
                {
                    for (int i = 0; i < people.Count; i++)
                    {
                        if (people[i] != suggestion.Person) continue;
                        _entries.Add(i);
                        _reasons[i] = suggestion.Reason;
                    }
                }

                _entries.Add(-1);
            }
            else
            {
                // Strongest first, whatever order the people came in; the legacy choice keeps its own.
                if (_living)
                {
                    foreach (var person in HeirChoice.Sorted(family, people, CandidateSort.Power, false))
                    {
                        for (int i = 0; i < people.Count; i++)
                            if (people[i] == person) _entries.Add(i);
                    }
                }
                else
                {
                    for (int i = 0; i < people.Count; i++) _entries.Add(i);
                }
            }

            LayoutTiles(true);
        }

        /// <summary>Places the tiles of the row: every face, or (crowded) the suggestions, the person picked from the list and ALL.</summary>
        private void LayoutTiles(bool animate)
        {
            var family = _family;
            var people = _offer;
            int count = _entries.Count;
            while (_faceSlots.Count < count) AddFace();
            float width = count * FaceStep;
            float strip = ((RectTransform)_faceScroll.transform).rect.width;
            if (strip <= 0f) strip = 1080f;
            float left = Mathf.Max(0f, (strip - width) * 0.5f);
            _faceContent.sizeDelta = new Vector2(Mathf.Max(width, strip), 0);
            if (animate) _faceContent.anchoredPosition = Vector2.zero;
            for (int i = 0; i < _faceSlots.Count; i++)
            {
                bool on = i < count;
                var slot = _faceSlots[i];
                slot.gameObject.SetActive(on);
                if (!on) continue;
                slot.anchoredPosition = new Vector2(left + (i + 0.5f) * FaceStep, 0);
                int entry = _entries[i];
                bool all = entry < 0;
                _faces[i].gameObject.SetActive(!all);
                _faceDiscs[i].gameObject.SetActive(all);
                _faceNames[i].rectTransform.anchoredPosition = new Vector2(0, all ? 42 : 61);
                bool scored = !all && _living && people[entry].IsBlood;
                _facePowers[i].gameObject.SetActive(scored);
                if (scored) _facePowerNumbers[i].text = PersonScore.Power(family.Bloodline, people[entry]).ToString();
                if (all)
                {
                    _faceNames[i].text = "ALL";
                    _faceCounts[i].text = people.Count.ToString();
                    _faceLocks[i].gameObject.SetActive(false);
                    _faceAges[i].text = string.Empty;
                }
                else
                {
                    var person = people[entry];
                    Lexicon.Paint(_faces[i], person);
                    _faceNames[i].text = person.Name;
                    bool free = !_living || family.CheckSend(person) == SendCheck.Ok;
                    _faceLocks[i].gameObject.SetActive(!free);
                    _faces[i].SetBadge(free);
                    if (_reasons.TryGetValue(entry, out var reason))
                    {
                        _faceAges[i].text = HeirChoice.Word(reason);
                        _faceAges[i].color = UiColors.Gold;
                    }
                    else
                    {
                        _faceAges[i].text = _living ? (person.IsBlood ? family.Bloodline.AgeOf(person).ToString() : "spouse") : person.ClassInfo.Name;
                        _faceAges[i].color = TypeKit.Parchment;
                    }
                }

                if (animate) Motion.Scale(slot, 0f, 1f, 0.42f, Ease.OutBack, 0.15f + Mathf.Min(i, 8) * 0.06f);
            }
        }

        /// <summary>A tap on a tile of the row: selects its person, or opens the list.</summary>
        private void TapTile(int tile)
        {
            if (tile < 0 || tile >= _entries.Count) return;
            int entry = _entries[tile];
            if (entry < 0)
            {
                _ui.Play(UiCue.Click);
                OpenList();
                return;
            }

            Select(entry, true);
        }

        private int TileOf(int index)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i] == index) return i;
            }

            return -1;
        }

        private void AddFace()
        {
            int index = _faceSlots.Count;
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            var slot = UiKit.Rect(_faceContent, "Face" + index, new Vector2(0, 0.5f), Vector2.zero, new Vector2(178, FaceHeight));
            var hit = slot.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = slot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => TapTile(index));

            // Words stand on a plate: the den behind them can be as bright as a window.
            var middle = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);
            var plate = chrome.Sprite(slot, "Plate", UiArt.FillSmall, bottom, new Vector2(0, 42), new Vector2(178, 84), UiColors.ObsidianBottom.WithAlpha(0.72f), true);
            var edge = chrome.Sprite(slot, "PlateEdge", UiArt.TrimSmall, bottom, new Vector2(0, 42), new Vector2(178, 84), UiColors.Gold.WithAlpha(0f), true);

            // The face grows when it is chosen, the words under it stay where they are.
            var head = UiKit.Rect(slot, "Head", new Vector2(0.5f, 1f), new Vector2(0, -76), new Vector2(124, 124));
            chrome.Sprite(head, "Back", UiArt.Disc, middle, Vector2.zero, new Vector2(118, 118), UiColors.ObsidianBottom);
            var chosen = chrome.Sprite(head, "Chosen", UiArt.RingThick, middle, Vector2.zero, new Vector2(138, 138), UiColors.Gold);
            chosen.enabled = false;
            var face = chrome.Portrait(head, "Portrait", middle, Vector2.zero, 124);
            // The ALL tile of a crowded house: a disc with how many are listed.
            var disc = chrome.Sprite(head, "All", UiArt.Disc, middle, Vector2.zero, new Vector2(116, 116), Palette.Hex(0x2C2337));
            chrome.Sprite(disc.rectTransform, "Ring", UiArt.RingThick, middle, Vector2.zero, new Vector2(116, 116), UiColors.GoldDeep);
            var count = type.Text(disc.rectTransform, "Count", "", TextStyle.BodyStrong, middle, Vector2.zero, new Vector2(110, 50));
            count.fontSize = 38;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            _ui.Type.Gold(count, glow: false);
            disc.gameObject.SetActive(false);
            // Someone who cannot go down wears a lock where the others wear their class.
            var lockDisc = chrome.Sprite(head, "Lock", UiArt.Disc, middle, new Vector2(42, -42), new Vector2(50, 50), UiColors.ObsidianBottom);
            chrome.Sprite(lockDisc.rectTransform, "Ring", UiArt.Ring, middle, Vector2.zero, new Vector2(50, 50), TypeKit.Parchment);
            chrome.Sprite(lockDisc.rectTransform, "Icon", UiArt.Icon(IconId.Lock), middle, Vector2.zero, new Vector2(30, 30), TypeKit.Ivory);

            // Their Power, across from the class or the lock.
            var powerDisc = chrome.Sprite(head, "Power", UiArt.Disc, middle, new Vector2(-44, 42), new Vector2(58, 58), UiColors.ObsidianBottom);
            chrome.Sprite(powerDisc.rectTransform, "Ring", UiArt.Ring, middle, Vector2.zero, new Vector2(58, 58), UiColors.Gold);
            var worn = type.Text(powerDisc.rectTransform, "Number", "", TextStyle.BodyStrong, middle, Vector2.zero, new Vector2(56, 44));
            worn.fontSize = 32;
            worn.color = UiColors.Gold;
            worn.textWrappingMode = TextWrappingModes.NoWrap;

            var name = type.Text(slot, "Name", "", TextStyle.BodyStrong, bottom, new Vector2(0, 61), new Vector2(166, 40));
            // On a phone the canvas is wider than 1080 (about 0.92 at 390x844): 29 still reads as 26 px.
            name.fontSize = UiSpace.MinText;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 29;
            name.fontSizeMax = UiSpace.MinText;
            name.overflowMode = TextOverflowModes.Ellipsis;
            // 40 tall: at 29 px a line is taller than 32, and an Ellipsis box too short for one line shows nothing.
            var age = type.Text(slot, "Age", "", TextStyle.Caption, bottom, new Vector2(0, 24), new Vector2(172, 40));
            age.fontSize = UiSpace.MinText;
            age.color = TypeKit.Parchment;
            age.textWrappingMode = TextWrappingModes.NoWrap;
            age.enableAutoSizing = true;
            age.fontSizeMin = 29;
            age.fontSizeMax = UiSpace.MinText;
            age.overflowMode = TextOverflowModes.Ellipsis;
            _faceHeads.Add(head);
            _faceRings.Add(chosen);
            _facePlates.Add(plate);
            _faceEdges.Add(edge);
            _faceSlots.Add(slot);
            _faces.Add(face);
            _faceNames.Add(name);
            _faceAges.Add(age);
            _faceLocks.Add(lockDisc.rectTransform);
            _facePowers.Add(powerDisc.rectTransform);
            _facePowerNumbers.Add(worn);
            _faceDiscs.Add(disc);
            _faceCounts.Add(count);
        }

        private void Finish(int first)
        {
            _selected = -1;
            Select(first, false);
            ScrollToFace(first);

            Motion.Fade(_group, 0f, 1f, 0.3f);
            Motion.Move(_card, new Vector2(0, 16 + CardHeight * 0.5f - 140f), new Vector2(0, 16 + CardHeight * 0.5f), 0.5f, Ease.OutBackSoft, 0.1f);
            MagicText.On(_title).SpellIn(0.035f, true);
        }

        public void Hide()
        {
            if (!_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Selects a child (tests, autopilot, keyboard).</summary>
        public void Select(int index, bool sound)
        {
            if (_offer == null || index < 0 || index >= _offer.Count) return;
            bool changed = index != _selected;
            _selected = index;
            if (sound && changed) _ui.Play(UiCue.Click);

            if (_crowded && TileOf(index) < 0)
            {
                // Picked from the list: they stand in the row, after the suggestions and before ALL.
                _entries.RemoveAll(e => e >= 0 && !_reasons.ContainsKey(e));
                _entries.Insert(_entries.Count - 1, index);
                LayoutTiles(false);
            }

            for (int i = 0; i < _entries.Count && i < _faceSlots.Count; i++)
            {
                int entry = _entries[i];
                if (entry < 0)
                {
                    Motion.ScaleTo(_faceHeads[i], OtherFace, 0.25f, Ease.OutBack);
                    Mark(i, false);
                    _faceNames[i].color = UiColors.Gold;
                    continue;
                }

                bool on = entry == index;
                bool free = !_living || _family.CheckSend(_offer[entry]) == SendCheck.Ok;
                _faces[i].SetGlow(free ? UiColors.Gold : TypeKit.Parchment, on ? 0.6f : 0f);
                _faces[i].SetDim(on ? 1f : free ? 0.8f : 0.45f);
                Motion.ScaleTo(_faceHeads[i], on ? ChosenFace : OtherFace, 0.25f, Ease.OutBack);
                Mark(i, on);
                _faceNames[i].color = on && free ? UiColors.Gold : TypeKit.Ivory;
            }

            // Someone close to the last to fall: one line about it in place of the count.
            if (_living) _subtitle.text = FamilyEcho.ForPicker(_family, _offer[index]) ?? _ofAge;
            Fill(_offer[index]);
            TeachChild(_offer[index]);
            if (changed)
            {
                if (sound) ScrollToFace(index, true);
                Motion.Fade(_cardBody, 0.2f, 1f, 0.22f);
                Motion.Punch(_card, 0.015f, 0.2f);
                Selected?.Invoke(index);
            }
        }

        /// <summary>The chosen tile has a ring round the face and a lit, gold-edged plate under the name.</summary>
        private void Mark(int tile, bool on)
        {
            _faceRings[tile].enabled = on;
            _facePlates[tile].color = on ? UiColors.ObsidianTop.WithAlpha(0.94f) : UiColors.ObsidianBottom.WithAlpha(0.72f);
            _faceEdges[tile].color = UiColors.Gold.WithAlpha(on ? 0.9f : 0f);
        }

        /// <summary>The main button's words stay on one line, a little smaller when they must; only a really long name takes two.</summary>
        private void LabelChoose(string text)
        {
            var label = _choose.Label;
            bool one = TextPipe.Preferred(label, text).x * ChooseTextLeast / ChooseText <= _chooseRoom;
            label.textWrappingMode = one ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            label.fontSizeMin = one ? ChooseTextLeast - 1f : UiSpace.MinText;
            _choose.SetLabel(text);
        }

        /// <summary>The button: sends the selected person down, or says why not.</summary>
        public void Choose()
        {
            if (_offer == null || _selected < 0) return;
            if (LockReason != null)
            {
                _ui.Deny(LockReason);
                return;
            }

            _ui.Play(UiCue.Reveal);
            Chosen?.Invoke(_selected);
        }

        /// <summary>MATCH: opens the suitors for the selected person, or says why not.</summary>
        public void OpenMatch()
        {
            var person = SelectedPerson;
            if (person == null || _family == null) return;
            if (_matchSheet == null)
            {
                _matchSheet = MatchSheet.Create(_ui);
                _matchSheet.Wed += (wed, spouse) =>
                {
                    // The spouse joins the roster; the same person stays selected.
                    ShowLiving(_family, HeirChoice.LineUp(_family), wed);
                };
            }

            _matchSheet.Show(_family, person);
            Teach(LessonCatalog.For(FamilyLesson.Matches), null);
            // Once the plain rule is known, the cousin of the house beside the outsiders.
            if (_family.HasLearned(LessonCatalog.For(FamilyLesson.Matches))) Teach(LessonCatalog.For(FamilyLesson.HouseMatch), null);
        }

        private readonly List<KeyValuePair<Lesson, RectTransform>> _toTeach = new List<KeyValuePair<Lesson, RectTransform>>();
        private Coroutine _teaching;

        /// <summary>
        /// Shows a lesson once, the first time its rule shows. One card at a
        /// time: a lesson asked for while another is up waits its turn (it
        /// used to be dropped, so the second rule of a first visit was never
        /// taught). A lesson still waiting when the picker closes waits for
        /// the next visit, unlearned.
        /// </summary>
        private void Teach(Lesson lesson, RectTransform spot)
        {
            if (!LessonsOn || _family == null || lesson == null || _family.HasLearned(lesson) || !isActiveAndEnabled) return;
            foreach (var waiting in _toTeach)
                if (waiting.Key == lesson) return;
            _toTeach.Add(new KeyValuePair<Lesson, RectTransform>(lesson, spot));
            if (_teaching == null) _teaching = StartCoroutine(TeachInTurn());
        }

        private System.Collections.IEnumerator TeachInTurn()
        {
            if (_lessonCard == null) _lessonCard = LessonCard.Create(_ui);
            while (_toTeach.Count > 0)
            {
                while (_lessonCard.Showing) yield return null;
                var next = _toTeach[0];
                _toTeach.RemoveAt(0);
                if (_family == null || _family.HasLearned(next.Key)) continue;
                _family.MarkLearned(next.Key);
                var spot = next.Value != null && next.Value.gameObject.activeInHierarchy ? LessonCard.AroundUi(next.Value, 12f) : (Rect?)null;
                yield return _lessonCard.Show(next.Key, spot);
            }

            _teaching = null;
        }

        private void OnDisable()
        {
            _teaching = null;
            _toTeach.Clear();
        }

        /// <summary>What a child on the card teaches the first time: classes, then genes, then combos.</summary>
        private void TeachChild(Heir child)
        {
            Teach(LessonCatalog.For(DiscoveryLesson.Classes), _class.rectTransform);
            if (child.Genes.Count > 0) Teach(LessonCatalog.For(DiscoveryLesson.Genes), _cardBody.transform as RectTransform);
            if (child.Combos.Count > 0) Teach(LessonCatalog.For(DiscoveryLesson.Combos), _cardBody.transform as RectTransform);
        }

        /// <summary>Scrolls the strip so the face at <paramref name="index"/> is in view.</summary>
        public void ScrollToFace(int index, bool glide = false)
        {
            index = TileOf(index);
            if (index < 0 || index >= _faceSlots.Count) return;
            float strip = ((RectTransform)_faceScroll.transform).rect.width;
            if (strip <= 0f) strip = 1080f;
            float max = Mathf.Max(0f, _faceContent.sizeDelta.x - strip);
            float x = Mathf.Clamp(_faceSlots[index].anchoredPosition.x - strip * 0.5f, 0f, max);
            _faceScroll.velocity = Vector2.zero;
            var to = new Vector2(-x, 0);
            if (glide) Motion.Move(_faceContent, _faceContent.anchoredPosition, to, 0.3f, Ease.OutCubic);
            else
            {
                Motion.Kill(_faceContent);
                _faceContent.anchoredPosition = to;
            }
        }

        // ---------- Card ----------

        private void Fill(Heir child)
        {
            _name.text = child.Title;
            _ui.Type.Gold(_name, glow: false);
            _class.text = Lexicon.ClassLine(child);
            var bloodline = _family.Bloodline;
            if (_living)
            {
                LockReason = FamilyWords.SendLock(bloodline, child);
                LabelChoose(LockReason == null ? "SEND " + Names.Upper(child.Name, _family.Language) + " DOWN" : LockReason.ToUpperInvariant());
                _choose.SetLocked(LockReason);
                _choose.SetIcon(LockReason == null ? IconId.Crown : IconId.Lock);
                string note = HeirChoice.Note(bloodline, child);
                _who.text = note == null ? FamilyWords.Who(bloodline, child) : Loc.Join("  ·  ", new[] { FamilyWords.Who(bloodline, child), note });
                _match.SetLocked(FamilyWords.MatchLock(bloodline.CheckMatch(child)));
                if (!child.IsBlood) Teach(LessonCatalog.For(FamilyLesson.MarriedIn), _choose.Rect);
                else if (_family.Might(child) != 0) Teach(LessonCatalog.For(FamilyLesson.Might), _who.rectTransform);
            }
            else
            {
                LockReason = null;
                _choose.SetLocked(null);
                _choose.SetIcon(IconId.Crown);
                LabelChoose("CHOOSE " + Names.Upper(child.Name, _family.Language));
            }

            bool scored = _living && child.IsBlood;
            _scores.gameObject.SetActive(scored);
            if (scored)
            {
                _power.Set(PersonScore.Power(bloodline, child));
                _potential.Set(PersonScore.Potential(bloodline, child));
            }

            int lines = LayoutDeltas(child);
            float under = _living ? scored ? 192f + ScoreHeight + UiSpace.S : 192f : 152f;
            _deltaRow.anchoredPosition = new Vector2(0, -under);
            float top = under + lines * DeltaStep + UiSpace.L;
            _divider.anchoredPosition = new Vector2(0, -(top - 20f));
            _listArea.offsetMax = new Vector2(-UiSpace.Edge, -top);

            HeirCard.Clear(_content);
            float y = 4f;
            string reason = _living ? FamilyWords.SendReason(bloodline, child) : null;
            if (reason != null) y += HeirCard.Line(_ui, _content, reason, TextStyle.BodyStrong, UiColors.Burden, y, ListWidth) + UiSpace.M;

            // What sets one heir apart from the next comes first: genes, then the class; their kin at the end.
            var rows = new PillRows(_ui, _content);
            HeirCard.Genes(rows, child, bloodline, _family.Codex);
            HeirCard.ClassRows(rows, child, HeirCard.ClassLocked(child, _family));
            y = rows.Place(y, ListWidth);
            if (_living)
            {
                if (child.IsBlood)
                {
                    y = HeirCard.Section(_ui, _content, "POWER", y + UiSpace.Xs);
                    y += HeirCard.Line(_ui, _content, FamilyWords.PowerParts(bloodline, child), TextStyle.Body, TypeKit.Ivory, y, ListWidth) + UiSpace.Xs;
                    y += HeirCard.Line(_ui, _content, FamilyWords.PotentialWords(bloodline, child), TextStyle.Body, UiColors.Magic, y, ListWidth) + UiSpace.S;
                }

                string family = FamilyWords.Relations(bloodline, child);
                if (family != null || child.IsBlood) y = HeirCard.Section(_ui, _content, "FAMILY", y + UiSpace.Xs);
                if (family != null) y += HeirCard.Line(_ui, _content, family, TextStyle.Body, TypeKit.Ivory, y, ListWidth) + UiSpace.Xs;
                if (child.IsBlood) y += HeirCard.Line(_ui, _content, FamilyWords.MightParts(bloodline, child), TextStyle.Caption, UiColors.Gold, y, ListWidth) + UiSpace.S;
            }

            _content.sizeDelta = new Vector2(0, y + HeirCard.SoftEnd);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
        }

        private readonly List<string> _deltaText = new List<string>(8);
        private readonly List<bool> _deltaGood = new List<bool>(8);

        private int LayoutDeltas(Heir child)
        {
            Deltas(child);
            float x = 0f, y = 0f;
            const float width = ListWidth;
            int lineStart = 0;
            for (int i = 0; i < MaxDeltas; i++)
            {
                var chip = _deltas[i];
                if (i >= _deltaText.Count)
                {
                    chip.gameObject.SetActive(false);
                    continue;
                }

                bool good = _deltaGood[i];
                _ui.Chrome.SetChip(chip, _deltaText[i], good ? IconId.Plus : IconId.Burden, good ? UiColors.Heal : UiColors.Burden);
                if (x + chip.sizeDelta.x > width && x > 0f)
                {
                    Center(lineStart, i, x - UiSpace.Xs, width);
                    x = 0f;
                    y -= DeltaStep;
                    lineStart = i;
                    if (y < -DeltaStep - 1f)
                    {
                        for (int j = i; j < MaxDeltas; j++) _deltas[j].gameObject.SetActive(false);
                        return 2;
                    }
                }

                chip.gameObject.SetActive(true);
                chip.anchorMin = chip.anchorMax = new Vector2(0, 1);
                chip.anchoredPosition = new Vector2(x, y);
                x += chip.sizeDelta.x + UiSpace.Xs;
                Motion.Scale(chip, 0.7f, 1f, 0.28f, Ease.OutBack, 0.04f * i);
            }

            Center(lineStart, Mathf.Min(_deltaText.Count, MaxDeltas), x - UiSpace.Xs, width);
            return y < 0f ? 2 : 1;
        }

        private void Center(int from, int to, float used, float width)
        {
            float shift = Mathf.Max(0f, (width - used) * 0.5f);
            for (int i = from; i < to; i++)
            {
                if (!_deltas[i].gameObject.activeSelf) continue;
                _deltas[i].anchoredPosition += new Vector2(shift, 0);
            }
        }

        /// <summary>
        /// "What changes": the child's run profile against a gene-less heir of
        /// the same class, in short signed words. Manor bonuses cancel out.
        /// </summary>
        private void Deltas(Heir child)
        {
            _deltaText.Clear();
            _deltaGood.Clear();
            HeroProfile mine;
            HeroProfile plain;
            try
            {
                mine = _family.BuildProfile(child, GameModeId.Bloodline);
                var baseline = new Heir(child.Id, child.ParentId, child.Generation, child.Name, child.Class, Array.Empty<GeneId>(), Array.Empty<GeneId>(), child.Look);
                plain = _family.BuildProfile(baseline, GameModeId.Bloodline);
            }
            catch (Exception)
            {
                return;
            }

            AddInt(mine.MaxHp - plain.MaxHp, "max HP", true);
            AddInt(mine.StartingHealthPotions - plain.StartingHealthPotions, "potions", true);
            AddInt(mine.AttackBonus - plain.AttackBonus, "attack", true);
            AddInt(mine.StartingFocus - plain.StartingFocus, "Focus at start", true);
            AddScale(mine.OutgoingScale / plain.OutgoingScale, "damage dealt", true);
            AddScale(mine.IncomingScale / plain.IncomingScale, "damage taken", false);
            AddScale(mine.RunGoldScale / plain.RunGoldScale, "gold", true);
            AddScale(mine.KillGoldScale / plain.KillGoldScale, "gold per kill", true);
            AddScale(mine.PatternSpeedScale / plain.PatternSpeedScale, "enemy speed", false);
            AddScale(mine.PotionHealScale / plain.PotionHealScale, "potion healing", true);
            AddInt(plain.FocusNeeded - mine.FocusNeeded, "ability cost", true, "Focus");
            AddInt(mine.StartingRagePotions - plain.StartingRagePotions, "rage potions", true);
            AddScale(mine.MinigameSpeedScale / plain.MinigameSpeedScale, "minigame speed", false);
            AddScale(mine.WeakSpotRadiusScale / plain.WeakSpotRadiusScale, "weak spot size", true);
            if (mine.TellLeadSeconds - plain.TellLeadSeconds > 0.01)
            {
                _deltaText.Add(Loc.Format("+{s}s warning", ("s", Math.Round(mine.TellLeadSeconds - plain.TellLeadSeconds, 1))));
                _deltaGood.Add(true);
            }

            if (mine.PotionCap > 0 && plain.PotionCap == 0)
            {
                _deltaText.Add(Loc.Format("carries {n} potions at most", ("n", mine.PotionCap)));
                _deltaGood.Add(false);
            }

            int bonus = 0;
            foreach (var gene in child.Genes) bonus += GeneCatalog.Get(gene).GoldBonusPercent;
            if (bonus != 0 && Math.Abs(mine.RunGoldScale - plain.RunGoldScale) < 0.001)
            {
                _deltaText.Add(Loc.Format("{sign}{n}% gold", ("sign", bonus > 0 ? "+" : "-"), ("n", Math.Abs(bonus))));
                _deltaGood.Add(bonus > 0);
            }

            if (_deltaText.Count == 0)
            {
                _deltaText.Add(child.Genes.Count == 0 ? "A clean slate" : "Changes how the run looks and feels");
                _deltaGood.Add(true);
            }
        }

        private void AddInt(int delta, string what, bool moreIsGood, string unit = null)
        {
            if (delta == 0) return;
            _deltaText.Add(unit != null
                ? Loc.Format(what + ": {sign}{n} " + unit, ("sign", delta > 0 ? "-" : "+"), ("n", Mathf.Abs(delta)))
                : Loc.Format("{sign}{n} " + what, ("sign", delta > 0 ? "+" : "-"), ("n", Mathf.Abs(delta))));
            _deltaGood.Add(delta > 0 == moreIsGood);
        }

        private void AddScale(double ratio, string what, bool moreIsGood)
        {
            if (double.IsNaN(ratio) || double.IsInfinity(ratio)) return;
            int percent = (int)Math.Round((ratio - 1.0) * 100.0);
            if (percent == 0) return;
            _deltaText.Add(Loc.Format("{sign}{n}% " + what, ("sign", percent > 0 ? "+" : "-"), ("n", Math.Abs(percent))));
            _deltaGood.Add(percent > 0 == moreIsGood);
        }
    }
}
