using GaliosDen.Core.Locale;
using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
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
    /// the Hall in 3D. The card below says who they are: age, kin, might,
    /// parents and spouse, class, every gene with where it came from, and in
    /// plain words what changes for the run. People who cannot go down are
    /// shown dimmed with a lock; their button says why and refuses.
    /// </summary>
    public sealed class HeirPickerView : MonoBehaviour
    {
        private const float CardHeight = 1010f;
        private const float FaceStep = 190f;
        private const int MaxDeltas = 6;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;

        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _subtitle;
        private ScrollRect _faceScroll;
        private RectTransform _faceContent;
        private readonly List<Portrait> _faces = new List<Portrait>();
        private readonly List<TextMeshProUGUI> _faceNames = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> _faceAges = new List<TextMeshProUGUI>();
        private readonly List<Image> _faceLocks = new List<Image>();
        private readonly List<RectTransform> _faceSlots = new List<RectTransform>();
        private TextMeshProUGUI _who;
        private TextMeshProUGUI _reason;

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

        /// <summary>ALL: everyone in a list over the card, sorted by might (or age, or class); a tap selects.</summary>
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

            _list.Show(_family, _offer, _card);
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

            var topShade = chrome.Sprite(_root, "TopShade", UiArt.Fade, top, new Vector2(0, -240), new Vector2(4000, 480), new Color(0.02f, 0.01f, 0.04f, 0.8f));
            topShade.rectTransform.localScale = new Vector3(1, -1, 1);
            var bottomShade = chrome.Sprite(_root, "BottomShade", UiArt.Fade, new Vector2(0.5f, 0f), new Vector2(0, 560), new Vector2(4000, 1120), new Color(0.02f, 0.01f, 0.04f, 0.85f));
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
            _subtitle = type.Text(_root, "Subtitle", "", TextStyle.LoreItalic, top, new Vector2(0, -208), new Vector2(980, 44));
            _subtitle.color = TypeKit.Parchment;
            _subtitle.fontSize = 34;

            var strip = UiKit.Rect(_root, "Faces", top, new Vector2(0, -346), new Vector2(1080, 232));
            _faceScroll = UiKit.Scroll(strip, "Strip", Vector4.zero, out _faceContent);
            _faceScroll.horizontal = true;
            _faceScroll.vertical = false;
            _faceContent.anchorMin = new Vector2(0, 0);
            _faceContent.anchorMax = new Vector2(0, 1);
            _faceContent.pivot = new Vector2(0, 0.5f);
            _faceContent.sizeDelta = new Vector2(1080, 0);

            _card = chrome.Panel(_root, "Card", new Vector2(0.5f, 0f), new Vector2(0, 16 + CardHeight * 0.5f), new Vector2(1032, CardHeight));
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
            _class = type.Text(body, "Class", "", TextStyle.Body, top, new Vector2(0, -124), new Vector2(940, 44));
            _class.fontSize = 30;
            _class.color = TypeKit.Parchment;
            _class.textWrappingMode = TextWrappingModes.NoWrap;
            _class.overflowMode = TextOverflowModes.Ellipsis;

            _deltaRow = UiKit.Rect(body, "Deltas", top, new Vector2(0, -196), new Vector2(960, 110));
            for (int i = 0; i < MaxDeltas; i++)
            {
                _deltas[i] = chrome.Chip(_deltaRow, "Delta", "+0", IconId.Plus, UiColors.Heal, new Vector2(0.5f, 1f), Vector2.zero, 46f);
                _deltas[i].pivot = new Vector2(0, 1);
            }

            _who = type.Text(body, "Who", "", TextStyle.Caption, top, new Vector2(0, -164), new Vector2(960, 36));
            _who.fontSize = 26;
            _who.color = TypeKit.Faint;
            _who.textWrappingMode = TextWrappingModes.NoWrap;
            _who.overflowMode = TextOverflowModes.Ellipsis;
            _who.gameObject.SetActive(false);

            _divider = chrome.Divider(body, top, new Vector2(0, -318), 800f, 0.5f).rectTransform;
            var listArea = UiKit.Stretch(body, "List");
            _listArea = listArea;
            listArea.offsetMin = new Vector2(40, 200);
            listArea.offsetMax = new Vector2(-40, -340);
            _scroll = UiKit.Scroll(listArea, "Genes", Vector4.zero, out _content);

            _reroll = chrome.Button(_card, "Reroll", "REROLL", new Vector2(0.5f, 0f), new Vector2(-318, 100), new Vector2(316, 124), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                Reroll?.Invoke();
            }, IconId.Reroll);
            _reroll.LockedTap += _ui.Deny;
            _choose = chrome.Button(_card, "Choose", "CHOOSE", new Vector2(0.5f, 0f), new Vector2(166, 100), new Vector2(620, 136), ButtonKind.Primary, Choose, IconId.Crown);
            _choose.LockedTap += _ui.Deny;
            _match = chrome.Button(_card, "Match", "MATCH", new Vector2(0.5f, 0f), new Vector2(-318, 100), new Vector2(316, 124), ButtonKind.Secondary, OpenMatch, IconId.Rings);
            _match.LockedTap += _ui.Deny;
            _match.gameObject.SetActive(false);
            _ = left;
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
        /// the order of <see cref="FamilyWords.Roster"/>; <paramref name="pick"/>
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
            _root.SetAsLastSibling();
            // Sheets, lesson cards and toasts (the overlay) stay above the picker, so the match sheet opens over it.
            if (_ui.Overlay != null && _ui.Overlay.parent == _root.parent) _ui.Overlay.SetAsLastSibling();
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
                for (int i = 0; i < people.Count; i++) _entries.Add(i);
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
                    if (_reasons.TryGetValue(entry, out var reason))
                    {
                        _faceAges[i].text = HeirChoice.Word(reason);
                        _faceAges[i].color = UiColors.Gold;
                    }
                    else
                    {
                        _faceAges[i].text = _living ? (person.IsBlood ? family.Bloodline.AgeOf(person).ToString() : "married in") : string.Empty;
                        _faceAges[i].color = TypeKit.Faint;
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
            var slot = UiKit.Rect(_faceContent, "Face" + index, new Vector2(0, 0.5f), Vector2.zero, new Vector2(176, 224));
            var hit = slot.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = slot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => TapTile(index));
            var face = chrome.Portrait(slot, "Portrait", new Vector2(0.5f, 1f), new Vector2(0, -72), 124);
            // The ALL tile of a crowded house: a disc with how many are listed.
            var disc = chrome.Sprite(slot, "All", UiArt.Disc, new Vector2(0.5f, 1f), new Vector2(0, -72), new Vector2(116, 116), Palette.Hex(0x2C2337));
            disc.raycastTarget = false;
            var ring = chrome.Sprite(disc.rectTransform, "Ring", UiArt.RingThick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116, 116), UiColors.GoldDeep);
            ring.raycastTarget = false;
            var count = type.Text(disc.rectTransform, "Count", "", TextStyle.BodyStrong, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 50));
            count.fontSize = 38;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.raycastTarget = false;
            _ui.Type.Gold(count, glow: false);
            disc.gameObject.SetActive(false);
            var name = type.Text(slot, "Name", "", TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(184, 36));
            // On a phone the canvas is wider than 1080 (about 0.92 at 390x844): 29 still reads as 26 px.
            name.fontSize = 30;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 29;
            name.fontSizeMax = 30;
            name.overflowMode = TextOverflowModes.Ellipsis;
            type.Shaded(name);
            // 40 tall: at 29 px a line is taller than 32, and an Ellipsis box too short for one line shows nothing.
            var age = type.Text(slot, "Age", "", TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(184, 40));
            age.fontSize = 30;
            age.color = TypeKit.Faint;
            age.textWrappingMode = TextWrappingModes.NoWrap;
            age.overflowMode = TextOverflowModes.Ellipsis;
            var lockIcon = chrome.Sprite(slot, "Lock", UiArt.Icon(IconId.Lock), new Vector2(0.5f, 1f), new Vector2(46, -116), new Vector2(40, 40), TypeKit.Parchment);
            _faceSlots.Add(slot);
            _faces.Add(face);
            _faceNames.Add(name);
            _faceAges.Add(age);
            _faceLocks.Add(lockIcon);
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
                    Motion.ScaleTo(_faceSlots[i], 0.92f, 0.25f, Ease.OutBack);
                    _faceNames[i].color = UiColors.Gold;
                    continue;
                }

                bool on = entry == index;
                bool free = !_living || _family.CheckSend(_offer[entry]) == SendCheck.Ok;
                _faces[i].SetGlow(free ? UiColors.Gold : TypeKit.Parchment, on ? 0.6f : 0f);
                _faces[i].SetDim(on ? 1f : free ? 0.62f : 0.38f);
                Motion.ScaleTo(_faceSlots[i], on ? 1.1f : 0.92f, 0.25f, Ease.OutBack);
                _faceNames[i].color = on ? (free ? UiColors.Gold : TypeKit.Ivory) : TypeKit.Parchment;
            }

            Fill(_offer[index]);
            TeachChild(_offer[index]);
            if (changed)
            {
                Motion.Fade(_cardBody, 0.2f, 1f, 0.22f);
                Motion.Punch(_card, 0.015f, 0.2f);
                Selected?.Invoke(index);
            }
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
                    ShowLiving(_family, FamilyWords.Roster(_family.Bloodline), wed);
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
        public void ScrollToFace(int index)
        {
            index = TileOf(index);
            if (index < 0 || index >= _faceSlots.Count) return;
            float strip = ((RectTransform)_faceScroll.transform).rect.width;
            if (strip <= 0f) strip = 1080f;
            float max = Mathf.Max(0f, _faceContent.sizeDelta.x - strip);
            float x = Mathf.Clamp(_faceSlots[index].anchoredPosition.x - strip * 0.5f, 0f, max);
            _faceScroll.velocity = Vector2.zero;
            _faceContent.anchoredPosition = new Vector2(-x, 0);
        }

        // ---------- Card ----------

        private void Fill(Heir child)
        {
            _name.text = child.Title;
            _ui.Type.Gold(_name, glow: false);
            var cls = child.ClassInfo;
            _class.text = $"{cls.Name}  ·  {cls.AbilityName}: {cls.AbilityText}";
            var bloodline = _family.Bloodline;
            if (_living)
            {
                LockReason = FamilyWords.SendLock(bloodline, child);
                _choose.SetLabel(LockReason == null ? "SEND " + Names.Upper(child.Name, _family.Language) + " DOWN" : LockReason.ToUpperInvariant());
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
                _choose.SetLabel("CHOOSE " + Names.Upper(child.Name, _family.Language));
            }

            int lines = LayoutDeltas(child);
            float extra = _living ? 40f : 0f;
            _deltaRow.anchoredPosition = new Vector2(0, -196 - extra);
            float top = (lines > 1 ? 340f : 282f) + extra;
            _divider.anchoredPosition = new Vector2(0, -(top - 22f));
            _listArea.offsetMax = new Vector2(-40, -top);

            HeirCard.Clear(_content);
            float y = 4f;
            if (_living)
            {
                string reason = FamilyWords.SendReason(bloodline, child);
                if (reason != null) y += HeirCard.Line(_ui, _content, reason, TextStyle.BodyStrong, UiColors.Burden, y, 908f, 12f) + 20f;
                string family = FamilyWords.Relations(bloodline, child);
                if (family != null) y += HeirCard.Line(_ui, _content, family, TextStyle.Caption, TypeKit.Parchment, y, 908f, 12f) + 16f;
                if (child.IsBlood) y += HeirCard.Line(_ui, _content, FamilyWords.MightParts(bloodline, child), TextStyle.Caption, UiColors.Gold, y, 908f, 12f) + 18f;
            }

            y = HeirCard.GeneList(_ui, _content, child, bloodline, y, 920f, _family.Codex);
            y = HeirCard.Section(_ui, _content, "CLASS", y + 4f);
            y += HeirCard.Line(_ui, _content, cls.PassiveText, TextStyle.Body, TypeKit.Ivory, y, 908f, 12f) + 16f;
            _content.sizeDelta = new Vector2(0, y + 10f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
        }

        private readonly List<string> _deltaText = new List<string>(8);
        private readonly List<bool> _deltaGood = new List<bool>(8);

        private int LayoutDeltas(Heir child)
        {
            Deltas(child);
            float x = 0f, y = 0f;
            const float width = 960f;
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
                    Center(lineStart, i, x - 10f, width);
                    x = 0f;
                    y -= 56f;
                    lineStart = i;
                    if (y < -60f)
                    {
                        for (int j = i; j < MaxDeltas; j++) _deltas[j].gameObject.SetActive(false);
                        return 2;
                    }
                }

                chip.gameObject.SetActive(true);
                chip.anchorMin = chip.anchorMax = new Vector2(0, 1);
                chip.anchoredPosition = new Vector2(x, y);
                x += chip.sizeDelta.x + 10f;
                Motion.Scale(chip, 0.7f, 1f, 0.28f, Ease.OutBack, 0.04f * i);
            }

            Center(lineStart, Mathf.Min(_deltaText.Count, MaxDeltas), x - 10f, width);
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
